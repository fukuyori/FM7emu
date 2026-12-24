#!/usr/bin/env python3
"""Audit a saved render-candidate capture ABBA using existing PCM comparison. MIT."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import struct
import numpy as np


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def analyze(directory, rom_reference=None):
    manifest = json.loads((directory / 'manifest.json').read_text())
    assert manifest['completed'] and manifest['frames'] == 600 and not manifest['perf']
    assert [row['variant'] for row in manifest['runs']] == ['baseline', 'candidate', 'candidate', 'baseline']
    spec = importlib.util.spec_from_file_location('existing_pcm_comparison',
                                                Path(__file__).with_name('analyze-linux-native-audio.py'))
    pcm = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(pcm)
    sink, generated, states = None, None, None
    summaries = []
    for row in manifest['runs']:
        run = directory / row['label']
        meta = json.loads((run / 'run-result.json').read_text())
        assert meta['passed'] and meta['exit'] == 0 and meta['uid'] != 0
        assert all(meta['comparisons'].values()) and meta['fixed_unchanged'] and meta['sink_unchanged']
        assert meta['before'] == meta['after'] and not meta['sigma_after'] and not meta['sink_inputs_after']
        assert not meta['group_remaining'] and not meta.get('cleanup_error') and not meta.get('error')
        assert meta['timeline_order'] and meta['common_offset_exists']
        assert sink is None or sink == meta['before']
        sink = meta['before']
        for filename, expected in meta['fixed_inputs'].items():
            if '/work/' in filename:
                relative = filename.split('/work/', 1)[1]
                source = run / 'work' / relative
                if not source.is_file() and relative.startswith('roms/') and rom_reference is not None:
                    source = rom_reference / relative[len('roms/'):]
                assert digest(source) == expected
        work = run / 'work/build'
        source_hash = digest(work / 'generated.pcm')
        assert generated is None or source_hash == generated
        generated = source_hash
        current = {}
        for name in ('audio-state.bin', 'main-state.bin', 'sub-state.bin', 'main-ram.bin', 'sub-ram.bin'):
            data = bytearray((work / name).read_bytes())
            if name == 'audio-state.bin':
                assert len(data) == 35784 and struct.unpack_from('<q', data, 35752)[0] == 0
                data[27288:35480] = bytes(8192)
            current[name] = hashlib.sha256(data).hexdigest()
        assert states is None or states == current
        states = current
        expected = np.fromfile(work / 'accepted.pcm', dtype='<i2')
        raw_path = run / 'capture.raw'
        assert raw_path.stat().st_size % 4 == 0
        captured = np.fromfile(raw_path, dtype='<i2').reshape(-1, 2)
        channels = [pcm.channel_result(expected, captured[:, channel]) for channel in (0, 1)]
        text = (run / 'child.log').read_text()
        result_line = next(line for line in text.splitlines() if line.startswith('RESULT '))
        counters = {key: int(value) for key, value in re.findall(r'([\w-]+)=\s*(-?\d+)', result_line)}
        assert counters['frames'] == 600
        block = re.findall(r'PCM-WRITES-BEGIN\s*\n(.*?)PCM-WRITES-END frames=\s*(\d+)', text, re.S)
        assert len(block) == 1
        body, total = block[0]
        lines = body.strip().splitlines()
        assert lines[0] == 'start_us,end_us,requested,accepted,ior,queued,underruns,pcm_frame,handle'
        offset = 0
        for line in lines[1:]:
            start, end, requested, accepted, ior, queued, underruns, frame, handle = map(int, line.split(','))
            assert start <= end and ior == 0 and 0 <= accepted <= requested and frame == offset
            offset += accepted
        assert offset == int(total) == len(expected)
        summaries.append(dict(run=row['label'], counters=counters, accepted_frames=len(expected),
                              trace_writes=len(lines)-1, channels=channels,
                              exact_both=all(channel['exact'] for channel in channels),
                              generated_sha256=source_hash, captured_sha256=digest(raw_path)))
    return dict(audit_passed=True, runs=summaries, generated_sha256=generated, states=states,
                limits='Four captures of one workload. Raw monitor recording has no packet timestamps; mismatch-frame counts are not lost-sample counts and do not locate the exact device-empty time.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--roms', type=Path,
                        help='local reference ROM folder for hash verification when ROMs were omitted from the archive')
    args = parser.parse_args()
    result = analyze(args.directory, args.roms)
    with args.output.open('x') as output:
        output.write(json.dumps(result, indent=2))
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    main()
