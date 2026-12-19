"""Verify Windows Sigma standard-stream modes using byte-captured children."""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path
import subprocess


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sigma", default="C:/Program Files/FORTH Sigma/sigma.exe")
    parser.add_argument("--output", type=Path, required=True,
                        help="new evidence directory (must not already exist)")
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=False)
    payload = bytes(range(256))
    prelude = "REQUIRE-EXTENSION ALSO EXTENSION\n"
    modes = "TRUE DIAGNOSTICS-TO-STDERR\nTRUE STDOUT-BINARY THROW\n"
    reader = '''CREATE STDIO-BUFFER 256 ALLOT
: STDIO-READ { | received -- }
 0 TO received BEGIN received 256 < WHILE
 STDIO-BUFFER received + 256 received - STDIN READ-FILE THROW
 DUP 0= ABORT" early eof" received + TO received REPEAT ;
STDIO-READ
'''
    writers = {
        "write_file": "STDIO-BUFFER 256 STDOUT WRITE-FILE THROW",
        "write_available": ''': STDIO-SEND { | sent accepted -- }
 0 TO sent BEGIN sent 256 < WHILE
 STDIO-BUFFER sent + 256 sent - STDOUT WRITE-AVAILABLE THROW TO accepted
 accepted sent + TO sent REPEAT ; STDIO-SEND''',
        "type": "STDIO-BUFFER 256 TYPE",
        "emit": ": STDIO-EMIT 256 0 DO STDIO-BUFFER I + C@ EMIT LOOP ; STDIO-EMIT",
    }
    cases = []
    for name, writer in writers.items():
        cases.append(("binary_" + name, prelude + modes + reader + writer +
                      "\nSTDOUT FLUSH-FILE THROW BYE\n", payload, "bytes", payload))
    cases.append(("default_text", prelude + reader + writers["write_file"] +
                  "\nSTDOUT FLUSH-FILE THROW BYE\n", payload, "bytes",
                  payload.replace(b"\n", b"\r\n")))
    cases.append(("switch_back", prelude + '''." T" CR
TRUE STDOUT-BINARY THROW ." B" CR
FALSE STDOUT-BINARY THROW ." T" CR STDOUT FLUSH-FILE THROW BYE
''', b"", "bytes", b"T\r\nB\nT\r\n"))
    for name, program, kind in [
        ("abort", ': STDIO-FAIL TRUE ABORT" expected failure" ; STDIO-FAIL', "error"),
        ("undefined", "STDIO-DELIBERATELY-UNDEFINED", "error"),
        ("warning", ": STDIO-WARNING ; : STDIO-WARNING ; BYE", "warning"),
    ]:
        cases.append(("diagnostics_" + name, prelude + modes + program + "\n",
                      b"", kind, b""))
    cases.append(("diagnostics_reset", prelude + modes +
                  'FALSE DIAGNOSTICS-TO-STDERR\nSTDIO-DELIBERATELY-UNDEFINED\n',
                  b"", "reset_error", b""))
    results = []
    try:
        for name, program, input_bytes, kind, expected in cases:
            script = (args.output / (name + ".fs")).resolve()
            script.write_text(program, encoding="utf-8")
            run = subprocess.run([args.sigma, str(script)], input=input_bytes,
                                 capture_output=True, timeout=5)
            (args.output / (name + ".stdout.bin")).write_bytes(run.stdout)
            (args.output / (name + ".stderr.bin")).write_bytes(run.stderr)
            if kind == "bytes":
                ok = run.returncode == 0 and run.stdout == expected and not run.stderr
            elif kind == "reset_error":
                ok = run.returncode != 0 and bool(run.stdout) and not run.stderr
            else:
                ok = not run.stdout and bool(run.stderr) and (
                    run.returncode != 0 if kind == "error" else run.returncode == 0)
            result = {"case": name, "exit": run.returncode, "stdout_bytes": len(run.stdout),
                      "stderr_bytes": len(run.stderr), "passed": ok}
            results.append(result)
            print(json.dumps(result))
            if not ok:
                raise AssertionError(f"{name}: unexpected stream contents or exit")
    finally:
        (args.output / "results.json").write_text(json.dumps({"cases": results,
            "sigma": args.sigma, "pipes_only": True,
            "payload_sha256": hashlib.sha256(payload).hexdigest()}, indent=2) + "\n", encoding="utf-8")
    print("STDIO-MODES-OK")


if __name__ == "__main__":
    main()
