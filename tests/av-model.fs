\ FM7emu (MIT). Exercise both source and SAVESYS defaults, without a ROM set.
INCLUDE src/product-entry.fs
ALSO EXTENSION ALSO FM7 DEFINITIONS
\ The standalone entry uses the last available Sigma source file slot.
VARIABLE AM-PASSED
: AM-CHECK ( mismatch -- ) ABORT" Unexpected model or directory" 1 AM-PASSED +! ;
: AM-DIR ( addr len -- ) PLAYER-ROM-DIR COMPARE AM-CHECK ;
: AM-PRODUCT ( -- addr len )
 PLAYER-ROM-DEFAULT S" C:\空 白\FM7emu.exe" FM7-EXE-JOIN ;
: AM-INVALID ( -- ) S" fm77av" PLAYER-MODEL! ;
: AM-MISSING ( -- ) S" --model" PLAYER-OPTION ;

AV20EX @ AM-CHECK
S" roms/fm7" AM-DIR
S" fm77av20ex" PLAYER-MODEL!
AV20EX @ 0= AM-CHECK
S" roms/fm77av" AM-DIR
' AM-INVALID CATCH PLAYER-ARG-ERROR <> AM-CHECK
' AM-MISSING CATCH PLAYER-ARG-ERROR <> AM-CHECK
S" roms/fm77av" AM-DIR
S" custom ROMs" PLAYER-ROMS PLAYER-PATH!
S" custom ROMs" AM-DIR
S" fm7" PLAYER-MODEL!
AV20EX @ AM-CHECK
S" custom ROMs" AM-DIR

0 PLAYER-ROMS ! TRUE PLAYER-STANDALONE !
' AM-PRODUCT IS PLAYER-DEFAULT-ROM-DIR
S" C:\空 白\bundled/7032/fm7" AM-DIR
S" fm77av20ex" PLAYER-MODEL!
S" C:\空 白\bundled/7032/fm77av20ex" AM-DIR
S" relative/roms" PLAYER-ROMS PLAYER-PATH!
S" relative/roms" AM-DIR
S" fm7" PLAYER-MODEL!
S" relative/roms" AM-DIR
DEPTH AM-CHECK
." passed " AM-PASSED @ . ." failed 0" CR BYE
