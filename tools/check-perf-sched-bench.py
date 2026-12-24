#!/usr/bin/env python3
"""Device-free gate for data-only benchmark instrumentation. MIT."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import subprocess
import time


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('prepared', type=Path)
    parser.add_argument('--sigma', default='/usr/bin/sigma')
    args = parser.parse_args()
    root = args.prepared.resolve()
    result_path = root / 'gate-result.json'
    if result_path.exists():
        raise RuntimeError('Refusing to replace a prior gate result')
    manifest = json.loads((root / 'prepared.json').read_text())
    fixed = {Path(args.sigma).resolve(), *Path('/usr/lib/sigma/include').rglob('*')}
    fixed.update(root / variant / p for variant, entries in manifest['prepared'].items() for p in entries)
    fixed = {p for p in fixed if p.is_file()}
    before = {str(p): digest(p) for p in fixed}
    runs = []
    try:
        for variant in ('gate-reference', 'gate-observed'):
            work = root / variant
            started = time.monotonic()
            with (work / 'build/gate.log').open('x') as output:
                run = subprocess.run([args.sigma, 'bench.fs', '600'], cwd=work,
                                     stdout=output, stderr=subprocess.STDOUT, timeout=60)
            runs.append(dict(variant=variant, exit=run.returncode,
                             elapsed_seconds=time.monotonic()-started))
            if run.returncode:
                raise RuntimeError('Gate benchmark failed: ' + variant)
        names = ('generated.pcm', 'audio-state.bin', 'main-state.bin', 'sub-state.bin', 'main-ram.bin', 'sub-ram.bin')
        comparisons = {}
        for name in names:
            first, second = (root / variant / 'build' / name for variant in ('gate-reference', 'gate-observed'))
            comparisons[name] = dict(bytes=first.stat().st_size, sha256=digest(first),
                                     equal=first.read_bytes() == second.read_bytes())
        raw = (root / 'gate-observed/build/timeline.bin').read_bytes()
        if len(raw) != 600*6*8:
            raise RuntimeError('Unexpected timeline size')
        values = struct.unpack('<3600q', raw)
        timeline_order = all(list(values[i:i+6]) == sorted(values[i:i+6]) for i in range(0, len(values), 6))
        if not timeline_order:
            raise RuntimeError('Clock moved backwards inside a benchmark frame')
        result = dict(runs=runs, comparisons=comparisons, timeline_order_valid=timeline_order,
                      fixed_unchanged=before == {str(p): digest(p) for p in fixed},
                      passed=all(x['equal'] for x in comparisons.values()))
        result['passed'] = result['passed'] and result['fixed_unchanged']
    except BaseException as error:
        result = dict(runs=runs, passed=False, error=repr(error),
                      fixed_unchanged=before == {str(p): digest(p) for p in fixed})
    result['fixed_inputs'] = before
    result_path.write_text(json.dumps(result, indent=2))
    print(json.dumps({k: v for k, v in result.items() if k != 'fixed_inputs'}, indent=2))
    return 0 if result['passed'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
