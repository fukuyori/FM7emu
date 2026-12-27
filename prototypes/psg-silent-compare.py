"""Build isolated PSG variants and check equivalence without timing or audio. MIT."""
from pathlib import Path
import argparse
import shutil
import struct
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def replace_once(source, old, new):
    if source.count(old) != 1:
        raise ValueError(f"unexpected synth.fs layout at {old!r}")
    return source.replace(old, new)


def variant_source(source, variant):
    if variant == "A":
        # Restore the original per-sample loop in the comparison copy only.
        start = source.index("\nVARIABLE SYNTH-PENDING")
        end = source.index(": SYNTH-BATCH-READY?", start)
        source = source[:start] + """: SYNTH-PSG-TO { tick | steps -- }
 YM-DIV @ tick YM-CYCLE @ - + 8 /MOD TO steps YM-DIV !
 steps IF 3 0 DO steps I PSG-TONE-STEPS LOOP steps PSG-NOISE-STEPS steps PSG-ENVELOPE-STEPS THEN
 tick YM-CYCLE ! ;
""" + source[end:]
        source = replace_once(source, "MAX psg-zero SYNTH-PSG-TO", "MAX SYNTH-PSG-TO")
        source = replace_once(source, ": SYNTH-RENDER {", ": SYNTH-TO {")
        start = source.index("\\ Include the PSG step")
        return source[:start] + source[source.index(":NONAME ( -- ) CYCLES", start):]
    if variant in ("C", "bad-active"):
        steps = "steps" if variant == "C" else "steps 1+"
        return replace_once(source, "ELSE steps SYNTH-TONES THEN",
                            f"ELSE 3 0 DO {steps} I PSG-TONE-STEPS LOOP THEN")
    if variant == "bad-step":
        return replace_once(source, "IF 0 SYNTH-PENDING !", "IF 1+ 0 SYNTH-PENDING !")
    if variant == "bad-throw":
        return replace_once(source, "CATCH SYNTH-COMMIT-TONES THROW",
                            "CATCH DUP IF 0 SYNTH-PENDING ! THROW THEN DROP SYNTH-COMMIT-TONES")
    return source


def prepare(folder, variant):
    shutil.copytree(ROOT / "src", folder / "src")
    if variant != "B":
        path = folder / "src/synth.fs"
        path.write_bytes(variant_source(path.read_text(encoding="utf8"), variant).encode())


def run(folder, *args):
    return subprocess.check_output(["sigma", *args], cwd=folder, timeout=120)


def check(folder):
    for name in ("audio-task-state.fs", "psg-silent-check.fs"):
        shutil.copy(ROOT / "prototypes" / name, folder)
    output = run(folder, "psg-silent-check.fs")
    (folder / "trace.txt").write_bytes(output)
    states = (folder / "psg-silent-states.bin").read_bytes()
    records = sum(line.startswith(b"STATE ") for line in output.splitlines())
    if (not records or output.split()[-2:] != [b"PSG-CHECK-OK", str(records).encode()]
            or len(states) != records * 35784):
        raise RuntimeError(f"incomplete test in {folder}")
    return output, states


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--prepare-only", action="store_true")
    parser.add_argument("--direct-tones", action="store_true",
                        help="compare product B with direct active-tone loop C")
    args = parser.parse_args()
    build = ROOT / "build"
    build.mkdir(exist_ok=True)
    prefix = "psg-3965-" if args.direct_tones else "psg-3949-"
    work = Path(tempfile.mkdtemp(prefix=prefix, dir=build))
    print(work, flush=True)
    pair = ("B", "C") if args.direct_tones else ("A", "B")
    faults = ("bad-active",) if args.direct_tones else ("bad-step", "bad-throw")
    for variant in pair + (() if args.prepare_only else faults):
        folder = work / variant
        prepare(folder, variant)
        if variant in pair:
            for name in ("player", "product-entry"):
                run(folder, "-e", f"INCLUDE src/{name}.fs SAVE {name}.img BYE")
                used = struct.unpack_from("<I", (folder / f"{name}.img").read_bytes(), 12)[0]
                print(variant, name, used, "free", 65535 - used)
            if args.prepare_only:
                continue
        result = check(folder)
        if variant == pair[0]:
            reference = result
            print("trace/state bytes", *map(len, reference))
        elif variant == pair[1] and result != reference:
            raise RuntimeError(f"unexpected comparison for {variant}")
        elif variant.startswith("bad") and result[1] == reference[1]:
            raise RuntimeError(f"state comparison missed {variant}")
        else:
            print(variant, "matched" if result == reference else "difference detected")


if __name__ == "__main__":
    main()
