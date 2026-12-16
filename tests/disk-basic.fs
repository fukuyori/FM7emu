\ Local FM-7 disk BASIC acceptance; private images are never distributed. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
: LOCAL-DISK? ( -- flag )
 S" disks/F-BASIC V3.0L10 System Disk (1982)(Fujitsu)(JP).d77" R/O BIN OPEN-FILE
 IF DROP FALSE ELSE CLOSE-FILE THROW TRUE THEN
 S" roms/fm7" ROM-PATH! S" fbasic300.rom" ROM-EXISTS? AND
 S" boot_bas.rom" ROM-EXISTS? AND S" subsys_c.rom" ROM-EXISTS? AND ;
LOCAL-DISK? [IF]
 S" roms/fm7" ROM-LOAD
 S" disks/F-BASIC V3.0L10 System Disk (1982)(Fujitsu)(JP).d77" PLAYER-DISK0 PLAYER-PATH!
 PLAYER-DISKS-OPEN FM7-POWER
 S" tests/data/disk-basic.txt" TYPE-LOAD
 : DISK-BASIC-RUN ( -- ) 1800 0 DO MACHINE-FRAME TYPE-FEED LOOP ;
 DISK-BASIC-RUN
 T{ TYPE-POSITION @ TYPE-LENGTH @ = -> TRUE }T
 T{ S" 5000 RUN" CONSOLE-HAS? -> TRUE }T
 T{ S" 38259 " CONSOLE-HAS? S" Ready" CONSOLE-HAS? -> TRUE TRUE }T
 T{ FDC-ERROR @ 0 DISK-DIRTY? -> 0 FALSE }T
 T{ S" Error" CONSOLE-HAS? -> FALSE }T
 TYPE-CLOSE PLAYER-DISKS-CLOSE
[ELSE] .( skip disk BASIC: local image unavailable) CR [THEN]
CHECK-DONE
