import unittest
from verify_unity_run import collision_angles, collision_responses


class CollisionMeasurements(unittest.TestCase):
    def test_requires_deflection_and_recovery_in_both_directions(self):
        angles = [0, -18, 0, 18, 0]
        log = "".join(f"Collision phase={i} frames=30 mean={value}\n" for i, value in enumerate(angles))
        self.assertEqual(collision_angles(log), angles)
        for bad in (log + log, log.replace("frames=30", "frames=1"), log.replace("-18", "18"),
                    log.replace("mean=0", "mean=3"), log.replace("phase=3", "phase=2")):
            with self.assertRaises(ValueError):
                collision_angles(bad)

    def test_transients_and_contact_state(self):
        ranges = [(0, 0), (-18, -6), (-12, 0), (6, 18), (0, 11)]
        log = "".join(f"Response phase={i} min={a} max={b} settled=6 "
                      f"overlaps={30 if i == 1 else 0} colliding=0\n"
                      for i, (a, b) in enumerate(ranges))
        means = [0, -18, 0, 18, 0]
        collision_responses(log, means)
        collision_responses(log.replace("min=6", "min=-8"), means)
        for bad in (log + log, log.replace("settled=6", "settled=46"), log.replace("min=-18", "min=-25"),
                    log.replace("max=18", "max=12"),
                    log.replace("max=-6", "max=6"), log.replace("overlaps=30", "overlaps=0"),
                    log.replace("colliding=0", "colliding=1")):
            with self.assertRaises(ValueError):
                collision_responses(bad, means)
