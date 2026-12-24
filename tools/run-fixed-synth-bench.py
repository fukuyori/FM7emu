#!/usr/bin/env python3
"""Serial Linux fixed-state synthesis benchmark with input integrity checks. MIT."""
import argparse
import importlib.util
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
from types import SimpleNamespace

spec = importlib.util.spec_from_file_location('monitor', Path(__file__).with_name('linux-monitor-abba.py'))
monitor = importlib.util.module_from_spec(spec)
spec.loader.exec_module(monitor)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('repo', 'base', 'probe', 'output'):
        parser.add_argument('--' + name, type=Path, required=True)
    parser.add_argument('--reps', type=int, default=1000)
    parser.add_argument('--device-free', action='store_true',
                        help='use the inherited environment without requiring desktop or audio endpoints')
    args = parser.parse_args()
    if sys.platform != 'linux':
        parser.error('measurement requires Linux')
    import resource
    if not 1 <= args.reps <= 2000:
        parser.error('reps must be 1..2000')
    for name in ('repo', 'base', 'probe', 'output'):
        setattr(args, name, getattr(args, name).resolve())
    if args.output.is_relative_to(args.probe) or args.output.is_relative_to(args.base):
        parser.error('output must be separate from fixed inputs')
    fixed_args = SimpleNamespace(repo=args.repo, diagnostic=args.base,
                                 runtime=Path('/usr/bin/sigma').resolve(), include=Path('/usr/lib/sigma/include'))
    prepared = json.loads((args.probe / 'manifest.json').read_text())
    if prepared.get('reachability'):
        raise RuntimeError('reachability-instrumented copy cannot be used for timing')
    def fixed():
        return dict(environment=monitor.integrity(fixed_args),
                    probe=monitor.hashes(list(args.probe.rglob('*.fs')) + [args.probe / 'manifest.json']),
                    probe_roms=monitor.hashes(monitor.files_under((args.probe / 'roms').resolve())),
                    inputs=monitor.hashes([Path(p) for p in prepared['inputs']]),
                    orchestration=monitor.hashes([Path(__file__).resolve()]))
    baseline = fixed()
    if baseline['inputs'] != prepared['inputs']:
        raise RuntimeError('prepared inputs changed')
    args.output.mkdir(parents=True, exist_ok=False)
    order = ['baseline', 'candidate', 'candidate', 'baseline']
    manifest = dict(runtime=subprocess.check_output([str(fixed_args.runtime), '--version'], text=True).strip(),
                    order=order, reps=args.reps, baseline=baseline, prepared=prepared,
                    device_free=args.device_free)
    (args.output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    monitor.subreaper()
    env = os.environ.copy() if args.device_free else monitor.environment()
    manifest['environment'] = {key: env.get(key) for key in ('DISPLAY', 'XAUTHORITY', 'XDG_RUNTIME_DIR', 'PULSE_SERVER')}
    (args.output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    blob_hashes = None
    for index, name in enumerate(order, 1):
        if fixed() != baseline:
            raise RuntimeError('input changed before run')
        stem = f'{index}-{name}'
        usage = resource.getrusage(resource.RUSAGE_CHILDREN)
        record = monitor.run_child([str(fixed_args.runtime), 'bench.fs', name, str(args.reps)],
                                   args.probe, env, args.output / (stem + '.log'), False, 90)
        after = resource.getrusage(resource.RUSAGE_CHILDREN)
        record.update(owned_child_cpu_seconds=after.ru_utime + after.ru_stime - usage.ru_utime - usage.ru_stime,
                      inputs_unchanged=fixed() == baseline)
        blobs = {}
        for filename in ('seed.state', 'frame.state', 'frame.pcm'):
            destination = args.output / (stem + '-' + filename)
            shutil.copyfile(args.probe / filename, destination)
            blobs[filename] = monitor.hashes([destination])[str(destination)]
        record['blobs'] = blobs
        record['blobs_identical'] = blob_hashes is None or blobs == blob_hashes
        blob_hashes = blobs
        (args.output / (stem + '.json')).write_text(json.dumps(record, indent=2) + '\n')
        log = (args.output / (stem + '.log')).read_text()
        if (record['exit_code'] != 0 or record['forced_deadline'] or not record['inputs_unchanged']
                or not record['blobs_identical'] or record['owned_group_remaining']
                or any(k in record for k in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))
                or 'FIXED-SYNTH-BENCH-OK' not in log):
            raise RuntimeError('benchmark validation failed: ' + stem)
        print(stem, record['owned_child_cpu_seconds'], flush=True)
    print('COMPLETE', flush=True)


if __name__ == '__main__':
    main()
