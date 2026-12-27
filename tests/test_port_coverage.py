from pathlib import Path
from runpy import run_path
from tempfile import TemporaryDirectory
from unittest import TestCase


tool = Path(__file__).resolve().parents[1] / "reverse-engineering/tools/port-coverage.py"
parse_claims = run_path(str(tool))["parse_claims"]


class SourceMappingTests(TestCase):
    def test_separate_source_blocks_keep_their_own_line_numbers(self):
        with TemporaryDirectory() as folder:
            path = Path(folder) / "Shared.cs"
            path.write_text(
                "// Reconstructed from: First.cs\n"
                "//   Add -> Create, line 10\n"
                "// Reconstructed from: Second.cs\n"
                "//   Other.cs\n"
                "//   Create -> Create, lines 12-16\n"
                "class Shared {}\n",
                encoding="utf-8",
            )
            self.assertEqual(list(parse_claims(path)), [
                (["First.cs"], [(10, "ported")]),
                (["Second.cs", "Other.cs"], [((12, 16), "ported")]),
            ])
