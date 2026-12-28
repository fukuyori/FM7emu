\ FM77AV20EX: logical operations and conditional writes. FM7emu (MIT).
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
TRUE AV20EX ! FM7-MEMORY-RESET SUB-CPU CPU-SWITCH $D409 READ DROP
: AA-COLORS ( -- blue red green )
 CPU-RAM @ DUP C@ OVER $4000 + C@ ROT $8000 + C@ ;
: AA-SEED ( -- )
 \ The eight dots in the first byte have colors 0..7 from left to right.
 0 $D410 WRITE $55 0 WRITE $33 $4000 WRITE $0F $8000 WRITE ;
: AA-RUN ( op -- blue red green )
 AA-SEED $80 OR $D410 WRITE $A5 $8000 WRITE AA-COLORS ;
5 $D411 WRITE
T{ 0 AA-RUN -> $FF 0 $FF }T
T{ 1 AA-RUN -> 0 0 0 }T
T{ 2 AA-RUN -> $FF $33 $FF }T
T{ 3 AA-RUN -> $55 0 $0F }T
T{ 4 AA-RUN -> $AA $33 $F0 }T
T{ 5 AA-RUN -> $AA $CC $F0 }T
$81 $D41C WRITE $42 $D41D WRITE $24 $D41E WRITE
T{ 6 AA-RUN -> $81 $42 $24 }T
T{ 7 AA-RUN $D413 READ -> $55 $33 $0F 0 }T

\ Compare is independent of the D412 write mask. D413 reads the result,
\ not the first written slot. D41A is the last of eight comparison slots.
$FF $D412 WRITE 1 $D413 WRITE 6 $D41A WRITE
T{ $D413 READ $D41A READ -> 0 $FF }T
T{ $4000 READ $D413 READ AA-COLORS -> $33 $42 $55 $33 $0F }T
$81 $D413 WRITE 0 READ DROP
T{ $D413 READ -> 2 }T
1 $D41B WRITE 0 READ DROP
T{ $D413 READ -> 3 }T
7 $D41B WRITE 0 READ DROP
T{ $D413 READ -> $FF }T
$86 $D41A WRITE 0 READ DROP
T{ $D413 READ -> 0 }T
0 $D41B WRITE 1 $D413 WRITE 6 $D41A WRITE

\ Equal: set only color 1 to white, since D412 protects the color-6 dot.
7 $D411 WRITE 2 $D412 WRITE $C0 $D410 WRITE
T{ $4000 READ $D413 READ AA-COLORS -> $73 $42 $55 $73 $4F }T
\ Not equal: erase all but the original colors 1 and 6.
AA-SEED 0 $D411 WRITE 0 $D412 WRITE $E0 $D410 WRITE 0 0 WRITE
T{ $D413 READ AA-COLORS -> $42 $40 2 2 }T
\ Conditional XOR with the blue plane disabled. Ignore blue in comparisons.
AA-SEED 1 $D41B WRITE 7 $D411 WRITE $C4 $D410 WRITE
T{ 0 AV-ALU-APPLY $D413 READ AA-COLORS -> $C3 $55 $F0 $CC }T
\ A normal operation leaves the compare result intact.
0 $D41B WRITE $85 $D410 WRITE $F0 $D412 WRITE
T{ 0 READ $D413 READ AA-COLORS -> $5A $C3 $5A $FF $C3 }T

\ FD37 hides blue as FF from comparison. Red and green are still writable.
AA-SEED 1 VIDEO-MULTIPAGE! 0 $D412 WRITE $C1 $D410 WRITE
T{ 0 READ $D413 READ AA-COLORS -> $FF $C0 $55 $33 $0F }T
0 VIDEO-MULTIPAGE!
\ Apply the logical address exactly once, with the page-1 analog half wrap.
TRUE AV-ANALOG! $24 $D430 WRITE 1 $D40F WRITE
$80 $D410 WRITE 3 $D411 WRITE $1FFF AV-ALU-APPLY
T{ AV-VRAM1 C@ AV-VRAM1 $4000 + C@ AV-VRAM1 $2000 + C@ -> $FF $FF 0 }T
0 $D410 WRITE 0 $D411 WRITE $1FFF AV-ALU-APPLY
T{ AV-ALU? $1FFF READ -> FALSE $FF }T
AV-ALU-RESET
T{ $D413 READ $D41B READ $D410 READ -> 0 0 0 }T
T{ DEPTH -> 0 }T
CHECK-DONE
