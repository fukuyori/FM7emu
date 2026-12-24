\ SSG sample arithmetic below is adapted from ymfm; retained license follows.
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
\ FM-7 YM2203 expansion-card glue (MIT). Reusable core retains BSD notices.
\ Board wiring: YS reverse-engineered FM-7 card schematic; not FM77AV ports.
[UNDEFINED] PC88-OPN [IF] INCLUDE src/audio/opn.fs [THEN]
ALSO PC88-FM ALSO PC88-FM-CHIP ALSO PC88-SSG ALSO PC88-SSG-NOISE
ALSO PC88-SSG-ENVELOPE ALSO PC88-OPN ALSO PC88-OPN-TIMER ALSO PC88-OPN-PHASE
ALSO FM7 DEFINITIONS
1228800 CONSTANT FM-CARD-HZ
VARIABLE FM-CARD-PRESENT TRUE FM-CARD-PRESENT !
CREATE FM-CARD-FM /FM ALLOT CREATE FM-CARD-OPN /OPN ALLOT
CREATE FM-CARD-TIMER /OPT ALLOT CREATE FM-CARD-PHASE /OPH ALLOT
CREATE FM-CARD-TONE /SSG-TONE ALLOT CREATE FM-CARD-NOISE /SSG-NOISE ALLOT
CREATE FM-CARD-ENVELOPE /SSG-ENVELOPE ALLOT
VARIABLE FM-CARD-CLOCK VARIABLE FM-CARD-SSG-DUE VARIABLE FM-CARD-DAC
VARIABLE FM-CARD-COMMAND VARIABLE FM-CARD-DATA
VARIABLE FM-CARD-DEADLINE
VARIABLE FM-CARD-TIMER-DUE VARIABLE FM-CARD-NATIVE-DUE VARIABLE FM-CARD-SSG-CLOCKS
DEFER FM-CARD-IRQ-UPDATE ' NOOP IS FM-CARD-IRQ-UPDATE
\ Host controller integration is separate; callbacks receive chip clock and OPN.
DEFER FM-CARD-PORT-A-IN DEFER FM-CARD-PORT-B-IN
: FM-CARD-UNPRESSED ( now opn -- byte ) 2DROP $FF ;
' FM-CARD-UNPRESSED IS FM-CARD-PORT-A-IN
' FM-CARD-UNPRESSED IS FM-CARD-PORT-B-IN
: FM-CARD-IRQ? ( -- flag )
 FM-CARD-PRESENT @ IF FM-CARD-TIMER OPT-IRQ@ 0<> ELSE FALSE THEN ;
: FM-CARD-IRQ-OBSERVE ( line now timer -- ) 2DROP DROP FM-CARD-IRQ-UPDATE ;
: FM-CARD-SSG-DIVIDER ( -- clocks )
 FM-CARD-OPN OPN-PRESCALE@ CASE 6 OF 16 ENDOF 3 OF 8 ENDOF 4 SWAP ENDCASE ;
: FM-CARD-DEADLINE-UPDATE ( -- )
 FM-CARD-TIMER OPT-NEXT-DUE DUP FM-CARD-TIMER-DUE !
 DUP 0< IF DROP 9223372036854775807 ELSE
  2000000 FM-CARD-HZ */MOD SWAP IF 1+ THEN THEN FM-CARD-DEADLINE ! ;
: FM-CARD-RESET ( -- )
 FM-CARD-FM FM-CARD-TIMER OPT-INIT FM-CARD-FM FM-CARD-OPN OPN-INIT
 FM-CARD-PHASE OPH-INIT
 FM-CARD-PHASE OPH-NEXT-NATIVE@ FM-CARD-NATIVE-DUE !
 FM-CARD-SSG-DIVIDER FM-CARD-SSG-CLOCKS !
 FM-CARD-OPN OPN>SSG + DUP FM-CARD-TONE SSG-TONE-INIT
 DUP FM-CARD-NOISE SSG-NOISE-INIT FM-CARD-ENVELOPE SSG-ENVELOPE-INIT
 ['] FM-CARD-PORT-A-IN ['] FM-CARD-PORT-B-IN FM-CARD-OPN OPN-INPUTS!
 ['] FM-CARD-IRQ-OBSERVE FM-CARD-TIMER OPT-IRQ-OBSERVER!
 0 FM-CARD-CLOCK ! 0 FM-CARD-SSG-DUE ! 0 FM-CARD-DAC !
 0 FM-CARD-COMMAND ! 0 FM-CARD-DATA ! FM-CARD-DEADLINE-UPDATE FM-CARD-IRQ-UPDATE ;
: FM-CARD-PHASE-COMMIT { at native | phase next steps -- }
 FM-CARD-PHASE TO phase
 \ The enclosing event loop has visited every native tick up to this point.
 \ Keep the current index origin, including its 32-bit wrap, when skipping grids.
 native phase OPH>TICKS + @ 9223372036854775807 = AND IF
  at phase OPH-BEFORE at phase OPH-SAMPLE DROP EXIT
 THEN
 at 4 / 1+ 4 * TO next
 next phase OPH>NEXT-GRID + @ - 4 / TO steps
 phase OPH>INDEX + DUP @ steps + $FFFFFFFF AND SWAP !
 next phase OPH>NEXT-GRID + ! at phase OPH>NOW + !
 native IF 1 phase OPH>TICKS + +! THEN ;
: FM-CARD-TO-INNER { target | due timer-due native-due ssg-clocks -- }
 FM-CARD-NATIVE-DUE @ TO native-due
 FM-CARD-TIMER-DUE @ TO timer-due
 FM-CARD-SSG-CLOCKS @ TO ssg-clocks
 BEGIN
  native-due FM-CARD-SSG-DUE @ MIN TO due
  timer-due 0>= IF due timer-due MIN TO due THEN
  due target <= WHILE
  due timer-due = IF
   due FM-CARD-TIMER OPT-ADVANCE FM-CARD-DEADLINE-UPDATE
   FM-CARD-TIMER-DUE @ TO timer-due
  THEN
  due native-due = IF
   due TRUE FM-CARD-PHASE-COMMIT
   FM-CARD-FM FM-CHIP-STEP FM-CARD-DAC !
   FM-CARD-PHASE OPH-NEXT-NATIVE@ TO native-due
   native-due FM-CARD-NATIVE-DUE !
  THEN
  due FM-CARD-SSG-DUE @ = IF
   FM-CARD-TONE SSG-TONE-CLOCK FM-CARD-NOISE SSG-NOISE-CLOCK
   FM-CARD-ENVELOPE SSG-ENVELOPE-CLOCK
   ssg-clocks FM-CARD-SSG-DUE +!
  THEN
 REPEAT
 \ Consume the remaining non-native output grid before a same-time bus write.
 \ Otherwise a new prescaler could retrospectively turn that grid into a tick.
 target FALSE FM-CARD-PHASE-COMMIT
 \ No timer is due: all due events, including CSM/IRQ callbacks, ran above.
 target FM-CARD-TIMER OPT>NOW + ! target FM-CARD-CLOCK !
 FM-CARD-TIMER OPT>STATUS + @ 3 AND FM-CARD-OPN OPN>STATUS + ! ;
\ Closed renderer counterpart of TO-INNER. No external callback can run in
\ this batch: BATCH-CHECK excludes active timers and SYNTH excludes sink flush.
\ Keep timer/clock/feedback work and PHASE-COMMIT's saturation fallback intact.
: FM-CARD-RENDER-INNER { target | due timer-due native-due ssg-clocks -- }
 FM-CARD-NATIVE-DUE @ TO native-due
 FM-CARD-TIMER-DUE @ TO timer-due
 FM-CARD-SSG-CLOCKS @ TO ssg-clocks
 BEGIN
  native-due FM-CARD-SSG-DUE @ MIN TO due
  timer-due 0>= IF due timer-due MIN TO due THEN
  due target <= WHILE
  due timer-due = IF
   due FM-CARD-TIMER OPT-ADVANCE FM-CARD-DEADLINE-UPDATE
   FM-CARD-TIMER-DUE @ TO timer-due
  THEN
  due native-due = IF
   due TRUE FM-CARD-PHASE-COMMIT
   FM-CARD-FM FM-CHIP-STEP FM-CARD-DAC !
   FM-CARD-PHASE OPH-NEXT-NATIVE-INNER TO native-due
   native-due FM-CARD-NATIVE-DUE !
  THEN
  due FM-CARD-SSG-DUE @ = IF
   FM-CARD-TONE SSG-TONE-CLOCK FM-CARD-NOISE SSG-NOISE-CLOCK
   FM-CARD-ENVELOPE SSG-ENVELOPE-CLOCK
   ssg-clocks FM-CARD-SSG-DUE +!
  THEN
 REPEAT
 target FALSE FM-CARD-PHASE-COMMIT
 target FM-CARD-TIMER OPT>NOW + ! target FM-CARD-CLOCK !
 FM-CARD-TIMER OPT>STATUS + @ 3 AND FM-CARD-OPN OPN>STATUS + ! ;
: FM-CARD-TO { maincycles | target due timer-due native-due ssg-clocks -- }
 FM-CARD-PRESENT @ 0= IF EXIT THEN
 maincycles FM-CARD-HZ 2000000 */ TO target
 target FM-CARD-CLOCK @ < IF EXIT THEN
 \ Public component guards remain unchanged; this owner checks once per batch.
 FM-CARD-PHASE OPH-CHECK DROP target FM-CARD-PHASE OPH-TIME-CHECK
 FM-CARD-TIMER OPT-MUTABLE DROP
 target FM-CARD-TIMER OPT>NOW + @ < IF OPT-TIME-ERROR THROW THEN
 FM-CARD-OPN OPN-CHECK DROP
 target FM-CARD-TO-INNER ;
\ Only the closed renderer batch calls this after its public first sample.
: FM-CARD-RENDER-TO ( maincycles -- ) 384 * 625 / FM-CARD-RENDER-INNER ;
: FM-CARD-BATCH-CHECK ( -- )
 FM-CARD-PHASE OPH-CHECK DROP FM-CARD-CLOCK @ FM-CARD-PHASE OPH-TIME-CHECK
 FM-CARD-TIMER OPT-MUTABLE DROP
 FM-CARD-TIMER OPT>NOW + @ FM-CARD-CLOCK @ <> IF OPT-TIME-ERROR THROW THEN
 FM-CARD-TIMER OPT-NEXT-DUE 0>= IF OPT-STATE-ERROR THROW THEN
 FM-CARD-OPN OPN-CHECK DROP FM-CARD-TONE SSG-CHECK DROP
 FM-CARD-NOISE SSG-NOISE-CHECK DROP FM-CARD-ENVELOPE SSG-ENVELOPE-CHECK DROP ;
: FM-CARD-BATCH-READY? ( -- flag ) ['] FM-CARD-BATCH-CHECK CATCH 0= ;
: FM-CARD-NEXT ( -- maincycles )
 FM-CARD-PRESENT @ IF FM-CARD-DEADLINE @ ELSE 9223372036854775807 THEN ;
: FM-CARD-FM-SAMPLE ( -- signed16 ) FM-CARD-PRESENT @ IF FM-CARD-DAC @ ELSE 0 THEN ;
: FM-CARD-SSG-SAMPLE-INNER { | noise-bit envelope-level regs mixer volume total -- sum3 }
 FM-CARD-TONE SSG>REGS + @ TO regs
 \ Fixed zero volume is silent regardless of the running tone/noise counters.
 \ Include bit4 so envelope-controlled channels always take the normal path.
 regs 8 + C@ regs 9 + C@ OR regs 10 + C@ OR 31 AND 0= IF 0 EXIT THEN
 FM-CARD-NOISE SSG-NOISE-BIT@ TO noise-bit
 FM-CARD-ENVELOPE SSG-ENVELOPE-VOLUME TO envelope-level
 \ This owner has three known channels and validated contexts. Avoid repeated
 \ public SSG-OUTPUT argument checks for each channel; preserve its arithmetic.
 regs 7 + C@ TO mixer 0 TO total
 3 0 DO
  mixer I RSHIFT 1 AND FM-CARD-TONE SSG>STATES + I CELLS + @ OR
  mixer I 3 + RSHIFT 1 AND noise-bit OR AND IF
   regs I 8 + + C@ TO volume
   volume 16 AND IF envelope-level ELSE volume 15 AND 2* DUP IF 1 OR THEN THEN
   CELLS SSG-AMPLITUDES + @ total + TO total
  THEN
 LOOP total ;
\ Validated closed batch only; keep the guarded sample path for public calls.
: FM-CARD-RENDER-SSG-SAMPLE { | noise-bit envelope-level regs mixer volume total -- sum3 }
 FM-CARD-TONE SSG>REGS + @ TO regs
 regs 8 + C@ regs 9 + C@ OR regs 10 + C@ OR 31 AND 0= IF 0 EXIT THEN
 FM-CARD-NOISE SN>STATE + @ 1 AND TO noise-bit
 FM-CARD-ENVELOPE SSG-ENVELOPE-VOLUME-INNER TO envelope-level
 regs 7 + C@ TO mixer 0 TO total
 3 0 DO
  mixer I RSHIFT 1 AND FM-CARD-TONE SSG>STATES + I CELLS + @ OR
  mixer I 3 + RSHIFT 1 AND noise-bit OR AND IF
   regs I 8 + + C@ TO volume
   volume 16 AND IF envelope-level ELSE volume 15 AND 2* DUP IF 1 OR THEN THEN
   CELLS SSG-AMPLITUDES + @ total + TO total
  THEN
 LOOP total ;
: FM-CARD-SSG-SAMPLE ( -- sum3 )
 FM-CARD-PRESENT @ 0= IF 0 EXIT THEN
 FM-CARD-OPN OPN-CHECK DROP FM-CARD-TONE SSG-CHECK DROP FM-CARD-SSG-SAMPLE-INNER ;
: FM-CARD-RENDER-SAMPLE ( -- sum3 signed16 )
 \ Internal renderer path immediately after FM-CARD-TO; component APIs keep
 \ their own guards. Keep one presence check in case an IRQ observer toggled it.
 FM-CARD-PRESENT @ IF FM-CARD-RENDER-SSG-SAMPLE FM-CARD-DAC @ ELSE 0 0 THEN ;
: FM-CARD-SAMPLE ( -- raw ) FM-CARD-FM-SAMPLE FM-CARD-SSG-SAMPLE + ;
: FM-CARD-REGISTER! { value | reg now deadline -- }
 FM-CARD-OPN OPN-ADDRESS@ TO reg FM-CARD-CLOCK @ TO now
 reg 36 40 WITHIN IF
  now FM-CARD-OPN OPN-DATA-DEADLINE TO deadline
  value reg now FM-CARD-PHASE OPH-TICKS@ FM-CARD-TIMER OPT-WRITE
  FM-CARD-DEADLINE-UPDATE
  now deadline FM-CARD-OPN OPN-DATA-FINISH
 ELSE value now FM-CARD-OPN OPN-DATA! THEN
 reg 13 = IF FM-CARD-ENVELOPE SSG-ENVELOPE-RETRIGGER THEN
 FM-CARD-TIMER OPT-STATUS@ FM-CARD-OPN OPN-STATUS-FLAGS! ;
: FM-CARD-CONTROL! { command | now scale -- }
 command 15 AND DUP FM-CARD-COMMAND ! FM-CARD-CLOCK @ TO now
 CASE
  2 OF FM-CARD-DATA @ FM-CARD-REGISTER! ENDOF
  3 OF FM-CARD-OPN OPN-PRESCALE@ TO scale
   FM-CARD-DATA @ now FM-CARD-OPN OPN-ADDRESS!
   scale FM-CARD-OPN OPN-PRESCALE@ <> IF
    FM-CARD-OPN OPN-PRESCALE@ now FM-CARD-TIMER OPT-SCALE!
    FM-CARD-DEADLINE-UPDATE
    now FM-CARD-PHASE OPH-NOW@ =
    now FM-CARD-PHASE OPH-NEXT-SAMPLE@ 4 - = AND IF
     FM-CARD-OPN OPN-PRESCALE@ now FM-CARD-PHASE OPH-SCALE-AFTER!
    ELSE FM-CARD-OPN OPN-PRESCALE@ now FM-CARD-PHASE OPH-SCALE! THEN
    \ The upstream resampler preserves its global four-clock sample index.
    FM-CARD-PHASE OPH-NEXT-NATIVE@ FM-CARD-NATIVE-DUE !
    FM-CARD-SSG-DIVIDER FM-CARD-SSG-CLOCKS !
    now FM-CARD-SSG-CLOCKS @ / 1+ FM-CARD-SSG-CLOCKS @ * FM-CARD-SSG-DUE !
   THEN ENDOF
 ENDCASE ;
: FM-CARD-READ ( address -- byte )
 FM-CARD-PRESENT @ 0= IF DROP $FF EXIT THEN
 $FD16 = IF FM-CARD-COMMAND @ CASE
   1 OF FM-CARD-CLOCK @ FM-CARD-OPN OPN-DATA@ ENDOF
   4 OF FM-CARD-CLOCK @ FM-CARD-OPN OPN-STATUS@ ENDOF
   9 OF FM-CARD-CLOCK @ FM-CARD-OPN OPN-DATA@ ENDOF
   FM-CARD-DATA @ SWAP ENDCASE
 ELSE $FF THEN ;
: FM-CARD-WRITE ( byte address -- )
 FM-CARD-PRESENT @ 0= IF 2DROP EXIT THEN
 CASE $FD15 OF FM-CARD-CONTROL! ENDOF
  $FD16 OF $FF AND FM-CARD-DATA ! ENDOF SWAP DROP ENDCASE ;
FM-CARD-RESET
PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS
FM7 DEFINITIONS
