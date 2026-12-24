#!/usr/bin/env python3
"""Read existing capture timing and conservatively bound possible PACE rebases. MIT.

No new recording or scheduler classification. Rebase paths are source-model
inferences from timing intervals, not recorded PLAYER-START variable changes.
"""
import argparse
import importlib.util
import json
from pathlib import Path
import struct


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def possible_rebases(timeline, first_bridge_us, period=16637, include_histories=False):
    # (last reset frame, anchor lower, anchor upper, reset-history).
    # A final UTIME inside PACE lies between the recorded SHOW/PACE boundaries.
    states = [(0, first_bridge_us, timeline[0][0], ())]
    maximum_states = 1
    for frame, row in enumerate(timeline, 1):
        before, after = row[4], row[5]
        following = []
        for last, low, high, history in states:
            delta = (frame-last)*period
            # No reset: due-1000 <= final now <= due+100000.
            left = max(low, before-100000-delta)
            right = min(high, after+1000-delta)
            if left <= right:
                following.append((last, left, right, history))
            # Reset: final now > due+100000, and fresh anchor >= final now.
            left = max(before, low+delta+100001)
            if left <= after:
                following.append((frame, left, after, history+(frame,)))
        states = following
        if not states or len(states) > 100000:
            raise RuntimeError('PACE source model inconsistent or path limit exceeded at frame '+str(frame))
        maximum_states = max(maximum_states, len(states))
    histories = sorted(set(state[3] for state in states))
    required = set(histories[0])
    possible = set()
    for history in histories:
        required.intersection_update(history)
        possible.update(history)
    result = dict(path_count=len(histories), max_paths_in_flight=maximum_states,
                count_min=min(map(len,histories)), count_max=max(map(len,histories)),
                required_frames=sorted(required), possible_frames=sorted(possible),
                assumptions='Same PLAYER-PACE source; no other reset during the benchmark; UTIME does not reverse within a recorded PACE interval. Bounds allow arbitrary scheduling delay inside the interval and do not use an instruction-cost guess.',
                limitation='This is an over-approximation of source-compatible executions, not an observed rebase log.')
    if include_histories:
        result['histories'] = histories
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    helpers = load('existing_capture_analysis', 'analyze-perf-sched-campaign.py')
    pcm = load('existing_pcm_analysis', 'analyze-linux-native-audio.py')
    manifest = json.loads((args.directory/'manifest.json').read_text())
    assert manifest['completed'] and not manifest['perf']
    summaries = []
    for item in manifest['runs']:
        label = item['label']
        folder = args.directory/label
        meta = json.loads((folder/'run-result.json').read_text())
        summary = helpers.analyze_run(args.directory, label, None, pcm)
        rows,writes,_,_ = helpers.read_trace((folder/'child.log').read_text())
        raw = (folder/'work/build/timeline.bin').read_bytes()
        values = struct.unpack('<3600q',raw)
        timeline = [values[i:i+6] for i in range(0,len(values),6)]
        first_bridge_us = meta['bridges'][0]['realtime_before_ns']//1000
        summary['pace_source_model'] = possible_rebases(timeline, first_bridge_us)
        for event in summary['underrun_events']:
            frame = event['frame']-1
            start = max(0,frame-31)
            previous = rows[start:frame]
            event['prior_complete_frame_count'] = len(previous)
            event['prior_compute_show_us'] = sum(sum(row[:4]) for row in previous)
            event['prior_pace_us'] = sum(row[4] for row in previous)
            event['prior_budget_excess_us'] = sum(row[5] for row in previous)-len(previous)*16637
            begin,end = event['previous_write_end_us'], event['observation_write_start_us']
            parts = dict.fromkeys(('cpu','gen','flush','show','pace'),0)
            for times in timeline:
                if times[5] < begin or times[0] > end:
                    continue
                for index,name in enumerate(parts):
                    parts[name] += max(0,min(end,times[index+1])-max(begin,times[index]))
            event['supply_interval_stage_wall_us'] = parts
            event['supply_interval_unassigned_wall_us'] = end-begin-sum(parts.values())
            event['on_unrebased_grid_at_pace_end_us'] = timeline[frame][5]-timeline[0][0]-(frame+1)*16637
        model = summary['pace_source_model']
        observations = [event['frame'] for event in summary['underrun_events']]
        model['observations_on_required_rebase_frame'] = sum(frame in model['required_frames'] for frame in observations)
        model['observations_on_possible_rebase_frame'] = sum(frame in model['possible_frames'] for frame in observations)
        summary['nominal_frame_budget_us'] = 600*16637
        summary['measured_excess_us'] = summary['counters']['elapsed_us']-600*16637
        summary['observed_supply_interval_us'] = [event['supply_interval_us'] for event in summary['underrun_events']]
        summary['prior_31_excess_us'] = [event['prior_budget_excess_us'] for event in summary['underrun_events']]
        summaries.append(summary)
    events = [event for summary in summaries for event in summary['underrun_events']]
    result = dict(runs=summaries, observed_event_count=len(events),
                  prior_budget_excess_us=dict(min=min(event['prior_budget_excess_us'] for event in events),
                                             max=max(event['prior_budget_excess_us'] for event in events)),
                  supply_interval_us=dict(min=min(event['supply_interval_us'] for event in events),
                                          max=max(event['supply_interval_us'] for event in events)),
                  all_post_refill_anchors_unique=all(all(anchor['unique'] for anchor in event['post_refill_anchor']) for event in events),
                  limitation='Timing fields are wall time. No new perf was recorded. Rebase-frame bounds are conditional source-model inferences; raw monitor has no packet timestamps. Correlation does not establish cause.')
    with args.output.open('x') as output:
        output.write(json.dumps(result,indent=2))
    compact = [dict(run=row['run'], underruns=row['counters']['underruns'],
                    rebase_model_count_range=[row['pace_source_model']['count_min'],row['pace_source_model']['count_max']],
                    source_model_paths=row['pace_source_model']['path_count'],
                    measured_excess_us=row['measured_excess_us'],
                    observations=len(row['underrun_events'])) for row in summaries]
    print(json.dumps(dict(observed_event_count=len(events),runs=compact,
                          all_post_refill_anchors_unique=result['all_post_refill_anchors_unique']),indent=2))


if __name__ == '__main__':
    main()
