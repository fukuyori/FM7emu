\ Private PCM acceptance trace; included before private src/audio.fs. MIT.
\ UTIME is Unix microseconds; capture packets separately retain QPC and UTC.
1048576 CONSTANT LC-MAX-FRAMES
1024 CONSTANT LC-MAX-WRITES
CREATE LC-PCM LC-MAX-FRAMES 2* ALLOT
CREATE LC-ROWS LC-MAX-WRITES 9 * CELLS ALLOT
VARIABLE LC-FRAMES VARIABLE LC-WRITES
: LC-PCM-WRITE { address frames handle | row started accepted code queued unders -- accepted ior }
 LC-WRITES @ LC-MAX-WRITES >= ABORT" PCM write trace full"
 handle SND-PCM-QUEUED THROW TO queued handle SND-PCM-UNDERRUNS THROW TO unders
 UTIME DROP TO started address frames handle SND-PCM-WRITE TO code TO accepted
 LC-ROWS LC-WRITES @ 9 * CELLS + TO row
 started row ! UTIME DROP row CELL+ ! frames row 2 CELLS + !
 accepted row 3 CELLS + ! code row 4 CELLS + ! queued row 5 CELLS + !
 unders row 6 CELLS + ! LC-FRAMES @ row 7 CELLS + ! handle row 8 CELLS + !
 accepted 0< accepted frames > OR ABORT" invalid PCM accepted count"
 LC-FRAMES @ accepted + LC-MAX-FRAMES > ABORT" accepted PCM trace full"
 address LC-PCM LC-FRAMES @ 2* + accepted 2* MOVE
 accepted LC-FRAMES +! 1 LC-WRITES +! accepted code ;
: LC-DUMP { | fid -- }
 S" build/accepted.pcm" W/O BIN CREATE-FILE THROW TO fid
 LC-PCM LC-FRAMES @ 2* fid WRITE-FILE THROW fid CLOSE-FILE THROW
 ." PCM-WRITES-BEGIN" CR
 ." start_us,end_us,requested,accepted,ior,queued,underruns,pcm_frame,handle" CR
 LC-WRITES @ 0 DO 9 0 DO LC-ROWS J 9 * I + CELLS + @ .
  I 8 < IF ." ," THEN LOOP CR LOOP
 ." PCM-WRITES-END frames=" LC-FRAMES @ . CR ;
