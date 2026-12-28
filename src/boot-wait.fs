( Boot script waits, FM7emu, MIT. Loaded in the FM7 vocabulary. )
( WIDTH 40/80 by 20/25 stores the dimensions at D036/D037 on the original )
( subsystem and D040/D041 on 7032. Both index C000 by row * width + column. )
VARIABLE BOOT-SCREEN-DIMS
: BOOT-SCREEN-INIT ( -- )
 0 SUB-ROM $2800 CRC32 $C3C39870 = IF $D040 ELSE $D036 THEN BOOT-SCREEN-DIMS ! ;
: BOOT-HAS? { addr len | ram dims width rows -- flag }
 len 1 81 WITHIN 0= IF FALSE EXIT THEN
 SUB-CPU CPU-RAM CPU-FIELD @ TO ram
 ram BOOT-SCREEN-DIMS @ + TO dims
 dims C@ TO width dims 1+ C@ TO rows
 width 40 <> width 80 <> AND rows 20 <> rows 25 <> AND OR
 len width > OR IF FALSE EXIT THEN
 rows 0 DO
  ram $C000 + I width * + width addr len SEARCH NIP NIP IF TRUE UNLOOP EXIT THEN
 LOOP FALSE ;

VARIABLE BOOT-TAPE-ORIGIN
VARIABLE BOOT-TAPE-STOPPED
: BOOT-TAPE-START ( -- )
 TAPE-POSITION @ BOOT-TAPE-ORIGIN ! 0 BOOT-TAPE-STOPPED ! ;
( Poll once per guest frame. An already stopped tape cannot satisfy two waits. )
: BOOT-TAPE-DONE? ( -- flag )
 TAPE-INSERTED? 0= TAPE-MOTOR @ OR TAPE-POSITION @ BOOT-TAPE-ORIGIN @ <= OR IF
  0 BOOT-TAPE-STOPPED ! FALSE EXIT
 THEN
 1 BOOT-TAPE-STOPPED +!
 BOOT-TAPE-STOPPED @ 8 < IF FALSE EXIT THEN
 BOOT-TAPE-START TRUE ;
