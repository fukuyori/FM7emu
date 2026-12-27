"""Compare batched noise against product audio in disposable source copies (MIT)."""
import argparse
from pathlib import Path
import runpy
import shutil
import statistics
import struct
import tempfile

HERE = Path(__file__).resolve().parent
BASE = runpy.run_path(str(HERE / "psg-silent-compare.py"))
replace = BASE["replace_once"]
run = BASE["run"]


def prepare(folder, variant):
    BASE["prepare"](folder, "B")
    if variant == "A":
        return
    path = folder / "src/synth.fs"
    source = replace(path.read_text(encoding="utf8"),
                     "0 SYNTH-PENDING ! SYNTH-TONES THEN",
                     "0 SYNTH-PENDING ! DUP SYNTH-TONES PSG-NOISE-STEPS THEN")
    source = replace(source, "ELSE steps SYNTH-TONES THEN\n  steps PSG-NOISE-STEPS",
                     "ELSE steps SYNTH-TONES steps PSG-NOISE-STEPS THEN\n ")
    if variant == "bad":
        source = replace(source, "DUP SYNTH-TONES PSG-NOISE-STEPS",
                         "DUP SYNTH-TONES 1+ PSG-NOISE-STEPS")
    path.write_bytes(source.encode())


def check(folder):
    shutil.copy(HERE / "audio-task-state.fs", folder)
    source = (HERE / "psg-silent-check.fs").read_text(encoding="utf8")
    source = replace(source, "FALSE FM-CARD-PRESENT ! Q-EDGES", """
 FALSE FM-CARD-PRESENT !
 Q-RESET 31 6 Q-WRITE 7 7 Q-WRITE 13 Q-RUN
 YM-NOISE-COUNT @ 2 < ABORT" noise period contraction not exercised"
 1 6 Q-WRITE 798 Q-RUN 15 8 Q-WRITE 32 Q-RUN
 Q-EDGES""")
    (folder / "check.fs").write_bytes(source.encode())
    output = run(folder, "check.fs")
    (folder / "trace.txt").write_bytes(output)
    states = (folder / "psg-silent-states.bin").read_bytes()
    count = sum(line.startswith(b"STATE ") for line in output.splitlines())
    if (not count or output.split()[-2:] != [b"PSG-CHECK-OK", str(count).encode()]
            or len(states) != count * 35784):
        raise RuntimeError(f"incomplete check {folder}")
    return output, states


DRIVER = """
INCLUDE src/fm7.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
: N-SET ( value register -- ) YM-CYCLE @ YM-WRITE ;
: N-RUN { frames -- }
 frames 0 DO SYNTH-INDEX @ 798 + 125 * 2 + 3 / SYNTH-FRAME LOOP ;
: N-TEST { level | started -- }
 FALSE FM-CARD-PRESENT ! SYNTH-RESET
 37 0 N-SET 11 2 N-SET 53 4 N-SET 3 6 N-SET 0 7 N-SET
 level 8 N-SET level 9 N-SET level 10 N-SET
 40 N-RUN UTIME DROP TO started 400 N-RUN
 UTIME DROP started - . SYNTH-INDEX @ . YM-LFSR @ . YM-NOISE-COUNT @ .
 YM-NOISE-HALF @ . 0 SYNTH-SAMPLES 1596 CRC32 . CR ;
: N-CHECK LEVEL-NUM N-TEST DEPTH ABORT" stack imbalance" ; N-CHECK BYE
"""


def benchmark(work):
    for level in (0, 15):
        data = {"A": [], "B": []}
        reference = None
        for pair in ("AB", "BA", "BA", "AB"):
            for variant in pair:
                folder = work / variant
                script = DRIVER.replace("LEVEL-NUM", str(level))
                (folder / "bench.fs").write_bytes(script.encode())
                elapsed, *state = map(int, run(folder, "bench.fs").split())
                if len(state) != 5 or state[0] != 440 * 798 or elapsed <= 0:
                    raise RuntimeError("bad benchmark output")
                if reference is None:
                    reference = state
                if reference != state:
                    raise RuntimeError("benchmark final state mismatch")
                data[variant].append(elapsed)
        a, b = (statistics.median(v) for v in data.values())
        print(level, "400 batches us", data, "medians", a, b,
              f"change {(b/a - 1)*100:+.2f}%")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--time", action="store_true", help="time after verification")
    args = parser.parse_args()
    build = HERE.parent / "build"
    build.mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(dir=build, prefix="noise-4004-"))
    print(work, flush=True)
    for variant in ("A", "B", "bad"):
        folder = work / variant
        prepare(folder, variant)
        if variant != "bad":
            for name in ("player", "product-entry"):
                run(folder, "-e", f"INCLUDE src/{name}.fs SAVE {name}.img BYE")
                used = struct.unpack_from("<I", (folder / f"{name}.img").read_bytes(), 12)[0]
                print(variant, name, used, "free", 65535 - used)
        result = check(folder)
        if variant == "A":
            baseline = result
        elif variant == "B":
            if baseline != result:
                raise RuntimeError("trace or state mismatch")
            print("matched records", len(result[1]) // 35784)
        elif result[1] == baseline[1]:
            raise RuntimeError("missed bad step count")
        else:
            print("detected bad step count")
    if args.time:
        benchmark(work)


if __name__ == "__main__":
    main()
