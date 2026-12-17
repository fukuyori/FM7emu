\ ZIP selection and detach/save through the production Tcl controller (MIT).
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS ALSO FM7-D88
CREATE ZUI-FIXTURE 1920 ALLOT
CREATE ZUI-SAVE-PATH 2048 ALLOT VARIABLE ZUI-SAVE-LENGTH
VARIABLE ZUI-ZIP-CRC VARIABLE ZUI-GENERATION VARIABLE ZUI-ARCHIVE
: ZUI-LE16! ( value address -- ) >R DUP $FF AND R@ C! 8 RSHIFT R> 1+ C! ;
: ZUI-LE32! ( value address -- ) >R DUP $FFFF AND R@ ZUI-LE16! 16 RSHIFT R> 2 + ZUI-LE16! ;
: ZUI-PREPARE ( -- )
 ZUI-FIXTURE 1920 ERASE
 2 0 DO ZUI-FIXTURE I 960 * + { item }
  960 item 28 + ZUI-LE32! 688 item 32 + ZUI-LE32!
  $10 item 26 + C! 1 item 690 + C! 1 item 691 + C!
  1 item 692 + ZUI-LE16! 256 item 702 + ZUI-LE16!
  item 704 + 256 $41 I + FILL
 LOOP
 S" ZIP-A" ZUI-FIXTURE SWAP MOVE S" ZIP-B" ZUI-FIXTURE 960 + SWAP MOVE
 S" build/zui-one.zip" ZIP-CREATE THROW ZUI-ARCHIVE !
 ZUI-FIXTURE 1920 S" folder/日本語 [x].d77" ZUI-ARCHIVE @ ZIP-ADD THROW
 ZUI-ARCHIVE @ ZIP-CLOSE THROW
 S" build/zui-many.zip" ZIP-CREATE THROW ZUI-ARCHIVE !
 ZUI-FIXTURE 1920 S" first.d77" ZUI-ARCHIVE @ ZIP-ADD THROW
 ZUI-FIXTURE 1920 S" second.d88" ZUI-ARCHIVE @ ZIP-ADD THROW
 ZUI-ARCHIVE @ ZIP-CLOSE THROW
 S" build/zui-copy-" ZUI-SAVE-PATH OVER ZUI-SAVE-LENGTH ! SWAP MOVE
 UTIME <# #S #> DUP >R ZUI-SAVE-PATH ZUI-SAVE-LENGTH @ + SWAP MOVE R> ZUI-SAVE-LENGTH +!
 S" .d77" ZUI-SAVE-PATH ZUI-SAVE-LENGTH @ + OVER ZUI-SAVE-LENGTH +! SWAP MOVE ;
: ZUI-REQUEST { path length -- }
 DISK-TK-BEGIN S" ::fm7ui::request insert 0 [binary encode hex [encoding convertto utf-8 " DISK-TK-APPEND
 path length DISK-TK-TEXT S" ]]" DISK-TK-APPEND DISK-TK-SEND DISK-TK-POLL ;
: ZUI-PATH? ( -- flag ) 0 DISK-PATH@ ZUI-SAVE-PATH ZUI-SAVE-LENGTH @ COMPARE 0= ;
: ZUI-TRY-INIT ( -- flag )
 ['] DISK-TK-INIT CATCH ?DUP IF
  DUP -265 = IF DROP ." skip ZIP UI: Tk runtime/display unavailable" CR FALSE ELSE THROW THEN
 ELSE TRUE THEN ;
ZUI-TRY-INIT [IF]
 T{ S" source -encoding utf-8 tests/data/tk-zip-view-check.tcl" TCL-EVAL S" zip-view-checks 15" COMPARE -> 0 }T
 DISK-TK-REFRESH-ALL ZUI-PREPARE
 S" rename ::fm7ui::choose_archive ::fm7ui::choose_archive_visible; proc ::fm7ui::choose_archive {d p names} {::fm7ui::choose_archive_visible $d $p $names 0}" TCL
 S" build/zui-one.zip" ZUI-REQUEST
 T{ 0 DISK-INSERTED? 0 DISK-ZIP? 0 DISK-MEMBER@ 0 DISK-WRITABLE? -> TRUE TRUE 0 FALSE }T
 T{ 0 DISK-MEMBER-NAME S" folder/日本語 [x].d77" COMPARE -> 0 }T
 T{ S" dict get $::fm7ui::state(0) archive" TCL-EVAL S" 1" COMPARE -> 0 }T
 S" image 0 1" DISK-TK-ACCEPT
 T{ 0 DISK-ZIP? 0 DISK-MEMBER@ PLAYER-IMAGES @ -> TRUE 0 1 }T
 0 DISK-VERSION ZUI-GENERATION !
 S" build/zui-many.zip" ZUI-REQUEST
 T{ 0 DISK-VERSION ZUI-GENERATION @ = -> TRUE }T
 T{ S" .fm7disk.archive.members size" TCL-EVAL S" 2" COMPARE -> 0 }T
 S" ::fm7ui::cancel_archive" TCL
 T{ 0 DISK-MEMBER-NAME S" folder/日本語 [x].d77" COMPARE -> 0 }T
 S" build/zui-many.zip" ZUI-REQUEST
 S" .fm7disk.archive.members selection clear 0 end; .fm7disk.archive.members selection set 1; ::fm7ui::accept_archive 0 build/zui-many.zip" TCL
 DISK-TK-POLL
 T{ 0 DISK-ZIP? 0 DISK-MEMBER@ PLAYER-MEMBERS @ PLAYER-IMAGES @ -> TRUE 1 1 0 }T
 T{ 0 DISK-MEMBER-NAME S" second.d88" COMPARE -> 0 }T
 S" set ::fm7ui::zuiDestination {}; set ::fm7ui::zuiSaveCalls 0; proc ::fm7ui::zuiSave {args} {incr ::fm7ui::zuiSaveCalls; return $::fm7ui::zuiDestination}; set ::fm7ui::savingDialogCommand ::fm7ui::zuiSave" TCL
 S" set ::fm7ui::checked(0) 1; ::fm7ui::request_write 0" TCL DISK-TK-POLL
 T{ 0 DISK-ZIP? 0 DISK-WRITABLE? -> TRUE FALSE }T
 DISK-TK-BEGIN S" set ::fm7ui::zuiDestination " DISK-TK-APPEND ZUI-SAVE-PATH ZUI-SAVE-LENGTH @ DISK-TK-TEXT DISK-TK-SEND
 S" set ::fm7ui::checked(0) 1; ::fm7ui::request_write 0" TCL DISK-TK-POLL
 T{ 0 DISK-ZIP? 0 DISK-WRITABLE? 0 DISK-MEMBER@ ZUI-PATH? -> FALSE TRUE -1 TRUE }T
 T{ PLAYER-DISK0 PLAYER-PATH@ ZUI-SAVE-PATH ZUI-SAVE-LENGTH @ COMPARE -> 0 }T
 T{ S" dict get $::fm7ui::state(0) archive" TCL-EVAL S" 0" COMPARE -> 0 }T
 S" set ::fm7ui::checked(0) 0; ::fm7ui::request_write 0" TCL DISK-TK-POLL
 S" set ::fm7ui::checked(0) 1; ::fm7ui::request_write 0" TCL DISK-TK-POLL
 T{ 0 DISK-WRITABLE? -> TRUE }T
 T{ S" set ::fm7ui::zuiSaveCalls" TCL-EVAL S" 2" COMPARE -> 0 }T
 S" set ::fm7ui::savingDialogCommand tk_getSaveFile" TCL
 0 DISK-DISCARD DISK-TK-CLEANUP
[THEN]
CHECK-DONE
