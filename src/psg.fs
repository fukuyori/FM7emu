\ FM-7 AY-3-8913 bus and 16-level adapter (MIT).
\ Oscillator/noise/envelope engine: Sigma include/ym2149.fs (MIT).
\ That library declares an ideal YM2149 model; analog/DAC fidelity is not claimed.
INCLUDE ym2149.fs
1228800 CONSTANT PSG-HZ \ SS p.1-49: f=76800/D, tone divider 16.
VARIABLE PSG-DATA VARIABLE PSG-COMMAND VARIABLE PSG-SELECT
VARIABLE PSG-WRITES
\ Small render intervals can update independent generators together instead of
\ repeatedly limiting the whole engine to the shortest (often period-one) tone.
: PSG-SHORT-STATE? ( -- flag )
 YM-DIV @ 0 8 WITHIN YM-NOISE-HALF @ 0 2 WITHIN AND
 YM-NOISE-COUNT @ 0 32 WITHIN AND YM-ENV-COUNT @ 0 65536 WITHIN AND
 3 0 DO YM-TONE-COUNT I CELLS + @ 0 4096 WITHIN AND LOOP ;
: PSG-TONE-STEPS { steps channel | addr count period first remaining toggles -- }
 YM-TONE-COUNT channel CELLS + TO addr addr @ TO count channel YM-TONE-PERIOD TO period
 period count - 1 MAX TO first
 steps first < IF count steps + addr ! EXIT THEN
 steps first - period /MOD 1+ TO toggles TO remaining
 remaining addr ! YM-TONE-HIGH channel CELLS + TO addr
 toggles 1 AND IF addr @ 0= ELSE addr @ 0<> THEN addr ! ;
: PSG-NOISE-STEPS { steps | ticks period -- }
 steps 1 + YM-NOISE-HALF @ - 2 / TO ticks
 YM-NOISE-HALF @ steps 1 AND + 1 AND YM-NOISE-HALF !
 YM-NOISE-PERIOD TO period
 ticks 0 ?DO YM-NOISE-COUNT @ 1+ DUP period >= IF DROP 0 YM-NOISE-NEXT THEN
  YM-NOISE-COUNT ! LOOP ;
: PSG-ENVELOPE-STEPS { steps | period -- }
 YM-ENV-HOLDING @ IF EXIT THEN YM-ENV-PERIOD TO period
 steps 0 ?DO
  YM-ENV-COUNT @ 1+ DUP period >= IF DROP 0 YM-ENV-NEXT THEN YM-ENV-COUNT !
  YM-ENV-HOLDING @ IF LEAVE THEN
 LOOP ;
: PSG-TO { tick | clocks steps -- }
 tick YM-CYCLE @ < IF tick YM-TO EXIT THEN tick YM-CYCLE @ - TO clocks
 clocks 64 > YM-SLOW @ OR YM-EVENT-INDEX @ YM-EVENT-COUNT @ <> OR
 YM-CYCLE @ 0< OR IF tick YM-TO EXIT THEN
 PSG-SHORT-STATE? 0= IF tick YM-TO EXIT THEN
 YM-DIV @ clocks + 8 /MOD TO steps YM-DIV !
 steps IF
  3 0 DO steps I PSG-TONE-STEPS LOOP
  steps PSG-NOISE-STEPS steps PSG-ENVELOPE-STEPS
 THEN tick YM-CYCLE ! ;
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
