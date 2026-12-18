\ Adapted from fukuyori/PC8801emu for FM7emu; original notices retained.
\ Three-channel FM aggregation. New glue code, MIT; see LICENSE.
[UNDEFINED] PC88-FM-CHANNEL [IF] INCLUDE ./fm-channel.fs [THEN]
BASE @ DECIMAL
VOCABULARY PC88-FM-CHIP
ALSO PC88-FM ALSO PC88-FM-TABLES ALSO PC88-FM-CHANNEL ALSO PC88-FM-CHIP DEFINITIONS
: FM-CHIP-SAMPLE { fm -- raw }
 0 3 0 DO I fm FM-CHANNEL-SAMPLE + LOOP ;
: FM-CHIP-DAC ( fm -- signed16 ) FM-CHIP-SAMPLE FM-DAC-ROUNDTRIP ;
\ CLOCK still advances all phase, envelopes and feedback history. The existing
\ operator sampler returns zero above raw EG attenuation 896, independent of
\ modulation/SSG inversion; if every operator is quiet the whole DAC is zero.
: FM-CHIP-QUIET? { fm -- flag }
 12 0 DO fm FM-OPERATORS + I /FM-OPERATOR * + FM-OP-EG-ATTEN + @
  896 <= IF FALSE UNLOOP EXIT THEN LOOP TRUE ;
: FM-CHIP-STEP { fm | sample record sum op0 op1 op2 -- signed16 }
 fm FM-CHANNEL-CLOCK-NATIVE
 fm FM-CHIP-QUIET? IF
  3 0 DO I fm FM-CHANNEL TO record
   0 record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! LOOP 0
 ELSE
  0 fm FM-CHANNEL-NATIVE-SAMPLE TO op0 TO sum
  1 fm FM-CHANNEL-NATIVE-SAMPLE TO op1 sum + TO sum
  2 fm FM-CHANNEL-NATIVE-SAMPLE TO op2 sum + FM-DAC-ROUNDTRIP TO sample
  \ CLOCK-NATIVE prechecked all channels and set every pending flag. Sampling
  \ and DAC are pure, so no pending flag can change before these commits.
  \ A sample/DAC exception still exits before any feedback commit.
  op0 0 fm FM-CHANNEL-CAPTURE-SAMPLED
  op1 1 fm FM-CHANNEL-CAPTURE-SAMPLED
  op2 2 fm FM-CHANNEL-CAPTURE-SAMPLED sample
 THEN ;
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
BASE !
