"""Record matched Forth/native live output with WASAPI packet and PCM traces. MIT."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import subprocess
import time

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--frames', type=int, default=240)
parser.add_argument('--label', required=True)
parser.add_argument('--exit-mode', choices=('wait100', 'queued', 'stop1'), default='wait100',
                    help='wait100: legacy queue drain plus 100ms; queued/stop1: drain then close and exit without extra wait')
args = parser.parse_args()
if not 1 <= args.frames <= 1200:
    parser.error('frames must be 1..1200 (bounded PCM trace)')
root = Path(__file__).resolve().parents[1]
runtime = Path(shutil.which('sigma') or parser.error('sigma was not found on PATH'))
capture = root / 'build/audio-loopback/bin/LoopbackCapture.dll'
if not capture.exists():
    parser.error('build tools/audio-loopback/LoopbackCapture.csproj first')
output = root / 'build/loopback-capture' / args.label
output.mkdir(parents=True, exist_ok=False)
prepared = root / 'build/native-audio-compare'
for variant in ('forth', 'native'):
    work = output / ('work-' + variant)
    for folder in ('src', 'roms'):
        shutil.copytree(prepared / variant / folder, work / folder)
    (work / 'build').mkdir()
    shutil.copyfile(root / 'prototypes/native-audio/loopback-trace.fs', work / 'src/loopback-trace.fs')
    audio = work / 'src/audio.fs'
    audio.write_text('INCLUDE ./loopback-trace.fs\n' + audio.read_text(encoding='utf-8').replace('PCM-WRITE', 'LC-PCM-WRITE'), encoding='utf-8')
    script = (root / 'prototypes/native-audio/bench.fs').read_text(encoding='utf-8')
    if args.exit_mode == 'wait100':
        # Preserve the previous campaign's explicit tail wait.
        script = script.replace(': NB-CLEANUP ( -- ) AUDIO-CLOSE',
                            ': LC-DRAIN ( -- ) AUDIO-HANDLE @ IF UTIME DROP 2000000 + BEGIN AUDIO-HANDLE @ PCM-QUEUED THROW 0> OVER UTIME DROP > AND WHILE 5 MS REPEAT DROP 100 MS THEN ;\n: NB-CLEANUP ( -- ) LC-DRAIN AUDIO-CLOSE')
        script = script.replace('NB-MAIN\nBYE',
                            ': LC-MAIN ( -- ) [\'] NB-MAIN CATCH >R [\'] LC-DUMP CATCH R> DUP IF NIP ELSE DROP THEN THROW ;\nLC-MAIN\nBYE')
    else:
        if args.exit_mode == 'stop1':
            drain = '1 2000 AUDIO-HANDLE @ SND-PCM-STOP THROW 0= ABORT" PCM stop timed out"'
        else:
            drain = ('UTIME DROP 2000000 + BEGIN AUDIO-HANDLE @ PCM-QUEUED THROW 0> '
                     'OVER UTIME DROP > AND WHILE 5 MS REPEAT DROP '
                     'AUDIO-HANDLE @ PCM-QUEUED THROW 0<> ABORT" PCM drain timed out"')
        cleanup = (': NB-CLEANUP ( -- ) LC-DUMP '
                   '." LC-DRAIN-BEGIN us=" UTIME DROP . CR '
                   'AUDIO-HANDLE @ IF ' + drain + ' THEN '
                   'AUDIO-HANDLE @ IF ." LC-END-STATE queued=" AUDIO-HANDLE @ PCM-QUEUED THROW . '
                   '." underruns=" AUDIO-HANDLE @ PCM-UNDERRUNS THROW . CR THEN '
                   '." LC-CLOSE-BEGIN us=" UTIME DROP . CR '
                   'AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;')
        original = ': NB-CLEANUP ( -- ) AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;'
        assert script.count(original) == 1, 'benchmark cleanup changed'
        # Dump before drain/close: no file or trace output delays normal exit.
        script = script.replace(original, cleanup)
    (work / 'record.fs').write_text(script, encoding='utf-8')
def fixed():
    files = [runtime, capture, Path(__file__).resolve()]
    files += list(capture.parent.glob('NAudio*.dll'))
    for variant in ('forth', 'native'):
        work = output / ('work-' + variant)
        files += [p for folder in ('src', 'roms') for p in (work / folder).rglob('*') if p.is_file()]
        files += [work / 'record.fs']
    return {str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in files}
baseline = fixed()
manifest = {'runtime': str(runtime), 'frames': args.frames, 'exit_mode': args.exit_mode, 'inputs': baseline, 'runs': [],
            'note': 'Additional recording and acceptance tracing overhead; not the uninstrumented performance benchmark.'}
(output / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
for index, variant in enumerate(('forth', 'native', 'native', 'forth'), 1):
    assert fixed() == baseline, 'fixed inputs changed'
    target = output / f'{index}-{variant}'
    work = output / ('work-' + variant)
    print('BEGIN', index, variant, flush=True)
    run = subprocess.run(['dotnet', str(capture), str(target), str(args.frames / 60 + 15), '--',
                          str(runtime), 'record.fs', str(args.frames)], cwd=work,
                         capture_output=True, timeout=args.frames / 60 + 25)
    (target / 'recorder.log').write_bytes(run.stdout)
    (target / 'recorder.err').write_bytes(run.stderr)
    accepted = work / 'build/accepted.pcm'
    if accepted.exists():
        shutil.copyfile(accepted, target / 'accepted.pcm')
    record = json.loads((target / 'capture.json').read_text(encoding='utf-8'))
    record.update(index=index, variant=variant, recorder_exit=run.returncode, inputs_unchanged=fixed() == baseline)
    manifest['runs'].append(record)
    (output / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    print('END', index, variant, 'packets', record['packet_count'], 'missing', record['missing_frames'],
          'child_exit', record['child_exit'], flush=True)
    if run.returncode or record['child_exit'] or not record['inputs_unchanged']:
        raise RuntimeError('capture/test failed; inspect private logs')
print(output, flush=True)
