\ Self-authored YM2203 card acceptance; no ROM/game data. MIT.
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
[UNDEFINED] FM-CARD-RESET [IF] INCLUDE src/fm-card.fs [THEN]
: MC-RESET ( -- ) TRUE FM-CARD-PRESENT ! FM-CARD-RESET ;
: MC-SELECT ( reg -- ) $FD16 FM-CARD-WRITE 3 $FD15 FM-CARD-WRITE ;
: MC-W! ( value reg -- ) MC-SELECT $FD16 FM-CARD-WRITE 2 $FD15 FM-CARD-WRITE ;
: MC-R@ ( reg -- byte ) MC-SELECT 1 $FD15 FM-CARD-WRITE $FD16 FM-CARD-READ ;
: MC-STATUS ( -- byte ) 4 $FD15 FM-CARD-WRITE $FD16 FM-CARD-READ ;
MC-RESET
T{ FM-CARD-PRESENT @ FM-CARD-IRQ? FM-CARD-SAMPLE -> TRUE FALSE 0 }T
T{ $FD15 FM-CARD-READ $FD17 FM-CARD-READ -> $FF $FF }T
$5A $FD16 FM-CARD-WRITE
T{ $FD16 FM-CARD-READ -> $5A }T
100 0 MC-W! 0 1 MC-W!
T{ 0 MC-R@ 1 MC-R@ -> 100 0 }T
\ Command zero must not turn a newly latched byte into a register write.
0 MC-SELECT $77 $FD16 FM-CARD-WRITE 0 $FD15 FM-CARD-WRITE
T{ 0 MC-R@ -> 100 }T
\ Missing card ignores writes, returns open bus and produces silence.
FALSE FM-CARD-PRESENT ! $22 0 MC-W! 10000 FM-CARD-TO
T{ $FD16 FM-CARD-READ FM-CARD-SAMPLE FM-CARD-IRQ? -> $FF 0 FALSE }T
MC-RESET T{ 0 MC-R@ -> 0 }T
\ A fixed SSG period100 at 1.2288MHz/16 has full waveform period3200
\ chip clocks: 384Hz, or 5208.333 main CPU cycles. Check output, not internals.
: MC-SSG-PATCH ( -- ) 100 0 MC-W! 0 1 MC-W! $3E 7 MC-W! 15 8 MC-W! ;
: MC-SSG-WAVE { | previous current transitions first-rise period -- transitions period }
 FALSE TO previous 0 TO transitions -1 TO first-rise 0 TO period
 2000 0 DO
  I 10 * FM-CARD-TO FM-CARD-SSG-SAMPLE 0<> TO current
  current previous <> IF transitions 1+ TO transitions THEN
  current previous 0= AND IF
   first-rise 0< IF I 10 * TO first-rise ELSE
    period 0= IF I 10 * first-rise - TO period THEN
   THEN
  THEN current TO previous
 LOOP transitions period ;
MC-RESET MC-SSG-PATCH
T{ MC-SSG-WAVE 5200 5221 WITHIN SWAP 7 10 WITHIN -> TRUE TRUE }T
0 8 MC-W! T{ FM-CARD-SSG-SAMPLE -> 0 }T
\ Card register access and clocking cannot mutate the built-in AY context.
CREATE MC-AY-SAVED 16 CELLS ALLOT
MC-RESET YM-REGS MC-AY-SAVED 16 CELLS MOVE
VARIABLE MC-AY-CLOCK YM-CYCLE @ MC-AY-CLOCK !
MC-SSG-PATCH 20000 FM-CARD-TO
T{ YM-REGS 16 CELLS MC-AY-SAVED 16 CELLS COMPARE YM-CYCLE @ MC-AY-CLOCK @ = -> 0 TRUE }T
\ A minimum Timer A interval is72 master clocks ->118 maincycles rounded up.
MC-RESET $FF $24 MC-W! 3 $25 MC-W! 5 $27 MC-W!
117 FM-CARD-TO T{ MC-STATUS 1 AND FM-CARD-IRQ? -> 0 FALSE }T
118 FM-CARD-TO T{ MC-STATUS 1 AND FM-CARD-IRQ? -> 1 TRUE }T
T{ MC-STATUS 1 AND FM-CARD-IRQ? -> 1 TRUE }T
$10 $27 MC-W! T{ MC-STATUS 1 AND FM-CARD-IRQ? -> 0 FALSE }T
MC-RESET T{ FM-CARD-IRQ? MC-STATUS 3 AND -> FALSE 0 }T
\ Status command selects a live bus source, not a snapshot requiring re-latch.
$FF $24 MC-W! 3 $25 MC-W! 5 $27 MC-W! 4 $FD15 FM-CARD-WRITE
117 FM-CARD-TO T{ $FD16 FM-CARD-READ 1 AND -> 0 }T
118 FM-CARD-TO T{ $FD16 FM-CARD-READ 1 AND -> 1 }T
\ Four-carrier FM patch: fnum617, block4, multiplier1, AR31, TL32.
\ The purpose is audible synthesis and deterministic reset, not exact DAC fidelity.
: MC-FM-PATCH ( -- )
 7 $B0 MC-W! $22 $A4 MC-W! $69 $A0 MC-W!
 4 0 DO
  1 $30 I 4 * + MC-W! 32 $40 I 4 * + MC-W!
  31 $50 I 4 * + MC-W! 0 $60 I 4 * + MC-W!
  0 $70 I 4 * + MC-W! 15 $80 I 4 * + MC-W!
 LOOP $F0 $28 MC-W! ;
CREATE MC-WAVE 1024 CELLS ALLOT
: MC-FM-WAVE { destination | peak negative positive -- peak negative positive }
 0 TO peak FALSE TO negative FALSE TO positive
 1024 0 DO
  I 1+ 100 * FM-CARD-TO FM-CARD-FM-SAMPLE
  DUP destination I CELLS + ! DUP ABS peak MAX TO peak
  DUP 0< negative OR TO negative 0> positive OR TO positive
 LOOP peak negative positive ;
MC-RESET MC-FM-PATCH
T{ MC-WAVE MC-FM-WAVE ROT 0> ROT ROT -> TRUE TRUE TRUE }T
CREATE MC-WAVE-AGAIN 1024 CELLS ALLOT
MC-RESET MC-FM-PATCH MC-WAVE-AGAIN MC-FM-WAVE 2DROP DROP
T{ MC-WAVE 1024 CELLS MC-WAVE-AGAIN 1024 CELLS COMPARE -> 0 }T
MC-RESET T{ FM-CARD-FM-SAMPLE FM-CARD-SSG-SAMPLE FM-CARD-IRQ? -> 0 0 FALSE }T
T{ DEPTH -> 0 }T
CHECK-DONE
