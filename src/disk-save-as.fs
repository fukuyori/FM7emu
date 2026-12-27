\ Detach a read-only ZIP member to a new raw image before allowing writes (MIT).
VARIABLE DISK-AS-BUFFER VARIABLE DISK-AS-OWNED
CREATE DISK-AS-PATH 2048 ALLOT VARIABLE DISK-AS-LENGTH
: DISK-AS-WRITE { drive | fid failure -- }
 \ Recheck after allocation/copy; standard CREATE-FILE still has no exclusive-create mode.
 DISK-AS-PATH DISK-AS-LENGTH @ FILE-STATUS NIP 0= IF DISK-EXISTS-ERROR THROW THEN
 DISK-AS-PATH DISK-AS-LENGTH @ W/O BIN CREATE-FILE THROW TO fid
 TRUE DISK-AS-OWNED !
 DISK-AS-BUFFER @ drive DISK-STATE DISK>LENGTH + @ fid WRITE-FILE TO failure
 failure 0= IF fid FLUSH-FILE TO failure THEN
 fid CLOSE-FILE failure IF DROP failure THROW ELSE THROW THEN ;
: DISK-SAVE-AS { drive destination length | state memory bytes protection-offset failure -- }
 drive DISK-2DD? IF DISK-PROTECTED-ERROR THROW THEN
 drive DISK-ZIP? 0= IF DISK-ZIP-SAVE-ERROR THROW THEN
 length 1 1901 WITHIN 0= IF DISK-PATH-ERROR THROW THEN
 length 0 ?DO destination I + C@ 0= IF DISK-PATH-ERROR THROW THEN LOOP
 destination length DISK-IMAGE-PATH? 0= IF DISK-PATH-ERROR THROW THEN
 destination length FILE-STATUS NIP 0= IF DISK-EXISTS-ERROR THROW THEN
 destination DISK-AS-PATH length MOVE length DISK-AS-LENGTH !
 drive DISK-STATE TO state state DISK>BUFFER + @ TO memory state DISK>LENGTH + @ TO bytes
 drive DISK-CONTEXT D88-IMAGE-ADDR memory - 26 + TO protection-offset
 bytes ALLOCATE THROW DISK-AS-BUFFER ! memory DISK-AS-BUFFER @ bytes MOVE
 0 DISK-AS-BUFFER @ protection-offset + C!
 FALSE DISK-AS-OWNED ! drive ['] DISK-AS-WRITE CATCH TO failure
 failure IF DROP THEN
 DISK-AS-BUFFER @ FREE DROP 0 DISK-AS-BUFFER !
 failure IF DISK-AS-OWNED @ IF DISK-AS-PATH DISK-AS-LENGTH @ DELETE-FILE DROP THEN failure THROW THEN
 0 memory protection-offset + C! 0 drive DISK-CONTEXT D88>PROTECT + !
 DISK-AS-PATH state DISK>PATH + length MOVE length state DISK>PATH-LENGTH + !
 FALSE state DISK>ZIP + ! 0 state DISK>MEMBER-LENGTH + !
 TRUE state DISK>WRITE + ! FALSE state DISK>DIRTY + !
 0 memory bytes CRC32 state DISK>CRC + ! bytes state DISK>SOURCE-LENGTH + ! ;
