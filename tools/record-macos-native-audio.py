"""Record only a launched Sigma process through the private CoreAudio tap. MIT."""
import argparse
from contextlib import contextmanager
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import signal
import subprocess
import time


def digest(paths):
    return {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in sorted(set(paths))}


def files(path):
    return [p for p in path.rglob('*') if p.is_file()]


def state():
    def read(*args):
        return subprocess.check_output(args, text=True).strip()
    return {'volume': read('osascript', '-e', 'get volume settings'),
            'devices': read('system_profiler', 'SPAudioDataType')}


@contextmanager
def recording_lock(root):
    # Only serialize our recorder in this workspace. The tap selects its own
    # child PID, so unrelated Sigma applications need not be closed.
    import fcntl
    path = root / 'build/macos-native-capture.lock'
    path.parent.mkdir(parents=True, exist_ok=True)
    with path.open('a+') as lock:
        try:
            fcntl.flock(lock.fileno(), fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise RuntimeError('another capture is running in this workspace') from None
        try:
            lock.seek(0)
            lock.truncate()
            lock.write(str(os.getpid()) + '\n')
            lock.flush()
            yield
        finally:
            fcntl.flock(lock.fileno(), fcntl.LOCK_UN)


def stop(process):
    if process is None or process.poll() is not None:
        return
    for sig in (signal.SIGTERM, signal.SIGKILL):
        try:
            os.killpg(process.pid, sig)
        except ProcessLookupError:
            break
        try:
            process.wait(timeout=3)
            return
        except subprocess.TimeoutExpired:
            continue
    process.wait()


def await_ready(process, predicate, seconds):
    deadline = time.monotonic() + seconds
    while not predicate():
        if process.poll() is not None:
            raise RuntimeError('process exited before readiness; inspect logs')
        if time.monotonic() >= deadline:
            raise RuntimeError('readiness timed out; inspect logs and Mac permission prompt')
        time.sleep(0.02)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--label', required=True)
    parser.add_argument('--frames', type=int, default=600)
    parser.add_argument('--exit-mode', choices=('queued', 'stop1'), default='stop1')
    args = parser.parse_args()
    if not re.fullmatch(r'[A-Za-z0-9][A-Za-z0-9._-]*', args.label):
        parser.error('label must be a single safe directory name')
    if not 1 <= args.frames <= 600:
        parser.error('frames must be 1..600 (bounded acceptance trace)')
    root = Path(__file__).resolve().parents[1]
    runtime_name = shutil.which('sigma')
    helper = root / 'build/macos-audio-tap'
    if not runtime_name or not helper.is_file():
        parser.error('PATH Sigma and compiled build/macos-audio-tap are required')
    runtime = Path(runtime_name)
    with recording_lock(root):
        record(root, args, runtime, helper)


def record(root, args, runtime, helper):
    out = root / 'build/macos-native-capture' / args.label
    out.mkdir(parents=True, exist_ok=False)
    manifest = {'frames': args.frames, 'exit_mode': args.exit_mode, 'runtime': str(runtime),
                'version': subprocess.check_output([str(runtime), '--version'], text=True).strip(),
                'helper': str(helper), 'state_before': state(), 'runs': [], 'completed': False,
                'limit': 'Selected Sigma process stereo mixdown; microphone excluded. Digital tap is not acoustic output or DAC timing.'}

    def save():
        path = out / 'manifest.tmp'
        path.write_text(json.dumps(manifest, indent=2), encoding='utf-8')
        path.replace(out / 'manifest.json')

    def fixed_inputs():
        inputs = [runtime, helper, Path(__file__).resolve(), root / 'tools/macos-audio-tap.swift',
                  root / 'tools/macos-audio-tap-Info.plist', root / 'prototypes/native-audio/bench.fs',
                  root / 'prototypes/native-audio/loopback-trace.fs']
        for variant in ('forth', 'native'):
            for folder in ('src', 'roms'):
                inputs += files(root / 'build/native-audio-compare' / variant / folder)
        return digest(inputs)

    manifest['inputs'] = fixed_inputs()
    save()
    try:
        for index, variant in enumerate(('forth', 'native', 'native', 'forth'), 1):
            if fixed_inputs() != manifest['inputs']:
                raise RuntimeError('fixed inputs changed before capture')
            target = out / f'{index}-{variant}'
            target.mkdir()
            work = target / 'work'
            for folder in ('src', 'roms'):
                shutil.copytree(root / 'build/native-audio-compare' / variant / folder, work / folder)
            (work / 'build').mkdir()
            shutil.copyfile(root / 'prototypes/native-audio/loopback-trace.fs', work / 'src/loopback-trace.fs')
            audio = work / 'src/audio.fs'
            audio.write_text('INCLUDE ./loopback-trace.fs\n' + audio.read_text(encoding='utf-8').replace('PCM-WRITE', 'LC-PCM-WRITE'), encoding='utf-8')
            script = (root / 'prototypes/native-audio/bench.fs').read_text(encoding='utf-8')
            cleanup = ': NB-CLEANUP ( -- ) AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;'
            start = 'PLAYER-WINDOW-OPEN AUDIO-OPEN PLAYER-REBASE UTIME DROP NB-START !'
            if script.count(cleanup) != 1 or script.count(start) != 1:
                raise RuntimeError('benchmark template changed')
            handshake = '''
: MT-WAIT { | fid deadline -- }
 S" build/sigma-ready" W/O CREATE-FILE THROW TO fid fid CLOSE-FILE THROW
 UTIME DROP 30000000 + TO deadline
 BEGIN S" build/tap-ready" FILE-STATUS NIP 0<> WHILE
  UTIME DROP deadline > ABORT" tap preparation timed out" 5 MS
 REPEAT ;
'''
            script = script.replace('VARIABLE NB-LIMIT', handshake + '\nVARIABLE NB-LIMIT', 1)
            script = script.replace(start, 'PLAYER-WINDOW-OPEN AUDIO-OPEN MT-WAIT PLAYER-REBASE '
                                    '." LC-START-STATE queued=" AUDIO-HANDLE @ PCM-QUEUED THROW . '
                                    '." underruns=" AUDIO-HANDLE @ PCM-UNDERRUNS THROW . CR UTIME DROP NB-START !')
            drain = ('1 2000 AUDIO-HANDLE @ SND-PCM-STOP THROW 0= ABORT" PCM stop timed out"'
                     if args.exit_mode == 'stop1' else
                     'UTIME DROP 2000000 + BEGIN AUDIO-HANDLE @ PCM-QUEUED THROW 0> OVER UTIME DROP > AND WHILE 5 MS REPEAT DROP AUDIO-HANDLE @ PCM-QUEUED THROW 0<> ABORT" PCM drain timed out"')
            script = script.replace(cleanup, ': NB-CLEANUP ( -- ) LC-DUMP AUDIO-HANDLE @ IF ' + drain +
                                    ' ." LC-END-STATE queued=" AUDIO-HANDLE @ PCM-QUEUED THROW . '
                                    '." underruns=" AUDIO-HANDLE @ PCM-UNDERRUNS THROW . CR '
                                    'THEN AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;')
            (work / 'record.fs').write_text(script, encoding='utf-8')

            def run_inputs():
                return digest([work / 'record.fs'] + files(work / 'src') + files(work / 'roms'))

            record = {'index': index, 'variant': variant, 'completed': False, 'inputs': run_inputs()}
            manifest['runs'].append(record)
            save()
            child = recorder = None
            try:
                with (target / 'child.log').open('wb') as log, (target / 'recorder.log').open('wb') as rec_log:
                    child = subprocess.Popen([str(runtime), 'record.fs', str(args.frames)], cwd=work,
                                             stdout=log, stderr=subprocess.STDOUT, start_new_session=True)
                    record['child_pid'] = child.pid
                    await_ready(child, lambda: (work / 'build/sigma-ready').is_file(), 30)
                    recorder = subprocess.Popen([str(helper), '--pid', str(child.pid), '--seconds',
                                                 str(args.frames / 60 + 15), '--output', str(target / 'capture')],
                                                stdout=rec_log, stderr=subprocess.STDOUT, start_new_session=True)
                    record['recorder_pid'] = recorder.pid
                    await_ready(recorder, lambda: b'CAPTURE-STARTED' in (target / 'recorder.log').read_bytes(), 30)
                    (work / 'build/tap-ready').write_bytes(b'')
                    record['child_exit'] = child.wait(timeout=args.frames / 60 + 30)
                    time.sleep(0.5)
                    record['recorder_alive_after_tail'] = recorder.poll() is None
                    stop(recorder)
            except BaseException as error:
                record['error'] = type(error).__name__ + ': ' + str(error)
                raise
            finally:
                stop(child)
                stop(recorder)
                record['recorder_exit'] = recorder.returncode if recorder else None
                accepted = work / 'build/accepted.pcm'
                record['accepted_exists'] = accepted.is_file()
                if accepted.is_file():
                    shutil.copyfile(accepted, target / 'accepted.pcm')
                record['inputs_unchanged'] = run_inputs() == record['inputs']
                record['fixed_inputs_unchanged'] = fixed_inputs() == manifest['inputs']
                record['completed'] = (not record.get('error') and record.get('child_exit') == 0
                                       and record['recorder_exit'] == 0 and record['accepted_exists']
                                       and record.get('recorder_alive_after_tail') is True
                                       and record['inputs_unchanged'] and record['fixed_inputs_unchanged'])
                save()
            if not record['completed']:
                raise RuntimeError('capture run failed; inspect manifest and logs')
    except BaseException as error:
        manifest['error'] = type(error).__name__ + ': ' + str(error)
        raise
    finally:
        try:
            manifest['state_after'] = state()
            manifest['state_unchanged'] = manifest['state_before'] == manifest['state_after']
        except Exception as error:
            manifest['state_error'] = str(error)
            manifest['state_unchanged'] = False
        manifest['completed'] = (not manifest.get('error') and manifest['state_unchanged']
                                 and len(manifest['runs']) == 4 and all(r['completed'] for r in manifest['runs']))
        save()
    if not manifest['completed']:
        raise RuntimeError('campaign failed final checks')
    print(out)


if __name__ == '__main__':
    main()
