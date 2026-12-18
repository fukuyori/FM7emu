\ Optional numeric-keypad joystick snapshot. FM7emu (MIT).
\ Loaded by host-keys.fs in FM7 with GRAPHICS and EXTENSION available.
VARIABLE HOST-KEYPAD-JOYSTICK
VARIABLE HOST-JOYSTICK-STATE
INCLUDE src/host-gamepad.fs
: HOST-JOYSTICK-RESET ( -- ) 0 HOST-JOYSTICK-STATE ! HOST-PAD-RESET ;
: HOST-JOYSTICK-KEY? ( scan -- flag )
 HOST-KEYPAD-JOYSTICK @ IF
  DUP SC-KP-1 SC-KP-0 1+ WITHIN SWAP SC-KP-PERIOD = OR
 ELSE DROP FALSE THEN ;
: HOST-JOYSTICK-POLL { | state -- }
 HOST-PAD-POLL
 0 TO state
 HOST-KEYPAD-JOYSTICK @ IF
  SC-KP-8 HOST-SCAN? SC-KP-7 HOST-SCAN? OR SC-KP-9 HOST-SCAN? OR IF 1 state OR TO state THEN
  SC-KP-2 HOST-SCAN? SC-KP-1 HOST-SCAN? OR SC-KP-3 HOST-SCAN? OR IF 2 state OR TO state THEN
  SC-KP-4 HOST-SCAN? SC-KP-7 HOST-SCAN? OR SC-KP-1 HOST-SCAN? OR IF 4 state OR TO state THEN
  SC-KP-6 HOST-SCAN? SC-KP-9 HOST-SCAN? OR SC-KP-3 HOST-SCAN? OR IF 8 state OR TO state THEN
  \ Resolve contradictory directions independently on each axis.
  state 3 AND 3 = IF state 3 INVERT AND TO state THEN
  state 12 AND 12 = IF state 12 INVERT AND TO state THEN
  SC-KP-5 HOST-SCAN? IF 0 TO state THEN
  SC-KP-0 HOST-SCAN? IF 16 state OR TO state THEN
  SC-KP-PERIOD HOST-SCAN? IF 32 state OR TO state THEN
 THEN state HOST-JOYSTICK-STATE ! ;

: HOST-JOYSTICK-PORT-STATE ( port -- state )
 DUP HOST-PAD-STATE@ SWAP 0= IF HOST-JOYSTICK-STATE @ OR THEN
 DUP 3 AND 3 = IF 3 INVERT AND THEN
 DUP 12 AND 12 = IF 12 INVERT AND THEN ;

\ External FM-card wiring: docs/KEYBOARD.md. Keypad occupies connector 1.
\ An input-configured PB is represented by released/pulled-up lines ($FF).
ALSO PC88-OPN
: HOST-JOYSTICK-PORT-A { now opn | pb port state -- byte }
 7 opn OPN-SSG-REG@ $80 AND IF 15 opn OPN-SSG-REG@ ELSE $FF THEN TO pb
 pb 6 RSHIFT 1 AND TO port
 0 TO state
 pb 16 port LSHIFT AND 0= IF port HOST-JOYSTICK-PORT-STATE TO state THEN
 \ PB0..3 drive the two button lines through open-collector buffers.
 pb INVERT port 2* RSHIFT 3 AND 4 LSHIFT state OR $3F AND $FF XOR ;
' HOST-JOYSTICK-PORT-A IS FM-CARD-PORT-A-IN
PREVIOUS
