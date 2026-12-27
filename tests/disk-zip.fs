\ ZIP ownership, member selection and separate persistence. Artificial media only. MIT.
INCLUDE tests/check.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
ALSO FM7-D88
CREATE ZF 1920 ALLOT
: Z16! ( n p -- ) >R DUP 255 AND R@ C! 8 RSHIFT R> 1+ C! ;
: Z32! ( n p -- ) >R DUP 65535 AND R@ Z16! 16 RSHIFT R> 2 + Z16! ;
: Z-FIXTURE ( -- )
 ZF 1920 ERASE
 2 0 DO ZF I 960 * + { part }
  960 part 28 + Z32! 688 part 32 + Z32!
  16 part 26 + C! 1 part 690 + C! 1 part 692 + Z16!
  256 part 702 + Z16! part 704 + 256 65 I + FILL
 LOOP ;
: Z-WRITE { p n file-name name-length | handle -- }
 file-name name-length W/O BIN CREATE-FILE THROW TO handle
 p n handle WRITE-FILE handle CLOSE-FILE SWAP THROW THROW ;
: Z-FILES { | handle -- }
 Z-FIXTURE
 S" build/zip-2dd.zip" ZIP-CREATE THROW TO handle
 $10 ZF 27 + C!
 ZF 960 S" readonly.d77" handle ZIP-ADD THROW
 handle ZIP-CLOSE THROW
 0 ZF 27 + C!
 S" build/zip-single.ZIP" ZIP-CREATE THROW TO handle
 S" ignore" S" note.txt" handle ZIP-ADD THROW
 ZF 1920 S" directory/日本語 [x].D88" handle ZIP-ADD THROW
 handle ZIP-CLOSE THROW
 S" build/zip-multiple.zip" ZIP-CREATE THROW TO handle
 S" ignore" S" note.txt" handle ZIP-ADD THROW
 ZF 960 S" first.d77" handle ZIP-ADD THROW
 ZF 960 + 960 S" second.D88" handle ZIP-ADD THROW
 handle ZIP-CLOSE THROW
 S" build/zip-empty.zip" ZIP-CREATE THROW TO handle
 S" text only" S" note.txt" handle ZIP-ADD THROW
 handle ZIP-CLOSE THROW
 S" not a zip" S" build/zip-invalid.zip" Z-WRITE ;
: Z-OVERSIZE { | handle amount storage -- }
 S" build/zip-single.ZIP" R/O BIN OPEN-FILE THROW TO handle
 handle FILE-SIZE THROW DROP TO amount amount ALLOCATE THROW TO storage
 storage amount handle READ-FILE THROW amount <> ABORT" short ZIP read"
 handle CLOSE-FILE THROW
 amount 30 - 0 DO
  storage I + D88-LE32@ $04034B50 = IF
   DISK-MAX-BYTES 1+ storage I + 22 + Z32! THEN
  storage I + D88-LE32@ $02014B50 = IF
   DISK-MAX-BYTES 1+ storage I + 24 + Z32! THEN
 LOOP
 storage amount S" build/zip-oversize.zip" Z-WRITE storage FREE THROW ;
: Z-CORRUPT-CRC { | handle amount storage -- }
 S" build/zip-single.ZIP" R/O BIN OPEN-FILE THROW TO handle
 handle FILE-SIZE THROW DROP TO amount amount ALLOCATE THROW TO storage
 storage amount handle READ-FILE THROW amount <> ABORT" short ZIP read"
 handle CLOSE-FILE THROW
 amount 30 - 0 DO
  storage I + D88-LE32@ $04034B50 = IF
   storage I + 14 + DUP C@ 1 XOR SWAP C! THEN
  storage I + D88-LE32@ $02014B50 = IF
   storage I + 16 + DUP C@ 1 XOR SWAP C! THEN
 LOOP
 storage amount S" build/zip-corrupt.zip" Z-WRITE storage FREE THROW ;
: Z-HASH { file-name name-length | handle bytes storage answer -- checksum }
 file-name name-length R/O BIN OPEN-FILE THROW TO handle
 handle FILE-SIZE THROW DROP TO bytes bytes ALLOCATE THROW TO storage
 storage bytes handle READ-FILE THROW bytes <> ABORT" short hash read"
 handle CLOSE-FILE THROW 0 storage bytes CRC32 TO answer storage FREE THROW answer ;
VARIABLE Z-ORIGINAL VARIABLE Z-GENERATION
: Z-OPEN ( -- ) S" build/zip-single.ZIP" 1 0 DISK-OPEN ;
: Z-MULTI-AUTO ( -- ) S" build/zip-multiple.zip" 0 0 DISK-OPEN ;
: Z-MEMBER ( -- ) S" build/zip-multiple.zip" 1 0 0 DISK-OPEN-MEMBER ;
: Z-BAD-MEMBER ( -- ) S" build/zip-multiple.zip" 2 0 0 DISK-OPEN-MEMBER ;
: Z-BAD-IMAGE ( -- ) S" build/zip-single.ZIP" 2 0 DISK-OPEN ;
: Z-EMPTY ( -- ) S" build/zip-empty.zip" 0 0 DISK-OPEN ;
: Z-INVALID ( -- ) S" build/zip-invalid.zip" 0 0 DISK-OPEN ;
: Z-BAD-CRC ( -- ) S" build/zip-corrupt.zip" 0 0 DISK-OPEN ;
: Z-TOO-LARGE ( -- ) S" build/zip-oversize.zip" 0 0 DISK-OPEN ;
: Z-WRITE-DIRECT ( -- ) TRUE 0 DISK-WRITE-ENABLE ;
: Z-DATA ( -- p ) 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + ;
: Z-SAVE-AS ( -- ) 0 S" build/zip-saved.d88" DISK-SAVE-AS ;
: Z-SAVE-EXISTING ( -- ) 0 S" build/zip-existing.d77" DISK-SAVE-AS ;
: Z-SAVE-SOURCE ( -- ) 0 S" build/zip-single.ZIP" DISK-SAVE-AS ;
: Z-SAVE-MISSING ( -- ) 0 S" build/zip-nonexistent-parent/file.d77" DISK-SAVE-AS ;
: Z-CLEAN ( -- )
 0 DISK-DISCARD 1 DISK-DISCARD
 S" build/zip-2dd.zip" DELETE-FILE DROP
 S" build/zip-single.ZIP" DELETE-FILE DROP
 S" build/zip-multiple.zip" DELETE-FILE DROP
 S" build/zip-empty.zip" DELETE-FILE DROP
 S" build/zip-invalid.zip" DELETE-FILE DROP
 S" build/zip-corrupt.zip" DELETE-FILE DROP
 S" build/zip-oversize.zip" DELETE-FILE DROP
 S" build/zip-existing.d77" DELETE-FILE DROP
 S" build/zip-saved.d88" DELETE-FILE DROP ;
Z-CLEAN Z-FILES Z-OVERSIZE Z-CORRUPT-CRC
S" build/zip-2dd.zip" 0 0 DISK-OPEN
T{ 0 DISK-2DD? Z-DATA C@ -> TRUE 65 }T
T{ ' Z-SAVE-AS CATCH -> DISK-PROTECTED-ERROR }T
T{ 0 DISK-ZIP? 0 DISK-WRITABLE? 0 DISK-DIRTY? -> TRUE FALSE FALSE }T
T{ S" build/zip-saved.d88" FILE-STATUS NIP 0<> -> TRUE }T
0 DISK-DISCARD
T{ S" example.ZIP" DISK-ZIP-PATH? S" example.d77" DISK-ZIP-PATH? -> TRUE FALSE }T
T{ S" build/zip-multiple.zip" DISK-ARCHIVE-OPEN -> 2 }T
T{ 0 DISK-ARCHIVE-NAME S" first.d77" COMPARE -> 0 }T
T{ 1 DISK-ARCHIVE-NAME S" second.D88" COMPARE -> 0 }T
DISK-ARCHIVE-CLOSE
S" build/zip-single.ZIP" Z-HASH Z-ORIGINAL !
Z-OPEN
T{ 0 DISK-ZIP? 0 DISK-WRITABLE? 0 DISK-MEMBER@ -> TRUE FALSE 0 }T
T{ 0 DISK-MEMBER-NAME S" directory/日本語 [x].D88" COMPARE -> 0 }T
T{ 0 DISK-PATH@ S" build/zip-single.ZIP" COMPARE -> 0 }T
T{ Z-DATA C@ -> 66 }T
T{ 0 DISK-CONTEXT D88-PROTECT@ -> 16 }T
0 DISK-VERSION Z-GENERATION !
T{ ' Z-WRITE-DIRECT CATCH -> DISK-ZIP-SAVE-ERROR }T
T{ 0 DISK-WRITABLE? 0 DISK-DIRTY? -> FALSE FALSE }T
T{ ' Z-MULTI-AUTO CATCH -> DISK-ZIP-CHOICE-ERROR }T
T{ ' Z-BAD-MEMBER CATCH -> DISK-ZIP-MEMBER-ERROR }T
T{ ' Z-BAD-IMAGE CATCH 0<> -> TRUE }T
T{ ' Z-EMPTY CATCH 0<> -> TRUE }T
T{ ' Z-INVALID CATCH 0<> -> TRUE }T
T{ ' Z-BAD-CRC CATCH -> ZIP-E-DATA }T
T{ ' Z-TOO-LARGE CATCH -> DISK-SIZE-ERROR }T
T{ Z-DATA C@ 0 DISK-ZIP? 0 DISK-VERSION Z-GENERATION @ = -> 66 TRUE TRUE }T
ZF 960 S" build/zip-existing.d77" Z-WRITE
T{ ' Z-SAVE-EXISTING CATCH 0<> -> TRUE }T
T{ ' Z-SAVE-SOURCE CATCH 0<> -> TRUE }T
T{ ' Z-SAVE-MISSING CATCH 0<> -> TRUE }T
T{ 0 DISK-ZIP? 0 DISK-WRITABLE? 0 DISK-CONTEXT D88-PROTECT@ -> TRUE FALSE 16 }T
T{ S" build/zip-existing.d77" Z-HASH 0 ZF 960 CRC32 = -> TRUE }T
T{ S" build/zip-single.ZIP" Z-HASH Z-ORIGINAL @ = -> TRUE }T
Z-SAVE-AS
T{ 0 DISK-ZIP? 0 DISK-WRITABLE? 0 DISK-DIRTY? -> FALSE TRUE FALSE }T
T{ 0 DISK-PATH@ S" build/zip-saved.d88" COMPARE -> 0 }T
T{ 0 DISK-CONTEXT D88-PROTECT@ Z-DATA C@ -> 0 66 }T
T{ 0 DISK-MEMBER@ -> -1 }T
T{ S" build/zip-single.ZIP" Z-HASH Z-ORIGINAL @ = -> TRUE }T
88 Z-DATA C! 0 DISK-MARK-DIRTY 0 DISK-SAVE
0 DISK-DISCARD S" build/zip-saved.d88" 1 0 DISK-OPEN
T{ Z-DATA C@ 0 DISK-WRITABLE? 0 DISK-ZIP? -> 88 FALSE FALSE }T
0 DISK-DISCARD S" build/zip-saved.d88" 0 0 DISK-OPEN
T{ Z-DATA C@ 0 DISK-CONTEXT D88-PROTECT@ -> 65 16 }T
0 DISK-DISCARD Z-MEMBER
T{ Z-DATA C@ 0 DISK-MEMBER@ 0 DISK-ZIP? -> 66 1 TRUE }T
T{ 0 DISK-MEMBER-NAME S" second.D88" COMPARE -> 0 }T
T{ S" build/zip-single.ZIP" Z-HASH Z-ORIGINAL @ = -> TRUE }T
Z-CLEAN
CHECK-DONE
