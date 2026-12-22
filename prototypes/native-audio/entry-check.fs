\ The launcher must release its native chip if the player throws. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
: FM7-START ( -- ) -777 THROW ;
INCLUDE prototypes/native-audio/entry.fs
T{ ' NATIVE-FM7-MAIN CATCH NC-HANDLE @ -> -777 0 }T
T{ DEPTH -> 0 }T
CHECK-DONE
