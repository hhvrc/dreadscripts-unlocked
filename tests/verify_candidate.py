"""Check candidate archive integrity and compare the payload to a staged Unity test."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
from zipfile import ZipFile


def require(condition, message):
    if not condition:
        raise ValueError(message)


def entries(archive):
    require(archive.testzip() is None, f"Invalid data in {archive.filename}")
    names = archive.namelist()
    require(len({n.casefold() for n in names}) == len(names), "Overlapping archive entries")
    for name in names:
        path = PurePosixPath(name)
        require(not path.is_absolute() and ".." not in path.parts and ":" not in name and chr(92) not in name, name)
        require(not name.endswith(("Probe.cs", "Smoke.cs")), f"Packaged a test script: {name}")
    return set(names)


def check_upgrade_paths(prior, current):
    obsolete = sorted(prior - current)
    require(not obsolete, "In-place extraction would leave obsolete files: " + ", ".join(obsolete))


def verify(dist, stage, previous=None):
    version = dist.name
    files = {p.name: p for p in dist.glob("*.zip")}
    sums = (dist / "SHA256SUMS.txt").read_text().splitlines()
    require(len(sums) == len(files) == 5, "Expected a bundle and four package checksums")
    checked = set()
    for line in sums:
        digest, name = line.split()
        require(name not in checked and name in files, f"Unexpected checksum entry {name}")
        checked.add(name)
        require(hashlib.sha256(files[name].read_bytes()).hexdigest() == digest, name)
    packages = {f"com.dreadscripts.unlocked.{suffix}" for suffix in ("adoverhaul", "common", "controllereditor", "hierarchyplus")}
    with ZipFile(files.pop(f"DreadScripts-{version}.zip")) as bundle:
        all_names = entries(bundle)
        expected = set()
        changed = 0
        if previous:
            with ZipFile(previous) as earlier:
                prior = entries(earlier)
                check_upgrade_paths(prior, all_names)
                for name in all_names & prior:
                    if earlier.read(name) == bundle.read(name):
                        continue
                    changed += 1
                    require(earlier.getinfo(name).date_time != bundle.getinfo(name).date_time,
                            f"Changed entry has stale extraction timestamp: {name}")
            print(f"Verified distinct upgrade timestamps on {changed} changed entries")
        for package in packages:
            with ZipFile(files[f"{package}-{version}.zip"]) as z:
                names = entries(z)
                manifest = json.loads(z.read("package.json"))
                require(manifest["name"] == package and manifest["version"] == version, package)
                for dep, pin in manifest.get("vpmDependencies", {}).items():
                    if dep.startswith("com.dreadscripts."):
                        require(dep in packages and pin == version, f"Invalid dependency {dep} at {pin}")
                for entry in names:
                    full = f"{package}/{entry}"
                    expected.add(full)
                    data = z.read(entry)
                    require(bundle.getinfo(full).date_time == z.getinfo(entry).date_time, f"Timestamp mismatch: {full}")
                    require(bundle.read(full) == data, f"Bundle mismatch: {full}")
                    if entry.endswith(".cs"):
                        require(entry + ".meta" in names, f"Missing metadata: {entry}")
                    if stage:
                        require((stage / full).read_bytes() == data, f"Staged mismatch: {full}")
        require(all_names == expected, "Unexpected bundle contents")
        print(f"Verified {len(expected)} entries, 4 package manifests and 5 SHA-256 checksums")
        if stage:
            print("All package files match the staged Unity project, including manifests")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dist", type=Path)
    parser.add_argument("--stage", type=Path)
    parser.add_argument("--previous", type=Path, help="Prior combined ZIP for in-place upgrade checks")
    options = parser.parse_args()
    verify(options.dist, options.stage, options.previous)
