#!/usr/bin/env python3
"""Audit a bounded ABBA capture and match underrun-observation windows to scheduling. MIT."""
import argparse
from bisect import bisect_right
from decimal import Decimal
import importlib.util
import json
from pathlib import Path
import re
import statistics
import struct


def load_module(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def read_trace(text):
    header = 'cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted'
    body = text.split(header, 1)[1].split('PCM-WRITES-BEGIN', 1)[0]
    frames = [[int(n.strip()) for n in line.split(',')] for line in body.strip().splitlines()]
    if len(frames) != 600 or any(len(row) != 7 or sum(row[:5]) != row[5] for row in frames):
        raise RuntimeError('Invalid frame timing rows')
    block = re.search(r'PCM-WRITES-BEGIN\s*\n(.*?)PCM-WRITES-END frames=\s*(\d+)', text, re.S)
    if block is None:
        raise RuntimeError('Missing accepted PCM trace')
    lines = block[1].strip().splitlines()
    if lines[0].strip() != 'start_us,end_us,requested,accepted,ior,queued,underruns,pcm_frame,handle':
        raise RuntimeError('Unknown accepted PCM schema')
    writes = [[int(n.strip()) for n in line.split(',')] for line in lines[1:]]
    position, last_under = 0, 0
    for row in writes:
        if len(row) != 9:
            raise RuntimeError('Invalid PCM row size')
        start,end,requested,accepted,ior,queued,under,offset,handle = row
        if end < start or ior or not 0 <= accepted <= requested or offset != position or under < last_under:
            raise RuntimeError('Invalid PCM row contents')
        position += accepted
        last_under = under
    if position != int(block[2]):
        raise RuntimeError('Accepted PCM frame total differs')
    result = re.findall(r'RESULT frames=\s*(\d+)\s+elapsed-us=\s*(\d+)\s+emitted=\s*(\d+)\s+gaps=\s*(\d+)\s+lost=\s*(\d+)\s+underruns=\s*(\d+)', text)
    if len(result) != 1:
        raise RuntimeError('Missing or duplicate result')
    return frames, writes, position, dict(zip(('frames','elapsed_us','emitted','gaps','lost','underruns'), map(int,result[0])))


def classified(intervals, starts, begin, end):
    totals = dict(on_cpu=0, runnable=0, blocked=0, unknown=0)
    index = max(0, bisect_right(starts, begin)-1)
    while index < len(intervals) and intervals[index][0] < end:
        left,right,state = intervals[index]
        totals[state] += max(0, min(end,right)-max(begin,left))
        index += 1
    if sum(totals.values()) != end-begin:
        raise RuntimeError('Scheduler coverage missing inside a measured window')
    return totals


def analyze_run(root, label, sched, pcm):
    folder = root / label
    metadata = json.loads((folder/'run-result.json').read_text())
    if not metadata['passed'] or metadata['frames'] != 600 or metadata['uid'] == 0:
        raise RuntimeError('Run failed input/state/resource gate: '+label)
    frames,writes,accepted_count,counters = read_trace((folder/'child.log').read_text())
    raw = (folder/'work/build/timeline.bin').read_bytes()
    values = struct.unpack('<3600q',raw)
    timeline = [values[i:i+6] for i in range(0,len(values),6)]
    for index,row in enumerate(timeline):
        if list(row) != sorted(row) or [row[i+1]-row[i] for i in range(5)] != frames[index][:5]:
            raise RuntimeError('Absolute and relative timing rows disagree')
    accepted_bytes = (folder/'work/build/accepted.pcm').read_bytes()
    if len(accepted_bytes) != accepted_count*2:
        raise RuntimeError('Accepted PCM file size mismatch')
    captured_bytes = (folder/'capture.raw').read_bytes()
    if len(captured_bytes) % 4:
        raise RuntimeError('Partial stereo recording frame')
    expected = pcm.np.frombuffer(accepted_bytes,dtype='<i2')
    captured = pcm.np.frombuffer(captured_bytes,dtype='<i2').reshape(-1,2)
    audio = [pcm.channel_result(expected,captured[:,channel]) for channel in (0,1)]
    names = ('cpu','gen','flush','show','pace')
    summary = dict(run=label, counters=counters, main_tid=metadata['main_tid'], writes=len(writes),
        accepted_frames=accepted_count, input_state_resource_passed=True,
        mean_stage_us={name:statistics.mean(row[i] for row in frames) for i,name in enumerate(names)},
        pcm_channels=audio, pcm_exact=all(row['exact'] for row in audio), underrun_events=[])
    intervals = starts = None
    offset = (metadata['offset_low_ns']+metadata['offset_high_ns'])//2
    if label.endswith('B'):
        reports = root / (label+'-perf')
        events,intervals,lost,switches = sched.scheduler_intervals(reports/'events.txt', metadata['main_tid'])
        starts = [row[0] for row in intervals]
        record_stats = json.loads((reports/'raw-record-counts.json').read_text())
        header = (reports/'header.txt').read_text()
        evlist = (reports/'evlist.txt').read_text()
        if lost or record_stats['lost_records'] or record_stats['sample_records'] != len(events):
            raise RuntimeError('Lost scheduler events or event count mismatch')
        if '# clockid: monotonic (1)' not in header or not all('clockid: 1' in row for row in evlist.splitlines() if ': type:' in row):
            raise RuntimeError('Unexpected perf event clock')
        hist_pattern = re.compile(r'^\s*\d+\.\d+\s+\[\d+\].*?\[' + str(metadata['main_tid'])
                                  + r'(?:/\d+)?\]\s+\S+\s+\S+\s+(\d+\.\d+)\s+\S+\s*$')
        hist = [int(Decimal(m[1])*1_000_000) for line in (reports/'timehist.txt').read_text().splitlines()
                if (m := hist_pattern.match(line))]
        runtime = sum(right-left for left,right,state in intervals if state=='on_cpu')
        difference = abs(runtime-sum(hist))
        if not hist or difference > len(hist)*1000:
            raise RuntimeError('Independent timehist runtime differs beyond display rounding')
        stages = {name:dict(wall_ns=0,on_cpu=0,runnable=0,blocked=0,unknown=0) for name in names}
        for row in timeline:
            for index,name in enumerate(names):
                begin,end = row[index]*1000-offset,row[index+1]*1000-offset
                part = classified(intervals,starts,begin,end)
                stages[name]['wall_ns'] += end-begin
                for key,value in part.items():
                    stages[name][key] += value
        if any(row['unknown'] for row in stages.values()):
            raise RuntimeError('Unclassified scheduler time in measured frames')
        summary.update(scheduler_event_count=len(events), reported_lost=0,
                       clock_offset_range_ns=metadata['offset_high_ns']-metadata['offset_low_ns'],
                       stage_scheduler_totals=stages, timehist_rows=len(hist),
                       timehist_runtime_difference_ns=difference)
    previous_under = 0
    for write_index,write in enumerate(writes):
        if write[6] == previous_under:
            continue
        delta = write[6]-previous_under
        previous_under = write[6]
        source_time = write[0]
        candidates = [i for i,row in enumerate(timeline) if row[0] <= source_time <= row[-1]]
        if len(candidates) != 1 or write_index == 0:
            raise RuntimeError('Cannot locate underrun observation in a measurement frame')
        frame = candidates[0]
        begin_us,end_us = writes[write_index-1][1],write[0]
        event = dict(frame=frame+1, underrun_delta=delta, underrun_total=write[6],
            write_index=write_index, accepted_pcm_frame=write[7],
            previous_write_end_us=begin_us, observation_write_start_us=end_us,
            supply_interval_us=end_us-begin_us, requested=write[2],queued=write[5],
            current_frame_stage_us=dict(zip(names,frames[frame][:5])), stage_windows=[])
        anchor = write[7]+write[3]+512
        needle = expected[anchor:anchor+128].tobytes()
        anchor_results=[]
        for channel in (0,1):
            haystack=captured[:,channel].tobytes()
            hits=[]
            at=haystack.find(needle)
            while at>=0:
                if at%2==0:
                    hits.append(at//2)
                at=haystack.find(needle,at+1)
            if len(hits)==1 and len(needle)==256 and pcm.np.any(expected[anchor:anchor+128]):
                origin=audio[channel].get('offset_frames')
                anchor_results.append(dict(unique=True,source_anchor_frame=anchor,
                    captured_anchor_frame=hits[0], cumulative_shift_frames=None if origin is None else hits[0]-anchor-origin))
            else:
                anchor_results.append(dict(unique=False,hits=len(hits)))
        event['post_refill_anchor']=anchor_results
        lookback=max(0,frame-31)
        event['previous_31_plus_current'] = dict(first_frame=lookback+1,last_frame=frame+1,
            wall_to_observation_us=end_us-timeline[lookback][0],
            prior_complete_frames_total_us=sum(row[5] for row in frames[lookback:frame]),
            prior_complete_frames_budget_us=(frame-lookback)*16637,
            queued_before_previous_write=writes[write_index-1][5])
        if intervals is not None:
            begin,end=begin_us*1000-offset,end_us*1000-offset
            event['scheduler'] = classified(intervals,starts,begin,end)
            event['lookback_scheduler'] = classified(intervals,starts,timeline[lookback][0]*1000-offset,end)
            for row_index,row in enumerate(timeline):
                if row[-1] < begin_us or row[0] > end_us:
                    continue
                for index,name in enumerate(names):
                    left,right=max(begin_us,row[index]),min(end_us,row[index+1])
                    if right > left:
                        event['stage_windows'].append(dict(frame=row_index+1,stage=name,wall_ns=(right-left)*1000,
                            **classified(intervals,starts,left*1000-offset,right*1000-offset)))
            event['between_snapshot_windows_ns']=(end_us-begin_us)*1000-sum(p['wall_ns'] for p in event['stage_windows'])
        summary['underrun_events'].append(event)
    if previous_under != counters['underruns']:
        raise RuntimeError('Underrun counter increased after the last observed write; separate tail analysis is required')
    return summary


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('campaign',type=Path)
    parser.add_argument('--output',type=Path,
                        help='new JSON file outside the saved campaign; default keeps the legacy in-folder output')
    args=parser.parse_args()
    if args.output and args.output.resolve().is_relative_to(args.campaign.resolve()):
        parser.error('explicit output must be outside saved input data')
    if args.output and args.output.exists():
        parser.error('explicit output already exists; choose a new file')
    metadata=[json.loads((args.campaign/label/'run-result.json').read_text())
              for label in ('1-A','2-B','3-B','4-A')]
    common=set.intersection(*(set(row['fixed_inputs']) for row in metadata))
    if not common or any(len({row['fixed_inputs'][path] for row in metadata})!=1 for path in common):
        raise RuntimeError('Shared runtime/tool/include inputs differ across runs')
    if any(row['before']!=metadata[0]['before'] or row['after']!=metadata[0]['before'] for row in metadata):
        raise RuntimeError('Sink/volume state differs across the campaign')
    sched=load_module('scheduler_tools','analyze-perf-sched-preflight.py')
    pcm=load_module('pcm_tools','analyze-linux-native-audio.py')
    results=[analyze_run(args.campaign,label,sched,pcm) for label in ('1-A','2-B','3-B','4-A')]
    result=dict(runs=results, structural_audit_passed=True, common_fixed_input_count=len(common),
        limitation='Four runs do not establish a causal perf effect. PCM monitor raw has no packet timestamps. Underrun locations are counter-observation frames, not exact device-empty timestamps.')
    if args.output:
        with args.output.open('x') as output:
            json.dump(result,output,indent=2)
    else:
        (args.campaign/'campaign-analysis.json').write_text(json.dumps(result,indent=2))
    print(json.dumps(dict(structural_audit_passed=True,runs=[{k:v for k,v in row.items()
        if k not in ('underrun_events','stage_scheduler_totals')} for row in results]),indent=2))


if __name__=='__main__':
    main()
