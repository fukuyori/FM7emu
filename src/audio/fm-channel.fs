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
[UNDEFINED] PC88-FM-OPERATOR [IF] INCLUDE ./fm-operator.fs [THEN]
BASE @ DECIMAL
VOCABULARY PC88-FM-CHANNEL
ALSO PC88-FM ALSO PC88-FM-PHASE ALSO PC88-FM-ENVELOPE ALSO PC88-FM-TABLES ALSO PC88-FM-OPERATOR ALSO PC88-FM-CHANNEL DEFINITIONS
-8905 CONSTANT FM-CHANNEL-UNSUPPORTED-ERROR
-8906 CONSTANT FM-CHANNEL-ARGUMENT-ERROR
-8907 CONSTANT FM-CHANNEL-SEQUENCE-ERROR
: FM-CHANNEL-VALIDATE { ch fm -- }
 ch FM-CH-CHECK DROP
 4 0 DO ch I fm FM-EG-VALIDATE-OP LOOP ;
: FM-CHANNEL-FB-OLDER@ ( ch fm -- sample ) FM-CHANNEL FM-CH-FB-OLDER + @ ;
: FM-CHANNEL-FB-NEWER@ ( ch fm -- sample ) FM-CHANNEL FM-CH-FB-NEWER + @ ;
: FM-CHANNEL-FB-IN@ ( ch fm -- sample ) FM-CHANNEL FM-CH-FB-IN + @ ;
: FM-CHANNEL-CAPTURE-DUE? ( ch fm -- flag ) FM-CHANNEL FM-CH-FB-PENDING + @ 0<> ;
: FM-CHANNEL-OP1-VALIDATED { ch fm | feedback modulation record -- sample }
 fm FM-CHANNELS + ch /FM-CHANNEL * + TO record
 record 2 CELLS + @ TO feedback
 0 TO modulation
 feedback IF record FM-CH-FB-OLDER + @ record FM-CH-FB-NEWER + @ +
  10 feedback - FM-FLOOR-SHIFT TO modulation THEN
 modulation ch 0 fm FM-OPERATOR-MODULATED-VALIDATED ;
: FM-CHANNEL-OP1 ( ch fm -- sample )
 2DUP FM-CHANNEL-VALIDATE FM-CHANNEL-OP1-VALIDATED ;
: FM-CHANNEL-MOD-PHASE ( phase modulation -- phase ) 1 FM-FLOOR-SHIFT + ;
: FM-CHANNEL-MOD-SAMPLE { modulation ch slot fm -- sample }
 ch slot fm FM-PHASE-INDEX@ modulation FM-CHANNEL-MOD-PHASE ch slot fm FM-OPERATOR-SAMPLE-VALIDATED ;
: FM-CHANNEL-MOD-SAMPLE-VALIDATED ( modulation ch slot fm -- sample )
 >R >R >R 2/ R> R> R> FM-OPERATOR-MODULATED-VALIDATED ;
: FM-CHANNEL-ROUTE-DETAIL { ch fm | algorithm a b c d -- a b c d algorithm }
 ch fm FM-ALGORITHM@ TO algorithm
 ch fm FM-CHANNEL-OP1-VALIDATED TO a
 algorithm CASE
 0 OF a ch 1 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      b ch 2 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      c ch 3 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 1 OF ch 1 fm FM-OPERATOR-UNMODULATED-VALIDATED TO b
      a b + ch 2 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      c ch 3 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 2 OF ch 1 fm FM-OPERATOR-UNMODULATED-VALIDATED TO b
      b ch 2 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      a c + ch 3 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 3 OF a ch 1 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      ch 2 fm FM-OPERATOR-UNMODULATED-VALIDATED TO c
      b c + ch 3 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 4 OF a ch 1 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      ch 2 fm FM-OPERATOR-UNMODULATED-VALIDATED TO c
      c ch 3 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 5 OF a ch 1 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      a ch 2 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO c
      a ch 3 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO d ENDOF
 6 OF a ch 1 fm FM-CHANNEL-MOD-SAMPLE-VALIDATED TO b
      ch 2 fm FM-OPERATOR-UNMODULATED-VALIDATED TO c
      ch 3 fm FM-OPERATOR-UNMODULATED-VALIDATED TO d ENDOF
 7 OF ch 1 fm FM-OPERATOR-UNMODULATED-VALIDATED TO b
      ch 2 fm FM-OPERATOR-UNMODULATED-VALIDATED TO c
      ch 3 fm FM-OPERATOR-UNMODULATED-VALIDATED TO d ENDOF
 ENDCASE a b c d algorithm ;
: FM-CHANNEL-ROUTE-VALIDATED ( ch fm -- a b c d ) FM-CHANNEL-ROUTE-DETAIL DROP ;
: FM-CHANNEL-ROUTE ( ch fm -- a b c d )
 2DUP FM-CHANNEL-VALIDATE FM-CHANNEL-ROUTE-VALIDATED ;
: FM-CHANNEL-CLIP { value clipmax -- clamped }
 value clipmax NEGATE 1- MAX clipmax MIN ;
: FM-CHANNEL-OUTPUT { rshift clipmax ch fm | algorithm a b c result -- raw }
 rshift 0 32 WITHIN clipmax 0 32768 WITHIN AND 0= IF FM-CHANNEL-ARGUMENT-ERROR THROW THEN
 ch fm FM-CHANNEL-ROUTE TO result TO c TO b TO a
 ch fm FM-ALGORITHM@ TO algorithm result rshift FM-FLOOR-SHIFT TO result
 algorithm 7 = IF result a rshift FM-FLOOR-SHIFT + clipmax FM-CHANNEL-CLIP TO result THEN
 algorithm 4 >= IF result b rshift FM-FLOOR-SHIFT + clipmax FM-CHANNEL-CLIP TO result THEN
 algorithm 5 >= IF result c rshift FM-FLOOR-SHIFT + clipmax FM-CHANNEL-CLIP TO result THEN
 result ;
: FM-CHANNEL-RAW { ch fm -- raw } 0 32767 ch fm FM-CHANNEL-OUTPUT ;
: FM-CHANNEL-SAMPLE ( ch fm -- raw ) FM-CHANNEL-RAW ;
: FM-CHANNEL-NATIVE-SAMPLE { ch fm | algorithm a b c result -- raw op1 }
 \ Native chip output uses rshift=0. Each operator is bounded by the immutable
 \ power table maximum 8168, so four carriers stay within +/-32672 and the
 \ fixed clip32767 cannot activate. Public arbitrary-clip OUTPUT is unchanged.
 \ Return the already computed
 \ op1 alongside the mix so chip STEP can capture feedback without resampling.
 ch fm FM-CHANNEL-ROUTE-DETAIL TO algorithm TO result TO c TO b TO a
 algorithm 7 = IF result a + TO result THEN
 algorithm 4 >= IF result b + TO result THEN
 algorithm 5 >= IF result c + TO result THEN
 result a ;
: FM-CHANNEL-CAPTURE-CHECK { ch fm -- }
 ch fm FM-CHANNEL-VALIDATE ch fm FM-CHANNEL-CAPTURE-DUE? 0= IF FM-CHANNEL-SEQUENCE-ERROR THROW THEN ;
: FM-CHANNEL-CAPTURE { ch fm | sample record -- }
 ch fm FM-CHANNEL-CAPTURE-CHECK ch fm FM-CHANNEL-OP1 TO sample
 ch fm FM-CHANNEL TO record sample record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! ;
: FM-CHANNEL-CAPTURE-VALIDATED { ch fm | sample record -- }
 \ CAPTURE-ALL has already checked every channel and pending flag. Channel
 \ captures are independent, so repeating those checks cannot add protection.
 ch fm FM-CHANNEL-OP1-VALIDATED TO sample
 ch fm FM-CHANNEL TO record sample record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! ;
: FM-CHANNEL-CAPTURE-SAMPLED { sample ch fm | record -- }
 \ Internal STEP only: all channel/pending checks have completed before commits.
 ch fm FM-CHANNEL TO record sample record FM-CH-FB-IN + ! 0 record FM-CH-FB-PENDING + ! ;
: FM-CHANNEL-CAPTURE-ALL { fm -- }
 3 0 DO I fm FM-CHANNEL-CAPTURE-CHECK LOOP
 3 0 DO I fm FM-CHANNEL-CAPTURE-VALIDATED LOOP ;
: FM-CHANNEL-PREPARE { fm | count -- }
 fm FM-MODIFIED + @ 0<> IF
  fm FM-EG-PREPARE fm FM-PHASE-PREPARE
  0 fm FM-MODIFIED + ! 0 fm FM-PREPARE-COUNT + ! EXIT
 THEN
 fm FM-PREPARE-COUNT + @ TO count
 count 1+ fm FM-PREPARE-COUNT + !
 count 4096 >= IF fm FM-EG-PREPARE 0 fm FM-PREPARE-COUNT + ! THEN ;
: FM-CHANNEL-CLOCK { fm | record -- }
 3 0 DO I fm FM-CHANNEL-VALIDATE
  I fm FM-CHANNEL-CAPTURE-DUE? IF FM-CHANNEL-SEQUENCE-ERROR THROW THEN LOOP
 3 0 DO I fm FM-CHANNEL TO record
  record FM-CH-FB-NEWER + @ record FM-CH-FB-OLDER + !
  record FM-CH-FB-IN + @ record FM-CH-FB-NEWER + ! LOOP
 fm FM-CHANNEL-PREPARE fm FM-EG-CLOCK fm FM-PHASE-CLOCK-CACHED
 3 0 DO 1 I fm FM-CHANNEL FM-CH-FB-PENDING + ! LOOP ;
: FM-CHANNEL-NATIVE-CAPTURE-CHECK { fm | record -- }
 \ Native STEP uses only the fixed channel/operator indexes below. Bounds
 \ checks cannot fail, but check every pending flag before committing feedback.
 3 0 DO fm FM-CHANNELS + I /FM-CHANNEL * + TO record
  record FM-CH-FB-PENDING + @ 0= IF FM-CHANNEL-SEQUENCE-ERROR THROW THEN LOOP ;
: FM-CHANNEL-CLOCK-NATIVE { fm | record -- }
 \ Retain the all-channel sequence precheck before any state is changed.
 3 0 DO fm FM-CHANNELS + I /FM-CHANNEL * + TO record
  record FM-CH-FB-PENDING + @ IF FM-CHANNEL-SEQUENCE-ERROR THROW THEN LOOP
 3 0 DO fm FM-CHANNELS + I /FM-CHANNEL * + TO record
  record FM-CH-FB-NEWER + @ record FM-CH-FB-OLDER + !
  record FM-CH-FB-IN + @ record FM-CH-FB-NEWER + ! LOOP
 fm FM-CHANNEL-PREPARE fm FM-EG-CLOCK-VALIDATED fm FM-PHASE-CLOCK-CACHED
 3 0 DO 1 fm FM-CHANNELS + I /FM-CHANNEL * + FM-CH-FB-PENDING + ! LOOP ;
PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
BASE !
