#!/usr/bin/env python3
"""Reduce perf's raw record dump to counts without retaining its large hex dump. MIT."""
from collections import Counter
import json
import re
import sys

counts = Counter()
lines = 0
for line in sys.stdin:
    lines += 1
    match = re.search(r'\bPERF_RECORD_([A-Z0-9_]+)\b', line)
    if match:
        counts[match[1]] += 1
print(json.dumps(dict(record_types=dict(counts), raw_lines=lines,
                      sample_records=counts['SAMPLE'],
                      lost_records=counts['LOST']+counts['LOST_SAMPLES']), indent=2))
