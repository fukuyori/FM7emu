"""Summarize a recorded live ABBA; no acceptance threshold. MIT."""
from pathlib import Path
import argparse
import csv
import json
import statistics

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('directory', type=Path)
args = parser.parse_args()
manifest = json.loads((args.directory / 'results.json').read_text(encoding='utf-8'))
summary = []
for index, run in enumerate(manifest['runs'], 1):
    text = (args.directory / f"{index}-{run['variant']}.log").read_text(encoding='utf-8')
    header = 'cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted'
    assert text.count(header) == 1
    rows = list(csv.DictReader(text.split(header, 1)[1].lstrip().splitlines(), fieldnames=header.split(',')))
    rows = [{k: int(v.strip()) for k, v in row.items()} for row in rows]
    assert run['exit'] == 0 and run['inputs_unchanged'] and len(rows) == manifest['frames']
    assert all(row['emitted'] >= (rows[i-1]['emitted'] if i else 0) for i, row in enumerate(rows))
    assert rows[-1]['emitted'] == run['result']['emitted']
    metrics = {}
    for key in header.split(',')[:-1]:
        data = sorted(row[key] for row in rows)
        metrics[key] = {'mean': statistics.mean(data), 'median': statistics.median(data),
                        'p99': data[min(len(data)-1, int(len(data)*0.99))], 'max': max(data)}
    summary.append({'run': index, **run, 'metrics': metrics})
averages = {}
for variant in ('forth', 'native'):
    runs = [x for x in summary if x['variant'] == variant]
    assert len(runs) == 2
    averages[variant] = {key: statistics.mean(r['metrics'][key]['mean'] for r in runs)
                         for key in ('cpu_us', 'gen_us', 'flush_us', 'show_us', 'total_us')}
    averages[variant]['process_cpu_seconds'] = statistics.mean(r['process_cpu_seconds'] for r in runs)
change = {key: (averages['native'][key]/averages['forth'][key]-1)*100 for key in averages['forth']}
result = {'runs': summary, 'paired_means': averages, 'native_change_percent': change,
          'limits': manifest.get('platform', 'Unspecified platform') + ', this workload and monitoring only; actual output waveform and listening not captured. '
                    'Process CPU includes startup and 180 warmup frames; per-frame timings exclude warmup. '
                    'Unix RUSAGE_CHILDREN may also include descendants waited by Sigma; Windows uses GetProcessTimes. '
                    'CPU span includes any guest-triggered SOUND-SYNC; gen_us is final frame synthesis only.'}
(args.directory / 'analysis.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
print(json.dumps({'paired_means': averages, 'native_change_percent': change}, indent=2))
