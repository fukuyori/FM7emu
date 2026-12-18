\ Native player-loop checks; synthetic focus and held scans, no desktop injection. MIT.
INCLUDE src/player.fs
ALSO GRAPHICS ALSO AUDIO ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE FI-MODE VARIABLE FI-STAGE VARIABLE FI-FRAME VARIABLE FI-RESET-SEEN
VARIABLE FI-ARMED-US
: FI-FOCUSED? ( -- flag ) TRUE ;
: FI-SCAN? ( scan -- flag )
 FI-STAGE @ 1 <> IF DROP FALSE EXIT THEN
 FI-MODE @ 0= IF SC-F12 = ELSE DUP SC-F11 = SWAP SC-LCTRL = OR THEN ;
: FI-SINK { data count -- }
 data count AUDIO-WRITE
 FI-STAGE @ 0= PLAYER-TAPE-FAST-ACTIVE @ AND IF
  MACHINE-FRAMES @ FI-FRAME ! UTIME DROP FI-ARMED-US ! 1 FI-STAGE ! EXIT THEN
 FI-STAGE @ 1 = PLAYER-FOCUSED? 0= AND IF
  TRUE ABORT" native input diagnostic requires a focused window" THEN
 FI-STAGE @ 1 = UTIME DROP FI-ARMED-US @ - 250000 > AND IF
  TRUE ABORT" accelerated input response exceeded 250ms" THEN
 FI-MODE @ FI-STAGE @ 1 = AND IF
  TYPE-BUFFER @ 0= PLAYER-TAPE-FAST-ACTIVE @ 0= AND
  MACHINE-FRAMES @ FI-FRAME @ < AND IF
   TRUE FI-RESET-SEEN ! 2 FI-STAGE ! TRUE PLAYER-STOP !
  THEN
 THEN ;
: FI-RUN ( mode -- )
 FI-MODE ! 0 FI-STAGE ! FALSE FI-RESET-SEEN ! FALSE PLAYER-STOP !
 FALSE PLAYER-HEADLESS ! TRUE PLAYER-MUTED ! TRUE PLAYER-TAPE-FAST !
 4000 PLAYER-LIMIT !
 S" build/tb-rom-generated.zip" PLAYER-TAPE PLAYER-PATH!
 S" tests/data/tape-load.txt" PLAYER-TYPE-PATH PLAYER-PATH!
 ['] FI-SCAN? IS HOST-SCAN? ['] FI-SINK IS SYNTH-SINK
 ['] FI-FOCUSED? IS PLAYER-FOCUSED?
 FM7-PLAYER
 FI-STAGE @ 0= ABORT" accelerated input never armed"
 MACHINE-FRAMES @ 4000 >= ABORT" accelerated input did not respond"
 PLAYER-TAPE-FAST-ACTIVE @ ABORT" acceleration survived cleanup"
 FI-MODE @ IF FI-RESET-SEEN @ 0= ABORT" reset did not restore normal/input state" THEN
 FI-MODE @ 0= IF MACHINE-FRAMES @ FI-FRAME @ 2 + > ABORT" F12 was delayed beyond two frames" THEN
 ." input-check mode=" FI-MODE @ . ." trigger-frame=" FI-FRAME @ .
 ." final-frame=" MACHINE-FRAMES @ . ." passed" CR ;
0 FI-RUN 1 FI-RUN BYE
