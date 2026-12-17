\ Hidden Tk/controller acceptance. No native pointer or keyboard automation. MIT.
INCLUDE prototypes/disk-settings.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
ALSO FM7-D88
CREATE TK-FIXTURE 1920 ALLOT CREATE TK-VERIFY 1920 ALLOT
: TK-LE16! ( n addr -- ) >R DUP $FF AND R@ C! 8 RSHIFT R> 1+ C! ;
: TK-LE32! ( n addr -- ) >R DUP $FFFF AND R@ TK-LE16! 16 RSHIFT R> 2 + TK-LE16! ;
: TK-FIXTURE! ( -- )
 TK-FIXTURE 1920 ERASE
 2 0 DO
  TK-FIXTURE I 960 * + { image }
  960 image 28 + TK-LE32! 688 image 32 + TK-LE32!
  $10 image 26 + C! 1 image 690 + C! 1 image 691 + C!
  1 image 692 + TK-LE16! 256 image 702 + TK-LE16!
  image 704 + 256 $41 I + FILL
 LOOP
 S" SYSTEM" TK-FIXTURE SWAP MOVE S" USER" TK-FIXTURE 960 + SWAP MOVE ;
: TK-WRITE-FIXTURE ( -- )
 S" build/tk proto ' [x] 日本語.d77" W/O BIN CREATE-FILE THROW >R
 TK-FIXTURE 1920 R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
: TK-VERIFY-SOURCE ( -- flag )
 S" build/tk proto ' [x] 日本語.d77" R/O BIN OPEN-FILE THROW >R
 TK-VERIFY 1920 R@ READ-FILE THROW R> CLOSE-FILE THROW
 1920 = TK-VERIFY 1920 TK-FIXTURE 1920 COMPARE 0= AND ;
: TK-INSERT-REQUEST ( -- )
 PROTO-BEGIN S" ::fm7ui::request insert 0 [binary encode hex [encoding convertto utf-8 " PROTO-APPEND
 S" build/tk proto ' [x] 日本語.d77" PROTO-TEXT S" ]]" PROTO-APPEND PROTO-SEND ;
: TK-BAD-INPUT ( -- ) S" write 9 1" PROTO-HANDLE ;
: TK-BAD-HEX ( -- ) S" insert 0 zz" PROTO-HANDLE ;
: TK-TRY-INIT ( -- flag )
 ['] PROTO-INIT CATCH ?DUP IF
  DUP -265 = IF DROP ." skip Tk prototype: Tk runtime/display unavailable" CR FALSE ELSE THROW THEN
 ELSE TRUE THEN ;
TK-TRY-INIT [IF]
 T{ S" source -encoding utf-8 tests/data/tk-settings-view-check.tcl" TCL-EVAL
  S" view-checks 25" COMPARE -> 0 }T
 PROTO-REFRESH-ALL
 TK-FIXTURE! TK-WRITE-FIXTURE
 TK-INSERT-REQUEST PROTO-POLL
 T{ 0 DISK-INSERTED? 0 PROTO-ALLOWED? 0 DISK-WRITABLE? -> TRUE FALSE FALSE }T
 T{ S" dict get $::fm7ui::state(0) path" TCL-EVAL
  S" build/tk proto ' [x] 日本語.d77" COMPARE -> 0 }T
 S" set ::fm7ui::checked(0) 1; ::fm7ui::request_write 0" TCL
 T{ S" dict get $::fm7ui::state(0) writable" TCL-EVAL S" 0" COMPARE -> 0 }T
 PROTO-POLL
 T{ 0 PROTO-ALLOWED? 0 DISK-WRITABLE? 0 DISK-DIRTY? -> TRUE FALSE FALSE }T
 T{ 0 DISK-CONTEXT D88-PROTECT@ -> $10 }T
 T{ S" dict get $::fm7ui::state(0) writable" TCL-EVAL S" 1" COMPARE -> 0 }T
 S" image 0 1" PROTO-HANDLE
 T{ 0 CELLS PROTO-IMAGE + @ 0 PROTO-ALLOWED? -> 1 FALSE }T
 T{ S" .fm7disk.drives.d0.images.choice current" TCL-EVAL S" 1" COMPARE -> 0 }T
 S" write 0 1" PROTO-HANDLE S" reset" PROTO-HANDLE
 T{ 0 PROTO-ALLOWED? 0 DISK-INSERTED? -> FALSE TRUE }T
 T{ ['] TK-BAD-INPUT CATCH -> PROTO-INPUT-ERROR }T
 T{ ['] TK-BAD-HEX CATCH -> PROTO-INPUT-ERROR }T
 S" insert 0 6e6f2d737563682e643737" PROTO-ACCEPT
 T{ 0 DISK-INSERTED? -> TRUE }T
 T{ S" string length $::fm7ui::errors(0)" TCL-EVAL S" 0" COMPARE 0= -> FALSE }T
 S" write 0 1" PROTO-HANDLE S" close" PROTO-HANDLE
 T{ PROTO-DONE @ 0 PROTO-ALLOWED? -> TRUE TRUE }T
 T{ S" winfo viewable .fm7disk" TCL-EVAL S" 0" COMPARE -> 0 }T
 S" eject 0" PROTO-HANDLE
 T{ 0 DISK-INSERTED? 0 PROTO-ALLOWED? -> FALSE FALSE }T
 T{ TK-VERIFY-SOURCE -> TRUE }T
 PROTO-CLEANUP
 S" build/tk proto ' [x] 日本語.d77" DELETE-FILE THROW
[THEN]
CHECK-DONE
