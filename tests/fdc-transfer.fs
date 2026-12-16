\ Self-authored sector fixture; no ROM/game data. FM7emu (MIT).
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
[UNDEFINED] XFER-START [IF] INCLUDE src/fdc-transfer.fs [THEN]
CREATE XF 1232 ALLOT
: XF16! ( u addr -- ) >R DUP $FF AND R@ C! 8 RSHIFT R> 1+ C! ;
: XF32! ( u addr -- ) >R DUP $FFFF AND R@ XF16! 16 RSHIFT R> 2 + XF16! ;
: FIXTURE! ( -- )
 XF 1232 ERASE 1232 XF 28 + XF32! 688 XF 32 + XF32!
 2 0 DO
  XF 688 + I 272 * + { sector }
  I 1+ sector 2 + C! 1 sector 3 + C! 2 sector 4 + XF16!
  256 sector 14 + XF16! sector 16 + 256 I $41 + FILL
 LOOP
 S" build/fdc-read-fixture.d77" W/O BIN CREATE-FILE THROW >R
 XF 1232 R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
FIXTURE!
S" build/fdc-read-fixture.d77" 0 0 DISK-OPEN
: FRESH-READ ( -- ) FDC-RESET FDC-MEDIA-RESET $80 $FD1D FDC-WRITE $80 $FD18 FDC-WRITE ;
FRESH-READ
T{ FDC-BUSY @ FDC-INTRQ @ -> TRUE FALSE }T
FDC-NEXT @ FDC-TO
T{ FDC-DRQ @ $FD1B FDC-READ FDC-DRQ @ -> TRUE $41 FALSE }T
: READ-REST ( -- ) 255 0 DO FDC-NEXT @ FDC-TO $FD1B FDC-READ DROP LOOP FDC-NEXT @ FDC-TO ;
READ-REST
T{ FDC-BUSY @ FDC-INTRQ @ FDC-ERROR @ -> FALSE TRUE 0 }T
\ Multiple-sector continues at the next sector and terminates when its ID is missing.
FDC-RESET $80 $FD1D FDC-WRITE $90 $FD18 FDC-WRITE
: READ-SECTOR-BYTES ( -- ) 256 0 DO FDC-NEXT @ FDC-TO $FD1B FDC-READ DROP LOOP ;
READ-SECTOR-BYTES FDC-NEXT @ FDC-TO FDC-NEXT @ FDC-TO
T{ $FD1B FDC-READ FDC-SECTOR @ -> $42 2 }T
READ-REST FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ FDC-SECTOR @ -> $10 3 }T
\ Data CRC status is reported only after delivering the bytes.
ALSO FM7-D88
0 0 0 DISK-CONTEXT D88-SECTOR-AT 8 + $B0 SWAP C!
PREVIOUS
FRESH-READ READ-SECTOR-BYTES FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ -> 8 }T
ALSO FM7-D88
0 0 0 DISK-CONTEXT D88-SECTOR-AT 8 + 0 SWAP C!
PREVIOUS
\ Lost DRQ is reported; reading too late does not replay the lost byte.
FRESH-READ FDC-NEXT @ FDC-TO FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ XFER-POS @ -> 4 1 }T
\ Missing ID and explicit side comparison return RNF after search time.
FDC-RESET $80 $FD1D FDC-WRITE 3 $FD1A FDC-WRITE $80 $FD18 FDC-WRITE
FDC-NEXT @ FDC-TO T{ FDC-ERROR @ FDC-INTRQ @ -> $10 TRUE }T
FDC-RESET $80 $FD1D FDC-WRITE $8A $FD18 FDC-WRITE
FDC-NEXT @ FDC-TO T{ FDC-ERROR @ -> $10 }T
\ Read address returns CHRN and reconstructed CRC; sector register receives C.
FDC-RESET $80 $FD1D FDC-WRITE $C0 $FD18 FDC-WRITE FDC-NEXT @ FDC-TO
T{ $FD1B FDC-READ FDC-SECTOR @ XFER-LENGTH @ -> 0 0 6 }T
\ An absent ID mark cannot supply READ ADDRESS, even when a D88 header exists.
ALSO FM7-D88
0 0 0 DISK-CONTEXT D88-SECTOR-AT 8 + $E0 SWAP C!
PREVIOUS
FDC-RESET $80 $FD1D FDC-WRITE $C0 $FD18 FDC-WRITE
FDC-NEXT @ FDC-TO
T{ XFER-ID 2 + C@ FDC-DRQ @ -> 2 TRUE }T
\ Replacing a mounted image also invalidates the outstanding transfer.
FRESH-READ FDC-NEXT @ FDC-TO
S" build/fdc-read-fixture.d77" 0 0 DISK-OPEN FDC-NEXT @ FDC-TO
T{ FDC-BUSY @ FDC-ERROR @ -> FALSE $10 }T
\ Unsupported write-track never mutates data or dirty state.
FDC-RESET $80 $FD1D FDC-WRITE $F0 $FD18 FDC-WRITE
$12 $FD1B FDC-WRITE FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ 0 DISK-DIRTY? -> $10 FALSE }T
ALSO FM7-D88
T{ 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C@ -> $41 }T
PREVIOUS
\ First write DRQ timeout aborts without changing any media.
: FRESH-WRITE ( -- ) FDC-RESET FDC-MEDIA-RESET $80 $FD1D FDC-WRITE $A0 $FD18 FDC-WRITE ;
FRESH-WRITE FDC-NEXT @ FDC-TO FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ FDC-BUSY @ 0 DISK-DIRTY? -> 4 FALSE FALSE }T
\ Busy command rejection and force interrupt prevent subsequent data writes.
FRESH-WRITE $80 $FD18 FDC-WRITE
T{ FDC-COMMAND @ -> $A0 }T
FDC-NEXT @ FDC-TO $D8 $FD18 FDC-WRITE $12 $FD1B FDC-WRITE
T{ 0 DISK-DIRTY? FDC-INTRQ @ -> FALSE TRUE }T
\ Write protection is checked before scheduling and again during active DRQ.
ALSO FM7-D88
$10 0 DISK-CONTEXT D88>PROTECT + !
PREVIOUS
FRESH-WRITE
T{ FDC-ERROR @ FDC-BUSY @ 0 DISK-DIRTY? -> $40 FALSE FALSE }T
ALSO FM7-D88
0 0 DISK-CONTEXT D88>PROTECT + !
PREVIOUS
\ Protection asserted after DRQ blocks data and dirty changes.
FRESH-WRITE FDC-NEXT @ FDC-TO
ALSO FM7-D88
$10 0 DISK-CONTEXT D88>PROTECT + !
PREVIOUS
$12 $FD1B FDC-WRITE
T{ FDC-ERROR @ 0 DISK-DIRTY? -> $40 FALSE }T
ALSO FM7-D88
0 0 DISK-CONTEXT D88>PROTECT + !
PREVIOUS
\ A complete sector write persists only in the mounted copy and clears old data CRC.
FRESH-WRITE
: WRITE-SECTOR-BYTES ( byte -- ) 256 0 DO FDC-NEXT @ FDC-TO DUP $FD1B FDC-WRITE LOOP DROP ;
$5A WRITE-SECTOR-BYTES FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ FDC-INTRQ @ 0 DISK-DIRTY? -> 0 TRUE TRUE }T
ALSO FM7-D88
T{ 0 0 0 DISK-CONTEXT D88-SECTOR-AT DUP 16 + C@ SWAP 271 + C@ -> $5A $5A }T
PREVIOUS
FRESH-READ FDC-NEXT @ FDC-TO
T{ $FD1B FDC-READ -> $5A }T
\ Deleted-address mark and missed later DRQ: write zero and report lost data.
FDC-RESET $80 $FD1D FDC-WRITE $A1 $FD18 FDC-WRITE
FDC-NEXT @ FDC-TO $11 $FD1B FDC-WRITE
FDC-NEXT @ FDC-TO FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ XFER-POS @ -> 4 2 }T
ALSO FM7-D88
T{ 0 0 0 DISK-CONTEXT D88-SECTOR-AT DUP 17 + C@ SWAP 7 + C@ -> 0 $10 }T
PREVIOUS
\ Multiple-sector writing advances R and ends on a missing ID.
FDC-RESET $80 $FD1D FDC-WRITE $B0 $FD18 FDC-WRITE
$22 WRITE-SECTOR-BYTES FDC-NEXT @ FDC-TO
$33 WRITE-SECTOR-BYTES FDC-NEXT @ FDC-TO FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ FDC-SECTOR @ -> $10 3 }T
ALSO FM7-D88
T{ 1 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C@ -> $33 }T
PREVIOUS
\ Media removal during write DRQ never dereferences the freed image.
FRESH-WRITE FDC-NEXT @ FDC-TO 0 DISK-DISCARD $45 $FD1B FDC-WRITE
T{ FDC-BUSY @ FDC-ERROR @ -> FALSE $10 }T
\ Reloading the original proves the earlier writes did not reach its file.
S" build/fdc-read-fixture.d77" 0 0 DISK-OPEN
ALSO FM7-D88
T{ 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C@ 0 DISK-DIRTY? -> $41 FALSE }T
PREVIOUS
FRESH-WRITE FDC-NEXT @ FDC-TO FDC-RESET FDC-MEDIA-RESET
$99 $FD1B FDC-WRITE
T{ 0 DISK-DIRTY? FDC-BUSY @ -> FALSE FALSE }T
0 DISK-DISCARD
\ Media removal during read DRQ never dereferences the freed image.
S" build/fdc-read-fixture.d77" 0 0 DISK-OPEN
FRESH-READ FDC-NEXT @ FDC-TO 0 DISK-DISCARD FDC-NEXT @ FDC-TO
T{ FDC-BUSY @ FDC-ERROR @ -> FALSE $10 }T
S" build/fdc-read-fixture.d77" DELETE-FILE THROW
CHECK-DONE
