"""Build a local VPM release candidate without changing the published listing."""
import argparse
import copy
import hashlib
import json
import re
import zipfile

import build_listing as listing


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("version", help="Candidate version such as 0.3.0-rc.1")
    version = parser.parse_args().version
    if not re.fullmatch(r"(?:0|[1-9][0-9]*)(?:\.(?:0|[1-9][0-9]*)){2}-rc\.[1-9][0-9]*", version):
        parser.error("Expected MAJOR.MINOR.PATCH-rc.NUMBER")
    packages = listing.find_packages()
    listing.check_dependencies(packages)
    destination = listing.DIST / version
    destination.mkdir(parents=True, exist_ok=True)
    combined = destination / f"DreadScripts-{version}.zip"
    checksums = []
    with zipfile.ZipFile(combined, "w") as bundle:
        for folder, source in packages:
            manifest = listing.pin_own_dependencies(dict(source, version=version), version)
            path, digest = listing.build_zip(folder, manifest, True, output_dir=destination)
            checksums.append(f"{digest}  {path.name}")
            with zipfile.ZipFile(path) as package:
                if package.testzip() or json.loads(package.read("package.json")) != manifest:
                    raise ValueError(f"Invalid package {path}")
                for entry in package.infolist():
                    data = package.read(entry)
                    if entry.filename.endswith(".cs"):
                        data.decode("utf-8")
                        package.getinfo(entry.filename + ".meta")
                    member = copy.copy(entry)
                    member.filename = f"{folder.name}/{entry.filename}"
                    bundle.writestr(member, data)
    with zipfile.ZipFile(combined) as bundle:
        if bundle.testzip():
            raise ValueError(f"Invalid archive {combined}")
    checksums.append(f"{hashlib.sha256(combined.read_bytes()).hexdigest()}  {combined.name}")
    (destination / "SHA256SUMS.txt").write_text("\n".join(checksums) + "\n", encoding="utf-8")
    print(combined)


if __name__ == "__main__":
    main()
