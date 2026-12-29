\ Real Tk controls and player events, isolated settings and simulated pad. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE PE-BUTTONS
:NONAME DROP FALSE ; IS HOST-SCAN?
:NONAME 1 ; IS HOST-PAD-NATIVE-POLL
:NONAME DROP 123 ; IS HOST-PAD-ID
:NONAME DROP DROP 32 97 FILL 32 ; IS HOST-PAD-GUID
:NONAME DROP DROP 3 80 FILL 3 ; IS HOST-PAD-NAME
:NONAME DROP FALSE ; IS HOST-PAD-MAPPED?
:NONAME DROP PE-BUTTONS @ ; IS HOST-PAD-BUTTONS
:NONAME DROP 32 ; IS HOST-PAD-BUTTON-COUNT
:NONAME DROP 0 ; IS HOST-PAD-HATS
:NONAME DROP 0 ; IS HOST-PAD-AXES
: PE-OPEN ( -- ) S" ::fm7pad::open" TCL PAD-UI-DRAIN ;
: PE-EDIT ( -- ) S" .fm7pad.keysButton invoke" TCL ;
: PE-SAVE ( -- ) S" .fm7pad.keys.save invoke" TCL PAD-UI-DRAIN ;
: PE-CANCEL ( -- ) S" .fm7pad.keys.cancel invoke; ::fm7pad::cancel" TCL PAD-UI-DRAIN ;
S" file join build pe-[pid]-[clock clicks] gamepads.conf" TCL-EVAL PAD-UI-PATH PLAYER-PATH!
PAD-UI-INIT PAD-UI-MEDIA PE-OPEN
S" .fm7pad.p0.device current 1; ::fm7pad::choose 0" TCL PAD-UI-DRAIN
T{ S" set ::fm7pad::labels(0,0)" TCL-EVAL S" 自動（ボタン番号 1）" COMPARE -> 0 }T
T{ S" set ::fm7pad::labels(0,1)" TCL-EVAL S" 自動（ボタン番号 2）" COMPARE -> 0 }T
T{ S" set ::fm7pad::labels(1,0)" TCL-EVAL S" 未登録" COMPARE -> 0 }T
S" ::fm7pad::capture_status 0 0 done 3" TCL
T{ S" set ::fm7pad::labels(0,1)" TCL-EVAL S" 未登録" COMPARE -> 0 }T
T{ S" .fm7pad.actions.save instate disabled" TCL-EVAL S" 1" COMPARE -> 0 }T
PAD-UI-REFRESH
PE-EDIT PAD-UI-TICK 16 PE-BUTTONS ! PAD-UI-TICK
T{ S" set ::fm7editor::slot" TCL-EVAL S" 4" COMPARE -> 0 }T
S" ::fm7editor::assign 266; .fm7pad.keys.preset invoke" TCL
PE-SAVE
T{ PAD-UI-ACTIVE @ 0 0 HOST-PAD-KEY@ 1 0 HOST-PAD-KEY@ 2 0 HOST-PAD-KEY@ 3 0 HOST-PAD-KEY@ 4 0 HOST-PAD-KEY@ -> FALSE 32 122 120 13 266 }T
T{ 32 0 HOST-PAD-KEY@ 33 0 HOST-PAD-KEY@ 34 0 HOST-PAD-KEY@ 35 0 HOST-PAD-KEY@ -> 56 54 50 52 }T
T{ 36 0 HOST-PAD-KEY@ 37 0 HOST-PAD-KEY@ 38 0 HOST-PAD-KEY@ 39 0 HOST-PAD-KEY@ -> 52 54 56 50 }T
PE-OPEN PE-EDIT
S" .fm7pad.keys.port current 1; ::fm7editor::change_port; ::fm7editor::sample 0 549755813888; ::fm7editor::assign 120" TCL
T{ S" lindex $::fm7editor::mapping 79" TCL-EVAL S" 120" COMPARE -> 0 }T
S" .fm7pad.keys.clearAll invoke" TCL
T{ S" lindex $::fm7editor::mapping 79" TCL-EVAL S" 0" COMPARE -> 0 }T
T{ S" lindex $::fm7editor::mapping 0" TCL-EVAL S" 32" COMPARE -> 0 }T
S" .fm7pad.keys.port current 0; ::fm7editor::change_port" TCL
S" ::fm7editor::select_slot 0; .fm7pad.keys.clear invoke" TCL
T{ S" lindex $::fm7editor::mapping 0" TCL-EVAL S" 0" COMPARE -> 0 }T
S" .fm7pad.keys.clearAll invoke" TCL
T{ S" expr {$::fm7editor::mapping eq [lrepeat 80 0]}" TCL-EVAL S" 1" COMPARE -> 0 }T
PE-CANCEL
T{ 0 0 HOST-PAD-KEY@ 39 0 HOST-PAD-KEY@ -> 32 50 }T
DISK-TK-CLEANUP HOST-PAD-KEYS-CLEAR 0 HOST-PAD-CLEAR PAD-UI-STARTUP
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT 4 0 HOST-PAD-KEY@ -> 32 -1 -1 266 }T
KEY-RESET HOST-KEYS-RESET HOST-KEYS-READ HOST-KEYS-READ
T{ KEY-CODE @ 0 HOST-PAD-STATE@ -> 266 0 }T
KEY-LOW DROP 0 PE-BUTTONS !
PE-OPEN
S" ::fm7profiles::activate {{} {} 1234abcd-50}" TCL PE-EDIT
S" set ::fm7editor::name {}; dict set ::fm7pad::draft ports 0 b1 2; dict set ::fm7pad::draft ports 0 b2 3" TCL
PE-SAVE
T{ PAD-UI-ACTIVE @ S" dict get [::fm7pad::read_config] ports 0 b1" TCL-EVAL S" -1" COMPARE -> TRUE 0 }T
S" set ::fm7pad::draft $::fm7pad::saved" TCL
S" set ::fm7editor::name {ゲーム A}; ::fm7editor::select_slot 0; ::fm7editor::assign 97" TCL PE-SAVE
T{ 0 0 HOST-PAD-KEY@ -> 97 }T
PE-OPEN PE-EDIT
S" set ::fm7editor::name {ゲーム B}; ::fm7editor::select_slot 0; ::fm7editor::assign 98" TCL PE-SAVE
T{ 0 0 HOST-PAD-KEY@ -> 98 }T
\ Clear all 40 actions on port 1, then reload the saved game profile.
PE-OPEN PE-EDIT
S" set ::fm7editor::mapping [lrepeat 80 98]; ::fm7editor::change_port; .fm7pad.keys.clearAll invoke" TCL
T{ S" .fm7pad.keys.key get" TCL-EVAL S" 未割り当て" COMPARE -> 0 }T
T{ S" .fm7pad.keys.slots set 39 key" TCL-EVAL S" 未割り当て" COMPARE -> 0 }T
PE-SAVE
T{ 0 0 HOST-PAD-KEY@ 39 0 HOST-PAD-KEY@ 0 1 HOST-PAD-KEY@ 39 1 HOST-PAD-KEY@ -> 0 0 98 98 }T
T{ S" expr {[::fm7profiles::load 1234abcd-50 {ゲーム B}] eq [concat [lrepeat 40 0] [lrepeat 40 98]]}" TCL-EVAL S" 1" COMPARE -> 0 }T
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 -1 -1 }T
T{ S" lindex [::fm7profiles::load 1234abcd-50 {ゲーム A}] 0" TCL-EVAL S" 97" COMPARE -> 0 }T
\ An entirely empty game profile overrides common keys and keeps manual buttons.
0 HOST-PAD-CONFIG@ 2DROP 2 3 0 HOST-PAD-CONFIG!
PE-OPEN PE-EDIT
S" .fm7pad.keys.port current 1; ::fm7editor::change_port; .fm7pad.keys.clearAll invoke" TCL PE-SAVE
T{ 0 HOST-PAD-CONFIG@ 2SWAP NIP ROT ROT -> 32 2 3 }T
T{ S" dict get [::fm7pad::read_config] ports 0 b2" TCL-EVAL S" 3" COMPARE -> 0 }T
T{ S" expr {[lindex [::fm7profiles::resolve {1234abcd-50}] 2] eq [lrepeat 80 0]}" TCL-EVAL S" 1" COMPARE -> 0 }T
PAD-UI-MEDIA
T{ 0 0 HOST-PAD-KEY@ -> 32 }T
\ Switch presets on port 2 and preserve port 1 and buttons 5 through 32.
PE-OPEN PE-EDIT
S" set ::fm7editor::mapping [lrepeat 80 98]; .fm7pad.keys.port current 1; ::fm7editor::change_port" TCL
S" .fm7pad.keys.arrows invoke; .fm7pad.keys.preset invoke" TCL
T{ S" lrange $::fm7editor::mapping 72 79" TCL-EVAL S" 56 54 50 52 52 54 56 50" COMPARE -> 0 }T
S" .fm7pad.keys.arrows invoke" TCL
T{ S" .fm7pad.keys.slots set 32 key" TCL-EVAL S" 上" COMPARE -> 0 }T
PE-SAVE
T{ S" expr {[::fm7profiles::load common 共通] eq [concat [lrepeat 40 98] {32 122 120 13} [lrepeat 28 98] {30 28 31 29 29 28 30 31}]}" TCL-EVAL S" 1" COMPARE -> 0 }T
T{ 32 1 HOST-PAD-KEY@ 39 1 HOST-PAD-KEY@ -> 30 31 }T
S" file delete [::fm7profiles::path common] [::fm7profiles::path 1234abcd-50] $::fm7pad::config_path; file delete [file dirname [::fm7profiles::path common]] [file dirname $::fm7pad::config_path]" TCL
DISK-TK-CLEANUP
T{ DEPTH -> 0 }T
CHECK-DONE
