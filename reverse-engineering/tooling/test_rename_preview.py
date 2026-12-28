"""Compiler checks for proposed names against the exported source, without executing it."""
import json
from pathlib import Path
import tempfile
import unittest

import typecheck_package as check


class RenamePreview(unittest.TestCase):
    def test_nested_owners_use_previous_spelling(self):
        before = {"N.A#0x02000001": "Window", "N.A/B#0x02000002": "",
                  "N.A/B::M#0x06000001": ""}
        after = dict(zip(before, ["Window", "Dialog", "Draw"]))
        self.assertEqual(check.proposed_names(before, after),
                         {"N.Window/B": "Dialog", "N.Window/B::M": "Draw"})
        self.assertEqual(check.proposed_names(before, after, verify=True),
                         ["N.Window/Dialog", "N.Window/Dialog::Draw"])
        with self.assertRaises(ValueError):
            check.proposed_names(before, {})

    def test_verification_handles_renumbered_tokens(self):
        before = {"N.A::M#0x06000010": "Old"}
        after = {"N.A::M#0x06000009": "Draw"}
        self.assertEqual(check.proposed_names(before, after, verify=True), ["N.A::Draw"])
        with self.assertRaises(ValueError):
            check.proposed_names(before, after)
        with self.assertRaises(ValueError):
            check.proposed_names(before, {"N.A::M#0x04000009": "Draw"}, verify=True)
        before["N.A::M#0x06000011"] = "Other"
        after["N.A::M#0x06000008"] = "Other"
        with self.assertRaisesRegex(ValueError, "Ambiguous"):
            check.proposed_names(before, after, verify=True)

    def preview(self, source, names, mode="renamePreview"):
        with tempfile.TemporaryDirectory() as folder:
            manifest = Path(folder) / "input.json"
            manifest.write_text(json.dumps(dict(assembly="Test", sources={"test.cs": source},
                                                references=list(map(str, check.collect_refs())),
                                                **{mode: names})), encoding="utf8")
            return check.pl.source_analysis("diagnostics", manifest)

    def test_sdk_check_distinguishes_local_names(self):
        row, = self.preview("""
            class Local { public int VRCPhysBone; }
            class Test {
                VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone bone;
                int Read(Local a) => a.VRCPhysBone;
            }
        """, True, "sdkReferences")
        self.assertEqual(sum(row["counts"].values()), 1)
        self.assertIn("VRCPhysBone", next(iter(row["counts"])))

    def test_verify_requires_each_overload_on_the_right_owner(self):
        result, = self.preview("class C { void F(long n) {} } class D { void F(int n) {} }",
                               ["C::F", "C::F"], "verifyNames")
        self.assertEqual(result["missing"], ["C::F"])

    def test_overload_rebinding_without_compiler_errors(self):
        result, = self.preview("class C { void F(long n) {} void G(int n) {} void Run() { F(1); } }",
                               {"C::G": "F"})
        self.assertEqual(len(result["rebound"]), 1)
        self.assertIn("C.F(long)", result["rebound"][0])

    def test_nested_type_constructor_extension_and_missing_member(self):
        result, = self.preview("""
            namespace N;
            static class E { public static int G(this C.A v) => 1; }
            class C { public class A { public A() {} }
                int Run() => new A().G();
            }
        """, {"N.C/A": "Dialog", "N.E::G": "Read", "N.E::Absent": "Missing"})
        self.assertEqual(result, {"missing": ["N.E::Absent"], "rebound": []})
