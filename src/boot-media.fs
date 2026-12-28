( Startup script media commands. FM7emu, MIT. )
: BOOT-DISK { path length drive -- }
 ( DISK-OPEN checks for unsaved changes before replacing the current disk. )
 path length 0 drive DISK-OPEN
 drive DISK-TK-SYNC-PATH 0 drive CELLS PLAYER-IMAGES + ! TRUE FDC-PRESENT !
 PAD-UI-MEDIA ;

: BOOT-TAPE ( path length -- )
 -1 TAPE-OPEN
 TAPE-PATH@ PLAYER-TAPE PLAYER-PATH! TAPE-MEMBER@ PLAYER-TAPE-MEMBER !
 PAD-UI-MEDIA ;

: BOOT-RESET ( -- ) PLAYER-RESET ;
