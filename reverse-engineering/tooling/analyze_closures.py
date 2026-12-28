#!/usr/bin/env python3
"""
Measure how much compiler-generated closure structure survives into a decompiled tree.

Why this exists
---------------
`ROADMAP.md` in the de4dot fork carried a readability item worded "nested `<>c__DisplayClass`
closures are not recursively inlined". That is a claim about the *output*, and it had never been
measured -- so it could not be sized, and there was no way to tell an obfuscator artifact de4dot
should remove from a decompiler limitation de4dot cannot do anything about. This produces that
number, and splits it by cause.

What it measures
----------------
A closure the decompiler inlines leaves no trace: it becomes a lambda and its type disappears from
the output. So every closure type still present is one that was NOT inlined, and its shape says why:

  residue   a static field of the closure's own type -- .NET Reactor injects one per closure, and it
            is the thing that stops the decompiler recognising the type at all. de4dot's
            DisplayClassCleaner is supposed to strip these, so any that survive are a de4dot bug.
  captured  an instance field whose type is another closure -- a captured parent scope. This is the
            "nested" case, and it is a documented decompiler limitation, not obfuscation.
  plain     neither -- a closure the decompiler declined to inline for its own reasons.

The first two are independent, not exclusive: a closure can carry residue *and* capture a parent, and
is counted under both. Only "plain" is a true complement, so the three do not sum to the total.

Direct calls (--direct-calls)
-----------------------------
A closure's instance methods exist to be wrapped in delegates. Where the decompiler leaves a closure
standing, each reference to one of those methods is either a method group handed off as a delegate
(`Register(locals.Target)`) or an explicit invocation on the closure instance
(`locals.Target(x)`) -- the shape a local function that captures by reference decompiles to. This
option lists both, with source locations, so they can be reviewed.

It is a lexical heuristic, not binding. A reference is reported only when its receiver is an
identifier that the same method declares with a closure type owning a method of that name, or a
captured-parent field of such a type. Nothing resolves scopes or overloads, so the reported type is
the *likely* one; when more than one closure type fits, the candidates are listed and none is chosen.
Unqualified and `this.` calls inside a closure body, receivers that are not a plain identifier or
field, and anything inside a string literal are not looked at.

Reads only the canonical `export/` tree; never runs de4dot and never writes to export/. All
toolchain access goes through pipeline.py, which owns the source-analysis helper.
"""

import argparse
import json
import re
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pipeline as pl  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent


def scan_tree(root: Path) -> tuple[dict, list]:
    """Return (closureTypes by name, constructionSites) for one decompiled tree."""
    types: dict[str, dict] = {}
    sites: list[dict] = []
    for source in sorted(root.rglob("*.cs")):
        if source.name == "AssemblyInfo.cs":
            continue
        rel = str(source.relative_to(root))
        for record in pl.source_analysis("closures", source):
            record["file"] = rel
            if record["kind"] == "closureType":
                # A name can legitimately repeat across outer types; key on file+name so the two
                # are not silently merged into one.
                types[f"{rel}::{record['name']}"] = record
            else:
                sites.append(record)
    return types, sites


LITERAL = re.compile(r"""//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])+'""",
                     re.DOTALL)


def mask_literals(text: str) -> str:
    """Blank comments and string/char literals, keeping every offset and line break."""
    return LITERAL.sub(lambda m: re.sub(r"[^\n]", " ", m[0]), text)


def alternation(names) -> str:
    return "|".join(re.escape(n) for n in sorted(names, key=len, reverse=True))


def find_member_uses(text: str, types: list[dict], methods: list[dict]) -> list[dict]:
    """Lexically find `receiver.Target` references to closure instance methods in one file.

    `types` are the file's closureType records and `methods` its method spans. A heuristic: the
    receiver is matched by name against closure-typed declarations inside the enclosing method's
    line span (or against captured-parent fields), never bound.
    """
    owners: dict[str, set] = {}          # target method name -> closure types declaring it
    for t in types:
        for target in t["delegateTargets"]:
            owners.setdefault(target, set()).add(t["name"])
    if not owners:
        return []
    fields: dict[str, dict] = {}         # captured field name -> {owning closure: field type}
    for t in types:
        for f in t["capturedClosureFields"]:
            fields.setdefault(f["field"], {})[t["name"]] = f["type"]

    masked = mask_literals(text)
    line_of = lambda pos: masked.count("\n", 0, pos) + 1  # noqa: E731

    declared = [(line_of(m.start()), m[2], m[1]) for m in re.finditer(
        rf"(?<![\w.])({alternation(t['name'] for t in types)})\s+(\w+)\s*(?=[=;,)])", masked)]

    def enclosing(line: int):
        spans = [m for m in methods if m["startLine"] <= line <= m["endLine"]]
        return min(spans, key=lambda m: m["endLine"] - m["startLine"], default=None)

    uses = []
    for m in re.finditer(rf"(\.\s*)?(?<!\w)(\w+)\s*\.\s*({alternation(owners)})(?!\w)\s*(\()?",
                         masked):
        chained, receiver, target = bool(m[1]), m[2], m[3]
        line = line_of(m.start(2))
        method = enclosing(line)
        candidates, evidence = set(), "local"
        if not chained and method:
            candidates = {t for at, name, t in declared
                          if name == receiver and method["startLine"] <= at <= method["endLine"]}
        if not candidates and receiver in fields:
            # `a.parent.Target` can be any closure's captured parent; a bare `parent.Target` is
            # only the implicit-this field of the closure whose method we are standing in.
            evidence = "capturedField"
            holders = fields[receiver]
            if chained:
                candidates = set(holders.values())
            elif method and method["type"] in holders:
                candidates = {holders[method["type"]]}
        candidates &= owners[target]
        if not candidates:
            continue
        uses.append({
            "kind": "call" if m[4] else "delegate",
            "line": line,
            "receiver": receiver,
            "target": target,
            "method": f"{method['type']}.{method['name']}" if method else "?",
            "evidence": evidence,
            # The likely closure type -- matched on names, not bound. None when several fit.
            "closureType": next(iter(candidates)) if len(candidates) == 1 else None,
            "candidates": sorted(candidates),
        })
    return uses


def scan_direct_calls(root: Path, types: dict) -> list[dict]:
    """Run find_member_uses over every file of a tree that declares a closure type."""
    by_file: dict[str, list] = {}
    for record in types.values():
        by_file.setdefault(record["file"], []).append(record)
    uses = []
    for rel in sorted(by_file):
        source = root / rel
        found = find_member_uses(source.read_text(encoding="utf-8-sig"), by_file[rel],
                                 pl.source_analysis("methods", source))
        for use in found:
            use["file"] = rel
        uses.extend(found)
    return uses


USE_ROWS = [
    ("directCalls", "explicit calls on a closure instance (heuristic)"),
    ("delegateUses", "closure methods used as a delegate (heuristic)"),
    ("ambiguousUses", "  ...of either, with more than one candidate type"),
]


def summarize_uses(uses: list) -> dict:
    return {
        "directCalls": sum(u["kind"] == "call" for u in uses),
        "delegateUses": sum(u["kind"] == "delegate" for u in uses),
        "ambiguousUses": sum(u["closureType"] is None for u in uses),
    }


def matches(record: dict, bucket: str) -> bool:
    """The two causes are independent — a closure can carry residue *and* capture a parent."""
    if bucket == "residue":
        return bool(record["staticSelfRefFields"])
    if bucket == "captured":
        return bool(record["capturedClosureFields"])
    if bucket == "plain":
        return not record["staticSelfRefFields"] and not record["capturedClosureFields"]
    return True


def summarize(name: str, types: dict, sites: list) -> dict:
    counts = Counter()
    for t in types.values():
        for bucket in ("residue", "captured", "plain"):
            if matches(t, bucket):
                counts[bucket] += 1

    named = {bucket: {t["name"] for t in types.values() if matches(t, bucket)}
             for bucket in ("residue", "captured", "plain")}
    site_counts = Counter()
    for site in sites:
        for bucket in ("residue", "captured", "plain"):
            if site["closureType"] in named[bucket]:
                site_counts[bucket] += 1

    return {
        "sample": name,
        "closureTypes": len(types),
        "closureTypesResidue": counts["residue"],
        "closureTypesCaptured": counts["captured"],
        "closureTypesPlain": counts["plain"],
        "constructionSites": len(sites),
        "sitesResidue": site_counts["residue"],
        "sitesCaptured": site_counts["captured"],
        "sitesPlain": site_counts["plain"],
    }


ROWS = [
    ("closureTypes", "closure types still present"),
    ("closureTypesResidue", "  ...carrying obfuscator residue (de4dot's to fix)"),
    ("closureTypesCaptured", "  ...capturing a parent closure (decompiler limit)"),
    ("closureTypesPlain", "  ...neither"),
    ("constructionSites", "explicit construction sites"),
    ("sitesResidue", "  ...of a residue-carrying closure"),
    ("sitesCaptured", "  ...of a parent-capturing closure"),
    ("sitesPlain", "  ...of neither"),
]


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__,
                                     formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--dir", default="export", help="tree to scan (default: export)")
    parser.add_argument("--sample", action="append",
                        help="sample subdirectory (repeatable; default: all)")
    parser.add_argument("--list", choices=["residue", "captured", "plain", "all"],
                        help="also list the affected closure types and their construction sites")
    parser.add_argument("--direct-calls", action="store_true",
                        help="also list explicit calls on closure instances versus use of their "
                             "methods as delegates (lexical heuristic; see above)")
    parser.add_argument("--json", type=Path, help="write the full per-sample result here")
    args = parser.parse_args()

    root = ROOT / args.dir
    if not root.is_dir():
        sys.exit(f"error: no such directory: {root}")

    samples = args.sample or sorted(p.name for p in root.iterdir() if p.is_dir())
    results, detail = [], {}
    for name in samples:
        tree = root / name
        if not tree.is_dir():
            sys.exit(f"error: no such sample tree: {tree}")
        types, sites = scan_tree(tree)
        results.append(summarize(name, types, sites))
        detail[name] = {"types": types, "sites": sites}
        if args.direct_calls:
            detail[name]["uses"] = scan_direct_calls(tree, types)
            results[-1].update(summarize_uses(detail[name]["uses"]), uses=detail[name]["uses"])

    rows = ROWS + (USE_ROWS if args.direct_calls else [])

    for result in results:
        print(f"\n=== closures: {result['sample']} ===")
        for key, label in rows:
            print(f"  {label:<48} {result[key]:>6}")

    if args.list:
        for name in samples:
            types, sites = detail[name]["types"], detail[name]["sites"]
            wanted = {t["name"] for t in types.values()
                      if args.list == "all" or matches(t, args.list)}
            if not wanted:
                continue
            print(f"\n--- {name}: {args.list} closures")
            for key in sorted(types):
                t = types[key]
                if t["name"] not in wanted:
                    continue
                captured = ", ".join(f"{f['field']}:{f['type']}" for f in t["capturedClosureFields"])
                print(f"  {t['file']}:{t['line']} {t['name']}  "
                      f"fields={t['instanceFields']} "
                      f"residue={t['staticSelfRefFields'] or '-'} "
                      f"captures={captured or '-'} "
                      f"targets={','.join(t['delegateTargets']) or '-'}")
            for site in sites:
                if site["closureType"] in wanted:
                    print(f"    site {site['file']}:{site['line']} in {site['method']}()"
                          f" -> {site['closureType']}")

    if args.direct_calls:
        for name in samples:
            uses = detail[name]["uses"]
            if not uses:
                continue
            print(f"\n--- {name}: closure method references (receiver matched by name, not bound)")
            for use in sorted(uses, key=lambda u: (u["kind"], u["file"], u["line"])):
                likely = use["closureType"] or "ambiguous: " + " | ".join(use["candidates"])
                print(f"  {use['kind']:<8} {use['file']}:{use['line']} in {use['method']}()"
                      f"  {use['receiver']}.{use['target']}  likely {likely}"
                      f" ({use['evidence']})")

    total = {key: sum(r[key] for r in results) for key, _ in rows}
    print("\n=== total ===")
    for key, label in rows:
        print(f"  {label:<48} {total[key]:>6}")

    if args.json:
        args.json.write_text(json.dumps(results, indent=2), encoding="utf-8")
        print(f"\nwrote {args.json}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
