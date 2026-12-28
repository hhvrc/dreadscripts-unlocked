"""Regression tests for source reports. Run with python scripts/test_reporting.py."""
import contextlib
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from types import SimpleNamespace
from unittest.mock import patch

import changed_methods
import detect_broken_state_machines as loops
import port_status
import rename_status
import reexport
import typecheck_package


class Reports(unittest.TestCase):
    def test_call_selector_retry_is_reported_without_assuming_a_constant_result(self):
        source = """class C {
            int Select() => 3;
            void M() { while (true) { int x = 0;
                switch (Select()) { case 0: return; default: continue; }
            } }
        }"""
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "Test.cs"
            path.write_text(source)
            row = loops.scan_file(path, details=True)[0]
            self.assertEqual((row[0], row[3], row[-1]), ("UNKNOWN", "Select()", True))
            path.write_text(source.replace("default: continue;", "default: return;"))
            self.assertEqual(loops.scan_file(path), [])

    def test_unmatched_toolbar_index_retries_only_without_a_default_exit(self):
        source = """class C { void M(int input) {
            int index = input;
            while (true) { switch (index) { case 0: return; case 1: return; } }
        } }"""
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "Test.cs"

            def scan(text):
                path.write_text(text)
                row = loops.scan_file(path, details=True)[0]
                return row[0], row[-1]

            self.assertEqual(scan(source), ("UNKNOWN", True))
            self.assertEqual(scan(source.replace("= input", "= -1")), ("LOOPS", True))
            self.assertEqual(scan(source.replace("= input", "= 1")), ("TERMINATES", True))
            self.assertFalse(scan(source.replace("case 1:", "default:"))[1])
            self.assertFalse(scan(source.replace("switch", "index++; switch"))[1])

    def test_constant_switch_reaches_parent_label_instead_of_return(self):
        source = """class Editor {
    void Set(bool changed) {
        while (changed) {
            while (true) {
                again: changed = false;
                while (true) {
                    switch (3) {
                    case 1: break;
                    case 4: return;
                    default: goto again;
                    }
                    break;
                }
                break;
            }
        }
    }
}"""
        self.assertEqual(len(self.closed_loops(source)), 1)
        self.assertEqual(self.closed_loops(source.replace("switch (3)", "switch (4)")), [])
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "Test.cs"
            path.write_text(source)
            row = loops.scan_file(path)[0]
            self.assertEqual(row[0], "LOOPS")
            self.assertEqual(row[3:5], ("<literal>", 3))

    def test_rejected_dispatch_reports_include_specialized_branches(self):
        for summary, reason in (
            ("rejected the first rewrite", "resolution introduced a branch with no exit, specialized the fallback"),
            ("kept the unresolved form", "the resolved machine never exits, kept the unresolved form"),
        ):
            report, _ = loops.pl.state_machine_trace(
                f"Dispatch resolution rejected: C.M -- {reason}\n"
                f"Dispatch selection: {summary} of 1 method(s)\n"
                "State-machine trace: 0 non-terminating, 1 exit-reachable, 0 undecidable")
            self.assertEqual(report["rejected_methods"], ["C.M"])
            self.assertEqual(report["rejected_resolutions"], 1)

    def test_saved_report_detects_replaced_loop_at_same_count(self):
        source = "class C { void M() { while(true) {} } }"
        rows = self.closed_loops(source)
        with tempfile.TemporaryDirectory() as folder:
            baseline = Path(folder) / "before.json"
            output = Path(folder) / "after.json"
            baseline.write_text(json.dumps({"assemblies": {"Sample": {"current": rows}}}))
            changed = {"Sample": {"Sample.cs": source.replace("M()", "N()")}}
            with patch.object(typecheck_package, "read_export", return_value=changed), \
                    patch.object(typecheck_package, "collect_refs", return_value=[]), \
                    contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(loops.compare_closed(None, output, baseline), 1)
                delta = json.loads(output.read_text())["assemblies"]["Sample"]
                self.assertEqual(delta["removed"], rows)
                self.assertEqual(delta["added"][0]["method"], "C.N()")
                self.assertEqual(loops.compare_closed(None, None, output), 0)
                with self.assertRaises(SystemExit):
                    loops.compare_closed(None, baseline, baseline)

    def closed_loops(self, source):
        refs = [str(typecheck_package.ROOT / "deps/unity/mscorlib.dll")]
        return loops.scan_closed("Sample", {"Sample.cs": source}, refs)

    def test_closed_branch_inside_callback_is_visible(self):
        rows = self.closed_loops("""
class Editor {
    void Draw(bool selected) {
        System.Action callback = delegate {
            if (selected) {
                while (true) { System.Action nested = () => { return; }; nested(); }
            }
        };
        callback();
    }
}""")
        self.assertEqual(len(rows), 1)
        self.assertEqual(rows[0]["method"], "Editor.Draw(bool)")
        self.assertEqual(rows[0]["line"], 6)

    def test_loops_with_exits_and_unreachable_loops_are_ignored(self):
        self.assertEqual(self.closed_loops("""
class C {
    void F(bool flag) { while (true) { if (flag) break; } }
    void G(bool flag) { for (;;) { if (flag) return; } }
    void H() { while (true) { throw new System.Exception(); } }
    void I() { return; while (true) {} }
    void J(bool flag) { do { flag = false; } while (flag); }
    void K(bool flag) { while (true) { if (flag) goto done; } done: return; }
}"""), [])

    def test_closed_loop_delta_tracks_occurrences_across_line_shifts(self):
        source = "class C { void M(bool b) { if (b) for (;;) { continue; } } }"
        before = self.closed_loops(source)
        after = self.closed_loops("\n" + source.replace("if (b)", "if (b) /* note */"))
        self.assertEqual(len(before), 1)
        self.assertEqual(len(after), 1)
        self.assertEqual(list(loops.excess(after, before)), [])
        self.assertEqual(list(loops.excess(after * 2, before)), after)

    def check_bindings(self, source):
        refs = [str(typecheck_package.ROOT / "deps/unity/mscorlib.dll")]
        return typecheck_package.analyze_sources("Sample", {"Test.cs": source}, refs, repair_bindings=True)

    def test_switch_arm_whitespace_preserves_literals_comments_and_inline_spacing(self):
        source = ('class C { string M(int n) => n switch {\r\n'
                  '  0 => @"a, \r\nb", \r\n'
                  '  1 => "one", // keep\r\n'
                  '  2 => "two", _ => "other", \r\n}; }')
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        fixed = edits["Test.cs"]
        self.assertEqual(fixed, source.replace('", \r\n', '",\r\n'))
        self.assertEqual(self.check_bindings(fixed), ([], {}))

    def test_positive_conditional_swaps_only_builtin_boolean_arms(self):
        source = """class C {
    public static bool operator !(C x) => true;
    int M(bool a, bool b, C x) => (!a) ? (!b ? 1 : 2) : 3;
    int N(C x) => !x ? 1 : 2;
    int P(bool a, bool b) => !a && b ? 1 : 2;
    int Q(bool a) => !!a ? 1 : 2;
    int R(bool a) => !a ? /* keep */ 1 : 2;
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        fixed = edits["Test.cs"]
        self.assertEqual(fixed, source.replace("(!a) ? (!b ? 1 : 2) : 3", "a ? 3 : (b ? 2 : 1)")
                         .replace("!!a ?", "a ?"))
        self.assertEqual(self.check_bindings(fixed), ([], {}))

    def test_lifts_out_store_only_for_single_visit_entry(self):
        source = """
class C {
    static bool M(out object result) {
        int seed = 8;
        uint temp = default(uint);
        while (true) {
            int state = seed;
            while (true) {
                switch (state) {
                case 8:
                    result = null;
                    state = 7;
                    continue;
                case 7: return true;
                default: return false;
                }
                break;
            }
        }
    }
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        fixed = edits["Test.cs"]
        self.assertEqual(fixed.count("result = null;"), 1)
        self.assertLess(fixed.index("result = null;"), fixed.index("while"))
        self.assertEqual(self.check_bindings(fixed), ([], {}))
        for change in ("state = 8;", "seed = 8;", "goto case 8;", "state = (int)temp;"):
            errors, edits = self.check_bindings(source.replace("state = 7;", change))
            self.assertTrue(errors)
            self.assertEqual(edits, {})

    def test_restores_only_unique_matching_base_slot(self):
        source = """
abstract class Window<T> {
    internal abstract string Name_002Etitle { get; }
    internal abstract void Name_002EDraw();
}
class Child : Window<Child> {
    string Window<Child>.title => "test";
    void Window<Child>.Draw() {}
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        self.assertIn("internal override string Name_002Etitle", edits["Test.cs"])
        self.assertIn("internal override void Name_002EDraw()", edits["Test.cs"])
        ambiguous = source.replace("internal abstract void", "internal abstract void B_002EDraw(); internal abstract void")
        errors, edits = self.check_bindings(ambiguous)
        self.assertTrue(errors)
        self.assertIn("void Window<Child>.Draw()", edits["Test.cs"])

    def test_delegate_binding_retains_original_static_argument_type(self):
        source = """class C {
    void Use(object x) {}
    void Use(string x) {}
    void M() {
        var f = (System.Action<string>)delegate(object value) { Use(value); };
    }
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        self.assertIn("object value = capturedArgument;", edits["Test.cs"])
        self.assertEqual(self.check_bindings(edits["Test.cs"]), ([], {}))
        errors, edits = self.check_bindings(source.replace("Action<string>", "Action<int>"))
        self.assertTrue(errors)
        self.assertFalse(edits)

    def test_capture_requires_one_stable_reference(self):
        source = """
using System.Runtime.CompilerServices;
class C {
    [CompilerGenerated] private sealed class DisplayClass0 { public object data; }
    [CompilerGenerated] private sealed class DisplayClass1 { public DisplayClass0 parent; }
    void M(object arg) {
        DisplayClass0 frame;
        System.Action action = () => { var child = new DisplayClass1(); child.parent = frame; };
    }
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        self.assertIn("new DisplayClass0 { data = arg }", edits["Test.cs"])
        for bad in (source.replace("object arg", "object arg, object other"),
                    source.replace("System.Action", "arg = null; System.Action")):
            errors, edits = self.check_bindings(bad)
            self.assertTrue(errors)
            self.assertFalse(edits)

    def test_moves_a_local_function_out_to_every_call(self):
        source = """class C {
\tint M(bool a) {
\t\tint n = 1;
\t\tif (a) {
\t\t\tAdd(1);
\t\t\tvoid Add(int v)
\t\t\t{
\t\t\t\tn += v;
\t\t\t}
\t\t}
\t\tAdd(2);
\t\treturn n;
\t}
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        self.assertIn("\t\treturn n;\n\t\tvoid Add(int v)\n\t\t{\n\t\t\tn += v;\n\t\t}\n\t}", edits["Test.cs"])
        self.assertEqual(self.check_bindings(edits["Test.cs"]), ([], {}))
        # `n` would mean the field once the function leaves the block that declares the local.
        rebound = source.replace("int M", "int n;\n\tint M").replace("\t\tint n = 1;\n", "").replace(
            "\t\t\tAdd(1);", "\t\t\tint n = 0;\n\t\t\tAdd(1);")
        errors, edits = self.check_bindings(rebound)
        self.assertTrue(errors)
        self.assertEqual(edits, {})

    def test_moves_local_functions_in_to_the_captured_variable(self):
        source = """class C {
\tint M() {
\t\tint total = 0;
\t\t{
\t\t\tint step = 3;
\t\t\tAdd(1);
\t\t}
\t\treturn total;
\t\tvoid Add(int v)
\t\t{
\t\t\ttotal += Scale(v);
\t\t}
\t\tint Scale(int v)
\t\t{
\t\t\treturn v * closure.step;
\t\t}
\t}
}"""
        errors, edits = self.check_bindings(source)
        self.assertEqual(errors, [])
        fixed = edits["Test.cs"]
        self.assertIn("return v * step;", fixed)
        self.assertLess(fixed.index("void Add"), fixed.index("return total;"))
        # Two variables of that name, or a call the block cannot reach: no way to tell what was meant.
        for bad in (source.replace("return total;", "{ int step = 4; }\n\t\treturn total;"),
                    source.replace("return total;", "Add(2);\n\t\treturn total;")):
            errors, edits = self.check_bindings(bad)
            self.assertTrue(errors)
            self.assertEqual(edits, {})

    def test_full_export_only_cleans_named_csharp_by_default(self):
        export = self.root / "export"
        with patch.object(reexport, "ROOT", self.root), patch.object(reexport, "EXPORT", export), \
                patch.object(reexport, "MODE_MARKER", export / ".renames-applied"), \
                patch.object(reexport, "rename_map_for", return_value=None), \
                patch.object(reexport.pl, "deobfuscate"), patch.object(reexport.pl, "decompile"), \
                patch.object(reexport, "repair_sources") as cleanup, \
                contextlib.redirect_stdout(io.StringIO()):
            for named, il, skip in [(True, False, False), (True, True, False),
                                    (True, False, True), (False, False, False)]:
                with self.subTest(named=named, il=il, skip=skip):
                    cleanup.reset_mock()
                    args = SimpleNamespace(il=il, no_access_fix=skip)
                    reexport._rebuild(args, None, Path("tool") if named else None, [Path("Sample.dll")])
                    if named and not il and not skip:
                        cleanup.assert_called_once_with([export / "Sample"])
                    else:
                        cleanup.assert_not_called()

    def test_generated_access_rolls_back_partial_write(self):
        project = self.root / "Project"
        project.mkdir()
        for name in ("First.cs", "Second.cs"):
            (project / name).write_bytes(b"before")
        replace = reexport._replace_source

        def fail_second(path, data):
            if path.name == "Second.cs":
                raise OSError("interrupted")
            replace(path, data)

        error = dict(file="First.cs", line=1, id="CS0051", message="old")
        with patch.object(typecheck_package, "analyze_sources", side_effect=[
                ([error], {}), ([], {"First.cs": "after", "Second.cs": "after"})]), \
                patch.object(reexport, "_replace_source", side_effect=fail_second), \
                contextlib.redirect_stdout(io.StringIO()), self.assertRaises(OSError):
            reexport.repair_sources([project])
        self.assertEqual(sorted(path.read_bytes() for path in project.iterdir()), [b"before"] * 2)

    def test_clean_export_simplifies_boolean_ternaries_only_in_full_repairs(self):
        project = self.root / "Project"
        project.mkdir()
        source = project / "Example.cs"
        original = b"class C { byte M(bool b) { return ((!b) ? ((byte)0) : ((byte)1)); } }\r\n"
        source.write_bytes(original)
        with contextlib.redirect_stdout(io.StringIO()):
            reexport.repair_sources([project], bindings=False)
            self.assertEqual(source.read_bytes(), original)
            reexport.repair_sources([project])
            self.assertEqual(source.read_bytes(), original.replace(
                b"(!b) ? ((byte)0) : ((byte)1)", b"b ? ((byte)1) : ((byte)0)"))

    def test_generated_access_preserves_encoding_and_second_run_is_clean(self):
        project = self.root / "Project"
        project.mkdir()
        source = project / "Closure.cs"
        original = (b"\xef\xbb\xbfclass Outer {\r\n"
                    b"  [System.Runtime.CompilerServices.CompilerGenerated]\r\n"
                    b"  private class Frame { static void Run() {} }\r\n"
                    b"  void Caller() { Frame.Run(); }\r\n}\r\n")
        source.write_bytes(original)
        with contextlib.redirect_stdout(io.StringIO()):
            reexport.repair_sources([project])
            self.assertEqual(source.read_bytes(), original.replace(b"static void", b"internal static void"))
            with patch.object(reexport, "_replace_source") as write:
                reexport.repair_sources([project])
                write.assert_not_called()

    def test_generated_access_rejects_new_errors_across_projects_before_writing(self):
        projects = [self.root / name for name in ("First", "Second")]
        for project in projects:
            project.mkdir()
            (project / "Test.cs").write_text("original")
        error = dict(file="Test.cs", line=1, id="CS0051", message="original")
        trial = dict(error, id="CS0122", message="different")
        with patch.object(typecheck_package, "analyze_sources", side_effect=[
                ([error], {}), ([], {"Test.cs": "edited"}),
                ([error, error], {}), ([trial], {"Test.cs": "unsafe"})]), \
                contextlib.redirect_stdout(io.StringIO()), self.assertRaises(SystemExit):
            reexport.repair_sources(projects)
        for project in projects:
            self.assertEqual((project / "Test.cs").read_text(), "original")

    def test_access_only_never_invokes_binary_stages(self):
        project = self.root / "Sample"
        project.mkdir()
        marker = self.root / ".renames-applied"
        marker.touch()
        with patch.object(reexport, "EXPORT", self.root), patch.object(reexport, "MODE_MARKER", marker), \
                patch.object(reexport.pl, "exclusive_tree_lock", return_value=contextlib.nullcontext()), \
                patch.object(reexport.pl, "find_de4dot") as binary, \
                patch.object(reexport, "repair_sources") as cleanup, \
                patch.object(sys, "argv", ["reexport", "--access-only"]), \
                contextlib.redirect_stdout(io.StringIO()):
            reexport.main()
            binary.assert_not_called()
            cleanup.assert_called_once_with([project], bindings=False)

    def test_access_preview_only_changes_generated_helpers_in_memory(self):
        manifest = self.root / "input.json"
        source = """
using System.Runtime.CompilerServices;
class Outer {
    [CompilerGenerated] private class Frame { static void Run() {} }
    private class Ordinary { static void Run() {} }
    [CompilerGenerated] internal static void Lifted(Frame state) {}
    [CompilerGenerated] internal static void ArrayHelper(Ordinary[] state) {}
    internal static void UserMethod(Ordinary[] state) {}
    void Caller() { Frame.Run(); Ordinary.Run(); }
}"""
        def check(preview):
            manifest.write_text(json.dumps(dict(assembly="Sample", previewAccess=preview, references=[
                str(typecheck_package.ROOT / "deps/unity/mscorlib.dll")], sources={"Sample.cs": source})))
            return typecheck_package.pl.source_analysis("diagnostics", manifest)
        actual = check(False)
        self.assertCountEqual([r["id"] for r in actual], ["CS0051"] * 3 + ["CS0122"] * 2)
        preview = check(True)
        self.assertEqual(len(preview), 2)
        self.assertTrue(any("Ordinary.Run" in r["message"] for r in preview))
        self.assertTrue(any("UserMethod" in r["message"] for r in preview))
        self.assertEqual(check(False), actual)

    def test_error_delta_ignores_line_movement_but_counts_duplicates_and_files(self):
        error = dict(file="A.cs", id="CS0117", message="missing", line=10)
        moved = dict(error, line=24)
        extra = dict(error, line=33)
        other = dict(error, file="B.cs")
        self.assertEqual(list(typecheck_package.excess_errors([moved, extra, other], [error])),
                         [extra, other])

    def test_roslyn_detects_missing_generic_owner_member(self):
        manifest = self.root / "input.json"
        def errors(body):
            manifest.write_text(json.dumps(dict(assembly="Sample", references=[
                str(typecheck_package.ROOT / "deps/unity/mscorlib.dll")],
                sources={"Sample.cs": "class Cell<T> { " + body +
                         " void F() { Cell<T>.Run(); } }"})))
            return typecheck_package.pl.source_analysis("diagnostics", manifest)
        self.assertEqual(errors("static void Run() {}"), [])
        self.assertEqual([(r["id"], r["file"]) for r in errors("")], [("CS0117", "Sample.cs")])

    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)

    def test_inventory_keeps_nested_owner_and_real_names(self):
        path = self.root / "Sample.json"
        path.write_text(json.dumps({
            "A/B#0x02000001": "Widget",
            "A/B::OnGUI#0x06000001": "",
            "A/B::x#0x06000002": "",
            "A/B::y#0x06000003": "Draw",
            "C#0x02000002": "",
        }))
        rows = rename_status.inventory(path, "widget")
        self.assertEqual([r["state"] for r in rows],
                         ["named", "retained", "unresolved", "named"])
        self.assertEqual({r["owner"] for r in rows}, {"A/B"})

    def test_duplicate_token(self):
        path = self.root / "Sample.json"
        path.write_text('{"A#0x02000001":"","B#0x02000001":""}')
        with self.assertRaisesRegex(ValueError, "duplicate token"):
            rename_status.inventory(path)

    def test_no_percentage_without_inputs(self):
        with patch.object(port_status, "MODULE_DIRS", {"Common": self.root}), patch.object(sys, "argv", ["test"]), \
                contextlib.redirect_stdout(io.StringIO()) as out, contextlib.redirect_stderr(io.StringIO()):
            self.assertEqual(port_status.main(), 1)
            self.assertEqual(out.getvalue(), "")
        source = self.root / "Widget.cs"
        source.write_text("// PARTIAL PORT OF Draw")
        self.assertTrue(port_status.file_is_incomplete(source))

    def test_historical_source_and_deletion(self):
        def git(*args):
            subprocess.run(["git", "-c", "user.name=Test", "-c", "user.email=test@example.org",
                            "-c", "commit.gpgSign=false", *args], cwd=self.root,
                           capture_output=True, check=True)

        git("init")
        src = self.root / "export" / "Sample"
        src.mkdir(parents=True)
        old, new = src / "Old.cs", src / "New.cs"
        old.write_text("class Old {}")
        git("add", ".")
        git("commit", "-m", "before")
        old.unlink()
        new.write_text("class New {}")
        git("add", "-A")
        git("commit", "-m", "after")
        new.write_text("class Later {}")
        old.write_text("class Returned {}")
        seen = []
        def analyze(command, path):
            seen.append(path.read_text())
            return []

        with patch.object(changed_methods, "ROOT", self.root), \
                patch.object(changed_methods.pl, "source_analysis", analyze), \
                patch.object(sys, "argv", ["test", "HEAD"]), contextlib.redirect_stdout(io.StringIO()) as out:
            self.assertEqual(changed_methods.main(), 0)
        self.assertEqual(seen, ["class New {}"])
        self.assertIn("Old.cs: deleted", out.getvalue())

        def methods(command, path):
            return [{"type": "New", "name": "Helper", "startLine": 1, "endLine": 1}] \
                if "Helper" in path.read_text() else []

        new.write_text("class New { void Helper() {} }")
        git("add", "export/Sample/New.cs")
        git("commit", "-m", "add helper")
        new.write_text("class New {}")
        with patch.object(changed_methods, "ROOT", self.root), \
                patch.object(changed_methods.pl, "source_analysis", methods), \
                patch.object(sys, "argv", ["test", "HEAD", "--working-tree"]), \
                contextlib.redirect_stdout(io.StringIO()) as out:
            self.assertEqual(changed_methods.main(), 0)
        self.assertIn("absent name New::Helper (base line 1)", out.getvalue())


if __name__ == "__main__":
    unittest.main()
