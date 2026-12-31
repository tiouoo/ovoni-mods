"""Compare two T02 controls and one physics trial at equal simulation steps."""

import hashlib
import math
import re
import struct
import sys
from collections import Counter
from pathlib import Path

CELL = struct.Struct("<BHffBiB")
STEPS = (0, 5, 50, 150)
WIDTH = 736
HEIGHT = 304


def require(condition, message):
    if not condition:
        raise ValueError(message)


def metadata(folder, mode):
    log = (folder / "result.log").read_text(encoding="utf-8-sig")
    require(log.splitlines()[-1] == "PASS" and f"T02 {mode} verified" in log, f"Incomplete {folder}")
    require("positive=200" in log and "Baseline step=50 " in log, "Wrong simulation duration")
    player = (folder / "Player.log").read_text(encoding="utf-8-sig", errors="replace")
    require("Exiting after" in player and "with code 0" in player, f"Check exit in {folder}")
    builds = re.findall(r"^[A-F0-9]{64}", (folder / "build.txt").read_text(encoding="utf-8-sig"), re.M)
    require(len(builds) == 2, "Missing build fingerprints")
    require(all(f"Checkpoint step={step + 50} " in log for step in STEPS[1:]), "Missing checkpoints")
    return (
        hashlib.sha256((folder / "input.sav").read_bytes()).digest(),
        builds,
        sorted(re.findall(r"Loading MOD dll: (.+)", player)),
        (folder / "layout.txt").read_bytes(),
    )


def objects(folder, step):
    result = {}
    for line in (folder / f"step-{step}.tsv").read_text(encoding="utf-8-sig").splitlines():
        key, tag, kind, world, cell = line.split("\t")
        require(key not in result and world != "9", f"Duplicated or migrated {key} at {step}")
        result[key] = (tag, kind, world, cell if kind == "building" else None)
    return result


def cells(folder, step):
    data = (folder / f"step-{step}.bin").read_bytes()
    require(len(data) == WIDTH * HEIGHT * CELL.size, f"Invalid grid in {folder}, step {step}")
    return CELL.iter_unpack(data)


def changes(before, after):
    removed = {}
    created = Counter()
    for key, initial in before.items():
        if key not in after:
            require(initial[1] == "object", f"Lost building or live minion {key}")
            removed[key] = initial
        else:
            require(initial == after[key], f"Changed object {key}: {initial} -> {after[key]}")
    for key in after.keys() - before.keys():
        created[after[key]] += 1
    return removed, created


def compare_objects(initial, snapshots):
    # Generated IDs drift after drops and after registering the new asteroid.
    # Check existing IDs and worlds directly and compare births by type and world.
    deltas = [changes(before, after) for before, after in zip(initial, snapshots)]
    require(deltas[2] in deltas[:2], f"Different object lifecycle: {deltas}")
    print("objects", [len(group) for group in snapshots], "removed", deltas[2][0], "created", dict(deltas[2][1]))


def compare_cells(folders, step):
    differences = [Counter(), Counter(), Counter()]
    elements = Counter()
    mass_delta = [Counter(), Counter()]
    outside = original = barriers = 0
    for index, (a, b, test) in enumerate(zip(*(cells(folder, step) for folder in folders))):
        x, y = index % WIDTH, index // WIDTH
        target = 602 <= x < 666 and y < 128
        rim = 601 <= x <= 666 and y <= 128 and not target
        if target:
            require(a[0] == b[0] == 255 and test[0] == (9 if step else 255), f"Target {index}")
            continue
        outside += 1
        require(a[0] == b[0] == test[0], f"World index at {index}: {a}, {b}, {test}")
        if a[0] == 255:
            if rim and step:
                require(a == b == (255, 211, 0, 0, 255, 0, 0) and test == (255, 119, 9999, 0, 255, 0, 0),
                        f"Native barrier at {index}: {a}, {b}, {test}")
                barriers += 1
            else:
                require(a == b == test, f"Unowned cell {index}: {a}, {b}, {test}")
            continue
        original += 1
        require(a[6] == b[6] == test[6], f"Changed properties at {index}")
        for value in (a, b, test):
            require(math.isfinite(value[2]) and math.isfinite(value[3]), f"Non-finite sample at {index}")
        if a[1] == 119 or b[1] == 119 or test[1] == 119:
            require(a == b == test, f"Original boundary {index}: {a}, {b}, {test}")
        if a == b == test:
            continue
        if not a[1] == b[1] == test[1]:
            elements[(a[0], a[1], b[1], test[1])] += 1
        mass_delta[0][a[0]] += b[2] - a[2]
        mass_delta[1][a[0]] += test[2] - a[2]
        for counts, (left, right) in zip(differences, ((a, b), (a, test), (b, test))):
            if left == right:
                continue
            counts["cells"] += 1
            for field, lhs, rhs in zip(("world", "element", "mass", "temperature", "disease", "germs", "flags"), left, right):
                if lhs != rhs:
                    counts[field] += 1
    require(outside == 215552 and original == 140448 and barriers == (322 if step else 0), "Cell coverage")
    print("outside", outside, "original", original, "barriers", barriers)
    print("element indices (world,A,B,test)", dict(elements))
    for name, totals in zip(("B-A", "test-A"), mass_delta):
        print(name, "kg by world", {key: round(value, 6) for key, value in totals.items()})
    for name, counts in zip(("A-B", "A-test", "B-test"), differences):
        print(name, dict(counts))


def main(folders):
    require(len(folders) == len(set(folders)) == 3, "Expected three different directories: Control Control Physics")
    require(metadata(folders[0], "Control") == metadata(folders[1], "Control") == metadata(folders[2], "Physics"),
            "Inputs, DLLs, or original layouts differ")
    initial = [objects(folder, 0) for folder in folders]
    require(initial[2] in initial[:2], "No matching control population at step 0. Inspect drops and repeat controls.")
    fixed = [{key: value for key, value in group.items() if value[1] in ("live", "building")} for group in initial]
    require(fixed[0] == fixed[1] == fixed[2] and len(fixed[0]) == 4048, "Starting structures or live IDs differ")
    for step in STEPS:
        print("step", step)
        compare_cells(folders, step)
        compare_objects(initial, [objects(folder, step) for folder in folders])
    print("Structure and object checks passed. Review simulation differences against controls.")


if __name__ == "__main__":
    main([Path(arg).resolve() for arg in sys.argv[1:]])
