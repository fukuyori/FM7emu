#!/usr/bin/env python3
"""Prepare a private, fixed-state SYNTH-TO comparison. MIT.

Only the generated private copy contains the experimental renderer.
"""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil


def definition(text, name):
    start = text.index(': ' + name + ' ')
    end = re.search(r' ;(?:\n|$)', text[start:])
    if end is None:
        raise ValueError('definition terminator missing: ' + name)
    return text[start:start + end.end()].rstrip()


BENCH = r'''INCLUDE definitions.fs
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
INCLUDE codec.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
CREATE BB-SEED PT-STATE-BYTES ALLOT
CREATE BB-EXPECTED PT-STATE-BYTES ALLOT
CREATE BB-ACTUAL PT-STATE-BYTES ALLOT
VARIABLE BB-TARGET VARIABLE BB-XT VARIABLE BB-REPS VARIABLE BB-TOTAL
: BB-SAVE { data bytes name length | fid -- }
 name length W/O BIN CREATE-FILE THROW TO fid
 data bytes fid WRITE-FILE THROW fid CLOSE-FILE THROW ;
: BB-EQUAL ( -- )
 BB-EXPECTED PT-STATE-BYTES BB-ACTUAL PT-STATE-BYTES COMPARE
 ABORT" fixed-state mismatch" ;
: BB-CASE { target -- }
 BB-SEED PT-DECODE target SYNTH-TO BB-EXPECTED PT-ENCODE
 BB-SEED PT-DECODE target BB-SYNTH-TO BB-ACTUAL PT-ENCODE BB-EQUAL ;
: BB-MEASURE { | started elapsed -- }
 0 BB-TOTAL !
 BB-REPS @ 0 DO
  BB-SEED PT-DECODE UTIME DROP TO started
  BB-TARGET @ BB-XT @ EXECUTE
  UTIME DROP started - TO elapsed elapsed BB-TOTAL +!
  ." TIME " I . elapsed . CR
 LOOP
 BB-ACTUAL PT-ENCODE BB-EQUAL
 ." TOTAL reps=" BB-REPS @ . ." us=" BB-TOTAL @ . CR ;
: BB-RUN ( -- )
 NEXT-ARG 2DUP S" baseline" COMPARE 0= IF 2DROP ['] SYNTH-TO
 ELSE S" candidate" COMPARE ABORT" expected baseline or candidate" ['] BB-SYNTH-TO THEN BB-XT !
 NEXT-ARG S>NUMBER? 0= ABORT" iteration count" D>S
 DUP 1 2001 WITHIN 0= ABORT" iteration bounds" BB-REPS !
 TRUE PLAYER-HEADLESS ! TRUE PLAYER-MUTED ! ['] 2DROP IS SYNTH-SINK
 262 0 DO MACHINE-SLICE LOOP
 MACHINE-CYCLES @ BB-TARGET !
 SYNTH-COUNT @ 0<> ABORT" seed PCM buffer must be empty"
 BB-SEED PT-ENCODE
 BB-SEED PT-STATE-BYTES S" seed.state" BB-SAVE
 BB-TARGET @ BB-CASE
 BB-EXPECTED PT-STATE-BYTES S" frame.state" BB-SAVE
 BB-EXPECTED PT-STATE-PCM-OFFSET +
 BB-EXPECTED PT-STATE-COUNT-OFFSET + @ 2* S" frame.pcm" BB-SAVE
 ." SEED index=" BB-SEED PT-STATE-INDEX-OFFSET + @ . ." target=" BB-TARGET @ .
 ." frame-samples=" BB-EXPECTED PT-STATE-COUNT-OFFSET + @ . CR
 \ Exercise small and multi-frame closed batches without host output.
 BB-SEED PT-STATE-INDEX-OFFSET + @ 1+ 2000000 48000 */ 42 + BB-CASE
 BB-SEED PT-STATE-INDEX-OFFSET + @ 3194 + 2000000 48000 */ 42 + BB-CASE
 BB-TARGET @ BB-CASE
 \ Identical warmup outside the reported per-call time.
 10 0 DO BB-SEED PT-DECODE BB-TARGET @ BB-XT @ EXECUTE LOOP
 BB-MEASURE ." FIXED-SYNTH-BENCH-OK" CR ;
BB-RUN BYE
'''

MATRIX_PREFIX = r'''ALSO PC88-OPN ALSO PC88-OPN-TIMER ALSO PC88-OPN-PHASE ALSO FM7 DEFINITIONS
VARIABLE AT-TARGET VARIABLE BM-CASES VARIABLE BM-SCALE
VARIABLE BM-CONTEXT VARIABLE BM-XT
'''
MATRIX_SUFFIX = r'''
: BM-CHECK { expect-fast -- }
 BB-SEED PT-ENCODE 0 BB-HITS ! AT-TARGET @ BB-CASE
 BB-HITS @ 0> expect-fast <> ABORT" unexpected fast reachability"
 1 BM-CASES +! ;
: BM-DEFAULT ( -- ) 7 6 15 1 AT-FIXTURE ;
: BM-BAD-CALL ( -- ) AT-TARGET @ BM-XT @ EXECUTE ;
: BM-BAD ( xt -- error )
 BM-XT ! BB-SEED PT-DECODE 0 BM-CONTEXT @ ! ['] BM-BAD-CALL CATCH ;
: BM-MATRIX ( -- )
 TRUE PLAYER-HEADLESS ! TRUE PLAYER-MUTED ! ['] 2DROP IS SYNTH-SINK
 \ 8 algorithms, all 16 shapes, scales 6/3/2, and periods 0/1.
 3 0 DO I CASE 0 OF 6 ENDOF 1 OF 3 ENDOF 2 SWAP ENDCASE BM-SCALE !
 8 0 DO 16 0 DO 2 0 DO
  K BM-SCALE @ J 1 AT-FIXTURE
  I 0 AT-CARD! 0 1 AT-CARD! I 6 AT-CARD! I 11 AT-CARD! 0 12 AT-CARD!
  TRUE BM-CHECK
 LOOP LOOP LOOP LOOP
 BM-DEFAULT 0 8 AT-CARD! 0 9 AT-CARD! 0 10 AT-CARD! TRUE BM-CHECK
 BM-DEFAULT FALSE FM-CARD-PRESENT ! FALSE BM-CHECK
 BM-DEFAULT 4095 SYNTH-COUNT ! FALSE BM-CHECK
 BM-DEFAULT TRUE YM-SLOW ! FALSE BM-CHECK
 BM-DEFAULT 7 8 2000 YM-EVENT! FALSE BM-CHECK
 BM-DEFAULT 255 36 AT-CARD! 3 37 AT-CARD! 5 39 AT-CARD! FALSE BM-CHECK
 BM-DEFAULT BB-SEED PT-ENCODE
 3 0 DO
  I CASE 0 OF FM-CARD-TONE ENDOF 1 OF FM-CARD-NOISE ENDOF FM-CARD-ENVELOPE SWAP ENDCASE BM-CONTEXT !
  ['] SYNTH-TO BM-BAD -9070 <> ABORT" baseline marker guard"
  ['] BB-SYNTH-TO BM-BAD -9070 <> ABORT" candidate marker guard"
 LOOP
 ." MATRIX cases=" BM-CASES @ . ." state-bytes=" PT-STATE-BYTES . CR
 ." marker-guard-cases=3" CR
 ." FIXED-SYNTH-MATRIX-OK" CR ;
BM-MATRIX BYE
'''


def prepare(base, output, roms, codec, fixtures=None, reachability=False):
    if fixtures and not reachability:
        raise ValueError('matrix fixtures require the reachability proof copy')
    base, output, roms, codec = [p.resolve() for p in (base, output, roms, codec)]
    if output == base or output.is_relative_to(base) or output.is_relative_to(roms):
        raise ValueError('output must be separate from source and ROMs')
    synth = (base / 'src/synth.fs').read_text()
    card = (base / 'src/fm-card.fs').read_text()
    inner = definition(card, 'FM-CARD-TO-INNER')
    candidate = inner.replace(': FM-CARD-TO-INNER ', ': BB-CARD-TO-INNER ', 1)
    additions = []
    for file, name, guard in (
        ('ssg-tone.fs', 'SSG-TONE-CLOCK', ' ssg SSG-CHECK DROP\n'),
        ('ssg-noise.fs', 'SSG-NOISE-CLOCK', ' noise SSG-NOISE-CHECK DROP\n'),
        ('ssg-envelope.fs', 'SSG-ENVELOPE-CLOCK', ' envelope SSG-ENVELOPE-CHECK DROP\n'),
    ):
        body = definition((base / 'src/audio' / file).read_text(), name)
        # Only the body through its terminating semicolon is duplicated.
        body = body[:body.index(' ;') + 2]
        assert body.count(guard) == 1
        additions.append(body.replace(': ' + name + ' ', ': BB-' + name + ' ', 1).replace(guard, ''))
        assert candidate.count(' ' + name) == 1
        candidate = candidate.replace(' ' + name, ' BB-' + name)
    renderer = ': BB-CARD-RENDER-TO ( maincycles -- ) 384 * 625 / BB-CARD-TO-INNER ;\n'
    if reachability:
        renderer = 'VARIABLE BB-HITS\n' + renderer.replace('384 *', '1 BB-HITS +! 384 *')
    marker = ': FM-CARD-TO { maincycles'
    assert card.count(marker) == 1
    card = card.replace(marker, '\n'.join(additions) + '\n' + candidate + '\n' + renderer + marker)
    body = definition(synth, 'SYNTH-TO')
    body = body[:body.index('\n REPEAT ;') + len('\n REPEAT ;')]
    assert body.count('FM-CARD-RENDER-TO') == 1
    experiment = body.replace(': SYNTH-TO ', ': BB-SYNTH-TO ', 1).replace('FM-CARD-RENDER-TO', 'BB-CARD-RENDER-TO')
    synth = synth.replace(':NONAME ( -- ) CYCLES @ SYNTH-TO', experiment + '\n:NONAME ( -- ) CYCLES @ SYNTH-TO')
    phases = (base / 'phases.fs').read_text()
    assert phases.count('GH-MAIN BYE') == 1
    phases = phases.replace('GH-MAIN BYE', '')
    output.mkdir(parents=True, exist_ok=False)
    shutil.copytree(base / 'src', output / 'src')
    (output / 'src/fm-card.fs').write_text(card)
    (output / 'src/synth.fs').write_text(synth)
    (output / 'definitions.fs').write_text(phases)
    bench = BENCH
    if reachability:
        bench = bench.replace(' BB-TARGET @ BB-CASE\n',
                              ' 0 BB-HITS ! BB-TARGET @ BB-CASE\n'
                              ' BB-HITS @ 0<= ABORT" fixed seed did not reach candidate"\n'
                              ' ." seed-fast-calls=" BB-HITS @ . CR\n', 1)
        bench = bench.replace('." FIXED-SYNTH-BENCH-OK"', '." fast-calls=" BB-HITS @ . CR ." FIXED-SYNTH-BENCH-OK"')
    (output / 'bench.fs').write_text(bench)
    (output / 'bench-library.fs').write_text(BENCH.replace('BB-RUN BYE', ''))
    if fixtures:
        fixture_text = fixtures.read_text()
        fixture = definition(fixture_text, 'AT-CARD!') + '\n' + definition(fixture_text, 'AT-FIXTURE')
        fixture = fixture.replace(' PT-VALID? AT-CHECK AT-TARGET @ PT-READY? AT-CHECK\n AT-TARGET @ PT-KERNEL-HOST-VALID? AT-CHECK', '')
        if 'AT-CHECK' in fixture:
            raise ValueError('fixture guard layout changed')
        (output / 'matrix.fs').write_text(BENCH.replace('BB-RUN BYE', '') + MATRIX_PREFIX + fixture + MATRIX_SUFFIX)
    shutil.copyfile(codec, output / 'codec.fs')
    (output / 'roms').symlink_to(roms, target_is_directory=True)
    (output / 'build').mkdir()
    paths = [base / 'phases.fs', *sorted((base / 'src').rglob('*')), codec, Path(__file__).resolve()]
    if fixtures:
        paths.append(fixtures.resolve())
    (output / 'manifest.json').write_text(json.dumps(dict(
        inputs={str(p): hashlib.sha256(p.read_bytes()).hexdigest() for p in paths if p.is_file()},
        candidate='fast renderer only: three SSG clock entry checks removed; public/first-sample guards retained',
        state_bytes=35784, reachability=reachability,
        policy='private copy, no device, fixed seed decoded outside timing'), indent=2) + '\n')
    print(output)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('base', 'output', 'roms', 'codec'):
        parser.add_argument('--' + name, type=Path, required=True)
    parser.add_argument('--fixtures', type=Path)
    parser.add_argument('--reachability', action='store_true', help='proof copy only, never for performance runs')
    args = parser.parse_args()
    prepare(args.base, args.output, args.roms, args.codec, args.fixtures, args.reachability)
