\ Short-screen media settings: fixed footer, scrolling and keyboard focus. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
: DL-TRY-INIT ( -- flag )
 ['] DISK-TK-INIT CATCH ?DUP IF
  DUP -265 = IF DROP ." skip disk layout: Tk runtime/display unavailable" CR FALSE ELSE THROW THEN
 ELSE TRUE THEN ;
DL-TRY-INIT [IF]
 T{ S" source -encoding utf-8 tests/data/tk-disk-layout-check.tcl" TCL-EVAL
  S" layout-checks 20" COMPARE -> 0 }T
 DISK-TK-CLEANUP
[THEN]
CHECK-DONE
