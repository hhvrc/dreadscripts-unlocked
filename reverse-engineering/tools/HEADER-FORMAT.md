# File header format

Every `.cs` file in this package opens with a comment block recording where its
contents came from in `reverse-engineering/export/` and what was decided during the port. The
format below is what `reverse-engineering/tools/check-headers.py` enforces.

The point of the strictness is that the header is *machine-checkable*. Two
reconciliations of parallel ports have already turned on being able to ask "which
decompiled member does this correspond to" mechanically, and both were slowed by
headers that answered that question in six different spellings.

## Shape

```
// Reconstructed from: <decompiled path>
//   <additional decompiled path>            (repeat as needed, indented)
//
// <MAP entries>
//
// Line numbers are relative to the decompiled snapshot at the time of the port;
// the member names are the durable reference.
//
// <named sections, any order, all optional>
//
// Audit status: <VERIFIED|PARTIAL|LOCAL|UNAUDITED> -- <note>
```

`Reconstructed from:` must be the first line, and `Audit status:` the last.
Everything between is optional but must match one of the forms below.

## MAP entries

One line per decompiled member the file is responsible for. Five forms, and no
others. All are indented three spaces.

```
//   <decompiled name> -> <ported name>, line <N>
//   <decompiled name> -> <ported name>, lines <N>-<M>
//   <decompiled name> -> <ported name>, line <N>, in <file.cs>
//   <decompiled name> -> NOT PORTED, line <N> -- <reason>
//   <decompiled name> -> <ported name>
```

What separates the fifth form from the first four is that it carries **no line
number**. That is the whole rule: an entry with a line number stands on its own
and is checked against `reverse-engineering/export/`; an entry without one is a sub-entry, and
belongs to whatever introduced the block it sits in.

- **`line <N>`** — the member is declared in *this* file. The checker verifies
  that a member of that name actually exists here; a header claiming a member the
  file does not declare is an error, not a note.
- **`lines <N>-<M>`** — same, for a nested type or a region spanning a range.
- **`, in <file.cs>`** — this decompiled member was ported, but into another file.
  Use this for cross-references instead of prose, so the checker can confirm the
  target declares it and that exactly one file claims each decompiled member.
- **`NOT PORTED`** — deliberately absent. The reason is required. Use this rather
  than silently omitting the member, so that "unported" and "overlooked" stay
  distinguishable.
- **no line number** — a sub-entry: a field, local or parameter belonging to
  whatever the block is about. A nested class gets one entry with its line range
  followed by a sub-entry per field; a recovered parameter list gets a paragraph
  ending in `:` followed by a sub-entry per parameter. Sub-entries name nothing
  the checker can locate in `reverse-engineering/export/`, so they are not checked — which is
  also why they must not carry a line number. If a member deserves a line number,
  it is a top-level entry.

  A sub-entry run must be introduced by either a top-level entry or a prose line
  ending in `:`. A stray arrow line with no line number and no introducer is an
  error, because that is indistinguishable from a top-level entry whose line
  number was forgotten.

Two shorthands are allowed in the `<ported name>` column:

- `same` or `unchanged` — the ported identifier equals the decompiled one.
- a prose descriptor for things that are not a plain identifier: `this[string]`,
  `the styles accessor`, `lifted to a top-level type`, `dissolved into <member>`.
  The checker does not verify these, so prefer a real name where one exists.

`<decompiled name>` is the identifier the member had in `reverse-engineering/export/` **at the
time this file was ported**. It is deliberately not required to still match: once
a name is chosen it gets written back into the rename maps, and the next
re-snapshot shows the member under its new, English name. Refreshing every left
column after every re-export would be permanent churn for no gain, and would
break the join below, which older notes and commit messages are written against.

So: treat the left column as a stable historical key, not a live pointer. If you
need to find the member in the current snapshot and the name has moved, the
rename maps resolve it — obfuscated name in the key, current name in the value.

It is the join key: every `(decompiled file, line)` must be claimed exactly once
across the package. Duplicate claims are how a member ported twice under two
different names gets caught — the C# compiler cannot see those.

`<ported name>` may carry a signature when overloads need distinguishing:
`Button(Rect, string, GUIStyle)`. Keep it to the parameter types.

## Named sections

Optional. Each opens with its exact heading on its own comment line:

| heading | for |
|---|---|
| `PARTIAL PORT` | what is left out and the blocker for each |
| `DELIBERATE DEVIATION` | where the port knowingly differs from the shipped build |
| `SHIPPED BUG` | behaviour reproduced because the original had it |
| `DEOBF-BUG` | a defect introduced by the decompiler, corrected here |
| `NOT PORTED` | a region dropped wholesale, with the reason |
| `2019 vs 2022` | divergence between the two ADOverhaul builds |
| `NOTES` | anything else |

Prose inside a section is free-form. Prose must live in a section — a bare
paragraph between MAP entries is an error, because it is how the arrow lines that
broke earlier tooling got introduced.

## Audit status

```
// Audit status: VERIFIED -- every statement below was transcribed from the region above
// Audit status: PARTIAL -- <what was checked and what was not>
// Audit status: LOCAL -- <what was reviewed and which tests cover it>
// Audit status: UNAUDITED
```

`VERIFIED` asserts the file was diffed against `export/`. Do not write it
otherwise.

`LOCAL` is for a file that is entirely our own code, with nothing in `export/` to
compare it with. Search the exports before using it. Such a file has no MAP entries,
and `check-headers.py` reports an error if it has any. A file that mixes ported and
local code is `VERIFIED` or `PARTIAL`, judged by its ported part. Its note must name the
local code, because `VERIFIED` does not cover it. An open question about our own code
belongs in the note and does not make the file `PARTIAL`. A question that could show an
unrecorded difference from the original does. `LOCAL` does not say that the code is
correct, so the note must say what was checked.

## Line numbers after a re-snapshot

`reverse-engineering/export/` was re-snapshotted in `561e9ec`, which renumbered every file and
renamed some obfuscated members. The headers written before it were swept onto the new numbering in
one pass, with the left column left as it was (see above for why).

A re-snapshot will move numbers again. `port-coverage.py` reports a claim whose line no longer lands
on a declaration as `stale`, per export file. That count is 0 after the sweep, so any nonzero value
is new drift to fix, not old debt.

The 2026-12-28 refresh moved the MAP entries again. Line numbers in prose and audit notes were left
alone and refer to the export at the time they were written.
