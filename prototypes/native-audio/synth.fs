\ Private mixer for PARTS32 and the unchanged built-in PSG/BEEP. FM7emu (MIT).
\ Base samples retain their original CPU timestamp. A native frame is emitted
\ only at ceil(index*chip-hz/rate); retain a pending base sample across that edge.
CREATE SYNTH-SAMPLES 4096 2* ALLOT
VARIABLE SYNTH-COUNT VARIABLE SYNTH-INDEX VARIABLE SYNTH-DC VARIABLE SYNTH-FM-SSG-DC
CREATE NS-BASE 8192 CELLS ALLOT VARIABLE NS-HEAD VARIABLE NS-COUNT
DEFER SYNTH-SINK ' 2DROP IS SYNTH-SINK
: NS-CHECK ( -- )
 NS-HEAD @ 0 8192 WITHIN NS-COUNT @ 0 8193 WITHIN AND
 SYNTH-COUNT @ 0 4097 WITHIN AND SYNTH-INDEX @ 0>= AND
 0= IF NC-STATE-ERROR THROW THEN ;
: SYNTH-FLUSH ( -- )
 SYNTH-COUNT @ IF SYNTH-SAMPLES SYNTH-COUNT @ SYNTH-SINK 0 SYNTH-COUNT ! THEN ;
: SYNTH-LE! ( sample address -- ) YM-LE! ;
: SYNTH-STORE ( sample -- )
 SYNTH-COUNT @ 4096 = IF SYNTH-FLUSH THEN
 SYNTH-SAMPLES SYNTH-COUNT @ 2* + SYNTH-LE! 1 SYNTH-COUNT +! ;
: NS-APPEND ( sample -- )
 NS-COUNT @ 8192 = IF -528 THROW THEN
 NS-BASE NS-HEAD @ NS-COUNT @ + 8192 MOD CELLS + ! 1 NS-COUNT +! ;
: NS-MIX { | sample raw fm -- }
 BEGIN NS-COUNT @ 0> FM-CARD-PRESENT @ IF NC-COUNT @ 0> AND THEN WHILE
  \ Do not consume the next base/card pair or update its DC state until the
  \ previous full block has been accepted. A throwing sink can then retry it.
  SYNTH-COUNT @ 4096 = IF
   SYNTH-FLUSH NS-CHECK FM-CARD-PRESENT @ IF NC-LIVE THEN
  THEN
  \ A sink is an external callback and may have reset the owner.
  NS-COUNT @ 0= IF EXIT THEN
  FM-CARD-PRESENT @ IF NC-COUNT @ 0= IF EXIT THEN THEN
  NS-BASE NS-HEAD @ CELLS + @ TO sample
  NS-HEAD @ 1+ 8192 MOD NS-HEAD ! -1 NS-COUNT +!
  FM-CARD-PRESENT @ IF
   NC-POP TO fm 3 / TO raw
   raw 16 LSHIFT SYNTH-FM-SSG-DC @ - 1024 / SYNTH-FM-SSG-DC +!
   raw SYNTH-FM-SSG-DC @ 16 RSHIFT - 8 / fm 8 / + sample + TO sample
  THEN sample -32768 MAX 32767 MIN SYNTH-STORE
 REPEAT ;
: NS-BASE-TO { target | index raw sample tick -- }
 BEGIN SYNTH-INDEX @ target < WHILE
  SYNTH-INDEX @ 1+ TO index
  index PSG-HZ 48000 */ YM-CYCLE @ MAX PSG-TO
  index 2000000 48000 */ TO tick PSG-SAMPLE TO raw
  raw 16 LSHIFT SYNTH-DC @ - 1024 / SYNTH-DC +!
  raw SYNTH-DC @ 16 RSHIFT - 3 * 4 / TO sample
  index tick BEEP-SAMPLE sample + NS-APPEND index SYNTH-INDEX !
 REPEAT ;
: SYNTH-TO { cpu-tick | target step tick -- }
 NS-CHECK FM-CARD-PRESENT @ IF NC-LIVE THEN
 cpu-tick 48000 2000000 */ TO target
 BEGIN SYNTH-INDEX @ target < WHILE
  target SYNTH-INDEX @ 2048 + MIN TO step
  step target = IF cpu-tick ELSE step 2000000 48000 */ THEN TO tick
  step NS-BASE-TO tick FM-CARD-TO NS-MIX
 REPEAT
 cpu-tick FM-CARD-TO NS-MIX ;
:NONAME CYCLES @ SYNTH-TO ; IS SOUND-SYNC
: SYNTH-RESET ( -- )
 PSG-RESET BEEP-RESET FM-CARD-RESET
 0 SYNTH-COUNT ! 0 SYNTH-INDEX ! 0 SYNTH-DC ! 0 SYNTH-FM-SSG-DC !
 0 NS-HEAD ! 0 NS-COUNT ! ;
: SYNTH-FRAME ( elapsed-cpu-cycles -- ) SYNTH-TO SYNTH-FLUSH ;
