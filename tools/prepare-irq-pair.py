#!/usr/bin/env python3
"""Derive a one-shot A/B package from a verified Linux IRQ package. MIT."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys


def verify(folder):
    subprocess.run([sys.executable, '-B', folder/'check-perf-irq-ready.py',
                    '--package', folder, '--prepared', folder/'prepared'], check=True)


def prepare(source, destination):
    ready = json.loads((source/'ready-inputs.json').read_text())
    verify(source)
    edits = {
        'run-perf-irq-campaign.sh': [('four-run', 'two-run', 1)],
        'run-perf-sched-campaign.sh': [
            ('Four bounded runs', 'Two bounded runs', 1),
            ('irq_mode=${2:-}', 'irq_mode=${2:-}\n[[ $# == 2 && $1 == prepared && $irq_mode == --with-irq ]] || exit 2', 1),
            ('for run_condition in A B B A;', 'for run_condition in A B;', 1),
            ('for run_label in 2-B 3-B;', 'for run_label in 2-B;', 1),
            ('all four measured workloads', 'both measured workloads', 1),
            ('Saved four runs', 'Saved two runs', 1)],
        'analyze-perf-sched-campaign.py': [
            ("('1-A','2-B','3-B','4-A')", "('1-A','2-B')", 2),
            ('ABBA capture', 'A/B capture', 1), ('Four runs', 'Two runs', 1)],
        'analyze-perf-irq-campaign.py': [("('2-B', '3-B')", "('2-B',)", 1)]
    }
    files = ready['package_files']
    if not edits.keys() <= files.keys():
        raise ValueError('Missing required package scripts')
    destination.mkdir(mode=0o700)
    (destination/'prepared').symlink_to((source/'prepared').resolve(strict=True))
    for name, digest in files.items():
        data = (source/name).read_bytes()
        if hashlib.sha256(data).hexdigest() != digest:
            raise ValueError('Source changed: '+name)
        for old, new, count in edits.get(name, []):
            if data.count(old.encode()) != count:
                raise ValueError('Unexpected script layout: '+name)
            data = data.replace(old.encode(), new.encode())
        (destination/name).write_bytes(data)
        files[name] = hashlib.sha256(data).hexdigest()
    (destination/'ready-inputs.json').write_text(json.dumps(ready, indent=2))
    verify(destination)
    for path in destination.glob('*.sh'):
        subprocess.run(['bash', '-n', path], check=True)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('destination', type=Path)
    args = parser.parse_args()
    prepare(args.source, args.destination)
