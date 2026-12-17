\ Optional first-level Kanji ROM row port (MIT), independently implemented.
\ FD20/21 latch a 16-bit row address; FD22/23 read its left/right eight pixels.
\ Each glyph has 16 rows. Reads do not increment the address.
\ Facts: 7032AltROMs 7t_deffn.inc and the FM-7 port map; no emulator code copied.
: KANJI-RESET ( -- ) 0 KANJI-ADDRESS ! ;
: KANJI-READ ( port -- byte )
 KANJI-PRESENT @ 0= IF DROP $FF EXIT THEN
 CASE
  $FD22 OF KANJI-ROM KANJI-ADDRESS @ 2* + C@ ENDOF
  $FD23 OF KANJI-ROM KANJI-ADDRESS @ 2* 1+ + C@ ENDOF
  $FF SWAP
 ENDCASE ;
: KANJI-WRITE { octet port -- }
 port CASE
  $FD20 OF KANJI-ADDRESS @ $FF AND octet $FF AND 8 LSHIFT OR KANJI-ADDRESS ! ENDOF
  $FD21 OF KANJI-ADDRESS @ $FF00 AND octet $FF AND OR KANJI-ADDRESS ! ENDOF
 ENDCASE ;
