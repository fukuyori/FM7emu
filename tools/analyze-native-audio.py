"""Describe waveform differences without inventing an acceptance tolerance. MIT."""
from array import array
from pathlib import Path
import json
import math
import sys
import wave

root = Path(__file__).resolve().parents[1]
base = root / 'build' / 'native-audio-compare'
summary = {}
for variant in ('forth', 'native'):
    with wave.open(str(base / variant / 'build' / 'fm-card-check.wav'), 'rb') as wav:
        assert (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) == (1, 2, 48000)
        count = wav.getnframes()
        assert count == 192000
        samples = array('h', wav.readframes(count))
        if sys.byteorder != 'little':
            samples.byteswap()
    summary[variant] = {'frames': count, 'segments': {}}
    for name, begin, end in (('card_fm_notes_with_gaps', 0, 90000),
                             ('card_ssg_notes', 90000, 144000), ('combined', 144000, 192000)):
        data = samples[begin:end]
        summary[variant]['segments'][name] = {
            'min': min(data), 'max': max(data),
            'mean': sum(data) / len(data),
            'rms': math.sqrt(sum(x*x for x in data) / len(data)),
            'clipped': sum(x in (-32768, 32767) for x in data),
            'nonzero': sum(x != 0 for x in data),
        }
(base / 'waveform.json').write_text(json.dumps(summary, indent=2), encoding='utf-8')
print(json.dumps(summary, indent=2))
