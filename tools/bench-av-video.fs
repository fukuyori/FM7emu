\ FM7emu (MIT). Measure the two CPUs and off-screen drawing separately.
\ --frames selects warm-up. No SHOW, host audio, input polling or pacing.
INCLUDE src/player.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
: AV-BENCH { | start middle cpu draw -- }
 TRUE AV20EX ! 1800 PLAYER-LIMIT !
 PLAYER-ARGS PLAYER-HELP @ IF
  ." sigma tools/bench-av-video.fs [--roms DIR] [--disk0 FILE] [--disk1 FILE]" CR
  ."    [--frames N] Warm up N frames (default 1800), then time 120 frames." CR
  ."    [--png FILE] Save the final 640x400 off-screen display." CR EXIT
 THEN
 PLAYER-ROM-DIR ROM-LOAD PLAYER-DISKS-OPEN FM7-POWER
 PLAYER-LIMIT @ MACHINE-RUN
 640 400 GFX-INIT PLAYER-DRAW
 AV-ANALOG @ 0= ABORT" Expected 4096-color mode after warm-up"
 0 TO cpu 0 TO draw
 120 0 DO
  UTIME DROP TO start MACHINE-FRAME UTIME DROP TO middle
  PLAYER-DRAW UTIME DROP middle - draw + TO draw
  middle start - cpu + TO cpu
  AV-ANALOG @ 0= ABORT" Display mode changed"
 LOOP
 ." frames=120 machine-us=" cpu . ." draw-us=" draw . ." total-us=" cpu draw + . CR
 PLAYER-PNG @ IF PLAYER-PNG PLAYER-PATH@ GFX-SAVE-PNG THROW THEN ;
: AV-BENCH-MAIN ( -- ) ['] AV-BENCH CATCH PLAYER-DISKS-CLOSE THROW ;
AV-BENCH-MAIN BYE
