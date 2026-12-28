#!/usr/bin/env python3
"""
Which methods a commit actually changed in the decompiled tree.

Why this exists
---------------
Reviewing a re-export means reviewing *methods*, and neither of the obvious shortcuts gives you the
right set. Filenames are far too coarse — one file holds hundreds of methods and a 248-line diff may
touch three. The rejection log is worse than coarse, it is a different question entirely: a de4dot
change resolves methods that were never rejected, so a review scoped to the rejection set silently
skips them. That gap is exactly how a large green-gated export gets accepted with an unreviewed
semantic change in it.

So: take the commit's own diff, map every changed line on the new side to the method that encloses
it, and report the union. A method appears if and only if a hunk landed inside it. Line-to-method
mapping comes from the Roslyn helper (`methods`), not a brace scan, so partial classes, nested types
and expression-bodied members are handled by a parser rather than a guess.

    python3 scripts/changed_methods.py de190c6
    python3 scripts/changed_methods.py de190c6 --json /tmp/changed.json
    python3 scripts/changed_methods.py HEAD --working-tree --json work/export-review.json
"""

import argparse
import json
import re
import subprocess
import sys
import tempfile
from collections import defaultdict
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pipeline as pl  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent


# Every diff is forced to plain unified text: a .cs file git sniffs as binary (UTF-16, a stray NUL)
# or routes through an external diff/textconv would otherwise yield no hunks and silently vanish.
DIFF = ["diff", "--no-renames", "--no-ext-diff", "--no-textconv", "--no-color", "--text"]
HUNK = re.compile(r"^@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@")


def git(*args: str, literal: bool = False, ok: tuple[int, ...] = (0,), cwd: Path | None = None) -> bytes:
    """Run git and return raw stdout. `literal` stops a path like `A[1].cs` acting as a glob."""
    cmd = ["git", *(["--literal-pathspecs"] if literal else []), *args]
    result = subprocess.run(cmd, cwd=cwd or ROOT, capture_output=True)
    if result.returncode not in ok:
        raise subprocess.CalledProcessError(result.returncode, cmd, result.stdout, result.stderr)
    return result.stdout


def paths(raw: bytes) -> list[str]:
    """Split `-z` output. Without -z git C-quotes non-ASCII names ("\303\234.cs"), which never
    end in .cs and never name a real file."""
    return [p.decode("utf-8", "surrogateescape") for p in raw.split(b"\0") if p]


def changed_files(revs: list[str], subtree: str) -> list[str]:
    out = git(*DIFF, "--relative", "--name-only", "-z", *revs, "--", subtree)
    return [p for p in paths(out) if p.endswith(".cs")]


def untracked_files(subtree: str) -> list[str]:
    """Files git does not track (and does not ignore). `git diff <rev>` never lists these, yet a
    regeneration that adds a class produces exactly such a file."""
    out = git("ls-files", "--others", "--exclude-standard", "-z", "--", subtree)
    return [p for p in paths(out) if p.endswith(".cs")]


def parse_hunks(diff: bytes) -> tuple[set[int], set[int]]:
    """(lines, gaps) on the NEW side of a --unified=0 diff.

    `lines` are added or modified. A deletion-only hunk has no new-side line at all: `+N,0` says
    the removed text sat between new lines N and N+1. That gap N is kept apart from `lines`, since
    line N itself is unchanged and is often the closing brace of an unrelated method.
    """
    lines: set[int] = set()
    gaps: set[int] = set()
    for line in diff.decode("utf-8", "replace").splitlines():
        match = HUNK.match(line)
        if not match:
            continue
        start, count = int(match[1]), int(match[2] or 1)
        if count:
            lines.update(range(start, start + count))
        else:
            gaps.add(start)
    return lines, gaps


def changed_hunks(revs: list[str], path: str) -> tuple[set[int], set[int]]:
    return parse_hunks(git(*DIFF, "--unified=0", *revs, "--", path, literal=True))


def changed_lines(revs: list[str], path: str) -> set[int]:
    """Line numbers on the NEW side that the commit added or modified."""
    return changed_hunks(revs, path)[0]


def untracked_hunks(old: bytes | None, source: bytes, tmp: Path) -> tuple[set[int], set[int]]:
    """Hunks for a file the index does not know. Absent from the base it is new, so every line
    counts; present in the base (`git rm --cached`, then regenerated) it is diffed blob to file."""
    if old is None:
        return set(range(1, len(source.splitlines()) + 1)), set()
    (tmp / "base").write_bytes(old)
    (tmp / "work").write_bytes(source)
    # No index means no line-ending normalisation either, hence --ignore-cr-at-eol.
    return parse_hunks(git(*DIFF, "--no-index", "--unified=0", "--ignore-cr-at-eol",
                           "base", "work", ok=(0, 1), cwd=tmp))


def read_source(rel, rev):
    if rev is None:
        path = ROOT / rel
        return path.read_bytes() if path.is_file() else None
    if git("ls-tree", "-z", rev, "--", rel, literal=True):
        return git("show", f"{rev}:./{rel}")
    return None


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__,
                                     formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("rev", help="commit to inspect (its diff against its parent)")
    parser.add_argument("--working-tree", action="store_true",
                        help="compare the working tree (tracked and untracked files) against rev, "
                             "including missing method names")
    parser.add_argument("--subtree", default="export", help="tree to restrict to (default: export)")
    parser.add_argument("--json", type=Path, help="write the full result here")
    args = parser.parse_args()

    # A non-ASCII path must not kill the report on a console whose code page lacks the character.
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(errors="backslashreplace")

    args.rev = git("rev-parse", "--verify", "--end-of-options",
                   args.rev + "^{commit}").decode().strip()
    revs = [args.rev] if args.working_tree else [args.rev + "^", args.rev]
    untracked = set(untracked_files(args.subtree)) if args.working_tree else set()
    files = sorted(set(changed_files(revs, args.subtree)) | untracked)
    if not files:
        sys.exit(f"error: {args.rev} changed no .cs files under {args.subtree}/")

    results = []
    by_sample: dict[str, list] = defaultdict(list)

    def report(entry):
        results.append(entry)
        by_sample[entry["sample"]].append(entry)

    for rel in files:
        sample = Path(rel).relative_to(args.subtree).parts[0]
        source = read_source(rel, None if args.working_tree else args.rev)
        if source is None:
            report({"file": rel, "method": "<file deleted>", "type": "", "sample": sample})
            continue
        old = read_source(rel, args.rev) if args.working_tree else None
        with tempfile.TemporaryDirectory() as tmp:
            if rel in untracked:
                touched, gaps = untracked_hunks(old, source, Path(tmp))
            else:
                touched, gaps = changed_hunks(revs, rel)
            path = Path(tmp) / Path(rel).name
            path.write_bytes(source)
            methods = pl.source_analysis("methods", path)
            if old is not None:
                path.write_bytes(old)
                present = {(m["type"], m["name"]) for m in methods}
                for m in pl.source_analysis("methods", path):
                    if (m["type"], m["name"]) in present:
                        continue
                    # A name the base had and the new source lacks. Not a changed method: the
                    # line range is the BASE file's, and nothing on the new side corresponds.
                    report({"sample": sample, "file": rel, "type": m["type"], "method": m["name"],
                            "startLine": m["startLine"], "endLine": m["endLine"], "side": "base"})

        def encloses(m, n, gap=False):
            # A deletion sits between lines n and n+1; only a method spanning both contains it.
            return m["startLine"] <= n and n + gap <= m["endLine"]

        for m in methods:
            if any(encloses(m, n) for n in touched) or any(encloses(m, n, True) for n in gaps):
                report({"sample": sample, "file": rel, "type": m["type"], "method": m["name"],
                        "startLine": m["startLine"], "endLine": m["endLine"]})
        # Lines outside every method (fields, type headers) still need surfacing -- an unexplained
        # change is the thing this is meant to prevent. Same for a deletion no method encloses,
        # which is what a removed method, field or type leaves behind.
        outside = sorted(n for n in touched if not any(encloses(m, n) for m in methods))
        deleted = sorted(n for n in gaps if not any(encloses(m, n, True) for m in methods))
        if outside or deleted:
            entry = {"sample": sample, "file": rel, "type": "", "method": "<outside any method>",
                     "lines": outside[:20]}
            if deleted:
                entry["deletedAfter"] = deleted[:20]
            report(entry)

    for sample in sorted(by_sample):
        print(f"\n=== {sample}")
        for e in by_sample[sample]:
            where = f"{e['file'].split('/')[-1]}"
            if e.get("side") == "base":
                print(f"  {where}: absent name {e['type']}::{e['method']} (base line {e['startLine']})")
            elif e["method"] == "<file deleted>":
                print(f"  {e['file']}: deleted")
            elif e["method"] == "<outside any method>":
                if e["lines"]:
                    print(f"  {where}: CHANGED OUTSIDE ANY METHOD at lines {e['lines']}")
                if e.get("deletedAfter"):
                    print(f"  {where}: DELETED OUTSIDE ANY METHOD after lines {e['deletedAfter']}")
            else:
                print(f"  {where}: {e['type']}::{e['method']}  (lines {e['startLine']}-{e['endLine']})")

    absent = sum(1 for r in results if r.get("side") == "base")
    total = sum(1 for r in results if not r["method"].startswith("<")) - absent
    print(f"\n{total} changed method(s) across {len(files)} file(s)")
    if absent:
        print(f"{absent} absent name(s): in {args.rev[:7]}, missing from the working tree")
    if args.json:
        args.json.write_text(json.dumps(results, indent=2), encoding="utf-8")
        print(f"wrote {args.json}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
