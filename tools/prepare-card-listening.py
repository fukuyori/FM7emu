"""Prepare ROM-free card on/off listening samples with the PATH Sigma. MIT."""
from array import array
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import wave

root = Path(__file__).resolve().parents[1]
out = root / 'build' / 'card-listening-3039'
out.mkdir(exist_ok=False)
runtime = shutil.which('sigma')
if not runtime:
    raise SystemExit('sigma was not found on PATH')
helper = (root / 'tools/fm-sound-check.fs').read_text(encoding='utf-8')
end = 'FC-SEQUENCE FC-WRITE-WAV BYE'
assert helper.count(end) == 1, 'sound-check entry changed'
# Separate power-on sections model the existing startup --fm/--no-fm choices.
# This does not introduce or claim support for changing the card while running.
sequence = r'''
: FS-SECTION { card base -- }
 card FM-CARD-PRESENT ! FM7-POWER ['] FC-CAPTURE IS SYNTH-SINK
 0 FC-PATCH 617 0 FC-NOTE
 base IF 200 0 FC-PSG! 0 1 FC-PSG! $3E 7 FC-PSG! 15 8 FC-PSG! THEN
 2000000 FC-TIME ;
0 FC-BYTES !
TRUE FALSE FS-SECTION
FALSE FALSE FS-SECTION
FALSE TRUE FS-SECTION
TRUE TRUE FS-SECTION
FC-WRITE-WAV
[DEFINED] NC-CLOSE [IF] NC-CLOSE [THEN]
BYE
'''
manifest = {'runtime': runtime, 'runtime_sha256': hashlib.sha256(Path(runtime).read_bytes()).hexdigest(),
            'sections': ['card on: FM', 'card off: silence', 'card off: base PSG', 'card on: FM and base PSG'],
            'variants': {}}
for variant in ('forth', 'native'):
    work = out / variant
    shutil.copytree(root / 'src', work / 'src')
    (work / 'build').mkdir()
    if variant == 'native':
        for name in ('fm-card.fs', 'synth.fs'):
            shutil.copyfile(root / 'prototypes/native-audio' / name, work / 'src' / name)
    (work / 'switch.fs').write_text(helper.replace(end, sequence), encoding='utf-8')
    run = subprocess.run([runtime, 'switch.fs'], cwd=work, capture_output=True, timeout=60)
    (work / 'run.log').write_bytes(run.stdout + run.stderr)
    if run.returncode:
        raise RuntimeError(f'{variant}: exit {run.returncode}; see {work / "run.log"}')
    wav = work / 'build/fm-card-check.wav'
    with wave.open(str(wav), 'rb') as stream:
        assert (stream.getnchannels(), stream.getsampwidth(), stream.getframerate(), stream.getnframes()) == (1, 2, 48000, 192000)
        data = array('h', stream.readframes(192000))
        if sys.byteorder != 'little':
            data.byteswap()
    sections = [data[i:i+48000] for i in range(0, 192000, 48000)]
    assert all(x == 0 for x in sections[1]), f'{variant}: disabled card is audible'
    assert all(any(x != 0 for x in sections[i]) for i in (0, 2, 3)), f'{variant}: missing section'
    assert not any(x in (-32768, 32767) for x in data), f'{variant}: clipping'
    shutil.copyfile(wav, out / f'{variant}-card-switch.wav')
    manifest['variants'][variant] = {
        'frames': len(data), 'disabled_card_nonzero': 0, 'clipped': 0,
        'wav_sha256': hashlib.sha256(wav.read_bytes()).hexdigest(),
        'source_sha256': {p.relative_to(work).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
                          for p in sorted((work / 'src').rglob('*.fs'))},
    }
(out / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
print(out)
