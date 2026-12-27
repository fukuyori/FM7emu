"""Compare isolated 6809 short-branch variants. FM7emu (MIT)."""
import argparse
from pathlib import Path
import shutil
import statistics
import struct
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
OLD = "TEXT: BRANCH ( flag -- ) 3 +CY FETCH SWAP IF SEXT8 +PC ELSE DROP THEN"
# Displacement in direct memory: only store final PC. Keep I/O order even
# when a device changes PC or calls STOP-RUN during the displacement read.
NEW = ("TEXT: BRANCH ( flag -- ) 3 +CY IF R.PC @ DUP 8 RSHIFT CELLS READ-PAGES @ + @ "
       "DUP IF OVER + C@ SEXT8 + 1+ 65535 AND R.PC ! "
       "ELSE DROP FETCH-AT-PC SEXT8 +PC THEN ELSE FETCH DROP THEN")


def run(folder, query):
    return subprocess.check_output(["sigma", "-e", query + " BYE"], cwd=folder, timeout=60)


def prepare(folder):
    shutil.copytree(ROOT / "src", folder / "src")
    shutil.copy(Path(__file__).with_suffix(".fs"), folder)
    (folder / "tests").mkdir()
    for name in ("check.fs", "cpu.fs"):
        shutil.copy(ROOT / "tests" / name, folder / "tests")
    if folder.name == "B":
        path = folder / "src/cpu/6809.fs"
        source = path.read_bytes()
        if source.count(OLD.encode()) != 1:
            raise ValueError("expected original BRANCH definition")
        path.write_bytes(source.replace(OLD.encode(), NEW.encode()))
    for name in ("player", "product-entry"):
        run(folder, f"INCLUDE src/{name}.fs SAVE {name}.img")
        used = struct.unpack_from("<I", (folder / f"{name}.img").read_bytes(), 12)[0]
        print(folder.name, name, used, "free", 65535 - used)
    cpu = run(folder, "INCLUDE tests/cpu.fs")
    if b"failed 0" not in cpu:
        raise ValueError(cpu)
    print(folder.name, cpu.decode().strip())
    trace = run(folder, "INCLUDE branch-4005.fs B-CHECK")
    (folder / "trace.txt").write_bytes(trace)
    lines = trace.splitlines()
    if (sum(row.startswith(b"S ") for row in lines) != 6144 or
            sum(row.startswith(b"IO ") for row in lines) != 4096 or lines[-1] != b"END"):
        raise ValueError(f"incomplete trace in {folder}")
    return trace


def benchmark(work, test, pairs):
    samples = {"A": [], "B": []}
    expected = None
    for i in range(pairs):
        for variant in ("AB" if i % 2 == 0 else "BA"):
            data = run(work / variant, f"INCLUDE branch-4005.fs {test} B-TIME")
            elapsed, *state = map(int, data.split())
            if len(state) != 8 or state[0] < 10100000 or elapsed <= 0:
                raise ValueError(data)
            if expected is None:
                expected = state
            if state != expected:
                raise ValueError(f"{state} differs from {expected}")
            samples[variant].append(elapsed)
            print(test, i, variant, elapsed, state, flush=True)
    a, b = (statistics.median(samples[v]) for v in "AB")
    print(test, "median us", a, b, "reduction %", round(100 * (1 - b / a), 3),
          "B faster", sum(x > y for x, y in zip(samples["A"], samples["B"])), "/", pairs)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pairs", type=int, default=0, help="even number of timing pairs per workload")
    args = parser.parse_args()
    if args.pairs < 0 or args.pairs % 2:
        parser.error("use an even number of pairs")
    (ROOT / "build").mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix="branch-4005-", dir=ROOT / "build"))
    print(work, flush=True)
    if prepare(work / "A") != prepare(work / "B"):
        raise ValueError("branch trace mismatch")
    print("matched 6144 states and 4096 I/O reads", flush=True)
    if args.pairs:
        for test in ("B-BIASED", "B-MIX"):
            benchmark(work, test, args.pairs)


if __name__ == "__main__":
    main()
