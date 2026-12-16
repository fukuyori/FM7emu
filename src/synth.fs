\ Clocked 48 kHz mono synthesis (MIT). Host output is a sink; headless uses 2DROP.
\ I/O first renders preceding samples, so later register writes cannot alter the past.
CREATE SYNTH-SAMPLES 4096 2* ALLOT
VARIABLE SYNTH-COUNT VARIABLE SYNTH-INDEX VARIABLE SYNTH-DC
DEFER SYNTH-SINK ( address frames -- ) ' 2DROP IS SYNTH-SINK
: SYNTH-FLUSH ( -- )
 SYNTH-COUNT @ IF SYNTH-SAMPLES SYNTH-COUNT @ SYNTH-SINK 0 SYNTH-COUNT ! THEN ;
: SYNTH-STORE ( sample -- )
 SYNTH-COUNT @ 4096 = IF SYNTH-FLUSH THEN
 SYNTH-SAMPLES SYNTH-COUNT @ 2* + YM-LE! 1 SYNTH-COUNT +! ;
: SYNTH-TO { cpu-tick | target index raw sample -- }
 cpu-tick 48000 2000000 */ TO target
 BEGIN SYNTH-INDEX @ target < WHILE
  SYNTH-INDEX @ 1+ TO index
  index PSG-HZ 48000 */ YM-CYCLE @ MAX YM-TO
  PSG-SAMPLE TO raw
  \ Simple DC blocker, followed by a fixed gain. This is not an analog speaker model.
  raw 16 LSHIFT SYNTH-DC @ - 1024 / SYNTH-DC +!
  raw SYNTH-DC @ 16 RSHIFT - 3 * 4 / TO sample
  index index 2000000 48000 */ BEEP-SAMPLE sample +
  -32768 MAX 32767 MIN SYNTH-STORE index SYNTH-INDEX !
 REPEAT ;
:NONAME ( -- ) CYCLES @ SYNTH-TO ; IS SOUND-SYNC
: SYNTH-RESET ( -- )
 PSG-RESET BEEP-RESET 0 SYNTH-COUNT ! 0 SYNTH-INDEX ! 0 SYNTH-DC ! ;
: SYNTH-FRAME ( elapsed-cpu-cycles -- ) SYNTH-TO SYNTH-FLUSH ;
