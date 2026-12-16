\ FM-7 AY-3-8913 bus and 16-level adapter (MIT).
\ Oscillator/noise/envelope engine: Sigma include/ym2149.fs (MIT).
\ That library declares an ideal YM2149 model; analog/DAC fidelity is not claimed.
INCLUDE ym2149.fs
1228800 CONSTANT PSG-HZ \ SS p.1-49: f=76800/D, tone divider 16.
VARIABLE PSG-DATA VARIABLE PSG-COMMAND VARIABLE PSG-SELECT
VARIABLE PSG-WRITES
DEFER SOUND-SYNC ( -- ) ' NOOP IS SOUND-SYNC
: PSG-CLOCK ( -- tick ) CYCLES @ PSG-HZ 2000000 */ YM-CYCLE @ MAX ;
: PSG-RESET ( -- )
 YM-RESET 0 PSG-DATA ! 0 PSG-COMMAND ! 0 PSG-SELECT ! 0 PSG-WRITES ! ;
: PSG-VALUE ( byte reg -- byte )
 CASE 1 OF $0F AND ENDOF 3 OF $0F AND ENDOF 5 OF $0F AND ENDOF
  6 OF $1F AND ENDOF 8 OF $1F AND ENDOF 9 OF $1F AND ENDOF
  10 OF $1F AND ENDOF 13 OF $0F AND ENDOF ENDCASE ;
: PSG-COMMAND! ( byte -- )
 SOUND-SYNC 3 AND DUP PSG-COMMAND !
 CASE
  3 OF PSG-DATA @ $0F AND PSG-SELECT ! ENDOF
  2 OF PSG-SELECT @ 14 < IF
    PSG-DATA @ PSG-SELECT @ PSG-VALUE PSG-SELECT @ PSG-CLOCK YM-WRITE
    1 PSG-WRITES +! THEN ENDOF
 ENDCASE ;
: PSG-DATA! ( byte -- ) $FF AND PSG-DATA ! ;
: PSG-DATA@ ( -- byte )
 SOUND-SYNC PSG-COMMAND @ 1 = IF
  PSG-SELECT @ 14 < IF PSG-SELECT @ PSG-CLOCK YM-REG@ ELSE $FF THEN
 ELSE PSG-DATA @ THEN ;
\ AY has 16 envelope states over 256*EP input clocks; YM has 32 over the same period.
\ Quantize pairs of YM states to the AY state. The ideal level table remains approximate.
: PSG-CHANNEL { channel | amplitude -- sample }
 YM-TONE-HIGH channel CELLS + @ 7 YM-R@ 1 channel LSHIFT AND OR 0<>
 YM-LFSR @ 1 AND 7 YM-R@ 8 channel LSHIFT AND OR 0<> AND 0= IF 0 EXIT THEN
 channel 8 + YM-R@ TO amplitude
 amplitude 16 AND IF YM-ENV-LEVEL 2/ ELSE amplitude 15 AND THEN
 DUP IF 2* 1+ THEN CELLS YM-LEVELS + @ ;
: PSG-SAMPLE ( -- sample ) 0 PSG-CHANNEL 1 PSG-CHANNEL + 2 PSG-CHANNEL + 3 / ;
