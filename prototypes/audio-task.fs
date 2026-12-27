\ Finite, device-free audio TASK experiment. MIT. Not loaded by play.fs.
\ Only callers with PT-VALID? and PT-READY? may prepare a request.
[UNDEFINED] FM7 [IF] INCLUDE src/fm7.fs [THEN]
INCLUDE prototypes/audio-task-state.fs
INCLUDE prototypes/audio-task-kernel.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
64 CONSTANT PT-HEADER-BYTES
PT-HEADER-BYTES PT-STATE-BYTES + CONSTANT PT-PACKET-BYTES
1179468097 CONSTANT PT-MAGIC
1 CONSTANT PT-VERSION
800 CONSTANT PT-MAX-SAMPLES
: PT-BOOL? ( value -- flag ) DUP 0= SWAP -1 = OR ;
: PT-BASE-READY? { target | samples -- flag }
 target 0 2000000001 WITHIN 0= IF FALSE EXIT THEN
 target 48000 2000000 */ SYNTH-INDEX @ - TO samples
 samples 0 PT-MAX-SAMPLES 1+ WITHIN 0= IF FALSE EXIT THEN
 SYNTH-INDEX @ 0< SYNTH-COUNT @ 0<> OR IF FALSE EXIT THEN
 SYNTH-DC @ 0 2147483648 WITHIN 0= IF FALSE EXIT THEN
 SYNTH-FM-SSG-DC @ 0 2147483648 WITHIN 0= IF FALSE EXIT THEN
 YM-CYCLE @ 0 2000000001 WITHIN 0= IF FALSE EXIT THEN
 \ Bound work on the first sample too: a stale oscillator clock must not
 \ turn an 800-sample request into millions of catch-up generator steps.
 YM-CYCLE @ SYNTH-INDEX @ PSG-HZ 48000 */ <> IF FALSE EXIT THEN
 FM-CARD-CLOCK @ SYNTH-INDEX @ 2000000 48000 */
 FM-CARD-HZ 2000000 */ <> IF FALSE EXIT THEN
 YM-SLOW @ YM-EVENT-COUNT @ YM-EVENT-INDEX @ <> OR IF FALSE EXIT THEN
 YM-EVENT-COUNT @ 0 1025 WITHIN 0= IF FALSE EXIT THEN
 PSG-SHORT-STATE? 0= IF FALSE EXIT THEN
 YM-LFSR @ 1 131072 WITHIN 0= IF FALSE EXIT THEN
 YM-ENV-STEP @ 0 32 WITHIN 0= IF FALSE EXIT THEN
 YM-ENV-ATTACK @ DUP 0= SWAP 31 = OR 0= IF FALSE EXIT THEN
 YM-ENV-HOLD @ PT-BOOL? YM-ENV-ALTERNATE @ PT-BOOL? AND
 YM-ENV-HOLDING @ PT-BOOL? AND 0= IF FALSE EXIT THEN
 16 0 DO YM-REGS I CELLS + @ 0 256 WITHIN 0= IF FALSE UNLOOP EXIT THEN LOOP
 3 0 DO YM-TONE-HIGH I CELLS + @ PT-BOOL? 0= IF FALSE UNLOOP EXIT THEN LOOP
 32 0 DO YM-LEVELS I CELLS + @ 0 32768 WITHIN 0= IF FALSE UNLOOP EXIT THEN LOOP
 TRUE ;
: PT-PCM! { value address -- }
 value 255 AND address C! value 8 RSHIFT 255 AND address 1+ C! ;
: PT-RENDER { cpu-tick | target index raw sample sample-tick fm-sample -- }
 cpu-tick 48000 2000000 */ TO target
 BEGIN SYNTH-INDEX @ target < WHILE
  SYNTH-INDEX @ 1+ TO index
  index PSG-HZ 48000 */ YM-CYCLE @ MAX FALSE SYNTH-PSG-TO
  PSG-SAMPLE TO raw
  raw 16 LSHIFT SYNTH-DC @ - 1024 / SYNTH-DC +!
  raw SYNTH-DC @ 16 RSHIFT - 3 * 4 / TO sample
  index 2000000 48000 */ TO sample-tick
  sample-tick PT-CARD-TO PT-CARD-SAMPLE TO fm-sample 3 / TO raw
  raw 16 LSHIFT SYNTH-FM-SSG-DC @ - 1024 / SYNTH-FM-SSG-DC +!
  raw SYNTH-FM-SSG-DC @ 16 RSHIFT - 8 / fm-sample 8 / + sample + TO sample
  index sample-tick BEEP-SAMPLE sample + -32768 MAX 32767 MIN
  SYNTH-SAMPLES SYNTH-COUNT @ 2* + PT-PCM!
  1 SYNTH-COUNT +! index SYNTH-INDEX !
 REPEAT ;
\ Defined after the kernel's target-specific numeric admission predicate.
: PT-READY? { target -- flag }
 target PT-BASE-READY? IF target PT-KERNEL-VALID? ELSE FALSE THEN ;
: PT-WORK { input length | target -- input length }
 length PT-PACKET-BYTES <> IF input length EXIT THEN
 -1 input 7 CELLS + ! 0 input 6 CELLS + !
 input @ PT-MAGIC <> input CELL+ @ PT-VERSION <> OR
 input 5 CELLS + @ PT-STATE-BYTES <> OR IF input length EXIT THEN
 input 4 CELLS + @ TO target
 input PT-HEADER-BYTES + PT-DECODE
 target PT-READY? 0= IF -2 input 7 CELLS + ! input length EXIT THEN
 target PT-RENDER
 input PT-HEADER-BYTES + PT-ENCODE
 SYNTH-COUNT @ 2* input 6 CELLS + ! 0 input 7 CELLS + !
 input length ;
: PT-REQUEST { target sequence generation packet -- }
 PT-VALID? target PT-READY? AND target PT-KERNEL-HOST-VALID? AND
 0= ABORT" interval outside prototype domain"
 packet PT-HEADER-BYTES ERASE
 PT-MAGIC packet ! PT-VERSION packet CELL+ !
 sequence packet 2 CELLS + ! generation packet 3 CELLS + !
 target packet 4 CELLS + ! PT-STATE-BYTES packet 5 CELLS + !
 packet PT-HEADER-BYTES + PT-ENCODE ;
