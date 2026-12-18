\ Real ROM acceptance: capture our BASIC program's SAVE signal, then read it. MIT.
\ The capture is test-only; the product has no tape recording operation.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
: TB-ROMS? ( -- flag )
 S" roms/fm7" ROM-PATH! S" fbasic300.rom" ROM-EXISTS?
 S" boot_bas.rom" ROM-EXISTS? AND S" subsys_c.rom" ROM-EXISTS? AND ;
TB-ROMS? [IF]
CREATE TB-BUFFER 2097152 ALLOT
VARIABLE TB-SIZE VARIABLE TB-MOTOR VARIABLE TB-LEVEL VARIABLE TB-LAST
VARIABLE TB-FINISHED VARIABLE TB-ZIP
: TB-PAIR { value -- }
 TB-SIZE @ 2097150 > ABORT" tape test capture full"
 value 8 RSHIFT TB-BUFFER TB-SIZE @ + C!
 value 255 AND TB-BUFFER TB-SIZE @ + 1+ C! 2 TB-SIZE +! ;
: TB-FLUSH { | units -- }
 CYCLES @ TB-LAST @ - 9 + 18 / TO units CYCLES @ TB-LAST !
 BEGIN units 0> WHILE
  units 32767 MIN DUP TB-LEVEL @ IF 32768 OR THEN TB-PAIR
  units SWAP - TO units
 REPEAT ;
: TB-CONTROL { octet -- }
 TB-MOTOR @ IF
  octet 2 AND 0= IF TB-FLUSH FALSE TB-MOTOR ! TRUE TB-FINISHED ! EXIT THEN
  octet 1 AND TB-LEVEL @ <> IF TB-FLUSH octet 1 AND TB-LEVEL ! THEN
 ELSE
  octet 2 AND IF TRUE TB-MOTOR ! CYCLES @ TB-LAST ! octet 1 AND TB-LEVEL ! THEN
 THEN ;
: TB-WRITE { octet port -- }
 port $FD00 = IF octet TB-CONTROL THEN octet port TYPE-MAIN-WRITE ;
: TB-CAPTURE ( path length -- )
 FALSE TB-FINISHED ! FALSE TB-MOTOR !
 S" XM7 TAPE IMAGE 0" TB-BUFFER SWAP MOVE 16 TB-SIZE !
 S" roms/fm7" ROM-LOAD FALSE FDC-PRESENT ! FM7-POWER
 TYPE-LOAD ['] TB-WRITE IO-WRITE-XT !
 4000 0 DO MACHINE-FRAME TYPE-FEED
  TB-FINISHED @ TYPE-INPUT-REQUESTED @ AND SUB-BUSY @ AND
  TYPE-POSITION @ TYPE-LENGTH @ = AND I 1000 > AND
  IF UNLOOP EXIT THEN LOOP TRUE ABORT" tape test SAVE did not finish" ;
: TB-WRITE-FILE { path length | fid -- }
 path length W/O BIN CREATE-FILE THROW TO fid
 TB-BUFFER TB-SIZE @ fid WRITE-FILE THROW fid CLOSE-FILE THROW
 ;
: TB-SAVE ( -- )
 S" build/tb-rom-generated.t77" TB-WRITE-FILE
 S" build/tb-rom-generated.zip" ZIP-CREATE THROW TB-ZIP !
 TB-BUFFER TB-SIZE @ S" private/自作 BASIC.t77" TB-ZIP @ ZIP-ADD THROW
 TB-ZIP @ ZIP-CLOSE THROW ;
: TB-WAIT ( -- )
 4000 0 DO MACHINE-FRAME TYPE-FEED
  S" 80235 " CONSOLE-HAS? IF UNLOOP EXIT THEN
 LOOP TRUE ABORT" tape test RUN did not finish" ;
: TB-START ( -- )
 TYPE-CLOSE FM7-POWER S" tests/data/tape-load.txt" TYPE-LOAD ;
S" tests/data/tape-save.txt" TB-CAPTURE TB-SAVE TYPE-CLOSE
T{ TB-SIZE @ 16 > TB-MOTOR @ -> TRUE FALSE }T
TB-START S" build/tb-rom-generated.t77" -1 TAPE-OPEN TB-WAIT
T{ S" Found: T77CHK" CONSOLE-HAS? S" 80235 " CONSOLE-HAS? -> TRUE TRUE }T
T{ S" I/O Error" CONSOLE-HAS? S" Syntax Error" CONSOLE-HAS? -> FALSE FALSE }T
TAPE-CLOSE TB-START S" build/tb-rom-generated.zip" -1 TAPE-OPEN TB-WAIT
T{ S" Found: T77CHK" CONSOLE-HAS? S" 80235 " CONSOLE-HAS? -> TRUE TRUE }T
TAPE-CLOSE TB-START
: TB-SEARCH ( -- ) 600 0 DO MACHINE-FRAME TYPE-FEED LOOP ;
TB-SEARCH
T{ TAPE-MOTOR @ TAPE-INSERTED? S" Searching" CONSOLE-HAS? -> TRUE FALSE TRUE }T
S" build/tb-rom-generated.t77" -1 TAPE-TK-INSERT TB-WAIT
T{ S" 80235 " CONSOLE-HAS? -> TRUE }T
TYPE-CLOSE TAPE-CLOSE
\ Machine-code tape: LDA #$5A; STA $6000; RTS, saved by BASIC's own SAVEM.
S" tests/data/tape-save-machine.txt" TB-CAPTURE
S" build/tb-rom-machine.t77" TB-WRITE-FILE TYPE-CLOSE FM7-POWER
T{ $6000 READ -> 0 }T
S" build/tb-rom-machine.t77" -1 TAPE-OPEN
S" tests/data/tape-load-machine.txt" TYPE-LOAD
: TB-WAIT-MACHINE ( -- )
 4000 0 DO MACHINE-FRAME TYPE-FEED
  $6000 READ $5A = IF UNLOOP EXIT THEN
 LOOP TRUE ABORT" tape test LOADM did not run" ;
TB-WAIT-MACHINE
T{ $6000 READ S" Found: T77BIN" CONSOLE-HAS? -> $5A TRUE }T
TYPE-CLOSE TAPE-CLOSE
[ELSE] .( skip tape BASIC: local ROMs unavailable) CR [THEN]
CHECK-DONE
