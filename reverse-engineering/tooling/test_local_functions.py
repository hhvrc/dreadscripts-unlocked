"""Tests for ilrename's lambda and local-function name restoration, against a synthetic assembly.

Run with python scripts/test_local_functions.py. One C# source is compiled, its compiler-generated
generated method names are replaced with ordinary ones (what the obfuscator does: the closure classes
keep their names, the generated methods do not), and `ilrename apply` is run over the result. No sample
binary is read.
"""
import json
from pathlib import Path
import re
import shutil
import tempfile
import unittest

import pipeline as pl

SOURCE = """
using System;
using System.Collections.Generic;
using System.Linq;
namespace Synth
{
    // Two local functions called directly, sharing captured state with lambdas.
    internal class Positive
    {
        public int[] items = new int[0];
        public int Run(int seed)
        {
            int total = seed;
            Add(1);
            if (!Check()) Add(2);
            return total;
            void Add(int v) { total += items.Count(i => i > total) + v; }
            bool Check() { return Array.FindIndex(items, i => i == total) >= 0; }
        }
    }
    // A local function both called and handed off as a delegate is still a local function.
    internal class Mixed
    {
        public int Run(List<int> xs)
        {
            int total = 0;
            Add(1);
            xs.ForEach(Add);
            Func<int> read = () => total;
            return read();
            void Add(int v) { total += v; }
        }
    }
    // Method groups on a singleton helper should become noncapturing lambdas.
    internal class StaticQuery
    {
        public int[] Run(int[] items)
        {
            int threshold = items.Length / 3;
            return Filter();
            int[] Filter() => items.Where(x => x > threshold).Select(x => x + 1).OrderBy(x => -x).ToArray();
        }
    }
    internal class OrdinaryQuery
    {
        public int[] Run(int[] items) => items.Select(x => x + 1).ToArray();
    }
    // Only ever a delegate: indistinguishable from a lambda, so it comes back as one.
    internal class DelegateOnly
    {
        public int Run(List<int> xs)
        {
            int total = 0;
            xs.ForEach(Add);
            xs.ForEach(v => total -= v);
            return total;
            void Add(int v) { total += v; }
        }
    }
    // A generic owner makes the closure class generic.
    internal class GenericOwner
    {
        public int Run<T>(List<T> xs)
        {
            int total = 0;
            Add(1);
            xs.ForEach(v => total++);
            return total;
            void Add(int v) { total += v; }
        }
    }
    // A generic local function and its sibling share the lambda capture.
    internal class GenericLocal
    {
        public int Run(List<int> xs)
        {
            int total = 0;
            Add(1);
            xs.ForEach(v => Add(Pick(v)));
            int a = Pick(2);
            long b = Pick(3L);
            return total + a + (int)b;
            void Add(int v) { total += v; }
            T Pick<T>(T v) where T : struct { Add(7); return v; }
        }
    }
    // A generic local function converted to a delegate.
    internal class Partial
    {
        public int Run(List<int> xs)
        {
            int total = 0;
            Add(1);
            Func<int, int> pick = Pick<int>;
            total += pick(2);
            xs.ForEach(v => total++);
            return total;
            void Add(int v) { total += v; }
            T Pick<T>(T v) { total++; return v; }
        }
    }
    // The obfuscated name is also a member of the owner's type.
    internal class Clash
    {
        public int AddFn() { return 0; }
        public int Run(List<int> xs)
        {
            int total = AddFn();
            Add(1);
            xs.ForEach(v => total++);
            return total;
            void Add(int v) { total += v; }
        }
    }
    // The obfuscated name is spelled in a string literal somewhere in the assembly.
    internal class Reflected
    {
        public string Name = "ProbeFn";
        public int Run(List<int> xs)
        {
            int total = 0;
            Probe(1);
            xs.ForEach(v => total++);
            return total;
            void Probe(int v) { total += v; }
        }
    }
    // An inner closure holds the outer one and calls its local function from there.
    internal class NestedScope
    {
        public int Run(int[] xs)
        {
            int total = 0;
            var actions = new List<Action>();
            foreach (var x in xs) { int y = x; actions.Add(() => Add(y)); }
            Add(1);
            actions.ForEach(a => a());
            return total;
            void Add(int v) { total += v; }
        }
    }
    // Each local function opens a scope of its own: a child closure holds the parent closure
    // in a field and carries a lambda that reads the parent's captured variables through it.
    internal class ParentScope
    {
        public int Run(List<int[]> rows, bool flip)
        {
            var added = new List<int>();
            int bias = rows.Count;
            if (flip) { foreach (var r in rows) Negate(r); Shift(rows[0], 3); }
            else foreach (var r in rows) Shift(r, 2);
            return added.Sum() + added.Count * 1000;
            void Negate(int[] row) { Array.ForEach(row, v => added.Add(bias - v - row.Length)); }
            void Shift(int[] row, int by) { Array.ForEach(row, v => added.Add(v * by + row.Length)); }
        }
    }
    internal class LoopScope
    {
        public List<Func<int>> Run(List<int[]> rows)
        {
            var callbacks = new List<Func<int>>();
            int total = 0;
            rows.ForEach(row =>
            {
                total += row.Length;
                for (int i = 0; i < row.Length; i++)
                {
                    int value = row[i];
                    if (row.Any(x => x == value))
                        callbacks.Add(() => total += value);
                }
            });
            return callbacks;
        }
    }
    internal class AsyncScope
    {
        public System.Threading.Tasks.Task<int> Run(int seed)
        {
            return Read();
            async System.Threading.Tasks.Task<int> Read()
            {
                await System.Threading.Tasks.Task.Yield();
                return ++seed;
            }
        }
    }
    internal class AsyncDelegate
    {
        public Func<System.Threading.Tasks.Task<int>> Run(int seed)
        {
            Increment();
            return async () => { await System.Threading.Tasks.Task.Yield(); return seed; };
            void Increment() { seed++; }
        }
    }
    // No lambda shares these captures, so the closures are structs passed by reference and the
    // local functions are static methods of this class.
    internal class StructScope
    {
        public int Run(int seed)
        {
            int total = seed;
            if (seed > 0)
            {
                int step = seed * 2;
                Add(step);
                Twice();
                void Twice() { Add(step); step++; Add(step); }
            }
            Add(1);
            return total;
            void Add(int v) { total += v; }
        }
        public int Shared(int a) => Helper(a) + 1;
        public int Other(int a) => Helper(a) - 1;
        [System.Runtime.CompilerServices.CompilerGenerated] private int Helper(int a) => a * 3;
    }
    // A child calls its parent's local functions directly and by delegate.
    internal class ParentCall
    {
        public int Run(int[] xs)
        {
            int total = 0;
            Each(xs, 1);
            return total;
            void Add(int v) { total += v; }
            void Each(int[] row, int by)
            {
                Array.ForEach(row, v => {
                    Add(v + by + row.Length);
                    Array.ForEach(new[] { v }, Add);
                    if (by < 3) Each(new[] { v }, by + 1);
                });
            }
        }
    }
}
"""

PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Optimize>true</Optimize>
    <DebugType>none</DebugType>
    <AssemblyName>Synth</AssemblyName>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
  </PropertyGroup>
</Project>
"""

KEY = re.compile(r'^\s*("(?:[^"\\]|\\.)*"): ""', re.MULTILINE)


def closure_methods(tool: Path, dll: Path, scratch: Path, prefix="0x06") -> dict:
    """{(owner class, method name): token} for every closure method and local function."""
    template = scratch / f"{dll.stem}.template.json"
    pl.ilrename_template(tool, dll, template, all_members=True, compiler_generated=True)
    found = {}
    for raw in KEY.findall(template.read_text(encoding="utf-8-sig")):
        label, token = json.loads(raw).rsplit("#", 1)
        owner, _, member = label.partition("::")
        closure = "<>c" in owner.split("/")[-1]
        if (closure or owner == "Synth.StructScope" and prefix == "0x06") and member and token.startswith(prefix):
            found[(owner.split("/")[0].removeprefix("Synth."), member.split("(")[0])] = token
    return found


def apply(tool: Path, dll: Path, out: Path, mapping: dict, *, local_functions: bool = True) -> str:
    map_path = out.with_suffix(".map.json")
    map_path.write_text(json.dumps(mapping), encoding="utf-8")
    return pl.ilrename_apply_log(tool, dll, out, map_path, local_functions=local_functions)


class LocalFunctionRestoration(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tool = pl.ensure_ilrename()
        cls.root = Path(tempfile.mkdtemp(prefix="local_functions_"))
        cls.addClassCleanup(shutil.rmtree, cls.root, ignore_errors=True)
        project = cls.root / "src"
        project.mkdir()
        (project / "Synth.cs").write_text(SOURCE, encoding="utf-8")
        (project / "Synth.csproj").write_text(PROJECT, encoding="utf-8")
        pl.run(["dotnet", "build", project / "Synth.csproj", "-c", "Release", "--nologo",
                "-o", cls.root / "build"], check=True)
        cls.built = cls.root / "build" / "Synth.dll"

        # Strip the generated names the way the obfuscator does: `<Run>g__Add|0` -> `AddFn`,
        # `<Run>b__1` -> `Lambda_<token>`. Token keys, since these names are not valid labels.
        strip = {}
        for (owner, name), token in closure_methods(cls.tool, cls.built, cls.root).items():
            if owner == "StructScope" and not name.startswith("<"):
                continue
            local = re.fullmatch(r"<\w+>g__(\w+)\|\d+(?:_\d+)?", name)
            strip[token] = f"{local[1]}Fn" if local else f"Lambda_{token[2:]}"
            if owner in ("StaticQuery", "LoopScope") and not local:
                strip[token] = "QueryCallback" + chr(65 + int(token, 16) % 26)
        for (owner, name), token in closure_methods(cls.tool, cls.built, cls.root, "0x04").items():
            # ParentScope loses its field names too, the parent-closure field among them.
            if owner in ("StaticQuery", "ParentScope", "ParentCall", "LoopScope"):
                strip[token] = "Cache_" + token[2:]
        cls.obfuscated = cls.root / "obfuscated.dll"
        apply(cls.tool, cls.built, cls.obfuscated, strip, local_functions=False)
        cls.stripped = closure_methods(cls.tool, cls.obfuscated, cls.root)

        # The real run, with a map entry naming one of the local functions in the same pass.
        cls.restored = cls.root / "restored.dll"
        cls.log = apply(cls.tool, cls.obfuscated, cls.restored,
                        {cls.stripped[("Positive", "AddFn")]: "Accumulate"})
        cls.names = closure_methods(cls.tool, cls.restored, cls.root)

    def methods(self, owner: str) -> set:
        """Current names, with the ordinals that only keep them apart removed."""
        return {re.sub(r"(\||b__)\d+_\d+$", r"\1", name)
                for (cls, name) in self.names if cls == owner and name != ".ctor"}

    def refusal(self, owner: str) -> str:
        lines = [line for line in self.log.splitlines()
                 if line.startswith(f"  generated names left in Synth.{owner}::")]
        self.assertEqual(len(lines), 1, self.log)
        return lines[0]

    def untouched(self, owner: str):
        before = {name for (cls, name) in self.stripped if cls == owner and name != ".ctor"}
        self.assertEqual(self.methods(owner), before)
        self.assertFalse([name for name in before if "g__" in name])

    def test_the_setup_stripped_every_generated_name(self):
        self.assertFalse([name for (_, name) in self.stripped if "g__" in name or "b__" in name])
        self.assertIn(("Positive", "CheckFn"), self.stripped)

    def test_every_generated_method_is_named_from_final_names(self):
        self.assertEqual(self.methods("Positive"), {"<Run>g__Accumulate|", "<Run>g__CheckFn|", "<Run>b__"})
        self.assertEqual(self.methods("ParentScope"), {"<Run>g__NegateFn|", "<Run>g__ShiftFn|", "<Run>b__"})
        self.assertIn("restored 19 local function name(s)", self.log)

    def test_a_method_also_used_as_a_delegate_is_still_a_local_function(self):
        self.assertIn("<Run>g__AddFn|", self.methods("Mixed"))

    def test_a_generic_method_is_never_a_lambda(self):
        self.assertIn("<Run>g__PickFn|", self.methods("Partial"))

    def test_delegate_only_methods_become_lambdas(self):
        for owner in ("DelegateOnly", "OrdinaryQuery"):
            self.assertEqual(self.methods(owner), {"<Run>b__"})

    def test_async_local_owns_its_generated_state_machine(self):
        self.assertIn("<Run>g__ReadFn|", self.methods("AsyncScope"), self.log)

    def test_struct_closures_restore_methods_of_the_enclosing_class(self):
        self.assertTrue({"<Run>g__AddFn|", "<Run>g__TwiceFn|"} <= self.methods("StructScope"), self.log)
        # Marked generated, but two methods use it.
        self.assertIn("Helper", self.methods("StructScope"))

    def test_generic_closure_references_follow_the_rename(self):
        self.assertEqual(self.methods("GenericOwner"), {"<Run>g__AddFn|", "<Run>b__"})

    def test_a_name_already_in_scope_is_refused(self):
        self.untouched("Clash")
        self.assertIn("'AddFn' is also a member", self.refusal("Clash"))

    def test_opting_out_and_rerunning_change_nothing(self):
        out = self.root / "optout.dll"
        log = apply(self.tool, self.obfuscated, out, {}, local_functions=False)
        self.assertNotIn("local function", log)
        self.assertEqual(closure_methods(self.tool, out, self.root), self.stripped)
        again = self.root / "again.dll"
        log = apply(self.tool, self.restored, again, {})
        self.assertIn("restored 0 local function name(s)", log)
        self.assertEqual(closure_methods(self.tool, again, self.root), self.names)

    def test_ilspy_folds_restored_closures_into_their_owner(self):
        def source(dll: Path, owner: str) -> str:
            return pl.decompile_type(dll, f"Synth.{owner}")

        # Before: the closure class stands and the owner calls through an instance of it.
        self.assertIn("DisplayClass", source(self.obfuscated, "Positive"))
        positive = source(self.restored, "Positive")
        self.assertNotIn("DisplayClass", positive)
        self.assertIn("void Accumulate(int v)", positive)
        self.assertIn("bool CheckFn()", positive)
        self.assertIn("if (!CheckFn())", positive)
        mixed = source(self.restored, "Mixed")
        self.assertNotIn("DisplayClass", mixed)
        self.assertIn("void AddFn(int v)", mixed)
        self.assertIn("xs.ForEach(AddFn)", mixed)
        generic = source(self.restored, "GenericLocal")
        self.assertNotIn("DisplayClass", generic)
        self.assertIn("T PickFn<T>", generic)
        self.assertIn("where T : struct", generic)
        self.assertIn("QueryCallback", source(self.obfuscated, "StaticQuery"))
        query = source(self.restored, "StaticQuery")
        self.assertNotIn("QueryCallback", query)
        self.assertNotIn("<>c", query)
        self.assertIn("Lambda_", source(self.obfuscated, "ParentScope"))
        parent = source(self.restored, "ParentScope")
        self.assertNotIn("DisplayClass", parent)
        self.assertNotIn("Lambda_", parent)
        self.assertIn("void NegateFn(int[] row)", parent)
        self.assertIn("void ShiftFn(int[] row, int by)", parent)
        loop = source(self.restored, "LoopScope")
        self.assertIn("DisplayClass", source(self.obfuscated, "LoopScope"))
        self.assertNotIn("DisplayClass", loop)
        recursive = source(self.restored, "ParentCall")
        self.assertNotIn("DisplayClass", recursive)
        self.assertIn("void EachFn(", recursive)
        self.assertIn("void AddFn(", recursive)
        asynchronous = source(self.restored, "AsyncScope")
        self.assertNotIn("DisplayClass", asynchronous)
        self.assertIn("async Task<int> ReadFn()", asynchronous)
        folded = {"Positive": positive, "Mixed": mixed, "GenericLocal": generic, "StaticQuery": query,
                  "ParentScope": parent, "AsyncScope": asynchronous, "ParentCall": recursive, "LoopScope": loop}
        for owner in ("GenericOwner", "Partial", "NestedScope", "StructScope", "DelegateOnly", "AsyncDelegate"):
            folded[owner] = source(self.restored, owner)
            self.assertNotIn("DisplayClass", folded[owner])
        self.check_recompiled_behavior(folded)
        # A refused closure decompiles exactly as it did before.
        self.assertEqual(source(self.restored, "Clash"), source(self.obfuscated, "Clash"))
        self.assertIn("DisplayClass", source(self.restored, "Clash"))

    def check_recompiled_behavior(self, folded: dict):
        # Compile both versions together so the same inputs reach each implementation.
        project = self.root / "roundtrip"
        project.mkdir()
        (project / "Check.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
            '<OutputType>Exe</OutputType></PropertyGroup></Project>', encoding="utf-8")
        (project / "Original.cs").write_text(SOURCE.replace("namespace Synth", "namespace Original"),
                                             encoding="utf-8")
        for name, code in folded.items():
            # Some ilspycmd versions append their update notification to stdout.
            code = code.partition("You are not using the latest version of the tool")[0]
            (project / f"{name}.cs").write_text(code, encoding="utf-8")
        (project / "Program.cs").write_text("""
using System;
using System.Collections.Generic;
foreach (int seed in new[] { -4, 0, 13 })
{
    if (new Original.StructScope().Run(seed) != new Synth.StructScope().Run(seed))
        throw new Exception("Struct captures changed");
    if (await new Original.AsyncDelegate().Run(seed)() != await new Synth.AsyncDelegate().Run(seed)())
        throw new Exception("Async delegate capture changed");
    if (await new Original.AsyncScope().Run(seed) != await new Synth.AsyncScope().Run(seed))
        throw new Exception("Async capture changed after suspension");
}
foreach (var items in new[] { Array.Empty<int>(), new[] { 1 }, new[] { -4, 0, 1, 2, 2, 8 } })
{
    if (!System.Linq.Enumerable.SequenceEqual(new Original.StaticQuery().Run(items),
                                               new Synth.StaticQuery().Run(items)))
        throw new Exception("Noncapturing lambdas changed the query");
    var original = new Original.Positive { items = items };
    var restored = new Synth.Positive { items = items };
    for (int seed = -10; seed <= 10; seed++)
        if (original.Run(seed) != restored.Run(seed))
            throw new Exception($"Capture changed at seed {seed}");
    var xs = new List<int>(items);
    if (new Original.ParentCall().Run(items) != new Synth.ParentCall().Run(items))
        throw new Exception("Recursive callback lost a capture");
    if (new Original.GenericLocal().Run(xs) != new Synth.GenericLocal().Run(xs))
        throw new Exception("Generic instantiations lost shared state");
    if (new Original.GenericOwner().Run(xs) != new Synth.GenericOwner().Run(xs)
        || new Original.Partial().Run(xs) != new Synth.Partial().Run(xs)
        || new Original.DelegateOnly().Run(xs) != new Synth.DelegateOnly().Run(xs)
        || new Original.NestedScope().Run(items) != new Synth.NestedScope().Run(items))
        throw new Exception("A folded closure lost shared state");
    if (new Original.Mixed().Run(xs) != new Synth.Mixed().Run(xs))
        throw new Exception("Direct and delegate calls no longer share state");
    var rows = new List<int[]> { items, new[] { 5, 6 }, items };
    var expected = new Original.LoopScope().Run(rows);
    var actual = new Synth.LoopScope().Run(rows);
    if (expected.Count != actual.Count) throw new Exception("Missing callbacks");
    for (int pass = 0; pass < 2; pass++)
        for (int i = actual.Count - 1; i >= 0; i--)
            if (expected[i]() != actual[i]()) throw new Exception("Loop capture changed");
    foreach (var flip in new[] { false, true })
        if (new Original.ParentScope().Run(rows, flip) != new Synth.ParentScope().Run(rows, flip))
            throw new Exception("Child scopes no longer share the parent's captures");
}
""", encoding="utf-8")
        pl.run(["dotnet", "run", "--project", project, "-c", "Release"], check=True)


if __name__ == "__main__":
    unittest.main()
