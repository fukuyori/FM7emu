\ Interactive hardware check. Run from repository root with Sigma. FM7emu (MIT).
\ Only a fresh settings directory in build/ is used. No ROMs are needed.
INCLUDE src/player.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
VARIABLE GC-FIRST VARIABLE GC-SECOND VARIABLE GC-DEADLINE
VARIABLE GC-LAST
: GC-SHOW ( a n -- )
 2DUP TYPE CR DISK-TK-BEGIN S" .probe.msg configure -text " DISK-TK-APPEND
 DISK-TK-TEXT DISK-TK-SEND ;
: GC-OPEN ( -- )
 S" toplevel .probe; wm title .probe {FM7emu ゲームパッド確認}; wm attributes .probe -topmost 1" TCL
 S" ttk::label .probe.msg -font {TkDefaultFont 14} -wraplength 520 -padding 24; pack .probe.msg" TCL
 S" ttk::label .probe.target; ttk::label .probe.live; pack .probe.target .probe.live -pady 5" TCL
 S" ttk::button .probe.stop -text {終了} -command {destroy .probe}; pack .probe.stop -pady 12" TCL
 -1 GC-LAST ! ;
: GC-TARGET ( index -- )
 DISK-TK-BEGIN S" .probe.target configure -text [list {押すボタンの番号} " DISK-TK-APPEND
 1+ DISK-TK-NUMBER S" ]" DISK-TK-APPEND DISK-TK-SEND ;
: GC-TRACE ( -- )
 0 HOST-PAD-RAW@ DUP GC-LAST @ = IF DROP EXIT THEN GC-LAST !
 ." raw=" GC-LAST @ . ." joystick=" 0 HOST-PAD-STATE@ . ." key="
 KEY-PENDING @ IF KEY-CODE @ . ELSE ." none" THEN CR
 GC-LAST @ $FFFFFFFF AND 0= IF EXIT THEN
 DISK-TK-BEGIN S" .probe.live configure -text [list {最後に押した番号} " DISK-TK-APPEND
 32 0 DO GC-LAST @ 1 I LSHIFT AND IF I 1+ DISK-TK-NUMBER THEN LOOP
 S" ]" DISK-TK-APPEND DISK-TK-SEND ;
: GC-POLL ( -- )
 16 MS S" update; winfo exists .probe" TCL-EVAL S" 1" COMPARE IF -4990 THROW THEN
 UTIME DROP GC-DEADLINE @ > IF -4991 THROW THEN
 HOST-PAD-REFRESH HOST-PAD-ERROR @ THROW HOST-PAD-KEYS-TICK GC-TRACE ;
: GC-KEY ( -- n ) KEY-PENDING @ IF KEY-CODE @ KEY-LOW DROP ELSE -1 THEN ;
: GC-RELEASE ( -- )
 BEGIN GC-POLL GC-KEY DROP 0 HOST-PAD-RAW@ 0= UNTIL ;
: GC-BUTTON { exclude | bits -- index }
 BEGIN GC-POLL 0 HOST-PAD-RAW@ $FFFFFFFF AND TO bits
  bits IF bits bits 1- AND 0= IF
   32 0 DO bits 1 I LSHIFT = I exclude <> AND IF I UNLOOP EXIT THEN LOOP
  THEN THEN
 AGAIN ;
: GC-SAVE ( -- )
 PAD-UI-GUID 32 0 HOST-PAD-GUID PAD-UI-GUID SWAP GC-FIRST @ GC-SECOND @ 0 HOST-PAD-CONFIG!
 S" ::fm7pad::open; wm withdraw .fm7pad" TCL PAD-UI-DRAIN
 S" ::fm7editor::show; wm withdraw .fm7pad.keys" TCL
 DISK-TK-BEGIN S" ::fm7editor::select_slot " DISK-TK-APPEND GC-FIRST @ PAD-UI-NUMBER
 S" ; ::fm7editor::assign 32; foreach i {32 33 34 35 36 37 38 39} c {56 54 50 52 52 54 56 50} {::fm7editor::select_slot $i; ::fm7editor::assign $c}" DISK-TK-APPEND DISK-TK-SEND
 S" .fm7pad.keys.save invoke" TCL
 PAD-UI-DRAIN PAD-UI-ACTIVE @ ABORT" Could not save probe settings"
 DISK-TK-CLEANUP HOST-PAD-KEYS-CLEAR 0 HOST-PAD-CLEAR HOST-KEYS-RESET PAD-UI-STARTUP
 GC-FIRST @ 0 HOST-PAD-KEY@ 32 <> ABORT" Could not restore probe settings"
 0 HOST-PAD-CONFIG@ 2SWAP 2DROP GC-SECOND @ <> SWAP GC-FIRST @ <> OR ABORT" Wrong buttons"
 ." restored settings" CR GC-OPEN ;
: GC-SPACE ( -- )
 GC-RELEASE BEGIN GC-POLL GC-KEY 32 = UNTIL
 0 HOST-PAD-STATE@ 0<> ABORT" Duplicate joystick input" ." SPACE only" CR ;
: GC-DIAGONAL { | seen key -- }
 0 TO seen GC-RELEASE
 BEGIN GC-POLL GC-KEY TO key
  0 HOST-PAD-RAW@ 32 RSHIFT DUP $41 AND 0<> SWAP $22 AND 0<> AND IF
   key 56 = IF seen 1 OR TO seen THEN key 54 = IF seen 2 OR TO seen THEN
   0 HOST-PAD-STATE@ 0<> ABORT" Duplicate direction"
  ELSE 0 TO seen THEN
 seen 3 = UNTIL ." diagonal 8 and 6 only" CR ;
: GC-RUN ( -- )
 HOST-PAD-NATIVE-POLL 1 <> ABORT" Connect one gamepad"
 S" file join build pad-probe-[pid]-[clock clicks] gamepads.conf" TCL-EVAL PAD-UI-PATH PLAYER-PATH!
 PAD-UI-INIT PAD-UI-MEDIA KEY-RESET HOST-KEYS-RESET
 PAD-UI-GUID 32 0 HOST-PAD-GUID PAD-UI-GUID SWAP -1 -1 0 HOST-PAD-CONFIG!
 GC-OPEN UTIME DROP 120000000 + GC-DEADLINE !
 S" ① 好きなボタンを1つ押して離してください。" GC-SHOW
 GC-RELEASE -1 GC-BUTTON GC-FIRST ! ." A = " GC-FIRST @ 1+ . CR
 S" ② 最初とは別のボタンを押して離してください。" GC-SHOW
 GC-RELEASE GC-FIRST @ GC-BUTTON GC-SECOND ! ." B = " GC-SECOND @ 1+ . CR
 GC-RELEASE GC-SAVE
 GC-FIRST @ GC-TARGET S" ③ 最初のボタンをもう一度押してください。" GC-SHOW GC-SPACE
 GC-SECOND @ GC-TARGET S" ④ 2番目に選んだボタンを押してください。" GC-SHOW
 GC-RELEASE BEGIN GC-POLL 0 HOST-PAD-STATE@ 32 <> WHILE GC-KEY DROP REPEAT
 GC-KEY -1 <> ABORT" Unexpected key" ." joystick button 2 only" CR
 S" .probe.target configure -text {}; .probe.live configure -text {}" TCL
 S" ⑤ 十字キーかスティックを右上に1秒ほど倒してください。" GC-SHOW GC-DIAGONAL
 S" ⑥ ゲームパッドだけを取り外してください。中止は「終了」です。" GC-SHOW
 BEGIN GC-POLL GC-KEY DROP HOST-PAD-COUNT @ 0= UNTIL
 0 HOST-PAD-RAW@ 0 HOST-PAD-STATE@ OR ABORT" Input held after disconnect" ." disconnected" CR
 GC-FIRST @ GC-TARGET S" ⑦ 同じゲームパッドを接続し直し、最初のボタンを押してください。" GC-SHOW
 GC-SPACE S" すべての確認が終わりました。自動で閉じます。" GC-SHOW
 S" update" TCL 1500 MS ." GAMEPAD-CHECK-PASS" CR ;
: GC-MAIN ( -- )
 ['] GC-RUN CATCH DISK-TK-CLEANUP
 DUP -4990 = IF DROP ." cancelled" CR EXIT THEN
 DUP -4991 = IF DROP ." timed out" CR EXIT THEN THROW ;
GC-MAIN BYE
