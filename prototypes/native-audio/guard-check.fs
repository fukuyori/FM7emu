\ Native ownership checks at renderer entry and external sink boundaries. MIT.
INCLUDE tests/check.fs
ALSO AUDIO ALSO FM7 DEFINITIONS
: NG-RESET ( -- ) TRUE FM-CARD-PRESENT ! FM7-POWER ['] 2DROP IS SYNTH-SINK ;
: NG-TO ( -- ) 100 SYNTH-TO ;
: NG-CLOSE-SINK ( address frames -- ) 2DROP FM-CARD-CLOSE ;
\ A stale handle must be rejected before synthesis state is consumed.
NG-RESET NC-HANDLE @ SND-CHIP-DESTROY THROW
T{ ' NG-TO CATCH SYNTH-INDEX @ NC-CONSUMED @ NS-COUNT @ -> -521 0 0 0 }T
0 NC-HANDLE !
\ A callback destroying its owner must be observed before the next pair.
NG-RESET 4096 SYNTH-COUNT ! ' NG-CLOSE-SINK IS SYNTH-SINK
T{ ' NG-TO CATCH NC-CONSUMED @ NS-COUNT @ -> -521 0 2 }T
\ Invalid ring indices/counts must not reach native output writes or reads.
NG-RESET -1 NC-HEAD !
T{ ' NG-TO CATCH SYNTH-INDEX @ -> NC-STATE-ERROR 0 }T
NG-RESET -1 NC-COUNT !
T{ ' NG-TO CATCH SYNTH-INDEX @ -> NC-STATE-ERROR 0 }T
NG-RESET 8192 NS-HEAD !
T{ ' NG-TO CATCH NC-HANDLE @ SND-CHIP-TIME THROW -> NC-STATE-ERROR 0 }T
NG-RESET 4097 SYNTH-COUNT !
T{ ' NG-TO CATCH SYNTH-INDEX @ -> NC-STATE-ERROR 0 }T
\ With the card disabled, its closed/corrupt unused context is not read.
NG-RESET FM-CARD-CLOSE FALSE FM-CARD-PRESENT ! -1 NC-HEAD !
T{ ' NG-TO CATCH SYNTH-INDEX @ SYNTH-COUNT @ -> 0 2 2 }T
NG-RESET FM-CARD-CLOSE
T{ DEPTH -> 0 }T
CHECK-DONE
