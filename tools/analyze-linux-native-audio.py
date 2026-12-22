#!/usr/bin/env python3
"""Compare Linux stereo monitor samples with accepted mono S16LE PCM. MIT."""
import argparse
import json
from pathlib import Path
import re
import numpy as np


def channel_result(expected, captured):
    if expected.size < 128 or not np.any(expected):
        return dict(exact=False, error='acceptance trace too short or all zero')
    # Use a non-silent early anchor. Require unique occurrence to avoid choosing
    # a repeated musical phrase as the recording origin.
    positions = np.flatnonzero(expected)
    anchor = max(0, int(positions[0]) - 8)
    needle = expected[anchor:anchor + 128].tobytes()
    haystack = captured.tobytes()
    hits, at = [], haystack.find(needle)
    while at >= 0:
        if at % 2 == 0:
            hits.append(at // 2 - anchor)
        at = haystack.find(needle, at + 1)
    if len(hits) != 1:
        return dict(exact=False, error='alignment anchor absent or ambiguous', anchor_hits=len(hits))
    offset = hits[0]
    if offset < 0:
        return dict(exact=False, error='accepted prefix missing', offset_frames=offset)
    observed = captured[offset:offset + len(expected)]
    count = len(observed)
    mismatch = np.flatnonzero(observed != expected[:count])
    zeros = np.flatnonzero((observed == 0) & (expected[:count] != 0))
    return dict(exact=count == len(expected) and len(mismatch) == 0,
                offset_frames=offset, compared_frames=count, missing_tail_frames=len(expected) - count,
                mismatch_frames=int(len(mismatch)), first_mismatch=int(mismatch[0]) if len(mismatch) else None,
                unexpected_zero_frames=int(len(zeros)),
                first_unexpected_zero=int(zeros[0]) if len(zeros) else None)


def trace_result(text, accepted_frames):
    blocks = re.findall(r'PCM-WRITES-BEGIN\s*\n(.*?)PCM-WRITES-END frames=\s*(\d+)', text, re.S)
    if len(blocks) != 1:
        return dict(valid=False, error='missing or duplicate PCM-WRITES block')
    body, trailer = blocks[0]
    lines = body.strip().splitlines()
    header = 'start_us,end_us,requested,accepted,ior,queued,underruns,pcm_frame,handle'
    if not lines or lines[0].strip() != header:
        return dict(valid=False, error='unexpected PCM-WRITES header')
    try:
        rows = [[int(n.strip()) for n in line.split(',')] for line in lines[1:]]
    except ValueError:
        return dict(valid=False, error='invalid PCM-WRITES row')
    offset, errors = 0, []
    for index, row in enumerate(rows):
        if len(row) != 9:
            errors.append(f'row {index}: expected 9 fields')
            continue
        start, end, requested, accepted, ior, queued, underruns, frame, handle = row
        if ior != 0 or not 0 <= accepted <= requested or frame != offset:
            errors.append(f'row {index}: ior/count/offset invalid')
        offset += accepted
    if not rows or offset != accepted_frames or int(trailer) != accepted_frames:
        errors.append('accepted frame total mismatch')
    counters = {}
    for key, pattern in (
            ('start', r'LC-START-STATE queued=\s*(\d+)\s+underruns=\s*(\d+)'),
            ('end', r'LC-END-STATE queued=\s*(\d+)\s+underruns=\s*(\d+)')):
        matches = re.findall(pattern, text)
        if len(matches) != 1:
            errors.append(f'missing or duplicate {key} counters')
        else:
            counters[key] = dict(queued=int(matches[0][0]), underruns=int(matches[0][1]))
    measured = re.findall(r'RESULT frames=\s*(\d+)\s+elapsed-us=\s*(\d+)\s+emitted=\s*(\d+)\s+gaps=\s*(\d+)\s+lost=\s*(\d+)\s+underruns=\s*(\d+)', text)
    if len(measured) != 1:
        errors.append('missing or duplicate RESULT counters')
    else:
        counters['measurement_end'] = dict(zip(('frames', 'elapsed_us', 'emitted', 'gaps', 'lost', 'underruns'), map(int, measured[0])))
    if counters.get('end', {}).get('queued') != 0:
        errors.append('post-drain queued is not zero')
    return dict(valid=not errors, errors=errors, writes=len(rows), accepted_frames=offset, counters=counters)


def analyze(folder):
    raw = (folder / 'capture.raw').read_bytes()
    accepted = (folder / 'accepted.pcm').read_bytes()
    if len(raw) % 4 or len(accepted) % 2:
        raise ValueError('partial PCM frame')
    expected = np.frombuffer(accepted, dtype='<i2')
    captured = np.frombuffer(raw, dtype='<i2').reshape(-1, 2)
    results = [channel_result(expected, captured[:, ch]) for ch in range(2)]
    trace = trace_result((folder / 'child.log').read_text(encoding='utf-8', errors='replace'), len(expected))
    aligned = all(ch['exact'] for ch in results)
    same_offset = aligned and results[0]['offset_frames'] == results[1]['offset_frames']
    return dict(run=folder.name, accepted_frames=len(expected), capture_frames=len(captured),
                channels=results, trace=trace, stereo_offsets_equal=same_offset,
                exact=bool(aligned and same_offset and trace['valid']))


def self_test():
    expected = np.random.default_rng(103).integers(-20000, 20000, 2000, dtype=np.int16)
    captured = np.concatenate((np.zeros(350, dtype=np.int16), expected, np.zeros(500, dtype=np.int16)))
    assert channel_result(expected, captured)['exact']
    assert not channel_result(expected, captured[:1800])['exact']
    replaced = captured.copy()
    replaced[1000:1005] = 0
    assert channel_result(expected, replaced)['unexpected_zero_frames'] == 5
    inserted = np.concatenate((captured[:1000], np.zeros(7, dtype=np.int16), captured[1000:]))
    assert not channel_result(expected, inserted)['exact']
    print('PCM synthetic exact/tail truncation/zero replacement/zero insertion controls passed')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path, nargs='?', help='campaign directory containing manifest.json')
    parser.add_argument('--self-test', action='store_true', help='run deterministic synthetic PCM controls')
    args = parser.parse_args()
    if args.self_test:
        self_test()
        return 0
    if args.folder is None:
        parser.error('folder is required unless --self-test is used')
    manifest = json.loads((args.folder / 'manifest.json').read_text(encoding='utf-8'))
    results = []
    for run in manifest['runs']:
        folder = args.folder / f"{run['index']}-{run['variant']}"
        try:
            result = analyze(folder)
            measured_frames = result['trace'].get('counters', {}).get('measurement_end', {}).get('frames')
            if measured_frames != manifest.get('frames'):
                result['exact'] = False
                result['measurement_frame_count_error'] = True
            results.append(result)
        except (OSError, ValueError) as error:
            results.append(dict(run=folder.name, exact=False, error=str(error)))
    order = [(r.get('index'), r.get('variant')) for r in manifest['runs']]
    state_equal = (manifest.get('state_after') == manifest.get('state') and bool(manifest.get('state'))
                   and manifest.get('state_unchanged') is True)
    complete = (manifest.get('completed') is True and not manifest.get('error')
                and order == [(1, 'forth'), (2, 'native'), (3, 'native'), (4, 'forth')]
                and all(r.get('completed') is True and r.get('child_exit') == 0
                        and r.get('recorder_exit') in (0, -15)
                        and all(r.get(key) is True for key in ('accepted_exists', 'inputs_unchanged', 'fixed_inputs_unchanged', 'recorder_alive_before_child', 'recorder_alive_after_tail'))
                        for r in manifest['runs']))
    passed = bool(complete and state_equal and all(r['exact'] for r in results))
    print(json.dumps(dict(exact=passed, campaign_completed=complete, state_unchanged=state_equal,
                         runs=results, limitation='Raw monitor PCM has no packet timestamps or discontinuity flags. Silence cannot establish transport continuity; unexpected zeros indicate sample mismatch, not its cause.'), indent=2))
    return 0 if passed else 1


if __name__ == '__main__':
    raise SystemExit(main())
