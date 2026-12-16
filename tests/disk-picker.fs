\ Explorer-style chooser path and filtering tests; no native UI automation. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
[UNDEFINED] DISK-PICKER [IF] INCLUDE src/disk-picker.fs [THEN]
T{ S" Game.D77" PICK-SUFFIX? S" game.d88" PICK-SUFFIX? -> TRUE TRUE }T
T{ S" game.D78" PICK-SUFFIX? S" a" PICK-SUFFIX? -> FALSE FALSE }T
S" C:/" PICK-DIR PLAYER-PATH! PICK-PARENT
T{ PICK-DIR PLAYER-PATH@ S" C:/" COMPARE -> 0 }T
S" /" PICK-DIR PLAYER-PATH! PICK-PARENT
T{ PICK-DIR PLAYER-PATH@ S" /" COMPARE -> 0 }T
S" disks" PICK-DIR PLAYER-PATH! PICK-PARENT
T{ PICK-DIR PLAYER-PATH@ S" ." COMPARE -> 0 }T
S" C:/folder/" PICK-DIR PLAYER-PATH! PICK-PARENT
T{ PICK-DIR PLAYER-PATH@ S" C:/" COMPARE -> 0 }T
: PICK-TEST-MKDIR ( a n -- ) 448 =MKDIR DUP -529 = IF DROP ELSE THROW THEN ;
S" build/picker-fixture" PICK-TEST-MKDIR
S" build/picker-fixture/sub folder" PICK-TEST-MKDIR
: EMPTY-FILE ( addr n -- ) W/O BIN CREATE-FILE THROW CLOSE-FILE THROW ;
S" build/picker-fixture/Game Disk.D77" EMPTY-FILE
S" build/picker-fixture/日本語.d88" EMPTY-FILE
S" build/picker-fixture/ignore.txt" EMPTY-FILE
S" build/picker-fixture" PICK-INITIAL
T{ PICK-COUNT @ -> 3 }T
: FIND-GAME ( -- row )
 PICK-COUNT @ 0 DO I PICK-ENTRY DUP 2 CELLS + SWAP @ S" Game Disk.D77" COMPARE 0= IF I UNLOOP EXIT THEN LOOP -1 ;
FIND-GAME PICK-SELECT ! PICK-ACTIVATE
T{ PICK-RESULT PLAYER-PATH@ S" build/picker-fixture/Game Disk.D77" COMPARE -> 0 }T
PICK-OPEN T{ PICK-CHOSEN @ PICK-DONE @ -> TRUE TRUE }T
640 400 GFX-INIT PICK-DRAW
S" build/picker-test.png" GFX-SAVE-PNG
S" build/picker-fixture/Game Disk.D77" DELETE-FILE THROW
S" build/picker-fixture/日本語.d88" DELETE-FILE THROW
S" build/picker-fixture/ignore.txt" DELETE-FILE THROW
CHECK-DONE
