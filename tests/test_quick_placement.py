"""A working click alone cannot prove a popup opened in the right place."""
from pathlib import Path
import tempfile
import unittest

from verify_unity_run import check_quick_placement


class QuickPlacement(unittest.TestCase):
    def test_detects_shifted_and_missing_menus(self):
        with tempfile.TemporaryDirectory() as directory:
            original = Path(directory) / "original.log"
            restored = Path(directory) / "restored.log"
            natural = "(x:-2400, y:880, width:370, height:100)"
            owner = "(x:-2400, y:880, width:390, height:205)"
            picker = "(x:0, y:536, width:362, height:200)"
            original.write_text(f"original-repeat-natural {natural}\noriginal-repeat {owner}\n"
                                f"original-picker {picker}\noriginal-repeat-advanced {owner}\n")
            rows = []
            for i in range(5):
                primary = i in (1, 2)
                panel = "(x:280, y:320, width:390, height:205.33)" if primary else owner
                popup = "(x:547.33, y:394.67, width:362, height:200)" if primary else picker
                rows.extend([f"Quick natural {i} {natural}", f"Quick owner {i} {panel}",
                             f"Quick picker {i} {popup}"])
            body = "\n".join(rows + ["Quick Toggle selected MeshRenderer on both displays",
                                     "Live probe finished 0"])
            restored.write_text(body)
            check_quick_placement(original, restored)
            for bad in (body.replace("y:536", "y:535"), body.replace("547.33", "559.33"),
                        body.replace("Quick picker 4", "Quick picker 3"),
                        body.replace("width:370", "width:350")):
                restored.write_text(bad)
                with self.assertRaises(ValueError):
                    check_quick_placement(original, restored)
