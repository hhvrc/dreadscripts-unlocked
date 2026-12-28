"""Exercise the real tag publisher in a scratch checkout without touching the live index."""
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
import zipfile


ROOT = Path(__file__).resolve().parents[1]


class Release(unittest.TestCase):
    def test_listing(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            vpm = root / "vpm"
            vpm.mkdir()
            for name in ("index.json", "build_listing.py"):
                shutil.copyfile(ROOT / "vpm" / name, vpm / name)
            index = vpm / "index.json"
            before = json.loads(index.read_text(encoding="utf-8"))["packages"]
            version = "0.0.0-ci.1"
            guids = set()
            for package in (ROOT / "unity/Assets").glob("com.dreadscripts.unlocked.*"):
                if not package.is_dir():
                    continue
                folder = shutil.copytree(package, root / "unity/Assets" / package.name)
                for asset in folder.rglob("*"):
                    if asset.suffix != ".meta":
                        self.assertTrue(Path(str(asset) + ".meta").is_file(), f"Missing metadata for {asset}")
                for meta in folder.rglob("*.meta"):
                    self.assertTrue(meta.with_suffix("").exists(), meta)
                    match = re.search(r"^guid: ([a-f0-9]{32})$", meta.read_text(encoding="utf-8-sig"), re.M)
                    self.assertIsNotNone(match, meta)
                    self.assertNotIn(match[1], guids, meta)
                    guids.add(match[1])
                manifest = folder / "package.json"
                data = json.loads(manifest.read_text(encoding="utf-8"))
                self.assertEqual(data["name"], folder.name)
                data["version"] = version
                manifest.write_text(json.dumps(data), encoding="utf-8")

            def publish():
                return subprocess.run([sys.executable, "vpm/build_listing.py", "--write", "--version", version],
                                      cwd=root, capture_output=True, text=True)

            result = publish()
            self.assertEqual(result.returncode, 0, result.stderr)
            after = json.loads(index.read_text(encoding="utf-8"))["packages"]
            # A package that has not been released yet is added to the listing.
            self.assertLessEqual(set(before), set(after))
            self.assertEqual(set(after), {p.name for p in (root / "unity/Assets").iterdir()})
            self.assertEqual(len(list((vpm / "dist").glob("*.zip"))), 4)
            for name, package in after.items():
                versions = package["versions"]
                entry = versions.pop(version)
                self.assertEqual(versions, before.get(name, {"versions": {}})["versions"])
                archive = vpm / "dist" / f"{name}-{version}.zip"
                self.assertEqual(entry["zipSHA256"], hashlib.sha256(archive.read_bytes()).hexdigest())
                self.assertTrue(entry["url"].endswith(f"/v{version}/{archive.name}"))
                with zipfile.ZipFile(archive) as z:
                    self.assertIsNone(z.testzip())
                    self.assertEqual(json.loads(z.read("package.json")),
                                     {k: v for k, v in entry.items() if k not in ("url", "zipSHA256")})
            good = index.read_bytes()
            (folder / "changed.txt").write_text("changed")
            self.assertNotEqual(publish().returncode, 0)
            self.assertEqual(index.read_bytes(), good)
