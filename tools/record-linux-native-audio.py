#!/usr/bin/env python3
"""Private Linux monitor/accepted-PCM ABBA capture. MIT; standard library only."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import signal
import subprocess
import time


def command(*args):
    return subprocess.check_output(args, text=True).strip()


def hashes(paths):
    return {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(set(paths))}


def files_under(folder):
    return [p for p in folder.rglob('*') if p.is_file()]


def sink_state(sink):
    return dict(sink=command('pactl', 'get-default-sink'),
                volume=command('pactl', 'get-sink-volume', sink),
                mute=command('pactl', 'get-sink-mute', sink))


def idle():
    if command('pactl', 'list', 'short', 'sink-inputs'):
        raise RuntimeError('existing sink inputs; refusing capture')
    for entry in Path('/proc').iterdir():
        if entry.name.isdigit():
            try:
                if (entry / 'comm').read_text().strip().lower().startswith('sigma'):
                    raise RuntimeError('existing Sigma process; refusing capture')
            except (FileNotFoundError, PermissionError):
                pass


def stop(process):
    if process is None:
        return
    # All children are started in their own session; never signal other groups.
    for sig in (signal.SIGTERM, signal.SIGKILL):
        try:
            os.killpg(process.pid, sig)
        except ProcessLookupError:
            break
        try:
            process.wait(timeout=2)
        except subprocess.TimeoutExpired:
            continue
    process.wait()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--label', required=True)
    parser.add_argument('--frames', type=int, default=600)
    parser.add_argument('--exit-mode', choices=('queued', 'stop1'), default='queued')
    args = parser.parse_args()
    if not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]*', args.label):
        parser.error('label must be a single safe directory name')
    if not 1 <= args.frames <= 1200:
        parser.error('frames must be 1..1200 (bounded acceptance trace)')
    root = Path(__file__).resolve().parents[1]
    runtime = shutil.which('sigma')
    if not runtime:
        parser.error('sigma missing from PATH')
    parec = shutil.which('parec')
    if not parec:
        parser.error('parec missing from PATH')
    idle()
    sink = command('pactl', 'get-default-sink')
    sources = command('pactl', 'list', 'short', 'sources')
    monitor = sink + '.monitor'
    if not any(line.split()[1] == monitor for line in sources.splitlines()):
        raise RuntimeError('default sink monitor not found')
    state = sink_state(sink)
    output = root / 'build/linux-native-capture' / args.label
    output.mkdir(parents=True, exist_ok=False)
    manifest = dict(frames=args.frames, exit_mode=args.exit_mode, state=state,
                    runtime=runtime, recorder=parec, runtime_sha256=hashlib.sha256(Path(runtime).read_bytes()).hexdigest(),
                    format='s16le', rate=48000, channels=2, monitor=monitor, runs=[], completed=False,
                    limitation='parec raw has no packet timestamps or discontinuity flags; sample equality does not prove transport continuity')
    def save():
        temporary = output / 'manifest.tmp'
        temporary.write_text(json.dumps(manifest, indent=2), encoding='utf-8')
        temporary.replace(output / 'manifest.json')
    def fixed_inputs():
        paths = [Path(runtime), Path(parec), Path(__file__).resolve(), root / 'prototypes/native-audio/bench.fs',
                 root / 'prototypes/native-audio/loopback-trace.fs']
        for variant in ('forth', 'native'):
            for folder in ('src', 'roms'):
                paths.extend(files_under(root / 'build/native-audio-compare' / variant / folder))
        return hashes(paths)
    manifest['inputs'] = fixed_inputs()
    save()
    try:
        for index, variant in enumerate(('forth', 'native', 'native', 'forth'), 1):
            idle()
            target = output / f'{index}-{variant}'
            target.mkdir()
            work = target / 'work'
            for folder in ('src', 'roms'):
                shutil.copytree(root / 'build/native-audio-compare' / variant / folder, work / folder)
            (work / 'build').mkdir()
            shutil.copyfile(root / 'prototypes/native-audio/loopback-trace.fs', work / 'src/loopback-trace.fs')
            audio = work / 'src/audio.fs'
            audio.write_text('INCLUDE ./loopback-trace.fs\n' + audio.read_text(encoding='utf-8').replace('PCM-WRITE', 'LC-PCM-WRITE'), encoding='utf-8')
            drain = ('1 2000 AUDIO-HANDLE @ SND-PCM-STOP THROW 0= ABORT" PCM stop timed out"'
                     if args.exit_mode == 'stop1' else
                     'UTIME DROP 2000000 + BEGIN AUDIO-HANDLE @ PCM-QUEUED THROW 0> OVER UTIME DROP > AND WHILE 5 MS REPEAT DROP AUDIO-HANDLE @ PCM-QUEUED THROW 0<> ABORT" PCM drain timed out"')
            script = (root / 'prototypes/native-audio/bench.fs').read_text(encoding='utf-8')
            original = ': NB-CLEANUP ( -- ) AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;'
            if script.count(original) != 1:
                raise RuntimeError('benchmark cleanup changed')
            script = script.replace(original, ': NB-CLEANUP ( -- ) LC-DUMP AUDIO-HANDLE @ IF ' + drain +
                                    ' ." LC-END-STATE queued=" AUDIO-HANDLE @ PCM-QUEUED THROW . '
                                    '." underruns=" AUDIO-HANDLE @ PCM-UNDERRUNS THROW . CR '
                                    'THEN AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;')
            measurement_start = 'PLAYER-WINDOW-OPEN AUDIO-OPEN PLAYER-REBASE UTIME DROP NB-START !'
            if script.count(measurement_start) != 1:
                raise RuntimeError('benchmark measurement start changed')
            script = script.replace(measurement_start,
                                    'PLAYER-WINDOW-OPEN AUDIO-OPEN PLAYER-REBASE '
                                    '." LC-START-STATE queued=" AUDIO-HANDLE @ PCM-QUEUED THROW . '
                                    '." underruns=" AUDIO-HANDLE @ PCM-UNDERRUNS THROW . CR UTIME DROP NB-START !')
            (work / 'record.fs').write_text(script, encoding='utf-8')
            recorder = child = None
            def run_inputs():
                return hashes([work / 'record.fs'] + files_under(work / 'src') + files_under(work / 'roms'))
            record = dict(index=index, variant=variant, completed=False, inputs=run_inputs())
            manifest['runs'].append(record)
            save()
            try:
                if fixed_inputs() != manifest['inputs']:
                    raise RuntimeError('fixed campaign inputs changed before run')
                with (target / 'capture.raw').open('wb') as raw, (target / 'parec.err').open('wb') as err, (target / 'child.log').open('wb') as log:
                    recorder = subprocess.Popen([parec, '--raw', '--format=s16le', '--rate=48000', '--channels=2', '--channel-map=front-left,front-right', '--latency-msec=20', '--process-time-msec=10', '--device=' + monitor], stdout=raw, stderr=err, start_new_session=True)
                    time.sleep(0.25)
                    if recorder.poll() is not None:
                        raise RuntimeError('parec exited before child launch')
                    record['recorder_alive_before_child'] = True
                    child = subprocess.Popen([runtime, 'record.fs', str(args.frames)], cwd=work, stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
                    record['child_exit'] = child.wait(timeout=args.frames / 60 + 30)
                    time.sleep(0.5)
                    if recorder.poll() is not None:
                        raise RuntimeError('parec exited during capture')
                    record['recorder_alive_after_tail'] = True
            except BaseException as error:
                record['error'] = type(error).__name__ + ': ' + str(error)
                raise
            finally:
                stop(child)
                stop(recorder)
                record['recorder_exit'] = recorder.returncode if recorder else None
                raw_path = target / 'capture.raw'
                record['capture_bytes'] = raw_path.stat().st_size if raw_path.exists() else 0
                accepted = work / 'build/accepted.pcm'
                if accepted.exists():
                    shutil.copyfile(accepted, target / 'accepted.pcm')
                record['accepted_exists'] = accepted.exists()
                record['inputs_unchanged'] = run_inputs() == record['inputs']
                record['fixed_inputs_unchanged'] = fixed_inputs() == manifest['inputs']
                record['completed'] = (not record.get('error') and record.get('child_exit') == 0
                                       and record.get('recorder_alive_after_tail') is True
                                       and record['recorder_exit'] in (0, -signal.SIGTERM)
                                       and record['accepted_exists'] and record['capture_bytes'] > 0
                                       and record['inputs_unchanged'] and record['fixed_inputs_unchanged'])
                save()
            if not record['completed']:
                raise RuntimeError('capture run failed; inspect manifest and logs')
    except BaseException as error:
        manifest['error'] = type(error).__name__ + ': ' + str(error)
        raise
    finally:
        try:
            manifest['state_after'] = sink_state(sink)
            manifest['state_unchanged'] = state == manifest['state_after']
        except Exception as error:
            manifest['state_error'] = str(error)
            manifest['state_unchanged'] = False
        manifest['completed'] = (not manifest.get('error') and manifest['state_unchanged']
                                 and len(manifest['runs']) == 4 and all(r['completed'] for r in manifest['runs']))
        save()
    if not manifest['completed']:
        raise RuntimeError('campaign failed final state/completion checks')
    print(output)


if __name__ == '__main__':
    main()
