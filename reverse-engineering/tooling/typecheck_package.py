#!/usr/bin/env python3
"""
typecheck_package.py
--------------------
Compile the restored Unity package in ../public/unity/ against the checked-in reference assemblies
(deps/unity + deps/vrchat + binaries/0Harmony.dll) and report C# errors.

Why this exists: neither repo has a build system, so reconstructed source was only ever checked by
reading. That misses whole classes of mistake -- a method moved to the wrong class, a call site left
pointing at a member that no longer exists, an argument order that no longer matches. Those are
exactly the errors reconstruction produces, and the compiler finds all of them in seconds.

It used to compile `dreadre-devel/Assets/`, and was called `typecheck_devel.py` for that reason. That
reconstruction went stale against export/ and was retired on 2026-07-31: the tree moved to
../public/unity/, its sources were dropped, and each file is now re-ported from export/ and polished
on the way in. So this runs against the destination, and is the gate each ported file has to pass
before it counts as landed. Renamed to match on 2026-08-05, the old name having outlived its tree by
five days of it meaning nothing. An empty package typechecks trivially -- that is expected early on,
not a bug.

It is a TYPE check, not a correctness check. A file that compiles can still be semantically wrong;
keep diffing against export/ for that (see the no-unverified-reconstruction rule). Think of this as
the cheap gate you run before committing, not as evidence the reconstruction is right.

One assembly per package. The restoration ships as separate VPM packages (Common, ControllerEditor,
ADOverhaul), each with its own .asmdef, so each is compiled here as its own assembly too, under its
asmdef name and against only the assemblies its asmdef references. Compiling them as one blob would
let ADOverhaul call into ControllerEditor and still pass, which is exactly the mistake a split into
independently installable packages cannot afford: in Unity that is a missing-type error in the
user's project, for a package they never asked to install.

Usage
-----
  python3 scripts/typecheck_package.py                  # every package
  python3 scripts/typecheck_package.py --package ado    # ADOverhaul and what it depends on
  python3 scripts/typecheck_package.py --package ce     # ControllerEditor and what it depends on
  python3 scripts/typecheck_package.py --package common # Common only
  python3 scripts/typecheck_package.py --package hp     # HierarchyPlus and Common
  python3 scripts/typecheck_package.py -v               # show the full compiler output
  python3 scripts/typecheck_package.py --export-against HEAD --json work/export-diagnostics.json

Requires the dotnet SDK. The package project is temporary. Export comparison uses Roslyn
without executing project files and fails on added errors even if other errors disappeared.
"""

import argparse
from collections import Counter, defaultdict
import difflib
import hashlib
import io
import json
import zipfile
import re
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pipeline as pl  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT.parent / "unity" / "Assets"

# --package shorthand -> asmdef name.
PACKAGES = {
    "ado":    "DreadScripts.ADOverhaul",
    "ce":     "DreadScripts.ControllerEditor",
    "common": "DreadScripts.Common",
    "hp":     "DreadScripts.HierarchyPlus",
}

# deps/unity ships both UnityEditor.dll and the split UnityEditor.*Module assemblies, which declare
# the same types; referencing both makes every use of e.g. SerializedProperty/MouseCursor/SceneView
# ambiguous (CS0433), so the aggregate is dropped and the modules kept. UnityEngine.dll must NOT be
# dropped the same way -- it does not conflict, and some deps type-forward through it (dropping it
# gives CS0012 on ScriptableObject).
FACADE_ASSEMBLIES = {"UnityEditor.dll"}

# Warnings that are pure noise for decompiled-then-cleaned source: unused/never-assigned fields are
# expected while reconstruction is incomplete.
SUPPRESSED_WARNINGS = "CS0169;CS0414;CS0649;CS0108;CS0067"


def find_assemblies() -> dict:
    """{asmdef name: (asmdef dir, [referenced asmdef names])} for every restored package."""
    found = {}
    for asmdef in sorted(ASSETS.glob("com.dreadscripts.unlocked*/**/*.asmdef")):
        data = json.loads(asmdef.read_text(encoding="utf-8"))
        name = data["name"]
        if name in found:
            sys.exit(f"error: two asmdefs named {name}: {found[name][0]} and {asmdef.parent}")
        # Only references to other restored packages matter here; everything else the code uses is
        # a precompiled, auto-referenced DLL and is already in the reference set.
        found[name] = (asmdef.parent, list(data.get("references", [])))
    return found


def build_order(assemblies: dict, target: str | None) -> list[str]:
    """Dependencies first. With a target, only it and what it (transitively) references."""
    order, state = [], {}

    def visit(name, chain):
        if state.get(name) == "done":
            return
        if state.get(name) == "visiting":
            sys.exit(f"error: asmdef reference cycle: {' -> '.join(chain + [name])}")
        if name not in assemblies:
            sys.exit(f"error: {chain[-1]} references {name}, which no restored package defines")
        state[name] = "visiting"
        for dep in assemblies[name][1]:
            if dep.startswith("DreadScripts."):
                visit(dep, chain + [name])
        state[name] = "done"
        order.append(name)

    for name in ([target] if target else sorted(assemblies)):
        visit(name, [])
    return order


def collect_sources(asm_dir: Path) -> list[Path]:
    """The .cs files an asmdef owns: everything under its directory, minus nested asmdefs' trees."""
    nested = [p.parent for p in asm_dir.rglob("*.asmdef") if p.parent != asm_dir]
    return sorted(src for src in asm_dir.rglob("*.cs")
                  if not any(n in src.parents for n in nested))


def collect_refs() -> list[Path]:
    """
    The same reference set every other script uses, resolved by pipeline.

    This used to hardcode deps/unity + deps/vrchat + binaries/0Harmony.dll itself, which made it a
    fourth independent copy of the set; the drift between those copies is what pipeline.py exists to
    prevent. FACADE_ASSEMBLIES stays here because it is specific to compiling, not to resolving.
    """
    refs = pl.refs()
    refs.require_complete("typechecking the restored package")
    return refs.dll_paths(exclude=FACADE_ASSEMBLIES)


def build_project(name: str, sources: list[Path], refs: list[Path]) -> ET.ElementTree:
    """Build the temporary project XML without hand-escaping paths."""
    root = ET.Element("Project", {"Sdk": "Microsoft.NET.Sdk"})
    properties = ET.SubElement(root, "PropertyGroup")
    for name, value in {
        "TargetFramework": "netstandard2.1",
        "LangVersion": "9.0",
        "EnableDefaultCompileItems": "false",
        "NoStdLib": "true",
        "DisableImplicitFrameworkReferences": "true",
        # The asmdef name, not a fixed one: Common grants InternalsVisibleTo by assembly name, so
        # a wrong name here would turn every internal access from the tools into a false error.
        "AssemblyName": name,
        "NoWarn": SUPPRESSED_WARNINGS,
    }.items():
        ET.SubElement(properties, name).text = value

    source_group = ET.SubElement(root, "ItemGroup")
    for source in sources:
        ET.SubElement(source_group, "Compile", {"Include": str(source)})

    reference_group = ET.SubElement(root, "ItemGroup")
    for reference in refs:
        element = ET.SubElement(reference_group, "Reference", {"Include": reference.stem})
        ET.SubElement(element, "HintPath").text = str(reference)

    ET.indent(root, space="  ")
    return ET.ElementTree(root)


def excess_errors(rows, other):
    """Match by file and invariant diagnostic, retaining repeated occurrences."""
    def key(row):
        return row["file"], row["id"], row["message"]
    remaining = Counter(map(key, other))
    for row in rows:
        if remaining[key(row)]:
            remaining[key(row)] -= 1
        else:
            yield row


def analyze_sources(assembly, sources, refs, preview=False, repair_bindings=False):
    """Compile exactly the supplied text and return errors and proposed source replacements."""
    with tempfile.TemporaryDirectory() as folder:
        manifest = Path(folder) / "input.json"
        directory = tempfile.mkdtemp(dir=folder) if preview or repair_bindings else None
        manifest.write_text(json.dumps(dict(assembly=assembly, sources=sources,
                                            references=refs, previewAccess=preview,
                                            repairBindings=repair_bindings, previewDirectory=directory)), encoding="utf-8")
        errors = pl.source_analysis("diagnostics", manifest)
        edits = {}
        if directory:
            for path in Path(directory).glob("*.json"):
                edit = json.loads(path.read_text(encoding="utf-8"))
                name = edit["path"]
                if name not in sources or name in edits:
                    raise ValueError(f"Unexpected source replacement for {name}")
                edits[name] = edit["text"]
        return errors, edits


def export_pair(rev):
    commit = subprocess.check_output(
        ["git", "rev-parse", "--verify", "--end-of-options", rev + "^{commit}"],
        cwd=ROOT, text=True).strip()
    archive = subprocess.check_output(["git", "archive", "--format=zip", commit, "export"],
                                      cwd=ROOT)
    before = defaultdict(dict)
    with zipfile.ZipFile(io.BytesIO(archive)) as files:
        for name in sorted(files.namelist()):
            if name.endswith(".cs"):
                before[name.split("/")[1]][name] = files.read(name).decode("utf-8-sig")
    after = read_export()
    if not before or before.keys() != after.keys():
        sys.exit(f"error: assembly sets differ or empty: {sorted(before)} vs {sorted(after)}")
    return commit, before, after


def read_export():
    after = defaultdict(dict)
    with pl.exclusive_tree_lock(purpose="reading export/ for compiler diagnostics"):
        for path in sorted((ROOT / "export").rglob("*.cs")):
            name = path.relative_to(ROOT).as_posix()
            after[name.split("/")[1]][name] = path.read_text(encoding="utf-8-sig")
    return after


def compare_export(rev, output, verbose, preview_access=False):
    commit, before, after = export_pair(rev)
    refs = [str(path) for path in collect_refs()]
    results = {}
    changes = []
    for assembly in sorted(before):
        old, _ = analyze_sources(assembly, before[assembly], refs)
        new, _ = analyze_sources(assembly, after[assembly], refs)
        added = list(excess_errors(new, old))
        removed = list(excess_errors(old, new))
        results[assembly] = dict(baseline=len(old), current=len(new), added=added, removed=removed,
                                 errors=new, sources={
                                     name: hashlib.sha256(text.encode("utf-8")).hexdigest()
                                     for name, text in after[assembly].items()})
        print(f"{assembly} errors {len(old)} -> {len(new)} (+{len(added)} -{len(removed)})")
        if preview_access:
            trial, edits = analyze_sources(assembly, after[assembly], refs, preview=True)
            for name, text in sorted(edits.items()):
                changes.extend(difflib.unified_diff(
                    after[assembly][name].splitlines(True), text.splitlines(True),
                    fromfile="a/" + name, tofile="b/" + name, n=1))
            delta = dict(current=len(trial), added=list(excess_errors(trial, new)),
                         removed=list(excess_errors(new, trial)))
            results[assembly]["accessPreview"] = delta
            print(f"  access preview {len(new)} -> {len(trial)} "
                  f"(+{len(delta['added'])} -{len(delta['removed'])})")
        if verbose:
            for row in added:
                print(f"  {row['file']}:{row['line']} {row['id']} {row['message']}")
    if output:
        output.write_text(json.dumps(dict(commit=commit, assemblies=results), indent=2) + "\n",
                          encoding="utf-8")
        if preview_access:
            diff = output.with_suffix(".access.diff")
            diff.write_text("".join(changes), encoding="utf-8", newline="\n")
            print(f"Preview only, wrote {diff}")
    return int(any(row["added"] for row in results.values()))


def proposed_names(before, after, verify=False):
    import rename_status as rs
    if before.keys() != after.keys():
        # Removing helpers can renumber every subsequent metadata row. Only
        # reconcile verification when the owner, member and table still match.
        def groups(mapping):
            result = defaultdict(list)
            for key in mapping:
                identity, sep, row = key.rpartition("#")
                if not sep or not re.fullmatch(r"0x[0-9a-fA-F]{8}", row):
                    raise ValueError(f"Invalid metadata key: {key}")
                result[identity, row[:4]].append(key)
            return result

        if not verify:
            raise ValueError("Preview requires the same map keys as the exported revision")
        previous, current = groups(before), groups(after)
        if previous.keys() != current.keys():
            raise ValueError("Verification requires the same declarations")
        aligned = {}
        for identity, keys in current.items():
            old = previous[identity]
            if len(keys) == len(old) == 1:
                aligned[keys[0]] = before[old[0]]
            elif set(keys) == set(old):
                aligned.update((key, before[key]) for key in keys)
            elif Counter(after[k] for k in keys) == Counter(before[k] for k in old):
                # Verification compares declaration counts, not overload order.
                aligned.update((key, after[key]) for key in keys)
            else:
                raise ValueError(f"Ambiguous renumbered overloads: {identity[0]}")
        before = aligned
    assigned = rs.type_names(after if verify else before)

    def source_type(owner):
        parent, sep, child = owner.rpartition("/")
        if sep:
            return source_type(parent) + "/" + assigned.get(owner, child)
        ns, dot, leaf = owner.rpartition(".")
        return ns + dot + assigned.get(owner, leaf)

    changes = {}
    expected = []
    for key, new in after.items():
        if not new and before[key]:
            raise ValueError(f"Preview cannot undo a previous name: {key}")
        if not new or new == before[key]:
            continue
        member = rs.MEMBER_KEY.match(key)
        if member:
            name = source_type(member["owner"]) + "::" + (before[key] or member["member"])
        else:
            name = source_type(key.rsplit("#", 1)[0])
        if verify:
            expected.append(source_type(member["owner"]) + "::" + new if member else name)
            continue
        if name in changes:
            raise ValueError(f"Ambiguous source name {name}")
        changes[name] = new
    return expected if verify else changes


def preview_map(rev, output, verify=False):
    import rename_status as rs
    commit = subprocess.check_output(["git", "rev-parse", "--verify", "--end-of-options",
                                      rev + "^{commit}"], cwd=ROOT, text=True).strip()
    refs = [str(path) for path in collect_refs()]
    results = {}
    for assembly, sources in read_export().items():
        rel = f"renames/{assembly}.json"
        old = subprocess.check_output(["git", "show", f"{commit}:./{rel}"], cwd=ROOT, encoding="utf8")
        names = proposed_names(json.loads(rs.strip_comments(old)), rs.entries(ROOT / rel), verify)
        with tempfile.TemporaryDirectory() as folder:
            manifest = Path(folder) / "input.json"
            request = dict(assembly=assembly, sources=sources, references=refs)
            request["verifyNames" if verify else "renamePreview"] = names
            manifest.write_text(json.dumps(request), encoding="utf8")
            header, *errors = pl.source_analysis("diagnostics", manifest)
        if verify:
            results[assembly] = dict(expected=len(names), **header, errors=errors)
            print(assembly, len(names), "expected,", len(header["missing"]), "missing,", len(errors), "errors")
            for name in header["missing"][:10]:
                print(name)
            continue
        results[assembly] = dict(proposed=len(names), **header, errors=errors)
        print(assembly, len(names), "proposed,", len(header["missing"]), "missing,",
              len(header["rebound"]), "rebound,", len(errors), "errors")
        for warning in header["rebound"][:10]:
            print(warning)
        for row in errors[:10]:
            print(row)
    if output:
        output.write_text(json.dumps(dict(commit=commit, assemblies=results), indent=2), encoding="utf8")
    return int(any(r["missing"] or r.get("rebound") or r["errors"] for r in results.values()))


def compare_sdk(snapshot, output):
    """Compare resolved VRC type and member references per file against a saved export."""
    refs = list(map(str, collect_refs()))
    results = {}
    for assembly, current in read_export().items():
        base = snapshot / assembly
        previous = {"export/" + path.relative_to(snapshot).as_posix(): path.read_text(encoding="utf-8-sig")
                    for path in base.rglob("*.cs")}
        if not previous:
            raise ValueError(f"Missing export for {assembly} under {snapshot}")

        def bindings(sources):
            with tempfile.TemporaryDirectory() as folder:
                manifest = Path(folder) / "input.json"
                manifest.write_text(json.dumps(dict(assembly=assembly, sources=sources, references=refs,
                                                    sdkReferences=True)), encoding="utf8")
                return Counter({row["file"] + " " + symbol: count
                                for row in pl.source_analysis("diagnostics", manifest)
                                for symbol, count in row["counts"].items()})

        before, after = bindings(previous), bindings(current)
        added, removed = after - before, before - after
        results[assembly] = dict(before=sum(before.values()), after=sum(after.values()),
                                 added=added, removed=removed)
        print(assembly, sum(before.values()), "->", sum(after.values()), "SDK references,",
              sum(added.values()), "added,", sum(removed.values()), "removed")
        for item in sorted(added.keys() | removed.keys())[:10]:
            print(after[item] - before[item], item)
    if output:
        output.write_text(json.dumps(results, indent=2), encoding="utf8")
    return int(any(r["added"] or r["removed"] for r in results.values()))


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__,
                                 formatter_class=argparse.RawDescriptionHelpFormatter)
    mode = ap.add_mutually_exclusive_group()
    mode.add_argument("--sdk-against", type=Path, metavar="DIR", help="compare VRC symbol references with a saved export")
    mode.add_argument("--verify-map", metavar="REV", help="check declarations in regenerated C# for names added since REV")
    mode.add_argument("--preview-map", metavar="REV", help="compile current export with names changed since REV")
    mode.add_argument("--package", choices=sorted(PACKAGES), help="limit to one package")
    mode.add_argument("--export-against", metavar="REV", help="compare export compiler errors against a commit")
    ap.add_argument("--json", type=Path, help="write export diagnostic differences")
    ap.add_argument("--preview-generated-access", action="store_true",
                    help="also recheck generated helper accessibility in memory only")
    ap.add_argument("-v", "--verbose", action="store_true", help="print full compiler output")
    args = ap.parse_args()

    if not shutil.which("dotnet"):
        sys.exit("error: 'dotnet' not found on PATH")

    if args.export_against:
        return compare_export(args.export_against, args.json, args.verbose, args.preview_generated_access)
    if args.preview_generated_access:
        ap.error("--preview-generated-access requires --export-against")
    if args.sdk_against:
        return compare_sdk(args.sdk_against, args.json)
    if args.verify_map:
        return preview_map(args.verify_map, args.json, verify=True)
    if args.preview_map:
        return preview_map(args.preview_map, args.json)
    if args.json:
        ap.error("--json requires --export-against, --preview-map, --verify-map or --sdk-against")
    assemblies = find_assemblies()
    if not assemblies:
        sys.exit(f"error: no .asmdef under {ASSETS}/com.dreadscripts.unlocked*")
    order = build_order(assemblies, PACKAGES[args.package] if args.package else None)
    refs = collect_refs()

    errors, seen, built = [], set(), {}
    with tempfile.TemporaryDirectory(prefix="devel_typecheck_") as temp:
        work = Path(temp)
        for name in order:
            asm_dir, asm_refs = assemblies[name]
            sources = collect_sources(asm_dir)
            own = [built[d] for d in asm_refs if d in built]
            print(f"{name}: {len(sources)} source file(s), "
                  f"{len(refs)} reference assemblies + {len(own)} restored")
            if not sources:
                continue

            proj_dir = work / name
            proj_dir.mkdir()
            proj = proj_dir / f"{name}.csproj"
            out_dir = proj_dir / "out"
            build_project(name, sources, refs + own).write(proj, encoding="utf-8", xml_declaration=True)
            res = subprocess.run(["dotnet", "build", str(proj), "-v", "q", "--nologo", "-o", str(out_dir)],
                                 capture_output=True, text=True)
            out = res.stdout + res.stderr
            if args.verbose:
                print(out)

            mine = []
            for line in out.splitlines():
                if "error CS" not in line:
                    continue
                clean = re.sub(r"\s*\[[^\]]*\.csproj\]\s*$", "", line).strip()
                clean = clean.replace(str(ASSETS) + "\\", "").replace(str(ASSETS) + "/", "")
                if clean not in seen:
                    seen.add(clean)
                    mine.append(clean)
            if mine:
                errors.extend(mine)
                # Anything depending on this assembly would only report cascading errors.
                print(f"  {len(mine)} error(s); not building what depends on it")
                break

            # A clean "error CS" grep is not the same as a successful build. MSBuild, the SDK and
            # NuGet all fail with messages that contain no "error CS" at all (missing SDK,
            # unresolvable reference, malformed csproj), and reporting "OK - 0 errors" for those
            # would mean the typecheck silently stopped checking anything.
            if res.returncode != 0:
                print(f"\nerror: dotnet build of {name} failed (exit {res.returncode}) without "
                      f"reporting any C# error.\n       This is a build/SDK/NuGet failure, NOT a clean "
                      f"typecheck -- nothing was verified.\n", file=sys.stderr)
                print(out, file=sys.stderr)
                return 2
            built[name] = out_dir / f"{name}.dll"

    if errors:
        print(f"\n{len(errors)} error(s):\n")
        for e in errors:
            print("  " + e)
        return 1
    print("OK - 0 errors")
    return 0


if __name__ == "__main__":
    sys.exit(main())
