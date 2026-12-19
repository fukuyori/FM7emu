\ Exact-byte standard-stream contract probe, not a persistent audio child. MIT.
CREATE PS-BYTES 256 ALLOT
: PS-ECHO { | received sent accepted -- }
 0 TO received
 BEGIN received 256 < WHILE
  PS-BYTES received + 256 received - STDIN READ-FILE THROW
  DUP 0= ABORT" early input EOF" received + TO received
 REPEAT
 [DEFINED] PS-AVAILABLE [IF]
  0 TO sent
  BEGIN sent 256 < WHILE
   PS-BYTES sent + 256 sent - STDOUT WRITE-AVAILABLE THROW TO accepted
   accepted sent + TO sent
  REPEAT
 [ELSE]
  PS-BYTES 256 STDOUT WRITE-FILE THROW
 [THEN]
 STDOUT FLUSH-FILE THROW ;
PS-ECHO BYE
