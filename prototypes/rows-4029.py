"""Compare the baseline and working-tree renderers with synthetic VRAM (MIT)."""
import argparse
from pathlib import Path
import shutil
import statistics
import struct
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
BASE = "3f32bd3"
CASES = ("static", "first-row", "20-rows", "all-rows", "masked", "wrapped")


def run(folder, code):
    return subprocess.check_output(["sigma", "-e", code], cwd=folder, timeout=90)


def prepare(folder):
    shutil.copytree(ROOT / "src", folder / "src")
    if folder.name == "A":
        for name in ("src/player.fs", "src/video.fs"):
            original = subprocess.check_output(["git", "show", f"{BASE}:{name}"], cwd=ROOT)
            (folder / name).write_bytes(original)
    shutil.copy(Path(__file__).with_suffix(".fs"), folder)
    for name in ("player", "product-entry"):
        run(folder, f"INCLUDE src/{name}.fs SAVE code.img BYE")
        used = struct.unpack_from("<I", (folder / "code.img").read_bytes(), 12)[0]
        print(folder.name, name, used, "free", 65535 - used)


def exercise(folder, timed):
    prefix = "" if timed else "TRUE CONSTANT ROWS-CHECK "
    output = run(folder, prefix + "INCLUDE rows-4029.fs")
    rows = [list(map(int, line.split())) for line in output.splitlines()]
    if len(rows) != len(CASES) or any(len(row) != 4 or row[1] <= 0 or
                                     (row[0] > 0) != timed for row in rows):
        raise ValueError(output)
    return [row[1:] for row in rows], [us / count for us, count, _, _ in rows]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pairs", type=int, default=8, help="even pair count, 0 checks only")
    args = parser.parse_args()
    if args.pairs < 0 or args.pairs % 2:
        parser.error("use a nonnegative even pair count")
    (ROOT / "build").mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix="rows-4029-", dir=ROOT / "build"))
    print(work, flush=True)
    for label in "AB":
        prepare(work / label)
    reference, _ = exercise(work / "A", False)
    if exercise(work / "B", False)[0] != reference:
        raise ValueError("baseline and product final frames differ")
    for name, (count, small, large) in zip(CASES, reference):
        print(name, count, "CRC32", small, large)
    if not args.pairs:
        return
    times = {"A": [], "B": []}
    for label in "ABBA" * (args.pairs // 2):
        result, row = exercise(work / label, True)
        if result != reference:
            raise ValueError(f"changed output in {label}: {result}")
        times[label].append(row)
        print(label, "us/update", *row, flush=True)
    for i, name in enumerate(CASES):
        a, b = ([row[i] for row in times[label]] for label in "AB")
        x, y = statistics.median(a), statistics.median(b)
        print(name, "median us", round(x, 3), round(y, 3),
              f"change {(y/x - 1)*100:+.2f}%", "B faster",
              sum(u > v for u, v in zip(a, b)), "/", args.pairs)


if __name__ == "__main__":
    main()
