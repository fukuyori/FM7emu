\ CPU-visible VRAM scroll offsets, independent planes and wrapping (MIT).
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
: VS-OFFSET ( amount -- ) DUP 8 RSHIFT $D40E WRITE $D40F WRITE ;
: VS-RAW ( offset -- byte ) CPU-RAM @ + C@ ;
: VS-START ( -- ) FM7-MEMORY-RESET SUB-CPU CPU-SWITCH $D409 READ DROP $D408 READ DROP ;
: VS-PLANES ( -- )
 3 0 DO I $4000 * { bank }
  $5A bank WRITE $A5 bank $3FE0 + WRITE
  T{ bank $20 + VS-RAW bank VS-RAW bank READ -> $5A $A5 $5A }T
  \ Last logical byte before physical wrap and first byte after it.
  $1234 bank $3FDF + WRITE16
  T{ bank $3FFF + VS-RAW bank VS-RAW bank $3FDF + READ16 -> $12 $34 $1234 }T
  \ Last logical byte of the plane maps to physical 001F, not the next plane.
  $6B bank $3FFF + WRITE
  T{ bank $1F + VS-RAW bank $3FFF + READ -> $6B $6B }T
 LOOP ;
VS-START $20 VS-OFFSET VS-PLANES
\ An IO wrap page and its neighboring direct page must agree across the seam.
$C1 $3EFF WRITE $D2 $3F00 WRITE
T{ $3F1F VS-RAW $3F20 VS-RAW $3EFF READ16 -> $C1 $D2 $C1D2 }T
\ Plane crossing in READ16 must keep each plane's own offset.
$11 $3FFF WRITE $22 $4000 WRITE
T{ $1F VS-RAW $4020 VS-RAW $3FFF READ16 -> $11 $22 $1122 }T
$3344 $3FFF WRITE16
T{ $1F VS-RAW $4020 VS-RAW $3FFF READ16 -> $33 $44 $3344 }T
\ Page-aligned offset, then the largest 32-byte-aligned offset.
$100 VS-OFFSET $71 0 WRITE $72 $3F00 WRITE
T{ $100 VS-RAW 0 VS-RAW 0 READ $3F00 READ -> $71 $72 $71 $72 }T
$3FE0 VS-OFFSET $81 0 WRITE $82 $20 WRITE
T{ $3FE0 VS-RAW 0 VS-RAW 0 READ $20 READ -> $81 $82 $81 $82 }T
\ Both halves of the hardware register change CPU translation immediately.
0 $D40E WRITE $83 0 WRITE
T{ SUB-VRAM-OFFSET @ $E0 VS-RAW -> $E0 $83 }T
$FF $D40F WRITE
T{ SUB-VRAM-OFFSET @ -> $E0 }T
\ CPU and display use the same origin; no double shift of CPU writes.
VS-START $20 VS-OFFSET
$80 0 WRITE $80 $4000 WRITE $80 $8000 WRITE VIDEO-RENDER
T{ VIDEO-PIXELS C@ VIDEO-PIXELS 8 + C@ -> 7 0 }T
\ The main CPU's multipage write must retain the sub CPU's scroll mapping.
MAIN-CPU CPU-SWITCH 1 $FD37 WRITE
T{ CURRENT-CPU @ -> MAIN-CPU }T
SUB-CPU CPU-SWITCH
T{ 0 READ $4000 READ $8000 READ -> $FF $80 $80 }T
$33 0 WRITE $44 $4000 WRITE
T{ $20 VS-RAW $4020 VS-RAW -> $80 $44 }T
0 VIDEO-MULTIPAGE! $80 $4000 WRITE
T{ 0 READ -> $80 }T
$10 VIDEO-MULTIPAGE! VIDEO-RENDER
T{ VIDEO-PIXELS C@ 0 READ -> 6 $80 }T
0 VIDEO-MULTIPAGE!
\ Gate changes block CPU writes without moving the displayed image.
0 $D409 WRITE $55 0 WRITE
T{ 0 READ $20 VS-RAW -> $FF $80 }T
VIDEO-RENDER T{ VIDEO-PIXELS C@ -> 7 }T
$D409 READ DROP
T{ 0 READ -> $80 }T
0 $D409 WRITE $40 VS-OFFSET
T{ SUB-VRAM-OFFSET @ 0 READ -> $40 $FF }T
$D409 READ DROP $99 0 WRITE
T{ $40 VS-RAW $20 VS-RAW 0 READ -> $99 $80 $99 }T
FM7-MEMORY-RESET SUB-CPU CPU-SWITCH
T{ SUB-VRAM-OFFSET @ 0 READ -> 0 $FF }T
$D409 READ DROP $66 0 WRITE
T{ 0 VS-RAW $20 VS-RAW 0 READ -> $66 0 $66 }T
CHECK-DONE
