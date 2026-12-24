#!/usr/bin/env python3
"""Bounded live Linux ABBA for existing Forth renderers, with state/input guards. MIT."""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import re
import shutil
import statistics
import subprocess
import sys


SNAPSHOT = r'''
CREATE BR-STATE PT-STATE-BYTES ALLOT
: BR-FILE { address length path path-length | fid -- }
 path path-length W/O BIN CREATE-FILE THROW TO fid
 address length fid WRITE-FILE THROW fid CLOSE-FILE THROW ;
: BR-CPU { cpu path path-length | fid saved -- }
 R.A CPU-LIVE - 6 CELLS <> ABORT" CPU scalar layout changed"
 path path-length W/O BIN CREATE-FILE THROW TO fid
 CURRENT-CPU @ TO saved cpu CPU-SWITCH
 CYCLES 1 CELLS fid WRITE-FILE THROW
 R.A STATE-BYTES 6 CELLS - fid WRITE-FILE THROW
 saved CPU-SWITCH fid CLOSE-FILE THROW ;
: BR-DUMP ( -- )
 BR-STATE PT-ENCODE BR-STATE PT-STATE-BYTES S" build/audio-state.bin" BR-FILE
 MAIN-CPU S" build/main-state.bin" BR-CPU
 SUB-CPU S" build/sub-state.bin" BR-CPU
 MAIN-CPU CPU-RAM CPU-FIELD @ 65536 S" build/main-ram.bin" BR-FILE
 SUB-CPU CPU-RAM CPU-FIELD @ 65536 S" build/sub-ram.bin" BR-FILE ;
'''


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def prepare(project, target):
    target.mkdir()
    shutil.copytree(project / 'src', target / 'src')
    shutil.copytree(project / 'roms', target / 'roms')
    (target / 'build').mkdir()
    source = (project / 'prototypes/native-audio/bench.fs').read_text()
    assert source.count('INCLUDE src/player.fs') == 1 and source.count('NB-MAIN\nBYE') == 1
    codec = (project / 'prototypes/audio-task-state.fs').read_text()
    source = source.replace('INCLUDE src/player.fs', 'INCLUDE src/player.fs\n' + codec)
    source = source.replace('NB-MAIN\nBYE', SNAPSHOT + '\nNB-MAIN BR-DUMP\nBYE')
    (target / 'bench.fs').write_text(source)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('baseline', 'candidate', 'gate-before', 'gate-after', 'output'):
        parser.add_argument('--' + name, type=Path, required=True)
    parser.add_argument('--frames', type=int, default=18000)
    args = parser.parse_args()
    if sys.platform != 'linux':
        parser.error('measurement requires Linux')
    import resource
    if os.getuid() == 0 or not 1 <= args.frames <= 18000:
        parser.error('normal user and frames 1..18000 required')
    for name in ('baseline', 'candidate', 'gate_before', 'gate_after', 'output'):
        setattr(args, name, getattr(args, name).resolve())
    gates = [json.loads(path.read_text()) for path in (args.gate_before, args.gate_after)]
    if not all(gate['passed'] for gate in gates) or gates[0]['comparisons'] != gates[1]['comparisons']:
        raise RuntimeError('Baseline/candidate generated PCM, CPU/RAM and audio-state gate differs')
    for project in (args.baseline, args.candidate):
        if args.output == project or args.output.is_relative_to(project):
            parser.error('output must be separate from input projects')
    monitor = load('render_monitor', 'linux-monitor-abba.py')
    desktop = load('render_desktop', 'run-perf-sched-bench.py')
    env = desktop.desktop_environment()
    desktop.check_idle(env)
    sink = desktop.sink_state(env)
    args.output.mkdir(parents=True, exist_ok=False)
    works = {}
    for name, project in (('baseline', args.baseline), ('candidate', args.candidate)):
        works[name] = args.output / name
        prepare(project, works[name])
    if (works['baseline'] / 'bench.fs').read_bytes() != (works['candidate'] / 'bench.fs').read_bytes():
        raise RuntimeError('Existing workload or common instrumentation differs')
    def fixed():
        paths = [Path('/usr/bin/sigma'), Path(__file__).resolve(), args.gate_before, args.gate_after,
                 Path(__file__).with_name('linux-monitor-abba.py'),
                 Path(__file__).with_name('run-perf-sched-bench.py')]
        paths.extend(p for p in Path('/usr/lib/sigma/include').rglob('*') if p.is_file())
        for work in works.values():
            paths.append(work / 'bench.fs')
            for folder in ('src', 'roms'):
                paths.extend(p for p in (work / folder).rglob('*') if p.is_file())
        return monitor.hashes(paths)
    inputs = fixed()
    result = dict(frames=args.frames, uid=os.getuid(), order=['baseline', 'candidate', 'candidate', 'baseline'],
                  runtime=subprocess.check_output(['/usr/bin/sigma', '--version'], text=True).strip(),
                  before=sink, inputs=inputs, gate_comparisons=gates[0]['comparisons'], runs=[])
    def save():
        (args.output / 'results.json').write_text(json.dumps(result, indent=2))
    save()
    monitor.subreaper()
    reference = None
    for index, variant in enumerate(result['order'], 1):
        desktop.check_idle(env)
        if fixed() != inputs or desktop.sink_state(env) != sink:
            raise RuntimeError('Inputs or sink state changed before run')
        print('BEGIN', index, variant, args.frames, 'frames', flush=True)
        usage = resource.getrusage(resource.RUSAGE_CHILDREN)
        record = monitor.run_child(['/usr/bin/sigma', 'bench.fs', str(args.frames)], works[variant], env,
                                   args.output / f'{index}-{variant}.log', False, args.frames / 60 + 180)
        after = resource.getrusage(resource.RUSAGE_CHILDREN)
        record.update(variant=variant, process_cpu_seconds=after.ru_utime+after.ru_stime-usage.ru_utime-usage.ru_stime,
                      inputs_unchanged=fixed() == inputs, sink_unchanged=desktop.sink_state(env) == sink)
        result['runs'].append(record)
        save()
        if (record['exit_code'] != 0 or record['forced_deadline'] or record['owned_group_remaining']
                or record['main_read_errors'] or not record['inputs_unchanged'] or not record['sink_unchanged']
                or any(key in record for key in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))):
            raise RuntimeError('Run failed; inspect saved log and results')
        text = (args.output / f'{index}-{variant}.log').read_text()
        line = next(line for line in text.splitlines() if line.startswith('RESULT '))
        counters = {key: int(value) for key, value in re.findall(r'([\w-]+)=\s*(-?\d+)', line)}
        header = 'cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted'
        raw_rows = text.split(header, 1)[1].strip().splitlines()
        rows = [list(map(int, row.split(','))) for row in raw_rows]
        if counters['frames'] != args.frames or len(rows) != args.frames:
            raise RuntimeError('Frame count differs')
        if any(len(row) != 7 or sum(row[:5]) != row[5] for row in rows):
            raise RuntimeError('Frame timing fields differ')
        if any(row[6] < (rows[i-1][6] if i else 0) for i, row in enumerate(rows)) or rows[-1][6] != counters['emitted']:
            raise RuntimeError('PCM emission counters differ')
        states = {}
        for name in ('audio-state.bin', 'main-state.bin', 'sub-state.bin', 'main-ram.bin', 'sub-ram.bin'):
            source = works[variant] / 'build' / name
            destination = args.output / f'{index}-{variant}-{name}'
            shutil.copyfile(source, destination)
            states[name] = (hashlib.sha256(desktop.audio_logical_state(source)).hexdigest()
                            if name == 'audio-state.bin' else digest(source))
        record['states'] = states
        record['states_identical'] = reference is None or states == reference
        reference = states
        record['result'] = counters
        record['metrics'] = {name: dict(mean_us=statistics.mean(row[i] for row in rows),
                                       median_us=statistics.median(row[i] for row in rows),
                                       max_us=max(row[i] for row in rows))
                             for i, name in enumerate(header.split(',')[:-1])}
        save()
        if not record['states_identical']:
            raise RuntimeError('End audio/CPU/RAM state differs; no automatic additional run')
        print('END', index, variant, counters, 'CPU', record['process_cpu_seconds'], flush=True)
    result.update(after=desktop.sink_state(env), fixed_unchanged=fixed() == inputs,
                  sigma_after=subprocess.run(['pgrep', '-x', 'sigma'], capture_output=True, text=True).stdout.split(),
                  sink_inputs_after=desktop.command(env, 'pactl', 'list', 'short', 'sink-inputs'))
    result['completed'] = (result['fixed_unchanged'] and result['after'] == sink
                           and not result['sigma_after'] and not result['sink_inputs_after'])
    save()
    if not result['completed']:
        raise RuntimeError('Campaign completion guard failed')
    print('COMPLETE', args.output, flush=True)


if __name__ == '__main__':
    main()
