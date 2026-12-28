"""Tests for carrying names between rename maps. Run with python scripts/test_refresh_renames.py."""
import contextlib
import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import refresh_renames as rr
import rename_io


class RenameWrites(unittest.TestCase):
    def test_ilrename_rejects_reused_method_token_before_writing(self):
        pl = rr.pl
        tool = pl.ensure_ilrename()
        fixture = pl.ensure_source_analysis().with_suffix(".dll")
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            template = root / "template.json"
            pl.ilrename_template(tool, fixture, template, all_members=True)
            keys = rr.parse_map(template.read_text(encoding="utf-8-sig"))[0]
            def method(name):
                return next(k for k in keys if k.startswith(f"SourceAnalysis.Program::{name}#"))
            intended = method("Diagnostics")
            reused = method("ScanMethods")
            stale = intended.rsplit("#", 1)[0] + "#" + rr.token_of(reused)
            mapping, out = root / "map.json", root / "out.dll"
            mapping.write_text(json.dumps({stale: "CheckDiagnostics"}))
            with contextlib.redirect_stderr(io.StringIO()) as log, self.assertRaises(SystemExit):
                pl.ilrename_apply(tool, fixture, out, mapping)
            self.assertIn("Skipping the mismatched entry", log.getvalue())
            self.assertFalse(out.exists())
            mapping.write_text(json.dumps({intended: "CheckDiagnostics"}))
            pl.ilrename_apply(tool, fixture, out, mapping)
            pl.ilrename_template(tool, out, template, all_members=True)
            keys = rr.parse_map(template.read_text(encoding="utf-8-sig"))[0]
            self.assertEqual(method("ScanMethods"), reused)
            self.assertEqual(rr.token_of(method("CheckDiagnostics")), rr.token_of(intended))

    def test_failed_replace_keeps_original_and_cleans_temp(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "Map.json"
            path.write_text("original")
            with patch.object(rename_io.os, "replace", side_effect=PermissionError):
                with self.assertRaises(PermissionError):
                    rename_io.replace_map(path, "replacement")
            self.assertEqual(path.read_text(), "original")
            self.assertEqual(list(path.parent.iterdir()), [path])

    def test_contention_waits_without_writing_locked_byte(self):
        with tempfile.TemporaryDirectory() as folder:
            lock = Path(folder) / "lock"
            lock.write_bytes(b"x")
            with patch.object(rename_io, "LOCK", lock), patch.object(
                    rename_io, "_lock", side_effect=[BlockingIOError(), None]) as acquire, \
                    patch.object(rename_io, "_unlock"):
                with rename_io.MapLock(quiet=True):
                    self.assertEqual(lock.read_bytes(), b"x")
                self.assertEqual([c.kwargs["blocking"] for c in acquire.call_args_list], [False, True])


def make(*entries, tail=()):
    """A map in ilrename's layout from (key, value, *comments) tuples."""
    lines = ["{", "  // Rename map for Sample.", "", "  // ======== N ========"]
    for i, (key, value, *comments) in enumerate(entries):
        lines += [f"  // {c}" for c in comments]
        lines.append(f'  "{key}": "{value}"' + ("," if i < len(entries) - 1 else ""))
    return "\n".join([*lines, *tail, "}"]) + "\n"


def values(merge):
    return {k: v for k, v in json.loads(rr.strip_comments(merge.text)).items() if v}


class Merge(unittest.TestCase):
    def test_exact_key(self):
        m = rr.merge_maps(make(("A::x#0x06000001", "Draw")), make(("A::x#0x06000001", "")))
        self.assertEqual(values(m), {"A::x#0x06000001": "Draw"})
        self.assertEqual((m.named, m.by_label, m.lost), (1, 0, []))

    def test_renumbering_follows_the_label_not_the_reused_token(self):
        old = make(("A::x#0x06000001", ""), ("A::y#0x06000002", "Why"), ("A::z#0x06000003", "Zed"))
        new = make(("A::y#0x06000001", ""), ("A::z#0x06000002", ""), ("A::w#0x06000003", ""))
        m = rr.merge_maps(old, new)
        self.assertEqual(values(m), {"A::y#0x06000001": "Why", "A::z#0x06000002": "Zed"})
        self.assertEqual((m.by_label, m.lost), (2, []))

    def test_vanished_label_is_lost_even_though_its_token_is_reused(self):
        m = rr.merge_maps(make(("A::x#0x06000001", "Draw")), make(("A::w#0x06000001", "")))
        self.assertEqual(values(m), {})
        self.assertEqual(len(m.lost), 1)
        self.assertIn("vanished", m.lost[0])
        self.assertIn("A::w#0x06000001", m.lost[0])

    def test_kind_separates_equal_labels(self):
        old = make(("A::x#0x04000001", "count"), ("A::x#0x06000001", "Count"))
        new = make(("A::x#0x04000005", ""), ("A::x#0x06000009", ""))
        self.assertEqual(values(rr.merge_maps(old, new)),
                         {"A::x#0x04000005": "count", "A::x#0x06000009": "Count"})
        m = rr.merge_maps(make(("A::x#0x04000001", "count")), make(("A::x#0x06000001", "")))
        self.assertEqual((values(m), len(m.lost)), ({}, 1))

    def test_unchanged_overloads_are_kept(self):
        old = make(("A::x#0x06000001", "", "    method Void x()"),
                   ("A::x#0x06000002", "Draw", "    method Void x(Int32)"))
        m = rr.merge_maps(old, old.replace("Draw", ""))
        self.assertEqual((values(m), m.lost), ({"A::x#0x06000002": "Draw"}, []))

    def test_shifted_overloads_are_ambiguous_despite_an_exact_key(self):
        old = make(("A::x#0x06000001", "One"), ("A::x#0x06000002", "Two"))
        new = make(("A::x#0x06000002", ""), ("A::x#0x06000003", ""))
        m = rr.merge_maps(old, new)
        self.assertEqual((values(m), len(m.lost)), ({}, 2))
        self.assertTrue(all("ambiguous" in x for x in m.lost))

    def test_overload_added_or_removed_is_ambiguous(self):
        one = make(("A::x#0x06000001", "One"))
        two = make(("A::x#0x06000001", "One"), ("A::x#0x06000002", ""))
        for old, new in ((one, two), (two, one)):
            m = rr.merge_maps(old, new.replace("One", ""))
            self.assertEqual((values(m), len(m.lost)), ({}, 1))

    def test_same_overload_tokens_with_other_signatures_are_ambiguous(self):
        old = make(("A::x#0x06000001", "One", "    method Void x(Int32)"),
                   ("A::x#0x06000002", "Two", "    method Void x(String)"))
        new = make(("A::x#0x06000001", "", "    method Void x(String)"),
                   ("A::x#0x06000002", "", "    method Void x(Boolean)"))
        m = rr.merge_maps(old, new)
        self.assertEqual((values(m), len(m.lost)), ({}, 2))

    def test_key_without_token_is_reported(self):
        m = rr.merge_maps(make(("A::x", "Draw")), make(("A::x#0x06000001", "")))
        self.assertEqual((values(m), len(m.lost)), ({}, 1))

    def test_unnamed_entries_without_notes_are_not_losses(self):
        m = rr.merge_maps(make(("A::x#0x06000001", "")), make(("A::w#0x06000001", "")))
        self.assertEqual(m.lost, [])

    def test_notes_follow_the_label_and_stale_annotations_do_not(self):
        old = make(("A::x#0x06000001", "", "    method Void old()", "    method Void x()", "why x"),
                   ("B#0x02000001", "Bee", "class B  (1 fields, 2 methods)", "class of its own"))
        new = make(("A::w#0x06000001", "", "    method Void w()"),
                   ("A::x#0x06000002", "", "    method Void x()"),
                   ("B#0x02000001", "", "class B  (3 fields, 2 methods)"))
        m = rr.merge_maps(old, new)
        entries, _ = rr.parse_map(m.text)
        self.assertEqual(entries["A::w#0x06000001"].notes, [])
        self.assertEqual(entries["A::x#0x06000002"].notes, ["  // why x"])
        self.assertEqual(entries["B#0x02000001"].notes, ["  // class of its own"])
        self.assertNotIn("old()", m.text)
        self.assertNotIn("1 fields", m.text)
        self.assertEqual((m.notes, m.lost), (2, []))
        self.assertEqual(rr.merge_maps(m.text, new).text, m.text)

    def test_note_separated_by_a_blank_line_is_kept(self):
        old = make(("A#0x02000001", "")).replace('  "A#', '  // why\n\n  "A#')
        self.assertIn("// why", rr.merge_maps(old, make(("A#0x02000001", ""))).text)

    def test_unplaceable_notes_are_lost_without_a_name(self):
        new = make(("A::w#0x06000001", ""))
        self.assertEqual(len(rr.merge_maps(make(("A::x#0x06000001", "", "why x")), new).lost), 1)
        old = make(("A::w#0x06000001", ""), tail=["  // trailing"])
        self.assertEqual(len(rr.merge_maps(old, new).lost), 1)

    def test_malformed_maps_are_refused(self):
        for text in (make(("A#0x02000001", "X"), ("A#0x02000001", "Y")),
                     make(("A#0x02000001", "X"), ("B#0x02000001", "Y")),
                     '{"A#0x02000001": "X", "B#0x02000002": "Y"}'):
            with self.assertRaises(ValueError):
                rr.parse_map(text)


class Write(unittest.TestCase):
    def refresh(self, old, new, **kwargs):
        with tempfile.TemporaryDirectory() as tmp:
            mapfile, skeleton = Path(tmp) / "Sample.json", Path(tmp) / "skeleton.json"
            if old is not None:
                mapfile.write_text(old, encoding="utf-8")
            skeleton.write_text(new, encoding="utf-8")
            with contextlib.redirect_stdout(io.StringIO()) as out:
                ok = rr.refresh_map(mapfile, skeleton, **kwargs)
            text = mapfile.read_text(encoding="utf-8") if mapfile.exists() else None
            return ok, text, out.getvalue()

    def test_clean_merge_is_written_unless_dry_run(self):
        old, new = make(("A::x#0x06000001", "Draw")), make(("A::x#0x06000002", ""))
        ok, text, _ = self.refresh(old, new)
        self.assertEqual((ok, text), (True, make(("A::x#0x06000002", "Draw"))))
        self.assertEqual(self.refresh(old, new, dry_run=True)[:2], (True, old))

    def test_missing_map_is_created(self):
        new = make(("A#0x02000001", ""))
        self.assertEqual(self.refresh(None, new)[:2], (True, new))

    def test_losses_and_malformed_maps_leave_the_file_untouched(self):
        for old in (make(("A::x#0x06000001", "Draw"), ("A::x#0x06000002", "")),
                    make(("A::gone#0x06000001", "Draw")),
                    make(("A#0x02000001", "X"), ("A#0x02000001", "Y"))):
            ok, text, out = self.refresh(old, make(("A::x#0x06000001", "")))
            self.assertEqual((ok, text), (False, old))
            self.assertIn("untouched", out)


if __name__ == "__main__":
    unittest.main()
