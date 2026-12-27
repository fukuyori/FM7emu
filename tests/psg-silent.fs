\ Silent intervals still advance tone phase, including a failing FM sample. MIT.
INCLUDE tests/check.fs
ALSO FM7 ALSO PC88-TIME ALSO PC88-OPN-PHASE ALSO FM7 DEFINITIONS
: QS-WRITE ( byte reg -- ) YM-CYCLE @ YM-WRITE ;
: QS-RESET ( card? -- )
 FM-CARD-PRESENT ! SYNTH-RESET
 $38 7 QS-WRITE 17 0 QS-WRITE 11 2 QS-WRITE 7 4 QS-WRITE ;
: QS-TONES ( -- count-a high-a count-b high-b count-c high-c )
 3 0 DO YM-TONE-COUNT I CELLS + @ YM-TONE-HIGH I CELLS + @ LOOP ;
: QS-RENDER ( samples -- ) SYNTH-INDEX @ + 125 * 2 + 3 / SYNTH-TO ;
: QS-PCM ( index -- u16 ) 2* SYNTH-SAMPLES + DUP C@ SWAP 1+ C@ 8 LSHIFT OR ;

\ Eight samples span 204 clocks, or 25 tone steps. A is high on unmute.
FALSE QS-RESET 8 QS-RENDER
T{ YM-CYCLE @ YM-DIV @ QS-TONES -> 204 4 8 TRUE 3 FALSE 4 TRUE }T
15 8 QS-WRITE 1 QS-RENDER
T{ 7 QS-PCM 8 QS-PCM 0> -> 0 TRUE }T

\ Shortening A below its current count forces a toggle on the next step.
\ Of the next 26 steps, 25 remain after that first toggle.
FALSE QS-RESET 8 QS-RENDER 2 0 QS-WRITE 8 QS-RENDER
T{ YM-CYCLE @ YM-DIV @ QS-TONES -> 409 1 1 FALSE 7 FALSE 2 TRUE }T
1000 YM-CYCLE +! 8 QS-RENDER
T{ YM-CYCLE @ YM-DIV @ QS-TONES -> 1409 1 1 FALSE 7 FALSE 2 TRUE }T

\ The ninth PSG sample advances before FM fails. Only eight samples are stored.
: QS-OVERFLOW ( -- ) 24 QS-RENDER ;
TRUE QS-RESET TIME-MAX 3 - FM-CARD-PHASE OPH>TICKS + !
T{ ' QS-OVERFLOW CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> TIME-RANGE-ERROR 8 8 }T
T{ FM-CARD-CLOCK @ YM-CYCLE @ YM-DIV @ QS-TONES -> 204 230 6 11 TRUE 6 FALSE 0 FALSE }T
T{ DEPTH -> 0 }T
CHECK-DONE
