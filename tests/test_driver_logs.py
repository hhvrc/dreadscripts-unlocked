"""Reject false positives when Unity exits cleanly after a layout regression."""
from pathlib import Path
import tempfile
import unittest

from verify_unity_run import check_driver_dock, check_driver_fields


class DriverLogs(unittest.TestCase):
    def test_resize_requires_real_dock_changes_and_no_layout_warnings(self):
        with tempfile.TemporaryDirectory() as directory:
            log = Path(directory) / "dock.log"
            body = "".join(f"Dock step {step} width={width} docked=True\n"
                           for step, width in enumerate([320, 520, 520, 320]))
            body += "Docked driver narrow, widen and restore passed\n"
            log.write_text(body)
            check_driver_dock(log)
            for bad in (body.replace("520", "320"), body + "GUILayout: Mismatched LayoutGroup.repaint\n"):
                log.write_text(bad)
                with self.assertRaises(ValueError):
                    check_driver_dock(log)

    def test_changed_popup_height_fails_even_if_callback_succeeded(self):
        with tempfile.TemporaryDirectory() as directory:
            original, restored = [Path(directory) / name for name in ("original.log", "restored.log")]
            body = "".join(f"Driver anchor {label} 12 12 279 22\n"
                           for label in ("Count", "Add", "Set", "Hat", "True", "Random"))
            body += "Driver fields float, int, add, random range and chance passed\n"
            body += "Driver target, operation and Boolean popup callbacks passed\n"
            original.write_text(body)
            body += "Boolean target rejects Add passed\n"
            restored.write_text(body)
            check_driver_fields(original, restored)
            restored.write_text(body.replace("279 22", "279 18", 1))
            with self.assertRaisesRegex(ValueError, "anchors differ"):
                check_driver_fields(original, restored)
