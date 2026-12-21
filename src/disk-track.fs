\ Transactional standard-2D D77 track replacement. FM7emu (MIT).
\ Input is a borrowed, decoded 16x256-byte track (e.g. WT-PARSE-TRACK).
\ No FDC state or source file is changed here. Mount candidate is VM-local.
: DISK-TRACK-LE32! ( value address -- )
 >R DUP $FF AND R@ C! 8 RSHIFT DUP $FF AND R@ 1+ C!
 8 RSHIFT DUP $FF AND R@ 2 + C! 8 RSHIFT R> 3 + C! ;
: DISK-TRACK-INPUT { data bytes track | sector number seen mask -- }
 track 0 80 WITHIN 0= IF D88-TRACK-ERROR THROW THEN
 bytes 4352 <> IF DISK-SIZE-ERROR THROW THEN
 0 TO seen
 16 0 DO
  data I 272 * + TO sector
  sector C@ track 2/ <> sector 1+ C@ track 1 AND <> OR
  sector 3 + C@ 1 <> OR sector 4 + D88-LE16@ 16 <> OR
  sector 14 + D88-LE16@ 256 <> OR sector 6 + C@ 0<> OR
  sector 8 + C@ 0<> OR IF D88-SECTOR-ERROR THROW THEN
  sector 7 + C@ DUP 0<> SWAP $10 <> AND IF D88-SECTOR-ERROR THROW THEN
  sector 2 + C@ TO number
  number 1 17 WITHIN 0= IF D88-SECTOR-ERROR THROW THEN
  1 number 1- LSHIFT TO mask
  seen mask AND IF D88-SECTOR-ERROR THROW THEN seen mask OR TO seen
 LOOP ;
: DISK-TRACK-SHARED? { track context | offset -- flag }
 track context D88-TRACK-OFFSET TO offset
 D88-TRACK-COUNT 0 DO
  I track <> IF I context D88-TRACK-OFFSET offset = IF TRUE UNLOOP EXIT THEN THEN
 LOOP FALSE ;
: DISK-TRACK-BUILD { data bytes track drive |
 state context original total image-base image-size start ending delta amount memory image offset -- }
 drive DISK-STATE TO state drive DISK-CONTEXT TO context
 state DISK>BUFFER + @ TO original state DISK>LENGTH + @ TO total
 context D88-IMAGE-ADDR original - TO image-base
 context D88-IMAGE-SIZE TO image-size
 track context D88-TRACK-OFFSET TO start
 start 0= IF image-size TO start start TO ending ELSE
  track context DISK-TRACK-SHARED? IF image-size TO start start TO ending ELSE
   track context D88-TRACK-LIMIT TO ending
  THEN
 THEN
 bytes ending start - - TO delta total delta + TO amount
 amount D88-HEADER-BYTES < amount DISK-MAX-BYTES > OR
 image-size delta + $FFFFFFFF > OR IF DISK-SIZE-ERROR THROW THEN
 state DISK-CANDIDATE DISK-DRIVE-BYTES MOVE
 0 DISK-CANDIDATE DISK>BUFFER + !
 amount ALLOCATE THROW TO memory
 memory DISK-CANDIDATE DISK>BUFFER + ! amount DISK-CANDIDATE DISK>LENGTH + !
 original memory image-base start + MOVE
 data memory image-base + start + bytes MOVE
 original image-base + ending + memory image-base + start + bytes +
 total image-base - ending - MOVE
 memory image-base + TO image
 image-size delta + image 28 + DISK-TRACK-LE32!
 D88-TRACK-COUNT 0 DO
  I context D88-TRACK-OFFSET TO offset
  I track = IF start TO offset ELSE
   offset start > IF offset delta + TO offset THEN
  THEN offset image 32 + I 4 * + DISK-TRACK-LE32!
 LOOP
 memory amount DISK-BUNDLE D88-PARSE-BUNDLE
 image image-size delta + DISK-CANDIDATE DISK>D88 + D88-PARSE-HEADER
 DISK-CANDIDATE DISK>D88 + D88-VALIDATE-SECTORS
 TRUE DISK-CANDIDATE DISK>DIRTY + ! ;
: DISK-REPLACE-TRACK { data bytes track drive | failure -- }
 drive DISK-CONTEXT DROP
 drive DISK-PROTECTED? IF DISK-PROTECTED-ERROR THROW THEN
 data bytes track DISK-TRACK-INPUT
 DISK-CANDIDATE-CLEAR
 data bytes track drive ['] DISK-TRACK-BUILD CATCH TO failure
 failure IF 2DROP 2DROP DISK-CANDIDATE-CLEAR failure THROW THEN
 drive DISK-DISCARD
 DISK-CANDIDATE drive DISK-STATE DISK-DRIVE-BYTES MOVE
 DISK-CANDIDATE DISK-DRIVE-BYTES ERASE ;
