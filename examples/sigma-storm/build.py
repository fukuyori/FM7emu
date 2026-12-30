"""Build Sigma Storm for the FM77AV. Run from the root of FM7emu.

    python -B examples/sigma-storm/build.py [disk image]

The Forth system comes from os9/forth. Its copy in build/sigma-storm gets this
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
sys.path[:0] = [str(HERE), str(ROOT / 'tools/os9'), str(ROOT / 'tools/os9/fm7'), str(ROOT / 'tools/os9/fm7/fm')]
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


def main():
    os.chdir(ROOT)
    tree = OUT / 'os9/forth'
    if tree.exists():
        shutil.rmtree(tree)
    shutil.copytree('os9/forth', tree)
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
    target.write_bytes(image)
    print(target)


if __name__ == '__main__':
    main()
