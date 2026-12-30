"""Run Sigma Storm without a window, record its state and take pictures.

    python -B examples/sigma-storm/check.py NAME FRAMES EVERY [KEY=WAIT ...] [cell:value ...]

Pictures are taken every EVERY fields. A KEY is typed WAIT ms after the one before.
A cell of the game (time, nextw, demo, power, lives, boss) is set when the stage starts;
hp:N sets the strength of the boss when it arrives.
profile:N samples the program counter in phase N and lists where the time goes.
Needs sigma and the ROMs in roms/fm77av.
"""
from pathlib import Path
import subprocess
import sys

OUT = Path('build/sigma-storm')
RUN = r'''INCLUDE src/player.fs
ALSO GRAPHICS ALSO AUDIO ALSO EXTENSION ALSO FM7 DEFINITIONS
: screen-text SUB-CPU CPU-RAM CPU-FIELD @ { ram } ram BOOT-SCREEN-DIMS @ + C@ { width }
 25 0 DO ram $C000 + I width * + width 0 DO
 DUP I + C@ DUP 32 127 WITHIN IF EMIT ELSE DROP SPACE THEN LOOP DROP CR LOOP ;
: b MAIN-CPU CPU-RAM CPU-FIELD @ + C@ ;
: w DUP b 256 * SWAP 1+ b + ;
VARIABLE shot
: shoot AV-ANALOG @ 0= IF EXIT THEN BOOT-FRAMES @ EVERY MOD IF EXIT THEN
 1 shot +! shot @ 0 <# # # # [CHAR] s HOLD #> { a u }
 S" DIR" PAD SWAP MOVE a PAD LEN + u MOVE S" .png" PAD LEN + u + SWAP MOVE
 PAD LEN 4 + u + PLAYER-PNG PLAYER-PATH! PLAYER-SAVE-PNG ;
CREATE hist 65536 CELLS ALLOT hist 65536 CELLS ERASE
: tally 1 MAIN-CPU R.PC CPU-FIELD @ 65535 AND CELLS hist + +! ;
: frame VIDEO-LINES 0 DO MACHINE-SLICE I 7 AND 0= $EC24 w PHASED = AND AV-ANALOG @ 0<> AND IF tally THEN LOOP
 MACHINE-CYCLES @ SYNTH-FRAME 1 MACHINE-FRAMES +! ;
: report 65536 0 DO I CELLS hist + @ ?DUP IF ." P " I . . CR THEN LOOP ;
VARIABLE poked VARIABLE armed
: p { v a } MAIN-CPU CPU-RAM CPU-FIELD @ { m } v 256 / m a + C! v 255 AND m a + 1+ C! ;
: pokes AV-ANALOG @ 0= IF EXIT THEN
 poked @ 0= $EC22 w 2 = AND $EC0A w 0<> AND IF 1 poked ! POKES THEN
 armed @ 0= $E838 b 14 = AND IF 1 armed ! HPPOKE THEN ;
: sample AV-ANALOG @ 0= IF EXIT THEN
 ." S " BOOT-FRAMES @ . $EC22 w . $EC24 w . $EC12 w . $EC0E w . $EC14 w . $EC18 w . $EC34 w .
 $EC10 w . $EC2C w . $E402 b DROP $EAC0 $E820 DROP DROP
 0 28 0 DO $E820 I 24 * + b 0<> IF 1+ THEN LOOP . $E838 b . $E842 w . $EB2F b . $EB2E b . $EC30 w . $EB29 b . $EC01 b . $EC03 b . $E702 b . $E704 b . CR ;
: go FM-ENGINE-ENTRY PLAYER-ARGS BOOT-PREFLIGHT BOOT-LOAD-ROMS PLAYER-DISKS-OPEN FM7-POWER
 HOST-KEYS-RESET BOOT-BEGIN AUDIO-OPEN BOOT-PUMP PLAYER-REBASE
 BEGIN PLAYER-STOP @ 0= WHILE frame TYPE-FEED 1 BOOT-FRAMES +! BOOT-PUMP PLAYER-DISKS-SYNC
 pokes shoot sample BOOT-FRAMES @ LAST = IF screen-text report THEN BOOT-FRAME-LIMIT REPEAT ." PC " HEX MAIN-CPU R.PC CPU-FIELD @ . DECIMAL CR PLAYER-FINAL-CLEANUP ; go BYE
'''
# Columns of an S line after the field number.
NAMES = 'time phase shots late score lives boss graze demo entities big hp music row ended clock dirx diry x y'.split()


def boot(keys=()):
    lines = ['MODEL fm77av20ex', 'DISK 0 "disks/sigma-storm.d88"', 'RESET', 'TIMEOUT 60000', 'WAIT "FORTH-SIGMA AV"', 'WAIT "OK"']
    for name in ('STAGE', 'SCORE', 'GAME'):
        for word in ('LOAD', name, 'EXEC'):
            lines += [f'KEY {c}' for c in word] + ['KEY SPACE']
        lines[-1] = 'KEY ENTER'
        if name != 'GAME':
            lines += [f'WAIT "{name} READY"', 'SLEEP 250']
    for key in keys:
        name, wait = key.split('=')
        lines += [f'SLEEP {wait}', f'KEY {name}']
    return '\n'.join(lines) + '\n'


def profile(counts):
    """Share of each routine, from the labels in the assembler's map."""
    labels = []
    for line in (OUT / 'storm.map').read_text().splitlines():
        part = line.split()
        if len(part) == 5 and part[0] == 'Symbol:':
            labels.append((int(part[4], 16), part[1]))
    # Routines called from others and long enough to matter.
    parts = ('vb_poll st_sync mu_step polar aim fire fan ship_go pls_go bul_go hits ent_go lz_go scroll ent_draw '
             'ed_erase big_draw bd_copy star_go pls_draw bul_draw lz_draw snd_step st_edges').split()
    labels = sorted((a, n) for a, n in labels if n in parts)
    first, last = labels[0][0], max(a for a, n in labels if n == 'st_edges')
    total, share = sum(n for _, n in counts), {}
    for pc, n in counts:
        name = 'Forth and the rest'
        if first <= pc < last:
            name = [x for a, x in labels if a <= pc][-1]
        share[name] = share.get(name, 0) + n
    print(', '.join(f'{k} {100 * v / total:.1f}%' for k, v in sorted(share.items(), key=lambda x: -x[1])))


def main():
    name, frames, every, *keys = sys.argv[1:]
    cells = dict(k.split(':') for k in keys if ':' in k)
    keys = [k for k in keys if '=' in k]
    phased = cells.pop('profile', None)
    hp = cells.pop('hp', None)
    where = {'time': 0xEC22, 'nextw': 0xEC28, 'demo': 0xEC2C, 'power': 0xEC06, 'lives': 0xEC18, 'phase': 0xEC24}
    pokes = ' '.join(f'{v} ${where[k]:X} p' for k, v in cells.items())
    folder = OUT / 't' / name
    folder.mkdir(parents=True, exist_ok=True)
    for old in folder.glob('s*.png'):
        old.unlink()
    path = folder.as_posix() + '/'
    (folder / 'run.fs').write_text(RUN.replace('PHASED', phased or '-1').replace('HPPOKE', f'{hp} $E842 p' if hp else '').replace('POKES', pokes).replace('EVERY', every).replace('LAST', str(int(frames) - 1)).replace('DIR"', path + '"').replace('LEN', str(len(path))))
    (folder / 'run.boot').write_text(boot(keys).replace('disks/sigma-storm.d88', (OUT / 'sigma-storm.d88').as_posix()))
    with (folder / 'log.txt').open('wb') as log:
        code = subprocess.call(['sigma', str(folder / 'run.fs'), '--headless', '--model', 'fm77av20ex',
                                '--script', str(folder / 'run.boot'), '--frames', frames], stdout=log, stderr=subprocess.STDOUT)
    text = (folder / 'log.txt').read_text(errors='replace').splitlines()
    rows = [list(map(int, l.split()[1:])) for l in text if l.startswith('S ')]
    print(name, 'exit', code, 'states', len(rows))
    if rows:
        print('last', dict(zip(['field', *NAMES], rows[-1])))
        play = [r for r in rows if r[9]]
        for k in range(0, len(play) - 1, 300):
            part = play[k:k + 301]
            fields = part[-1][0] - part[0][0]
            ticks = sum((b[16] - a[16]) & 255 for a, b in zip(part, part[1:]))
            print(f'steps {part[0][1]}-{part[-1][1]}: {60 * (part[-1][1] - part[0][1]) / max(fields, 1):.1f} a second,'
                  f' shots up to {max(r[3] for r in part)}, clock {ticks} of {fields} fields')
    counts = [tuple(map(int, l.split()[1:])) for l in text if l.startswith('P ')]
    if phased:
        profile(counts)
    print('\n'.join(l for l in text if not l.startswith(('S ', 'P ')) and l.strip())[-1500:])


if __name__ == '__main__':
    main()
