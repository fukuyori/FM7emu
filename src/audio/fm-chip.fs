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
: FM-CHIP-STEP { fm | sample record -- signed16 }
 fm FM-CHANNEL-CLOCK
 fm FM-CHIP-QUIET? IF
  3 0 DO I fm FM-CHANNEL TO record
   0 record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! LOOP 0
 ELSE fm FM-CHIP-DAC TO sample fm FM-CHANNEL-CAPTURE-ALL sample THEN ;
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
BASE !
