"""Build Sigma Storm for the FM77AV. Run from the root of FM7emu.

    python -B examples/sigma-storm/build.py [disk image]

The Forth system comes from roms/forth-sigma/os9/forth. Its copy in build/sigma-storm gets this
folder's engine in place of the one of STAR BREAKER; nothing there is changed.
"""
from pathlib import Path
import os
import shutil
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
OUT = ROOT / 'build/sigma-storm'
sys.path[:0] = [str(HERE), str(ROOT / 'roms/forth-sigma/tools/os9'), str(ROOT / 'roms/forth-sigma/tools/os9/fm7'), str(ROOT / 'roms/forth-sigma/tools/os9/fm7/fm')]
import art
import data
import disk
import table

FILES = ('stage', 'score', 'game')


def assemble(source, name, *options):
    target = OUT / name
    subprocess.run([str(disk.ASSEMBLER), '--6809', '--format=raw', '--pragma=autobranchlength',
                    f'--list={target}.lst', f'--map={target}.map', f'--output={target}', *options, Path(source).as_posix()], check=True)
    return target.read_bytes()


def save_system(path):
    """Load the sources on the emulated FM77AV and let SFORTH keep the result."""
    lines = ['MODEL fm77av20ex', f'DISK 0 "{path.as_posix()}"', 'RESET', 'TIMEOUT 60000', 'WAIT "OK"']
    for name in FILES:
        for word in ('LOAD', name.upper(), 'EXEC'):
            lines += [f'KEY {c}' for c in word] + ['KEY SPACE']
        lines[-1] = 'KEY ENTER'
        lines += [f'WAIT "{name.upper()} READY"', 'SLEEP 250']
    lines += [f'KEY {c}' for c in 'SFORTH'] + ['KEY SPACE'] + [f'KEY {c}' for c in 'STORM'] + ['KEY ENTER']
    script, run = OUT / 'save.boot', OUT / 'save.fs'
    script.write_text('\n'.join(lines) + '\n')
    run.write_text('''INCLUDE src/player.fs
ALSO GRAPHICS ALSO AUDIO ALSO EXTENSION ALSO FM7 DEFINITIONS
: go FM-ENGINE-ENTRY PLAYER-ARGS BOOT-PREFLIGHT BOOT-LOAD-ROMS PLAYER-DISKS-OPEN FM7-POWER
 HOST-KEYS-RESET BOOT-BEGIN BOOT-PUMP PLAYER-REBASE
 BEGIN PLAYER-STOP @ 0= WHILE
  0 DISK-INSERTED? IF 0 DISK-WRITABLE? 0= IF TRUE 0 DISK-WRITE-ENABLE THEN THEN
  MACHINE-FRAME TYPE-FEED 1 BOOT-FRAMES +! BOOT-PUMP BOOT-FRAME-LIMIT
 REPEAT PLAYER-DISKS-EXPORT PLAYER-FINAL-CLEANUP CONSOLE-DUMP ; go BYE
''')
    log = subprocess.run(['sigma', str(run), '--headless', '--script', str(script), '--frames', '2400'],
                         capture_output=True, text=True, errors='replace')
    saved = path.read_bytes()[disk.offset(1018):][:64]
    if log.returncode or saved[:8] != b'SFORTH01' or not saved[32:].startswith(b'STORM\0'):
        raise SystemExit('SFORTH failed\n' + log.stdout[-2500:] + log.stderr[-800:])
    print('saved dictionary', int.from_bytes(saved[10:12], 'big') - 0x9C00, '/ 12288')


def main():
    os.chdir(ROOT)
    tree = OUT / 'roms/forth-sigma/os9/forth'
    if tree.exists():
        shutil.rmtree(tree)
    shutil.copytree('roms/forth-sigma/os9/forth', tree)
    fm = tree / 'fm7/fm'
    expansion, text = data.build()
    font = [v << 2 for ch in range(32, 91) for v in art.font.get(chr(ch), [0] * 7)]
    text += 'av_font equ *\n' + ''.join('        fcb ' + ','.join(map(str, font[i:i + 14])) + '\n'
                                       for i in range(0, len(font), 14))
    (fm / 'storm.inc').write_text(text)
    shutil.copy(HERE / 'engine.asm', fm / 'av.asm')
    shutil.copy(HERE / 'engine.def', fm / 'av.def')
    os.chdir(OUT)
    table.generate(True, True, True)
    raw = assemble(tree / 'forth.asm', 'storm', '--define=FMPLUS=1', '--define=FM7BOOT=1', '--define=FORTHEX=1')
    print('payload', len(raw), '/ 24064')
    assert len(raw) <= 24064
    loader = assemble(fm / 'loader.asm', 'boot', f'--define=BLOCKS={(len(raw) + 255) // 256}')
    os.chdir(ROOT)
    image = disk.image(b'\0')
    image[:9] = b'STORM    '

    def put(start, block):
        for i in range(0, len(block), 256):
            at = disk.offset(start + i // 256)
            part = block[i:i + 256]
            image[at:at + len(part)] = part
    put(0, loader)
    put(2, raw)
    put(1024, expansion)
    for i, name in enumerate(FILES):
        body = (HERE / f'{name}.fs').read_text(encoding='ascii').replace('\n', '\r').encode()
        assert 0 < len(body) <= 4096 and max(map(len, body.splitlines())) <= 80, (name, len(body))
        head = struct.pack('>B24scHH', len(name), name.upper().encode(), b'F', len(body), sum(body) & 65535)
        at = disk.offset(97) + 32 * i
        image[at:at + 32] = head + sum(head).to_bytes(2, 'big')
        put(106 + 16 * i, body)
        print(name, len(body), '/ 4096')
    target = Path(sys.argv[1]) if len(sys.argv) > 1 else OUT / 'sigma-storm.d88'
    draft = OUT / 'source.d88'
    draft.write_bytes(image)
    save_system(draft)
    target.write_bytes(draft.read_bytes())
    print(target)


if __name__ == '__main__':
    main()
