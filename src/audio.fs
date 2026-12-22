\ FM7emu host PCM output (MIT). Queue management follows C64emu src/audio.fs (MIT).
\ The synthesizer runs while muted/headless; only the host device is omitted.
CREATE AUDIO-SILENCE 4800 2* ALLOT AUDIO-SILENCE 4800 2* ERASE
\ Start the stream with its silence prefix and first PCM chunk in one write.
CREATE AUDIO-PRIME 8896 2* ALLOT VARIABLE AUDIO-PRIME-LEFT
VARIABLE AUDIO-HANDLE VARIABLE AUDIO-GAPS VARIABLE AUDIO-LOST
: AUDIO-FILL ( -- ) AUDIO-SILENCE 4800 AUDIO-HANDLE @ PCM-WRITE THROW DROP ;
: AUDIO-OPEN ( -- )
 PLAYER-MUTED @ PLAYER-HEADLESS @ OR PLAYER-TAPE-FAST-ACTIVE @ OR IF EXIT THEN
 48000 1 16384 PCM-OPEN THROW AUDIO-HANDLE ! 4800 AUDIO-PRIME-LEFT ! ;
: AUDIO-CLOSE ( -- ) 0 AUDIO-PRIME-LEFT !
 AUDIO-HANDLE @ ?DUP IF PCM-CLOSE DROP 0 AUDIO-HANDLE ! THEN ;
-9412 CONSTANT AUDIO-DRAIN-ERROR
: AUDIO-DRAIN ( -- )
 AUDIO-HANDLE @ ?DUP IF
  >R 1 2000 R> PCM-STOP THROW 0= IF AUDIO-DRAIN-ERROR THROW THEN
 THEN ;
: AUDIO-PRIME-WRITE { samples count | prefix accepted -- }
 AUDIO-PRIME-LEFT @ TO prefix
 AUDIO-PRIME prefix 2* ERASE samples AUDIO-PRIME prefix 2* + count 2* MOVE
 AUDIO-PRIME prefix count + AUDIO-HANDLE @ PCM-WRITE THROW TO accepted
 prefix accepted - 0 MAX AUDIO-PRIME-LEFT !
 count accepted prefix - 0 MAX count MIN - AUDIO-LOST +! ;
: AUDIO-PRIME-FILL ( -- )
 AUDIO-SILENCE AUDIO-PRIME-LEFT @ AUDIO-HANDLE @ PCM-WRITE THROW
 AUDIO-PRIME-LEFT @ SWAP - 0 MAX AUDIO-PRIME-LEFT ! ;
: AUDIO-WRITE { samples count | queued -- }
 AUDIO-HANDLE @ 0= IF EXIT THEN
 AUDIO-PRIME-LEFT @ IF
  count 0= IF EXIT THEN
  count 1 4097 WITHIN IF samples count AUDIO-PRIME-WRITE EXIT THEN
  \ Larger chunks retain the separate-write path without copying past PRIME.
  AUDIO-PRIME-FILL
  AUDIO-PRIME-LEFT @ IF count AUDIO-LOST +! EXIT THEN
 THEN
 AUDIO-HANDLE @ PCM-QUEUED THROW TO queued
 queued 0= IF 1 AUDIO-GAPS +! AUDIO-FILL THEN
 count IF
  queued 4000 < count 4095 < AND IF
   samples count 1- 2* + W@ samples count 2* + W! count 1+ TO count
  THEN
  queued 5600 > IF count 1- TO count THEN
 THEN
 queued 9600 > IF count AUDIO-LOST +! EXIT THEN
 samples count AUDIO-HANDLE @ PCM-WRITE THROW count SWAP - AUDIO-LOST +! ;
' AUDIO-WRITE IS SYNTH-SINK
