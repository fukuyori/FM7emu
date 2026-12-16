\ Runs W. Schwotzer's 6809 cputest (assembled into build/cputest by tools/cputest_prep.py and lwasm)
\ on the main CPU, with tools/flexstub.asm in place of FLEX. FM7emu (MIT).
\ Usage from the project root: sigma tools/cputest.fs
INCLUDE src/fm7.fs
ALSO FM7 DEFINITIONS
BASE @ DECIMAL
VARIABLE STOPPED VARIABLE NUMBER-HIGH
CREATE OUT 4096 ALLOT VARIABLE #OUT
: OUT-C ( c -- ) #OUT @ 4096 < IF OUT #OUT @ + C! 1 #OUT +! ELSE DROP THEN ;
: OUT-S ( a n -- ) 0 ?DO DUP I + C@ OUT-C LOOP DROP ;
: TEST-WRITE ( byte address -- )
 CASE $FF00 OF DUP EMIT OUT-C ENDOF
  $FF01 OF DROP TRUE STOPPED ! STOP-RUN ENDOF
  $FF02 OF NUMBER-HIGH ! ENDOF
  $FF03 OF NUMBER-HIGH @ 8 LSHIFT OR 0 <# #S #> 2DUP TYPE OUT-S ENDOF
  NIP ENDCASE ;
\ ---- S-records
CREATE LINE 600 ALLOT
: HEX2 ( a -- n ) 2 0 0 2SWAP BASE @ >R HEX >NUMBER R> BASE ! 2DROP DROP ;
: S1 ( a n -- ) \ one line; only S1 data records are loaded
 DROP DUP C@ [CHAR] S <> IF DROP EXIT THEN DUP 1+ C@ [CHAR] 1 <> IF DROP EXIT THEN
 DUP 2 + HEX2 3 - >R DUP 4 + HEX2 8 LSHIFT OVER 6 + HEX2 OR ( a address )
 R> 0 ?DO OVER 8 + I 2* + HEX2 OVER I + 65535 AND WRITE LOOP 2DROP ;
: LOAD-S19 ( a n -- )
 R/O OPEN-FILE THROW >R
 BEGIN LINE 600 R@ READ-LINE THROW WHILE LINE SWAP S1 REPEAT DROP R> CLOSE-FILE THROW ;
: RUN-CPUTEST ( -- )
 S" build/cputest/flexstub.s19" LOAD-S19 S" build/cputest/cputest.s19" LOAD-S19
 $FF 1 MAP-IO ['] TEST-WRITE IO-WRITE-XT !
 $8100 R.PC ! $7F00 R.S ! 0 R.DP ! 0 STOPPED !
 BEGIN CYCLES @ 100000 + RUN-UNTIL STOPPED @ CYCLES @ 200000000 > OR UNTIL
 CR ." cycles " CYCLES @ . CR
 OUT #OUT @ S" All Tests succeded" SEARCH NIP NIP
 IF ." CPUTEST OK" CR BYE THEN ." CPUTEST FAILED" CR TRUE ABORT" cputest failed" ;
BASE !
' RUN-CPUTEST CATCH ?DUP IF ." error " . ." PC " R.PC @ HEX . DECIMAL CR TRUE ABORT" cputest stopped" THEN
