"""Tests for renaming a virtual method with its overrides. Run with python scripts/test_virtual_renames.py."""
import contextlib
import io
import json
from pathlib import Path
import shutil
import tempfile
import unittest

import pipeline as pl
import refresh_renames as rr
from test_local_functions import PROJECT

SOURCE = """
namespace Synth
{
    public interface IThing { void Touch(); }
    public abstract class Base
    {
        public abstract int Calc(int x);
        public virtual int Calc(string x) => 0;
        public virtual void Touch() { }
        public virtual void Free() { }
        public override string ToString() => "";
    }
    public class Middle : Base { public override int Calc(int x) => x; }
    public class Leaf : Middle, IThing
    {
        public override int Calc(int x) => base.Calc(x) + 1;
        public virtual void Unrelated() { }
    }
}
"""


class VirtualRenames(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tool = pl.ensure_ilrename()
        cls.root = Path(tempfile.mkdtemp(prefix="virtual_renames_"))
        cls.addClassCleanup(shutil.rmtree, cls.root, ignore_errors=True)
        project = cls.root / "src"
        project.mkdir()
        (project / "Synth.cs").write_text(SOURCE, encoding="utf-8")
        (project / "Synth.csproj").write_text(PROJECT, encoding="utf-8")
        pl.run(["dotnet", "build", project / "Synth.csproj", "-c", "Release", "--nologo",
                "-o", cls.root / "build"], check=True)
        cls.dll = cls.root / "build" / "Synth.dll"

    def names(self, dll):
        template = self.root / "template.json"
        pl.ilrename_template(self.tool, dll, template, all_members=True)
        text = template.read_text(encoding="utf-8-sig")
        keys = rr.parse_map(text)[0]
        # Overloads share a label, so tell them apart by the signature in the annotation.
        return {(k.rsplit("#", 1)[0].removeprefix("Synth."), "String" if "(String)" in e.generated[0] else ""): k
                for k, e in keys.items() if "::" in k}

    def apply(self, mapping):
        keys, out, map_path = self.names(self.dll), self.root / "out.dll", self.root / "map.json"
        out.unlink(missing_ok=True)
        map_path.write_text(json.dumps({keys[k]: v for k, v in mapping.items()}), encoding="utf-8")
        with contextlib.redirect_stderr(io.StringIO()) as log:
            try:
                pl.ilrename_apply(self.tool, self.dll, out, map_path)
            except SystemExit:
                self.assertFalse(out.exists())
                return None, log.getvalue()
        return {label for label, _ in self.names(out)}, log.getvalue()

    def test_naming_any_member_renames_the_family(self):
        for owner in ("Base", "Middle", "Leaf"):
            names, _ = self.apply({(f"{owner}::Calc", ""): "Compute"})
            self.assertLessEqual({"Base::Compute", "Middle::Compute", "Leaf::Compute"}, names)
            self.assertIn("Base::Calc", names)  # The other overload is a different slot
            self.assertNotIn("Leaf::Calc", names)

    def test_outside_or_interface_member_is_left_alone(self):
        # Leaf inherits Touch as its implementation of IThing.
        names, _ = self.apply({("Base::ToString", ""): "Describe", ("Base::Touch", ""): "Poke",
                               ("Base::Free", ""): "Release"})
        self.assertLessEqual({"Base::ToString", "Base::Touch", "Base::Release"}, names)

    def test_conflicting_names_stop_the_run(self):
        names, log = self.apply({("Base::Calc", ""): "Compute", ("Leaf::Calc", ""): "Evaluate"})
        self.assertIsNone(names)
        self.assertIn("same override family", log)

    def test_capturing_another_virtual_stops_the_run(self):
        names, log = self.apply({("Base::Free", ""): "Unrelated"})
        self.assertIsNone(names)
        self.assertIn("same override family", log)


if __name__ == "__main__":
    unittest.main()
