"""Join saved Linux 2-B scheduler, IRQ and queue observations by frame. MIT."""
import argparse
from bisect import bisect_right
import json
from pathlib import Path
import runpy
import struct


def intersect(first, second):
    """Inputs are merged, sorted ranges per CPU."""
    for cpu in first.keys() & second.keys():
        other = second[cpu]
        i = 0
        for start, end in first[cpu]:
            while i < len(other) and other[i][1] <= start:
                i += 1
            j = i
            while j < len(other) and other[j][0] < end:
                yield max(start, other[j][0]), min(end, other[j][1])
                j += 1


def analyze(root):
    irq = runpy.run_path(str(Path(__file__).with_name('analyze-perf-irq-campaign.py')))
    sched = irq['load']('scheduler', 'analyze-perf-sched-preflight.py')
    trace = irq['load']('trace', 'analyze-perf-sched-campaign.py')
    folder, reports = root/'2-B', root/'2-B-perf'
    meta = json.loads((folder/'run-result.json').read_text())
    tid = meta['main_tid']
    events, intervals, lost, _ = sched.scheduler_intervals(reports/'events.txt', tid)
    stats = json.loads((reports/'raw-record-counts.json').read_text())
    if (not meta['passed'] or lost or stats['lost_records'] or stats['sample_records'] != len(events)
            or (root/'collection-mode.txt').read_text().strip() != '--with-irq'
            or '# clockid: monotonic (1)' not in (reports/'header.txt').read_text()):
        raise ValueError('Check capture integrity and clock before joining frames')
    known, partial, counts = irq['irq_intervals'](events)
    if not counts:
        raise ValueError('No recorded IRQ events')
    spans = irq['grouped_union'](irq['main_cpu_spans'](events, tid, sched.SWITCH))
    handlers = irq['grouped_union'](known)
    busy = sorted(intersect(spans, handlers))
    starts = [row[0] for row in intervals]
    busy_starts = [row[0] for row in busy]
    low, high = meta['offset_low_ns'], meta['offset_high_ns']
    offset = (low + high) // 2
    frames, writes, _, counters = trace.read_trace((folder/'child.log').read_text())
    timeline = list(struct.iter_unpack('<6q', (folder/'work/build/timeline.bin').read_bytes()))
    begin, end = (timeline[0][0]-1)*1000-high, (timeline[-1][-1]+1)*1000-low
    if irq['overlap'](irq['grouped_union'](partial), spans, begin, end):
        raise ValueError('Incomplete IRQ coverage')
    if sum(max(0, min(b, end)-max(a, begin)) for a,b in busy) != irq['overlap'](handlers, spans, begin, end):
        raise ValueError('Independent IRQ overlap totals disagree')

    def duration(left, right):
        i = max(0, bisect_right(busy_starts, left)-1)
        j = bisect_right(busy_starts, right)
        return sum(max(0, min(b, right)-max(a, left)) for a,b in busy[i:j])

    result = []
    position = 0
    for number, (times, row) in enumerate(zip(timeline, frames, strict=True), 1):
        item = dict(frame=number, writes=[])
        for index, stage in enumerate(('cpu','gen','flush','show','pace')):
            a, b = times[index:index+2]
            if b < a or b-a != row[index]:
                raise ValueError('Stage times disagree')
            left, right = a*1000-offset, b*1000-offset
            part = trace.classified(intervals, starts, left, right)
            measured = duration(left, right)
            if part['unknown'] or measured > part['on_cpu']:
                raise ValueError('Inconsistent scheduler coverage')
            item[stage] = dict(**part, irq=measured, irq_min=duration((a+1)*1000-low, (b-1)*1000-high),
                               irq_max=duration((a-1)*1000-high, (b+1)*1000-low))
        while position < len(writes) and writes[position][0] <= times[-1]:
            write = writes[position]
            if write[0] < times[0]:
                raise ValueError('Write outside measured frame')
            item['writes'].append(dict(index=position, queued=write[5], accepted=write[3], underruns=write[6]))
            position += 1
        result.append(item)
    if position != len(writes) or writes[-1][6] != counters['underruns']:
        raise ValueError('Missing write or counter change')
    return dict(unit='ns', frames=result, main_tid=tid, offset_range_ns=[low, high])


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('campaign', type=Path)
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    if args.output.resolve().is_relative_to(args.campaign.resolve()):
        parser.error('output must be outside the campaign')
    result = analyze(args.campaign)
    with args.output.open('x') as stream:
        json.dump(result, stream, indent=2)
