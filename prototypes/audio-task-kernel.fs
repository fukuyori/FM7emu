\ Adapted from fukuyori/PC8801emu for FM7emu; original notices retained.
\ BSD 3-Clause License
\
\ Copyright (c) 2021, Aaron Giles
\ All rights reserved.
\
\ Redistribution and use in source and binary forms, with or without
\ modification, are permitted provided that the following conditions are met:
\
\ 1. Redistributions of source code must retain the above copyright notice, this
\    list of conditions and the following disclaimer.
\
\ 2. Redistributions in binary form must reproduce the above copyright notice,
\    this list of conditions and the following disclaimer in the documentation
\    and/or other materials provided with the distribution.
\
\ 3. Neither the name of the copyright holder nor the names of its
\    contributors may be used to endorse or promote products derived from
\    this software without specific prior written permission.
\
\ THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
\ AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
\ IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
\ DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
\ FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
\ DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
\ SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
\ CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
\ OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
\ OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
\ OPN output_4op algorithms0..7 with explicit feedback history, translated from fixed ymfm.
\ Independent caller-owned pure API: project MIT; see FM_CHANNEL.md.


\ Independent steady-envelope TASK prototype. Not included by the player.
\ Host must call PT-KERNEL-HOST-VALID? before encoding. Worker contexts are
\ reconstructed from validated value fields; no host pointers are transferred.
\ Scope: timers stopped, steady sustain at rate zero, no SSG-EG/CSM, no writes.
ONLY FORTH ALSO FM7 ALSO PC88-FM ALSO PC88-FM-TABLES ALSO PC88-FM-PHASE
ALSO PC88-FM-OPERATOR
ALSO PC88-FM-CHIP ALSO PC88-SSG ALSO PC88-SSG-NOISE
ALSO PC88-SSG-ENVELOPE ALSO PC88-OPN ALSO PC88-OPN-TIMER
ALSO PC88-OPN-PHASE ALSO FM7 DEFINITIONS
: PT-CHANNEL ( ch fm -- addr ) SWAP /FM-CHANNEL * SWAP FM-CHANNELS + + ;
: PT-ALGORITHM ( ch fm -- value ) PT-CHANNEL CELL+ @ ;
: PT-ATTEN ( attenuation -- volume )
 DUP 255 AND CELLS FM-POWER-TABLE + @ SWAP 8 RSHIFT RSHIFT ;

: PT-FM-OPERATOR-SAMPLE-RECORD { phase record tl | attenuation wave value -- signed14 }
 record FM-OP-EG-ATTEN + @ TO attenuation
 attenuation 896 > IF 0 EXIT THEN
 record FM-OP-EG-INVERT + @ IF 512 attenuation - 1023 AND TO attenuation THEN
 tl 3 LSHIFT attenuation + 1023 MIN TO attenuation
 phase FM-WAVE@ TO wave
 wave 32767 AND attenuation 2 LSHIFT + PT-ATTEN TO value
 wave 32768 AND IF value NEGATE ELSE value THEN ;

: PT-FM-OPERATOR-MODULATED-VALIDATED { modulation ch slot fm | record -- signed14 }
 fm FM-OPERATORS + ch 4 * slot + /FM-OPERATOR * + TO record
 record FM-OP-PHASE + @ 10 RSHIFT 1023 AND modulation + record
 slot CELLS FM-OPERATOR-TL-OFFSETS + @ ch + 64 + fm + C@ 127 AND
 PT-FM-OPERATOR-SAMPLE-RECORD ;

: PT-FM-OPERATOR-UNMODULATED-VALIDATED { ch slot fm | record -- signed14 }
 \ ROUTE's constant-zero branches need neither the modulation stack shuffle
 \ nor a signed half-shift. The operator, TL and waveform laws are unchanged.
 fm FM-OPERATORS + ch 4 * slot + /FM-OPERATOR * + TO record
 record FM-OP-PHASE + @ 10 RSHIFT 1023 AND record
 slot CELLS FM-OPERATOR-TL-OFFSETS + @ ch + 64 + fm + C@ 127 AND
 PT-FM-OPERATOR-SAMPLE-RECORD ;

: PT-FM-CHANNEL-OP1-VALIDATED { ch fm | feedback modulation record -- sample }
 fm FM-CHANNELS + ch /FM-CHANNEL * + TO record
 record 2 CELLS + @ TO feedback
 0 TO modulation
 feedback IF record FM-CH-FB-OLDER + @ record FM-CH-FB-NEWER + @ +
  10 feedback - FM-FLOOR-SHIFT TO modulation THEN
 modulation ch 0 fm PT-FM-OPERATOR-MODULATED-VALIDATED ;

: PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED ( modulation ch slot fm -- sample )
 >R >R >R 2/ R> R> R> PT-FM-OPERATOR-MODULATED-VALIDATED ;

: PT-FM-CHANNEL-ROUTE-DETAIL { ch fm | algorithm a b c d -- a b c d algorithm }
 ch fm PT-ALGORITHM TO algorithm
 ch fm PT-FM-CHANNEL-OP1-VALIDATED TO a
 algorithm CASE
 0 OF a ch 1 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      b ch 2 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      c ch 3 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 1 OF ch 1 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO b
      a b + ch 2 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      c ch 3 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 2 OF ch 1 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO b
      b ch 2 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      a c + ch 3 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 3 OF a ch 1 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      ch 2 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO c
      b c + ch 3 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 4 OF a ch 1 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      ch 2 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO c
      c ch 3 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 5 OF a ch 1 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      a ch 2 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      a ch 3 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 6 OF a ch 1 fm PT-FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      ch 2 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO c
      ch 3 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO d ENDOF
 7 OF ch 1 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO b
      ch 2 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO c
      ch 3 fm PT-FM-OPERATOR-UNMODULATED-VALIDATED TO d ENDOF
 ENDCASE a b c d algorithm ;

: PT-FM-CHANNEL-NATIVE-SAMPLE { ch fm | algorithm a b c result -- raw op1 }
 \ Native chip output uses rshift=0. Each operator is bounded by the immutable
 \ power table maximum 8168, so four carriers stay within +/-32672 and the
 \ fixed clip32767 cannot activate. Public arbitrary-clip OUTPUT is unchanged.
 \ Return the already computed
 \ op1 alongside the mix so chip STEP can capture feedback without resampling.
 ch fm PT-FM-CHANNEL-ROUTE-DETAIL TO algorithm TO result TO c TO b TO a
 algorithm 7 = IF result a + TO result THEN
 algorithm 4 >= IF result b + TO result THEN
 algorithm 5 >= IF result c + TO result THEN
 result a ;

: PT-FM-CHANNEL-CAPTURE-SAMPLED { sample ch fm | record -- }
 \ Internal STEP only: all channel/pending checks have completed before commits.
 ch fm PT-CHANNEL TO record sample record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! ;

\ The steady envelope has zero D2R: only the common counter/invert update
\ survives. PHASE and feedback still run on every native tick.
: PT-FM-STEP { fm | record counter a b c sample -- signed16 }
 3 0 DO I fm PT-CHANNEL TO record
  record FM-CH-FB-NEWER + @ record FM-CH-FB-OLDER + !
  record FM-CH-FB-IN + @ record FM-CH-FB-NEWER + ! LOOP
  1 fm FM-PREPARE-COUNT + +!
  fm FM-EG-COUNTER + @ 1+ $FFFFFFFF AND
  DUP 3 AND 3 = IF 1+ $FFFFFFFF AND THEN fm FM-EG-COUNTER + !
  12 0 DO 0 fm FM-OPERATORS + I /FM-OPERATOR * + FM-OP-EG-INVERT + ! LOOP
  fm FM-PHASE-CLOCK-CACHED
  fm FM-CHIP-QUIET? IF
   3 0 DO I fm PT-CHANNEL TO record
    0 record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! LOOP 0 EXIT
  THEN
  0 fm PT-FM-CHANNEL-NATIVE-SAMPLE TO a TO sample
  1 fm PT-FM-CHANNEL-NATIVE-SAMPLE TO b sample + TO sample
  2 fm PT-FM-CHANNEL-NATIVE-SAMPLE TO c sample + FM-DAC-ROUNDTRIP TO sample
  a 0 fm PT-FM-CHANNEL-CAPTURE-SAMPLED
  b 1 fm PT-FM-CHANNEL-CAPTURE-SAMPLED
  c 2 fm PT-FM-CHANNEL-CAPTURE-SAMPLED sample ;
: PT-TONE-CLOCK { | regs count period state -- }
 FM-CARD-TONE SSG>REGS + @ TO regs
 3 0 DO
  FM-CARD-TONE SSG>COUNTS + I CELLS + @ 1+ TO count
  regs I 2* + DUP C@ SWAP 1+ C@ 15 AND 8 LSHIFT OR TO period
  count period >= IF 0 TO count
   FM-CARD-TONE SSG>STATES + I CELLS + DUP @ 1 XOR SWAP ! THEN
  count FM-CARD-TONE SSG>COUNTS + I CELLS + ! LOOP ;
: PT-NOISE-CLOCK { | count state -- }
 FM-CARD-NOISE SN>COUNT + @ 1+ TO count
 count 1 RSHIFT FM-CARD-NOISE SN>REGS + @ 6 + C@ 31 AND >= count 1 <> AND IF
  FM-CARD-NOISE SN>STATE + @ TO state
  state 1 RSHIFT state state 3 RSHIFT XOR 1 AND 16 LSHIFT OR
  FM-CARD-NOISE SN>STATE + ! 0 TO count THEN
 count FM-CARD-NOISE SN>COUNT + ! ;
: PT-ENV-CLOCK { | count regs -- }
 FM-CARD-ENVELOPE SE>COUNT + @ 1+ TO count
 FM-CARD-ENVELOPE SE>REGS + @ 11 + TO regs
 count regs C@ regs 1+ C@ 8 LSHIFT OR >= IF
  FM-CARD-ENVELOPE SE>STATE + DUP @ 1+ $FFFFFFFF AND SWAP ! 0 TO count THEN
 count FM-CARD-ENVELOPE SE>COUNT + ! ;
: PT-ENV-VOLUME { | state shape cont attack alternate hold -- level }
 FM-CARD-ENVELOPE SE>STATE + @ TO state
 FM-CARD-ENVELOPE SE>REGS + @ 13 + C@ TO shape
 shape 3 RSHIFT 1 AND TO cont shape 2 RSHIFT 1 AND TO attack
 shape 1 RSHIFT 1 AND TO alternate shape 1 AND TO hold
 hold cont 1 XOR OR state 32 >= AND IF
  32 FM-CARD-ENVELOPE SE>STATE + ! attack alternate XOR cont AND IF 31 ELSE 0 THEN
 ELSE alternate IF attack state 5 RSHIFT 1 AND XOR TO attack THEN
  state 31 AND attack IF 0 ELSE 31 THEN XOR THEN ;
: PT-PHASE-COMMIT { at native | phase next steps -- }
 FM-CARD-PHASE TO phase at 4 / 1+ 4 * TO next
 next phase OPH>NEXT-GRID + @ - 4 / TO steps
 phase OPH>INDEX + DUP @ steps + $FFFFFFFF AND SWAP !
 next phase OPH>NEXT-GRID + ! at phase OPH>NOW + !
 native IF 1 phase OPH>TICKS + +! THEN ;
: PT-NEXT-NATIVE { | phase index repeat distance -- at }
 FM-CARD-PHASE TO phase phase OPH>INDEX + @ TO index
 phase OPH>SCALE + @ 3 * TO repeat
 repeat index repeat MOD - repeat MOD $100000000 index - MIN TO distance
 phase OPH>NEXT-GRID + @ distance 4 * + ;
: PT-CARD-TO { cpu-tick | target due -- }
 cpu-tick 1228800 2000000 */ TO target
 BEGIN FM-CARD-NATIVE-DUE @ FM-CARD-SSG-DUE @ MIN TO due due target <= WHILE
  due FM-CARD-NATIVE-DUE @ = IF
   due TRUE PT-PHASE-COMMIT FM-CARD-FM PT-FM-STEP FM-CARD-DAC !
   PT-NEXT-NATIVE FM-CARD-NATIVE-DUE ! THEN
  due FM-CARD-SSG-DUE @ = IF
   PT-TONE-CLOCK PT-NOISE-CLOCK PT-ENV-CLOCK
   FM-CARD-SSG-CLOCKS @ FM-CARD-SSG-DUE +! THEN
 REPEAT target FALSE PT-PHASE-COMMIT
 target FM-CARD-TIMER OPT>NOW + ! target FM-CARD-CLOCK !
 FM-CARD-TIMER OPT>STATUS + @ 3 AND FM-CARD-OPN OPN>STATUS + ! ;
: PT-CARD-SAMPLE { | noise envelope regs mixer volume total -- sum3 signed16 }
 FM-CARD-TONE SSG>REGS + @ TO regs
 regs 8 + C@ regs 9 + C@ OR regs 10 + C@ OR 31 AND 0= IF
  0 FM-CARD-DAC @ EXIT THEN
 FM-CARD-NOISE SN>STATE + @ 1 AND TO noise
 PT-ENV-VOLUME TO envelope regs 7 + C@ TO mixer 0 TO total
 3 0 DO
  mixer I RSHIFT 1 AND FM-CARD-TONE SSG>STATES + I CELLS + @ OR
  mixer I 3 + RSHIFT 1 AND noise OR AND IF
   regs I 8 + + C@ TO volume
   volume 16 AND IF envelope ELSE volume 15 AND 2* DUP IF 1 OR THEN THEN
   CELLS SSG-AMPLITUDES + @ total + TO total THEN
 LOOP total FM-CARD-DAC @ ;

\ Host-only admission predicate. It intentionally retains public guards and
\ CATCH and is never reachable from PT-CARD-TO or worker compute entrypoints.
: PT-KERNEL-CHECK { cpu-target | target fm record ch slot count -- flag }
 cpu-target 0 1000000000000 WITHIN 0= IF FALSE EXIT THEN
 cpu-target 1228800 2000000 */ TO target
 FM-CARD-PRESENT @ 0= IF FALSE EXIT THEN
 FM-CARD-BATCH-CHECK
 target FM-CARD-CLOCK @ < IF FALSE EXIT THEN
 target FM-CARD-PHASE OPH-TIME-CHECK
 FM-CARD-PHASE OPH>TICKS + @ 0 1000000000000 WITHIN 0= IF FALSE EXIT THEN
 FM-CARD-TIMER OPT>DEADLINE-A + @ 0>=
 FM-CARD-TIMER OPT>DEADLINE-B + @ 0>= OR IF FALSE EXIT THEN
 FM-CARD-FM TO fm
 fm FM-MODIFIED + @ IF FALSE EXIT THEN
 39 fm FM-REG@ 192 AND IF FALSE EXIT THEN
 target FM-CARD-CLOCK @ - 24 / 2 + TO count
 fm FM-PREPARE-COUNT + @ DUP 0< SWAP count + 4096 >= OR IF FALSE EXIT THEN
 fm FM-EG-COUNTER + @ 0 $100000000 WITHIN 0= IF FALSE EXIT THEN
 3 0 DO I fm FM-CHANNEL DUP FM-CH-FB-PENDING + @ IF DROP FALSE UNLOOP EXIT THEN
  DUP CELL+ @ 0 8 WITHIN SWAP 2 CELLS + @ 0 8 WITHIN AND 0= IF FALSE UNLOOP EXIT THEN
 LOOP
 12 0 DO
  I 4 / TO ch I 4 MOD TO slot ch slot fm FM-OPERATOR TO record
  record FM-OP-EG-STAGE + @ FM-EG-SUSTAIN <>
  ch slot fm FM-D2R@ 0<> OR ch slot fm FM-SSG-EG-ENABLE? OR
  record FM-OP-CSM-LIVE + @ 0<> OR IF FALSE UNLOOP EXIT THEN
 LOOP TRUE ;
: PT-KERNEL-HOST-VALID? ( cpu-target -- flag )
 ['] PT-KERNEL-CHECK CATCH DUP IF 2DROP FALSE ELSE DROP THEN ;

: PT-KERNEL-VALID? { cpu-target | target fm record ch slot offset scale -- flag }
 cpu-target 0 1000000000000 WITHIN 0= IF FALSE EXIT THEN
 cpu-target 1228800 2000000 */ TO target
 FM-CARD-PRESENT @ 0= IF FALSE EXIT THEN
 FM-CARD-CLOCK @ 0 target 1+ WITHIN 0= IF FALSE EXIT THEN
 FM-CARD-PHASE OPH>SCALE + @ TO scale
 scale 2 = scale 3 = OR scale 6 = OR 0= IF FALSE EXIT THEN
 FM-CARD-PHASE OPH>NOW + @ FM-CARD-CLOCK @ <> IF FALSE EXIT THEN
 FM-CARD-PHASE OPH>NEXT-GRID + @ FM-CARD-CLOCK @ 4 / 1+ 4 * <> IF FALSE EXIT THEN
 FM-CARD-PHASE OPH>INDEX + @ 0 $100000000 WITHIN 0= IF FALSE EXIT THEN
 FM-CARD-PHASE OPH>TICKS + @ 0 1000000000000 WITHIN 0= IF FALSE EXIT THEN
 FM-CARD-NATIVE-DUE @ PT-NEXT-NATIVE <> IF FALSE EXIT THEN
 FM-CARD-SSG-DUE @ FM-CARD-CLOCK @ < IF FALSE EXIT THEN
 FM-CARD-SSG-DUE @ FM-CARD-CLOCK @ 17 + >= IF FALSE EXIT THEN
 FM-CARD-SSG-CLOCKS @ DUP 4 = OVER 8 = OR SWAP 16 = OR 0= IF FALSE EXIT THEN
 FM-CARD-OPN OPN>PRESCALE + @ scale <> IF FALSE EXIT THEN
 FM-CARD-SSG-CLOCKS @ scale CASE 6 OF 16 ENDOF 3 OF 8 ENDOF 4 SWAP ENDCASE <> IF FALSE EXIT THEN
 FM-CARD-TIMER OPT>NOW + @ FM-CARD-CLOCK @ <> IF FALSE EXIT THEN
 FM-CARD-TIMER OPT>STATUS + @ 0 4 WITHIN 0= IF FALSE EXIT THEN
 3 0 DO
  FM-CARD-TONE SSG>COUNTS + I CELLS + @ 0 4096 WITHIN
  FM-CARD-TONE SSG>STATES + I CELLS + @ 0 2 WITHIN AND 0= IF FALSE UNLOOP EXIT THEN
 LOOP
 FM-CARD-NOISE SN>COUNT + @ 0 64 WITHIN
 FM-CARD-NOISE SN>STATE + @ 0 131072 WITHIN AND
 FM-CARD-ENVELOPE SE>COUNT + @ 0 65536 WITHIN AND
 FM-CARD-ENVELOPE SE>STATE + @ 0 $100000000 WITHIN AND 0= IF FALSE EXIT THEN
 FM-CARD-TIMER OPT>DEADLINE-A + @ 0>=
 FM-CARD-TIMER OPT>DEADLINE-B + @ 0>= OR IF FALSE EXIT THEN
 FM-CARD-FM TO fm
 fm FM-MODIFIED + @ IF FALSE EXIT THEN
 fm 39 + C@ 192 AND IF FALSE EXIT THEN
 fm FM-PREPARE-COUNT + @ DUP 0<
 SWAP target FM-CARD-CLOCK @ - 24 / 2 + + 4096 >= OR IF FALSE EXIT THEN
 fm FM-EG-COUNTER + @ 0 $100000000 WITHIN 0= IF FALSE EXIT THEN
 3 0 DO I fm PT-CHANNEL TO record
  record FM-CH-FB-PENDING + @ IF FALSE UNLOOP EXIT THEN
  record CELL+ @ 0 8 WITHIN record 2 CELLS + @ 0 8 WITHIN AND 0= IF FALSE UNLOOP EXIT THEN
  record FM-CH-FB-OLDER + @ -8168 8169 WITHIN
  record FM-CH-FB-NEWER + @ -8168 8169 WITHIN AND
  record FM-CH-FB-IN + @ -8168 8169 WITHIN AND 0= IF FALSE UNLOOP EXIT THEN
 LOOP
 12 0 DO
  I 4 / TO ch I 4 MOD TO slot
  slot CELLS FM-OPERATOR-TL-OFFSETS + @ ch + TO offset
  fm FM-OPERATORS + I /FM-OPERATOR * + TO record
  record FM-OP-EG-STAGE + @ FM-EG-SUSTAIN <>
  fm offset + 112 + C@ 31 AND 0<> OR
  fm offset + 144 + C@ 8 AND 0<> OR
  record FM-OP-CSM-LIVE + @ 0<> OR IF FALSE UNLOOP EXIT THEN
  record @ 0= record FM-OP-EG-KEY + @ 1 <> OR IF FALSE UNLOOP EXIT THEN
  record FM-OP-EG-ATTEN + @ 0 1024 WITHIN
  record FM-OP-PHASE + @ 0 $100000000 WITHIN AND
  record FM-OP-PHASE-STEP-CACHE + @ 0 2097152 WITHIN AND 0= IF FALSE UNLOOP EXIT THEN
 LOOP TRUE ;
ONLY FORTH ALSO FM7 DEFINITIONS
