\ FM7emu host PCM output (MIT). Queue management follows C64emu src/audio.fs (MIT).
\ The synthesizer runs while muted/headless; only the host device is omitted.
CREATE AUDIO-SILENCE 4800 2* ALLOT AUDIO-SILENCE 4800 2* ERASE
VARIABLE AUDIO-HANDLE VARIABLE AUDIO-GAPS VARIABLE AUDIO-LOST
: AUDIO-FILL ( -- ) AUDIO-SILENCE 4800 AUDIO-HANDLE @ PCM-WRITE THROW DROP ;
: AUDIO-OPEN ( -- )
 PLAYER-MUTED @ PLAYER-HEADLESS @ OR IF EXIT THEN
 48000 1 16384 PCM-OPEN THROW AUDIO-HANDLE ! AUDIO-FILL ;
: AUDIO-CLOSE ( -- )
 AUDIO-HANDLE @ ?DUP IF PCM-CLOSE DROP 0 AUDIO-HANDLE ! THEN ;
: AUDIO-WRITE { samples count | queued -- }
 AUDIO-HANDLE @ 0= IF EXIT THEN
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
