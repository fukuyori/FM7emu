#!/usr/bin/env python3
"""Validate and summarize immutable bounded tail-ring experiments (MIT)."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import statistics


def fields(line):
    return {key: int(value) for key, value in re.findall(r'([\w-]+)=(-?\d+)', line)}


def parse_log(text, expected_frames, variant):
    block = ring = None
    canonical, events, final, stats = [], [], [], {}
    active = None
    for line in text.splitlines():
        if line.startswith('BLOCK '):
            assert block is None
            block = fields(line)
        elif line.startswith('EVENT '):
            assert int(line.split()[1]) == len(canonical)
            canonical.append(dict(header=fields(line), rows=[]))
        elif line.startswith('HISTORY '):
            canonical[-1]['rows'].append(list(map(int, line.split()[1:])))
        elif line.startswith('RING '):
            assert ring is None
            ring = fields(line)
        elif line.startswith('RING-STATS '):
            column, count, total, minimum, maximum = map(int, line.split()[1:])
            assert column not in stats and count == expected_frames and minimum <= maximum
            assert minimum * count <= total <= maximum * count
            stats[column] = dict(count=count, total=total, min=minimum, max=maximum, mean=total / count)
        elif line.startswith('RING-EVENT '):
            active = dict(header=fields(line), rows=[])
            events.append(active)
        elif line.startswith('RING-FINAL '):
            assert fields(line)['rows'] == min(32, expected_frames)
            active = dict(rows=final)
        elif line.startswith('RING-ROW '):
            assert active is not None
            active['rows'].append(list(map(int, line.split()[1:])))
    assert block is not None and ring is not None
    assert block['frames'] == expected_frames + 180 and ring['count'] == expected_frames
    assert ring['gaps'] == block['gaps'] == ring['saved'] + ring['dropped']
    assert len(events) == ring['saved'] == min(128, block['gaps'])
    assert len(canonical) == min(128, block['gaps']) and set(stats) == set(range(5, 11))
    assert ring['cpu-samples'] == 0 and ring['multi-frames'] == 0 and ring['max-reads'] == 1
    expected_samples = ((expected_frames + 180) * 33274 * 48000 // 2000000
                        - 180 * 33274 * 48000 // 2000000)
    assert ring['frame-samples'] == expected_samples and ring['queue-reads'] == expected_frames - 1
    def check_rows(rows, complete):
        assert len(rows) == min(32, complete - 180)
        assert [r[0] for r in rows] == list(range(complete - len(rows) + 1, complete + 1))
        for row in rows:
            assert len(row) == 14 and row[1] == row[0] - 1 and row[3] == 0
            assert row[2] == row[0] * 33274 * 48000 // 2000000
            assert row[4] in (798, 799) and 0 <= row[12] <= 1
            if row[12] == 0:
                assert row[0] == 181 and row[11] == -1 and row[13] == 0
            else:
                assert row[11] >= 0 and row[13] > 0
            if variant == 'control':
                assert row[5] == row[6] == 0
            else:
                assert row[5] > 0 and row[6] >= 0
    check_rows(final, expected_frames + 180)
    if variant == 'control':
        assert stats[5]['total'] == stats[6]['total'] == 0
    summaries = []
    for number, event in enumerate(events, 1):
        header, rows = event['header'], event['rows']
        assert 1 <= header['count'] <= ring['count']
        assert header['complete'] <= block['frames']
        check_rows(rows, header['complete'])
        assert header['gap'] == number and header['gh-frame'] == header['complete'] - 1
        assert header['count'] == header['complete'] - 180 and header['rows'] == len(rows)
        previous, last = rows[:-1], rows[-1]
        old_event = canonical[number - 1]
        old_count, old = old_event['header']['count'], old_event['rows']
        assert old_count == header['count'] - 1
        assert 1 <= old_count <= ring['queue-reads']
        assert len(old) == min(32, old_count) and all(len(r) == 10 for r in old)
        assert all(b[0] == a[0] + 1 and b[1] - a[1] == b[2] for a, b in zip(old, old[1:]))
        assert old and old[-1][0] == last[1] and old[-1][1] == last[13]
        assert old[-1][3] == last[11] == 0 and last[12] == 1
        by_frame = {r[0]: r for r in old}
        for row in rows:
            assert row[12] == 0 or row[1] in by_frame
            if row[1] in by_frame:
                match = by_frame[row[1]]
                assert match[1] == row[13] and match[3] == row[11] and match[5] == row[7]
        def costs(selected):
            return {name: statistics.mean(r[column] for r in selected) for name, column in (
                ('generation_us', 5), ('flush_us', 6), ('cpu_us', 7), ('show_us', 8), ('pace_us', 9))}
        summaries.append(dict(gap=number, complete_frame=last[0], gh_frame=last[1],
                              supply_wall_us=last[13], previous_rows=len(previous),
                              previous_completed_mean=costs(previous) if previous else None,
                              event_completed=costs([last]), rows=rows))
    return dict(block=block, ring=ring, statistics=stats, events=summaries, final_rows=final,
                alignment_verified=True)


def analyze(data, output, hash_manifest=None):
    data, output = data.resolve(), output.resolve()
    if output.is_relative_to(data):
        raise ValueError('analysis output must be outside the immutable input directory')
    if hash_manifest:
        for line in hash_manifest.read_text().splitlines():
            digest, name = line.split(None, 1)
            path = (data / name.strip()).resolve()
            assert path.parent == data and hashlib.sha256(path.read_bytes()).hexdigest() == digest
    manifest = json.loads((data / 'manifest.json').read_text())
    assert manifest['prepared']['mode'] == 'ring' and manifest['prepared']['row_cells'] == 14
    results = []
    for index, variant in enumerate(manifest['order'], 1):
        stem = f'{index}-{variant}'
        meta = json.loads((data / (stem + '.json')).read_text())
        assert meta['exit_code'] == 0 and not meta['forced_deadline'] and meta['inputs_unchanged']
        assert not meta['owned_group_remaining'] and meta['main_read_errors'] == 0
        assert not any(k in meta for k in ('runner_error', 'cleanup_error', 'adopted_cleanup_error'))
        assert meta['fixed_before'] == meta['fixed_after'] == manifest['baselines'][variant]
        assert all(('host' in sample) == manifest['host_scan'] for sample in meta['samples'])
        result = parse_log((data / (stem + '.log')).read_text(), manifest['frames'], variant)
        result.update(run=stem, process_seconds=meta['process_elapsed_seconds'],
                      owned_child_cpu_seconds=meta['owned_children_cpu_user_seconds'] + meta['owned_children_cpu_system_seconds'])
        results.append(result)
    output.mkdir(parents=True, exist_ok=False)
    report = dict(runtime=manifest['runtime_version'], frames_per_run=manifest['frames'], runs=results,
                  event_scope='preceding 31 completed frames plus event completed frame; event FLUSH includes recovery')
    (output / 'results.json').write_text(json.dumps(report, indent=2) + '\n')
    for result in results:
        print(result['run'], result['block'], result['ring'])
        for event in result['events']:
            print(json.dumps({k: v for k, v in event.items() if k != 'rows'}, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--data', type=Path, required=True)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--hash-manifest', type=Path)
    args = parser.parse_args()
    analyze(args.data, args.output, args.hash_manifest)
