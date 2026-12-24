#!/usr/bin/env python3
"""Collect bounded realtime/monotonic clock bridges around a Sigma clock probe. MIT."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import time


def bridge():
    real_before = time.time_ns()
    mono = time.monotonic_ns()
    real_after = time.time_ns()
    return dict(realtime_before_ns=real_before, monotonic_ns=mono,
                realtime_after_ns=real_after)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('output', type=Path)
    parser.add_argument('--sigma', default='/usr/bin/sigma')
    parser.add_argument('--source', type=Path, help='Alternative probe with the same eight-column row format')
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    result_file = args.output / 'clock-probe.json'
    if result_file.exists():
        raise RuntimeError('Refusing to replace an existing probe result')
    source = args.source.resolve() if args.source else Path(__file__).with_suffix('.fs')
    sigma = Path(args.sigma).resolve()
    fixed = [sigma, source, Path(__file__).resolve()]
    before = {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in fixed}
    samples = [bridge()]
    started = time.monotonic()
    with (args.output / 'sigma-clock.log').open('x') as output:
        child = subprocess.Popen([str(sigma), str(source)], stdout=output,
                                 stderr=subprocess.STDOUT, start_new_session=True)
        try:
            while child.poll() is None:
                if time.monotonic() - started > 10:
                    raise TimeoutError('Clock probe exceeded ten seconds')
                samples.append(bridge())
                time.sleep(0.002)
        finally:
            if child.poll() is None:
                child.terminate()
                try:
                    child.wait(timeout=2)
                except subprocess.TimeoutExpired:
                    child.kill()
                    child.wait(timeout=2)
    samples.append(bridge())
    rows = []
    for line in (args.output / 'sigma-clock.log').read_text().splitlines():
        if line.startswith('CLOCK '):
            row = [int(value) for value in line.split()[1:]]
            if len(row) != 8:
                raise RuntimeError('Malformed Sigma clock row')
            rows.append(row)
    offset_low = max(s['realtime_before_ns'] - s['monotonic_ns'] for s in samples)
    offset_high = min(s['realtime_after_ns'] - s['monotonic_ns'] for s in samples)
    bracketed = len(rows) == 20 and all(r[1] * 1000 <= r[2] <= r[3] * 1000 + 999 for r in rows)
    after = {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in fixed}
    result = dict(uid=os.getuid(), pid=child.pid, main_tid=child.pid, exit=child.returncode,
                  elapsed_seconds=time.monotonic() - started, fixed_hashes=before,
                  fixed_unchanged=before == after, bridges=samples, sigma_rows=rows,
                  offset_low_ns=offset_low, offset_high_ns=offset_high,
                  common_offset_exists=offset_low <= offset_high,
                  ntime_bracketed_by_utime=bracketed,
                  passed=child.returncode == 0 and bracketed and before == after
                         and offset_low <= offset_high)
    result_file.write_text(json.dumps(result, indent=2))
    print(json.dumps({k: v for k, v in result.items() if k not in ('bridges', 'sigma_rows', 'fixed_hashes')}, indent=2))
    return 0 if result['passed'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
