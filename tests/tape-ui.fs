\ Tape production controller checks (MIT).
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
: TUI-FIXTURE ( -- )
 S" build/tui.t77" W/O BIN CREATE-FILE THROW >R
 S" XM7 TAPE IMAGE 0" R@ WRITE-FILE THROW
 $80 PAD C! 23 PAD 1+ C! PAD 2 R@ WRITE-FILE THROW
 R> CLOSE-FILE THROW ;
: TUI-INSERT ( -- )
 S" ::fm7ui::tape_request tapeinsert [binary encode hex {build/tui.t77}]" TCL DISK-TK-POLL ;
: TUI-BAD-FAST ( -- ) S" tapefast 2" DISK-TK-HANDLE ;
: TUI-TRY ( -- flag )
 ['] DISK-TK-INIT CATCH ?DUP IF
  DUP -265 = IF DROP ." skip tape UI: Tk runtime/display unavailable" CR FALSE ELSE THROW THEN
 ELSE TRUE THEN ;
VARIABLE TUI-ARCHIVE
: TUI-ZIP ( -- )
 S" build/tui-many.zip" ZIP-CREATE THROW TUI-ARCHIVE !
 TAPE-BUFFER @ TAPE-LENGTH @ S" folder/一 [x].t77" TUI-ARCHIVE @ ZIP-ADD THROW
 TAPE-BUFFER @ TAPE-LENGTH @ S" second.T77" TUI-ARCHIVE @ ZIP-ADD THROW
 TUI-ARCHIVE @ ZIP-CLOSE THROW ;
TUI-TRY [IF]
 T{ S" source -encoding utf-8 tests/data/tk-tape-view-check.tcl" TCL-EVAL S" tape-view-checks 22" COMPARE -> 0 }T
 TUI-FIXTURE TUI-INSERT
 T{ PLAYER-TAPE-FAST @ -> TRUE }T
 S" tapefast 0" DISK-TK-ACCEPT
 T{ PLAYER-TAPE-FAST @ S" set ::fm7ui::tapeFast" TCL-EVAL S" 0" COMPARE -> FALSE 0 }T
 S" tapefast 1" DISK-TK-ACCEPT
 T{ PLAYER-TAPE-FAST @ -> TRUE }T
 T{ ['] TUI-BAD-FAST CATCH PLAYER-TAPE-FAST @ -> DISK-TK-INPUT-ERROR TRUE }T
 T{ TAPE-INSERTED? PLAYER-TAPE @ 0> -> TRUE TRUE }T
 T{ S" .fm7disk.body.canvas.content.tape.path get" TCL-EVAL S" build/tui.t77" COMPARE -> 0 }T
 S" taperewind" DISK-TK-ACCEPT
 S" tapeinsert 6e6f2d737563682e743737" DISK-TK-ACCEPT
 T{ TAPE-INSERTED? TAPE-PATH@ S" build/tui.t77" COMPARE -> TRUE 0 }T
 TUI-ZIP
 S" rename ::fm7ui::choose_tape_archive ::fm7ui::choose_tape_archive_visible; proc ::fm7ui::choose_tape_archive {p names} {::fm7ui::choose_tape_archive_visible $p $names 0}" TCL
 S" ::fm7ui::tape_request tapeinsert [binary encode hex {build/tui-many.zip}]" TCL DISK-TK-POLL
 T{ TAPE-PATH@ S" build/tui.t77" COMPARE -> 0 }T
 T{ S" .fm7disk.archive.members size" TCL-EVAL S" 2" COMPARE -> 0 }T
 S" .fm7disk.archive.members selection clear 0 end; .fm7disk.archive.members selection set 1; .fm7disk.archive.ok invoke" TCL DISK-TK-POLL
 T{ TAPE-ZIP? TAPE-MEMBER@ TAPE-MEMBER-NAME S" second.T77" COMPARE -> TRUE 1 0 }T
 T{ PLAYER-TAPE-MEMBER @ -> 1 }T
 S" tapeeject" DISK-TK-ACCEPT
 T{ TAPE-INSERTED? PLAYER-TAPE @ PLAYER-TAPE-MEMBER @ -> FALSE 0 -1 }T
 DISK-TK-CLEANUP
[THEN]
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
CHECK-DONE
