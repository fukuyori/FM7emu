\ ROM sizes, CRC rejection and the locally available boot set. FM7emu (MIT).
INCLUDE tests/check.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
[UNDEFINED] BASIC-ROM [IF] INCLUDE src/rom.fs [THEN]
: LOAD-LOCAL-ROM ( -- ) S" roms/fm7" ROM-LOAD ;
: LOCAL-ROM? ( -- flag )
 S" roms/fm7" ROM-PATH! S" fbasic300.rom" ROM-EXISTS?
 S" boot_bas.rom" ROM-EXISTS? AND S" subsys_c.rom" ROM-EXISTS? AND ;
LOCAL-ROM? [IF]
T{ LOAD-LOCAL-ROM 0 BASIC-ROM $7C00 CRC32 -> $87C98494 }T
T{ 0 BOOT-ROM $200 CRC32 -> $C70F0C74 }T
T{ 0 SUB-ROM $2800 CRC32 -> $24CEC93F }T
[ELSE] .( skip local ROMs) CR [THEN]
CREATE TEST-ROM-BYTES 8 ALLOT TEST-ROM-BYTES 8 ERASE
: WRITE-TEST-ROM { length | fid -- }
 S" tests/rom-fixture.tmp" W/O BIN CREATE-FILE THROW TO fid
 TEST-ROM-BYTES length fid WRITE-FILE fid CLOSE-FILE SWAP THROW THROW ;
: BAD-ROM-LENGTH ( -- ) S" rom-fixture.tmp" BASIC-ROM 4 0 0 ROM-IMAGE ;
: BAD-ROM-CRC ( -- ) S" rom-fixture.tmp" BASIC-ROM 8 0 0 ROM-IMAGE ;
: CHECK-ROM-FIXTURE ( -- )
 S" tests" ROM-PATH! 8 WRITE-TEST-ROM
 T{ ['] BAD-ROM-LENGTH CATCH -> ROM-SIZE-ERROR }T
 T{ ['] BAD-ROM-CRC CATCH -> ROM-CRC-ERROR }T ;
\ Cleanup runs even when fixture creation or a check throws.
' CHECK-ROM-FIXTURE CATCH
S" tests/rom-fixture.tmp" DELETE-FILE DROP THROW
T{ 0 S" 123456789" CRC32 -> $CBF43926 }T
T{ S" x" DROP 2049 ['] ROM-PATH! CATCH >R 2DROP R> -> ROM-PATH-ERROR }T
CHECK-DONE
