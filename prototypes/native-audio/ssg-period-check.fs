\ MED SSG frequency in the published PCM domain, not bus-read timing. MIT.
INCLUDE tests/check.fs
ALSO AUDIO ALSO FM7 DEFINITIONS
VARIABLE SP-HANDLE VARIABLE SP-COUNT VARIABLE SP-CHECKS
CREATE SP-PCM 48000 16 * ALLOT
CREATE SP-RISES 1024 CELLS ALLOT
: SP-W { value reg -- }
 reg 0 0 SP-HANDLE @ SND-CHIP-WRITE THROW
 value 1 0 SP-HANDLE @ SND-CHIP-WRITE THROW ;
: SP-SCAN { | previous current -- }
 FALSE TO previous
 48000 0 DO
  SP-PCM I 16 * + 4 + NC-I32@ 0> TO current
  current previous 0= AND IF
   SP-COUNT @ 1024 >= ABORT" SSG edge trace full"
   I SP-RISES SP-COUNT @ CELLS + ! 1 SP-COUNT +!
  THEN current TO previous
 LOOP ;
: SP-PERIODS ( -- )
 SP-COUNT @ 6 < ABORT" not enough SSG edges"
 \ 100 * 32 chip clocks per full tone period. Three periods are
 \ 9600 clocks = 375 PCM frames, also a multiple of MED's 12-tick grid.
 \ Skip the first three rising edges affected by the tick-0 patch.
 SP-COUNT @ 3 - 3 DO
  T{ SP-RISES I 3 + CELLS + @ SP-RISES I CELLS + @ - -> 375 }T
  1 SP-CHECKS +!
 LOOP ;
SND-CHIP-YM2203 1228800 48000 1 SND-CHIP-PARTS32 SND-CHIP-CREATE THROW SP-HANDLE !
100 0 SP-W 0 1 SP-W $3E 7 SP-W 15 8 SP-W
T{ SP-PCM 0 1228800 SP-PCM 48000 SP-HANDLE @ SND-CHIP-RUN
 -> 0 48000 1228800 0 }T
SP-SCAN
\ One second contains 384 periods; allow the two window-boundary edges.
T{ SP-COUNT @ 383 386 WITHIN -> TRUE }T
SP-PERIODS
SP-HANDLE @ SND-CHIP-DESTROY THROW
." ssg-rising-edges=" SP-COUNT @ . ." three-period-checks=" SP-CHECKS @ . CR
T{ DEPTH -> 0 }T
CHECK-DONE
