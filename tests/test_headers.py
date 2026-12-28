import importlib.util
from pathlib import Path
import tempfile
import unittest

SPEC = importlib.util.spec_from_file_location(
    "check_headers", Path(__file__).resolve().parents[1] / "reverse-engineering/tools/check-headers.py")
CHECKER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(CHECKER)


class LocalStatusTests(unittest.TestCase):
    def errors(self, mapping):
        with tempfile.TemporaryDirectory() as root:
            Path(root, "Sample.cs").write_text(
                "// Reconstructed from: Sample.cs\n//\n" + mapping +
                "// Audit status: LOCAL -- reviewed\n\ninternal class Sample { }\n", encoding="utf-8")
            errors, warnings, stats = CHECKER.check(root)
            self.assertFalse(warnings)
            self.assertEqual(stats["audit:LOCAL"], 1)
            return sum(errors.values(), [])

    def test_local_file_needs_no_mapping(self):
        self.assertEqual(self.errors(""), [])

    def test_local_file_cannot_claim_a_member(self):
        self.assertEqual(len(self.errors("//   Shipped -> Sample, line 5\n//\n")), 1)


if __name__ == "__main__":
    unittest.main()
