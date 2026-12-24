#!/usr/bin/env python3
"""Run one existing 600-frame audio capture with RDP disconnected. MIT.

Run as the normal Linux desktop user over SSH. No perf, reconnection, retries,
system settings or application changes are performed.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path
import subprocess
import sys
import time


def connections(port):
    return subprocess.check_output(
        ['ss', '-Htn', 'state', 'established', 'sport', '=', ':' + str(port)],
        text=True).splitlines()


def load_runner(package):
    spec = importlib.util.spec_from_file_location('existing_capture', package/'run-perf-sched-bench.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--package', type=Path, required=True, help='existing, frozen IRQ package')
    parser.add_argument('--baseline', type=Path, required=True, help='saved connected run-result.json')
    parser.add_argument('--output', type=Path, required=True, help='new, private directory; never reused')
    parser.add_argument('--port', type=int, default=3390, help='RDP listener port (default: 3390)')
    args = parser.parse_args()
    if os.getuid() == 0 or not 1 <= args.port <= 65535:
        parser.error('use the desktop user and a valid TCP port')
    package, output = args.package.resolve(), args.output.resolve()
    baseline = json.loads(args.baseline.read_text())
    if not baseline.get('passed') or baseline.get('frames') != 600:
        parser.error('baseline must be a successful 600-frame run')
    prepared = package/'prepared'
    subprocess.run([sys.executable, str(package/'check-perf-irq-ready.py'),
                    '--prepared', str(prepared), '--package', str(package)], check=True)
    runner = load_runner(package)
    env = runner.desktop_environment()
    runner.check_idle(env)
    state = runner.sink_state(env)
    if state != baseline['before'] or baseline['after'] != state:
        parser.error('sink/volume/mute differs from the saved connected baseline')
    if connections(args.port):
        parser.error('RDP is connected; no measurement started')
    output.mkdir(parents=True, exist_ok=False)
    report = dict(port=args.port, frames=600, perf=False, attempts=1,
                  baseline=str(args.baseline.resolve()), before=state,
                  rdp_connections_before=[], started_realtime_ns=time.time_ns(),
                  wrapper_sha256=hashlib.sha256(Path(__file__).read_bytes()).hexdigest(),
                  limitation='RDP connection state is checked at endpoints, not continuously. '
                             'One new run versus historical runs is not a causal estimate.')
    try:
        with (output/'capture.stdout').open('x') as stdout, (output/'capture.stderr').open('x') as stderr:
            done = subprocess.run([sys.executable, str(package/'run-perf-sched-bench.py'),
                '--prepared', str(prepared), '--output', str(output/'1-disconnected'),
                '--condition', 'A', '--frames', '600'], stdout=stdout, stderr=stderr)
        report['exit'] = done.returncode
        report['rdp_connections_after'] = connections(args.port)
        report['after'] = runner.sink_state(env)
        result = json.loads((output/'1-disconnected/run-result.json').read_text())
        report['passed'] = bool(done.returncode == 0 and result['passed']
            and not report['rdp_connections_after'] and report['after'] == state)
    except BaseException as error:
        report.update(passed=False, error=repr(error))
    finally:
        report['ended_realtime_ns'] = time.time_ns()
        (output/'disconnected-result.json').write_text(json.dumps(report, indent=2))
    print(json.dumps(report, indent=2))
    return 0 if report.get('passed') else 1


if __name__ == '__main__':
    raise SystemExit(main())
