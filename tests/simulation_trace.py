"""Compare PhysBone response on a common time grid, independently of editor update rates."""
import bisect
import cmath
import csv
import math
import statistics


def response(path, include_startup=False):
    with path.open(encoding="utf-8-sig") as stream:
        rows = [tuple(map(float, row)) for row in csv.reader(stream)]
    if not rows or any(len(row) != 4 or not all(map(math.isfinite, row)) for row in rows):
        raise ValueError(f"Invalid samples in {path}")
    times = [row[0] for row in rows]
    start = 1 if include_startup else 3
    if times[0] >= 1 or times[-1] < 11 or any(b <= a or (b >= start and a < 11 and b - a > .100001)
                                             for a, b in zip(times, times[1:])):
        raise ValueError(f"Incomplete sampling in {path}")
    for t, x, _, _ in rows:
        expected = .15 * math.sin(math.tau * t) if 1 <= t < 9 else 0
        if abs(x - expected) > 1e-6:
            raise ValueError(f"Unexpected displacement at {t}")

    def angle(t, column):
        i = bisect.bisect_left(times, t)
        low, high = rows[i - 1], rows[i]
        return low[column] + (high[column] - low[column]) * (t - low[0]) / (high[0] - low[0])

    def measure(column):
        # The complex coefficient records both the amplitude and timing of the 1 Hz response.
        samples = [angle(i / 100, column) for i in range(start * 100, 1000)]
        # Always estimate the fundamental from the same six steady cycles.
        steady = samples[-700:-100]
        cycles = [sum(steady[base + i] * cmath.exp(-1j * math.tau * i / 100)
                      for i in range(100)) / 50 for base in range(0, 600, 100)]
        if any(abs(z) < .1 for z in cycles):
            raise ValueError(f"No sustained response in {path}")
        held = [row[column] for row in rows if row[0] >= 10]
        if max(held) - min(held) > .1 or max(map(abs, held)) > .1:
            raise ValueError(f"Unstable final pose in {path}")
        # Unwrap around the first cycle to avoid discontinuities at 180 degrees.
        phase = cmath.phase(cycles[0]) + statistics.median(cmath.phase(z / cycles[0]) for z in cycles)
        settling = max((row[0] - 9 for row in rows if row[0] >= 9 and abs(row[column]) > .1), default=0)
        return statistics.median(map(abs, cycles)), math.degrees(phase), statistics.mean(held), settling, samples

    return len(rows), [measure(2), measure(3)]


def compare_response(original, restored, include_startup=False):
    old_count, old = response(original, include_startup)
    new_count, new = response(restored, include_startup)
    start = 1 if include_startup else 3
    print(f"Comparing seconds {start}-10, checking rest through second 11")
    for pull, (a, p, h, t, x), (b, q, k, u, y) in zip((.2, .65), old, new):
        errors = [(i - j) ** 2 for i, j in zip(x, y)]
        rms = math.sqrt(statistics.mean(errors))
        windows = [math.sqrt(statistics.mean(errors[i:i + 100])) for i in range(0, len(errors), 100)]
        worst = start + windows.index(max(windows))
        print(f"Pull {pull}: amplitude {a:.3f}/{b:.3f}, phase {p:.2f}/{q:.2f}, "
              f"settling {t:.3f}/{u:.3f}s, held {h:.2f}/{k:.2f}, RMS error {rms:.3f}, "
              f"worst second {worst}-{worst + 1}: {max(windows):.3f}")
        if (abs(b / a - 1) > .10 or abs(math.remainder(q - p, 360)) > 8 or
                abs(u - t) > .1 or max(windows) > .5):
            raise ValueError(f"Different simulation response at pull {pull}")
    return old_count, new_count


def check_focus_trace(path, resumed):
    """Characterize a stopped player loop separately from active simulation accuracy."""
    with path.open(encoding="utf-8-sig") as stream:
        rows = [tuple(map(float, row)) for row in csv.reader(stream)]
    if not rows or any(len(row) != 7 or not all(map(math.isfinite, row)) for row in rows):
        raise ValueError(f"Invalid focus trace in {path}")
    if rows[0][0] >= .5 or rows[-1][0] < 15:
        raise ValueError(f"Incomplete focus trace in {path}")
    for prev, row in zip(rows, rows[1:]):
        if not 0 < row[0] - prev[0] <= .5 or row[4] < prev[4]:
            raise ValueError(f"Missing focus samples in {path}")
    for t, x, _, _, frame, focus, request in rows:
        drive = .15 * math.sin(math.tau * t) if 1 <= t < 9 else 0
        if (abs(x - drive) > 1e-6 or not frame.is_integer() or focus not in (0, 1)
                or request != int(4 <= t < 9 or t >= 12)):
            raise ValueError(f"Unexpected focus sample at {t}")
    passive = [row for row in rows if row[0] < 2] if resumed else rows
    if any(row[5] or row[4] != rows[0][4] or max(map(abs, row[2:4])) > .1 for row in passive):
        raise ValueError(f"Expected idle baseline with a stationary frame counter in {path}")
    if resumed:
        for second in (6, 7, 8):
            motion = [r for r in rows if second <= r[0] < second + 1 and r[5]]
            for joint in (2, 3):
                if (len({r[4] for r in motion}) < 5 or min(r[joint] for r in motion) >= -.1
                        or max(r[joint] for r in motion) <= .1):
                    raise ValueError(f"Motion did not resume for joint {joint} in second {second}")
    tail = [row for row in rows if row[0] >= 10]
    print(f"{path.name} recorded {len(set(r[4] for r in rows))} distinct player frames, "
          f"{len(set(r[4] for r in tail))} after 10s, final angles {rows[-1][2:4]}")
    return len(rows)
