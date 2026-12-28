#!/usr/bin/env python3
"""Read-only classifier for residual while(true)/switch state machines in exports."""

import argparse
import json
import sys
import tempfile
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pipeline as pl  # noqa: E402
import typecheck_package as check  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent


def scan_file(path: Path, *, details=False):
    """Return conservative Roslyn-derived state-machine classifications for one C# file."""
    return [
        (
            record["verdict"],
            record["method"],
            record["whileLine"],
            record["variable"],
            record["seed"],
            record["path"],
        ) + ((record["retriesUnmatched"],) if details else ())
        for record in pl.source_analysis("state-machines", path)
    ]


def scan_closed(assembly, sources, refs):
    with tempfile.TemporaryDirectory() as folder:
        manifest = Path(folder) / "sources.json"
        manifest.write_text(json.dumps(dict(assembly=assembly, sources=sources, references=refs)),
                            encoding="utf-8")
        return pl.source_analysis("closed-loops", manifest)


def excess(rows, other):
    def key(row):
        return row["file"], row["method"], row["fingerprint"]
    remaining = Counter(map(key, other))
    for row in rows:
        if remaining[key(row)]:
            remaining[key(row)] -= 1
        else:
            yield row


def compare_closed(rev, output, baseline=None):
    if baseline:
        if output and (output.resolve() == baseline.resolve() or
                       (output.exists() and output.samefile(baseline))):
            sys.exit("error: choose a different output to preserve the baseline")
        saved = json.loads(baseline.read_text(encoding="utf-8"))["assemblies"]
        after = check.read_export()
        if not saved or saved.keys() != after.keys():
            sys.exit("error: baseline and export assembly sets differ or are empty")
        origin = {"baselineReport": str(baseline)}
    else:
        commit, before, after = check.export_pair(rev)
        origin = {"commit": commit}
    refs = list(map(str, check.collect_refs()))
    results = {}
    for assembly in sorted(after):
        old = saved[assembly]["current"] if baseline else scan_closed(assembly, before[assembly], refs)
        new = scan_closed(assembly, after[assembly], refs)
        added = list(excess(new, old))
        removed = list(excess(old, new))
        results[assembly] = dict(baseline=len(old), current=new, added=added, removed=removed)
        print(f"{assembly}: {len(old)} -> {len(new)} closed loops (+{len(added)} -{len(removed)})")
        for row in added:
            print(f"  {row['file']}:{row['line']} {row['method']}")
    if output:
        output.write_text(json.dumps(dict(origin, assemblies=results), indent=2) + "\n",
                          encoding="utf-8")
    return int(any(r["added"] for r in results.values()))


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dir", default="export", help="tree to scan (default: export)")
    parser.add_argument("--show", choices=["LOOPS", "TERMINATES", "UNKNOWN", "ALL"])
    comparison = parser.add_mutually_exclusive_group()
    comparison.add_argument("--closed-against", metavar="REV",
                        help="compare loops with no normal exit in export/ against a commit")
    comparison.add_argument("--closed-baseline", type=Path, metavar="REPORT",
                            help="compare against the current findings from a saved JSON report")
    parser.add_argument("--json", type=Path, help="write closed-loop findings and differences")
    args = parser.parse_args()
    if args.closed_against or args.closed_baseline:
        if args.dir != "export" or args.show:
            parser.error("closed loop comparisons cannot use --dir or --show")
        return compare_closed(args.closed_against, args.json, args.closed_baseline)
    if args.json:
        parser.error("--json requires --closed-against or --closed-baseline")

    root = ROOT / args.dir
    if not root.is_dir():
        sys.exit(f"error: no such directory: {root}")

    totals, per_assembly, listed = Counter(), {}, []
    for source in sorted(root.rglob("*.cs")):
        results = scan_file(source, details=True)
        if not results:
            continue
        assembly = source.relative_to(root).parts[0]
        per_assembly.setdefault(assembly, Counter())
        for verdict, method, line, variable, seed, path, retries in results:
            totals[verdict] += 1
            per_assembly[assembly][verdict] += 1
            if args.show in (verdict, "ALL"):
                listed.append((source, verdict, method, line, variable, seed, path, retries))

    print("=== state-machine scan ===")
    print(f"TERMINATES: {totals['TERMINATES']}")
    print(f"LOOPS:      {totals['LOOPS']}")
    print(f"UNKNOWN:    {totals['UNKNOWN']}")
    for assembly, counts in sorted(per_assembly.items()):
        print(f"  {assembly}: T={counts['TERMINATES']} L={counts['LOOPS']} U={counts['UNKNOWN']}")

    for source, verdict, method, line, variable, seed, path, retries in listed:
        warning = " (unmatched input repeats the switch)" if retries else ""
        print(f"{verdict:10} {source.relative_to(root)}:{line} {method}() "
              f"{variable}={seed} trace={' -> '.join(map(str, path or []))}{warning}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
