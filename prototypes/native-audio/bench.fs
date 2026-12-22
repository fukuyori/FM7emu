\ Matched live-window/PCM benchmark; self-authored card workload. MIT.
INCLUDE src/player.fs
ALSO AUDIO ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE NB-LIMIT VARIABLE NB-START VARIABLE NB-ROW VARIABLE NB-EMITTED
CREATE NB-ROWS 18000 7 * CELLS ALLOT
: NB-W ( value reg -- )
 $FD16 WRITE 3 $FD15 WRITE $FD16 WRITE 2 $FD15 WRITE ;
: NB-PATCH ( -- )
 3 0 DO
  7 $B0 I + NB-W
  4 0 DO
   1 $30 I 4 * + J + NB-W 16 $40 I 4 * + J + NB-W
   31 $50 I 4 * + J + NB-W 0 $60 I 4 * + J + NB-W
   0 $70 I 4 * + J + NB-W 15 $80 I 4 * + J + NB-W
  LOOP
  $32 $A4 I + NB-W $69 $A0 I + NB-W $F0 I OR $28 NB-W
  100 I 2* NB-W 0 I 2* 1+ NB-W 15 8 I + NB-W
 LOOP $38 7 NB-W ;
: NB-SINK ( address frames -- ) DUP NB-EMITTED +! AUDIO-WRITE ;
: NB-MEASURE { | start after-cpu after-gen after-flush after-show after-pace row -- }
 NB-ROW @ 7 * CELLS NB-ROWS + TO row
 UTIME DROP TO start
 262 0 DO MACHINE-SLICE LOOP
 UTIME DROP TO after-cpu
 MACHINE-CYCLES @ SYNTH-TO
 UTIME DROP TO after-gen
 SYNTH-FLUSH 1 MACHINE-FRAMES +!
 UTIME DROP TO after-flush
 PLAYER-SHOW UTIME DROP TO after-show
 PLAYER-PACE UTIME DROP TO after-pace
 after-cpu start - row ! after-gen after-cpu - row CELL+ !
 after-flush after-gen - row 2 CELLS + ! after-show after-flush - row 3 CELLS + !
 after-pace after-show - row 4 CELLS + ! after-pace start - row 5 CELLS + !
 NB-EMITTED @ row 6 CELLS + ! 1 NB-ROW +! ;
: NB-REPORT ( -- )
 ." RESULT frames=" NB-ROW @ . ." elapsed-us=" UTIME DROP NB-START @ - .
 ." emitted=" NB-EMITTED @ . ." gaps=" AUDIO-GAPS @ . ." lost=" AUDIO-LOST @ .
 ." underruns=" AUDIO-HANDLE @ PCM-UNDERRUNS THROW . CR
 ." cpu_us,gen_us,flush_us,show_us,pace_us,total_us,emitted" CR
 NB-ROW @ 0 DO 7 0 DO NB-ROWS J 7 * I + CELLS + @ .
  I 6 < IF ." ," THEN LOOP CR LOOP ;
: NB-CLEANUP ( -- ) AUDIO-CLOSE PLAYER-WINDOW-CLOSE ;
: NB-RUN ( -- )
 NEXT-ARG S>NUMBER? 0= ABORT" frame count required" D>S DUP 1 18001 WITHIN 0= ABORT" invalid frame count" NB-LIMIT !
 S" roms/fm7" ROM-LOAD TRUE FM-CARD-PRESENT ! FALSE FDC-PRESENT ! FM7-POWER
 180 MACHINE-RUN NB-PATCH
 FALSE PLAYER-HEADLESS ! FALSE PLAYER-MUTED !
 ['] NB-SINK IS SYNTH-SINK
 PLAYER-WINDOW-OPEN AUDIO-OPEN PLAYER-REBASE UTIME DROP NB-START !
 NB-LIMIT @ 0 DO NB-MEASURE LOOP NB-REPORT ;
: NB-MAIN ( -- )
 ['] NB-RUN CATCH >R ['] NB-CLEANUP CATCH R> DUP IF NIP ELSE DROP THEN THROW ;
NB-MAIN
BYE
