"""Compare queue-based zero padding against saved Linux monitor audio. MIT."""
import argparse
import json
from pathlib import Path
import runpy

import numpy as np


read_trace = runpy.run_path(str(Path(__file__).with_name(
    'analyze-perf-sched-campaign.py')))['read_trace']
channel_result = runpy.run_path(str(Path(__file__).with_name(
    'analyze-linux-native-audio.py')))['channel_result']


def compare(folder):
    _, writes, count, counters = read_trace((folder / 'child.log').read_text())
    source = (folder / 'work/build/accepted.pcm').read_bytes()
    captured = np.frombuffer((folder / 'capture.raw').read_bytes(), '<i2').reshape(-1, 2)
    if len(source) != count * 2 or counters['lost'] or writes[0][6]:
        raise ValueError('Incomplete trace or initial underrun')
    events = []
    for prev, cur in zip(writes, writes[1:]):
        if cur[6] == prev[6]:
            continue
        consumed = prev[5] + prev[3] - cur[5]
        if cur[6] != prev[6] + 1 or consumed <= 0 or cur[5] != 0:
            raise ValueError('Cannot isolate an empty-queue event')
        events.append((cur[7], consumed))
    if len(events) != counters['underruns'] or len(events) != counters['gaps']:
        raise ValueError('Event count differs from final counters')

    results = {}
    for block in (1, 480, 960):
        # Predict from writes alone. The initial alignment uses the same
        # early non-silent samples for all models in these recordings.
        padded = bytearray(source)
        for pos, consumed in reversed(events):
            padded[2*pos:2*pos] = bytes(2 * (-consumed % block))
        expected = np.frombuffer(padded, '<i2')
        channels = [channel_result(expected, channel) for channel in captured.T]
        if any('error' in c for c in channels):
            raise ValueError('No unique initial alignment')
        results[block] = dict(samples=len(expected), channels=channels)
    offsets = {c['offset_frames'] for m in results.values() for c in m['channels']}
    if len(offsets) != 1:
        raise ValueError('Inconsistent alignment')
    return dict(run=folder.name, events=events, models=results)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('runs', nargs='+', type=Path)
    args = parser.parse_args()
    print(json.dumps([compare(folder) for folder in args.runs], indent=2))
