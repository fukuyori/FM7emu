#!/usr/bin/env python3
"""Create extra private fixed-synth boundary proofs; no timed instrumentation. MIT."""
import argparse
import json
from pathlib import Path

COMMON = r'''
ALSO PC88-SSG-NOISE ALSO PC88-SSG-ENVELOPE ALSO FM7 DEFINITIONS
VARIABLE BG-CASES VARIABLE BG-ERROR
VARIABLE BG-TARGET
: BG-PUBLIC-INNER ( -- ) BG-TARGET @ FM-CARD-TO-INNER ;
: BG-PRIVATE-INNER ( -- ) BG-TARGET @ BB-CARD-TO-INNER ;
: BG-SATURATED-INNER ( -- )
 BM-DEFAULT FM-CARD-BATCH-CHECK
 9223372036854775807 FM-CARD-PHASE OPH>TICKS + !
 FM-CARD-NATIVE-DUE @ BG-TARGET ! BB-SEED PT-ENCODE
 ['] BG-PUBLIC-INNER CATCH DUP 0= ABORT" public saturation must throw" BG-ERROR !
 BB-EXPECTED PT-ENCODE BB-SEED PT-DECODE
 ['] BG-PRIVATE-INNER CATCH BG-ERROR @ <> ABORT" private saturation differs"
 BB-ACTUAL PT-ENCODE BB-EQUAL 1 BG-CASES +! ;
: BG-THROW-COMPARE ( -- )
 BB-SEED PT-ENCODE
 ['] SYNTH-TO BM-XT ! ['] BM-BAD-CALL CATCH BG-ERROR !
 BB-EXPECTED PT-ENCODE BB-SEED PT-DECODE
 ['] BB-SYNTH-TO BM-XT ! ['] BM-BAD-CALL CATCH
 BG-ERROR @ <> ABORT" boundary exception differs"
 BB-ACTUAL PT-ENCODE BB-EQUAL 1 BG-CASES +! ;
: BG-CORRUPT { value address -- }
 BM-DEFAULT BB-SEED PT-ENCODE value address !
 ['] SYNTH-TO BM-XT ! ['] BM-BAD-CALL CATCH
 -9141 <> ABORT" public phase guard must reject"
 BB-EXPECTED PT-ENCODE BB-SEED PT-DECODE value address !
 ['] BB-SYNTH-TO BM-XT ! ['] BM-BAD-CALL CATCH
 -9141 <> ABORT" candidate phase guard must reject"
 BB-ACTUAL PT-ENCODE BB-EQUAL 1 BG-CASES +! ;
: BG-BOUNDARIES ( -- )
 \\ Holding-envelope clamp and noise-bit paths; state comparison includes mutation.
 16 0 DO 4 0 DO 3 0 DO
  7 6 K 1 AT-FIXTURE
  J CASE 0 OF 31 ENDOF 1 OF 32 ENDOF 2 OF 33 ENDOF $FFFFFFFF SWAP ENDCASE
  FM-CARD-ENVELOPE SE>STATE + !
  I CASE 0 OF 0 ENDOF 1 OF 1 ENDOF $1FFFF SWAP ENDCASE FM-CARD-NOISE SN>STATE + !
  TRUE BM-CHECK 1 BG-CASES +!
 LOOP LOOP LOOP
 \\ Valid phase index wrap, with native deadline recomputed by the public word.
 3 0 DO
  7 I CASE 0 OF 6 ENDOF 1 OF 3 ENDOF 2 SWAP ENDCASE 15 1 AT-FIXTURE
  $FFFFFFFE FM-CARD-PHASE OPH>INDEX + !
  FM-CARD-PHASE OPH-NEXT-NATIVE@ FM-CARD-NATIVE-DUE !
  TRUE BM-CHECK 1 BG-CASES +!
 LOOP
 \\ Tick overflow retains the public saturation fallback and its partial state.
 BM-DEFAULT 9223372036854775806 FM-CARD-PHASE OPH>TICKS + ! BG-THROW-COMPARE
 BG-ERROR @ 0= ABORT" saturation must throw"
 BG-SATURATED-INNER
 0 FM-CARD-PHASE OPH>MARK + BG-CORRUPT
 1 FM-CARD-PHASE OPH>SCALE + BG-CORRUPT
 4294967296 FM-CARD-PHASE OPH>INDEX + BG-CORRUPT
 -1 FM-CARD-PHASE OPH>TICKS + BG-CORRUPT
 -1 FM-CARD-PHASE OPH>NOW + BG-CORRUPT
 ." BOUNDARY cases=" BG-CASES @ . CR ." FIXED-SYNTH-BOUNDARIES-OK" CR ;
BG-BOUNDARIES
'''.replace('\\\\', '\\')

PHASE = r'''
CREATE BG-PHASE /OPH ALLOT VARIABLE BG-PUBLIC VARIABLE BG-PRIVATE
VARIABLE BG-PHASE-CASES
: BG-PUBLIC-NEXT ( -- at ) BG-PHASE OPH-NEXT-NATIVE@ ;
: BG-PRIVATE-NEXT ( -- at ) BG-PHASE BB-OPH-NEXT-NATIVE@ ;
: BG-NEXT-CHECK { | error -- }
 ['] BG-PUBLIC-NEXT CATCH TO error
 error IF error BG-PUBLIC ! ELSE BG-PUBLIC ! 0 TO error THEN
 ['] BG-PRIVATE-NEXT CATCH
 error IF error <> ABORT" next-native range guard" ELSE
  0<> ABORT" next-native unexpected throw" BG-PUBLIC @ <> ABORT" next-native distance"
 THEN 1 BG-PHASE-CASES +! ;
: BG-PHASE-RUN ( -- )
 3 0 DO 6 0 DO
  BG-PHASE OPH-INIT
  J CASE 0 OF 6 ENDOF 1 OF 3 ENDOF 2 SWAP ENDCASE BG-PHASE OPH>SCALE + !
  I CASE 0 OF 0 ENDOF 1 OF 1 ENDOF 2 OF 17 ENDOF 3 OF $FFFFFFFE ENDOF
   4 OF $FFFFFFFF ENDOF 18 SWAP ENDCASE BG-PHASE OPH>INDEX + !
  BG-NEXT-CHECK
  9223372036854775804 BG-PHASE OPH>NEXT-GRID + !
  9223372036854775800 BG-PHASE OPH>NOW + ! BG-NEXT-CHECK
 LOOP LOOP
 ." PHASE-NEXT cases=" BG-PHASE-CASES @ . CR ." FIXED-PHASE-NEXT-OK" CR ;
BG-PHASE-RUN
'''


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('probe', type=Path)
    args = parser.parse_args()
    manifest = json.loads((args.probe / 'manifest.json').read_text())
    if not manifest.get('reachability'):
        parser.error('boundary proof requires the instrumented private copy')
    matrix = (args.probe / 'matrix.fs').read_text()
    source = matrix.replace('BM-MATRIX BYE', '') + COMMON
    if manifest['candidate'] in ('phase', 'ssg-phase'):
        source += PHASE
    (args.probe / 'boundaries.fs').write_text(source + '\nBYE\n')


if __name__ == '__main__':
    main()
