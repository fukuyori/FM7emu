"""Serial ABBA benchmark with identical source/ROM guards. FM7emu (MIT)."""
from pathlib import Path
import argparse
import ctypes
from ctypes import wintypes
import hashlib
import json
import os
import platform
import re
import shutil
import subprocess
import time

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--frames', type=int, default=18000)
parser.add_argument('--label', required=True)
args = parser.parse_args()
if not 1 <= args.frames <= 18000:
    parser.error('requires 1..18000 frames')
root = Path(__file__).resolve().parents[1]
base = root / 'build' / 'native-audio-compare'
output = base / ('bench-' + args.label)
output.mkdir(exist_ok=False)
runtime = Path(shutil.which('sigma'))
def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def fixed():
    files = [runtime, Path(__file__).resolve()]
    for variant in ('forth', 'native'):
        work = base / variant
        files += [p for folder in ('src', 'roms') for p in sorted((work / folder).rglob('*')) if p.is_file()]
        files += [work / 'prototypes' / 'native-audio' / 'bench.fs']
    return {str(p): digest(p) for p in files}
baseline = fixed()
manifest = {'runtime': str(runtime), 'version': subprocess.check_output([str(runtime), '--version'], text=True).strip(),
            'platform': platform.platform(), 'frames': args.frames, 'order': ['forth', 'native', 'native', 'forth'],
            'monitor': 'parent waits; GetProcessTimes on Windows, RUSAGE_CHILDREN on Unix',
            'inputs': baseline, 'runs': []}
if os.name == 'nt':
    get_times = ctypes.WinDLL('kernel32', use_last_error=True).GetProcessTimes
    get_times.argtypes = [wintypes.HANDLE] + [ctypes.POINTER(wintypes.FILETIME)] * 4
    get_times.restype = wintypes.BOOL
    def cpu_seconds(process):
        values = [wintypes.FILETIME() for _ in range(4)]
        if not get_times(int(process._handle), *(ctypes.byref(v) for v in values)):
            raise ctypes.WinError(ctypes.get_last_error())
        return sum((v.dwHighDateTime << 32) | v.dwLowDateTime for v in values[2:]) / 10000000
else:
    import resource
    def cpu_seconds(process):
        usage = resource.getrusage(resource.RUSAGE_CHILDREN)
        return usage.ru_utime + usage.ru_stime
for index, variant in enumerate(manifest['order'], 1):
    if fixed() != baseline:
        raise RuntimeError('fixed inputs changed before run')
    print('BEGIN', index, variant, flush=True)
    start = time.monotonic()
    previous_cpu = cpu_seconds(None) if os.name != 'nt' else 0
    run = subprocess.Popen([str(runtime), 'prototypes/native-audio/bench.fs', str(args.frames)],
                           cwd=base / variant, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    try:
        stdout, stderr = run.communicate(timeout=max(60, args.frames / 60 + 120))
    except subprocess.TimeoutExpired:
        run.kill()
        stdout, stderr = run.communicate()
        (output / f'{index}-{variant}.log').write_bytes(stdout)
        (output / f'{index}-{variant}.err').write_bytes(stderr)
        raise
    elapsed = time.monotonic() - start
    cpu = cpu_seconds(run) - previous_cpu
    (output / f'{index}-{variant}.log').write_bytes(stdout)
    (output / f'{index}-{variant}.err').write_bytes(stderr)
    text = stdout.decode('utf-8', errors='replace')
    line = next((line for line in text.splitlines() if line.startswith('RESULT ')), '')
    fields = {key: int(value) for key, value in re.findall(r'([\w-]+)=\s*(-?\d+)', line)}
    item = {'variant': variant, 'exit': run.returncode, 'elapsed_seconds': elapsed,
            'process_cpu_seconds': cpu, 'result': fields, 'inputs_unchanged': fixed() == baseline}
    manifest['runs'].append(item)
    (output / 'results.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    print('END', index, variant, item['result'], 'cpu', cpu, flush=True)
    if run.returncode or fields.get('frames') != args.frames or not item['inputs_unchanged']:
        raise RuntimeError('benchmark failed; inspect captured log')
print(output, flush=True)
