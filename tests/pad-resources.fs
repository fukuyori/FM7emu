\ FM7emu (MIT). Exercise settings resource resolution without starting Tcl/Tk.
INCLUDE src/product-entry.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
\ The standalone entry fills Sigma's source-file table, so check in place.
VARIABLE PR-PASSED
: PR-CHECK ( result -- ) ABORT" Unexpected resource path" 1 PR-PASSED +! ;
: PR-DISK ( -- a u ) S" src/disk-settings.tcl" DISK-TK-RESOURCE ;
: PR-PAD ( -- a u ) S" src/gamepad-settings.tcl" DISK-TK-RESOURCE ;
: PR-WINDOWS ( a u -- a u ) S" C:\空 白\[FM7]\FM7emu.exe" FM7-EXE-JOIN ;
: PR-RELATIVE ( a u -- a u ) S" ../FM7emu.exe" FM7-EXE-JOIN ;
\ A source invocation continues to use files under src relative to the repository.
PR-DISK S" src/disk-settings.tcl" COMPARE PR-CHECK
PR-PAD S" src/gamepad-settings.tcl" COMPARE PR-CHECK
PLAYER-ROM-DIR S" roms/fm7" COMPARE PR-CHECK
TRUE PLAYER-STANDALONE !
' PR-WINDOWS IS DISK-TK-RESOURCE
PR-PAD S" C:\空 白\[FM7]\src/gamepad-settings.tcl" COMPARE PR-CHECK
PLAYER-ROM-DEFAULT PR-WINDOWS S" C:\空 白\[FM7]\bundled/7032/fm7" COMPARE PR-CHECK
S" own ROMs" PLAYER-ROMS PLAYER-PATH!
PR-DISK S" C:\空 白\[FM7]\src/disk-settings.tcl" COMPARE PR-CHECK
PLAYER-ROM-DIR S" own ROMs" COMPARE PR-CHECK
\ Simulate starting the executable in the parent of the working directory.
' PR-RELATIVE IS DISK-TK-RESOURCE
S" tests" SET-DIR THROW
PR-DISK FILE-STATUS NIP PR-CHECK
PR-PAD FILE-STATUS NIP PR-CHECK
S" .." SET-DIR THROW
PLAYER-ROM-DIR S" own ROMs" COMPARE PR-CHECK
DEPTH PR-CHECK
." passed " PR-PASSED @ . ." failed 0" CR BYE
