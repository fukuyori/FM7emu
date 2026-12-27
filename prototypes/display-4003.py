"""Compare display variants using synthetic video memory. MIT."""
import filecmp
import shutil
import statistics
import struct
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def prepare(folder, fast):
    shutil.copytree(ROOT / "src", folder / "src")
    path = folder / "src/video.fs"
    if not fast:
        # Reconstruct the pre-4013 renderer in A. B uses the product unchanged.
        source = path.read_text(encoding="utf8")
        start = source.index(" VIDEO-MULTIPAGE @ $70 AND 0= IF", source.index(": VIDEO-RENDER-RANGE "))
        end = source.index("\n limit first DO", start) + 1
        path.write_text(source[:start] + source[end:], encoding="utf8")
    shutil.copy(ROOT / "prototypes/display-4003.fs", folder)
    (folder / "tests").mkdir()
    for name in ("check.fs", "video.fs"):
        shutil.copy(ROOT / "tests" / name, folder / "tests")


def run(folder, code):
    return subprocess.check_output(["sigma", "-e", code], cwd=folder, timeout=90).strip()


def main():
    (ROOT / "build").mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix="display-4003-", dir=ROOT / "build"))
    print(work, flush=True)
    for label in "AB":
        folder = work / label
        prepare(folder, label == "B")
        for name in ("player", "product-entry"):
            run(folder, f"INCLUDE src/{name}.fs SAVE code.img BYE")
            size = struct.unpack_from("<I", (folder / "code.img").read_bytes(), 12)[0]
            print(label, name, size, "free", 65535 - size)
        print(run(folder, "INCLUDE src/fm7.fs INCLUDE tests/video.fs"))
        run(folder, "TRUE CONSTANT CHECK-OUTPUT INCLUDE display-4003.fs")
    a, b = (work / label / "pixels.bin" for label in "AB")
    if a.stat().st_size != 48 * (384000 + 2048) or not filecmp.cmp(a, b, shallow=False):
        raise ValueError("pixel or palette mismatch")
    print("48 snapshots matched", flush=True)
    times = {"A": [], "B": []}
    for label in "ABBA" * 4:
        row = list(map(int, run(work / label, "INCLUDE display-4003.fs").split()))
        if len(row) != 4 or min(row) <= 0:
            raise ValueError(row)
        times[label].append(row)
        print(label, row, flush=True)
    for i, (name, count) in enumerate(zip(("static", "partial", "full", "masked"), (5000, 120, 120, 60))):
        x, y = ([row[i] / count for row in times[label]] for label in "AB")
        print(name, "us", statistics.median(x), statistics.median(y),
              "B faster", sum(b < a for a, b in zip(x, y)))


if __name__ == "__main__":
    main()
