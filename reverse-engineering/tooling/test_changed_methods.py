"""Accuracy tests for changed_methods.py against synthetic git repositories.

Run with python scripts/test_changed_methods.py. Git is real; only the Roslyn helper is replaced,
by a line scanner that understands the fixed shape of the sources written here.
"""
import contextlib
import io
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

import changed_methods


def cs(name: str, *methods: str, field: str = "") -> str:
    """A class with one three-line method per name, separated by blank lines."""
    body = "\n\n".join(f"    void {m}()\n    {{\n        Body{m}();\n    }}" for m in methods)
    return f"class {name}\n{{\n{field}{body}\n}}\n"


def fake_methods(command: str, path: Path) -> list[dict]:
    assert command == "methods"
    found, kind = [], ""
    for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
        if match := re.match(r"class (\w+)", line):
            kind = match[1]
        elif match := re.match(r"    void (\w+)\(", line):
            found.append({"type": kind, "name": match[1], "startLine": number})
        elif line == "    }":
            found[-1]["endLine"] = number
    return found


class ChangedMethods(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name) / "repo"
        self.out = Path(tmp.name) / "out.json"
        self.sample = self.root / "export" / "Sample"
        self.sample.mkdir(parents=True)
        self.git("init")

    def git(self, *args):
        subprocess.run(["git", "-c", "user.name=Test", "-c", "user.email=test@example.org",
                        "-c", "commit.gpgSign=false", "-c", "core.autocrlf=false", *args],
                       cwd=self.root, capture_output=True, check=True)

    def write(self, name: str, text: str):
        (self.sample / name).write_bytes(text.encode("utf-8"))

    def commit(self, message: str):
        self.git("add", "-A")
        self.git("commit", "-m", message)

    def run_report(self, *argv):
        """(results, stdout). Methods come back as {(file name, method)} via `names`."""
        with patch.object(changed_methods, "ROOT", self.root), \
                patch.object(changed_methods.pl, "source_analysis", fake_methods), \
                patch.object(sys, "argv", ["test", "HEAD", *argv, "--json", str(self.out)]), \
                contextlib.redirect_stdout(io.StringIO()) as out:
            self.assertEqual(changed_methods.main(), 0)
        return json.loads(self.out.read_text(encoding="utf-8")), out.getvalue()

    @staticmethod
    def names(results, side=None):
        return {(r["file"].split("/")[-1], r["method"]) for r in results
                if not r["method"].startswith("<") and r.get("side") == side}

    @staticmethod
    def outside(results):
        return [r for r in results if r["method"] == "<outside any method>"]

    def test_untracked_file_reports_every_method(self):
        self.write("Old.cs", cs("Old", "Keep"))
        self.commit("base")
        self.write("Fresh.cs", cs("Fresh", "One", "Two"))
        (self.root / ".gitignore").write_text("Ignored.cs\n")
        self.write("Ignored.cs", cs("Ignored", "Hidden"))
        self.write("Notes.txt", "not source")

        results, out = self.run_report("--working-tree")
        self.assertEqual(self.names(results), {("Fresh.cs", "One"), ("Fresh.cs", "Two")})
        # Lines 1-2 and the closing brace are the type's own, outside both methods.
        self.assertEqual(self.outside(results)[0]["lines"], [1, 2, 7, 12])
        self.assertIn("2 changed method(s) across 1 file(s)", out)

    def test_untracked_file_is_not_part_of_a_commit_review(self):
        self.write("Old.cs", cs("Old", "Keep"))
        self.commit("base")
        self.write("Old.cs", cs("Old", "Keep").replace("BodyKeep", "Edited"))
        self.commit("edit")
        self.write("Fresh.cs", cs("Fresh", "One"))

        results, _ = self.run_report()
        self.assertEqual(self.names(results), {("Old.cs", "Keep")})

    def test_unicode_and_glob_paths(self):
        names = ["Ünï cødé.cs", "日本語.cs", "A[1].cs"]
        for name in names:
            self.write(name, cs("T", "Run", "Idle"))
        self.write("A1.cs", cs("T", "Run", "Idle"))  # what `A[1].cs` matches as a glob
        self.commit("base")
        for name in names:
            self.write(name, cs("T", "Run", "Idle").replace("BodyRun", "Edited"))

        expected = {(name, "Run") for name in names}
        results, out = self.run_report("--working-tree")
        self.assertEqual(self.names(results), expected)
        self.assertEqual(self.outside(results), [])
        self.assertIn("3 changed method(s) across 3 file(s)", out)

        self.commit("edit")
        self.write("日本語.cs", cs("T", "Run", "Idle").replace("BodyRun", "Edited")
                   .replace("BodyIdle", "Later"))
        results, _ = self.run_report()  # the commit's source, not the working tree's
        self.assertEqual(self.names(results), expected)

        self.write("Untracked ø.cs", cs("U", "New"))
        results, _ = self.run_report("--working-tree")
        self.assertEqual(self.names(results), {("日本語.cs", "Idle"), ("Untracked ø.cs", "New")})

    def test_absent_name_is_not_a_changed_method(self):
        self.write("W.cs", cs("W", "Alpha", "Beta", "Gamma"))
        self.commit("base")
        self.write("W.cs", cs("W", "Alpha", "Renamed", "Gamma"))

        results, out = self.run_report("--working-tree")
        self.assertEqual(self.names(results), {("W.cs", "Renamed")})
        self.assertEqual(self.names(results, side="base"), {("W.cs", "Beta")})
        self.assertIn("absent name W::Beta (base line 8)", out)
        self.assertIn("1 changed method(s) across 1 file(s)", out)
        self.assertIn("1 absent name(s)", out)

    def test_deleted_method_does_not_implicate_its_neighbours(self):
        self.write("W.cs", cs("W", "Alpha", "Beta", "Gamma"))
        self.commit("base")
        self.write("W.cs", cs("W", "Alpha", "Gamma"))

        for argv in (["--working-tree"], []):
            if not argv:
                self.commit("drop Beta")
            results, out = self.run_report(*argv)
            self.assertEqual(self.names(results), set(), argv)
            self.assertEqual(len(self.outside(results)), 1)
            entry = self.outside(results)[0]
            self.assertEqual(entry["lines"], [])
            self.assertEqual(len(entry["deletedAfter"]), 1)
            self.assertIn("DELETED OUTSIDE ANY METHOD", out)
            self.assertNotIn("CHANGED OUTSIDE ANY METHOD", out)
            self.assertIn("0 changed method(s)", out)
            self.assertEqual(self.names(results, side="base"),
                             {("W.cs", "Beta")} if argv else set())

    def test_deletion_inside_a_method_reports_that_method(self):
        text = cs("W", "Alpha", "Beta").replace("BodyBeta();", "BodyBeta();\n        Extra();")
        self.write("W.cs", text)
        self.commit("base")
        self.write("W.cs", text.replace("        Extra();\n", ""))
        self.commit("drop a statement")

        results, _ = self.run_report()
        self.assertEqual(self.names(results), {("W.cs", "Beta")})
        self.assertEqual(self.outside(results), [])

    def test_deletion_at_the_edges_of_a_file(self):
        self.write("W.cs", "// header\n" + cs("W", "Alpha", field="    int gone;\n"))
        self.commit("base")
        self.write("W.cs", cs("W", "Alpha"))
        self.commit("drop header and field")

        results, _ = self.run_report()
        self.assertEqual(self.names(results), set())
        self.assertEqual(self.outside(results)[0]["deletedAfter"], [0, 2])

    def test_file_dropped_from_the_index_is_diffed_against_its_base(self):
        self.write("W.cs", cs("W", "Alpha", "Beta"))
        self.write("Same.cs", cs("Same", "Still"))
        self.commit("base")
        self.git("rm", "--cached", "export/Sample/W.cs", "export/Sample/Same.cs")
        self.write("W.cs", cs("W", "Alpha", "Beta").replace("BodyBeta", "Edited"))

        results, _ = self.run_report("--working-tree")
        self.assertEqual(self.names(results), {("W.cs", "Beta")})
        self.assertEqual(self.outside(results), [])


if __name__ == "__main__":
    unittest.main()
