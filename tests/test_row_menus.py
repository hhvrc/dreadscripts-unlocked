from pathlib import Path
import tempfile
import unittest

from verify_unity_run import check_hierarchy_drop, check_row_menus


class RowMenus(unittest.TestCase):
    def test_native_origins_and_popup_placement(self):
        commands = ["Set Property Name", "Set Type", "Set Type", "Set Property Name"]
        log = "\n".join(
            f"Animation menu at (460.00, 310.67) owner=(x:310) scale=1.50\n"
            f"Animation selected {command} scale=1.50\n"
            "Animation active 690 468 1029 768  (UnityEditor.PopupWindow)\n"
            "Animation native menu 690 466 972 507"
            for command in commands
        )
        check_row_menus(log, 1.5)
        for changed in (log.replace("690 466", "694 466", 1),
                        log.replace("690 468", "0 468", 1),
                        log.replace("Set Type", "Set Property Name", 1),
                        log.replace("Animation active", "Missing", 1)):
            with self.assertRaises(ValueError):
                check_row_menus(changed, 1.5)
        with self.assertRaises(ValueError):
            check_row_menus(log, 1.0)

    def test_native_drop_rejects_missing_start_wrong_target_and_duplicates(self):
        start = "UnityEditor.GameObjectsTreeViewDragging:StartDrag (item)"
        drop = "Animation received native Hat drag update and perform at -1870 939"
        log = "\n".join(["Native drag ready -2216 913 -1870 939 add=True",
                         "Hierarchy started native Hat drag", start, drop,
                         "Native Hierarchy to Animation add and Undo passed", "Live probe finished 0"])
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "drag.log"
            path.write_text(log)
            check_hierarchy_drop(path, True)
            for bad in (log.replace(start, ""), log.replace(drop, drop + "\n" + drop),
                        log.replace(drop, drop[:-3] + "900"), log.replace("True", "False")):
                path.write_text(bad)
                with self.assertRaises(ValueError):
                    check_hierarchy_drop(path, True)
