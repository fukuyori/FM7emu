#!/usr/bin/env python3
"""Validate saved fixed-state synthesis runs and summarize paired costs. MIT."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import statistics


def analyze(data, output, hashes):
    data, output = data.resolve(), output.resolve()
    if output.is_relative_to(data):
        raise ValueError('output must be outside the immutable input directory')
    if hashes:
        for line in hashes.read_text().splitlines():
            digest, filename = line.split(None, 1)
            path = (data / filename.strip()).resolve()
            assert path.parent == data
            assert hashlib.sha256(path.read_bytes()).hexdigest() == digest
    manifest = json.loads((data / 'manifest.json').read_text())
    assert manifest['order'] == ['baseline', 'candidate', 'candidate', 'baseline']
    assert not manifest['prepared'].get('reachability')
    runs, expected_blobs = [], None
    for index, name in enumerate(manifest['order'], 1):
        stem = f'{index}-{name}'
        meta = json.loads((data / (stem + '.json')).read_text())
        assert meta['exit_code'] == 0 and not meta['forced_deadline']
        assert meta['inputs_unchanged'] and meta['blobs_identical']
        assert not meta['owned_group_remaining'] and meta['main_read_errors'] == 0
        assert not any(k in meta for k in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))
        assert all('host' not in s for s in meta['samples'])
        blobs = {name: hashlib.sha256((data / (stem + '-' + name)).read_bytes()).hexdigest()
                 for name in ('seed.state', 'frame.state', 'frame.pcm')}
        assert blobs == meta['blobs']
        assert expected_blobs is None or blobs == expected_blobs
        expected_blobs = blobs
        assert (data / (stem + '-seed.state')).stat().st_size == 35784
        assert (data / (stem + '-frame.state')).stat().st_size == 35784
        text = (data / (stem + '.log')).read_text()
        assert text.count('FIXED-SYNTH-BENCH-OK') == 1
        times = [tuple(map(int, row)) for row in re.findall(r'^TIME (\d+) (\d+)\s*$', text, re.M)]
        assert len(times) == manifest['reps']
        assert [i for i, _ in times] == list(range(manifest['reps']))
        total = re.findall(r'^TOTAL reps=(\d+) us=(\d+)\s*$', text, re.M)
        assert len(total) == 1
        values = [cost for _, cost in times]
        assert tuple(map(int, total[0])) == (len(values), sum(values)) and min(values) > 0
        sample_count = int(re.search(r'frame-samples=(\d+)', text)[1])
        assert sample_count == 799 and (data / (stem + '-frame.pcm')).stat().st_size == sample_count * 2
        runs.append(dict(run=stem, reps=len(values), total_us=sum(values),
                         mean_us=statistics.mean(values), median_us=statistics.median(values),
                         min_us=min(values), max_us=max(values),
                         owned_child_cpu_seconds=meta['owned_child_cpu_seconds']))
    baseline = [runs[i] for i in (0, 3)]
    candidate = runs[1:3]
    summary = dict(runtime=manifest['runtime'], runs=runs, blobs=expected_blobs)
    for label, selected in (('baseline', baseline), ('candidate', candidate)):
        summary[label] = dict(mean_us=statistics.mean(r['mean_us'] for r in selected),
                              mean_owned_child_cpu_seconds=statistics.mean(r['owned_child_cpu_seconds'] for r in selected))
    summary['call_wall_reduction_percent'] = 100 * (1 - summary['candidate']['mean_us'] / summary['baseline']['mean_us'])
    summary['whole_process_cpu_reduction_percent'] = 100 * (1 - summary['candidate']['mean_owned_child_cpu_seconds'] / summary['baseline']['mean_owned_child_cpu_seconds'])
    summary['limits'] = 'One fixed seed and two runs per path; elapsed call costs are wall time, process CPU includes startup/restore/validation/output; no audio device or gap-rate inference.'
    output.mkdir(parents=True, exist_ok=False)
    (output / 'results.json').write_text(json.dumps(summary, indent=2) + '\n')
    print(json.dumps(summary, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('data', 'output'):
        parser.add_argument('--' + name, type=Path, required=True)
    parser.add_argument('--hash-manifest', type=Path)
    args = parser.parse_args()
    analyze(args.data, args.output, args.hash_manifest)
