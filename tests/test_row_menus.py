from pathlib import Path
import tempfile
import unittest

from verify_unity_run import check_animation_rows, check_hierarchy_drop, check_row_menus


class RowMenus(unittest.TestCase):
    def test_row_edits_need_both_observed_results(self):
        log = "\n".join([
            "Row drop observed at step 2", "Row drop observed at step 8",
            "Property picker matched the clicked Animation row",
            "Type picker matched the clicked Animation row",
            "Detached type picker matched the clicked Animation row",
            "Detached property picker matched the clicked Animation row",
            "Mixed row drag selected the first GameObject",
            "Mixed Add Property drop added two active curves and one Undo restored the edited binding",
            "Active drop applied during DragPerform",
            "Active drop below Add Property and Undo passed",
            "Animation row type change and Undo passed",
            "Unresolved target search and type change passed",
            "Removed component property discovery passed",
            "Animation row drop, property picker, type picker and Shift preview passed",
        ])
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "rows.log"
            path.write_text(log)
            check_animation_rows(path, docked=False)
            for marker in ("Row drop observed at step 2", "Row drop observed at step 8",
                           "Property picker matched the clicked Animation row",
                           "Type picker matched the clicked Animation row",
                           "Detached type picker matched the clicked Animation row",
                           "Detached property picker matched the clicked Animation row",
                           "Mixed row drag selected the first GameObject",
                           "Mixed Add Property drop added two active curves and one Undo restored the edited binding",
                           "Active drop applied during DragPerform"):
                path.write_text(log.replace(marker, ""))
                with self.assertRaises(ValueError):
                    check_animation_rows(path, docked=False)

    def test_native_origins_and_popup_placement(self):
        commands = ["Set Property Name", "Set Type", "Set Type", "Set Property Name"]
        full = ("Animation full menu at (460.00, 310.67) owner=(x:310) scale=1.50\n"
                "Animation full entries Remove Property||Set Property Name|Set Type|Edit Property\n"
                "Animation full bounds 690 466 972 588\n")
        log = full + "\n".join(
            "Animation clicked row 320 300 280 20\n"
            f"Animation menu at (460.00, 310.67) owner=(x:310) scale=1.50\n"
            f"Animation selected {command} scale=1.50\n"
            "Animation active 690 570 1029 870  (UnityEditor.PopupWindow)\n"
            "Animation native menu 690 466 972 507"
            for command in commands
        )
        check_row_menus(log, 1.5)
        check_row_menus(log)  # Docked windows can use either display.
        with self.assertRaises(ValueError):
            check_row_menus(log.replace("690 570", "690 468", 1))
        for changed in (log.removeprefix(full), log.replace(full, full * 2),
                        log.replace("|Edit Property", ""), log.replace("|Edit Property", "|Edit Property|Edit Property"),
                        log.replace("Property||", "Property|||"),
                        log.replace("Property||", "Property|"),
                        log.replace("972 588", "972 507"),
                        log.replace("native menu 690", "native menu 694", 1),
                        log.replace("690 466", "694 466", 1),
                        log.replace("690 570", "0 570", 1),
                        log.replace("320 300 280 20", "320 305 280 20", 1),
                        log.replace("320 300 280 20", "320 300 80 20", 1),
                        log.replace("Animation clicked row", "Missing", 1),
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
            for layout, sx, tx in (("Left", -2216, -1870), ("Primary", 320, 940),
                                   ("Docked", 320, -1870), ("Docked", -2216, 940)):
                details = (f"Native drag layout {layout} docked={layout == 'Docked'} "
                           f"sourceScale={1 if sx < 0 else 1.5:.2f} targetScale={1 if tx < 0 else 1.5:.2f}\n")
                measured = details + log.replace("-2216", str(sx)).replace("-1870", str(tx))
                path.write_text(measured)
                check_hierarchy_drop(path, True, layout)
                for bad in (measured.replace("targetScale=", "targetScale=2"),
                            measured.replace("docked=", "missing="), measured.replace(details, ""),
                            measured.replace(str(sx), str(-sx))):
                    path.write_text(bad)
                    with self.assertRaises(ValueError):
                        check_hierarchy_drop(path, True, layout)
            for bad in (log.replace(start, ""), log.replace(drop, drop + "\n" + drop),
                        log.replace(drop, drop[:-3] + "900"), log.replace("True", "False")):
                path.write_text(bad)
                with self.assertRaises(ValueError):
                    check_hierarchy_drop(path, True)
