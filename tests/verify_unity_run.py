"""Require positive evidence for each tested workflow, even when Unity exits cleanly."""
import argparse
from collections import Counter
from pathlib import Path
import re


def read(path):
    return path.read_text(encoding="utf-8", errors="replace")


def check(path, *required):
    log = read(path)
    for pattern in required:
        if not re.search(pattern, log, re.MULTILINE):
            raise ValueError(f"{path.name} missing {pattern}")
    failure = re.search(r"^(?:FAIL |Assertion failed on expression:|Window issue |[A-Za-z.]*Exception:|.*could not patch |.*error CS[0-9]+:)", log, re.MULTILINE)
    if failure:
        raise ValueError(f"{path.name} reported {failure.group()}")
    print(f"PASS {path.name}")
    return log


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("inventory", "batch", "gui", "play", "export", "fbx"):
        parser.add_argument(f"--{name}", type=Path, required=True)
    args = parser.parse_args()
    inventory = check(args.inventory, r"^FINISHED .*dirty=False", r"^PASS copy ", r"^Regression suite passed",
                      r"^Clip binding round trips [1-9]", r"^Avatar preview checked [1-9]")
    templates = re.findall(r"^PASS template (.+)$", inventory, re.MULTILINE)
    if len(set(templates)) != 13:
        raise ValueError(f"Expected 13 distinct templates, got {len(set(templates))}")
    check(args.batch, "^Repaired controller copies,", "^Hamburger menu standalone", "^Batch layer repair,", "^Nested layer categories,",
          "^In-place controller merge,", "^Controller defaults smoke passed", "^Window commands, root tree", "^Driver occurrence",
          "^Simulation writeback survived", "^Layer mask, insertion", "^Avatar references, playable repair",
          "^Transition search, folder import", "^Collider move, contact conversions", "return code 0")
    gui = check(args.gui, "^Preview selected Apply,", "^Window smoke finished with 0 errors", "^Scene handle drag passed",
                "^Motion sampling and ghost capture passed", "^Simulation isolation passed")
    for component in ("VRCPhysBone", "VRCPhysBoneCollider", "VRCContactSender", "VRCContactReceiver"):
        if f"Inspecting {component} in " not in gui:
            raise ValueError(f"No inspector fixture for {component}")
    expected = Counter(("pull pull pull spring stiffness immobile gravity gravityFalloff radius maxAngleX maxAngleZ "
                        "limitRotation.x limitRotation.y limitRotation.z stretchMotion maxStretch maxSquish").split())
    results = re.findall(r"^Gesture result scale=([^)]+[)]) ([^=]+)=[^ ]+ errors=0$", gui, re.MULTILINE)
    if Counter(key for _, key in results) != expected or len({scale for scale, key in results if key == "pull"}) != 3:
        raise ValueError("Missing handle gestures or scale coverage")
    check(args.play, "^Play Mode exit, multi-target writeback and Undo passed")
    check(args.fbx, "^Embedded FBX clip discovery, import and duplicate prevention passed", "return code 0")
    check(args.export, "^Local avatar export passed [1-9]", "^Bundle reload passed with [1-9]", "return code 0")
    print("Verified all six evidence files")


if __name__ == "__main__":
    main()
