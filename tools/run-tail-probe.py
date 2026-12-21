#!/usr/bin/env python3
"""Serial matched-monitoring control/timed tail-cost experiment on Linux (MIT)."""
import argparse
import importlib.util
import json
from pathlib import Path
import subprocess
import sys

spec = importlib.util.spec_from_file_location('monitor', Path(__file__).with_name('linux-monitor-abba.py'))
monitor = importlib.util.module_from_spec(spec)
spec.loader.exec_module(monitor)


def source_hashes(probe):
    return monitor.hashes([p for p in probe.rglob('*.fs') if p.is_file()])


def original_inputs_fixed(prepared):
    return all(monitor.hashes([Path(name)])[name] == digest
               for name, digest in (prepared['inputs'] | prepared.get('generators', {})).items())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('repo', 'probe', 'output'):
        parser.add_argument('--' + name, type=Path, required=True)
    parser.add_argument('--runtime', type=Path, default=Path('/usr/bin/sigma'))
    parser.add_argument('--include', type=Path, default=Path('/usr/lib/sigma/include'))
    parser.add_argument('--frames', type=int, default=600)
    parser.add_argument('--deadline', type=float, default=60)
    parser.add_argument('--host-scan', action='store_true', help='add the same host scan to every variant')
    args = parser.parse_args()
    if sys.platform != 'linux':
        parser.error('measurement requires Linux')
    import resource
    if args.frames < 1 or args.deadline <= 0:
        parser.error('frames and deadline must be positive')
    args.repo, args.probe, args.output = [p.resolve() for p in (args.repo, args.probe, args.output)]
    args.runtime, args.include = args.runtime.resolve(), args.include.resolve()
    if args.output.is_relative_to(args.repo) and not args.output.is_relative_to(args.repo / 'build'):
        parser.error('repository output must be inside build')
    if args.output.is_relative_to(args.probe):
        parser.error('output must be outside the fixed probe')
    prepared = json.loads((args.probe / 'manifest.json').read_text())
    frame_limit = prepared.get('frame_limit', 1200)
    if args.frames > frame_limit:
        parser.error(f'prepared probe allows at most {frame_limit} frames')
    if not original_inputs_fixed(prepared):
        raise RuntimeError('original diagnostic input changed')
    baseline_sources = source_hashes(args.probe)
    orchestration = monitor.hashes([Path(__file__).resolve()])
    baselines = {}
    for name in ('control', 'timed'):
        args.diagnostic = args.probe / name
        baselines[name] = monitor.integrity(args)
    args.output.mkdir(parents=True, exist_ok=False)
    env = monitor.environment()
    manifest = dict(runtime_version=subprocess.check_output([str(args.runtime), '--version'], text=True).strip(),
                    baselines=baselines, probe_sources=baseline_sources, prepared=prepared,
                    orchestration=orchestration,
                    frames=args.frames, order=['control', 'timed', 'timed', 'control'], host_scan=args.host_scan,
                    environment={key: env.get(key) for key in ('DISPLAY', 'XAUTHORITY', 'XDG_RUNTIME_DIR', 'PULSE_SERVER')})
    (args.output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    monitor.subreaper()
    print(json.dumps(dict(output=str(args.output), runtime_version=manifest['runtime_version'])), flush=True)
    for index, name in enumerate(manifest['order'], 1):
        args.diagnostic = args.probe / name
        before = monitor.integrity(args)
        if (before != baselines[name] or source_hashes(args.probe) != baseline_sources
                or monitor.hashes([Path(__file__).resolve()]) != orchestration
                or not original_inputs_fixed(prepared)):
            raise RuntimeError('fixed input changed before run')
        stem = f'{index}-{name}'
        print('BEGIN ' + stem, flush=True)
        usage_before = resource.getrusage(resource.RUSAGE_CHILDREN)
        record = monitor.run_child([str(args.runtime), 'phases.fs', str(args.frames)], args.diagnostic,
                                   env, args.output / (stem + '.log'), args.host_scan, args.deadline)
        usage_after = resource.getrusage(resource.RUSAGE_CHILDREN)
        record['owned_children_cpu_user_seconds'] = usage_after.ru_utime - usage_before.ru_utime
        record['owned_children_cpu_system_seconds'] = usage_after.ru_stime - usage_before.ru_stime
        after = monitor.integrity(args)
        record.update(variant=name, frames=args.frames, fixed_before=before, fixed_after=after,
                      inputs_unchanged=(after == baselines[name] and source_hashes(args.probe) == baseline_sources
                                        and monitor.hashes([Path(__file__).resolve()]) == orchestration
                                        and original_inputs_fixed(prepared)))
        (args.output / (stem + '.json')).write_text(json.dumps(record, indent=2) + '\n')
        print(json.dumps({key: record[key] for key in ('variant', 'exit_code', 'forced_deadline',
                                                      'inputs_unchanged', 'process_elapsed_seconds')}), flush=True)
        if (record['exit_code'] != 0 or record['forced_deadline'] or not record['inputs_unchanged']
                or any(key in record for key in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))):
            raise RuntimeError('measurement failed; later variants were not run')
    print('COMPLETE', flush=True)


if __name__ == '__main__':
    main()
