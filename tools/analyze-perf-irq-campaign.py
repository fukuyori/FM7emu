#!/usr/bin/env python3
"""Intersect recorded IRQ handler unions with the measured main-task CPU spans. MIT."""
import argparse
import importlib.util
import json
from pathlib import Path
import re


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def irq_marker(name, payload):
    if name in ('irq:irq_handler_entry', 'irq:irq_handler_exit'):
        key, field = 'irq:handler', 'irq'
    elif name in ('irq:softirq_entry', 'irq:softirq_exit'):
        key, field = 'irq:softirq', 'vec'
    elif name.startswith('irq_vectors:') and name.endswith(('_entry', '_exit')):
        key, field = name.rsplit('_', 1)[0], 'vector'
        if key == 'irq_vectors:irq_work':
            raise ValueError('irq_work is excluded from the sampling protocol')
    else:
        raise ValueError('Unexpected IRQ event: '+name)
    match = re.search(r'\b'+field+r'=(\d+)\b', payload)
    if not match:
        raise ValueError('Missing IRQ identity: '+payload)
    return (key, int(match[1])), name.endswith('_entry')


def irq_intervals(events):
    if not events:
        raise ValueError('No events')
    stacks, starts, known, unknown = {}, {}, [], []
    counts = {}
    for at, cpu, name, payload in events:
        if not name.startswith(('irq:', 'irq_vectors:')):
            continue
        counts[name] = counts.get(name, 0)+1
        marker, entry = irq_marker(name, payload)
        stack = stacks.setdefault(cpu, [])
        if entry:
            if not stack:
                starts[cpu] = at
            stack.append(marker)
        elif not stack:
            # A recording can start inside an IRQ. Keep that prefix unknown;
            # do not invent the missing entry or discard the unmatched exit.
            unknown.append((events[0][0], at, cpu))
        else:
            if stack.pop() != marker:
                raise ValueError('Mismatched IRQ nesting on CPU '+str(cpu))
            if not stack:
                known.append((starts[cpu], at, cpu))
    for cpu, stack in stacks.items():
        if stack:
            unknown.append((starts[cpu], events[-1][0], cpu))
    return known, unknown, counts


def main_cpu_spans(events, tid, switch_pattern):
    active, result = None, []
    for at, cpu, name, payload in events:
        if name != 'sched:sched_switch':
            continue
        match = switch_pattern.fullmatch(payload)
        if not match:
            raise ValueError('Unknown sched_switch')
        outgoing, incoming = int(match[2]), int(match[5])
        if outgoing == tid:
            if active is None or active[1] != cpu:
                raise ValueError('Main-task CPU ownership is incomplete')
            result.append((active[0], at, cpu))
            active = None
        if incoming == tid:
            if active is not None:
                raise ValueError('Concurrent main-task scheduling')
            active = (at, cpu)
    if active is not None:
        raise ValueError('Unclosed main-task scheduling span')
    return result


def grouped_union(rows):
    grouped = {}
    for left, right, cpu in sorted(rows):
        if right < left:
            raise ValueError('Reversed interval')
        merged = grouped.setdefault(cpu, [])
        if merged and left <= merged[-1][1]:
            merged[-1] = (merged[-1][0], max(right, merged[-1][1]))
        else:
            merged.append((left, right))
    return grouped


def overlap(first, second, begin, end):
    total = 0
    for cpu in first.keys() & second.keys():
        a, b = first[cpu], second[cpu]
        i = j = 0
        while i < len(a) and j < len(b):
            total += max(0, min(end, a[i][1], b[j][1])-max(begin, a[i][0], b[j][0]))
            if a[i][1] < b[j][1]:
                i += 1
            else:
                j += 1
    return total


def analyze(directory):
    if (directory/'collection-mode.txt').read_text().strip() != '--with-irq':
        raise ValueError('Not an IRQ-augmented campaign')
    selected = (directory/'irq-events-selected.txt').read_text().splitlines()
    required = {'irq:irq_handler_entry', 'irq:irq_handler_exit', 'irq:softirq_entry', 'irq:softirq_exit',
                'irq_vectors:local_timer_entry', 'irq_vectors:local_timer_exit'}
    if (not required.issubset(selected) or len(set(selected)) != len(selected)
            or any('irq_work' in name for name in selected)):
        raise ValueError('Invalid selected-event list')
    sched = load('irq_scheduler', 'analyze-perf-sched-preflight.py')
    helper = load('irq_workload', 'analyze-perf-sched-campaign.py')
    results = []
    for label in ('2-B', '3-B'):
        folder, report = directory/label, directory/(label+'-perf')
        meta = json.loads((folder/'run-result.json').read_text())
        assert meta['passed'] and meta['frames'] == 600 and meta['uid'] != 0
        events, intervals, lost, _ = sched.scheduler_intervals(report/'events.txt', meta['main_tid'])
        stats = json.loads((report/'raw-record-counts.json').read_text())
        assert not lost and stats['lost_records'] == 0 and stats['sample_records'] == len(events)
        assert '# clockid: monotonic (1)' in (report/'header.txt').read_text()
        evlist = (report/'evlist.txt').read_text()
        assert all('clockid: 1' in line for line in evlist.splitlines() if ': type:' in line)
        assert all(name+': type:' in evlist for name in selected)
        known, unknown, counts = irq_intervals(events)
        if not counts:
            raise ValueError('No IRQ events were recorded')
        if not set(counts).issubset(selected):
            raise ValueError('Recorded IRQ events differ from the declared selection')
        irq, partial = grouped_union(known), grouped_union(unknown)
        spans = grouped_union(main_cpu_spans(events, meta['main_tid'], sched.SWITCH))
        _, writes, _, counters = helper.read_trace((folder/'child.log').read_text())
        starts = [row[0] for row in intervals]
        offset_low, offset_high = meta['offset_low_ns'], meta['offset_high_ns']
        offset = (offset_low+offset_high)//2
        windows, under = [], 0
        for index, write in enumerate(writes):
            if write[6] == under:
                continue
            assert index and write[6] > under
            under = write[6]
            begin, end = writes[index-1][1], write[0]
            lo, hi = begin*1000-offset, end*1000-offset
            outer_lo, outer_hi = (begin-1)*1000-offset_high, (end+1)*1000-offset_low
            if overlap(partial, spans, outer_lo, outer_hi):
                raise ValueError('Partial IRQ coverage overlaps a measured main-task window')
            scheduled = helper.classified(intervals, starts, lo, hi)
            assert overlap(spans, spans, lo, hi) == scheduled['on_cpu']
            measured = overlap(irq, spans, lo, hi)
            assert 0 <= measured <= scheduled['on_cpu']
            windows.append(dict(underrun_total=under, supply_interval_us=end-begin,
                scheduler=scheduled, recorded_irq_handler_ns=measured,
                recorded_irq_handler_ns_clock_range=[
                    overlap(irq, spans, (begin+1)*1000-offset_low, (end-1)*1000-offset_high),
                    overlap(irq, spans, outer_lo, outer_hi)],
                other_on_cpu_including_unrecorded_interrupts_ns=scheduled['on_cpu']-measured))
        assert under == counters['underruns']
        results.append(dict(run=label, main_tid=meta['main_tid'], event_counts=counts,
                            partial_intervals=len(unknown), windows=windows))
    return dict(audit_passed=True, runs=results,
        limits='Recorded handler-hook unions only; nested events are not added twice. IRQ prologues/epilogues, excluded irq_work, NMI and firmware time are not fully covered. The remainder is not a pure thread CPU clock. Raw monitor audio has no packet timestamps; observation windows do not identify the exact device-empty instant.')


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
    print(json.dumps(result, indent=2))
