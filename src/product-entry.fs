\ Standalone SAVESYS entry; the selected backend starts with fresh host resources. MIT.
INCLUDE src/player.fs
ALSO FM7
: FM7-PRODUCT-COMMAND ( -- ) ." FM7emu" ;
: FM7-PRODUCT-ENTRY ( -- )
 ['] FM7-PRODUCT-COMMAND IS PLAYER-COMMAND FM7-START BYE ;
PREVIOUS
' FM7-PRODUCT-ENTRY APP-ENTRY!
