\ FM-7 indexed video. FM7emu (MIT). Hardware facts: docs/SOURCES.md [SS].
640 CONSTANT VIDEO-WIDTH
200 CONSTANT VIDEO-HEIGHT
CREATE VIDEO-PIXELS VIDEO-WIDTH VIDEO-HEIGHT * ALLOT
\ GFX-INDEXED expects 256 cells of $RRGGBB (same API used by C64emu).
CREATE VIDEO-PALETTE 256 CELLS ALLOT
VARIABLE SUB-VRAM-ENABLED
VARIABLE SUB-DISPLAY-ENABLED
VARIABLE SUB-VRAM-OFFSET
VARIABLE AV-ANALOG
\ Approximate 15 kHz timing on the existing 262-line machine clock.
127 CONSTANT VIDEO-LINE-CYCLES
262 CONSTANT VIDEO-LINES
: AV-RASTER ( -- status )
 CYCLES @ VIDEO-LINE-CYCLES VIDEO-LINES * MOD VIDEO-LINE-CYCLES /MOD
 DUP 24 32 WITHIN IF 2DROP 1 EXIT THEN
 62 >= SWAP 48 >= AND 2 AND ;
CREATE AV-VRAM1 $C000 ALLOT
VARIABLE AV-OFFSET1
VARIABLE AV-ACTIVE-PAGE VARIABLE AV-DISPLAY-PAGE
VARIABLE AV-FINE-OFFSET VARIABLE AV-NMI-MASK
: AV-OFFSET ( page-index -- addr ) IF AV-OFFSET1 ELSE SUB-VRAM-OFFSET THEN ;
: AV-OFFSET@ ( page-index -- offset ) AV-OFFSET @ ;
: AV-VRAM ( page-index -- addr ) IF AV-VRAM1 ELSE SUB-CPU CPU-RAM CPU-FIELD @ THEN ;
: VIDEO-DISPLAY-VRAM ( -- addr ) AV-DISPLAY-PAGE @ AV-VRAM ;
: VIDEO-DISPLAY-OFFSET ( -- offset ) AV-DISPLAY-PAGE @ AV-OFFSET@ ;
: SUB-VRAM-OFFSET@ ( -- offset ) AV-ACTIVE-PAGE @ AV-OFFSET@ ;
VARIABLE VIDEO-MULTIPAGE
\ FD38..FD3F retain four bits, of which only B/R/G drive the indexed image.
CREATE VIDEO-DIGITAL 8 ALLOT
: VIDEO-PALETTE@ ( index -- byte ) VIDEO-DIGITAL + C@ $F0 OR ;
: VIDEO-PALETTE! ( color index -- )
 OVER $0F AND OVER VIDEO-DIGITAL + C!
 CELLS VIDEO-PALETTE + >R
 DUP 1 AND IF $FF ELSE 0 THEN
 OVER 2 AND IF $FF0000 OR THEN
 SWAP 4 AND IF $FF00 OR THEN R> ! ;
: SUB-VRAM-ADDRESS { address -- host }
 AV-ANALOG @ IF $1FFF ELSE $3FFF THEN { mask }
 address mask INVERT AND address SUB-VRAM-OFFSET@ + mask AND OR
 AV-ACTIVE-PAGE @ AV-VRAM + ;
: SUB-VRAM-ALLOWED? ( address -- flag )
 14 RSHIFT 1 SWAP LSHIFT VIDEO-MULTIPAGE @ AND 0= SUB-VRAM-ENABLED @ AND ;
CREATE AV-ALU-REGS 16 ALLOT AV-ALU-REGS 16 ERASE
VARIABLE AV-COMPARE-RESULT
: AV-ALU? ( -- flag ) AV-ALU-REGS C@ $80 AND 0<> ;
: AV-TILE? ( -- flag ) AV-ALU-REGS C@ $87 AND $86 = ;
: AV-ALU@ ( address -- value )
 DUP $D410 $D413 WITHIN OVER $D41B = OR IF
  $D410 - AV-ALU-REGS + C@ EXIT
 THEN
 $D413 = IF AV-COMPARE-RESULT @ ELSE $FF THEN ;

\ Compare all eight dots in parallel. Each enabled slot accepts one B/R/G
\ combination. D41B excludes a plane; a CPU-hidden plane instead reads as FF.
: AV-ALU-MATCH { base color | matches -- mask }
 $FF TO matches
 3 0 DO
  1 I LSHIFT { bit }
  AV-ALU-REGS 11 + C@ bit AND 0= IF
   VIDEO-MULTIPAGE @ bit AND IF $FF ELSE base I 14 LSHIFT + C@ THEN
   color bit AND 0= IF INVERT THEN matches AND TO matches
  THEN
 LOOP matches ;
: AV-ALU-COMPARE { base -- }
 0 8 0 DO
  AV-ALU-REGS 3 + I + C@ { color }
  color $80 AND 0= IF base color AV-ALU-MATCH OR THEN
 LOOP AV-COMPARE-RESULT ! ;
: AV-ALU-BYTE { old plane op -- byte }
 AV-ALU-REGS 1+ C@ 1 plane LSHIFT AND IF $FF ELSE 0 THEN { color }
 op CASE
  0 OF color ENDOF
  1 OF 0 ENDOF
  2 OF old color OR ENDOF
  3 OF old color AND ENDOF
  4 OF old color XOR ENDOF
  5 OF old INVERT ENDOF
  6 OF AV-ALU-REGS 12 + plane + C@ ENDOF
 ENDCASE ;
: AV-ALU-APPLY ( address -- )
 AV-ALU? 0= IF DROP EXIT THEN
 $3FFF AND SUB-VRAM-ADDRESS { base }
 AV-ALU-REGS C@ { command }
 command 7 AND { op }
 op 7 = IF base AV-ALU-COMPARE EXIT THEN
 AV-ALU-REGS 2 + C@ { mask }
 \ Keep masked dots unchanged. Compare the original colors before any writes.
 command $40 AND IF
  base AV-ALU-COMPARE AV-COMPARE-RESULT @
  command $20 AND 0= IF INVERT THEN mask OR TO mask
 THEN
 AV-ALU-REGS 11 + C@ VIDEO-MULTIPAGE @ OR { disabled }
 3 0 DO
  disabled 1 I LSHIFT AND 0= IF
   base I 14 LSHIFT + { dest }
   dest C@ DUP mask AND SWAP I op AV-ALU-BYTE mask INVERT AND OR dest C!
  THEN
 LOOP ;
: SUB-VRAM-READ ( address -- byte )
 AV-ALU? IF DUP AV-ALU-APPLY THEN
 DUP SUB-VRAM-ALLOWED? IF SUB-VRAM-ADDRESS C@ ELSE DROP $FF THEN ;
: SUB-VRAM-WRITE ( byte address -- )
 AV-ALU? IF NIP AV-ALU-APPLY EXIT THEN
 DUP SUB-VRAM-ALLOWED? IF SUB-VRAM-ADDRESS C! ELSE 2DROP THEN ;
: SUB-VRAM-MAP-PLANE { first-page pages | backing offset tail-page tail-offset -- }
 AV-ACTIVE-PAGE @ AV-VRAM first-page 8 LSHIFT + TO backing
 pages 8 LSHIFT DUP 1- SUB-VRAM-OFFSET@ AND TO offset
 offset - 256 / TO tail-page
 backing offset + first-page tail-page MAP-RAM
 offset $FF AND TO tail-offset
 \ Only the page crossing the 8 or 16 KiB wrap needs bytewise translation.
 tail-offset IF first-page tail-page + 1 MAP-IO tail-page 1+ TO tail-page THEN
 backing tail-offset + first-page tail-page + pages tail-page - MAP-RAM ;
: SUB-VRAM-MAP ( -- ) \ called with SUB-CPU current
 AV-ALU? IF 0 $C0 MAP-IO EXIT THEN
 3 0 DO
  SUB-VRAM-ENABLED @ VIDEO-MULTIPAGE @ 1 I LSHIFT AND 0= AND IF
   AV-ANALOG @ IF
    I $40 * $20 SUB-VRAM-MAP-PLANE I $40 * $20 + $20 SUB-VRAM-MAP-PLANE
   ELSE I $40 * $40 SUB-VRAM-MAP-PLANE THEN
  ELSE I $40 * $40 MAP-IO THEN
 LOOP ;
: AV-ALU-REMAP ( -- )
 CURRENT-CPU @ >R SUB-CPU CPU-SWITCH SUB-VRAM-MAP R> CPU-SWITCH ;
: AV-ALU! ( value address -- )
 AV-ALU? >R $D410 - AV-ALU-REGS + C!
 R> AV-ALU? <> IF AV-ALU-REMAP THEN ;
: AV-ALU-RESET ( -- )
 AV-ALU? AV-ALU-REGS 16 ERASE AV-ALU-REGS 3 + 8 $80 FILL
 0 AV-COMPARE-RESULT ! IF AV-ALU-REMAP THEN ;
: SUB-VRAM-OFFSET! ( offset -- )
 DUP SUB-VRAM-OFFSET@ <> IF AV-ACTIVE-PAGE @ AV-OFFSET ! SUB-VRAM-MAP ELSE DROP THEN ;
: VIDEO-MULTIPAGE! ( byte -- )
 $77 AND VIDEO-MULTIPAGE !
 CURRENT-CPU @ >R SUB-CPU CPU-SWITCH SUB-VRAM-MAP R> CPU-SWITCH ;
\ Reset and standalone renders overwrite the player's shared source image.
VARIABLE VIDEO-ROWS-CACHED
: AV-VIDEO-FLAGS! ( byte -- )
 DUP $80 AND 0<> AV-NMI-MASK !
 AV-NMI-MASK @ IF NMI-BIT INVERT INT-LINES @ AND INT-LINES ! THEN
 DUP 4 AND 0<> AV-FINE-OFFSET !
 DUP 6 RSHIFT 1 AND DUP AV-DISPLAY-PAGE @ <> IF FALSE VIDEO-ROWS-CACHED ! THEN
 AV-DISPLAY-PAGE !
 5 RSHIFT 1 AND DUP AV-ACTIVE-PAGE @ <> IF
  AV-ACTIVE-PAGE ! SUB-VRAM-MAP
 ELSE DROP THEN ;
: AV-ANALOG! ( flag -- )
 0<> DUP AV-ANALOG @ = IF DROP EXIT THEN
 AV-ANALOG ! FALSE VIDEO-ROWS-CACHED !
 CURRENT-CPU @ >R SUB-CPU CPU-SWITCH SUB-VRAM-MAP R> CPU-SWITCH ;
: VIDEO-RESET ( -- )
 AV-ALU-RESET
 FALSE AV-ANALOG ! 0 AV-OFFSET1 ! AV-VRAM1 $C000 ERASE
 0 AV-ACTIVE-PAGE ! 0 AV-DISPLAY-PAGE ! FALSE AV-FINE-OFFSET ! FALSE AV-NMI-MASK !
 FALSE VIDEO-ROWS-CACHED !
 FALSE SUB-VRAM-ENABLED ! FALSE SUB-DISPLAY-ENABLED !
 0 SUB-VRAM-OFFSET ! 0 VIDEO-MULTIPAGE !
 VIDEO-PIXELS VIDEO-WIDTH VIDEO-HEIGHT * ERASE VIDEO-PALETTE 256 CELLS ERASE
 8 0 DO I 8 OR I VIDEO-PALETTE! LOOP ;
\ Expand a VRAM byte to eight indexed pixel bytes, MSB first, in one 64-bit cell.
CREATE VIDEO-EXPAND 256 CELLS ALLOT
: VIDEO-EXPAND-BYTE ( byte -- pixels )
 0 8 0 DO OVER $80 I RSHIFT AND IF 1 I 8 * LSHIFT OR THEN LOOP NIP ;
:NONAME 256 0 DO I VIDEO-EXPAND-BYTE VIDEO-EXPAND I CELLS + ! LOOP ; EXECUTE
: VIDEO-PLANE-BITS ( ram offset plane -- pixels )
 DUP 4 + 1 SWAP LSHIFT VIDEO-MULTIPAGE @ AND IF 2DROP DROP 0 EXIT THEN
 $4000 * + + C@ CELLS VIDEO-EXPAND + @ ;
\ Nonempty interval of eight-pixel groups, indexed before scrolling.
VIDEO-WIDTH 8 / CONSTANT VIDEO-ROW-BYTES
: VIDEO-RENDER-RANGE { first limit -- }
 VIDEO-DISPLAY-VRAM { vram }
 VIDEO-DISPLAY-OFFSET { offset }
 \ Bits 4..6 mask displayed planes. Bits 0..2 affect CPU access only.
 VIDEO-MULTIPAGE @ $70 AND 0= IF
  limit first DO
   vram I offset + $3FFF AND + { addr }
   addr C@ CELLS VIDEO-EXPAND + @
   addr $4000 + C@ CELLS VIDEO-EXPAND + @ 1 LSHIFT OR
   addr $8000 + C@ CELLS VIDEO-EXPAND + @ 2 LSHIFT OR
   VIDEO-PIXELS I 8 * + !
  LOOP EXIT
 THEN
 limit first DO
  I offset + $3FFF AND { position }
  vram position 0 VIDEO-PLANE-BITS
  vram position 1 VIDEO-PLANE-BITS 1 LSHIFT OR
  vram position 2 VIDEO-PLANE-BITS 2 LSHIFT OR
  VIDEO-PIXELS I 8 * + !
 LOOP ;

: VIDEO-RENDER ( -- )
 FALSE VIDEO-ROWS-CACHED !
 \ Render disabled CRT output as fixed black using reserved index 8. This is an
 \ implementation policy; electrical output during blanking is not verified.
 SUB-DISPLAY-ENABLED @ 0= IF VIDEO-PIXELS VIDEO-WIDTH VIDEO-HEIGHT * 8 FILL EXIT THEN
 0 VIDEO-ROW-BYTES VIDEO-HEIGHT * VIDEO-RENDER-RANGE ;
