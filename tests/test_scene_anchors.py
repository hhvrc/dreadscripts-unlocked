import unittest

from verify_unity_run import check_scene_anchors, check_selector_bounds


class SceneAnchors(unittest.TestCase):
    def test_positions_must_follow_requested_anchor(self):
        grid = (("TopLeft", "Top", "TopRight"), ("Left", "Middle", "Right"),
                ("BottomLeft", "Bottom", "BottomRight"))
        log = "".join(f"Overlay {name} title=(x:{100 * x}, y:{100 * y}, width:60, height:16)\n"
                      for y, row in enumerate(grid) for x, name in enumerate(row))
        check_scene_anchors(log)
        for bad in (log.replace("TopLeft", "BottomLeft"), log.replace("Top title=(x:100", "Top title=(x:0"),
                    log.replace("Middle title=(x:100", "Middle title=(x:125"), log.replace("y:200", "y:100")):
            with self.assertRaises(ValueError):
                check_scene_anchors(bad)

    def test_selector_gear_must_fit_inside_panel(self):
        log = "Collision selector bounds 8 270 250 296 gear 231 274 249 292\n"
        check_selector_bounds(log)
        for bad in ("", log * 2, log.replace("249", "253"), log.replace("274", "268"),
                    log.replace("292", "299"), log.replace("231", "249"), log.replace("250", "300")):
            with self.assertRaises(ValueError):
                check_selector_bounds(bad)
