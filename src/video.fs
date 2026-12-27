\ FM-7 indexed video. FM7emu (MIT). Hardware facts: docs/SOURCES.md [SS].
640 CONSTANT VIDEO-WIDTH
200 CONSTANT VIDEO-HEIGHT
CREATE VIDEO-PIXELS VIDEO-WIDTH VIDEO-HEIGHT * ALLOT
\ GFX-INDEXED expects 256 cells of $RRGGBB (same API used by C64emu).
CREATE VIDEO-PALETTE 256 CELLS ALLOT
VARIABLE SUB-VRAM-ENABLED
VARIABLE SUB-DISPLAY-ENABLED
VARIABLE SUB-VRAM-OFFSET
VARIABLE VIDEO-MULTIPAGE
: VIDEO-PALETTE! ( color index -- )
 CELLS VIDEO-PALETTE + >R
 DUP 1 AND IF $FF ELSE 0 THEN
 OVER 2 AND IF $FF0000 OR THEN
 SWAP 4 AND IF $FF00 OR THEN R> ! ;
: SUB-VRAM-ADDRESS ( address -- host )
 DUP $C000 AND SWAP SUB-VRAM-OFFSET @ + $3FFF AND OR CPU-RAM @ + ;
: SUB-VRAM-ALLOWED? ( address -- flag )
 14 RSHIFT 1 SWAP LSHIFT VIDEO-MULTIPAGE @ AND 0= SUB-VRAM-ENABLED @ AND ;
: SUB-VRAM-READ ( address -- byte )
 DUP SUB-VRAM-ALLOWED? IF SUB-VRAM-ADDRESS C@ ELSE DROP $FF THEN ;
: SUB-VRAM-WRITE ( byte address -- )
 DUP SUB-VRAM-ALLOWED? IF SUB-VRAM-ADDRESS C! ELSE 2DROP THEN ;
: SUB-VRAM-MAP-PLANE { bank | backing first-page head-pages tail-page tail-offset -- }
 CPU-RAM @ bank $4000 * + TO backing bank $40 * TO first-page
 $4000 SUB-VRAM-OFFSET @ - 256 / TO head-pages
 backing SUB-VRAM-OFFSET @ + first-page head-pages MAP-RAM
 head-pages TO tail-page SUB-VRAM-OFFSET @ $FF AND TO tail-offset
 \ A 32-byte scroll can split a 256-byte CPU page at the 16 KiB wrap.
 \ Only this page needs bytewise translation; both contiguous runs stay direct.
 tail-offset IF first-page tail-page + 1 MAP-IO tail-page 1+ TO tail-page THEN
 backing tail-offset + first-page tail-page + $40 tail-page - MAP-RAM ;
: SUB-VRAM-MAP ( -- ) \ called with SUB-CPU current
 3 0 DO
  SUB-VRAM-ENABLED @ VIDEO-MULTIPAGE @ 1 I LSHIFT AND 0= AND IF
   I SUB-VRAM-MAP-PLANE
  ELSE I $40 * $40 MAP-IO THEN
 LOOP ;
: SUB-VRAM-OFFSET! ( offset -- )
 DUP SUB-VRAM-OFFSET @ <> IF SUB-VRAM-OFFSET ! SUB-VRAM-MAP ELSE DROP THEN ;
: VIDEO-MULTIPAGE! ( byte -- )
 $77 AND VIDEO-MULTIPAGE !
 CURRENT-CPU @ >R SUB-CPU CPU-SWITCH SUB-VRAM-MAP R> CPU-SWITCH ;
\ Reset and standalone renders overwrite the player's shared source image.
VARIABLE VIDEO-ROWS-CACHED
: VIDEO-RESET ( -- )
 FALSE VIDEO-ROWS-CACHED !
 FALSE SUB-VRAM-ENABLED ! FALSE SUB-DISPLAY-ENABLED !
 0 SUB-VRAM-OFFSET ! 0 VIDEO-MULTIPAGE !
 VIDEO-PIXELS VIDEO-WIDTH VIDEO-HEIGHT * ERASE VIDEO-PALETTE 256 CELLS ERASE
 8 0 DO I I VIDEO-PALETTE! LOOP ;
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
 SUB-CPU CPU-RAM CPU-FIELD @ { vram }
 \ Bits 4..6 mask displayed planes. Bits 0..2 affect CPU access only.
 VIDEO-MULTIPAGE @ $70 AND 0= IF
  SUB-VRAM-OFFSET @ { offset }
  limit first DO
   vram I offset + $3FFF AND + { addr }
   addr C@ CELLS VIDEO-EXPAND + @
   addr $4000 + C@ CELLS VIDEO-EXPAND + @ 1 LSHIFT OR
   addr $8000 + C@ CELLS VIDEO-EXPAND + @ 2 LSHIFT OR
   VIDEO-PIXELS I 8 * + !
  LOOP EXIT
 THEN
 limit first DO
  I SUB-VRAM-OFFSET @ + $3FFF AND { position }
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
