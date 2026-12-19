"""Validate complete persistent-audio benchmark runs and summarize timings."""
from __future__ import annotations

import argparse
import csv
import json
import math
from pathlib import Path
import re
import statistics

FIELDS = ["iteration", "mode", "target", "samples", "host_apply_us", "host_state_ready_us",
          "request_reply_us", "wait_us", "wait_calls", "wait_max_us", "read_us", "write_us",
          "error_read_us"]
TIME_FIELDS = [field for field in FIELDS if field.endswith("_us")]
FRAME_CYCLES = 127 * 262


def stats(values: list[int]) -> dict:
    values = sorted(values)
    return {"min": values[0], "median": statistics.median(values),
            "p95": values[math.ceil(len(values) * .95) - 1], "max": values[-1]}


def load_run(path: Path) -> dict:
    raw = path.read_bytes()
    content = raw.decode("utf-16" if raw.startswith(b"\xff\xfe") else "utf-8-sig")
    lines = content.splitlines()
    if "PROC-AUDIO-BENCH-OK" not in lines:
        raise ValueError(f"{path}: no successful completion")
    rows = []
    for line in lines:
        if not re.match(r"^\d+\s*,", line):
            continue
        values = [int(value.strip()) for value in next(csv.reader([line]))]
        if len(values) != len(FIELDS):
            raise ValueError(f"{path}: incorrect columns")
        row = dict(zip(FIELDS, values))
        iteration, mode = row["iteration"], row["mode"]
        target = (4 + iteration * 2 + (mode ^ (iteration & 1))) * FRAME_CYCLES
        samples = target * 48000 // 2000000 - (target - FRAME_CYCLES) * 48000 // 2000000
        if row["target"] != target or row["samples"] != samples or samples not in (798, 799):
            raise ValueError(f"{path}: incorrect emulated timing")
        if any(row[field] < 0 for field in TIME_FIELDS):
            raise ValueError(f"{path}: negative time")
        if row["host_state_ready_us"] < row["host_apply_us"]:
            raise ValueError(f"{path}: invalid host phase")
        if sum(row[field] for field in ("wait_us", "read_us", "write_us", "error_read_us")) > row["request_reply_us"]:
            raise ValueError(f"{path}: overlapping or inconsistent phases")
        rows.append(row)
    expected = {(iteration, mode) for iteration in range(60) for mode in (0, 1)}
    if len(rows) != 120 or {(r["iteration"], r["mode"]) for r in rows} != expected:
        raise ValueError(f"{path}: missing or repeated rows")
    startup = re.search(r"proc_start_api_us=(\d+)\s+open_to_init_ack_us=(\d+)", content)
    if not startup:
        raise ValueError(f"{path}: startup timings missing")
    return {"path": str(path), "proc_start_api_us": int(startup[1]),
            "open_to_init_ack_us": int(startup[2]), "rows": rows}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("logs", nargs="+", type=Path)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    runs = [load_run(path) for path in args.logs]
    result = {"time_unit": "microseconds", "frame_cycles": FRAME_CYCLES,
              "runs": [{key: value for key, value in run.items() if key != "rows"} for run in runs],
              "modes": {}}
    for mode, name in ((0, "full_state"), (1, "pcm_only")):
        rows = [row for run in runs for row in run["rows"] if row["mode"] == mode]
        result["modes"][name] = {"samples": len(rows), "sample_counts": sorted({r["samples"] for r in rows}),
                                  **{field: stats([row[field] for row in rows]) for field in TIME_FIELDS},
                                  "run_reply_medians": [statistics.median(row["request_reply_us"] for row in run["rows"]
                                                                          if row["mode"] == mode) for run in runs]}
    result["limits"] = ["Windows pipes, no audio device or ROM.",
                        "Modes advance adjacent intervals, not identical initial states.",
                        "API call intervals are not native internal subphase timings.",
                        "No emulator CPU overlap, IRQ integration or underrun test."]
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    for mode, data in result["modes"].items():
        print(mode, json.dumps({field: data[field]["median"] for field in TIME_FIELDS}))
    print("PROC-AUDIO-SUMMARY-OK")


if __name__ == "__main__":
    main()
