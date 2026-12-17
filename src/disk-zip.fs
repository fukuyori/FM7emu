\ ZIP member reading, using Sigma's CRC-checked ZIP API (MIT).
\ Names are labels only: no archive path is ever extracted to the filesystem.
VARIABLE DISK-ARCHIVE VARIABLE DISK-ARCHIVE-COUNT
: DISK-SUFFIX? { name size suffix suffix-size -- flag }
 size suffix-size < IF FALSE EXIT THEN
 suffix-size 0 ?DO
  name size suffix-size - + I + C@ 32 OR suffix I + C@ 32 OR <>
  IF FALSE UNLOOP EXIT THEN LOOP TRUE ;
: DISK-ZIP-PATH? ( address length -- flag ) S" .zip" DISK-SUFFIX? ;
: DISK-IMAGE-PATH? ( address length -- flag )
 2DUP S" .d77" DISK-SUFFIX? >R S" .d88" DISK-SUFFIX? R> OR ;
: DISK-ARCHIVE-CLOSE ( -- )
 DISK-ARCHIVE @ IF DISK-ARCHIVE @ 0 DISK-ARCHIVE ! 0 DISK-ARCHIVE-COUNT ! ZIP-CLOSE THROW THEN ;
: DISK-ARCHIVE-SCAN ( -- )
 DISK-ARCHIVE @ ZIP-COUNT 0 ?DO
  I DISK-ARCHIVE @ ZIP-NAME DISK-IMAGE-PATH? IF 1 DISK-ARCHIVE-COUNT +! THEN LOOP ;
: DISK-ARCHIVE-OPEN { address length | failure -- count }
 DISK-ARCHIVE-CLOSE address length ZIP-OPEN THROW DISK-ARCHIVE !
 ['] DISK-ARCHIVE-SCAN CATCH TO failure
 failure IF DISK-ARCHIVE-CLOSE failure THROW THEN DISK-ARCHIVE-COUNT @ ;
: DISK-ARCHIVE-INDEX { ordinal | found -- index }
 ordinal 0< ordinal DISK-ARCHIVE-COUNT @ >= OR IF DISK-ZIP-MEMBER-ERROR THROW THEN
 0 TO found DISK-ARCHIVE @ ZIP-COUNT 0 ?DO
  I DISK-ARCHIVE @ ZIP-NAME DISK-IMAGE-PATH? IF
   found ordinal = IF I UNLOOP EXIT THEN found 1+ TO found THEN LOOP
 DISK-ZIP-MEMBER-ERROR THROW ;
: DISK-ARCHIVE-NAME ( ordinal -- address length ) DISK-ARCHIVE-INDEX DISK-ARCHIVE @ ZIP-NAME ;
: DISK-READ-ZIP-MEMBER { ordinal | selected amount memory actual -- }
 ordinal -1 = IF
  DISK-ARCHIVE-COUNT @ 1 > IF DISK-ZIP-CHOICE-ERROR THROW THEN 0 TO ordinal THEN
 ordinal DISK-ARCHIVE-INDEX TO selected
 selected DISK-ARCHIVE @ ZIP-SIZE TO amount
 amount D88-HEADER-BYTES < amount DISK-MAX-BYTES > OR IF DISK-SIZE-ERROR THROW THEN
 ordinal DISK-ARCHIVE-NAME DUP 2048 > IF 2DROP DISK-ZIP-MEMBER-ERROR THROW THEN
 DUP DISK-CANDIDATE DISK>MEMBER-LENGTH + ! DISK-CANDIDATE DISK>MEMBER-NAME + SWAP MOVE
 amount ALLOCATE THROW TO memory
 memory DISK-CANDIDATE DISK>BUFFER + ! amount DISK-CANDIDATE DISK>LENGTH + !
 memory amount selected DISK-ARCHIVE @ ZIP-READ THROW TO actual
 actual amount <> IF DISK-SIZE-ERROR THROW THEN
 TRUE DISK-CANDIDATE DISK>ZIP + ! ordinal DISK-CANDIDATE DISK>MEMBER + ! ;
: DISK-READ-SOURCE { address length ordinal | fid failure closing -- }
 address length DISK-ZIP-PATH? IF
  address length DISK-ARCHIVE-OPEN DROP
  ordinal ['] DISK-READ-ZIP-MEMBER CATCH TO failure
  failure IF DROP THEN ['] DISK-ARCHIVE-CLOSE CATCH TO closing
  failure IF failure THROW THEN closing THROW
 ELSE
  ordinal -1 <> IF DISK-ZIP-MEMBER-ERROR THROW THEN
  address length R/O BIN OPEN-FILE THROW TO fid
  fid ['] DISK-READ-CANDIDATE CATCH TO failure failure IF DROP THEN
  fid CLOSE-FILE TO closing failure IF failure THROW THEN closing THROW
 THEN ;
