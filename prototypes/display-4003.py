"""Compare display variants using synthetic video memory. MIT."""
import filecmp
import shutil
import statistics
import struct
import subprocess
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
FAST = """ VIDEO-MULTIPAGE @ $70 AND 0= IF
  SUB-VRAM-OFFSET @ { offset }
  16000 0 DO
   vram I offset + $3FFF AND + { addr }
   addr C@ CELLS VIDEO-EXPAND + @
   addr $4000 + C@ CELLS VIDEO-EXPAND + @ 1 LSHIFT OR
   addr $8000 + C@ CELLS VIDEO-EXPAND + @ 2 LSHIFT OR
   VIDEO-PIXELS I 8 * + !
  LOOP EXIT
 THEN
"""


def prepare(folder, fast):
    shutil.copytree(ROOT / "src", folder / "src")
    path = folder / "src/video.fs"
    if fast:
        source = path.read_text(encoding="utf8")
        marker = " 16000 0 DO"
        if source.count(marker) != 1:
            raise ValueError("unexpected video renderer")
        path.write_text(source.replace(marker, FAST + marker), encoding="utf8")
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
