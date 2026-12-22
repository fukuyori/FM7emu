\ Save an FM7 player that recreates its chip before reading real ROMs. MIT.
INCLUDE src/player.fs
ALSO FM7 DEFINITIONS
INCLUDE prototypes/native-audio/entry.fs
: SAVED-NATIVE-PLAYER ( -- )
 NC-RECREATE NATIVE-FM7-MAIN
 NC-HANDLE @ 0<> ABORT" chip remained live after player cleanup"
 ." SAVED-NATIVE-PLAYER-OK" CR BYE ;
' SAVED-NATIVE-PLAYER APP-ENTRY!
SAVESYS build/native-player.exe
BYE
