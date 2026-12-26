import math
from pathlib import Path
import tempfile
import unittest

from simulation_trace import check_focus_trace, compare_response


def samples(hz=50, scale=1, offset=0, held=0, freeze=12):
    for i in range(11 * hz + 1):
        t = i / hz
        x = .15 * math.sin(math.tau * t) if 1 <= t < 9 else 0
        drive = math.sin(math.tau * (t - offset)) if 1 <= t < 9 else 0
        a, b = 10 * scale * drive, 1.5 * drive
        if t >= freeze:
            a = b = 1
        elif t >= 9:
            a = held
        yield f"{t},{x},{a},{b}\n"


class SimulationTrace(unittest.TestCase):
    def test_accepts_different_update_rates_but_rejects_wrong_response(self):
        with tempfile.TemporaryDirectory() as directory:
            old = Path(directory) / "original.csv"
            new = Path(directory) / "restored.csv"
            old.write_text("".join(samples()))
            new.write_text("".join(samples(hz=125)))
            self.assertEqual(compare_response(old, new), (551, 1376))
            for options in (dict(scale=0), dict(scale=.7), dict(offset=.1), dict(held=3),
                            dict(freeze=4), dict(hz=5)):
                with self.subTest(options=options):
                    new.write_text("".join(samples(**options)))
                    with self.assertRaises(ValueError):
                        compare_response(old, new)

    def test_focus_transition_requires_real_frames_and_both_joints(self):
        def capture(wake, freeze=False, fixed_frame=False):
            for i in range(151):
                t = i / 10
                x = .15 * math.sin(math.tau * t) if 1 <= t < 9 else 0
                focus = int(wake and 3 <= t < 10)
                frame = min(i, 100) if wake and i > 30 and not fixed_frame else 0
                angle = math.sin(math.tau * t) if focus else 0
                b = 1 if focus and freeze else angle
                request = int(4 <= t < 9 or t >= 12)
                yield f"{t},{x},{angle},{b},{frame},{focus},{request}\n"

        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "focus.csv"
            for wake in (False, True):
                path.write_text("".join(capture(wake)))
                self.assertEqual(check_focus_trace(path, wake), 151)
                with self.assertRaises(ValueError):
                    check_focus_trace(path, not wake)
            for options in (dict(freeze=True), dict(fixed_frame=True)):
                path.write_text("".join(capture(True, **options)))
                with self.assertRaises(ValueError):
                    check_focus_trace(path, True)
