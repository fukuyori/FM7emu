#!/usr/bin/env python3
"""Match a captured Sigma clock probe to scheduler intervals without perf privileges. MIT."""
import argparse
from decimal import Decimal
import json
from pathlib import Path
import re


EVENT = re.compile(r'^\s*.*?\s+(-?\d+)\s+\[(\d+)\]\s+(\d+)\.(\d+):\s+((?:sched|irq|irq_vectors):\w+):\s*(.*)$')
SWITCH = re.compile(r'^(.+):(\d+) \[\d+\] (\S+) ==> (.+):(\d+) \[\d+\]$')


def stamp(seconds, fraction):
    return int(seconds) * 1_000_000_000 + int(fraction.ljust(9, '0'))


def scheduler_intervals(event_path, tid):
    events = []
    lost = []
    for line in event_path.read_text().splitlines():
        if re.search(r'PERF_RECORD_LOST|LOST_SAMPLES|lost \d+ events', line, re.I):
            lost.append(line)
            continue
        match = EVENT.match(line)
        if match:
            _, cpu, seconds, fraction, name, payload = match.groups()
            events.append((stamp(seconds, fraction), int(cpu), name, payload))
        elif line.strip():
            raise RuntimeError('Unrecognized perf event line: ' + line)
    if not events:
        raise RuntimeError('No scheduler events')
    events.sort(key=lambda e: e[0])
    kind, previous = 'unknown', events[0][0]
    intervals = []
    switches = 0

    def transition(at, new_kind):
        nonlocal kind, previous
        if at > previous:
            intervals.append((previous, at, kind))
        previous, kind = at, new_kind

    for at, cpu, name, payload in events:
        if name == 'sched:sched_switch':
            match = SWITCH.fullmatch(payload)
            if not match:
                raise RuntimeError('Unrecognized sched_switch: ' + payload)
            _, outgoing, state, _, incoming = match.groups()
            if int(outgoing) == tid:
                if kind != 'on_cpu':
                    raise RuntimeError('sched-out without matching sched-in')
                transition(at, 'runnable' if state.startswith('R') else 'blocked')
                switches += 1
            if int(incoming) == tid:
                if kind == 'on_cpu':
                    raise RuntimeError('Duplicate sched-in')
                transition(at, 'on_cpu')
        elif name in ('sched:sched_waking', 'sched:sched_wakeup', 'sched:sched_wakeup_new'):
            match = re.search(r'\bpid=(\d+)\b', payload)
            if match and int(match[1]) == tid and kind == 'blocked':
                transition(at, 'runnable')
    transition(events[-1][0], kind)
    return events, intervals, lost, switches


def analyze(root):
    probe = json.loads((root / 'clock-probe.json').read_text())
    tid = probe['main_tid']
    events, intervals, lost, switches = scheduler_intervals(root / 'events.txt', tid)
    low, high = probe['offset_low_ns'], probe['offset_high_ns']
    offset = (low + high) // 2
    phases = []
    for row in probe['sigma_rows']:
        for label, start_index, end_index in (('busy', 4, 5), ('sleep', 6, 7)):
            start, end = row[start_index] * 1000 - offset, row[end_index] * 1000 - offset
            if not events[0][0] <= start <= end <= events[-1][0]:
                raise RuntimeError('Phase outside perf coverage')
            totals = dict(on_cpu=0, runnable=0, blocked=0, unknown=0)
            for left, right, state in intervals:
                totals[state] += max(0, min(end, right) - max(start, left))
            if sum(totals.values()) != end - start:
                raise RuntimeError('Scheduler intervals do not cover phase')
            phases.append(dict(index=row[0], phase=label, wall_ns=end-start, **totals))
    aggregate = {}
    for label in ('busy', 'sleep'):
        rows = [p for p in phases if p['phase'] == label]
        sums = {key: sum(p[key] for p in rows) for key in ('wall_ns', 'on_cpu', 'runnable', 'blocked', 'unknown')}
        aggregate[label] = dict(sums, **{key+'_percent': 100*sums[key]/sums['wall_ns']
                                       for key in ('on_cpu', 'runnable', 'blocked', 'unknown')})
    header = (root / 'header.txt').read_text()
    evlist = (root / 'evlist.txt').read_text()
    raw = root / 'raw-dump.txt'
    raw_lost = re.findall(r'PERF_RECORD_LOST(?:_SAMPLES)?\b', raw.read_text()) if raw.exists() else None
    hist_runtime = []
    hist_pattern = re.compile(r'^\s*\d+\.\d+\s+\[\d+\].*?\[' + str(tid)
                              + r'(?:/\d+)?\]\s+\S+\s+\S+\s+(\d+\.\d+)\s+\S+\s*$')
    for line in (root / 'timehist.txt').read_text().splitlines():
        match = hist_pattern.match(line)
        if match:
            hist_runtime.append(int(Decimal(match[1]) * 1_000_000))
    on_cpu_total = sum(right-left for left, right, state in intervals if state == 'on_cpu')
    histogram_difference = abs(sum(hist_runtime) - on_cpu_total)
    result = dict(main_tid=tid, probe_passed=probe['passed'], event_count=len(events),
                  clockid_monotonic='# clockid: monotonic (1)' in header,
                  event_clockid_1=all('use_clockid: 1' in line and 'clockid: 1' in line
                                     for line in evlist.splitlines() if ': type:' in line),
                  offset_interval_width_ns=high-low, reported_lost_events=lost,
                  raw_lost_record_count=None if raw_lost is None else len(raw_lost),
                  target_sched_out_count=switches, aggregate=aggregate, phases=phases,
                  timehist_rows=len(hist_runtime), timehist_runtime_ns=sum(hist_runtime),
                  reconstructed_runtime_ns=on_cpu_total,
                  timehist_runtime_difference_ns=histogram_difference,
                  timehist_agrees_within_display_rounding=bool(hist_runtime)
                    and histogram_difference <= len(hist_runtime)*1000)
    result['clock_and_scheduler_passed'] = bool(probe['passed'] and result['clockid_monotonic']
        and result['event_clockid_1'] and not lost and result['raw_lost_record_count'] == 0
        and all(p['unknown'] == 0 for p in phases)
        and result['timehist_agrees_within_display_rounding'])
    result['workload_overhead_gate'] = 'Not established: busy workload is controlled by wall time, not a fixed amount of work.'
    if (root / 'untraced-before/clock-probe.json').is_file() and (root / 'untraced-after/clock-probe.json').is_file():
        controls = [json.loads((root / name / 'clock-probe.json').read_text())
                    for name in ('untraced-before', 'untraced-after')]
        if not all(r['passed'] and r['fixed_hashes'] == probe['fixed_hashes'] for r in controls):
            raise RuntimeError('Control probe failed or fixed-work inputs differ')
        totals = [sum((row[5]-row[4])*1000 for row in r['sigma_rows']) for r in controls]
        reference = sum(totals) / 2
        result['fixed_work_control'] = dict(before_work_ns=totals[0], traced_work_ns=aggregate['busy']['wall_ns'],
            after_work_ns=totals[1], traced_vs_control_mean_percent=100*(aggregate['busy']['wall_ns']/reference-1),
            control_spread_percent=100*(max(totals)/min(totals)-1))
        result['workload_overhead_gate'] = 'Fixed-work comparison available; this short comparison does not guarantee zero disturbance in the emulator.'
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('recording', type=Path)
    args = parser.parse_args()
    result = analyze(args.recording)
    (args.recording / 'scheduler-analysis.json').write_text(json.dumps(result, indent=2))
    print(json.dumps({k: v for k, v in result.items() if k != 'phases'}, indent=2))
    return 0 if result['clock_and_scheduler_passed'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
