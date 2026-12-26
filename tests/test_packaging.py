"""Regression coverage for in-place package updates. Run with Python unittest."""
import os
from pathlib import Path
import sys
import tempfile
import unittest
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "vpm"))
from build_listing import build_zip
from verify_candidate import check_upgrade_paths


class PackageUpgrade(unittest.TestCase):
    def test_in_place_upgrade_rejects_renames(self):
        prior = {"package.json", "Editor/Old.cs"}
        check_upgrade_paths(prior, prior | {"Editor/Extra.cs"})
        with self.assertRaisesRegex(ValueError, "Editor/Old.cs"):
            check_upgrade_paths(prior, {"package.json", "Editor/New.cs"})

    def test_rejects_unresolved_lfs_files(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            source = directory / "Package"
            source.mkdir()
            (source / "0Harmony.dll").write_bytes(b"version https://git-lfs.github.com/spec/v1\n")
            with self.assertRaisesRegex(ValueError, "Git LFS pointer"):
                build_zip(source, {"name": "test", "version": "1.0.0"}, True, output_dir=directory)

    def test_in_place_upgrade_detects_equal_length_edit(self):
        with tempfile.TemporaryDirectory() as temporary:
            directory = Path(temporary)
            source = directory / "Package"
            source.mkdir()
            (source / "package.json").write_text("{}")
            script = source / "Example.cs"
            manifest = {"name": "test", "version": "1.0.0"}

            def build():
                path, digest = build_zip(source, manifest, True, output_dir=directory)
                with ZipFile(path) as archive:
                    return digest, {info.filename: info.date_time for info in archive.infolist()}

            script.write_text("class A {}")
            first = build()
            os.utime(script, (1700000000, 1700000000))
            self.assertEqual(first, build())
            script.write_text("class B {}")
            os.utime(script, (1700000000, 1700000000))
            second = build()
            self.assertNotEqual(first[0], second[0])
            self.assertNotEqual(first[1]["Example.cs"], second[1]["Example.cs"])
            self.assertEqual(first[1]["package.json"], second[1]["package.json"])
            self.assertEqual(second, build())


if __name__ == "__main__":
    unittest.main()
