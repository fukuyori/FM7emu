\ FM77AV20EX read-only boot trace. FM7emu (MIT).
\ sigma tools/trace-av-boot.fs --disk0 FILE --disk1 FILE [--roms DIR]
INCLUDE src/player.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE TR-INTERVAL
VARIABLE TR-RETURN 0 TR-RETURN !
VARIABLE TR-VIDEO FALSE TR-VIDEO !
6000 PLAYER-LIMIT ! 400 TR-INTERVAL !
: TR-USAGE ( -- )
 ." sigma tools/trace-av-boot.fs [--disk0 FILE] [--disk1 FILE] [--roms DIR]" CR
 ."     [--frames N] [--interval N] (defaults: 6000 frames, every 400)" CR
 ."     [--return-at N] Send Return once after N frames (default: no input)." CR
 ."     [--video] Trace display registers and cumulative VRAM writes by 8 KiB block." CR
 ." FM77AV20EX; default ROM directory roms/fm77av. Image 0, read-only." CR
 ." Events use zero-based frames and hexadecimal ports/PCs. Counts are cumulative." CR
 ." FD1B counts register reads. bytes counts transfers acknowledged with DRQ." CR ;
: TR-OPTION ( addr len -- )
 2DUP S" --video" COMPARE 0= IF 2DROP TRUE TR-VIDEO ! EXIT THEN
 2DUP S" --return-at" COMPARE 0= IF 2DROP NEXT-ARG PLAYER-NUMBER TR-RETURN ! EXIT THEN
 2DUP S" --interval" COMPARE 0= IF 2DROP NEXT-ARG PLAYER-NUMBER TR-INTERVAL ! EXIT THEN
 2DUP S" --disk0" COMPARE 0= IF PLAYER-OPTION EXIT THEN
 2DUP S" --disk1" COMPARE 0= IF PLAYER-OPTION EXIT THEN
 2DUP S" --roms" COMPARE 0= IF PLAYER-OPTION EXIT THEN
 2DUP S" --frames" COMPARE 0= IF PLAYER-OPTION EXIT THEN
 2DUP S" --help" COMPARE 0= IF PLAYER-OPTION EXIT THEN
 2DROP PLAYER-ARG-ERROR THROW ;

CREATE TR-READS 256 CELLS ALLOT TR-READS 256 CELLS ERASE
CREATE TR-WRITES 256 CELLS ALLOT TR-WRITES 256 CELLS ERASE
VARIABLE TR-DATA0 VARIABLE TR-DATA1 VARIABLE TR-STARTED
VARIABLE TR-BYTES0 VARIABLE TR-BYTES1
: TR-DATA@ ( -- byte )
 FDC-OP @ 2 = XFER-STAGE @ 2 = AND FDC-DRQ @ AND IF
  FDC-DRIVE @ CASE
   0 OF 1 TR-BYTES0 +! ENDOF
   1 OF 1 TR-BYTES1 +! ENDOF
  ENDCASE
 THEN XFER-DATA@ ;
: TR-HEX ( n -- ) HEX . DECIMAL ;
: TR-TIME ( -- ) ." frame=" MACHINE-FRAMES @ . ." cycle=" CYCLES @ . ;
: TR-PORT { addr table -- }
 addr $FD00 $FE00 WITHIN 0= IF EXIT THEN
 table addr $FF AND CELLS + { counter }
 counter @ 0= IF
  TR-TIME table TR-READS = IF ." first-read=" ELSE ." first-write=" THEN
  addr TR-HEX ." pc=" OP-PC @ TR-HEX CR
 THEN 1 counter +! ;

\ Intercept only RAM page 01 until the first instruction fetch at 0100.
\ The bus also routes data accesses here. Those still address the original RAM.
VARIABLE TR-IPL 0 TR-IPL !
: TR-TRAP? ( addr -- flag )
 $100 $200 WITHIN TR-IPL @ 0= AND 0 AV-PHYSICAL $30 = AND ;
: TR-READ ( addr -- byte )
 DUP TR-TRAP? IF
  DUP $100 = OP-PC @ $100 = AND IF
   TR-TIME ." first-IPL=0100 drive=" FDC-DRIVE @ . CR
   TRUE TR-IPL ! CPU-RAM @ $100 + 1 1 MAP-RAM
  THEN CPU-RAM @ + C@ EXIT
 THEN
 DUP TR-READS TR-PORT
 DUP $FD1B = IF FDC-DRIVE @ CASE
  0 OF 1 TR-DATA0 +! ENDOF
  1 OF 1 TR-DATA1 +! ENDOF
 ENDCASE THEN
 DUP $FD12 = TR-READS $12 CELLS + @ 1 = AND IF
  AV-IO-READ DUP ." FD12-value=" TR-HEX CR EXIT
 THEN AV-IO-READ ;
\ Only the diagnostic redirects fast VRAM writes. Keep the original read map
\ and reapply the trap whenever a device changes the sub CPU's page tables.
CREATE TR-BLOCKS 12 CELLS ALLOT TR-BLOCKS 12 CELLS ERASE
CREATE TR-SUB-PORTS 256 CELLS ALLOT TR-SUB-PORTS 256 CELLS ERASE
VARIABLE TR-D430 0 TR-D430 !
VARIABLE TR-D430-READS 0 TR-D430-READS !
VARIABLE TR-TILES 0 TR-TILES !
VARIABLE TR-FD12 0 TR-FD12 !
: TR-ARM ( -- ) SUB-CPU WRITE-PAGES CPU-FIELD @ $C0 CELLS ERASE ;
: TR-REG { value addr -- }
 TR-TIME ." video=" addr TR-HEX ." value=" value TR-HEX ." pc=" OP-PC @ TR-HEX CR ;
: TR-SUB-WRITE { value addr -- }
 addr $C000 < IF
  AV-ALU? IF
   AV-TILE? IF 1 TR-TILES +! THEN value addr SUB-IO-WRITE EXIT
  THEN
  addr SUB-VRAM-ALLOWED? IF
   addr 13 RSHIFT TR-D430 @ $20 AND IF 6 + THEN CELLS TR-BLOCKS + 1 SWAP +!
  THEN value addr SUB-IO-WRITE EXIT
 THEN
 addr $D400 $D500 WITHIN IF
  addr $FF AND CELLS TR-SUB-PORTS + { counter }
  counter @ 0= addr $D430 = value TR-D430 @ <> AND OR IF value addr TR-REG THEN
  1 counter +! addr $D430 = IF value TR-D430 ! THEN
 THEN
 value addr SUB-IO-WRITE
 addr $D400 $D800 WITHIN IF TR-ARM THEN ;
: TR-SUB-READ ( addr -- byte )
 DUP $C000 < AV-TILE? AND IF 1 TR-TILES +! THEN
 DUP $D430 = IF 1 TR-D430-READS +! THEN
 DUP SUB-IO-READ SWAP $D400 $D800 WITHIN IF TR-ARM THEN ;
: TR-MAIN-VIDEO { value addr -- }
 addr $FD12 = IF value TR-FD12 ! THEN
 addr $FD12 $FD14 WITHIN addr $FD37 = OR IF value addr TR-REG THEN ;
: TR-VIDEO-SAMPLE ( -- )
 TR-TIME ." FD12=" TR-FD12 @ TR-HEX ." D430=" TR-D430 @ TR-HEX
 ." FD30..34-W=" $35 $30 DO TR-WRITES I CELLS + @ . LOOP
 ." FD30..34-R=" $35 $30 DO TR-READS I CELLS + @ . LOOP
 ." D430-W=" TR-SUB-PORTS $30 CELLS + @ . ." D430-R=" TR-D430-READS @ .
 ." type-B=" AV-TYPE-B @ 1 AND . ." tile-ops=" TR-TILES @ .
 ." offset=" SUB-VRAM-OFFSET@ TR-HEX ." VRAM-W=" 12 0 DO TR-BLOCKS I CELLS + @ . LOOP CR ;
: TR-WRITE ( byte addr -- )
 DUP TR-TRAP? IF CPU-RAM @ + C! EXIT THEN
 DUP TR-WRITES TR-PORT
 TR-VIDEO @ IF 2DUP TR-MAIN-VIDEO THEN
 DUP $FD80 $FD94 WITHIN OVER $FD12 = OR IF
  DUP $FF AND CELLS TR-WRITES + @ 8 <= IF
   TR-TIME ." write=" DUP TR-HEX ." value=" OVER TR-HEX ." pc=" OP-PC @ TR-HEX CR
  THEN
 THEN AV-IO-WRITE
 TR-VIDEO @ IF TR-ARM THEN
 $100 TR-TRAP? IF 1 1 MAP-IO THEN ;
: TR-PC ( -- )
 ." main=" MAIN-CPU R.PC CPU-FIELD @ TR-HEX
 ." sub=" SUB-CPU R.PC CPU-FIELD @ TR-HEX
 ." basic=" BASIC-VISIBLE @ 1 AND . ." mode=" AV-MODE @ TR-HEX
 ." bank8=" $FD88 AV-BANK C@ TR-HEX ;
: TR-SAMPLE ( -- )
 TR-TIME TR-PC
 ." FD1B-0=" TR-DATA0 @ . ." FD1B-1=" TR-DATA1 @ .
 ." bytes-0=" TR-BYTES0 @ . ." bytes-1=" TR-BYTES1 @ .
 ." FD05-R=" TR-READS 5 CELLS + @ . ." sub-status=" SUB-STATUS TR-HEX
 ." sub-command=" SHARED-RAM 2 + C@ TR-HEX
 ." FD12-R=" TR-READS $12 CELLS + @ . ." FD12-W=" TR-WRITES $12 CELLS + @ .
 ." FD3C-R=" TR-READS $3C CELLS + @ . ." FDC-error=" FDC-ERROR @ TR-HEX
 AV-ANALOG @ IF
  AV-RENDER-RGB
  ." rgb-crc32=" 0 AV-RGB 320 200 * 4 * CRC32 TR-HEX
  ." palette-crc32=" 0 AV-PALETTE 4096 CELLS CRC32 TR-HEX CR
 ELSE
  VIDEO-RENDER
  ." pixels-crc32=" 0 VIDEO-PIXELS VIDEO-WIDTH VIDEO-HEIGHT * CRC32 TR-HEX
  ." palette-crc32=" 0 VIDEO-PALETTE 8 CELLS CRC32 TR-HEX CR
 THEN
 TR-VIDEO @ IF TR-VIDEO-SAMPLE THEN ;
: TR-MOUNT { drive -- }
 drive PLAYER-DISK-PATH DUP @ IF PLAYER-PATH@ 0 drive DISK-OPEN ELSE DROP THEN ;
: TR-RUN ( -- )
 BEGIN NEXT-ARG DUP WHILE TR-OPTION REPEAT 2DROP
 PLAYER-HELP @ IF TR-USAGE EXIT THEN
 TRUE AV20EX ! PLAYER-ROM-DIR ROM-LOAD
 0 TR-MOUNT 1 TR-MOUNT TRUE FDC-PRESENT ! FM7-POWER
 TRUE TR-STARTED ! ['] TR-DATA@ IS FDC-DATA-READ
 TR-VIDEO @ IF
  SUB-CPU CPU-SWITCH ['] TR-SUB-WRITE IO-WRITE-XT ! ['] TR-SUB-READ IO-READ-XT !
  MAIN-CPU CPU-SWITCH TR-ARM
 THEN
 ['] TR-READ IO-READ-XT ! ['] TR-WRITE IO-WRITE-XT ! 1 1 MAP-IO
 ." reset " TR-SAMPLE
 BEGIN MACHINE-FRAMES @ PLAYER-LIMIT @ < WHILE
  PLAYER-LIMIT @ MACHINE-FRAMES @ - TR-INTERVAL @ MIN
  TR-RETURN @ IF TR-RETURN @ MACHINE-FRAMES @ - MIN THEN
  MACHINE-RUN TR-SAMPLE
  MACHINE-FRAMES @ TR-RETURN @ = IF
   TR-TIME ." key=Return" CR 13 KEY-SEND 0 TR-RETURN !
  THEN
 REPEAT ;
: TR-MAIN ( -- )
 ['] TR-RUN CATCH PLAYER-DISKS-CLOSE
 ?DUP IF ." trace error=" . TR-STARTED @ IF
  ." frame=" MACHINE-FRAMES @ . TR-PC ." instruction=" OP-PC @ TR-HEX
  ." bytes-0=" TR-BYTES0 @ . ." bytes-1=" TR-BYTES1 @ .
 ELSE ." see --help" THEN CR
  TRUE ABORT" AV boot trace failed"
 THEN ;
TR-MAIN BYE
