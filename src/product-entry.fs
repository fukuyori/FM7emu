\ Standalone SAVESYS entry; the selected backend starts with fresh host resources. MIT.
INCLUDE src/player.fs
ALSO EXTENSION ALSO FM7
: FM7-PRODUCT-COMMAND ( -- ) ." FM7emu" ;
\ Private scratch space: resolving a Tcl resource must never change --roms.
CREATE FM7-PRODUCT-PATH 2048 ALLOT
\ cmd.exe can leave just a name in ARG 0. Select the first matching executable,
\ never a later directory merely because it happens to contain ROMs.
: FM7-EXE-IN { exe len dir n | buf -- prefix-length|-1 }
 n 1 > IF dir C@ 34 = dir n + 1- C@ 34 = AND IF
  dir 1+ TO dir n 2 - TO n
 THEN THEN
 n 0= n len + 5 + 2048 > OR IF -1 EXIT THEN
 FM7-PRODUCT-PATH TO buf
 dir buf n MOVE
 buf n + 1- C@ DUP 47 <> SWAP 92 <> AND IF
  47 buf n + C! n 1+ TO n
 THEN
 exe buf n + len MOVE
 exe len 46 SCAN NIP 0= IF
  S" .exe" buf n + len + SWAP MOVE len 4 + TO len
 THEN
 buf n len + FILE-STATUS NIP IF -1 ELSE n THEN ;
: FM7-GET-PATH ( -- addr len ) S" PATH" GETENV ;
: FM7-EXE-PREFIX { exe len | dirs count -- n }
 \ DIRNAME only handles forward slashes in Sigma 0.15.10.
 exe len 47 SCAN-BACK NIP exe len 92 SCAN-BACK NIP MAX ?DUP IF
  DUP 2000 > IF ROM-PATH-ERROR THROW THEN
  exe FM7-PRODUCT-PATH 2 PICK MOVE EXIT
 THEN
 exe len S" ." FM7-EXE-IN DUP 0>= IF EXIT THEN DROP
 ['] FM7-GET-PATH CATCH ?DUP IF
  DUP -18 <> IF THROW THEN DROP
  ." PATH is too long for Sigma. Run FM7emu.exe by full path or specify --roms DIR." CR
  ROM-PATH-ERROR THROW
 THEN
 TO count TO dirs
 BEGIN count WHILE
  exe len dirs count 59 $SPLIT TO count TO dirs FM7-EXE-IN
  DUP 0>= IF EXIT THEN DROP
 REPEAT
 ." Cannot locate FM7emu.exe. Run it by full path or specify --roms DIR." CR
 ROM-PATH-ERROR THROW ;
: FM7-EXE-JOIN { suffix size exe len -- addr n }
 exe len FM7-EXE-PREFIX { prefix }
 prefix size + 2000 > IF ROM-PATH-ERROR THROW THEN
 suffix FM7-PRODUCT-PATH prefix + size MOVE
 FM7-PRODUCT-PATH prefix size + ;
: FM7-PRODUCT-RESOURCE ( suffix size -- addr len ) 0 ARG FM7-EXE-JOIN ;
: FM7-PRODUCT-ROM-DIR ( -- addr len ) PLAYER-ROM-DEFAULT FM7-PRODUCT-RESOURCE ;
: FM7-PRODUCT-ENTRY ( -- )
 TRUE PLAYER-STANDALONE !
 ['] FM7-PRODUCT-ROM-DIR IS PLAYER-DEFAULT-ROM-DIR
 ['] FM7-PRODUCT-RESOURCE IS DISK-TK-RESOURCE
 ['] FM7-PRODUCT-COMMAND IS PLAYER-COMMAND FM7-START BYE ;
PREVIOUS PREVIOUS
' FM7-PRODUCT-ENTRY APP-ENTRY!
