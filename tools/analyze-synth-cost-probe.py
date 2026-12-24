#!/usr/bin/env python3
"""Validate saved component probes against a frozen PCM/state reference. MIT."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import statistics


def analyze(directory, reference):
    data = json.loads((directory/'results.json').read_text())
    frozen = json.loads((reference/'manifest.json').read_text())
    assert data['completed'] and data['fixed_unchanged'] and not data['sigma_after']
    assert data['runtime'] == frozen['runtime'] and data['detail_unit'] == 'nanoseconds'
    assert data['inputs']['/usr/bin/sigma'] in frozen['baseline']['environment']['runtime'].values()
    expected = json.loads((reference/'1-baseline.json').read_text())['blobs']
    assert data['order'] == ['baseline','counted','timed','timed','counted','baseline']
    assert len(data['runs']) == len(data['components'])*6
    summaries = []
    for component in data['components']:
        runs = [row for row in data['runs'] if row['component'] == component]
        assert [row['mode'] for row in runs] == data['order']
        rows = []
        for record in runs:
            assert record['exit_code'] == 0 and not record['forced_deadline'] and not record['owned_group_remaining']
            assert record['inputs_unchanged'] and record['blobs_identical'] and record['main_read_errors'] == 0
            assert not any(key in record for key in ('runner_error','cleanup_error','adopted_cleanup_error'))
            assert all('host' not in sample for sample in record['samples'])
            stem = record['stem']
            blobs = {name:hashlib.sha256((directory/(stem+'-'+name)).read_bytes()).hexdigest() for name in expected}
            assert blobs == expected == record['blobs']
            text = (directory/(stem+'.log')).read_text()
            assert text.count('FIXED-SYNTH-BENCH-OK') == 1
            times = [tuple(map(int,row)) for row in re.findall(r'^TIME (\d+) (\d+)\s*$',text,re.M)]
            details = [tuple(map(int,row)) for row in re.findall(r'^DETAIL (\d+) (\d+) (\d+)\s*$',text,re.M)]
            assert len(times) == len(details) == data['reps']
            assert [row[0] for row in times] == [row[0] for row in details] == list(range(data['reps']))
            total = re.findall(r'^TOTAL reps=(\d+) us=(\d+)\s*$',text,re.M)
            assert len(total) == 1 and tuple(map(int,total[0])) == (len(times),sum(row[1] for row in times))
            calls = {row[1] for row in details}
            assert len(calls) == 1
            assert min(row[1] for row in times) > 0
            assert all(0 <= detail[2] <= timing[1]*1000+1000 for detail,timing in zip(details,times))
            if record['mode'] == 'baseline':
                assert calls == {0} and all(row[2] == 0 for row in details)
            elif record['mode'] == 'counted':
                assert min(calls) > 0 and all(row[2] == 0 for row in details)
            else:
                assert min(calls) > 0 and min(row[2] for row in details) > 0
            rows.append(dict(stem=stem,mode=record['mode'],outer_mean_us=statistics.mean(row[1] for row in times),
                             outer_median_us=statistics.median(row[1] for row in times),
                             component_mean_us=statistics.mean(row[2] for row in details)/1000,
                             calls_per_frame=next(iter(calls)),child_cpu_seconds=record['child_cpu_seconds']))
        modes = {}
        for mode in ('baseline','counted','timed'):
            selected = [row for row in rows if row['mode'] == mode]
            modes[mode] = {field:statistics.mean(row[field] for row in selected)
                           for field in ('outer_mean_us','component_mean_us','child_cpu_seconds')}
        assert len({row['calls_per_frame'] for row in rows if row['mode'] != 'baseline'}) == 1
        baseline = modes['baseline']['outer_mean_us']
        controls = [row['outer_mean_us'] for row in rows if row['mode'] == 'baseline']
        summaries.append(dict(component=component,runs=rows,modes=modes,
                              calls_per_frame=next(row['calls_per_frame'] for row in rows if row['mode']=='timed'),
                              observed_counted_vs_baseline_percent=100*(modes['counted']['outer_mean_us']/baseline-1),
                              observed_timed_vs_baseline_percent=100*(modes['timed']['outer_mean_us']/baseline-1),
                              baseline_spread_percent=100*(max(controls)/min(controls)-1),
                              gross_component_share_percent=100*modes['timed']['component_mean_us']/modes['timed']['outer_mean_us']))
    return dict(validated=True,runtime=data['runtime'],runtime_sha256=data['inputs']['/usr/bin/sigma'],
                measured_runs=len(data['runs']),reps=data['reps'],reference_blobs=expected,components=summaries,
                limitation='One fixed seed. Inner elapsed time includes timestamp/wrapper overhead; controls quantify observed run differences, not a correction formula. Parent renderer includes FM/SSG clock work, so parent/child percentages must not be added. These are wall times, not pure CPU or live underrun causation.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory',type=Path)
    parser.add_argument('--reference',type=Path,required=True,help='frozen earlier fixed-state results with manifest and 1-baseline.json')
    parser.add_argument('--output',type=Path,required=True)
    args = parser.parse_args()
    result = analyze(args.directory,args.reference)
    with args.output.open('x') as output:
        output.write(json.dumps(result,indent=2))
    compact = [{key:row[key] for key in ('component','calls_per_frame','modes','observed_counted_vs_baseline_percent',
                                        'observed_timed_vs_baseline_percent','baseline_spread_percent','gross_component_share_percent')}
               for row in result['components']]
    print(json.dumps(dict(validated=True,measured_runs=result['measured_runs'],components=compact),indent=2))


if __name__ == '__main__':
    main()
