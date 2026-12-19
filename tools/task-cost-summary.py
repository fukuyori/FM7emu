"""Validate complete TASK cost logs and summarize paired public-API timings."""
from __future__ import annotations

import argparse
import csv
import json
import math
from pathlib import Path
import re
import statistics


LABELS = [
    "echo_1", "echo_4096", "echo_35848", "echo_131072",
    "arith_0", "arith_100", "arith_1000", "arith_10000",
    "memory_0", "memory_100", "memory_1000", "memory_10000",
    "codec", "audio_0", "audio_799",
]
FIELDS = [
    "round", "case", "bytes", "host_us", "submit_us", "wait_us",
    "result_us", "release_us", "poll_us", "total_us", "loop_count",
]
TIMES = FIELDS[3:10]


def stats(values: list[int]) -> dict[str, float | int]:
    ordered = sorted(values)
    return {"min": ordered[0], "median": statistics.median(ordered),
            "p95": ordered[math.ceil(len(ordered) * .95) - 1], "max": ordered[-1]}


def read_run(path: Path, kind: str) -> dict:
    raw = path.read_bytes()
    content = raw.decode("utf-16" if raw.startswith(b"\xff\xfe") else "utf-8-sig")
    lines = content.splitlines()
    if "TASK-COST-OK" not in lines or f"dictionary={kind}" not in lines:
        raise ValueError(f"{path}: missing successful completion")
    rows = []
    for line in lines:
        if not re.match(r"^\d+\s*,", line):
            continue
        values = [int(item.strip()) for item in next(csv.reader([line]))]
        if len(values) != len(FIELDS):
            raise ValueError(f"{path}: invalid column count")
        rows.append(dict(zip(FIELDS, values)))
    cases = 15 if kind == "audio" else 12
    expected = {(round_id, case) for round_id in range(30) for case in range(cases)}
    if len(rows) != len(expected) or {(r["round"], r["case"]) for r in rows} != expected:
        raise ValueError(f"{path}: incomplete or duplicated matrix")
    for row in rows:
        expected_bytes = [1, 4096, 35848, 131072][row["case"]] if row["case"] < 4 else (
            35848 if row["case"] >= 12 else 16)
        expected_count = [0, 100, 1000, 10000][(row["case"] - 4) % 4] if 4 <= row["case"] < 12 else 0
        if row["bytes"] != expected_bytes or row["loop_count"] != expected_count:
            raise ValueError(f"{path}: incorrect workload metadata")
        if any(row[field] < 0 for field in TIMES):
            raise ValueError(f"{path}: negative time")
        if sum(row[field] for field in TIMES[1:-1]) != row["total_us"]:
            raise ValueError(f"{path}: inconsistent phase sum")
    footer = re.search(r"snapshot_us=(\d+)\s+rows=(\d+)\s+checks=(\d+)", content)
    if not footer or int(footer[2]) != len(rows):
        raise ValueError(f"{path}: incorrect completion metadata")
    return {"path": str(path), "snapshot_us": int(footer[1]), "checks": int(footer[3]), "rows": rows}


def summarize(paths: list[Path], kind: str) -> dict:
    runs = [read_run(path, kind) for path in paths]
    count = 15 if kind == "audio" else 12
    cases = {}
    for case in range(count):
        rows = [row for run in runs for row in run["rows"] if row["case"] == case]
        cases[LABELS[case]] = {
            "samples": len(rows),
            **{field: stats([row[field] for row in rows]) for field in TIMES},
            "run_total_medians": [statistics.median(row["total_us"] for row in run["rows"]
                                                     if row["case"] == case) for run in runs],
        }
    pairs = [(2, 0), (3, 0), (7, 4), (11, 8)]
    if kind == "audio":
        pairs += [(12, 2), (13, 12), (14, 13)]
    deltas = {}
    for high, low in pairs:
        values = {field: [] for field in ("host_us", "total_us")}
        for run in runs:
            indexed = {(row["round"], row["case"]): row for row in run["rows"]}
            for round_id in range(30):
                for field in values:
                    values[field].append(indexed[round_id, high][field] - indexed[round_id, low][field])
        deltas[f"{LABELS[high]}_minus_{LABELS[low]}"] = {field: stats(data) for field, data in values.items()}
    return {"runs": [{k: value for k, value in run.items() if k != "rows"} for run in runs],
            "rows": sum(len(run["rows"]) for run in runs), "cases": cases, "paired_deltas": deltas}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--minimal", type=Path, nargs="+", required=True)
    parser.add_argument("--audio", type=Path, nargs="+", required=True)
    parser.add_argument("--audio-controls", type=Path, nargs="+", default=[],
                        help="optional audio-loaded runs with the same 12 minimal cases")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = {"time_unit": "microseconds", "minimal": summarize(args.minimal, "minimal"),
              "audio": summarize(args.audio, "audio"),
              "limits": ["Public API phases; VM restore and inspection not timed separately.",
                         "RELEASE and poll do not prove physical retirement completed.",
                         "Paired differences are comparisons, not direct internal phase timings."]}
    if args.audio_controls:
        result["audio_controls"] = summarize(args.audio_controls, "audio-controls")
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print("configuration,case,host_median_us,total_median_us,total_p95_us")
    for kind in ("minimal", "audio", "audio_controls"):
        if kind not in result:
            continue
        for label, case in result[kind]["cases"].items():
            print(f"{kind},{label},{case['host_us']['median']},{case['total_us']['median']},{case['total_us']['p95']}")
    print("TASK-COST-SUMMARY-OK")


if __name__ == "__main__":
    main()
