"""Check that an incomplete or failed run cannot be reported as full coverage."""
from contextlib import redirect_stderr
from io import StringIO
from pathlib import Path
import unittest

from verify_unity_run import check_log, missing_evidence, parse_args


class Evidence(unittest.TestCase):
    base = [arg for name in ("inventory", "batch", "gui", "play", "export", "fbx")
            for arg in ("--" + name, name + ".log")]

    def test_failure_survives_a_successful_retry(self):
        success = "Live probe finished 0\nExiting batchmode with return code 0\n"
        for error in ("Live probe finished 1", "Live probe finished -1",
                      "Exiting batchmode with return code 2", "UnityEngine.GUI2Exception: error"):
            with self.subTest(error=error), self.assertRaisesRegex(ValueError, "reported"):
                check_log(Path("session.log"), error + "\n" + success, "^Live probe finished 0$")

    def test_base_run_does_not_prove_parity(self):
        missing = missing_evidence(parse_args(self.base))
        for name in ("--preview-storage", "--hierarchy-layouts", "--simulation-startup",
                     "--edge-popups", "--special-nodes", "--native-rows"):
            self.assertIn(name, missing)
        errors = StringIO()
        with redirect_stderr(errors), self.assertRaises(SystemExit):
            parse_args(self.base + ["--full"])
        self.assertIn("Missing full-suite evidence", errors.getvalue())

    def test_superset_layouts_cover_their_basic_checks(self):
        opts = parse_args(self.base + ["--native-rows", "left", "primary", "dock",
                                      "--hierarchy-layouts", "a", "b", "c", "d", "e", "f"])
        missing = missing_evidence(opts)
        for key in ("--rows", "--docked-rows", "--hierarchy-drops"):
            self.assertNotIn(key, missing)
        self.assertIn("--blend", missing)
