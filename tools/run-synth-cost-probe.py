#!/usr/bin/env python3
"""Run private fixed-state component probes with unchanged input/state guards. MIT."""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import re
import subprocess
import sys


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('project','phases','output'):
        parser.add_argument('--'+name,type=Path,required=True)
    parser.add_argument('--reps',type=int,default=200)
    parser.add_argument('--components',nargs='+',choices=('renderer','fm-step','ssg-clocks','ssg-sample','psg-advance','fm-clock','fm-sample','fm-envelope','fm-phase'),
                        default=['renderer','fm-step','ssg-clocks','ssg-sample','psg-advance'])
    args = parser.parse_args()
    if sys.platform != 'linux' or not 1 <= args.reps <= 2000:
        parser.error('Linux and reps 1..2000 required')
    import resource
    for name in ('project','phases','output'):
        setattr(args,name,getattr(args,name).resolve())
    if args.output == args.project or args.output.is_relative_to(args.project):
        parser.error('output must be separate from input project')
    if subprocess.run(['pgrep','-x','sigma'],capture_output=True).returncode == 0:
        raise RuntimeError('Another Sigma is active')
    prepare = load('cost_prepare','prepare-synth-cost-probe.py')
    monitor = load('cost_monitor','linux-monitor-abba.py')
    args.output.mkdir(parents=True,exist_ok=False)
    copies = {}
    for component in args.components:
        for mode in ('baseline','counted','timed'):
            probe = args.output/(component+'-'+mode)
            prepare.prepare(args.project,args.phases,probe,component,mode)
            copies[component,mode] = probe
    def fixed():
        files = [Path('/usr/bin/sigma'),args.phases,Path(__file__).resolve(),
                 Path(__file__).with_name('prepare-synth-cost-probe.py'),
                 Path(__file__).with_name('prepare-fixed-synth-bench.py'),
                 Path(__file__).with_name('linux-monitor-abba.py'),args.project/'prototypes/audio-task-state.fs']
        for folder in (args.project/'src',(args.project/'roms').resolve(),Path('/usr/lib/sigma/include')):
            files.extend(p for p in folder.rglob('*') if p.is_file())
        for probe in copies.values():
            files.extend(probe.rglob('*.fs'))
            files.append(probe/'manifest.json')
        return monitor.hashes(files)
    before = fixed()
    result = dict(runtime=subprocess.check_output(['/usr/bin/sigma','--version'],text=True).strip(),
                  reps=args.reps,components=args.components,inputs=before,runs=[],completed=False,
                  detail_unit='nanoseconds',order=['baseline','counted','timed','timed','counted','baseline'])
    def save():
        (args.output/'results.json').write_text(json.dumps(result,indent=2))
    save()
    monitor.subreaper()
    expected_blobs = None
    for component in args.components:
        for index,mode in enumerate(result['order'],1):
            if fixed() != before:
                raise RuntimeError('Fixed inputs changed')
            probe = copies[component,mode]
            stem = component+'-'+str(index)+'-'+mode
            print('BEGIN',stem,flush=True)
            usage = resource.getrusage(resource.RUSAGE_CHILDREN)
            record = monitor.run_child(['/usr/bin/sigma','bench.fs','baseline',str(args.reps)],probe,os.environ.copy(),
                                       args.output/(stem+'.log'),False,90)
            after = resource.getrusage(resource.RUSAGE_CHILDREN)
            record.update(component=component,mode=mode,stem=stem,
                          child_cpu_seconds=after.ru_utime+after.ru_stime-usage.ru_utime-usage.ru_stime,
                          inputs_unchanged=fixed() == before)
            result['runs'].append(record)
            save()
            if (record['exit_code'] or record['forced_deadline'] or record['owned_group_remaining']
                    or record['main_read_errors'] or not record['inputs_unchanged']
                    or any(key in record for key in ('runner_error','cleanup_error','adopted_cleanup_error'))):
                raise RuntimeError('Probe execution failed: '+stem)
            text = (args.output/(stem+'.log')).read_text()
            times = [tuple(map(int,row)) for row in re.findall(r'^TIME (\d+) (\d+)\s*$',text,re.M)]
            details = [tuple(map(int,row)) for row in re.findall(r'^DETAIL (\d+) (\d+) (\d+)\s*$',text,re.M)]
            totals = re.findall(r'^TOTAL reps=(\d+) us=(\d+)\s*$',text,re.M)
            if (len(times) != args.reps or len(details) != args.reps or len(totals) != 1
                    or [row[0] for row in times] != list(range(args.reps))
                    or [row[0] for row in details] != list(range(args.reps))
                    or tuple(map(int,totals[0])) != (args.reps,sum(row[1] for row in times))
                    or 'FIXED-SYNTH-BENCH-OK' not in text):
                raise RuntimeError('Probe row structure differs: '+stem)
            calls = {row[1] for row in details}
            if mode == 'baseline':
                assert calls == {0} and all(row[2] == 0 for row in details)
            else:
                assert len(calls) == 1 and min(calls) > 0
                assert all(row[2] == 0 for row in details) if mode == 'counted' else all(row[2] > 0 for row in details)
            blobs = {}
            for filename in ('seed.state','frame.state','frame.pcm'):
                raw = (probe/filename).read_bytes()
                (args.output/(stem+'-'+filename)).write_bytes(raw)
                blobs[filename] = hashlib.sha256(raw).hexdigest()
            record['blobs'] = blobs
            record['blobs_identical'] = expected_blobs is None or blobs == expected_blobs
            expected_blobs = blobs
            save()
            if not record['blobs_identical']:
                raise RuntimeError('State/PCM differs: '+stem)
            print('END',stem,'mean-us',sum(row[1] for row in times)/args.reps,'calls',sorted(calls),flush=True)
    result.update(completed=True,fixed_unchanged=fixed() == before,
                  sigma_after=subprocess.run(['pgrep','-x','sigma'],capture_output=True,text=True).stdout.split())
    save()
    assert result['fixed_unchanged'] and not result['sigma_after']
    print('COMPLETE',args.output,flush=True)


if __name__ == '__main__':
    main()
