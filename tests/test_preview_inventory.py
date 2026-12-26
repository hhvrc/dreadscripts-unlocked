import unittest

from verify_unity_run import check_binding_moves, check_mapped_templates, check_preview_inventory


class PreviewInventory(unittest.TestCase):
    def test_requires_one_complete_preview_run(self):
        report = ("PhysBone 53\nPhysBoneCollider 22\n"
                  "Avatar preview Apply, Undo, Apply All, Stop and reload passed for 53 PhysBones\n")
        check_preview_inventory(report)
        for bad in (report.replace("for 53", "for 34"), report.replace("53", "1"),
                    report + report, report.splitlines()[0], ""):
            with self.assertRaises(ValueError):
                check_preview_inventory(bad)

    def test_requires_template_import_on_each_controller_copy(self):
        one = "PASS copy Yuna FX layers=11 states=37 edges=46\n"
        mapped = "PASS mapped template Yuna FX after reimport\n"
        report = one + mapped
        check_mapped_templates(report + report.replace("Yuna FX", "Gestures"))
        for bad in ("", one, mapped, report + mapped, report + one, one + mapped.replace("FX", "Hands")):
            with self.assertRaises(ValueError):
                check_mapped_templates(bad)

    def test_requires_matching_key_checks(self):
        moved = "Clip binding round trips 22281\n"
        keys = "Verified forward and return curve keys and old path removal 22281\n"
        inventory = "Clips 2167 numeric curves 22058 object curves 223\n"
        check_binding_moves(inventory + moved + keys)
        for bad in (keys, moved, moved + keys.replace("22281", "20"), (moved + keys) * 2,
                    (moved + keys).replace("22281", "0"), (moved + keys).replace("22281", "22058")):
            with self.assertRaises(ValueError):
                check_binding_moves(inventory + bad)
