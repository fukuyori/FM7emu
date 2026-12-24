#!/usr/bin/env python3
"""Read-only integrity gate for the dedicated IRQ capture package. MIT."""
import argparse
import hashlib
import json
from pathlib import Path
import platform


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check(prepared, package):
    prepared, package = prepared.resolve(), package.resolve()
    ready = json.loads((package/'ready-inputs.json').read_text())
    if prepared != Path(ready['prepared']).resolve() or platform.release() != ready['kernel_release']:
        raise ValueError('Prepared path or kernel changed; prepare a new gate before recording')
    if digest(prepared/'gate-result.json') != ready['gate_sha256']:
        raise ValueError('Saved gate changed')
    gate = json.loads((prepared/'gate-result.json').read_text())
    if not gate['passed'] or not gate['fixed_unchanged'] or not gate['fixed_inputs']:
        raise ValueError('Saved gate failed or has no fixed inputs')
    runtime = Path('/usr/bin/sigma')
    if (str(runtime.resolve()) != ready['runtime_resolved'] or digest(runtime) != ready['runtime_sha256']
            or gate['fixed_inputs'].get(str(runtime.resolve())) != ready['runtime_sha256']):
        raise ValueError('Runtime invocation no longer matches the saved gate')
    for name, expected in gate['fixed_inputs'].items():
        path = Path(name)
        if not path.is_file() or digest(path) != expected:
            raise ValueError('Saved gate input changed: '+name)
    for name, expected in ready['package_files'].items():
        if Path(name).name != name or digest(package/name) != expected:
            raise ValueError('Package input changed: '+name)
    print('IRQ-PACKAGE-READY fixed-inputs='+str(len(gate['fixed_inputs']))+
          ' package-files='+str(len(ready['package_files'])))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--prepared', type=Path, required=True)
    parser.add_argument('--package', type=Path, required=True)
    args = parser.parse_args()
    check(args.prepared, args.package)
