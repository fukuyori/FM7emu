\ Bounded little-endian framing for the persistent-process prototype. MIT.
[UNDEFINED] PW-MAGIC [IF]
32 CONSTANT PW-HEADER-BYTES
131072 CONSTANT PW-MAX-PAYLOAD
$31425346 CONSTANT PW-MAGIC
1 CONSTANT PW-VERSION
: PW-U32@ { address -- value }
 address C@ address 1+ C@ 8 LSHIFT OR
 address 2 + C@ 16 LSHIFT OR address 3 + C@ 24 LSHIFT OR ;
: PW-U32! { value address -- }
 value 255 AND address C! value 8 RSHIFT 255 AND address 1+ C!
 value 16 RSHIFT 255 AND address 2 + C!
 value 24 RSHIFT 255 AND address 3 + C! ;
: PW-HEADER! { op sequence generation tick bytes header -- }
 PW-MAGIC header PW-U32! PW-VERSION header 4 + PW-U32!
 op header 8 + PW-U32! sequence header 12 + PW-U32!
 generation header 16 + PW-U32! tick header 20 + PW-U32!
 bytes header 24 + PW-U32! 0 header 28 + PW-U32! ;
: PW-VALID? { header -- flag }
 header PW-U32@ PW-MAGIC = header 4 + PW-U32@ PW-VERSION = AND
 header 8 + PW-U32@ 1 6 WITHIN AND
 header 24 + PW-U32@ PW-MAX-PAYLOAD <= AND
 header 28 + PW-U32@ 0= AND
 header 8 + PW-U32@ 2 <> header 24 + PW-U32@ 0= OR AND ;
[THEN]
