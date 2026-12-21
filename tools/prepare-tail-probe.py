#!/usr/bin/env python3
"""Prepare private control/timed copies of the saved phases diagnostic (MIT)."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

DECLARATIONS = '''VARIABLE TP-BEGIN VARIABLE TP-GEN-US VARIABLE TP-FLUSH-US
VARIABLE TP-BEGIN-INDEX VARIABLE TP-CPU-SAMPLES
'''
SPLIT = ''' UTIME DROP TP-BEGIN ! MACHINE-CYCLES @ SYNTH-TO
 UTIME DROP TP-BEGIN @ - TP-GEN-US !
 UTIME DROP TP-BEGIN ! SYNTH-FLUSH
 UTIME DROP TP-BEGIN @ - TP-FLUSH-US ! 1 MACHINE-FRAMES +! ;'''
ROWS = '''
1200 CONSTANT TP-MAX-ROWS
CREATE TP-ROWS TP-MAX-ROWS 10 * CELLS ALLOT VARIABLE TP-COUNT
: TP-RECORD { | row -- }
 TP-COUNT @ TP-MAX-ROWS >= ABORT" tail probe rows overflow"
 TP-ROWS TP-COUNT @ 10 * CELLS + TO row
 MACHINE-FRAMES @ row ! SYNTH-INDEX @ row CELL+ !
 TP-CPU-SAMPLES @ row 2 CELLS + !
 SYNTH-INDEX @ TP-BEGIN-INDEX @ - row 3 CELLS + !
 TP-GEN-US @ row 4 CELLS + ! TP-FLUSH-US @ row 5 CELLS + !
 PH-CPU-US @ row 6 CELLS + ! PH-SHOW-US @ row 7 CELLS + !
 PH-PACE-US @ row 8 CELLS + ! PH-WRITE-US @ row 9 CELLS + !
 1 TP-COUNT +! ;
: TP-REPORT ( -- )
 TP-COUNT @ 0 DO ." TAIL " TP-ROWS I 10 * CELLS +
  10 0 DO DUP I CELLS + @ . LOOP DROP CR LOOP ;
'''
GATE = '''INCLUDE phase-definitions.fs
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
INCLUDE codec.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE TG-FID VARIABLE TG-SAMPLES
CREATE TG-STATE PT-STATE-BYTES ALLOT
: TG-SINK { data count -- }
 count TG-SAMPLES +! data count 2* TG-FID @ WRITE-FILE THROW ;
: TG-SAVE { address bytes name length | fid -- }
 name length W/O BIN CREATE-FILE THROW TO fid
 address bytes fid WRITE-FILE THROW fid CLOSE-FILE THROW ;
: TG-RUN ( -- )
 TRUE PLAYER-HEADLESS ! TRUE PLAYER-MUTED !
 S" gate.pcm" W/O BIN CREATE-FILE THROW TG-FID !
 ['] TG-SINK IS SYNTH-SINK 0 TG-SAMPLES !
 600 MACHINE-RUN TG-FID @ CLOSE-FILE THROW
 TG-STATE PT-ENCODE TG-STATE PT-STATE-BYTES S" gate.state" TG-SAVE
 ." gate-samples=" TG-SAMPLES @ . ." synth-index=" SYNTH-INDEX @ . CR ;
TG-RUN BYE
'''
CLOCK = '''REQUIRE-EXTENSION
: TC-EMPTY ( count -- ) 0 DO LOOP ;
: TC-TIME ( count -- ) 0 DO UTIME 2DROP LOOP ;
: TC-RUN { | begin elapsed -- }
 4 0 DO
 UTIME DROP TO begin 100000 TC-EMPTY UTIME DROP begin - TO elapsed
 ." empty-us=" elapsed . CR
 UTIME DROP TO begin 100000 TC-TIME UTIME DROP begin - TO elapsed
 ." clock-us=" elapsed . CR
 LOOP ;
TC-RUN BYE
'''


def replace_once(text, old, new):
    if text.count(old) != 1:
        raise ValueError('diagnostic layout differs at: ' + old[:70])
    return text.replace(old, new)


def prepare(base, output, roms, codec):
    base, output, roms, codec = [p.resolve() for p in (base, output, roms, codec)]
    if output == base or output.is_relative_to(base):
        raise ValueError('probe output must be outside the fixed base diagnostic')
    if output == roms or output.is_relative_to(roms):
        raise ValueError('probe output must be outside the ROM directory')
    if not (roms / 'fm7').is_dir():
        raise ValueError('existing ROM directory unavailable')
    phases = (base / 'phases.fs').read_text()
    if phases.count('ALSO AUDIO ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS') != 1:
        raise ValueError('phase definitions search order differs')
    synth = (base / 'src/synth.fs').read_text()
    frame_definition = ': SYNTH-FRAME ( elapsed-cpu-cycles -- ) SYNTH-TO SYNTH-FLUSH ;'
    if synth.count(frame_definition) != 1:
        raise ValueError('SYNTH-FRAME differs from the expected TO/FLUSH sequence')
    machine = (base / 'src/machine.fs').read_text()
    machine = replace_once(machine, ': MACHINE-FRAME ( -- ) UTIME DROP PH-BEGIN !',
                           DECLARATIONS + ': MACHINE-FRAME ( -- ) SYNTH-INDEX @ TP-BEGIN-INDEX ! UTIME DROP PH-BEGIN !')
    machine = replace_once(machine, 'PH-BEGIN @ - PH-CPU-US !\n',
                           'PH-BEGIN @ - PH-CPU-US !\n SYNTH-INDEX @ TP-BEGIN-INDEX @ - TP-CPU-SAMPLES !\n')
    tail = ' MACHINE-CYCLES @ SYNTH-FRAME 1 MACHINE-FRAMES +! ;'
    if machine.count(tail) != 1:
        raise ValueError('cannot locate original tail call')
    timed = machine.replace(tail, SPLIT)
    phases = replace_once(phases, ': F48-RUN { frames -- }', ROWS + '\n: F48-RUN { frames -- }')
    phases = replace_once(phases, 'MACHINE-FRAME PH-SHOW PH-PACE', 'MACHINE-FRAME PH-SHOW PH-PACE TP-RECORD')
    phases = replace_once(phases, ' frames F48-RUN BLOCK-REPORT',
                          ' frames 1 TP-MAX-ROWS 1+ WITHIN 0= ABORT" probe frame bound"\n 0 TP-COUNT ! frames F48-RUN BLOCK-REPORT')
    phases = replace_once(phases, ' AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;',
                          ' AUDIO-CLOSE PLAYER-WINDOW-CLOSE TP-REPORT ;')
    definitions = replace_once(phases, 'GH-MAIN BYE', '')
    output.mkdir(parents=True, exist_ok=False)
    inputs = [base / 'phases.fs', *sorted((base / 'src').rglob('*')), codec]
    manifest = dict(inputs={str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in inputs if p.is_file()},
                    roms=str(roms), policy='only private copies; frame-level clocks, no per-sample clock; no product edits')
    for name, source in (('control', machine), ('timed', timed)):
        case = output / name
        shutil.copytree(base / 'src', case / 'src')
        (case / 'src/machine.fs').write_text(source)
        (case / 'phases.fs').write_text(phases)
        (case / 'phase-definitions.fs').write_text(definitions)
        (case / 'gate.fs').write_text(GATE)
        shutil.copyfile(codec, case / 'codec.fs')
        (case / 'roms').symlink_to(roms, target_is_directory=True)
        (case / 'build').mkdir()
    (output / 'clock-cost.fs').write_text(CLOCK)
    (output / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    print(output)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for option in ('base', 'output', 'roms', 'codec'):
        parser.add_argument('--' + option, type=Path, required=True)
    args = parser.parse_args()
    prepare(args.base, args.output, args.roms, args.codec)
