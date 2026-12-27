\ Clocked 48 kHz mono synthesis (MIT). Host output is a sink; headless uses 2DROP.
\ I/O first renders preceding samples, so later register writes cannot alter the past.
CREATE SYNTH-SAMPLES 4096 2* ALLOT
VARIABLE SYNTH-COUNT VARIABLE SYNTH-INDEX VARIABLE SYNTH-DC
VARIABLE SYNTH-FM-SSG-DC
DEFER SYNTH-SINK ( address frames -- ) ' 2DROP IS SYNTH-SINK
: SYNTH-FLUSH ( -- )
 SYNTH-COUNT @ IF SYNTH-SAMPLES SYNTH-COUNT @ SYNTH-SINK 0 SYNTH-COUNT ! THEN ;
[DEFINED] W! [IF]
 CREATE SYNTH-ENDIAN 1 , SYNTH-ENDIAN C@ 1 = [IF]
  : SYNTH-LE! ( sample address -- ) W! ;
 [ELSE] : SYNTH-LE! ( sample address -- ) YM-LE! ; [THEN]
[ELSE] : SYNTH-LE! ( sample address -- ) YM-LE! ; [THEN]
: SYNTH-STORE ( sample -- )
 SYNTH-COUNT @ 4096 = IF SYNTH-FLUSH THEN
 SYNTH-SAMPLES SYNTH-COUNT @ 2* + SYNTH-LE! 1 SYNTH-COUNT +! ;

VARIABLE SYNTH-PENDING
: SYNTH-TONES ( steps -- )
 3 0 DO DUP I PSG-TONE-STEPS LOOP DROP ;
: SYNTH-COMMIT-TONES ( -- )
 SYNTH-PENDING @ ?DUP IF 0 SYNTH-PENDING ! SYNTH-TONES THEN ;
: SYNTH-PSG-TO { tick silent | steps -- }
 YM-DIV @ tick YM-CYCLE @ - + 8 /MOD TO steps YM-DIV !
 steps IF
  silent IF steps SYNTH-PENDING +! ELSE steps SYNTH-TONES THEN
  steps PSG-NOISE-STEPS steps PSG-ENVELOPE-STEPS
 THEN
 tick YM-CYCLE ! ;
: SYNTH-BATCH-READY? { target index sample-tick guarded -- flag }
 target index <= index 0<= OR IF FALSE EXIT THEN
 \ At 48 kHz the reduced ratios below multiply by at most 125*384.
 \ Keep larger epochs on the full-width public arithmetic path.
 target 9223372036854775807 48000 / > IF FALSE EXIT THEN
 SYNTH-COUNT @ 0 4097 WITHIN 0= IF FALSE EXIT THEN
 SYNTH-COUNT @ target index - + 4096 > IF FALSE EXIT THEN
 YM-CYCLE @ 0< YM-SLOW @ OR YM-EVENT-INDEX @ YM-EVENT-COUNT @ <> OR IF FALSE EXIT THEN
 PSG-SHORT-STATE? 0= IF FALSE EXIT THEN
 FM-CARD-PRESENT @ IF
  guarded 0= IF FALSE EXIT THEN
  sample-tick FM-CARD-HZ 2000000 */ FM-CARD-CLOCK @ <> IF FALSE EXIT THEN
  FM-CARD-BATCH-READY?
 ELSE TRUE THEN ;
: SYNTH-RENDER { cpu-tick | target index raw sample sample-tick fm-sample first fast guarded psg-zero -- }
 cpu-tick 48000 2000000 */ TO target
 TRUE TO first FALSE TO fast FALSE TO guarded FALSE TO psg-zero
 BEGIN SYNTH-INDEX @ target < WHILE
  SYNTH-INDEX @ 1+ TO index
  fast IF
   index 128 * 5 / YM-CYCLE @ MAX psg-zero SYNTH-PSG-TO index 125 * 3 / TO sample-tick
   psg-zero IF 0 ELSE PSG-SAMPLE THEN TO raw
  ELSE
   index PSG-HZ 48000 */ YM-CYCLE @ MAX PSG-TO index 2000000 48000 */ TO sample-tick
   PSG-SAMPLE TO raw
  THEN
  \ Simple DC blocker, followed by a fixed gain. This is not an analog speaker model.
  raw 16 LSHIFT SYNTH-DC @ - 1024 / SYNTH-DC +!
  raw SYNTH-DC @ 16 RSHIFT - 3 * 4 / TO sample
  FM-CARD-PRESENT @ IF
   fast IF sample-tick FM-CARD-RENDER-TO FM-CARD-RENDER-SAMPLE
   ELSE
    sample-tick FM-CARD-HZ 2000000 */ FM-CARD-CLOCK @ >= TO guarded
    sample-tick FM-CARD-TO FM-CARD-SSG-SAMPLE FM-CARD-FM-SAMPLE
   THEN TO fm-sample 3 / TO raw
   raw 16 LSHIFT SYNTH-FM-SSG-DC @ - 1024 / SYNTH-FM-SSG-DC +!
   \ Reserve card headroom without changing the base PSG/BEEP gain.
   raw SYNTH-FM-SSG-DC @ 16 RSHIFT - 8 / fm-sample 8 / +
   sample + TO sample
  THEN
  index sample-tick BEEP-SAMPLE sample +
  -32768 MAX 32767 MIN SYNTH-STORE index SYNTH-INDEX !
  first IF FALSE TO first target index sample-tick guarded SYNTH-BATCH-READY? TO fast
   fast IF
    \ A closed batch cannot change these registers or the level table.
    8 YM-R@ 9 YM-R@ OR 10 YM-R@ OR 31 AND 0= YM-LEVELS @ 0= AND TO psg-zero
   THEN
  THEN
 REPEAT ;
\ Include the PSG step preceding a failing FM sample.
: SYNTH-TO ( cpu-tick -- )
 ['] SYNTH-RENDER CATCH SYNTH-COMMIT-TONES THROW ;
:NONAME ( -- ) CYCLES @ SYNTH-TO ; IS SOUND-SYNC
: SYNTH-RESET ( -- )
 PSG-RESET BEEP-RESET FM-CARD-RESET
 0 SYNTH-COUNT ! 0 SYNTH-INDEX ! 0 SYNTH-DC ! 0 SYNTH-FM-SSG-DC ! ;
: SYNTH-FRAME ( elapsed-cpu-cycles -- ) SYNTH-TO SYNTH-FLUSH ;
