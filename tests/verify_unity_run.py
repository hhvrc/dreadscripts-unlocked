"""Require positive evidence for each tested workflow, even when Unity exits cleanly."""
import argparse
from collections import Counter
from pathlib import Path
import re
import sys
from simulation_trace import check_focus_trace, compare_response


def read(path):
    return path.read_text(encoding="utf-8", errors="replace")


def check(path, *required):
    return check_log(path, read(path), *required)


def check_log(path, log, *required):
    for pattern in required:
        if not re.search(pattern, log, re.MULTILINE):
            raise ValueError(f"{path.name} missing {pattern}")
    # A persistent editor may report more than one result in a single log.
    # A successful probe must never mask another probe's nonzero exit.
    failure = re.search(
        r"^(?:FAIL |Assertion failed on expression:|Window issue |[A-Za-z0-9_.+]+Exception:|Exception:|"
        r"Live probe finished (?!0$).*|.*\breturn code -?[1-9]\d*\b|.*could not patch |.*error CS[0-9]+:)",
        log, re.MULTILINE)
    if failure:
        raise ValueError(f"{path.name} reported {failure.group()}")
    print(f"PASS {path.name}")
    return log


def check_hierarchy_drop(path, add, layout=None):
    mode = "add" if add else "retarget"
    log = check(path, "^Hierarchy started native Hat drag$",
                "^UnityEditor.GameObjectsTreeViewDragging:StartDrag ",
                f"^Native Hierarchy to Animation {mode} and Undo passed$",
                "^Live probe finished 0$")
    points = re.findall(r"^Native drag ready (-?\d+) (-?\d+) (-?\d+) (-?\d+) add=(True|False)$", log, re.M)
    drops = re.findall(r"^Animation received native Hat drag update and perform at (-?\d+) (-?\d+)$", log, re.M)
    if len(points) != 1 or len(drops) != 1 or points[0][4] != str(add):
        raise ValueError(f"{path.name} expected a single native {mode} drop")
    sx, sy, tx, ty = map(int, points[0][:4])
    x, y = map(int, drops[0])
    if (sx, sy) == (x, y) or max(abs(x - tx), abs(y - ty)) > 2:
        raise ValueError(f"{path.name} missed measured target {(tx, ty)} at {(x, y)}")
    if layout:
        measurements = re.findall(r"^Native drag layout (\w+) docked=(True|False) "
                                  r"sourceScale=([\d.]+) targetScale=([\d.]+)$", log, re.M)
        if len(measurements) != 1:
            raise ValueError(f"{path.name} expected one measured drag layout")
        name, docked, source_scale, target_scale = measurements[0]
        if name != layout or (docked == "True") != (layout == "Docked"):
            raise ValueError(f"{path.name} expected {layout} drag")
        if layout == "Docked":
            if (sx < 0) == (tx < 0):
                raise ValueError(f"{path.name} docked drag did not cross displays")
        elif (sx < 0) != (layout == "Left") or (tx < 0) != (layout == "Left"):
            raise ValueError(f"{path.name} wrong floating display")
        if float(source_scale) != (1 if sx < 0 else 1.5) or float(target_scale) != (1 if tx < 0 else 1.5):
            raise ValueError(f"{path.name} unexpected display scales")


def check_animation_rows(path, docked):
    log = check(path, "^Active drop below Add Property and Undo passed",
                "^Property picker matched the clicked Animation row$",
                "^Type picker matched the clicked Animation row$",
                "^Detached type picker matched the clicked Animation row$",
                "^Detached property picker matched the clicked Animation row$",
                "^Mixed row drag selected the first GameObject$",
                "^Mixed Add Property drop added two active curves and one Undo restored the edited binding$",
                "^Animation row type change and Undo passed",
                "^Unresolved target search and type change passed",
                "^Removed component property discovery passed",
                "^Animation row drop, property picker, type picker and Shift preview passed")
    if bool(re.search("^Animation docked beside Scene ", log, re.MULTILINE)) != docked:
        raise ValueError(f"{path.name} wrong Animation window layout")
    immediate = len(re.findall("^Active drop applied during DragPerform$", log, re.MULTILINE))
    observed = re.findall(r"^Row drop observed at step (\d+)$", log, re.MULTILINE)
    if observed != ["2", "8"] or immediate != 1:
        raise ValueError(f"{path.name} missing retarget, preview or Add Property drop")
    return log


def check_row_menus(log, expected_scale=None):
    full_points = re.findall(r"^Animation full menu at \((-?[\d.]+), (-?[\d.]+)\) owner=.* scale=([\d.]+)$", log, re.M)
    full_bounds = re.findall(r"^Animation full bounds (-?\d+) (-?\d+) (-?\d+) (-?\d+)$", log, re.M)
    labels = re.findall(r"^Animation full entries (.*)$", log, re.M)
    if len(full_points) != 1 or len(full_bounds) != 1 or len(labels) != 1:
        raise ValueError("Expected one intact native Animation row menu")
    entries = labels[0].split("|")
    commands = ["Set Property Name", "Set Type", "Edit Property"]
    if (len(entries) < 5 or entries[-4:] != ["", *commands] or not entries[-5] or
            any(entries.count(command) != 1 for command in commands)):
        raise ValueError(f"Unexpected Animation property commands or separator: {entries}")
    points = re.findall(r"^Animation menu at \((-?[\d.]+), (-?[\d.]+)\) owner=.* scale=([\d.]+)$", log, re.M)
    bounds = re.findall(r"^Animation native menu (-?\d+) (-?\d+) (-?\d+) (-?\d+)$", log, re.M)
    commands = re.findall(r"^Animation selected (.+) scale=", log, re.M)
    if commands != ["Set Property Name", "Set Type", "Set Type", "Set Property Name"]:
        raise ValueError(f"Unexpected native row commands: {commands}")
    popups = re.findall(r"^Animation active (-?\d+) (-?\d+) (-?\d+) (-?\d+) +\(UnityEditor.PopupWindow\)$", log, re.M)
    rows = re.findall(r"^Animation clicked row (-?[\d.]+) (-?[\d.]+) ([\d.]+) ([\d.]+)$", log, re.M)
    if len(points) != 4 or len(bounds) != 4 or len(popups) != 4 or len(rows) != 4:
        raise ValueError("Expected four native row menu measurements")
    x, y, scale = map(float, full_points[0])
    left, top, right, bottom = map(int, full_bounds[0])
    if (scale != float(points[0][2]) or (x < 0) != (float(points[0][0]) < 0) or
            max(abs(x * scale - left), abs(y * scale - top)) > 2 or right <= left or
            bottom - top <= max(int(b) - int(t) for _, t, _, b in bounds)):
        raise ValueError(f"Full native menu misplaced or truncated: {full_bounds[0]}")
    for point, rect, popup, row in zip(points, bounds, popups, rows):
        x, y, scale = map(float, point)
        left, top, right, bottom = map(int, rect)
        if expected_scale is not None and (scale != expected_scale or (x < 0) != (scale == 1.0)):
            raise ValueError(f"Expected {expected_scale} scale, got {scale}")
        if right <= left or bottom <= top or max(abs(x * scale - left), abs(y * scale - top)) > 2:
            raise ValueError(f"Native row menu missed {point}: {rect}")
        px, py, right, bottom = map(int, popup)
        if right <= px or bottom <= py:
            raise ValueError(f"Invalid picker bounds: {popup}")
        # The hierarchy rows start at local X zero. Their top can change
        # with scrolling. The picker opens below the row shifted by 60 points.
        rx, ry, width, height = map(float, row)
        if not (rx <= x < rx + width and ry <= y < ry + height):
            raise ValueError(f"Menu click outside the measured row: {point}, {row}")
        if max(abs(px - x * scale), abs(py - (ry + height + 60) * scale)) > 2:
            raise ValueError(f"Picker missed the shifted row {row}: {popup}")


def check_mapped_templates(inventory):
    copies = Counter(re.findall(r"^PASS copy (.+) layers=\d+ states=\d+ edges=\d+$", inventory, re.M))
    mapped = Counter(re.findall(r"^PASS mapped template (.+) after reimport$", inventory, re.M))
    if not copies or copies != mapped:
        raise ValueError(f"Mapped template coverage mismatch: copies={copies}, mapped={mapped}")


def collision_angles(log):
    rows = re.findall(r"^Collision phase=(\d+) frames=30 mean=(-?[\d.]+)$", log, re.M)
    if [int(i) for i, _ in rows] != list(range(5)):
        raise ValueError("Expected five consecutive collision measurements")
    values = [float(x) for _, x in rows]
    if max(abs(values[i]) for i in (0, 2, 4)) > 1 or not values[1] < -5 or not values[3] > 5:
        raise ValueError(f"Missing collision or recovery: {values}")
    return values


def collision_responses(log, means):
    rows = re.findall(r"^Response phase=(\d+) min=(-?[\d.]+) max=(-?[\d.]+) settled=(\d+) "
                      r"overlaps=(\d+) colliding=(\d+)$", log, re.M)
    if [int(row[0]) for row in rows] != list(range(5)):
        raise ValueError("Expected five ordered collision responses")
    for i, (_, low, high, settled, overlaps, colliding) in enumerate(rows):
        low, high = float(low), float(high)
        if not -20 <= low <= high <= 20 or int(settled) > 45:
            raise ValueError(f"Unstable collision response: {rows[i]}")
        if not low - .001 <= means[i] <= high + .001:
            raise ValueError(f"Mean outside measured range: {rows[i]}")
        # The collider crosses the chain on the way to the left. Initial
        # movement can be negative even though the settled angle is positive.
        if (i < 3 and high > .5) or (i in (0, 4) and low < -.5):
            raise ValueError(f"Unexpected deflection direction: {rows[i]}")
        if int(overlaps) != (30 if i == 1 else 0) or int(colliding):
            raise ValueError(f"Unexpected contact response: {rows[i]}")


def check_collision(original, restored, shape, repeats=1):
    def split_runs(path):
        log = read(path)
        batch = bool(re.search(r"^BatchMode: 1,", log, re.M))
        if batch and "[Package Manager] Server::Kill -- Server was shutdown" not in log:
            raise ValueError(f"{path.name}: incomplete batch shutdown")
        runs = re.split(r"(?=^Fixture shape=)", log, flags=re.M)
        if len(runs) != repeats + 1:
            raise ValueError(f"{path.name}: expected {repeats} collision runs")
        runs[1] = runs[0] + runs[1]
        return runs[1:], batch

    reference_runs, _ = split_runs(original)
    actual_runs, batch = split_runs(restored)
    for baseline, current in zip(reference_runs, actual_runs):
        check_collision_pair(original, restored, shape, baseline, current, not batch)


def check_collision_pair(original, restored, shape, baseline, current, interactive):
    # The shipped DLL invokes a missing VRCPhysBoneColliderBase.Start once.
    # Report that defect separately. Only its exact pre-measurement stack is
    # permitted on the original, never in the restored run.
    startup, marker, samples = baseline.partition("Collision phase=0 ")
    legacy = (r"^NullReferenceException: Object reference not set to an instance of an object\n"
              r"  at DreadScripts\.ADOverhaul\.IdentifierSerializerConnector\.CollectAuthentication .*\n"
              r"  at RegRef\.IncludeInterceptor .*\n"
              r"  at DreadScripts\.ADOverhaul\.IdentifierSerializerConnector\.DefineConfiguration .*\n"
              r"  at UnityEditor\.EditorApplication\.Internal_CallUpdateFunctions .*\n")
    startup, count = re.subn(legacy, "", startup, count=1, flags=re.M)
    if count:
        print("WARNING original DLL raised a collider initialization exception before sampling")
    fixture = f"^Fixture shape={shape}$"
    reference_log = check_log(original, startup + marker + samples, fixture, "^Collision trace passed original$")
    finished = ["^Live probe finished 0$"] if interactive else []
    actual_log = check_log(restored, current, fixture, "^Collision trace passed restored$", *finished)
    reference = collision_angles(reference_log)
    actual = collision_angles(actual_log)
    collision_responses(reference_log, reference)
    collision_responses(actual_log, actual)
    if any(abs(a - b) > .5 for a, b in zip(reference, actual)):
        raise ValueError(f"Collision response differs by more than half a degree: {reference} / {actual}")


def check_selector_bounds(log):
    rows = re.findall(r"^Collision selector bounds (.+) gear (.+)$", log, re.M)
    if len(rows) != 1:
        raise ValueError("Expected one bottom-left selector measurement")
    (left, top, right, bottom), (x0, y0, x1, y1) = (map(float, row.split()) for row in rows[0])
    # Allow one GUI point for pixel snapping at fractional display scales.
    if not (left == 8 and right == 250 and top >= 0 and abs(bottom - top - 26) < .01 and
            left - 1 <= x0 < x1 <= right + 1 and top - 1 <= y0 < y1 <= bottom + 1):
        raise ValueError(f"Clipped settings gear or unexpected selector bounds: {rows}")


def check_scene_anchors(log):
    # The last BottomLeft row follows the resize and reset. Unity toolbars and
    # the editing hint can push corners inward, especially in the compact view.
    anchors = {name: (float(x), float(y)) for name, x, y in re.findall(
        r"^Overlay (\w+) title=\(x:(-?[\d.]+), y:(-?[\d.]+),", log, re.M)}
    grid = (("TopLeft", "Top", "TopRight"), ("Left", "Middle", "Right"),
            ("BottomLeft", "Bottom", "BottomRight"))
    if set(anchors) != {name for row in grid for name in row}:
        raise ValueError(f"Missing or unexpected anchor positions: {anchors}")
    for axis, lines in enumerate((grid, zip(*grid))):
        for line in lines:
            start, center, end = (anchors[name][axis] for name in line)
            if not 0 <= start < center < end:
                raise ValueError(f"Misplaced scene anchors {line}: {anchors}")
    left, middle, right = (anchors[name][0] for name in grid[1])
    if abs(middle - (left + right) / 2) > 1:
        raise ValueError(f"Overlay is off center: {anchors}")


def check_binding_moves(inventory):
    moved = re.findall(r"^Clip binding round trips ([1-9]\d*)$", inventory, re.M)
    verified = re.findall(r"^Verified forward and return curve keys and old path removal ([1-9]\d*)$", inventory, re.M)
    totals = re.findall(r"^Clips [1-9]\d* numeric curves (\d+) object curves (\d+)$", inventory, re.M)
    if (len(moved) != 1 or verified != moved or len(totals) != 1 or
            int(moved[0]) != sum(map(int, totals[0]))):
        raise ValueError(f"Binding key coverage mismatch: inventory={totals}, moves={moved}, verified={verified}")


def check_preview_inventory(inventory):
    counts = re.findall(r"^PhysBone (\d+)$", inventory, re.MULTILINE)
    tested = re.findall(r"^Avatar preview Apply, Undo, Apply All, Stop and reload passed for (\d+) PhysBones$",
                        inventory, re.MULTILINE)
    if len(counts) != 1 or tested != counts or int(counts[0]) < 2:
        raise ValueError(f"Expected preview coverage for all PhysBones: inventory={counts}, tested={tested}")


def check_quick_placement(original, restored):
    reference = check(original, "^original-repeat-advanced ")
    run = check(restored, "^Quick Toggle selected MeshRenderer on both displays$", "^Live probe finished 0$")

    def rect(log, label):
        rows = re.findall(r"^" + re.escape(label) +
                          r" \(x:(-?[\d.]+), y:(-?[\d.]+), width:([\d.]+), height:([\d.]+)\)", log, re.MULTILINE)
        if len(rows) != 1:
            raise ValueError(f"Expected one measurement for {label}")
        return tuple(map(float, rows[0]))

    left = rect(reference, "original-repeat")
    popup = rect(reference, "original-picker")
    natural = rect(reference, "original-repeat-natural")
    for i in range(5):
        initial = rect(run, f"Quick natural {i}")
        owner = rect(run, f"Quick owner {i}")
        picker = rect(run, f"Quick picker {i}")
        # Windows may rescale a utility on its first frame across monitors.
        # Compare natural sizes on consecutive opens on the same display.
        if i in (2, 4) and initial[2:] != natural[2:]:
            raise ValueError(f"Quick Toggle natural size changed on open {i}: {initial}")
        if i in (0, 3, 4):
            if owner != left or picker != popup:
                raise ValueError(f"Quick Toggle placement differs from original: {owner}, {picker}")
        elif (owner[:2] != (280, 320) or picker[2:] != popup[2:] or
              abs(picker[0] - owner[0] - 267) > 1 or abs(picker[1] - owner[1] - 75) > 1):
            raise ValueError(f"Quick Toggle primary display anchor changed: {owner}, {picker}")


def check_node_interactions(path):
    check(path, "^Native quick clip cancel and save passed",
          "^Target picker opened at ",
          "^Quick Toggle wheel, Off, Advanced and Confirm passed",
          "^Hierarchy drag to Animator Quick Toggle passed")


def check_special_nodes(path):
    log = check(path, "^Special node gesture probe finished", "^Live probe finished 0$",
          "^Exit single-click kept native dragging and double-click skipped stale selection Undo$",
          "^Exit Undo owner followed both controller switches$",
          "^Controller switch cancelled Entry drag$",
          "^Controller switch cancelled visual drag$",
          "^Two Entry and two Any State transitions persisted without visual links$",
          *(f"^Special visual link reached Target without serialization from {kind}$"
            for kind in ("EntryNode", "AnyStateNode", "ExitNode")),
          *(f"^Special command {kind} Select {direction} Transitions selected {count}$"
            for kind, count in (("EntryNode", 2), ("AnyStateNode", 2), ("ExitNode", 1))
            for direction in ("Shared", "In" if kind == "ExitNode" else "Out")),
          "^Mixed state menu EntryAndAny Select Shared Transitions selected 4$",
          "^Mixed state menu EntryAndAny Select Out Transitions selected 5$",
          *(f"^Mixed state menu {kind} Select {direction} Transitions selected {count}$"
            for kind in ("EntryNode", "AnyStateNode", "ExitNode")
            for direction, count in ((("Shared", 1), ("In", 1)) if kind == "ExitNode"
                                     else (("Shared", 2), ("Out", 3)))),
          *(f"^Special gesture {kind} {action} dragging={kind != 'ExitNode' or action == 3}$"
            for kind in ("EntryNode", "AnyStateNode", "ExitNode") for action in (1, 3)),
          *(f"^Special menu {kind} {re.escape(items)}$" for kind, items in {
              "EntryNode": "Make Transition|Make Multiple Transitions|Set StateMachine Default State||Select Shared Transitions|Select Out Transitions",
              "AnyStateNode": "Make Transition|Make Multiple Transitions||Select Shared Transitions|Select Out Transitions",
              "ExitNode": "Select Shared Transitions|Select In Transitions",
          }.items()))
    if "Parity session running special" in log and "Live probe finished 0" not in log.splitlines():
        raise ValueError("Special-node live probe did not finish cleanly")


def check_extended_play(path):
    log = check(path, "^Play Mode exit, multi-target writeback and Undo passed",
                "^Extended play curve, vector, Redo and scene reload passed")
    capture = re.search(r"^Extended play capture after (\d+) updates over ([\d.]+) seconds", log, re.MULTILINE)
    if not capture or int(capture[1]) < 100 or float(capture[2]) < 30:
        raise ValueError("Missing sustained Play Mode capture")


def check_animator_gestures(path):
    check(path, "^Animator F2 multi-rename and cancellation passed",
          "^Mixed drag selected first motion with grouped Undo and Redo",
          "^Unselected state motion drop and Undo preserved preceding edit",
          "^Cosmetic tag blocked Quick Toggle and Square Big accepted it",
          "^Visual connection, cancellation and controller isolation passed",
          "^Destination double-click transferred the pending source without adding an edge$",
          "^Repeated transition drag, Escape and nested layer selection passed")


def check_driver_dock(path):
    log = check(path, "^Docked driver narrow, widen and restore passed")
    if "GUILayout: Mismatched" in log or "GUI Error:" in log:
        raise ValueError("Dock resize reported an IMGUI layout error")
    widths = [float(w) for w in re.findall(r"^Dock step \d+ width=([\d.]+) docked=True$", log, re.MULTILINE)]
    if len(widths) != 4 or not widths[0] < 410 <= min(widths[1:3]) or abs(widths[0] - widths[3]) > 3:
        raise ValueError(f"Missing narrow, wide or restored dock sizes: {widths}")


def check_edge_menu(log):
    expected = [r"Reverse Transitions|Redirect Transitions|Replicate Transitions|From\To Any Transition||(Replacing)"]
    menus = re.findall(r"^Animator edge menu (.*)$", log, re.M)
    if menus != expected:
        raise ValueError(f"Unexpected Animator edge menu: {menus}")


def check_two_animators(path):
    log = check(path, "^Two Animators kept the Entry transition and chained drag on the second graph$",
                 "^Cancelling a simultaneous first-window drag preserved the second chain$",
                 "^Layer switch cancelled the second Animator drag$",
                 "^Second Animator edge menu reversed only its own edge after focus changed$",
                 "^Second Animator reverse Undo preserved both original edges$",
                 "^Second Animator node menu selected its own outgoing edge$",
                 "^Second Animator background menu selected its own states$",
                 "^Second Animator motion drop and Undo affected only its selected states$",
                 "^Live probe finished 0$")
    check_edge_menu(log)
    return log


def check_edge_popup(log, scale):
    rows = re.findall(r"^Edge popup at \((-?[\d.]+), (-?[\d.]+)\) scale=([\d.]+) "
                      r"bounds=(-?\d+),(-?\d+),(-?\d+),(-?\d+)$", log, re.M)
    if len(rows) != 1:
        raise ValueError("Expected one visible Animator transition menu")
    x, y, dpi, left, top, right, bottom = map(float, rows[0])
    if dpi != scale or right <= left or bottom <= top:
        raise ValueError(f"Invalid Animator menu bounds or scale: {rows[0]}")
    if (x * dpi - left) ** 2 + (y * dpi - top) ** 2 > 9:
        raise ValueError(f"Animator popup missed its click: {rows[0]}")


def check_native_menus(original, restored):
    def bounds(path):
        log = check(path, "^Native driver menus cancelled without mutation")
        rows = re.findall(r"^Native (target|mode) bounds (-?\d+) (-?\d+) (-?\d+) (-?\d+)$", log, re.MULTILINE)
        if [row[0] for row in rows] != ["target", "mode"]:
            raise ValueError("Missing Windows menu bounds")
        return [tuple(map(int, row[1:])) for row in rows]

    old, new = bounds(original), bounds(restored)
    if old[0] != new[0] or old[1][:3] != new[1][:3] or new[1][3] <= old[1][3]:
        raise ValueError(f"Expected equal anchors and a taller Copy menu: {old} vs {new}")


def check_driver_fields(original, restored):
    def anchors(path):
        log = check(path, "^Driver fields float, int, add, random range and chance passed",
                    "^Driver target, operation and Boolean popup callbacks passed")
        rows = re.findall(r"^Driver anchor (\w+) ([^\r\n]+)$", log, re.MULTILINE)
        if [label for label, _ in rows[:6]] != ["Count", "Add", "Set", "Hat", "True", "Random"]:
            raise ValueError(f"{path.name} missing driver popup anchors")
        result = [(label, tuple(map(float, rect.split()))) for label, rect in rows[:6]]
        if any(len(rect) != 4 or min(rect[2:]) <= 0 for _, rect in result):
            raise ValueError(f"{path.name} invalid popup bounds")
        return result

    baseline, current = anchors(original), anchors(restored)
    if current != baseline:
        raise ValueError(f"Driver popup anchors differ: {baseline} vs {current}")
    check(restored, "^Boolean target rejects Add passed")


def check_shape_gestures(path):
    log = check(path, "^Collider and contact shape gestures passed",
                "^Shift capsule radius and height deltas passed for collider, sender and receiver$",
                *(f"^Shape gesture {i} active=" for i in range(57)))
    pairs = re.findall(r"^Shape gesture (\d+) active=(\S+) peer=(\S+)", log, re.MULTILINE)
    if len(pairs) != 57 or "Shape gesture unchanged" in log:
        raise ValueError(f"{path.name} has duplicate or unchanged shape gestures")
    return {int(index): (float(active), float(peer)) for index, active, peer in pairs}


def missing_evidence(args):
    # The six-layout native drop test includes both legacy drop cases.
    covered = {"full"}
    if args.hierarchy_layouts:
        covered.add("hierarchy_drops")
    if args.native_rows:
        covered.update(("rows", "docked_rows"))
    return ["--" + name.replace("_", "-") for name, value in vars(args).items()
            if not value and name not in covered]


def parse_args(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--full", action="store_true",
                        help="Require all comparison and interaction evidence, including Windows menu captures")
    for name in ("inventory", "batch", "gui", "play", "export", "fbx"):
        parser.add_argument(f"--{name}", type=Path, required=True)
    parser.add_argument("--nodes", type=Path, help="Windows NodeInteractionProbe log")
    parser.add_argument("--node-styles", type=Path)
    parser.add_argument("--clip-folder", type=Path)
    parser.add_argument("--mask-animator", type=Path)
    parser.add_argument("--animation-ownership", type=Path)
    parser.add_argument("--idle-apply", type=Path)
    parser.add_argument("--focus-traces", type=Path, nargs=4,
                        metavar=("IDLE_LOG", "IDLE_CSV", "WAKE_LOG", "WAKE_CSV"))
    parser.add_argument("--physbone-motion", type=Path)
    parser.add_argument("--simulation-traces", type=Path, nargs=4,
                        metavar=("ORIGINAL_LOG", "ORIGINAL_CSV", "RESTORED_LOG", "RESTORED_CSV"))
    parser.add_argument("--preview-buttons", type=Path)
    parser.add_argument("--animation-overrides", type=Path)
    parser.add_argument("--scene-overlays", type=Path, nargs=2, metavar=("FLOATING", "DOCKED"))
    parser.add_argument("--compact-overlay", type=Path)
    parser.add_argument("--blend", type=Path, help="BlendGestureProbe log")
    parser.add_argument("--templates", type=Path)
    parser.add_argument("--hierarchy-drops", type=Path, nargs=2, metavar=("ADD", "RETARGET"))
    parser.add_argument("--hierarchy-layouts", type=Path, nargs=6,
                        metavar=("LEFT_ADD", "LEFT_ROW", "PRIMARY_ADD", "PRIMARY_ROW", "DOCK_ADD", "DOCK_ROW"))
    parser.add_argument("--native-rows", type=Path, nargs=3, metavar=("LEFT", "PRIMARY", "DOCKED"))
    parser.add_argument("--rows", type=Path, help="AnimationRowProbe log")
    parser.add_argument("--gestures", type=Path, help="AnimatorGestureProbe log")
    parser.add_argument("--switch-clips", type=Path, help="Animator state click log with both Animation overrides")
    parser.add_argument("--shapes", type=Path, help="ShapeGestureProbe log")
    parser.add_argument("--original-shapes", type=Path, help="Original ShapeGestureProbe log at matching Scene view scale")
    parser.add_argument("--shape-inspector", type=Path, help="ShapeInspectorProbe log")
    parser.add_argument("--drivers", type=Path, help="DriverInspectorProbe log")
    parser.add_argument("--driver-matches", type=Path, nargs=2, metavar=("ORIGINAL", "RESTORED"),
                        help="Pair of DriverMatchProbe logs")
    parser.add_argument("--driver-fields", type=Path, nargs=2, metavar=("ORIGINAL", "RESTORED"))
    parser.add_argument("--tracking-fields", type=Path, nargs=2, metavar=("ORIGINAL", "RESTORED"))
    parser.add_argument("--driver-copy", type=Path, help="DriverCopyProbe log")
    parser.add_argument("--driver-dock", type=Path, help="DriverDockProbe log")
    parser.add_argument("--prefab-autosave", type=Path, help="PrefabPreviewProbe variant Auto Save log")
    parser.add_argument("--preview-storage", type=Path, help="Standalone preview persistence regression log")
    parser.add_argument("--prefab-preview", type=Path, help="PrefabPreviewProbe live log")
    parser.add_argument("--repeat-capsule", type=Path, nargs=2, help="Two five-run batch capsule logs")
    parser.add_argument("--capsule", type=Path, nargs=2, help="Original and restored offset capsule logs")
    parser.add_argument("--collision", type=Path, nargs=2, help="Original and restored CollisionProbe logs")
    parser.add_argument("--opacity", type=Path, help="MixedOpacityProbe live log")
    parser.add_argument("--animator-fields", type=Path, help="Two Animator coordinate and framing log")
    parser.add_argument("--edge-popups", type=Path, nargs=2, help="Animator native menus at 100%% and 150%%")
    parser.add_argument("--two-animators", type=Path, help="AnimatorOwnershipProbe live log")
    parser.add_argument("--synced-layers", type=Path, help="SyncedLayerProbe live log")
    parser.add_argument("--conditions", type=Path, help="ConditionRemovalProbe live log")
    parser.add_argument("--special-nodes", type=Path, help="SpecialNodeProbe restored log")
    parser.add_argument("--docked-rows", type=Path, help="AnimationRowProbe.RunDocked log")
    parser.add_argument("--native-menus", type=Path, nargs=2, metavar=("ORIGINAL", "RESTORED"))
    parser.add_argument("--display-fit", type=Path, help="DisplayFitProbe log")
    parser.add_argument("--quick-placement", type=Path, nargs=2, metavar=("ORIGINAL", "RESTORED"))
    parser.add_argument("--simulation-startup", action="store_true",
                        help="Require continuous samples and compare both startup cycles too")
    args = parser.parse_args(argv)
    if args.simulation_startup and not args.simulation_traces:
        parser.error("--simulation-startup requires --simulation-traces")
    missing = missing_evidence(args)
    if args.full and missing:
        parser.error("Missing full-suite evidence: " + ", ".join(missing))
    return args


def main():
    args = parse_args()
    if args.display_fit:
        check(args.display_fit, "^Wide Animation row preserved the click display and shifted placement$",
              "^Both cross-display moves and same-display preservation passed$",
              "^Live probe finished 0$")
    if args.quick_placement:
        check_quick_placement(*args.quick_placement)
    if args.native_menus:
        check_native_menus(*args.native_menus)
    if args.collision:
        check_collision(*args.collision, "Sphere")
    if args.repeat_capsule:
        check_collision(*args.repeat_capsule, "Capsule", repeats=5)
    if args.capsule:
        check_collision(*args.capsule, "Capsule")
    if args.preview_storage:
        check(args.preview_storage, "^Ignore cleanup preserved independent branches through Undo and Redo$",
              "^Preview selected Apply Undo and Redo restored pending edits$",
              "^Preview clone Undo and Redo restored Apply All state$",
              "^Preview detected external inspector curve and ignored source-only edits$",
              "^Applying a curve preserved a newer source pull through Undo, Redo and reload$",
              "^Snapped gravity key and adjacent weighted tangent survived Undo, Redo, Apply, Stop and reload$",
              "^Partial preview Apply, Undo, Redo, retry and reload preserved gravity and source colliders$",
              "^Concurrent source radius and collider list survived Apply All and reload$",
              "^Multi-shape self roots, Undo, Redo and preview reload passed$",
              "^Preview duplicate sibling references and enabled state passed$",
              "^Preview selected Apply, repeated Apply All, Stop and prefab scene reload passed$",
              "^Preview collider disable, re-enable and deletion queued one removal$",
              "^Preview cross-root references, external collider and active-session scene save passed$",
              "^Live probe finished 0$")
    for path in (args.prefab_preview, args.prefab_autosave):
        if not path:
            continue
        prefab = check(path, "^Prefab pending and applied values stayed separate across saves$",
                       "^Prefab Stop preserved previously hidden children$",
                       "^Prefab save, Stop and restart kept the stage clean$",
                       "^Closing Prefab Stage stopped preview and preserved activation on reimport$",
                       "^Live probe finished 0$")
        if path == args.prefab_autosave:
            if ("Variant Auto Save preserved original radius and applied preview pull" not in prefab or
                    "Two automatic saves, variant reimport and untouched base prefab passed" not in prefab):
                raise ValueError("Missing automatic variant saves or base prefab check")
        elif "Variant Auto Save" in prefab:
            raise ValueError("Expected explicit Prefab Stage save")
        if re.findall(r"^Prefab saved active=True pull=([\d.]+) children=1$", prefab, re.M) != ["0.2", "0.65", "0.65"]:
            raise ValueError("Missing saved and reimported prefab values")
    if args.opacity:
        check(args.opacity, "^Mixed bone and limit opacities survived inspector repaint with both sliders visible$",
              "^Live probe finished 0$")
    if args.two_animators:
        check_two_animators(args.two_animators)
    if args.animator_fields:
        check(args.animator_fields, "^Second Animator rendered normal=0 default=5$",
              "^Second Animator coordinate edit, Undo and Redo preserved first machine$",
              "^Only second Animator framed the selected layer$",
              "^Second Animator selected its own layer machine$",
              "^Second Animator layer menu duplicated and undid only its own layer$",
              "^Second Animator preserved its nested path after insertion and removal$",
              "^Repeated click left layer framing unchanged$",
              "^Disabled auto-frame allowed a layer change without framing$",
              "^Second Animator coordinates survived reimport$", "^Live probe finished 0$")
    if args.edge_popups:
        for path, scale in zip(args.edge_popups, (1, 1.5)):
            check_edge_popup(check_two_animators(path), scale)
    if args.synced_layers:
        check(args.synced_layers, "^Synced layer deletion, Undo and Redo passed$",
              "^Synced nested motion and behaviour overrides survived copy and reimport$",
              "^Synced clipboard followed leader after deletion and insertion$",
              "^Synced blend tree and driver rename survived reimport without editing source$",
              "^Synced follower-first copy and reimport passed$", "^Live probe finished 0$")
    if args.conditions:
        check(args.conditions, "^Mixed and duplicate condition removal, Undo and Redo passed$", "^Live probe finished 0$")
    if args.special_nodes:
        check_special_nodes(args.special_nodes)
    if args.templates:
        check(args.templates, r"^Template dialog \(", "^Template dialog Confirm click passed$",
              "^Template Simple unique names, Force On, Undo, Redo and reimport passed$",
              "^Template Force Off, reserved and unused parameters, nested state and isolated shared clip passed$",
              "^Shared nested tree copied exactly once per asset$",
              "^Standalone template motions, shared references, unique paths, Undo, Redo and reimport passed$",
              "^Failed template import rolled back standalone assets, parameters and layers$",
              "^Template Lipsync generated 15 clips with 15 curves each$",
              "^Temporary standalone template outputs removed$",
              "^All 13 bundled templates retained parameters and layer counts$", "^Live probe finished 0$")
    if args.hierarchy_drops:
        check_hierarchy_drop(args.hierarchy_drops[0], add=True)
        check_hierarchy_drop(args.hierarchy_drops[1], add=False)
    if args.hierarchy_layouts:
        for i, path in enumerate(args.hierarchy_layouts):
            check_hierarchy_drop(path, add=i % 2 == 0, layout=("Left", "Primary", "Docked")[i // 2])
    if args.native_rows:
        for path, scale in zip(args.native_rows, (1.0, 1.5, None)):
            check_row_menus(check_animation_rows(path, docked=scale is None), scale)
    if args.docked_rows:
        check_animation_rows(args.docked_rows, docked=True)
    if args.driver_dock:
        check_driver_dock(args.driver_dock)
    if args.driver_copy:
        check(args.driver_copy, "^Narrow Copy inspector range, source minimum and Undo passed")
    if args.driver_fields:
        check_driver_fields(*args.driver_fields)
    if args.tracking_fields:
        for path in args.tracking_fields:
            check(path, "^Tracking fields All, right-click and Undo passed")
        check(args.tracking_fields[1], "^Tracking inspector missing, All, right-click and Undo passed")
    if args.driver_matches:
        for path in args.driver_matches:
            check(path, "^Driver matches 1,0,0,0,1,2,1$", "return code 0")
    if args.drivers:
        check(args.drivers, "^Driver inspector Local Only, add, remove and Undo passed")
    if args.rows:
        check_animation_rows(args.rows, docked=False)
    if args.node_styles:
        check(args.node_styles, "^Nine rendered styles, seven ordered menu items, restyle, toggle and Undo/Redo passed",
              "^Sticky note F2, multiline keypad commit and Escape passed",
              "^Machine context .*" + re.escape("Pack into StateMachine||Unpack StateMachine||Behaviours/Copy"),
              "^Blend state context " + re.escape("Make Transition|Make Multiple Transitions|Set as Layer Default State|Copy|Edit BlendTree|"),
              "^State context .*" + re.escape("Styles/Big|Styles/Mini|Styles/Note|Styles/Note Big|Styles/Note Sticky|Styles/Square|Styles/Square Big") + "$")
    if args.clip_folder:
        check(args.clip_folder, "^Clip folder state and trigger persistence passed",
              "^Clip folder drop, nested scan, triggers, Undo/Redo and rescan passed")
    if args.mask_animator:
        check(args.mask_animator, "^Mask target validation, Use Once and Always Use passed")
    if args.simulation_traces:
        old_log, old_trace, new_log, new_trace = args.simulation_traces
        old_count, new_count = compare_response(old_trace, new_trace, args.simulation_startup)
        check(old_log, f"^Simulation trace original {old_count} samples, source isolated and restored$")
        check(new_log, f"^Simulation trace restored {new_count} samples, source isolated and restored$",
              "^Live probe finished 0$")
    if args.focus_traces:
        idle_log, idle_csv, wake_log, wake_csv = args.focus_traces
        for label, log, data in (("Idle", idle_log, idle_csv), ("Wake", wake_log, wake_csv)):
            count = check_focus_trace(data, resumed=label == "Wake")
            check(log, f"^{label} trace restored {count} samples, source isolated and restored$",
                  "^Live probe finished 0$")
    if args.idle_apply:
        check(args.idle_apply, "^Idle Apply, Restart, Apply All and Stop persisted without player frames$",
              "^Live probe finished 0$")
    if args.physbone_motion:
        check(args.physbone_motion,
              "^Both directions in four distinct one-second intervals across Restart$",
              r"^PhysBone motion passed: [0-9.]+ degrees peak, [1-9]\d*/[1-9]\d* moving samples before/after restart, pull 0\.65$",
              "^Live probe finished 0$")
    if args.preview_buttons:
        buttons = check(args.preview_buttons, "^Preview button Test PhysBones in Scene ",
                        "^Preview Apply All captured external inspector pull$",
                        "^Preview button Apply All Changes ", "^Preview button Stop Testing ",
                        "^Compact preview kept selector and editing hints clear",
                        "^Escape left the PhysBone edit pending in preview$",
                        "^Enter left shape mode without stopping preview$",
                        "^Preview and shape panel titles separated",
                        "^Preview and shape headers captured and released distinct controls$",
                        "^Preview buttons Apply, Undo, reapply, Apply All and Stop passed",
                        "^Live probe finished 0$")
        if len(re.findall("^Preview button Apply Changes ", buttons, re.MULTILINE)) != 2:
            raise ValueError("Expected both the initial Apply and reapply after Undo")
    if args.animation_ownership:
        check(args.animation_ownership,
              "^Animation baseline Ordinary .*preview=True record=True",
              "^Animation peer Ordinary .*preview=True record=True",
              "^Owner and peer use independent animation roots and property lookup",
              "^Timeline owner Sequence .*linked=True",
              "^After unlink owner Ordinary .*linked=False preview=True record=True",
              "^Animation peer playback, Timeline takeover, unlink and proxy cleanup passed")
    if args.animation_overrides:
        check(args.animation_overrides, "^Float and object curve merge, source priority and grouped Undo/Redo passed",
              "^Auto-switch changed both clips under controller and root overrides$",
              "^Auto-switch changed both clips under root only$",
              "^Animation controller and root drop, selection lock, playback guard and cleanup passed",
              "^Live probe finished 0$")
    if args.scene_overlays or args.compact_overlay:
        views = list(zip((False, True), args.scene_overlays or ()))
        if args.compact_overlay:
            check(args.compact_overlay, r"^Scene overlay ready False .*width:420\.00, height:330\.00",
                  "^Live probe finished 0$")
            views.append((False, args.compact_overlay))
        for docked, path in views:
            log = check(path, f"^Scene overlay ready {docked} ", "^Live probe finished 0$",
                  "^Scene tool resize and double-click reset passed",
                  "^Both scene titles dragged and released",
                  "^Scene settings buttons, hidden hints and bottom-left Collision Selection passed$",
                  "^Scene overlay anchors, picking toggle, gizmos and Escape passed")
            check_scene_anchors(log)
            check_selector_bounds(log)
    if args.blend:
        if args.full or sys.platform == "win32":
            check(args.blend, r"^Native blend menu bounds -?\d+ -?\d+ -?\d+ -?\d+")
        check(args.blend, "^Blend Tree context menu and Add Root Tree passed",
              "^Blend Tree node drops, exported defaults and Undo passed")
    if args.gestures:
        check_animator_gestures(args.gestures)
    if args.switch_clips:
        check(args.switch_clips, "^State click switched to Second with both overrides$",
              "^State click switched to First with both overrides$", "^Live probe finished 0$")
    if args.shapes:
        shapes = check_shape_gestures(args.shapes)
        if args.original_shapes:
            original = check_shape_gestures(args.original_shapes)
            differences = [i for i in shapes if shapes[i] != original[i]]
            if differences:
                raise ValueError(f"Shape gesture values differ at {differences}")
    elif args.original_shapes:
        parser.error("--original-shapes requires --shapes")
    if args.shape_inspector:
        check(args.shape_inspector, "^Mixed bounds and Set to Self inspector clicks passed")
    if args.nodes:
        check_node_interactions(args.nodes)
    inventory = check(args.inventory, r"^FINISHED .*dirty=False", r"^PASS copy ", r"^Regression suite passed",
                      r"^Avatar concurrent radius survived Apply, Undo, Apply All and reload$",
                      r"^Asset inventory unchanged across [1-9]\d* paths$",
                      r"^Avatar preview saved during testing across [1-9]\d* roots with original activation intact$",
                      r"^Clip binding round trips [1-9]", r"^Avatar preview checked [1-9]")
    check_preview_inventory(inventory)
    check_binding_moves(inventory)
    check_mapped_templates(inventory)
    templates = re.findall(r"^PASS template (.+)$", inventory, re.MULTILINE)
    if len(set(templates)) != 13:
        raise ValueError(f"Expected 13 distinct templates, got {len(set(templates))}")
    check(args.batch, "^Temporary standalone template outputs removed$", "^Driver Copy source and active range matching passed",
          "^Driver addition, mixed templates and Undo passed",
          "^Controller cleanup reachability and Write Defaults exceptions passed",
          "^State node Connect and Any State template self transition checks passed$",
          "^Embedded Quick Toggle validation, merge, Undo, Redo and extraction passed$",
          "^Shared motion embed and same-name extraction survived reimport$",
          "^Unbound animation type and property discovery passed",
          "^Secondary material animation properties passed",
          "^Animation master, property and stale row targeting passed$",
          "^Animation row commands, collision prevention and grouped Undo passed",
          "^Quick Toggle pose duration and 30 fps clip passed",
          "^Quick Toggle presets, target cycling and default motion protection passed",
          "^PhysBone single-key sampling, endpoint seeding and depth snapping passed$",
          "^Quick Toggle dropped object binding passed", "^PhysBone per-joint curve editing passed", "^State motion drop and coordinate Undo passed",
          "^Transition menus, Shift inversion, mode checkmarks and cancellation passed$",
          "^Six sub-asset tabs, unselected tab and unknown node fallback passed$",
          "^Nested Any State expansion respected local sources and self-transition eligibility$",
          "^Entry and child route ownership, replication, replacement, Undo and Redo passed$",
          "^Mixed transition creation selected state, Any State, Entry and child machine in order$",
          "^Animator graph shortcuts and transition modes passed", "^Animator repeated state paste",
          "^Animation active curve drop and Undo passed", "^Animator unique empty state names and grid placement passed",
          "^Animator layer toolbar and index hooks passed", "^Animator rename updated driver targets",
          "^Repaired controller copies,", "^Hamburger menu standalone", "^Batch layer repair,", "^Nested layer categories,",
          "^Blend Tree mixed leaf and atomic append defaults passed$",
          "^In-place controller merge,", "^Controller defaults smoke passed", "^Window commands, root tree", "^Driver occurrence",
          "^Preview missing scalar and list reference staging passed$",
          "^Simulation writeback survived", "^Layer mask, insertion", "^Avatar references, playable repair",
          "^Transition search, folder import", "^Collider move, contact conversions", "return code 0")
    gui = check(args.gui, "^Multi-shape self roots, Undo, Redo and preview reload passed",
                "^Preview links collider=True external=True root=True$",
                "^Preview collider disable, re-enable and deletion queued one removal$",
                "^Preview cross-root references, external collider and active-session scene save passed$",
                "^Preview selected Apply Undo and Redo restored pending edits",
                "^Preview clone Undo and Redo restored Apply All state",
                "^Preview duplicate sibling references and enabled state passed",
                "^Preview selected Apply,", "^Window smoke finished with 0 errors", "^Scene handle drag passed",
                "^Motion sampling and ghost capture passed", "^Simulation isolation passed")
    for component in ("VRCPhysBone", "VRCPhysBoneCollider", "VRCContactSender", "VRCContactReceiver"):
        if f"Inspecting {component} in " not in gui:
            raise ValueError(f"No inspector fixture for {component}")
    expected = Counter(("pull pull pull spring stiffness immobile gravity gravityFalloff radius maxAngleX maxAngleZ "
                        "limitRotation.x limitRotation.y limitRotation.z stretchMotion maxStretch maxSquish").split())
    results = re.findall(r"^Gesture result scale=([^)]+[)]) ([^=]+)=[^ ]+ errors=0$", gui, re.MULTILINE)
    if Counter(key for _, key in results) != expected or len({scale for scale, key in results if key == "pull"}) != 3:
        raise ValueError("Missing handle gestures or scale coverage")
    check_extended_play(args.play)
    check(args.fbx, "^Embedded FBX clip discovery, import and duplicate prevention passed", "return code 0")
    check(args.export, "^Local avatar export passed [1-9]", "^Bundle reload passed with [1-9]", "return code 0")
    missing = missing_evidence(args)
    if missing:
        print("Verified supplied evidence only. Unchecked options: " + ", ".join(missing))
    else:
        print("Verified all supplied evidence files" if not args.full else "Verified full Unity evidence suite")


if __name__ == "__main__":
    main()
