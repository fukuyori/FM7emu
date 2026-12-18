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
\ Non-SSG/non-LFO OPN compute_volume semantics translated from fixed ymfm.
\ Independent Forth API and connection: project MIT; see FM_OPERATOR.md.
[UNDEFINED] PC88-FM-ENVELOPE [IF] INCLUDE ./fm-envelope.fs [THEN]
[UNDEFINED] PC88-FM-TABLES [IF] INCLUDE ./fm-tables.fs [THEN]
BASE @ DECIMAL
VOCABULARY PC88-FM-OPERATOR
ALSO PC88-FM ALSO PC88-FM-PHASE ALSO PC88-FM-ENVELOPE ALSO PC88-FM-TABLES ALSO PC88-FM-OPERATOR DEFINITIONS
: FM-OPERATOR-QUIET? { ch slot fm -- flag }
 ch slot fm FM-EG-VALIDATE-OP ch slot fm FM-EG-ATTEN@ 896 > ;
: FM-OPERATOR-ATTEN@ { ch slot fm -- attenuation }
 ch slot fm FM-EG-VALIDATE-OP
 ch slot fm FM-SSG-ATTEN@ ch slot fm FM-TL@ 3 LSHIFT + 1023 MIN ;
: FM-OPERATOR-SAMPLE-RECORD { phase record tl | attenuation wave value -- signed14 }
 \ Internal validated path; caller supplies the operator record and 7-bit TL.
 record FM-OP-EG-ATTEN + @ TO attenuation
 attenuation 896 > IF 0 EXIT THEN
 record FM-OP-EG-INVERT + @ IF 512 attenuation - 1023 AND TO attenuation THEN
 tl 3 LSHIFT attenuation + 1023 MIN TO attenuation
 phase FM-WAVE@ TO wave
 wave 32767 AND attenuation 2 LSHIFT + FM-ATTEN>VOLUME TO value
 wave 32768 AND IF value NEGATE ELSE value THEN ;
\ The four physical operator-register groups have offsets 0,8,4,12. This tiny
\ immutable decoder replaces repeated bit arithmetic in the native paths.
CREATE FM-OPERATOR-TL-OFFSETS 0 , 8 , 4 , 12 ,
: FM-OPERATOR-SAMPLE-VALIDATED { phase ch slot fm | record -- signed14 }
 fm FM-OPERATORS + ch 4 * slot + /FM-OPERATOR * + TO record
 phase record slot CELLS FM-OPERATOR-TL-OFFSETS + @ ch + 64 + fm + C@ 127 AND
 FM-OPERATOR-SAMPLE-RECORD ;
: FM-OPERATOR-MODULATED-VALIDATED { modulation ch slot fm | record -- signed14 }
 fm FM-OPERATORS + ch 4 * slot + /FM-OPERATOR * + TO record
 record FM-OP-PHASE + @ 10 RSHIFT 1023 AND modulation + record
 slot CELLS FM-OPERATOR-TL-OFFSETS + @ ch + 64 + fm + C@ 127 AND
 FM-OPERATOR-SAMPLE-RECORD ;
: FM-OPERATOR-UNMODULATED-VALIDATED { ch slot fm | record -- signed14 }
 \ ROUTE's constant-zero branches need neither the modulation stack shuffle
 \ nor a signed half-shift. The operator, TL and waveform laws are unchanged.
 fm FM-OPERATORS + ch 4 * slot + /FM-OPERATOR * + TO record
 record FM-OP-PHASE + @ 10 RSHIFT 1023 AND record
 slot CELLS FM-OPERATOR-TL-OFFSETS + @ ch + 64 + fm + C@ 127 AND
 FM-OPERATOR-SAMPLE-RECORD ;
: FM-OPERATOR-SAMPLE { phase ch slot fm | wave value -- signed14 }
 ch slot fm FM-OPERATOR-QUIET? IF 0 EXIT THEN
 phase FM-WAVE@ TO wave
 wave 32767 AND ch slot fm FM-OPERATOR-ATTEN@ 2 LSHIFT + FM-ATTEN>VOLUME TO value
 wave 32768 AND IF value NEGATE ELSE value THEN ;
: FM-OPERATOR-OUTPUT { ch slot fm -- signed14 }
 ch slot fm FM-PHASE-INDEX@ ch slot fm FM-OPERATOR-SAMPLE ;
: FM-OPERATOR-CLOCK ( fm -- ) DUP FM-EG-PREPARE DUP FM-EG-CLOCK FM-PHASE-CLOCK-ALL ;
PREVIOUS PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
BASE !
