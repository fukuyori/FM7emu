\ Simulate one missing API word on the installed YMFM-enabled runtime. MIT.
\ This is feature-detection coverage, not an actual YMFM-disabled build test.
\ The wrapper exists only in this test process, without changing search order.
: [DEFINED] ( "name" -- flag )
 PARSE-NAME 2DUP S" SND-CHIP-YM2203" COMPARE 0= IF
  2DROP FALSE ELSE FIND-NAME 0<> THEN ; IMMEDIATE
INCLUDE src/fm7.fs
\ Restore transparent detection before inspecting the actual host API.
: [DEFINED] ( "name" -- flag ) PARSE-NAME FIND-NAME 0<> ; IMMEDIATE
INCLUDE tests/check.fs
ALSO AUDIO
T{ [DEFINED] SND-CHIP-YM2203 -> TRUE }T
PREVIOUS
ALSO FM7 DEFINITIONS
T{ FM-NATIVE-AVAILABLE? FM-ENGINE-KIND @ -> FALSE 0 }T
: FU-NATIVE ( -- ) 1 FM-ENGINE! ;
: FU-SELECT ( reg -- ) $FD16 FM-CARD-WRITE 3 $FD15 FM-CARD-WRITE ;
: FU-W ( value reg -- ) FU-SELECT $FD16 FM-CARD-WRITE 2 $FD15 FM-CARD-WRITE ;
: FU-R ( reg -- byte ) FU-SELECT 1 $FD15 FM-CARD-WRITE $FD16 FM-CARD-READ ;
: FU-STATUS ( -- byte ) 4 $FD15 FM-CARD-WRITE $FD16 FM-CARD-READ ;
TRUE FM-CARD-PRESENT ! FM7-POWER
100 0 FU-W
T{ ' FU-NATIVE CATCH FM-ENGINE-KIND @ 0 FU-R -> FM-NATIVE-UNAVAILABLE 0 100 }T
\ The unavailable request must leave the functioning Forth card connected.
255 $24 FU-W 3 $25 FU-W 5 $27 FU-W
117 FM-CARD-TO T{ FU-STATUS 1 AND FM-CARD-IRQ? -> 0 FALSE }T
118 FM-CARD-TO T{ FU-STATUS 1 AND FM-CARD-IRQ? -> 1 TRUE }T
$10 $27 FU-W T{ FU-STATUS 1 AND FM-CARD-IRQ? -> 0 FALSE }T
FM-CARD-CLOSE FM-CARD-CLOSE
T{ 0 FU-R FM-ENGINE-KIND @ -> 100 0 }T
0 FM-ENGINE! FM7-POWER
T{ FM-ENGINE-KIND @ FM-CARD-CLOCK @ 0 FU-R -> 0 0 0 }T
T{ DEPTH -> 0 }T
CHECK-DONE
