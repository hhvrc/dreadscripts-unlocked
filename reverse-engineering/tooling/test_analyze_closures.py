"""Tests for analyze_closures.py --direct-calls against synthetic decompiled sources.

Run with python scripts/test_analyze_closures.py. The Roslyn helper is never started: the
closureType and method-span records it would emit are written out by hand next to each source.
"""
import contextlib
import io
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

import analyze_closures

OUTER = "_003C_003Ec__DisplayClass1_0"
INNER = "_003C_003Ec__DisplayClass1_1"
OTHER = "_003C_003Ec__DisplayClass2_0"


def closure(name: str, *targets: str, captures: dict | None = None) -> dict:
    return {"kind": "closureType", "name": name, "line": 1, "instanceFields": 0,
            "staticSelfRefFields": [],
            "capturedClosureFields": [{"field": f, "type": t} for f, t in (captures or {}).items()],
            "delegateTargets": list(targets)}


def span(owner: str, name: str, start: int, end: int) -> dict:
    return {"type": owner, "name": name, "startLine": start, "endLine": end}


def uses(source: str, types: list, methods: list) -> list:
    found = analyze_closures.find_member_uses(source, types, methods)
    return [(u["kind"], u["line"], u["receiver"], u["target"], u["closureType"]) for u in found]


class FindMemberUses(unittest.TestCase):
    def test_call_and_delegate_use_are_told_apart(self):
        source = (f"void Run()\n{{\n"
                  f"    {OUTER} locals = new {OUTER}();\n"
                  f"    locals.Apply(1);\n"
                  f"    Register(locals.Apply);\n"
                  f"    handler += new Action(locals.Other);\n"
                  f"}}\n")
        self.assertEqual(uses(source, [closure(OUTER, "Apply", "Other")], [span("C", "Run", 1, 7)]), [
            ("call", 4, "locals", "Apply", OUTER),
            ("delegate", 5, "locals", "Apply", OUTER),
            ("delegate", 6, "locals", "Other", OUTER),
        ])

    def test_a_struct_closure_declared_with_default_or_as_ref_parameter_counts(self):
        source = (f"void Run(ref {OUTER} outer)\n{{\n"
                  f"    {INNER} inner = default({INNER});\n"
                  f"    outer.Apply();\n"
                  f"    inner.Step ();\n"
                  f"}}\n")
        types = [closure(OUTER, "Apply"), closure(INNER, "Step")]
        self.assertEqual(uses(source, types, [span("C", "Run", 1, 6)]), [
            ("call", 4, "outer", "Apply", OUTER),
            ("call", 5, "inner", "Step", INNER),
        ])

    def test_same_method_name_on_an_unrelated_receiver_is_not_reported(self):
        # A de4dot-renamed target like method_0 is not distinctive; the receiver has to be
        # declared with the closure type in the same method.
        source = (f"void Run()\n{{\n"
                  f"    {OUTER} locals = new {OUTER}();\n"
                  f"    service.Apply(1);\n"
                  f"    this.Apply(2);\n"
                  f"}}\n"
                  f"void Elsewhere()\n{{\n"
                  f"    locals.Apply(3);\n"
                  f"}}\n")
        methods = [span("C", "Run", 1, 6), span("C", "Elsewhere", 7, 10)]
        self.assertEqual(uses(source, [closure(OUTER, "Apply")], methods), [])

    def test_a_receiver_whose_type_lacks_the_method_is_not_reported(self):
        source = (f"void Run()\n{{\n"
                  f"    {OUTER} locals = new {OUTER}();\n"
                  f"    locals.Step();\n"
                  f"}}\n")
        types = [closure(OUTER, "Apply"), closure(INNER, "Step")]
        self.assertEqual(uses(source, types, [span("C", "Run", 1, 5)]), [])

    def test_two_candidate_types_are_listed_and_none_is_chosen(self):
        # ILSpy reuses one local name for sibling-scope closures; without scopes either fits.
        source = (f"void Run()\n{{\n"
                  f"    if (a)\n    {{\n"
                  f"        {OUTER} c = new {OUTER}();\n"
                  f"    }}\n"
                  f"    {INNER} c = new {INNER}();\n"
                  f"    c.Apply();\n"
                  f"    c.Step();\n"
                  f"}}\n")
        types = [closure(OUTER, "Apply"), closure(INNER, "Apply", "Step")]
        found = analyze_closures.find_member_uses(source, types, [span("C", "Run", 1, 10)])
        self.assertEqual([(u["target"], u["closureType"], u["candidates"]) for u in found], [
            ("Apply", None, [OUTER, INNER]),
            ("Step", INNER, [INNER]),          # only one of the two owns Step
        ])

    def test_captured_parent_fields_resolve_chained_and_implicit_this_receivers(self):
        source = (f"void Run()\n{{\n"
                  f"    {INNER} inner = new {INNER}();\n"
                  f"    inner.parent.Apply();\n"
                  f"}}\n"
                  f"class {INNER}\n{{\n"
                  f"    void Step()\n    {{\n"
                  f"        Register(parent.Apply);\n"
                  f"    }}\n"
                  f"}}\n"
                  f"void Unrelated()\n{{\n"
                  f"    parent.Apply();\n"
                  f"}}\n")
        types = [closure(OUTER, "Apply"), closure(INNER, "Step", captures={"parent": OUTER})]
        methods = [span("C", "Run", 1, 5), span(INNER, "Step", 8, 11), span("C", "Unrelated", 13, 16)]
        found = analyze_closures.find_member_uses(source, types, methods)
        self.assertEqual([(u["kind"], u["line"], u["closureType"], u["evidence"]) for u in found], [
            ("call", 4, OUTER, "capturedField"),
            ("delegate", 10, OUTER, "capturedField"),
        ])

    def test_strings_and_comments_are_ignored(self):
        source = (f"void Run()\n{{\n"
                  f"    {OUTER} locals = new {OUTER}();\n"
                  f"    Log(\"locals.Apply(1)\"); // locals.Apply(2)\n"
                  f"    /* locals.Apply(3) */ Log(@\"\"\"locals.Apply(4)\");\n"
                  f"}}\n")
        self.assertEqual(uses(source, [closure(OUTER, "Apply")], [span("C", "Run", 1, 6)]), [])

    def test_enclosing_method_is_the_innermost_span(self):
        source = (f"class {OTHER}\n{{\n"
                  f"    void Target()\n    {{\n"
                  f"        {OUTER} locals = new {OUTER}();\n"
                  f"        locals.Apply();\n"
                  f"    }}\n"
                  f"}}\n")
        found = analyze_closures.find_member_uses(
            source, [closure(OUTER, "Apply"), closure(OTHER, "Target")],
            [span("C", "Whole", 1, 8), span(OTHER, "Target", 3, 7)])
        self.assertEqual([u["method"] for u in found], [f"{OTHER}.Target"])


class Report(unittest.TestCase):
    """The option end to end, with the helper replaced by hand-written records."""

    SOURCE = (f"void Run()\n{{\n"
              f"    {OUTER} locals = new {OUTER}();\n"
              f"    locals.Apply(1);\n"
              f"    Register(locals.Apply);\n"
              f"}}\n")

    def run_main(self, *argv: str) -> str:
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        sample = Path(tmp.name) / "export" / "Sample"
        sample.mkdir(parents=True)
        (sample / "A.cs").write_text(self.SOURCE, encoding="utf-8")

        def fake(command: str, path: Path) -> list[dict]:
            if command == "methods":
                return [span("C", "Run", 1, 6)]
            return [closure(OUTER, "Apply"),
                    {"kind": "constructionSite", "closureType": OUTER, "method": "Run", "line": 3}]

        out = io.StringIO()
        with patch.object(analyze_closures, "ROOT", Path(tmp.name)), \
                patch.object(analyze_closures.pl, "source_analysis", fake), \
                patch.object(sys, "argv", ["analyze_closures.py", *argv]), \
                contextlib.redirect_stdout(out):
            self.assertEqual(analyze_closures.main(), 0)
        return out.getvalue()

    def test_option_lists_locations_and_counts(self):
        out = self.run_main("--direct-calls")
        self.assertIn(f"call     A.cs:4 in C.Run()  locals.Apply  likely {OUTER} (local)", out)
        self.assertIn(f"delegate A.cs:5 in C.Run()  locals.Apply  likely {OUTER} (local)", out)
        self.assertRegex(out, r"explicit calls on a closure instance \(heuristic\)\s+1\n")
        self.assertRegex(out, r"closure methods used as a delegate \(heuristic\)\s+1\n")

    def test_default_output_is_unchanged_without_the_option(self):
        out = self.run_main()
        self.assertNotIn("heuristic", out)
        self.assertNotIn("A.cs:4", out)


if __name__ == "__main__":
    unittest.main()
