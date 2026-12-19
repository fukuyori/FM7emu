\ Single-owner CPU-side phase counting experiment; not connected to the player. MIT.
\ Counts native ticks without invoking FM operators or SSG clocks.
\ The workspace/helpers are private to this non-reentrant experiment.
[UNDEFINED] FM7 [IF] INCLUDE src/fm7.fs [THEN]
BASE @ DECIMAL
ALSO FM7 DEFINITIONS ALSO PC88-TIME ALSO PC88-OPN-PHASE
CREATE CPU-PHASE-WORK /OPH ALLOT
: CPU-PHASE-COPY-IN { phase -- }
 \ Reject all overlapping callers before reading their component marker.
 phase CPU-PHASE-WORK U< IF CPU-PHASE-WORK phase -
 ELSE phase CPU-PHASE-WORK - THEN
 /OPH U< IF OPH-STATE-ERROR THROW THEN
 phase OPH-CHECK DROP phase CPU-PHASE-WORK /OPH MOVE
 CPU-PHASE-WORK CPU-PHASE-WORK OPH>MARK + ! ;
: CPU-PHASE-COMMIT { phase -- }
 CPU-PHASE-WORK CELL+ phase CELL+ /OPH CELL- MOVE ;
: CPU-PHASE-ADVANCE-WORK { at -- }
 at CPU-PHASE-WORK OPH-TIME-CHECK
 \ OPH-BEFORE rejects the already-consumed sample boundary; repeated sync is legal.
 at CPU-PHASE-WORK OPH>NEXT-GRID + @ 4 - = IF EXIT THEN
 at CPU-PHASE-WORK OPH-BEFORE
 at CPU-PHASE-WORK OPH>NEXT-GRID + @ = IF
  at CPU-PHASE-WORK OPH-SAMPLE DROP
 THEN ;
: CPU-PHASE-TO { at phase -- }
 phase CPU-PHASE-COPY-IN at CPU-PHASE-ADVANCE-WORK phase CPU-PHASE-COMMIT ;
: CPU-PHASE-SCALE! { scale at phase -- }
 \ FM bus semantics: consume the old-scale grid through at, then change scale.
 \ This is not a general replacement for OPH-SCALE! before an unconsumed sample.
 phase CPU-PHASE-COPY-IN scale OPH-SCALE-CHECK
 at CPU-PHASE-ADVANCE-WORK
 at CPU-PHASE-WORK OPH>NEXT-GRID + @ 4 - = IF
  scale at CPU-PHASE-WORK OPH-SCALE-AFTER!
 ELSE scale at CPU-PHASE-WORK OPH-SCALE! THEN
 phase CPU-PHASE-COMMIT ;
PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
BASE !
