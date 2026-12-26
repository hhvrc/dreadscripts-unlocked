import unittest
from verify_unity_run import check_edge_popup


class EdgePopup(unittest.TestCase):
    def test_window_bounds_and_scale(self):
        left = "Edge popup at (-1417.00, 792.00) scale=1 bounds=-1417,792,-1194,1014"
        primary = "Edge popup at (1402.67, 311.33) scale=1.5 bounds=2104,467,2419,810"
        check_edge_popup(left, 1)
        check_edge_popup(primary, 1.5)
        for log in ("", left, primary + "\n" + primary, primary.replace("2104", "1403"),
                    primary.replace("2419", "2104"), primary.replace("467", "471")):
            with self.assertRaises(ValueError):
                check_edge_popup(log, 1.5)
