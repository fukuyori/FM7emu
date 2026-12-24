#!/usr/bin/env python3
"""Run one private, bounded Forth benchmark/capture as the normal desktop user. MIT."""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import re
import shlex
import shutil
import signal
import struct
import subprocess
import time


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def bridge():
    first = time.time_ns()
    mono = time.monotonic_ns()
    return dict(realtime_before_ns=first, monotonic_ns=mono, realtime_after_ns=time.time_ns())


def desktop_environment():
    env = os.environ.copy()
    rows = subprocess.check_output(['pgrep', '-a', 'Xwayland'], text=True).splitlines()
    if len(rows) != 1:
        raise RuntimeError('Exactly one live Xwayland display is required')
    words = shlex.split(rows[0])
    displays = [w for w in words if re.fullmatch(r':\d+(?:\.\d+)?', w)]
    if len(displays) != 1:
        raise RuntimeError('Cannot identify the desktop display')
    env.update(DISPLAY=displays[0], XAUTHORITY=words[words.index('-auth')+1],
               XDG_RUNTIME_DIR=f'/run/user/{os.getuid()}',
               PULSE_SERVER=f'unix:/run/user/{os.getuid()}/pulse/native')
    if not Path(env['XAUTHORITY']).is_file():
        raise RuntimeError('Current display authorization file is absent')
    return env


def command(env, *args):
    return subprocess.check_output(args, env=env, text=True).strip()


def sink_state(env):
    sink = command(env, 'pactl', 'get-default-sink')
    return dict(sink=sink, volume=command(env, 'pactl', 'get-sink-volume', sink),
                mute=command(env, 'pactl', 'get-sink-mute', sink))


def check_idle(env):
    if command(env, 'pactl', 'list', 'short', 'sink-inputs'):
        raise RuntimeError('Another sound playback is active; measurement not started')
    if subprocess.run(['pgrep', '-x', 'sigma'], capture_output=True).returncode == 0:
        raise RuntimeError('Another Sigma is active; measurement not started')


def stop_group(child):
    if child is None:
        return
    for sig in (signal.SIGTERM, signal.SIGKILL):
        if child.poll() is not None:
            return
        try:
            os.killpg(child.pid, sig)
        except ProcessLookupError:
            pass
        try:
            child.wait(timeout=2)
        except subprocess.TimeoutExpired:
            continue


def audio_logical_state(path):
    data = bytearray(path.read_bytes())
    if len(data) != 35784 or struct.unpack_from('<q', data, 35752)[0] != 0:
        raise RuntimeError('Audio codec layout changed or unflushed synthesis remains')
    # Existing PT codec retains inactive backing bytes. Host +/-1 PCM correction
    # can touch those bytes; preserve raw files and normalize only this inactive area.
    data[27288:35480] = bytes(8192)
    return bytes(data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--prepared', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--condition', choices=('A', 'B'), required=True)
    parser.add_argument('--frames', type=int, choices=(20, 600), default=600)
    args = parser.parse_args()
    if os.getuid() == 0:
        raise RuntimeError('Sigma and recording must run as the normal user')
    prepared = args.prepared.resolve()
    gate = json.loads((prepared / 'gate-result.json').read_text())
    if not gate['passed']:
        raise RuntimeError('PCM/state gate did not pass')
    manifest = json.loads((prepared / 'prepared.json').read_text())
    template = prepared / 'campaign'
    expected = manifest['prepared']['campaign']
    if any(digest(template / p) != h for p, h in expected.items()):
        raise RuntimeError('Prepared campaign inputs changed')
    env = desktop_environment()
    check_idle(env)
    state = sink_state(env)
    monitor_source = state['sink'] + '.monitor'
    if monitor_source not in [line.split()[1] for line in command(env, 'pactl', 'list', 'short', 'sources').splitlines()]:
        raise RuntimeError('Default sink monitor not found')
    if shutil.disk_usage(prepared).free < 1024**3:
        raise RuntimeError('Less than one GiB free for private measurement artifacts')
    args.output.mkdir(parents=True, exist_ok=False)
    work = args.output / 'work'
    shutil.copytree(template, work)
    spec = importlib.util.spec_from_file_location('measurement_monitor', Path(__file__).with_name('linux-monitor-abba.py'))
    monitor = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(monitor)
    monitor.subreaper()
    inputs = {str(work / p): digest(work / p) for p in expected}
    inputs.update({str(p): digest(p) for p in (Path('/usr/bin/sigma'), Path(__file__).resolve(),
                  Path(__file__).with_name('linux-monitor-abba.py'), prepared/'gate-result.json', prepared/'prepared.json')})
    inputs.update({str(p): digest(p) for p in Path('/usr/lib/sigma/include').rglob('*') if p.is_file()})
    result = dict(condition=args.condition, frames=args.frames, uid=os.getuid(), before=state, fixed_inputs=inputs)
    samples, bridges, known = [], [bridge()], {}
    child = recorder = None
    preexisting = {}
    try:
        with (args.output/'capture.raw').open('xb') as raw, (args.output/'parec.stderr').open('x') as err, (args.output/'child.log').open('x') as log:
            recorder = subprocess.Popen(['parec', '--raw', '--format=s16le', '--rate=48000', '--channels=2',
                '--channel-map=front-left,front-right', '--latency-msec=20', '--process-time-msec=10',
                '--device='+monitor_source], env=env, stdout=raw, stderr=err, start_new_session=True)
            time.sleep(0.25)
            if recorder.poll() is not None:
                raise RuntimeError('Monitor recording could not start')
            preexisting = monitor.direct_children()
            start = time.monotonic()
            child = subprocess.Popen(['/usr/bin/sigma', 'bench.fs', str(args.frames)], cwd=work, env=env,
                                     stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
            result.update(main_tid=child.pid, pid=child.pid)
            next_proc = start
            while child.poll() is None:
                now = time.monotonic()
                if now-start > 45:
                    raise TimeoutError('Benchmark exceeded 45 seconds')
                bridges.append(bridge())
                if now >= next_proc:
                    monitor.descendants(child.pid, known)
                    samples.append(monitor.observe(child.pid, False))
                    next_proc += 1
                if recorder.poll() is not None:
                    raise RuntimeError('Monitor recording exited early')
                time.sleep(0.005)
            result.update(exit=child.returncode, elapsed_seconds=time.monotonic()-start)
            bridges.append(bridge())
            time.sleep(0.5)
            if recorder.poll() is not None:
                raise RuntimeError('Monitor recording exited before its tail')
            if child.returncode:
                raise RuntimeError('Benchmark failed; inspect child.log')
    except BaseException as error:
        result['error'] = repr(error)
    finally:
        try:
            if child is not None:
                result['group_cleanup'] = monitor.cleanup_group(child)
                result['adopted_cleanup'] = monitor.cleanup_adopted(known, preexisting)
                result['group_remaining'] = monitor.group_exists(child.pid)
        except BaseException as error:
            result['cleanup_error'] = repr(error)
        stop_group(recorder)
        result['recorder_exit'] = recorder.returncode if recorder else None
        result['bridges'], result['samples'] = bridges, samples
        result['fixed_unchanged'] = all(p.is_file() and digest(p) == h for name, h in inputs.items() for p in (Path(name),))
        try:
            result['after'] = sink_state(env)
            result['sink_unchanged'] = state == result['after']
            result['sigma_after'] = subprocess.run(['pgrep','-x','sigma'],capture_output=True,text=True).stdout.split()
            result['sink_inputs_after'] = command(env, 'pactl','list','short','sink-inputs')
        except BaseException as error:
            result.update(cleanup_error=repr(error), sink_unchanged=False,
                          sigma_after=[], sink_inputs_after='state-query-failed')
    if not result.get('error') and not result.get('cleanup_error'):
        try:
            comparisons = {}
            if args.frames == 600:
                for name in ('generated.pcm','main-state.bin','sub-state.bin','main-ram.bin','sub-ram.bin'):
                    comparisons[name] = digest(work/'build'/name) == gate['comparisons'][name]['sha256']
                comparisons['audio-logical-state'] = audio_logical_state(work/'build/audio-state.bin') == audio_logical_state(prepared/'gate-observed/build/audio-state.bin')
            else:
                comparisons['probe_generated_pcm_nonempty'] = (work/'build/generated.pcm').stat().st_size > 0
            result['comparisons'] = comparisons
            raw = (work/'build/timeline.bin').read_bytes()
            values = struct.unpack('<' + str(args.frames*6) + 'q', raw)
            result['timeline_order'] = all(list(values[i:i+6]) == sorted(values[i:i+6]) for i in range(0,len(values),6))
            low = max(s['realtime_before_ns']-s['monotonic_ns'] for s in bridges)
            high = min(s['realtime_after_ns']-s['monotonic_ns'] for s in bridges)
            result.update(offset_low_ns=low, offset_high_ns=high, common_offset_exists=low<=high)
            result['passed'] = all(comparisons.values()) and result['timeline_order'] and low<=high
        except BaseException as error:
            result.update(error=repr(error), passed=False)
    result['passed'] = bool(result.get('passed') and result['fixed_unchanged'] and result['sink_unchanged']
        and not result.get('group_remaining',True) and not result['sigma_after'] and not result['sink_inputs_after']
        and result['recorder_exit'] in (0,-signal.SIGTERM) and not result.get('error') and not result.get('cleanup_error'))
    (args.output/'run-result.json').write_text(json.dumps(result, indent=2))
    print(json.dumps({k:v for k,v in result.items() if k not in ('fixed_inputs','bridges','samples')},indent=2))
    return 0 if result['passed'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
