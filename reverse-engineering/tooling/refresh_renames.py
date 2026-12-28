#!/usr/bin/env python3
"""
Regenerate renames/<sample>.json from the current deobfuscated assemblies, keeping the names already
chosen.

Why this exists
---------------
`ilrename template` writes a skeleton with empty values, and it is the only thing that knows how to
enumerate entities and annotate them with kind, signature and token. But it writes *empty* values, so
running it over a map that already has names chosen throws those names away — and there is no
`ilrename merge`. The result is that the maps drift: they were generated once, and entities that
appeared later (members, or types de4dot only started emitting after a fix) are simply absent, so
nobody can name them because there is no key to fill in.

So: generate a fresh skeleton, then re-inject every name already chosen. A key is
`<label>#<token>`, and neither half identifies an entity alone across a de4dot change:

  * A pass that adds or removes members renumbers every Method and Field RID after it, so an old token
    usually still exists but now belongs to an unrelated member. A bare token is never matched on;
    doing so silently put names on the wrong entities.
  * Overloads share a label, so a label is only an identity when one entity of that kind carries it.

An entry is therefore carried over when its exact key survives, or else when its label is unique
among entities of the same metadata kind on both sides. Overloads are carried only when the whole
group is unchanged, because after a renumbering one overload can inherit another's exact key.

This never invents a name and never deletes one. If any chosen name or hand-written note cannot be
placed, each one is reported with the reason and that map is left untouched. Re-key the entry by hand,
or clear its value and notes, then run this again.

    python3 scripts/refresh_renames.py            # all samples, in place
    python3 scripts/refresh_renames.py -n         # show what would change
    python3 scripts/refresh_renames.py --all-members
"""

import argparse
import json
import re
import shutil
import sys
import tempfile
from collections import defaultdict
from dataclasses import dataclass, field
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import pipeline as pl  # noqa: E402
from rename_io import MapLock, replace_map  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
RENAMES = ROOT / "renames"
EXPORT = ROOT / "export"

# Map keys are `<label>#<token>`.
KEY_LINE = re.compile(r'^(\s*)"((?:[^"\\]|\\.)*)"\s*:\s*"((?:[^"\\]|\\.)*)"\s*(,?)\s*$')

# Comments `ilrename template` writes itself (Inventory.BuildTemplate, RenameMap.WriteTemplate). The
# skeleton always has current ones, so old ones are dropped; every other comment is a person's note.
GENERATED = re.compile(r"^\s*//(?:\s{5}(?:field|property|method)\s"
                       r"|\s(?:class|struct|enum|interface)\s.*\(\d+ fields, \d+ methods\)\s*$"
                       r"|\s=+ .* =+\s*$)")


def strip_comments(text: str) -> str:
    """The maps are JSONC -- ilrename annotates every entry -- so json can't read them directly."""
    return re.sub(r"^\s*//.*$", "", text, flags=re.M)


def token_of(key: str) -> str:
    """The `#<token>` half. Not an identity across de4dot runs: Method and Field RIDs get reused."""
    return key.rsplit("#", 1)[-1] if "#" in key else key


def group_of(key: str) -> tuple:
    """(metadata table, label) -- the table byte tells a field from a method of the same name."""
    label, sep, token = key.rpartition("#")
    if not sep:
        return None, key
    return token[:4].lower(), label


@dataclass
class Entry:
    key: str
    value: str
    generated: list     # ilrename's own annotations, stripped
    notes: list         # hand-written comment lines, verbatim


@dataclass
class Merge:
    text: str = ""
    total: int = 0
    named: int = 0
    by_label: int = 0
    notes: int = 0
    lost: list = field(default_factory=list)    # human-readable, one per name or note set


def parse_map(text: str) -> tuple:
    """
    -> ({key: Entry} in file order, [notes attached to no entry])

    Raises ValueError on anything the line-based reader could misread or JSON would silently collapse.
    The preamble (comments up to the first blank line) is ilrename's readme and is not returned.
    """
    pairs = json.loads(strip_comments(text), object_pairs_hook=list)
    entries, tokens, pending, preamble = {}, set(), [], True
    for line in text.splitlines():
        if line.strip().startswith("//"):
            pending.append(line)
            continue
        if not line.strip():
            if preamble:
                pending, preamble = [], False
            continue
        m = KEY_LINE.match(line)
        if not m:
            continue
        preamble = False
        key, value = (json.loads(f'"{m.group(i)}"') for i in (2, 3))
        if key in entries:
            raise ValueError(f"duplicate key {key}")
        if "#" in key:
            token = token_of(key).lower()
            if token in tokens:
                raise ValueError(f"duplicate token in {key}")
            tokens.add(token)
        entries[key] = Entry(key, value,
                             [c.strip() for c in pending if GENERATED.match(c)],
                             [c for c in pending if not GENERATED.match(c)])
        pending = []
    if [(e.key, e.value) for e in entries.values()] != [tuple(p) for p in pairs]:
        raise ValueError("entries must be one string pair per line")
    return entries, [c for c in pending if not GENERATED.match(c)]


def match_entries(old: dict, new: dict) -> tuple:
    """-> ({old key: new key}, {unmatched old key: reason}). Decides identity; see the module docs."""
    old_groups, new_groups = defaultdict(list), defaultdict(list)
    for groups, entries in ((old_groups, old), (new_groups, new)):
        for key in entries:
            groups[group_of(key)].append(key)
    new_by_token = {token_of(k).lower(): k for k in new}

    matched, unmatched = {}, {}
    for group, olds in old_groups.items():
        news = new_groups.get(group, [])
        if group[0] is None:
            unmatched.update((k, "key has no metadata token, so its kind is unknown") for k in olds)
        elif not news:
            for key in olds:
                holder = new_by_token.get(token_of(key).lower())
                unmatched[key] = "vanished: no entity of this kind has this label" + (
                    f" (its token now belongs to {holder})" if holder else "")
        elif len(olds) == len(news) == 1:
            matched[olds[0]] = news[0]
        # The signature check catches a group whose tokens coincide after one overload was removed
        # and another added.
        elif set(olds) == set(news) and all(
                not old[k].generated or not new[k].generated
                or set(new[k].generated) & set(old[k].generated) for k in olds):
            matched.update((k, k) for k in olds)
        else:
            unmatched.update((k, f"ambiguous: label shared by {len(olds)} old and {len(news)} "
                                 "current entities, and the group changed") for k in olds)
    return matched, unmatched


def merge_maps(old_text: str, skeleton_text: str) -> Merge:
    """Carry names and notes from an existing map into a fresh skeleton. Pure; writes nothing."""
    old, loose = parse_map(old_text)
    new, _ = parse_map(skeleton_text)
    matched, unmatched = match_entries(old, new)
    source = {new_key: old[old_key] for old_key, new_key in matched.items()}

    result = Merge(total=len(new))
    for key, reason in unmatched.items():
        entry = old[key]
        if entry.value:
            result.lost.append(f"name {key} = {entry.value!r}: {reason}")
        if entry.notes:
            result.lost.append(f"{len(entry.notes)} note line(s) on {key}: {reason}")
    if loose:
        result.lost.append(f"{len(loose)} note line(s) after the last entry: attached to nothing")

    out = []
    for line in skeleton_text.splitlines():
        m = KEY_LINE.match(line)
        entry = source.get(json.loads(f'"{m.group(2)}"')) if m else None
        if entry:
            out.extend(entry.notes)
            result.notes += len(entry.notes)
            if entry.value:
                indent, raw_key, _, comma = m.groups()
                line = f'{indent}"{raw_key}": {json.dumps(entry.value, ensure_ascii=False)}{comma}'
                result.named += 1
                result.by_label += entry.key not in new
        out.append(line)
    result.text = "\n".join(out) + "\n"
    return result


def refresh_map(mapfile: Path, skeleton: Path, dry_run: bool = False) -> bool:
    """Report the merge and write it if nothing would be lost. -> whether the map is fully carried."""
    with MapLock():
        return _refresh_locked(mapfile, skeleton, dry_run)


def _refresh_locked(mapfile: Path, skeleton: Path, dry_run: bool) -> bool:
    stem = mapfile.stem
    try:
        old_text = mapfile.read_text(encoding="utf-8") if mapfile.exists() else "{}"
        merge = merge_maps(old_text, skeleton.read_text(encoding="utf-8"))
    except ValueError as ex:
        print(f"{stem}: cannot merge, map left untouched: {ex}")
        return False
    print(f"{stem}: {merge.total} entries, {merge.named} named "
          f"({merge.by_label} re-keyed by label, {merge.notes} note line(s) carried), "
          f"{merge.total - merge.named} empty")
    for item in merge.lost:
        print(f"    unplaced: {item}")
    if merge.lost:
        print(f"    {len(merge.lost)} item(s) unplaced; map left untouched")
        return False
    if not dry_run:
        replace_map(mapfile, merge.text)
    return True


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__,
                                     formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("-n", "--dry-run", action="store_true", help="report, write nothing")
    parser.add_argument("--all-members", action="store_true",
                        help="include every member, not only generated-looking ones")
    parser.add_argument("--sample", action="append", help="sample stem (repeatable; default: all)")
    args = parser.parse_args()

    # pipeline owns where the tool lives, and its path carries the platform's executable suffix.
    # This used to probe for a pl.find_ilrename() that has never existed and fall back to a
    # hardcoded POSIX path, so on Windows it reported a perfectly good ilrename.exe as missing.
    ilrename = pl.ILRENAME
    if not ilrename.exists():
        sys.exit(f"error: ilrename not found at {ilrename}; reexport.py builds it")

    # Only the maps that exist. binaries/ also holds dependencies (a Harmony build, for one) which
    # are not ours to rename and would add thousands of meaningless entries if globbed blindly.
    samples = args.sample or sorted(p.stem for p in RENAMES.glob("*.json"))

    workdir = Path(tempfile.mkdtemp(prefix="refresh-renames-"))
    rc = 0
    try:
        for stem in samples:
            sample = ROOT / "binaries" / f"{stem}.dll"
            mapfile = RENAMES / f"{stem}.json"
            if not sample.exists():
                print(f"skip {stem}: {sample} not found")
                continue

            # Deobfuscate to a scratch copy. The map is generated against de4dot output, never the
            # original -- the tokens in it are the ones the deobfuscated assembly carries.
            deobf = pl.deobfuscate(sample, workdir / f"{stem}.dll", pl.find_de4dot(),
                                   desc=f"deobfuscating {stem}")
            if deobf is None:
                print(f"error: could not deobfuscate {stem}", file=sys.stderr)
                rc = 1
                continue

            skeleton = workdir / f"{stem}.template.json"
            # A map can name closures too, and a skeleton without them would leave those names unplaced.
            closures = mapfile.exists() and re.search(
                r'^\s*"[^"(]*/<>c[^"/(]*::', mapfile.read_text(encoding="utf-8"), re.M) is not None
            pl.ilrename_template(ilrename, deobf, skeleton, args.all_members, compiler_generated=closures)

            if not refresh_map(mapfile, skeleton, args.dry_run):
                rc = 1
    finally:
        shutil.rmtree(workdir, ignore_errors=True)

    if rc:
        print("\nNot every map could be refreshed. An unplaced name's entity was renamed, deleted, or is "
              "one of several overloads: re-key it by hand, or clear it, then re-run.",
              file=sys.stderr)
    return rc


if __name__ == "__main__":
    raise SystemExit(main())
