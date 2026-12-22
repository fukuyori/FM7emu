"""Run serial comparison checks and retain full logs. FM7emu (MIT)."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
from native_bus_contract import compare_trace_contract

root = Path(__file__).resolve().parents[1]
base = root / 'build' / 'native-audio-compare'
runtime = shutil.which('sigma')
if not runtime:
    raise SystemExit('sigma was not found on PATH')
result = {'runtime': runtime, 'tests': {}, 'comparisons': {}}
for variant in ('forth', 'native'):
    work = base / variant
    result['tests'][variant] = {}
    tests = ['tests/fm-integration.fs', 'tests/keypad-joystick.fs',
             'prototypes/native-audio/mixer-check.fs', 'prototypes/native-audio/bus-trace.fs']
    if variant == 'native':
        tests += ['prototypes/native-audio/recovery-check.fs', 'prototypes/native-audio/guard-check.fs',
                  'prototypes/native-audio/timing-check.fs', 'prototypes/native-audio/ring-check.fs',
                  'prototypes/native-audio/lifetime-check.fs', 'prototypes/native-audio/entry-check.fs',
                  'prototypes/native-audio/allocation-check.fs',
                  'prototypes/native-audio/phase0-check.fs',
                  'prototypes/native-audio/ssg-period-check.fs']
    for test in tests:
        run = subprocess.run([runtime, test], cwd=work, capture_output=True, timeout=120)
        name = Path(test).stem
        (work / (name + '.log')).write_bytes(run.stdout)
        (work / (name + '.err')).write_bytes(run.stderr)
        success = run.returncode == 0 and (b'failed 0' in run.stdout if name != 'bus-trace' else not run.stderr)
        result['tests'][variant][test] = {'exit': run.returncode, 'ok': success}
        print(variant, test, 'ok' if success else 'FAIL', flush=True)
for filename in ('base.pcm', 'bus-trace.log'):
    a = (base / 'forth' / filename).read_bytes()
    b = (base / 'native' / filename).read_bytes()
    result['comparisons'][filename] = {'equal': a == b, 'forth_bytes': len(a), 'native_bytes': len(b),
                                      'forth_sha256': hashlib.sha256(a).hexdigest(),
                                      'native_sha256': hashlib.sha256(b).hexdigest()}
    print(filename, 'equal' if a == b else 'DIFFERENT', flush=True)
result['bus_contract'] = compare_trace_contract(base / 'forth/bus-trace.log', base / 'native/bus-trace.log')
print('bus timing contracts', 'ok' if result['bus_contract']['ok'] else 'FAIL', flush=True)
(base / 'checks.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
if not all(x['ok'] for tests in result['tests'].values() for x in tests.values()):
    raise SystemExit(1)
if not result['comparisons']['base.pcm']['equal'] or not result['bus_contract']['ok']:
    raise SystemExit(1)
