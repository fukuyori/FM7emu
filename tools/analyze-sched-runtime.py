#!/usr/bin/env python3
"""Audit saved task-runtime increments without treating publication as IRQ timing. MIT."""
import argparse
from bisect import bisect_right
import hashlib
import importlib.util
import json
from pathlib import Path
import re


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def runtime_events(path, tid):
    rows, total = [], 0
    with path.open(encoding="utf-8") as source:
        for line in source:
            if re.search(r'PERF_RECORD_LOST|LOST_SAMPLES|lost \d+ events', line, re.I):
                raise ValueError('Lost events')
            if 'sched:sched_stat_runtime:' not in line:
                continue
            header, payload = line.split('sched:sched_stat_runtime:', 1)
            match = re.fullmatch(r'\s*comm=.*? pid=(\d+) runtime=(\d+) \[ns\]\s*', payload)
            if not match:
                raise ValueError('Unknown runtime payload')
            if int(match[1]) != tid:
                continue
            fields = header.split()
            seconds, fraction = fields[-1].rstrip(':').split('.')
            if not fraction.isdigit() or len(fraction) > 9:
                raise ValueError('Unknown timestamp precision')
            at = int(seconds)*10**9 + int(fraction.ljust(9, '0'))
            delta = int(match[2])
            if delta <= 0 or (rows and at < rows[-1]['at_ns']):
                raise ValueError('Nonpositive increment or reversed timestamp')
            total += delta
            rows.append(dict(at_ns=at, delta_ns=delta, total_ns=total,
                             actor_tid=int(fields[-3]), cpu=int(fields[-2].strip('[]'))))
    if not rows:
        raise ValueError('No target runtime events')
    return rows


def audit_snapshots(events, samples):
    prefix = {row['total_ns']: row['at_ns'] for row in events}
    result = []
    for sample in samples:
        if sample.get('main') is None:
            continue
        runtime = sample['main']['schedstat'][0]
        if runtime not in prefix:
            raise ValueError('schedstat runtime is not an exact event prefix')
        at = prefix[runtime]
        begin, end = sample['monotonic_ns'], sample['main_end_ns']
        if at > end:
            raise ValueError('Counter publication follows the completed snapshot read')
        result.append(dict(runtime_ns=runtime, exact_prefix=True,
                           publication_age_at_read_begin_ns=begin-at,
                           publication_age_at_read_end_ns=end-at))
    if not result:
        raise ValueError('No schedstat snapshots')
    return result


def counter(events, at):
    index = bisect_right([row['at_ns'] for row in events], at)-1
    return events[index]['total_ns'] if index >= 0 else 0


def publication_window(events, begin, end, offset_low, offset_high):
    if end <= begin or offset_high < offset_low:
        raise ValueError('Invalid window or clock offset')
    # UTIME is integer microseconds. Preserve its rounding interval and the
    # measured realtime-minus-monotonic range, without selecting one offset.
    begin_low, begin_high = begin*1000-offset_high, (begin+1)*1000-offset_low
    end_low, end_high = end*1000-offset_high, (end+1)*1000-offset_low
    low = max(0, counter(events, end_low)-counter(events, begin_high))
    high = counter(events, end_high)-counter(events, begin_low)
    times = [row['at_ns'] for row in events]
    buckets = []
    for at in (begin_high, end_high):
        index = bisect_right(times, at)
        if index >= len(events):
            raise ValueError('Runtime trace does not bracket the window')
        buckets.append(events[index]['delta_ns'])
    return dict(published_counter_delta_ns_range=[low, high],
                next_boundary_bucket_runtime_ns=buckets)


def analyze(directory):
    helper = load('saved_campaign', 'analyze-perf-sched-campaign.py')
    sched = load('saved_scheduler', 'analyze-perf-sched-preflight.py')
    results = []
    for label in ('2-B', '3-B'):
        folder, report = directory/label, directory/(label+'-perf')
        meta = json.loads((folder/'run-result.json').read_text())
        assert meta['passed'] and meta['frames'] == 600 and meta['uid'] != 0
        path = report/'events.txt'
        all_events, intervals, lost, _ = sched.scheduler_intervals(path, meta['main_tid'])
        stats = json.loads((report/'raw-record-counts.json').read_text())
        assert not lost and stats['lost_records'] == 0 and stats['sample_records'] == len(all_events)
        header = (report/'header.txt').read_text()
        assert '# clockid: monotonic (1)' in header
        assert all('clockid: 1' in line for line in (report/'evlist.txt').read_text().splitlines() if ': type:' in line)
        events = runtime_events(path, meta['main_tid'])
        snapshots = audit_snapshots(events, meta['samples'])
        _, writes, _, counters = helper.read_trace((folder/'child.log').read_text())
        windows, under = [], 0
        offset = (meta['offset_low_ns']+meta['offset_high_ns'])//2
        starts = [row[0] for row in intervals]
        for index, write in enumerate(writes):
            if write[6] == under:
                continue
            assert index and write[6] > under
            under = write[6]
            begin, end = writes[index-1][1], write[0]
            windows.append(dict(underrun_total=under, supply_interval_us=end-begin,
                scheduler=helper.classified(intervals, starts, begin*1000-offset, end*1000-offset),
                **publication_window(events, begin, end, meta['offset_low_ns'], meta['offset_high_ns'])))
        assert under == counters['underruns']
        results.append(dict(run=label, main_tid=meta['main_tid'], event_count=len(events),
            runtime_sum_ns=events[-1]['total_ns'], other_actor_events=sum(row['actor_tid'] != meta['main_tid'] for row in events),
            snapshots=snapshots, windows=windows,
            inputs_sha256={str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in
                           (path, folder/'run-result.json', folder/'child.log', report/'raw-record-counts.json')}))
    return dict(audit_passed=True, runs=results,
        limits='Published task-accounting increments, not continuously sampled CPU time. Window ranges cover UTIME/bridge uncertainty only; next-bucket values show boundary granularity, not rigorous IRQ bounds. Do not subtract these values from scheduler on-CPU time and label the remainder IRQ.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    if args.output.resolve().is_relative_to(args.directory.resolve()):
        parser.error('output must be outside saved input data')
    result = analyze(args.directory)
    with args.output.open('x') as output:
        json.dump(result, output, indent=2)
    print(json.dumps({row['run']:dict(events=row['event_count'], snapshots=len(row['snapshots']), windows=row['windows']) for row in result['runs']}, indent=2))
