\ Bounded standard-2D MFM WRITE TRACK decoder. FM7emu (MIT).
\ Input is MPU tokens, not decoded disk bytes. No media or FDC state is changed.
-4680 CONSTANT WT-PARSE-FORMAT-ERROR
-4681 CONSTANT WT-PARSE-LENGTH-ERROR
-4682 CONSTANT WT-PARSE-STATE-ERROR
6250 CONSTANT WT-PARSE-SLOTS
16 272 * CONSTANT WT-PARSE-TRACK-BYTES
0 CONSTANT WT>VALID
1 CELLS CONSTANT WT>INPUT
2 CELLS CONSTANT WT>LENGTH
3 CELLS CONSTANT WT>POS
4 CELLS CONSTANT WT>SLOTS
5 CELLS CONSTANT WT>CYLINDER
6 CELLS CONSTANT WT>SIDE
7 CELLS CONSTANT WT>COUNT
8 CELLS CONSTANT WT>SEEN
9 CELLS CONSTANT WT>PENDING
10 CELLS CONSTANT WT>IAM
11 CELLS CONSTANT WT>TRACK
WT>TRACK WT-PARSE-TRACK-BYTES + CONSTANT WT-PARSE-CONTEXT-BYTES
: WT-PARSE-RESET ( context -- ) WT-PARSE-CONTEXT-BYTES ERASE ;
: WT-PARSE-NEXT { context | octet slots -- octet }
 context WT>POS + @ context WT>LENGTH + @ >= IF WT-PARSE-FORMAT-ERROR THROW THEN
 context WT>INPUT + @ context WT>POS + @ + C@ TO octet
 context WT>SLOTS + @ octet $F7 = IF 2 ELSE 1 THEN + TO slots
 slots WT-PARSE-SLOTS > IF WT-PARSE-LENGTH-ERROR THROW THEN
 slots context WT>SLOTS + ! 1 context WT>POS + +! octet ;
: WT-PARSE-EXPECT ( context octet -- )
 SWAP WT-PARSE-NEXT <> IF WT-PARSE-FORMAT-ERROR THROW THEN ;
: WT-PARSE-LITERAL ( context -- octet )
 WT-PARSE-NEXT DUP $F5 $F8 WITHIN IF DROP WT-PARSE-FORMAT-ERROR THROW THEN ;
: WT-PARSE-MARK { context | octet -- mark|0 }
 BEGIN context WT>POS + @ context WT>LENGTH + @ < WHILE
  context WT-PARSE-NEXT TO octet
  octet $F5 = IF
   context $F5 WT-PARSE-EXPECT context $F5 WT-PARSE-EXPECT
   context WT-PARSE-NEXT DUP $FE = OVER $FB = OR OVER $F8 = OR 0=
   IF DROP WT-PARSE-FORMAT-ERROR THROW THEN EXIT
  THEN
  octet $F6 = IF
   context WT>IAM + @ context WT>COUNT + @ OR context WT>PENDING + @ OR
   IF WT-PARSE-FORMAT-ERROR THROW THEN
   context $F6 WT-PARSE-EXPECT context $F6 WT-PARSE-EXPECT context $FC WT-PARSE-EXPECT
   TRUE context WT>IAM + !
  THEN
  octet $F7 = IF WT-PARSE-FORMAT-ERROR THROW THEN
 REPEAT 0 ;
: WT-PARSE-SECTOR ( context -- address )
 DUP WT>COUNT + @ 272 * SWAP WT>TRACK + + ;
: WT-PARSE-ID { context | sector r mask -- }
 context WT>PENDING + @ context WT>COUNT + @ 16 >= OR
 IF WT-PARSE-FORMAT-ERROR THROW THEN
 context WT-PARSE-SECTOR TO sector
 4 0 DO context WT-PARSE-LITERAL sector I + C! LOOP
 context $F7 WT-PARSE-EXPECT
 sector C@ context WT>CYLINDER + @ <>
 sector 1+ C@ context WT>SIDE + @ <> OR
 sector 3 + C@ 1 <> OR IF WT-PARSE-FORMAT-ERROR THROW THEN
 sector 2 + C@ TO r r 1 17 WITHIN 0= IF WT-PARSE-FORMAT-ERROR THROW THEN
 1 r 1- LSHIFT TO mask
 context WT>SEEN + @ mask AND IF WT-PARSE-FORMAT-ERROR THROW THEN
 mask context WT>SEEN + DUP @ ROT OR SWAP !
 16 sector 4 + C! 1 sector 15 + C!
 TRUE context WT>PENDING + ! ;
: WT-PARSE-DATA { mark context | sector -- }
 context WT>PENDING + @ 0= IF WT-PARSE-FORMAT-ERROR THROW THEN
 context WT-PARSE-SECTOR TO sector
 mark $F8 = IF $10 ELSE 0 THEN sector 7 + C!
 256 0 DO context WT-PARSE-LITERAL sector 16 + I + C! LOOP
 context $F7 WT-PARSE-EXPECT
 FALSE context WT>PENDING + ! 1 context WT>COUNT + +! ;
: WT-PARSE-SCAN { context | mark -- }
 context WT>LENGTH + @ 1 WT-PARSE-SLOTS 1+ WITHIN 0=
 IF WT-PARSE-LENGTH-ERROR THROW THEN
 context WT>CYLINDER + @ 0 40 WITHIN
 context WT>SIDE + @ 0 2 WITHIN AND 0= IF WT-PARSE-FORMAT-ERROR THROW THEN
 BEGIN context WT-PARSE-MARK DUP TO mark WHILE
  mark $FE = IF context WT-PARSE-ID ELSE mark context WT-PARSE-DATA THEN
 REPEAT
 context WT>COUNT + @ 16 <> context WT>PENDING + @ OR
 context WT>SEEN + @ $FFFF <> OR IF WT-PARSE-FORMAT-ERROR THROW THEN
 context WT>SLOTS + @ WT-PARSE-SLOTS <> IF WT-PARSE-LENGTH-ERROR THROW THEN ;
: WT-PARSE { input length cylinder side context | failure -- error|0 }
 \ Input and context must be disjoint; output is owned by context until next parse.
 context WT-PARSE-RESET
 input context WT>INPUT + ! length context WT>LENGTH + !
 cylinder context WT>CYLINDER + ! side context WT>SIDE + !
 context ['] WT-PARSE-SCAN CATCH TO failure
 failure IF DROP context WT-PARSE-RESET ELSE TRUE context WT>VALID + ! THEN failure ;
: WT-PARSE-TRACK ( context -- address bytes )
 DUP WT>VALID + @ 0= IF DROP WT-PARSE-STATE-ERROR THROW THEN
 WT>TRACK + WT-PARSE-TRACK-BYTES ;
