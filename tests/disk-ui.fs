\ Product Tcl/ttk controller: real permission, persistence, reset and rescue. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
ALSO FM7-D88
CREATE UI-FIXTURE 1920 ALLOT
: UI-LE16! ( n addr -- ) >R DUP $FF AND R@ C! 8 RSHIFT R> 1+ C! ;
: UI-LE32! ( n addr -- ) >R DUP $FFFF AND R@ UI-LE16! 16 RSHIFT R> 2 + UI-LE16! ;
: UI-FIXTURE! ( -- )
 UI-FIXTURE 1920 ERASE
 2 0 DO UI-FIXTURE I 960 * + { image }
  960 image 28 + UI-LE32! 688 image 32 + UI-LE32!
  $10 image 26 + C! 1 image 690 + C! 1 image 691 + C!
  1 image 692 + UI-LE16! 256 image 702 + UI-LE16!
  image 704 + 256 $41 I + FILL
 LOOP
 S" SYSTEM" UI-FIXTURE SWAP MOVE S" USER" UI-FIXTURE 960 + SWAP MOVE
 $10 UI-FIXTURE 960 + 27 + C!
 S" build/ui ' [x] 日本語.d77" W/O BIN CREATE-FILE THROW >R
 UI-FIXTURE 1920 R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
: UI-REQUEST-INSERT ( -- )
 DISK-TK-BEGIN S" ::fm7ui::request insert 0 [binary encode hex [encoding convertto utf-8 " DISK-TK-APPEND
 S" build/ui ' [x] 日本語.d77" DISK-TK-TEXT S" ]]" DISK-TK-APPEND DISK-TK-SEND ;
: UI-BAD-INPUT ( -- ) S" write 9 1" DISK-TK-HANDLE ;
: UI-BAD-HEX ( -- ) S" insert 0 zz" DISK-TK-HANDLE ;
: UI-BAD-TRAIL ( -- ) S" eject 0 extra" DISK-TK-HANDLE ;
: UI-TRY-INIT ( -- flag )
 ['] DISK-TK-INIT CATCH ?DUP IF
  DUP -265 = IF DROP ." skip Tk controller: Tk runtime/display unavailable" CR FALSE ELSE THROW THEN
 ELSE TRUE THEN ;
UI-TRY-INIT [IF]
 T{ S" source -encoding utf-8 tests/data/tk-production-view-check.tcl" TCL-EVAL
  S" view-checks 39" COMPARE -> 0 }T
 DISK-TK-INIT UI-FIXTURE! UI-REQUEST-INSERT
 T{ 0 DISK-INSERTED? -> FALSE }T
 DISK-TK-POLL
 T{ 0 DISK-INSERTED? 0 DISK-WRITABLE? FDC-PRESENT @ -> TRUE FALSE TRUE }T
 T{ S" .fm7disk.body.canvas.content.drives.d0.path get" TCL-EVAL
  S" build/ui ' [x] 日本語.d77" COMPARE -> 0 }T
 S" set ::fm7ui::checked(0) 1; ::fm7ui::request_write 0" TCL
 T{ 0 DISK-WRITABLE? -> FALSE }T
 DISK-TK-POLL
 T{ 0 DISK-WRITABLE? 0 DISK-CONTEXT D88-PROTECT@ -> TRUE 0 }T
 T{ S" dict get $::fm7ui::state(0) writable" TCL-EVAL S" 1" COMPARE -> 0 }T
 S" close" DISK-TK-ACCEPT
 T{ DISK-TK-DONE @ 0 DISK-WRITABLE? -> TRUE TRUE }T
 DISK-TK-INIT
 T{ 0 DISK-WRITABLE? -> TRUE }T
 \ A sector mutation is saved by the player's normal frame-sync path.
 $5A 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C! 0 DISK-MARK-DIRTY
 PLAYER-DISKS-SYNC
 T{ 0 DISK-DIRTY? -> FALSE }T
 S" image 0 1" DISK-TK-ACCEPT
 T{ 0 CELLS PLAYER-IMAGES + @ 0 DISK-WRITABLE? -> 1 FALSE }T
 T{ S" .fm7disk.body.canvas.content.drives.d0.images.choice current" TCL-EVAL S" 1" COMPARE -> 0 }T
 T{ S" .fm7disk.body.canvas.content.drives.d0.status cget -text" TCL-EVAL
  S" 挿入済み · 2DD · 読み取り専用" COMPARE -> 0 }T
 T{ S" .fm7disk.body.canvas.content.drives.d0.actions.write instate disabled" TCL-EVAL S" 1" COMPARE -> 0 }T
 T{ S" .fm7disk.body.canvas.content.drives.d0.actions.eject instate !disabled" TCL-EVAL S" 1" COMPARE -> 0 }T
 S" image 0 0" DISK-TK-ACCEPT
 T{ S" .fm7disk.body.canvas.content.drives.d0.actions.write instate !disabled" TCL-EVAL S" 1" COMPARE -> 0 }T
 T{ 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C@ -> $5A }T
 S" write 0 1" DISK-TK-ACCEPT
 S" build/ui ' [x] 日本語.d77" 1 DISK-TK-INSERT
 \ Same mounted source in a second drive starts read-only independently.
 T{ 1 DISK-INSERTED? 1 DISK-WRITABLE? -> TRUE FALSE }T
 0 1 DISK-TK-SET-WRITE
 S" write 1 1" DISK-TK-ACCEPT
 PLAYER-RESET DISK-TK-INIT
 T{ 0 DISK-INSERTED? 1 DISK-INSERTED? 0 DISK-WRITABLE? 1 DISK-WRITABLE? -> TRUE TRUE FALSE FALSE }T
 S" write 0 1" DISK-TK-ACCEPT
 S" eject 0" DISK-TK-ACCEPT
 T{ 0 DISK-INSERTED? PLAYER-DISK0 @ -> FALSE 0 }T
 UI-REQUEST-INSERT DISK-TK-POLL
 T{ 0 DISK-INSERTED? 0 DISK-WRITABLE? -> TRUE FALSE }T
 T{ ['] UI-BAD-INPUT CATCH -> DISK-TK-INPUT-ERROR }T
 T{ ['] UI-BAD-HEX CATCH -> DISK-TK-INPUT-ERROR }T
 T{ ['] UI-BAD-TRAIL CATCH 0 DISK-INSERTED? -> DISK-TK-INPUT-ERROR TRUE }T
 S" insert 0 6e6f2d737563682e643737" DISK-TK-ACCEPT
 T{ 0 DISK-INSERTED? -> TRUE }T
 T{ S" string length $::fm7ui::errors(0)" TCL-EVAL S" 0" COMPARE 0= -> FALSE }T
 \ Saving a conflicting source must retain mounted dirty data and its permission.
 S" write 0 1" DISK-TK-ACCEPT
 $33 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C! 0 DISK-MARK-DIRTY
 S" build/ui ' [x] 日本語.d77" R/W BIN OPEN-FILE THROW >R
 $44 UI-FIXTURE C! UI-FIXTURE 1 R@ WRITE-FILE THROW R> CLOSE-FILE THROW
 S" write 0 0" DISK-TK-ACCEPT
 T{ 0 DISK-INSERTED? 0 DISK-DIRTY? 0 DISK-WRITABLE? -> TRUE TRUE TRUE }T
 S" eject 0" DISK-TK-ACCEPT
 T{ 0 DISK-INSERTED? 0 DISK-DIRTY? -> TRUE TRUE }T
 TRUE PLAYER-RECOVERING ! DISK-TK-REFRESH-ALL
 S" close" DISK-TK-ACCEPT
 T{ DISK-TK-DONE @ 0 DISK-DIRTY? -> FALSE TRUE }T
 S" build" 0 DISK-TK-RESCUE DISK-TK-REFRESH-ALL
 T{ 0 DISK-DIRTY? 0 DISK-WRITABLE? -> FALSE FALSE }T
 T{ 0 0 0 DISK-CONTEXT D88-SECTOR-AT 16 + C@ -> $33 }T
 T{ 0 DISK-PATH@ S" build/ui ' [x] 日本語.d77" COMPARE 0= -> FALSE }T
 FALSE PLAYER-RECOVERING ! DISK-TK-INIT
 T{ S" .fm7disk.footer.close instate !disabled" TCL-EVAL S" 1" COMPARE -> 0 }T
 \ Large bundles retain all ordinals, including CLI/image selections above 32.
 : UI-MANY-IMAGES ( -- )
  S" build/ui-many-images.d77" W/O BIN CREATE-FILE THROW >R
  65 0 DO UI-FIXTURE 960 R@ WRITE-FILE THROW LOOP R> CLOSE-FILE THROW ;
 UI-MANY-IMAGES
 S" build/ui-many-images.d77" 1 DISK-TK-INSERT
 1 64 DISK-TK-SET-IMAGE DISK-TK-REFRESH-ALL
 T{ S" llength [dict get $::fm7ui::state(1) labels]" TCL-EVAL S" 65" COMPARE -> 0 }T
 T{ S" .fm7disk.body.canvas.content.drives.d1.images.choice current" TCL-EVAL S" 64" COMPARE -> 0 }T
 \ No machine frame is run by any controller operation above after this marker.
 12345 MACHINE-CYCLES ! DISK-TK-REFRESH-ALL
 T{ MACHINE-CYCLES @ -> 12345 }T
 TRUE 0 DISK-WRITE-ENABLE 0 DISK-MARK-DIRTY
 S" build/no-such-ui-recovery-parent/child" PLAYER-RECOVERY-ROOT PLAYER-PATH!
 T{ ' PLAYER-CLEANUP CATCH 0<> 0 DISK-INSERTED? 0 DISK-DIRTY? -> TRUE TRUE TRUE }T
 S" build" PLAYER-RECOVERY-ROOT PLAYER-PATH! PLAYER-CLEANUP
 T{ 0 DISK-INSERTED? DISK-TK-READY @ -> FALSE FALSE }T
 S" build/ui ' [x] 日本語.d77" DELETE-FILE THROW
 S" build/ui-many-images.d77" DELETE-FILE THROW
[THEN]
CHECK-DONE
