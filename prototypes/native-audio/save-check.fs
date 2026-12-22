\ Standalone native FM7 dictionary startup, no ROM/game data (MIT).
INCLUDE src/fm7.fs
ALSO AUDIO ALSO FM7 DEFINITIONS
: SAVED-NATIVE-CHECK { | foreign -- }
 \ Occupy the saved handle number with an unrelated live chip first.
 SND-CHIP-YM2203 FM-CARD-HZ 48000 1 SND-CHIP-PARTS32 SND-CHIP-CREATE THROW TO foreign
 NC-RECREATE FM7-POWER
 NC-HANDLE @ foreign = ABORT" saved handle aliased another owner"
 foreign SND-CHIP-TIME THROW 0<> ABORT" foreign chip was mutated"
 NC-HANDLE @ 0> 0= ABORT" missing recreated chip"
 NC-HANDLE @ SND-CHIP-TIME THROW 0<> ABORT" unexpected restored time"
 2000000 SYNTH-TO
 SYNTH-INDEX @ 48000 <> ABORT" wrong saved-app sample count"
 NC-PRODUCED @ 48000 <> ABORT" wrong saved-app native count"
 NC-CONSUMED @ 48000 <> ABORT" wrong saved-app mixer count"
 FM-CARD-CLOSE FM-CARD-CLOSE
 foreign SND-CHIP-TIME THROW 0<> ABORT" foreign chip was destroyed"
 foreign SND-CHIP-DESTROY THROW
 ." SAVED-NATIVE-OK" CR BYE ;
' SAVED-NATIVE-CHECK APP-ENTRY!
SAVESYS build/native-check.exe
BYE
