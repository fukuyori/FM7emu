\ Caller owns the native chip for one player invocation, including failures. MIT.
: NATIVE-FM7-MAIN ( -- )
 ['] FM7-START CATCH >R ['] FM-CARD-CLOSE CATCH
 R> DUP IF NIP ELSE DROP THEN THROW ;
