#!/usr/bin/env python3
"""Recalculate saved live-renderer ABBA costs and verify row/state consistency. MIT."""
import argparse
import hashlib
import json
import math
from pathlib import Path
import re
import statistics
import struct


def state_hash(path):
    data = bytearray(path.read_bytes())
    if path.name.endswith('audio-state.bin'):
        if len(data) != 35784 or struct.unpack_from('<q', data, 35752)[0] != 0:
            raise ValueError('Unflushed audio state or codec layout mismatch')
        data[27288:35480] = bytes(8192)
    return hashlib.sha256(data).hexdigest()


def analyze(directory):
    data = json.loads((directory / 'results.json').read_text())
    assert data['completed'] and data['fixed_unchanged']
    assert data['order'] == ['baseline', 'candidate', 'candidate', 'baseline']
    assert data['before'] == data['after'] and not data['sigma_after'] and not data['sink_inputs_after']
    assert len(data['runs']) == 4
    reference = None
    header = 'cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted'
    summaries = []
    for index, record in enumerate(data['runs'], 1):
        assert record['variant'] == data['order'][index-1]
        assert record['exit_code'] == 0 and not record['forced_deadline']
        assert not record['owned_group_remaining'] and record['main_read_errors'] == 0
        assert record['inputs_unchanged'] and record['sink_unchanged'] and record['states_identical']
        assert not any(key in record for key in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))
        assert all('host' not in sample for sample in record['samples'])
        stem = f"{index}-{record['variant']}"
        text = (directory / (stem + '.log')).read_text()
        assert text.count(header) == 1
        line = next(line for line in text.splitlines() if line.startswith('RESULT '))
        counters = {key: int(value) for key, value in re.findall(r'([\w-]+)=\s*(-?\d+)', line)}
        assert counters == record['result'] and counters['frames'] == data['frames']
        rows = [list(map(int, row.split(','))) for row in text.split(header)[1].strip().splitlines()]
        assert len(rows) == data['frames']
        assert all(len(row) == 7 and min(row) >= 0 and sum(row[:5]) == row[5] for row in rows)
        assert all(row[6] >= (rows[i-1][6] if i else 0) for i, row in enumerate(rows))
        assert rows[-1][6] == counters['emitted'] and sum(row[5] for row in rows) <= counters['elapsed-us']
        metrics = {name: dict(mean_us=statistics.mean(row[i] for row in rows),
                              median_us=statistics.median(row[i] for row in rows),
                              max_us=max(row[i] for row in rows))
                   for i, name in enumerate(header.split(',')[:-1])}
        for name, values in metrics.items():
            assert all(math.isclose(value, record['metrics'][name][key], rel_tol=1e-12)
                       for key, value in values.items())
        states = {name: state_hash(directory / (stem + '-' + name)) for name in record['states']}
        assert states == record['states'] and (reference is None or reference == states)
        for name, length in (('main-state.bin', 152), ('sub-state.bin', 152),
                             ('main-ram.bin', 65536), ('sub-ram.bin', 65536)):
            assert (directory / (stem + '-' + name)).stat().st_size == length
        reference = states
        summaries.append(dict(run=stem, counters=counters, metrics=metrics,
                              process_cpu_seconds=record['process_cpu_seconds']))
    groups = {}
    for variant in ('baseline', 'candidate'):
        selected = [row for row in summaries if row['run'].endswith(variant)]
        groups[variant] = {name: statistics.mean(row['metrics'][name]['mean_us'] for row in selected)
                           for name in header.split(',')[:-1]}
        groups[variant]['process_cpu_seconds'] = statistics.mean(row['process_cpu_seconds'] for row in selected)
    reduction = {name: 100*(1-groups['candidate'][name]/value) if value else None
                 for name, value in groups['baseline'].items()}
    return dict(validated=True, frames=data['frames'], runs=summaries, paired_means=groups,
                reduction_percent=reduction, states=reference,
                limits='Two runs per path, this workload and host only. Per-frame times are wall time; CPU span includes synchronous sound. Process CPU includes startup/warmup/helpers/shutdown. No monitor waveform was recorded; gap counters do not establish cause or a general improvement rate.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    result = analyze(args.directory)
    with args.output.open('x') as output:
        output.write(json.dumps(result, indent=2))
    print(json.dumps({key: result[key] for key in ('validated', 'frames', 'paired_means', 'reduction_percent')}, indent=2))


if __name__ == '__main__':
    main()
