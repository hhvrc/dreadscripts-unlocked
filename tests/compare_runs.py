"""Compare observations from two Unity SideBySideProbe sessions."""
import argparse
from pathlib import Path


def observations(path):
    lines = path.read_text(encoding="utf-8-sig").splitlines()
    if not lines or lines[-1] != "Finished":
        raise ValueError(f"{path} did not finish")
    result = {}
    for i, line in enumerate(lines):
        if line.startswith("Diagnostic ") or " failed " in line or "window=missing" in line:
            raise ValueError(f"{path} reported {line}")
        if line.startswith("CONTEXT/"):
            key, _, value = line.partition(" VRC")
            if not value or key in result or not lines[i+1].startswith("Undo "):
                raise ValueError(f"Incomplete or duplicate case in {path}: {line}")
            result[key] = "VRC" + value
            result[key + " Undo"] = lines[i+1][5:]
    if len(result) != 14:
        raise ValueError(f"Expected seven context commands and seven Undo results in {path}")
    for prefix in ("Avatar FX ", "Added layer ", "New Layer ", "State defaults "):
        (result[prefix.strip()],) = [line[len(prefix):] for line in lines if line.startswith(prefix)]
    for prefix in ("controller", "settings", "dynamics"):
        (draw,) = [line for line in lines if line.startswith(prefix + " draw calls=")]
        if "draw calls=0 " in draw:
            raise ValueError(f"Empty draw capture for {prefix} in {path}")
        if "License" in draw or "Activate" in draw:
            print(f"License prompt in {path.parent.name} {prefix}. Editing remains unverified.")
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original", type=Path)
    parser.add_argument("candidate", type=Path)
    args = parser.parse_args()
    original = observations(args.original)
    candidate = observations(args.candidate)
    differences = 0
    for key in sorted(original.keys() | candidate.keys()):
        if original.get(key) != candidate.get(key):
            print(f"{key}  {original.get(key)} -> {candidate.get(key)}")
            differences += 1
    print(f"{differences} differing observations. Inspector registration and UI need separate review.")
    raise SystemExit(int(bool(differences)))
