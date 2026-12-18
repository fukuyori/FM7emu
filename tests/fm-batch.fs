\ Renderer batching must preserve public exceptions and callback boundaries. MIT.
\ Expected partial updates were also checked against baseline b9530633.
INCLUDE tests/check.fs
ALSO FM7 DEFINITIONS
: MB-RESET ( -- ) TRUE FM-CARD-PRESENT ! ['] 2DROP IS SYNTH-SINK FM7-POWER ;
: MB-ZERO ( -- ) 0 SYNTH-TO ;
: MB-100 ( -- ) 100 SYNTH-TO ;
: MB-200 ( -- ) 200 SYNTH-TO ;
\ A zero-sample request used to leave malformed unused contexts untouched.
MB-RESET 0 FM-CARD-OPN !
T{ ' MB-ZERO CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> 0 0 0 }T
\ Card time may legitimately be ahead of the next PCM sampling point.
\ Even when CARD-TO returns early, the public sample guard must still run.
MB-RESET 100 FM-CARD-TO 0 FM-CARD-OPN !
T{ ' MB-100 CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> -9010 0 0 }T
\ The original renderer advances the base PSG/DC before the card sample check;
\ moving the first public guard ahead of that work would change partial state.
MB-RESET $3F YM-REGS 7 CELLS + !
15 YM-REGS 8 CELLS + ! 15 YM-REGS 9 CELLS + ! 15 YM-REGS 10 CELLS + !
100 FM-CARD-TO 0 FM-CARD-OPN !
T{ ' MB-100 CATCH SYNTH-DC @ 0> SYNTH-INDEX @ SYNTH-COUNT @ -> -9010 TRUE 0 0 }T
\ An invalid phase is not examined while early samples precede card time.
\ It is rejected only when the third sample reaches/advances that time.
MB-RESET 100 FM-CARD-TO 0 FM-CARD-PHASE !
T{ ' MB-200 CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> -9141 2 2 }T
\ Disabled card contexts remain unobserved by the audio renderer.
MB-RESET FALSE FM-CARD-PRESENT ! 0 FM-CARD-OPN ! 0 FM-CARD-PHASE !
T{ ' MB-200 CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> 0 4 4 }T
\ Crossing a full buffer calls an external sink. Its mutation must be visible
\ to the next sample, rather than hidden by a validation cached for the batch.
: MB-CORRUPT-SINK ( address frames -- ) 2DROP 0 FM-CARD-OPN ! ;
MB-RESET ' MB-CORRUPT-SINK IS SYNTH-SINK 4096 SYNTH-COUNT !
T{ ' MB-100 CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> -9010 1 1 }T
VARIABLE MB-FLUSHES VARIABLE MB-FRAMES
: MB-COUNT-SINK ( address frames -- )
 MB-FRAMES +! DROP 1 MB-FLUSHES +! ;
MB-RESET ' MB-COUNT-SINK IS SYNTH-SINK
0 MB-FLUSHES ! 0 MB-FRAMES ! 4095 SYNTH-COUNT !
50 SYNTH-TO
T{ MB-FLUSHES @ SYNTH-INDEX @ SYNTH-COUNT @ -> 0 1 4096 }T
100 SYNTH-TO
T{ MB-FLUSHES @ MB-FRAMES @ SYNTH-INDEX @ SYNTH-COUNT @ -> 1 4096 2 1 }T
MB-RESET
T{ DEPTH -> 0 }T
CHECK-DONE
