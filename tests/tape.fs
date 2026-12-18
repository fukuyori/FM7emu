\ T77 read-only ownership and signal timing; artificial media only. MIT.
INCLUDE tests/check.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
CREATE TT-DATA 22 ALLOT
: TT-WRITE { pointer count name size | handle -- }
 name size W/O BIN CREATE-FILE THROW TO handle
 pointer count handle WRITE-FILE handle CLOSE-FILE SWAP THROW THROW ;
: TT-FILES { | archive -- }
 TT-DATA 22 ERASE S" XM7 TAPE IMAGE 0" TT-DATA SWAP MOVE
 $80 TT-DATA 16 + C! 2 TT-DATA 17 + C!
 3 TT-DATA 19 + C! $80 TT-DATA 20 + C! 1 TT-DATA 21 + C!
 TT-DATA 22 S" build/tape-test.t77" TT-WRITE
 TT-DATA 21 S" build/tape-odd.t77" TT-WRITE
 TT-DATA 10 S" build/tape-short.t77" TT-WRITE
 S" invalid T77 header!" S" build/tape-invalid.t77" TT-WRITE
 S" build/tape-single.zip" ZIP-CREATE THROW TO archive
 S" ignored" S" readme.txt" archive ZIP-ADD THROW
 TT-DATA 22 S" directory/日本語 [x].T77" archive ZIP-ADD THROW
 archive ZIP-CLOSE THROW
 S" build/tape-many.zip" ZIP-CREATE THROW TO archive
 TT-DATA 22 S" first.t77" archive ZIP-ADD THROW
 TT-DATA 22 S" second.T77" archive ZIP-ADD THROW
 archive ZIP-CLOSE THROW
 S" build/tape-empty.zip" ZIP-CREATE THROW TO archive
 S" ignored" S" note.txt" archive ZIP-ADD THROW archive ZIP-CLOSE THROW ;
: TT-OPEN ( -- ) S" build/tape-test.t77" -1 TAPE-OPEN ;
: TT-ODD ( -- ) S" build/tape-odd.t77" -1 TAPE-OPEN ;
: TT-SHORT ( -- ) S" build/tape-short.t77" -1 TAPE-OPEN ;
: TT-INVALID ( -- ) S" build/tape-invalid.t77" -1 TAPE-OPEN ;
: TT-MULTI ( -- ) S" build/tape-many.zip" -1 TAPE-OPEN ;
: TT-EMPTY ( -- ) S" build/tape-empty.zip" -1 TAPE-OPEN ;
: TT-MEMBER ( -- ) S" build/tape-many.zip" 2 TAPE-OPEN ;
: TT-CRC ( -- ) S" build/tape-crc.zip" -1 TAPE-OPEN ;
: TT-LARGE ( -- ) S" build/tape-large.zip" -1 TAPE-OPEN ;
: TT-LE32! ( n p -- ) >R DUP 255 AND R@ C! DUP 8 RSHIFT 255 AND R@ 1+ C!
 DUP 16 RSHIFT 255 AND R@ 2 + C! 24 RSHIFT R> 3 + C! ;
: TT-LE32@ ( p -- n ) DUP C@ OVER 1+ C@ 8 LSHIFT OR
 OVER 2 + C@ 16 LSHIFT OR SWAP 3 + C@ 24 LSHIFT OR ;
: TT-BROKEN-ZIPS { | fileid amount storage -- }
 S" build/tape-single.zip" R/O BIN OPEN-FILE THROW TO fileid
 fileid FILE-SIZE THROW DROP TO amount amount ALLOCATE THROW TO storage
 storage amount fileid READ-FILE THROW amount <> ABORT" short fixture read"
 fileid CLOSE-FILE THROW
 amount 30 - 0 DO
  storage I + TT-LE32@ $04034B50 = IF storage I + 14 + DUP C@ 1 XOR SWAP C! THEN
  storage I + TT-LE32@ $02014B50 = IF storage I + 16 + DUP C@ 1 XOR SWAP C! THEN
 LOOP
 storage amount S" build/tape-crc.zip" TT-WRITE
 amount 30 - 0 DO
  storage I + TT-LE32@ $04034B50 = IF 33554433 storage I + 22 + TT-LE32! THEN
  storage I + TT-LE32@ $02014B50 = IF 33554433 storage I + 24 + TT-LE32! THEN
 LOOP
 storage amount S" build/tape-large.zip" TT-WRITE storage FREE THROW ;
: TT-START ( -- ) 0 CYCLES ! TAPE-RESET TAPE-REWIND 2 TAPE-CONTROL! ;
: TT-CHECKS ( -- )
 TT-FILES TT-BROKEN-ZIPS TAPE-CLOSE
 T{ TAPE-INSERTED? TAPE-INPUT -> FALSE 255 }T
 TT-OPEN TT-START
 T{ TAPE-INSERTED? TAPE-INPUT -> TRUE 255 }T
 35 TAPE-TO T{ TAPE-INPUT -> 255 }T
 36 TAPE-TO T{ TAPE-INPUT -> 127 }T
 89 TAPE-TO T{ TAPE-INPUT -> 127 }T
 90 TAPE-TO T{ TAPE-INPUT -> 255 }T
 108 TAPE-TO T{ TAPE-INPUT TAPE-POSITION @ -> 255 22 }T
 TT-START 40 TAPE-TO 0 TAPE-CONTROL!
 T{ TAPE-INPUT -> 255 }T
 1040 TAPE-TO 2 TAPE-CONTROL! 1089 TAPE-TO
 T{ TAPE-INPUT -> 127 }T
 1090 TAPE-TO T{ TAPE-INPUT -> 255 }T
 TT-START 40 TAPE-TO
 T{ ['] TT-ODD CATCH 0<> -> TRUE }T
 T{ TAPE-INSERTED? TAPE-INPUT TAPE-POSITION @ -> TRUE 127 18 }T
 T{ ['] TT-SHORT CATCH 0<> -> TRUE }T
 T{ ['] TT-INVALID CATCH 0<> -> TRUE }T
 T{ ['] TT-MULTI CATCH -> -4673 }T
 T{ ['] TT-EMPTY CATCH 0<> -> TRUE }T
 T{ ['] TT-MEMBER CATCH -> -4672 }T
 T{ ['] TT-CRC CATCH 0<> -> TRUE }T
 T{ ['] TT-LARGE CATCH 0<> -> TRUE }T
 T{ TAPE-INPUT TAPE-POSITION @ -> 127 18 }T
 TAPE-RESET T{ TAPE-MOTOR @ TAPE-POSITION @ TAPE-INSERTED? -> FALSE 18 TRUE }T
 TAPE-REWIND T{ TAPE-POSITION @ -> 16 }T
 S" build/tape-single.zip" -1 TAPE-OPEN
 T{ TAPE-MEMBER@ -> 0 }T
 T{ TAPE-MEMBER-NAME S" directory/日本語 [x].T77" COMPARE -> 0 }T
 S" build/tape-many.zip" 1 TAPE-OPEN
 T{ TAPE-MEMBER@ -> 1 }T
 T{ TAPE-MEMBER-NAME S" second.T77" COMPARE -> 0 }T
 T{ S" build/tape-many.zip" TAPE-ARCHIVE-OPEN -> 2 }T
 T{ 0 TAPE-ARCHIVE-NAME S" first.t77" COMPARE -> 0 }T
 TAPE-ARCHIVE-CLOSE
 FM7-MEMORY-RESET TT-OPEN TT-START
 35 CYCLES ! T{ $FD02 READ -> 255 }T
 36 CYCLES ! T{ $FD02 READ -> 127 }T
 0 $FD00 WRITE
 2000 CYCLES ! T{ $FD02 READ -> 255 }T
 2 $FD00 WRITE
 T{ $FD02 READ -> 127 }T
 2054 CYCLES ! T{ $FD02 READ -> 255 }T
 TAPE-RESET TAPE-REWIND
 \ A zero duration must not stall transport; the following full-width BE
 \ interval must keep all fifteen duration bits (0x0102 units).
 0 TAPE-BUFFER @ 16 + C! 0 TAPE-BUFFER @ 17 + C!
 $81 TAPE-BUFFER @ 18 + C! 2 TAPE-BUFFER @ 19 + C!
 0 CYCLES ! TAPE-RESET TAPE-REWIND 2 TAPE-CONTROL!
 T{ TAPE-POSITION @ TAPE-INPUT -> 18 255 }T
 4643 TAPE-TO T{ TAPE-POSITION @ -> 18 }T
 4644 TAPE-TO T{ TAPE-POSITION @ -> 20 }T
 TAPE-CLOSE T{ TAPE-INSERTED? TAPE-INPUT TAPE-MOTOR @ -> FALSE 255 TRUE }T
 \ Media changes preserve the guest relay, including insertion while CLOAD waits.
 9000 CYCLES ! TT-OPEN
 T{ TAPE-MOTOR @ TAPE-POSITION @ TAPE-LAST-CYCLE @ -> TRUE 16 9000 }T
 9036 TAPE-TO T{ TAPE-INPUT -> 127 }T
 T{ ['] TT-INVALID CATCH 0<> -> TRUE }T
 T{ TAPE-MOTOR @ TAPE-POSITION @ TAPE-INPUT -> TRUE 18 127 }T
 10000 CYCLES ! TAPE-REWIND
 T{ TAPE-MOTOR @ TAPE-POSITION @ TAPE-LAST-CYCLE @ -> TRUE 16 10000 }T
 10036 TAPE-TO T{ TAPE-INPUT -> 127 }T
 TAPE-RESET
 T{ TAPE-MOTOR @ TAPE-POSITION @ TAPE-LAST-CYCLE @ -> FALSE 18 0 }T
 TAPE-CLOSE TAPE-CLOSE
 T{ TAPE-MOTOR @ TAPE-INSERTED? -> FALSE FALSE }T
 \ RESET consumes main elapsed cycles even without an intervening I/O read.
 TT-OPEN TT-START 40 CYCLES ! TAPE-RESET
 T{ TAPE-POSITION @ TAPE-REMAINING @ TAPE-MOTOR @ TAPE-LAST-CYCLE @ -> 18 50 FALSE 0 }T
 \ Power can be requested while sub CPU is active; use the saved MAIN clock.
 TT-START 40 CYCLES ! SUB-CPU CPU-SWITCH 1000 CYCLES ! FM7-POWER
 T{ TAPE-POSITION @ TAPE-REMAINING @ TAPE-MOTOR @ TAPE-LAST-CYCLE @ CYCLES @
 -> 18 50 FALSE 0 0 }T
 TAPE-CLOSE ;
TT-CHECKS
CHECK-DONE
