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


def candidate(source, variant):
    # The closed batch has no sink or timer callbacks. Outside it, including
    # a reentrant first-sample flush, the pending count is always zero.
    source = replace_once(source, ": SYNTH-PSG-TO { tick | steps -- }", r"""
VARIABLE SYNTH-PENDING
: SYNTH-TONES ( steps -- )
 3 0 DO DUP I PSG-TONE-STEPS LOOP DROP ;
: SYNTH-COMMIT-TONES ( -- )
 SYNTH-PENDING @ ?DUP IF 0 SYNTH-PENDING ! SYNTH-TONES THEN ;
: SYNTH-PSG-TO { tick silent | steps -- }""")
    source = replace_once(source, "steps IF 3 0 DO steps I PSG-TONE-STEPS LOOP steps PSG-NOISE-STEPS steps PSG-ENVELOPE-STEPS THEN",
                          """steps IF
  silent IF steps SYNTH-PENDING +! ELSE steps SYNTH-TONES THEN
  steps PSG-NOISE-STEPS steps PSG-ENVELOPE-STEPS
 THEN""")
    source = replace_once(source, "MAX SYNTH-PSG-TO", "MAX psg-zero SYNTH-PSG-TO")
    source = replace_once(source, ": SYNTH-TO {", ": SYNTH-RENDER {")
    source = replace_once(source, ":NONAME ( -- ) CYCLES", r"""\ Include the PSG step preceding a failing FM sample.
: SYNTH-TO ( cpu-tick -- )
 ['] SYNTH-RENDER CATCH SYNTH-COMMIT-TONES THROW ;
:NONAME ( -- ) CYCLES""")
    if variant == "bad-step":
        return replace_once(source, "IF 0 SYNTH-PENDING !", "IF 1+ 0 SYNTH-PENDING !")
    if variant == "bad-throw":
        return replace_once(source, "CATCH SYNTH-COMMIT-TONES THROW",
                            "CATCH DUP IF 0 SYNTH-PENDING ! THROW THEN DROP SYNTH-COMMIT-TONES")
    return source


def prepare(folder, variant):
    shutil.copytree(ROOT / "src", folder / "src")
    if variant != "A":
        path = folder / "src/synth.fs"
        path.write_bytes(candidate(path.read_text(encoding="utf8"), variant).encode())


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
    args = parser.parse_args()
    build = ROOT / "build"
    build.mkdir(exist_ok=True)
    work = Path(tempfile.mkdtemp(prefix="psg-3949-", dir=build))
    print(work, flush=True)
    variants = ("A", "B") if args.prepare_only else ("A", "B", "bad-step", "bad-throw")
    for variant in variants:
        folder = work / variant
        prepare(folder, variant)
        if variant in ("A", "B"):
            for name in ("player", "product-entry"):
                run(folder, "-e", f"INCLUDE src/{name}.fs SAVE {name}.img BYE")
                used = struct.unpack_from("<I", (folder / f"{name}.img").read_bytes(), 12)[0]
                print(variant, name, used, "free", 65535 - used)
            if args.prepare_only:
                continue
        result = check(folder)
        if variant == "A":
            reference = result
            print("trace/state bytes", *map(len, reference))
        elif variant == "B" and result != reference:
            raise RuntimeError(f"unexpected comparison for {variant}")
        elif variant.startswith("bad") and result[1] == reference[1]:
            raise RuntimeError(f"state comparison missed {variant}")
        else:
            print(variant, "matched" if result == reference else "difference detected")


if __name__ == "__main__":
    main()
