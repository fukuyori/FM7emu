\ Artificial equal-slot track tests, with no private ROM/game data. MIT.
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
CREATE FR-FIX 1504 ALLOT
CREATE FR-IDS 3 C, 1 C, 2 C,
: FR16! >R DUP $FF AND R@ C! 8 RSHIFT R> 1+ C! ;
: FR32! >R DUP $FFFF AND R@ FR16! 16 RSHIFT R> 2 + FR16! ;
: FR-FIXTURE ( -- )
 FR-FIX 1504 ERASE 1504 FR-FIX 28 + FR32! 688 FR-FIX 32 + FR32!
 3 0 DO FR-FIX 688 + I 272 * + { sector }
 FR-IDS I + C@ sector 2 + C! 1 sector 3 + C!
 3 sector 4 + FR16! 256 sector 14 + FR16!
 sector 16 + 256 I 65 + FILL LOOP
 S" build/fdc-rotation-fixture.d77" W/O BIN CREATE-FILE THROW >R
 FR-FIX 1504 R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
FR-FIXTURE
S" build/fdc-rotation-fixture.d77" 0 0 DISK-OPEN
: FR-READY ( -- ) FDC-RESET FDC-MEDIA-RESET $80 $FD1D FDC-WRITE ;
: FR-COMMAND { phase command -- } FR-READY phase FDC-TO command $FD18 FDC-WRITE ;
: FR-ID { | c h r n -- c h r n }
 FDC-NEXT @ FDC-TO $FD1B FDC-READ TO c
 FDC-NEXT @ FDC-TO $FD1B FDC-READ TO h
 FDC-NEXT @ FDC-TO $FD1B FDC-READ TO r
 FDC-NEXT @ FDC-TO $FD1B FDC-READ TO n
 2 0 DO FDC-NEXT @ FDC-TO $FD1B FDC-READ DROP LOOP
 FDC-NEXT @ FDC-TO c h r n ;
1 $C0 FR-COMMAND T{ FDC-NEXT @ -> 133333 }T
T{ FR-ID FDC-ERROR @ FDC-INTRQ @ -> 0 0 1 1 0 TRUE }T
$C0 $FD18 FDC-WRITE T{ FDC-NEXT @ -> 266666 }T
T{ FR-ID -> 0 0 2 1 }T
$C0 $FD18 FDC-WRITE T{ FDC-NEXT @ -> 400000 }T
T{ FR-ID -> 0 0 3 1 }T
150000 $C0 FR-COMMAND T{ FDC-NEXT @ -> 266666 }T
T{ FR-ID -> 0 0 2 1 }T
399999 $C0 FR-COMMAND T{ FDC-NEXT @ -> 400000 }T
T{ FR-ID -> 0 0 3 1 }T
\ An ID exactly at search start has already begun and is not re-read instantly.
133333 $C0 FR-COMMAND T{ FDC-NEXT @ -> 266666 }T
T{ FR-ID -> 0 0 2 1 }T
350000 $C4 FR-COMMAND T{ FDC-NEXT @ -> 533333 }T
T{ FR-ID -> 0 0 1 1 }T
\ E wait must elapse before choosing the matching physical ID.
FR-READY 250000 FDC-TO 2 $FD1A FDC-WRITE $84 $FD18 FDC-WRITE
T{ FDC-NEXT @ -> 666666 }T
FDC-NEXT @ FDC-TO T{ $FD1B FDC-READ -> 67 }T
\ A shortened synthetic revolution makes a repeated E delay observable.
\ Multi-sector applies the head-settle wait once for the command, not per ID.
FR-READY 60000 FDC-REV-CYCLES ! 1 $FD1A FDC-WRITE $94 $FD18 FDC-WRITE
T{ FDC-NEXT @ -> 80000 }T
: FR-READ-SECTOR ( -- )
 256 0 DO FDC-NEXT @ FDC-TO $FD1B FDC-READ DROP LOOP
 FDC-NEXT @ FDC-TO ;
FR-READ-SECTOR
T{ FDC-NEXT @ FDC-SECTOR @ -> 100000 2 }T
FDC-NEXT @ FDC-TO T{ $FD1B FDC-READ -> 67 }T
ALSO FM7-D88
: FR-HEADER ( index -- header ) 0 0 DISK-CONTEXT D88-SECTOR-AT ;
\ Duplicate CHRN at slots 0 and 1, distinguished by their data bytes.
1 0 FR-HEADER 2 + C!
PREVIOUS
FR-READY 1 FDC-TO 1 $FD1A FDC-WRITE $80 $FD18 FDC-WRITE
T{ FDC-NEXT @ -> 133333 }T
FDC-NEXT @ FDC-TO T{ $FD1B FDC-READ -> 66 }T
TRUE 0 DISK-WRITE-ENABLE
FR-READY 1 FDC-TO 1 $FD1A FDC-WRITE $A0 $FD18 FDC-WRITE
T{ FDC-NEXT @ -> 133333 }T
FDC-NEXT @ FDC-TO $77 $FD1B FDC-WRITE
ALSO FM7-D88
T{ 0 FR-HEADER 16 + C@ 1 FR-HEADER 16 + C@ -> 65 $77 }T
\ Wrong density and absent ID marks cannot win the next-ID search.
$40 1 FR-HEADER 6 + C!
PREVIOUS
1 $C0 FR-COMMAND T{ FDC-NEXT @ -> 266666 }T
T{ FR-ID -> 0 0 2 1 }T
ALSO FM7-D88
0 1 FR-HEADER 6 + C! $E0 1 FR-HEADER 8 + C!
PREVIOUS
1 $C0 FR-COMMAND T{ FDC-NEXT @ -> 266666 }T
T{ FR-ID -> 0 0 2 1 }T
\ No eligible IDs still produce RNF after the bounded search interval.
ALSO FM7-D88
$E0 0 FR-HEADER 8 + C! $E0 2 FR-HEADER 8 + C!
PREVIOUS
1 $C0 FR-COMMAND FDC-NEXT @ FDC-TO
T{ FDC-ERROR @ FDC-BUSY @ FDC-INTRQ @ -> $10 FALSE TRUE }T
0 DISK-DISCARD
T{ DEPTH -> 0 }T
CHECK-DONE
