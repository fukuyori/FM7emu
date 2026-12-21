#!/usr/bin/env python3
"""Prepare bounded event-ring variants of the private tail probe (MIT)."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path

spec = importlib.util.spec_from_file_location('tail', Path(__file__).with_name('prepare-tail-probe.py'))
tail = importlib.util.module_from_spec(spec)
spec.loader.exec_module(tail)

EXTRA = '''VARIABLE TP-PENDING VARIABLE TP-GAP-N VARIABLE TP-QUEUE
VARIABLE TP-QUEUE-READS VARIABLE TP-SUPPLY-WALL
'''
RING = '''
18000 CONSTANT TP-MAX-ROWS
14 CONSTANT TP-ROW-CELLS
32 CONSTANT TP-RING-SIZE
128 CONSTANT TP-MAX-EVENTS
TP-ROW-CELLS CELLS TP-RING-SIZE * CONSTANT TP-RING-BYTES
5 TP-ROW-CELLS TP-RING-SIZE * + CONSTANT TP-EVENT-CELLS
TP-EVENT-CELLS CELLS TP-MAX-EVENTS * CONSTANT TP-EVENT-BYTES
CREATE TP-RING-STORAGE TP-RING-BYTES 32 + ALLOT
TP-RING-STORAGE 16 + CONSTANT TP-ROWS
CREATE TP-EVENT-STORAGE TP-EVENT-BYTES 32 + ALLOT
TP-EVENT-STORAGE 16 + CONSTANT TP-EVENTS
CREATE TP-SUMS 6 CELLS ALLOT CREATE TP-MINS 6 CELLS ALLOT CREATE TP-MAXS 6 CELLS ALLOT
VARIABLE TP-COUNT VARIABLE TP-EVENT-N VARIABLE TP-DROPPED
VARIABLE TP-CPU-TOTAL VARIABLE TP-SAMPLE-TOTAL VARIABLE TP-QUEUE-TOTAL
VARIABLE TP-MAX-READS VARIABLE TP-MULTI-FRAMES
: TP-RESET ( -- )
 TP-RING-STORAGE TP-RING-BYTES 32 + $A5 FILL TP-ROWS TP-RING-BYTES ERASE
 TP-EVENT-STORAGE TP-EVENT-BYTES 32 + $A5 FILL TP-EVENTS TP-EVENT-BYTES ERASE
 TP-SUMS 6 CELLS ERASE TP-MINS 6 CELLS ERASE TP-MAXS 6 CELLS ERASE
 0 TP-COUNT ! 0 TP-EVENT-N ! 0 TP-DROPPED ! 0 TP-GAP-N ! 0 TP-PENDING !
 -1 TP-QUEUE ! 0 TP-QUEUE-READS ! 0 TP-SUPPLY-WALL !
 0 TP-CPU-TOTAL ! 0 TP-SAMPLE-TOTAL ! 0 TP-QUEUE-TOTAL ! 0 TP-MAX-READS ! 0 TP-MULTI-FRAMES !
 0 GH-N ! 0 GH-LAST ! 0 GH-EVENT-N ! ;
: TP-GUARDS? ( -- flag )
 TRUE 16 0 DO
  TP-RING-STORAGE I + C@ $A5 = AND TP-ROWS TP-RING-BYTES + I + C@ $A5 = AND
  TP-EVENT-STORAGE I + C@ $A5 = AND TP-EVENTS TP-EVENT-BYTES + I + C@ $A5 = AND
 LOOP ;
: TP-SAVE-EVENT { gap-id | ptr rows first -- }
 TP-EVENT-N @ TP-MAX-EVENTS >= IF 1 TP-DROPPED +! EXIT THEN
 TP-EVENTS TP-EVENT-N @ TP-EVENT-CELLS * CELLS + TO ptr
 TP-COUNT @ TP-RING-SIZE MIN TO rows TP-COUNT @ rows - TO first
 MACHINE-FRAMES @ ptr ! MACHINE-FRAMES @ 1- ptr CELL+ !
 TP-COUNT @ ptr 2 CELLS + ! rows ptr 3 CELLS + ! gap-id ptr 4 CELLS + !
 rows 0 ?DO
  TP-ROWS first I + 31 AND TP-ROW-CELLS * CELLS +
  ptr 5 CELLS + I TP-ROW-CELLS * CELLS + TP-ROW-CELLS CELLS MOVE
 LOOP 1 TP-EVENT-N +! ;
: TP-RECORD { | row value -- }
 TP-ROWS TP-COUNT @ 31 AND TP-ROW-CELLS * CELLS + TO row
 MACHINE-FRAMES @ row ! MACHINE-FRAMES @ 1- row CELL+ !
 SYNTH-INDEX @ row 2 CELLS + ! TP-CPU-SAMPLES @ row 3 CELLS + !
 SYNTH-INDEX @ TP-BEGIN-INDEX @ - row 4 CELLS + !
 TP-GEN-US @ row 5 CELLS + ! TP-FLUSH-US @ row 6 CELLS + !
 PH-CPU-US @ row 7 CELLS + ! PH-SHOW-US @ row 8 CELLS + !
 PH-PACE-US @ row 9 CELLS + ! PH-WRITE-US @ row 10 CELLS + !
 TP-QUEUE @ row 11 CELLS + ! TP-QUEUE-READS @ row 12 CELLS + !
 TP-SUPPLY-WALL @ row 13 CELLS + !
 row 3 CELLS + @ TP-CPU-TOTAL +! row 4 CELLS + @ TP-SAMPLE-TOTAL +!
 TP-QUEUE-READS @ TP-QUEUE-TOTAL +!
 TP-QUEUE-READS @ TP-MAX-READS @ MAX TP-MAX-READS !
 TP-QUEUE-READS @ 1 > IF 1 TP-MULTI-FRAMES +! THEN
 6 0 DO
  row I 5 + CELLS + @ TO value value TP-SUMS I CELLS + +!
  TP-COUNT @ 0= IF value TP-MINS I CELLS + ! value TP-MAXS I CELLS + ! ELSE
   TP-MINS I CELLS + DUP @ value MIN SWAP !
   TP-MAXS I CELLS + DUP @ value MAX SWAP !
  THEN
 LOOP
 1 TP-COUNT +!
 TP-PENDING @ TP-GAP-N @ > ABORT" ring pending mismatch"
 TP-PENDING @ 0 ?DO TP-GAP-N @ TP-PENDING @ - I 1+ + TP-SAVE-EVENT LOOP
 0 TP-PENDING ! ;
: TP-PRINT-ROW ( row -- )
 ." RING-ROW " TP-ROW-CELLS 0 DO DUP I CELLS + @ . LOOP DROP CR ;
: TP-REPORT { | ptr rows first -- }
 TP-GUARDS? 0= ABORT" ring guard changed"
 ." RING count=" TP-COUNT @ . ." gaps=" TP-GAP-N @ .
 ." saved=" TP-EVENT-N @ . ." dropped=" TP-DROPPED @ .
 ." cpu-samples=" TP-CPU-TOTAL @ . ." frame-samples=" TP-SAMPLE-TOTAL @ .
 ." queue-reads=" TP-QUEUE-TOTAL @ . ." max-reads=" TP-MAX-READS @ .
 ." multi-frames=" TP-MULTI-FRAMES @ . CR
 6 0 DO ." RING-STATS " I 5 + . TP-COUNT @ .
  TP-SUMS I CELLS + @ . TP-MINS I CELLS + @ . TP-MAXS I CELLS + @ . CR LOOP
 TP-EVENT-N @ 0 ?DO
  TP-EVENTS I TP-EVENT-CELLS * CELLS + TO ptr ptr 3 CELLS + @ TO rows
  ." RING-EVENT gap=" ptr 4 CELLS + @ . ." complete=" ptr @ .
  ." gh-frame=" ptr CELL+ @ . ." count=" ptr 2 CELLS + @ . ." rows=" rows . CR
  rows 0 ?DO ptr 5 CELLS + I TP-ROW-CELLS * CELLS + TP-PRINT-ROW LOOP
 LOOP
 TP-COUNT @ TP-RING-SIZE MIN TO rows TP-COUNT @ rows - TO first
 ." RING-FINAL rows=" rows . CR
 rows 0 ?DO TP-ROWS first I + 31 AND TP-ROW-CELLS * CELLS + TP-PRINT-ROW LOOP ;
'''


def prepare(base, output, roms, codec):
    tail.prepare(base, output, roms, codec)
    output = output.resolve()
    for name in ('control', 'timed'):
        case = output / name
        machine = (case / 'src/machine.fs').read_text()
        machine = tail.replace_once(machine, tail.DECLARATIONS, tail.DECLARATIONS + EXTRA)
        machine = tail.replace_once(machine, ': MACHINE-FRAME ( -- ) SYNTH-INDEX',
                                    ': MACHINE-FRAME ( -- ) -1 TP-QUEUE ! 0 TP-QUEUE-READS ! 0 TP-SUPPLY-WALL ! SYNTH-INDEX')
        (case / 'src/machine.fs').write_text(machine)
        audio = (case / 'src/audio.fs').read_text()
        audio = tail.replace_once(audio, 'UTIME DROP TO at GH-RING',
                                  'UTIME DROP TO at at TP-SUPPLY-WALL ! queued TP-QUEUE ! 1 TP-QUEUE-READS +! GH-RING')
        audio = tail.replace_once(audio, ': GH-SAVE ( -- )',
                                  ': GH-SAVE ( -- ) 1 TP-GAP-N +! 1 TP-PENDING +!')
        (case / 'src/audio.fs').write_text(audio)
        for filename in ('phases.fs', 'phase-definitions.fs'):
            text = (case / filename).read_text()
            text = tail.replace_once(text, tail.ROWS, RING)
            text = tail.replace_once(text, ': F48-BENCH { frames -- }', ': F48-BENCH { frames -- } TP-RESET')
            # Snapshot counts before close; print all histories only after the device stops.
            text = tail.replace_once(text, ' GH-REPORT\n AUDIO-CLOSE PLAYER-WINDOW-CLOSE TP-REPORT ;',
                                     ' AUDIO-CLOSE PLAYER-WINDOW-CLOSE GH-REPORT TP-REPORT ;')
            (case / filename).write_text(text)
        gate = (case / 'gate.fs').read_text()
        gate = tail.replace_once(gate, ' 600 MACHINE-RUN TG-FID @ CLOSE-FILE THROW', ''' TP-RESET
 600 0 DO MACHINE-FRAME
  I 0= I 32 = OR I 599 = OR IF 1 TP-GAP-N +! 1 TP-PENDING +! THEN
  TP-RECORD LOOP TG-FID @ CLOSE-FILE THROW
 TP-COUNT @ 600 <> ABORT" gate ring count"
 TP-EVENT-N @ 3 <> TP-DROPPED @ 0<> OR ABORT" gate ring events"
 TP-CPU-TOTAL @ 0<> TP-SAMPLE-TOTAL @ 479146 <> OR ABORT" gate sample totals"
 TP-GUARDS? 0= ABORT" gate ring guard"''')
        gate = tail.replace_once(gate, ' ." gate-samples="', ''' TP-ROWS TP-RING-BYTES S" gate.ring" TG-SAVE
 TP-EVENTS TP-EVENT-N @ TP-EVENT-CELLS * CELLS S" gate.events" TG-SAVE
 TP-RESET 130 0 DO I 181 + MACHINE-FRAMES ! 1 TP-GAP-N +! 1 TP-PENDING +! TP-RECORD LOOP
 TP-EVENT-N @ 128 <> TP-DROPPED @ 2 <> OR ABORT" gate overflow counts"
 TP-GUARDS? 0= ABORT" gate overflow guard"
 TP-RESET 900 MACHINE-FRAMES ! 2 TP-GAP-N ! 2 TP-PENDING ! TP-RECORD
 TP-EVENT-N @ 2 <> TP-COUNT @ 1 <> OR ABORT" gate multiple count"
 TP-EVENTS @ 900 <> TP-EVENTS TP-EVENT-CELLS CELLS + @ 900 <> OR ABORT" gate multiple frame"
 TP-EVENTS 4 CELLS + @ 1 <> TP-EVENTS TP-EVENT-CELLS 4 + CELLS + @ 2 <> OR ABORT" gate multiple id"
 TP-GUARDS? 0= ABORT" gate multiple guard"
 ." gate-multiple-events=2 " CR
 ." gate-samples="''')
        (case / 'gate.fs').write_text(gate)
    path = output / 'manifest.json'
    manifest = json.loads(path.read_text())
    manifest.update(mode='ring', frame_limit=18000, ring_rows=32, event_limit=128, row_cells=14,
                    event_header_cells=5,
                    columns=['complete_frame', 'gh_frame', 'synth_index', 'cpu_samples', 'frame_samples',
                             'generation_us', 'flush_us', 'cpu_us', 'show_us', 'pace_us', 'write_us',
                             'prewrite_queue', 'queue_reads', 'supply_wall_us'],
                    generators={str(p.resolve()): hashlib.sha256(p.read_bytes()).hexdigest()
                                for p in (Path(__file__), Path(tail.__file__))})
    path.write_text(json.dumps(manifest, indent=2) + '\n')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('base', 'output', 'roms', 'codec'):
        parser.add_argument('--' + name, type=Path, required=True)
    args = parser.parse_args()
    prepare(args.base, args.output, args.roms, args.codec)
