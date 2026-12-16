\ Tiny test harness: T{ ... -> ... }T compares the stacks; CHECK-DONE reports and sets the exit code.
\ FM7emu (MIT), from tests/check.fs of the C64emu project (MIT).
[UNDEFINED] FM7 [IF] INCLUDE src/fm7.fs [THEN]
BASE @ DECIMAL
VARIABLE FAILURES VARIABLE PASSES
VARIABLE ACTUAL-DEPTH CREATE ACTUAL 32 CELLS ALLOT
VARIABLE START-DEPTH
: T{ ( -- ) DEPTH START-DEPTH ! ;
: -> ( ... -- ) DEPTH START-DEPTH @ - DUP ACTUAL-DEPTH ! 0 ?DO ACTUAL I CELLS + ! LOOP DEPTH START-DEPTH ! ;
: }T ( ... -- )
 DEPTH START-DEPTH @ - ACTUAL-DEPTH @ <> IF
  1 FAILURES +! ." FAIL (depth) line " SOURCELINE# . CR
  DEPTH START-DEPTH @ - 0 ?DO DROP LOOP EXIT THEN
 TRUE ACTUAL-DEPTH @ 0 ?DO SWAP ACTUAL I CELLS + @ = AND LOOP
 IF 1 PASSES +! ELSE 1 FAILURES +! ." FAIL line " SOURCELINE# . CR THEN ;
: CHECK-DONE ( -- )
 ." passed " PASSES @ . ." failed " FAILURES @ . CR FAILURES @ ABORT" tests failed" BYE ;
BASE !
