#!/usr/bin/env python3
"""Prepare private zero-rate candidates and cross-process bytewise proofs. MIT."""
import argparse
import hashlib
import importlib.util
import json
from pathlib import Path


def load(name, filename):
    spec = importlib.util.spec_from_file_location(name, Path(__file__).with_name(filename))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


RATES = r'''
ALSO PC88-FM ALSO PC88-FM-ENVELOPE ALSO FM7 DEFINITIONS
VARIABLE ZR-CH VARIABLE ZR-SLOT VARIABLE ZR-KIND VARIABLE ZR-MODE
VARIABLE ZR-PACKED VARIABLE ZR-RAW VARIABLE ZR-KSR VARIABLE ZR-RESERVED
VARIABLE ZR-FID VARIABLE ZR-ROWS
CREATE ZR-ROW 3 CELLS ALLOT CREATE ZR-BEFORE 2024 ALLOT
CREATE ZR-FREQS 160 , 161 , 162 , 164 , 165 , 166 , 168 , 169 , 170 , 172 , 173 , 174 ,
CREATE ZR-BOUNDS 0 , 2047 , 8191 , 16383 , 16384 , 65535 ,
: ZR-FIXTURE { | zr-low zr-off -- }
 12 0 DO 0 FM-CARD-FM ZR-FREQS I CELLS + @ + C! LOOP
 ZR-MODE @ FM-CARD-FM 39 + C!
 ZR-CH @ 2 = ZR-MODE @ 0<> AND IF
  ZR-SLOT @ CASE 0 OF 169 ENDOF 1 OF 170 ENDOF 2 OF 168 ENDOF 162 SWAP ENDCASE
 ELSE ZR-CH @ 160 + THEN TO zr-low
 ZR-PACKED @ 255 AND FM-CARD-FM zr-low + C!
 ZR-PACKED @ 8 RSHIFT FM-CARD-FM zr-low 4 OR + C!
 ZR-CH @ ZR-SLOT @ FM-OP-OFFSET TO zr-off
 ZR-KSR @ 6 LSHIFT ZR-RESERVED @ OR
 ZR-KIND @ 0= IF ZR-RAW @ OR THEN FM-CARD-FM 80 zr-off + + C!
 ZR-RESERVED @ ZR-KIND @ 1 = IF ZR-RAW @ OR THEN FM-CARD-FM 96 zr-off + + C!
 ZR-RESERVED @ ZR-KIND @ 2 = IF ZR-RAW @ OR THEN FM-CARD-FM 112 zr-off + + C! ;
: ZR-GET { | zr-call -- rate }
 ZR-KIND @ CASE 0 OF ['] FM-EG-ATTACK-RATE@ ENDOF
  1 OF ['] FM-EG-DECAY-RATE@ ENDOF ['] FM-EG-SUSTAIN-RATE@ SWAP ENDCASE TO zr-call
 ZR-CH @ ZR-SLOT @ FM-CARD-FM zr-call EXECUTE ;
: ZR-TRY ( -- value error ) ['] ZR-GET CATCH DUP IF 0 SWAP THEN ;
: ZR-EMIT ( -- )
 FM-CARD-FM ZR-BEFORE 2024 MOVE
 ZR-ROWS @ ZR-ROW ! ZR-TRY ZR-ROW 2 CELLS + ! ZR-ROW CELL+ !
 FM-CARD-FM 2024 ZR-BEFORE 2024 COMPARE ABORT" rate getter changed state"
 ZR-ROW 3 CELLS ZR-FID @ WRITE-FILE THROW 1 ZR-ROWS +! ;
: ZR-CHECK ( -- ) ZR-FIXTURE ZR-EMIT ;
: ZR-PACKED-ALL ( -- )
 0 ZR-CH ! 0 ZR-SLOT ! 0 ZR-RAW ! 0 ZR-KSR ! 0 ZR-MODE ! 0 ZR-RESERVED !
 65536 0 DO I ZR-PACKED ! 3 0 DO I ZR-KIND ! ZR-CHECK LOOP LOOP ;
: ZR-OPERATORS ( -- )
 3 0 DO I ZR-CH ! 4 0 DO I ZR-SLOT ! ZR-CHECK LOOP LOOP ;
: ZR-RAW-ALL ( -- )
 32 0 DO I ZR-RAW ! 2 0 DO I 5 LSHIFT ZR-RESERVED ! ZR-OPERATORS LOOP LOOP ;
: ZR-SCALING ( -- ) 4 0 DO I ZR-KSR ! ZR-RAW-ALL LOOP ;
: ZR-BOUNDARY-ALL ( -- )
 3 0 DO I ZR-KIND ! 4 0 DO I 64 * ZR-MODE !
  6 0 DO ZR-BOUNDS I CELLS + @ ZR-PACKED ! ZR-SCALING LOOP
 LOOP LOOP ;
: ZR-INVALID-ALL ( -- )
 0 ZR-MODE ! 0 ZR-KSR ! 0 ZR-RESERVED !
 3 0 DO I ZR-KIND ! 3 0 DO I CASE 0 OF 0 ENDOF 1 OF 1 ENDOF 31 SWAP ENDCASE ZR-RAW !
  2 0 DO I 16384 * ZR-PACKED !
   4 0 DO 0 ZR-CH ! 0 ZR-SLOT ! ZR-FIXTURE
    I CASE 0 OF -1 ZR-CH ! ENDOF 1 OF 3 ZR-CH ! ENDOF
     2 OF -1 ZR-SLOT ! ENDOF 4 ZR-SLOT ! ENDCASE ZR-EMIT
   LOOP
  LOOP
 LOOP LOOP ;
: ZR-RUN ( -- )
 S" rates.bin" W/O BIN CREATE-FILE THROW ZR-FID !
 ZR-PACKED-ALL ZR-BOUNDARY-ALL ZR-INVALID-ALL
 ZR-FID @ CLOSE-FILE THROW
 ." ZERO-RATE cases=" ZR-ROWS @ . CR ." ZERO-RATE-MATRIX-OK" CR ;
ZR-RUN BYE
'''


def prepare(project, phases, output, role, proof, nonzero_sustain=False, inline_effective=False):
    cost = load('cost_prepare', 'prepare-synth-cost-probe.py')
    fixed = load('fixed_prepare', 'prepare-fixed-synth-bench.py')
    cost.prepare(project,phases,output,'renderer','baseline')
    if nonzero_sustain:
        definitions = output/'definitions.fs'
        text = definitions.read_text()
        anchor = '\nF48-PATCH FALSE PLAYER-HEADLESS !'
        assert text.count(anchor) == 1
        patch = '\n: ZR-NONZERO-SUSTAIN ( -- )\n 3 0 DO 4 0 DO 1 $70 I 4 * + J + FC-REG! LOOP LOOP ;\n'
        definitions.write_text(text.replace(anchor,patch+'F48-PATCH ZR-NONZERO-SUSTAIN FALSE PLAYER-HEADLESS !'))
    if role == 'candidate':
        path = output/'src/audio/fm-envelope.fs'
        source = path.read_text()
        marker = ': FM-EG-ATTACK-RATE@ '
        helper = r''': ZR-ZERO-FREQ-CHECK { ch slot fm -- }
 ch slot fm FM-OP-FREQ@ DUP 0 16384 WITHIN 0=
 IF FM-PHASE-ARGUMENT-ERROR THROW THEN DROP ;
'''
        assert source.count(marker) == 1
        source = source.replace(marker,helper+marker)
        for name,getter in (('FM-EG-ATTACK-RATE@','FM-AR@'),('FM-EG-DECAY-RATE@','FM-D1R@'),
                            ('FM-EG-SUSTAIN-RATE@','FM-D2R@')):
            body = fixed.definition(source,name)
            old = getter+' 2*'
            assert body.count(old) == 1
            new = body.replace(old,getter+' DUP 0= IF ch slot fm ZR-ZERO-FREQ-CHECK EXIT THEN 2*')
            if inline_effective:
                assert new.count('FM-EG-EFFECTIVE-RATE') == 1
                # Raw byte masks and FREQ-KEYCODE already bound raw*2 to 0..62
                # and shifted keycode to 0..31. Keep the public EFFECTIVE-RATE.
                new = new.replace('FM-EG-EFFECTIVE-RATE','+ 63 MIN')
            source = source.replace(body,new,1)
        path.write_text(source)
    manifest = json.loads((output/'manifest.json').read_text())
    manifest.update(role=role,reachability=proof,candidate='zero-rate',state_bytes=35784,
                    nonzero_sustain=nonzero_sustain,inline_effective=inline_effective)
    extra = [Path(__file__).resolve(),Path(__file__).with_name('validate-fixed-synth-guards.py')]
    if proof:
        fixture_path = project/'tests/audio-task-prototype.fs'
        extra.append(fixture_path)
        card_path = output/'src/fm-card.fs'
        card = card_path.read_text()
        old = ': FM-CARD-RENDER-TO ( maincycles -- ) 384 * 625 / FM-CARD-RENDER-INNER ;'
        assert card.count(old) == 1
        card_path.write_text(card.replace(old,'VARIABLE BB-HITS\n'+old.replace('384 *','1 BB-HITS +! 384 *')))
        library = (output/'bench.fs').read_text().replace('BB-RUN BYE','')
        library += '\n: BB-CARD-TO-INNER ( target -- ) FM-CARD-RENDER-INNER ;\n'
        fixture_source = fixture_path.read_text()
        fixture = fixed.definition(fixture_source,'AT-CARD!')+'\n'+fixed.definition(fixture_source,'AT-FIXTURE')
        fixture = fixture.replace(' PT-VALID? AT-CHECK AT-TARGET @ PT-READY? AT-CHECK\n AT-TARGET @ PT-KERNEL-HOST-VALID? AT-CHECK','')
        assert 'AT-CHECK' not in fixture
        matrix = library+fixed.MATRIX_PREFIX+fixture+fixed.MATRIX_SUFFIX
        guards = load('fixed_guards','validate-fixed-synth-guards.py')
        (output/'boundaries.fs').write_text(matrix.replace('BM-MATRIX BYE','')+guards.COMMON+'\nBYE\n')
        (output/'rate-matrix.fs').write_text(library+RATES)
        matrix = matrix.replace('CREATE BB-SEED','VARIABLE ZP-FID VARIABLE ZP-ROWS\nCREATE BB-SEED',1)
        body = fixed.definition(matrix,'BB-CASE')
        new = body.replace('BB-EQUAL ;',
            'BB-EQUAL\n ZP-ROWS 1 CELLS ZP-FID @ WRITE-FILE THROW\n'
            ' BB-HITS 1 CELLS ZP-FID @ WRITE-FILE THROW\n'
            ' BB-ACTUAL PT-STATE-BYTES ZP-FID @ WRITE-FILE THROW 1 ZP-ROWS +! ;')
        assert new != body
        matrix = matrix.replace(body,new)
        matrix = matrix.replace('BM-MATRIX BYE',
            'S" matrix-states.bin" W/O BIN CREATE-FILE THROW ZP-FID !\n'
            'BM-MATRIX ZP-FID @ CLOSE-FILE THROW BYE')
        (output/'matrix.fs').write_text(matrix)
    manifest['inputs'].update({str(path.resolve()):hashlib.sha256(path.read_bytes()).hexdigest() for path in extra})
    (output/'manifest.json').write_text(json.dumps(manifest,indent=2))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ('project','phases','output'):
        parser.add_argument('--'+name,type=Path,required=True)
    parser.add_argument('--role',choices=('baseline','candidate'),required=True)
    parser.add_argument('--proof',action='store_true')
    parser.add_argument('--nonzero-sustain',action='store_true',help='same existing patch with sustain raw rate 1 to test the nonzero path')
    parser.add_argument('--inline-effective',action='store_true',help='inline only the getter result after masked/bounded inputs; keep public EFFECTIVE-RATE unchanged')
    args = parser.parse_args()
    prepare(args.project.resolve(),args.phases.resolve(),args.output.resolve(),args.role,args.proof,
            args.nonzero_sustain,args.inline_effective)


if __name__ == '__main__':
    main()
