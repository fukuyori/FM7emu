"""Record full regression outcomes for both isolated trees. FM7emu (MIT)."""
from pathlib import Path
import json
import shutil
import subprocess

root = Path(__file__).resolve().parents[1]
base = root / 'build' / 'native-audio-compare'
runtime = shutil.which('sigma')
results = {}
special = {'audio-task-prototype.fs': b'AUDIO-TASK-PROTOTYPE-OK',
           'proc-audio-reference.fs': b'PROC-AUDIO-REFERENCE-OK',
           'proc-audio.fs': b'PROC-AUDIO-OK', 'proc-binary.fs': b'PROC-BINARY-OK'}
for variant in ('forth', 'native'):
    work = base / variant
    logs = work / 'regression'
    logs.mkdir(exist_ok=True)
    results[variant] = {}
    for test in sorted((work / 'tests').glob('*.fs')):
        if test.name == 'check.fs':
            continue
        try:
            run = subprocess.run([runtime, str(test)], cwd=work, capture_output=True, timeout=180)
            output = run.stdout + run.stderr
            ok = run.returncode == 0 and (b'failed 0' in output or special.get(test.name, b'__none__') in output)
            outcome = {'exit': run.returncode, 'ok': ok}
        except subprocess.TimeoutExpired as exc:
            output = (exc.stdout or b'') + (exc.stderr or b'')
            outcome = {'timeout': True, 'ok': False}
        (logs / (test.stem + '.log')).write_bytes(output)
        results[variant][test.name] = outcome
        (base / 'regression.json').write_text(json.dumps(results, indent=2), encoding='utf-8')
        print(variant, test.name, 'ok' if outcome['ok'] else 'FAIL', flush=True)
for variant, tests in results.items():
    print(variant, sum(t['ok'] for t in tests.values()), '/', len(tests))
if any(not test['ok'] for tests in results.values() for test in tests.values()):
    raise SystemExit(1)
