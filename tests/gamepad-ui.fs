\ Gamepad view, persistent data and controller transactions; isolated build settings. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE GU-PADS
: GU-POLL ( -- count ) GU-PADS @ ;
: GU-ID ( index -- id ) DROP 456 ;
: GU-GUID { addr capacity index -- length }
 S" 00000000000000000000000000000000" addr SWAP MOVE 32 ;
: GU-NAME { addr capacity index -- length } S" Scripted pad" addr SWAP MOVE 12 ;
: GU-MAPPED ( index -- flag ) DROP FALSE ;
: GU-ZERO ( index -- n ) DROP 0 ;
: GU-BUTTON-COUNT ( index -- n ) DROP 32 ;
: GU-AXIS ( axis index -- n ) 2DROP 0 ;
' GU-POLL IS HOST-PAD-NATIVE-POLL ' GU-ID IS HOST-PAD-ID
' GU-GUID IS HOST-PAD-GUID ' GU-NAME IS HOST-PAD-NAME ' GU-MAPPED IS HOST-PAD-MAPPED?
' GU-ZERO IS HOST-PAD-BUTTONS ' GU-ZERO IS HOST-PAD-HATS ' GU-ZERO IS HOST-PAD-AXES
' GU-BUTTON-COUNT IS HOST-PAD-BUTTON-COUNT ' GU-AXIS IS HOST-PAD-AXIS ' GU-AXIS IS HOST-PAD-HAT
S" build/gamepad-ui-test.conf" PAD-UI-PATH PLAYER-PATH!
PAD-UI-INIT
T{ S" source -encoding utf-8 tests/data/tk-gamepad-view-check.tcl" TCL-EVAL
 S" gamepad-view-checks 38" COMPARE -> 0 }T
\ User configuration cannot be restored by an unsolicited live UI event.
: GU-RESTORE ( -- ) S" padrestore 0 00000000000000000000000000000000 1 2" DISK-TK-HANDLE ;
: GU-BAD-PORT ( -- ) S" padselect 2 0 1" DISK-TK-HANDLE ;
: GU-BAD-SLOT ( -- ) S" padlearn 0 2" DISK-TK-HANDLE ;
: GU-TRAILING ( -- ) S" padrefresh extra" DISK-TK-HANDLE ;
T{ ' GU-RESTORE CATCH 0<> -> TRUE }T
T{ ' GU-BAD-PORT CATCH 0<> -> TRUE }T
T{ ' GU-BAD-SLOT CATCH 0<> -> TRUE }T
T{ ' GU-TRAILING CATCH 0<> -> TRUE }T
\ Cancel restores the complete pre-dialog binding, not its in-progress edits.
S" 00000000000000000000000000000000" 1 31 0 HOST-PAD-CONFIG!
S" padopen" DISK-TK-HANDLE
T{ PAD-UI-ACTIVE @ -> TRUE }T
S" 11111111111111111111111111111111" 3 4 0 HOST-PAD-CONFIG!
S" padclosecancel" DISK-TK-HANDLE
T{ PAD-UI-ACTIVE @ -> FALSE }T
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 1 31 }T
T{ 0 HOST-PAD-CONFIG@ 2DROP S" 00000000000000000000000000000000" COMPARE -> 0 }T
\ A saved data-only file is restored before gameplay without a live dialog.
S" ::fm7pad::write_config {version 1 ports {0 {guid 11111111111111111111111111111111 b1 3 b2 4}}}" TCL
PAD-UI-STARTUP
T{ PAD-UI-ACTIVE @ PAD-UI-RESTORING @ -> FALSE FALSE }T
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 3 4 }T
T{ 1 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 0 -1 -1 }T
\ Malformed persisted data cannot partially replace an existing runtime binding.
S" set f [open $::fm7pad::config_path w]; puts $f {version 1 ports {0 {guid bad b1 1 b2 2}}}; close $f" TCL
PAD-UI-STARTUP
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 3 4 }T
T{ PAD-UI-ACTIVE @ PAD-UI-RESTORING @ -> FALSE FALSE }T
S" file delete $::fm7pad::config_path" TCL
\ Closing the parent rolls back a child draft and drains its queued close event.
DISK-TK-INIT
S" ::fm7pad::open" TCL DISK-TK-POLL
T{ PAD-UI-ACTIVE @ -> TRUE }T
S" 00000000000000000000000000000000" 5 6 0 HOST-PAD-CONFIG!
TRUE DISK-TK-DONE ! DISK-TK-LOOP
T{ PAD-UI-ACTIVE @ -> FALSE }T
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 3 4 }T
T{ TCL-EVENT -> FALSE }T
\ A saved child can queue cancel-learning/apply before parent shutdown.
DISK-TK-INIT S" ::fm7pad::open" TCL DISK-TK-POLL
S" 00000000000000000000000000000000" 5 6 0 HOST-PAD-CONFIG!
S" ::fm7pad::write_config {version 1 ports {0 {guid 00000000000000000000000000000000 b1 5 b2 6}}}; ::fm7pad::emit padcancel; ::fm7pad::emit padapply; ::fm7pad::dismiss" TCL
TRUE DISK-TK-DONE ! DISK-TK-LOOP
T{ PAD-UI-ACTIVE @ -> FALSE }T
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 5 6 }T
T{ TCL-EVENT -> FALSE }T
\ Device indices from an old snapshot cannot bind another device after hotplug.
S" padopen" DISK-TK-HANDLE 1 GU-PADS !
: GU-STALE-ID ( -- ) S" padselect 0 0 123" DISK-TK-HANDLE ;
T{ ' GU-STALE-ID CATCH 0<> -> TRUE }T
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 5 6 }T
S" padclosecancel" DISK-TK-HANDLE
S" file delete $::fm7pad::config_path" TCL
DISK-TK-CLEANUP
T{ DEPTH -> 0 }T
CHECK-DONE
