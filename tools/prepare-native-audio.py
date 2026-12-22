"""Prepare isolated Forth/native comparison copies. FM7emu (MIT)."""
from pathlib import Path
import hashlib
import json
import shutil
import argparse

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--with-media', action='store_true', help='copy private ROM/media inputs for integration tests')
args = parser.parse_args()

root = Path(__file__).resolve().parents[1]
destination = root / 'build' / 'native-audio-compare'
destination.mkdir(parents=True, exist_ok=True)
hashes = {}
for variant in ('forth', 'native'):
    target = destination / variant
    folders = ['src', 'tests', 'licenses', 'prototypes', 'tools']
    if args.with_media:
        folders += ['roms', 'disks']
    for folder in folders:
        if (root / folder).exists():
            shutil.copytree(root / folder, target / folder, dirs_exist_ok=True,
                            ignore=shutil.ignore_patterns('__pycache__'))
    (target / 'build').mkdir(exist_ok=True)
    if variant == 'native':
        for filename in ('fm-card.fs', 'synth.fs'):
            shutil.copyfile(root / 'prototypes/native-audio' / filename, target / 'src' / filename)
    launcher = root / ('prototypes/native-audio/play.fs' if variant == 'native' else 'play.fs')
    shutil.copyfile(launcher, target / 'play.fs')
    hashes[variant] = {
        p.relative_to(target).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
        for p in sorted((target / 'src').rglob('*')) if p.is_file()
    }
(destination / 'sources.json').write_text(json.dumps(hashes, indent=2), encoding='utf-8')
print(destination)
