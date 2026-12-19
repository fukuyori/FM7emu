\ Compare identical, finite prepared states. No ROMs/windows/audio devices. MIT.
\ Worker timing includes encode, admission, VM creation, result copy and decode.
TRUE CONSTANT AT-LIBRARY
INCLUDE tests/audio-task-prototype.fs
CREATE AB-SEED PT-STATE-BYTES ALLOT
VARIABLE AB-BASE VARIABLE AB-KERNEL VARIABLE AB-TASK VARIABLE AB-SNAPSHOT-US
VARIABLE AB-REQUEST VARIABLE AB-SUBMIT VARIABLE AB-WAIT VARIABLE AB-DECODE
: AB-BASELINE { | started -- }
 AB-SEED PT-DECODE UTIME DROP TO started
 AT-TARGET @ SYNTH-TO
 UTIME DROP started - AB-BASE !
 AT-EXPECTED PT-ENCODE ;
: AB-KERNEL-ONLY { | started -- }
 AB-SEED PT-DECODE UTIME DROP TO started
 AT-TARGET @ PT-RENDER
 UTIME DROP started - AB-KERNEL !
 AT-ACTUAL PT-ENCODE AT-EXPECTED AT-ACTUAL PT-STATE-BYTES AT-EQUAL ;
: AB-WORKER { | started phase-start job -- }
 AB-SEED PT-DECODE UTIME DROP TO started
 AT-TARGET @ 99 7 AT-INPUT PT-REQUEST
 UTIME DROP DUP TO phase-start started - AB-REQUEST !
 AT-SNAPSHOT @ S" PT-WORK" AT-INPUT PT-PACKET-BYTES TASK-G1 0 TASK-SUBMIT THROW TO job
 UTIME DROP DUP phase-start - AB-SUBMIT ! TO phase-start
 job AT-WAIT-RESULT
 UTIME DROP DUP phase-start - AB-WAIT ! TO phase-start
 AT-OUTPUT PT-HEADER-BYTES + PT-DECODE
 UTIME DROP DUP phase-start - AB-DECODE ! started - AB-TASK !
 AT-OUTPUT 7 CELLS + @ 0= AT-CHECK
 AT-EXPECTED AT-OUTPUT PT-HEADER-BYTES + PT-STATE-BYTES AT-EQUAL ;
: AB-RUN { | started -- }
 7 6 15 1 AT-FIXTURE AB-SEED PT-ENCODE
 UTIME DROP TO started TASK-SNAPSHOT THROW AT-SNAPSHOT !
 UTIME DROP started - AB-SNAPSHOT-US !
 \ One warm-up per path, outside reported measurements.
 AB-BASELINE AB-KERNEL-ONLY AB-WORKER
 ." iteration,baseline_us,kernel_us,worker_total_us,request_us,submit_us,wait_result_release_us,decode_us" CR
 40 0 DO
  I 1 AND IF
   \ Baseline result is unchanged, so the previous reference remains valid.
   AB-WORKER AB-KERNEL-ONLY AB-BASELINE
  ELSE AB-BASELINE AB-KERNEL-ONLY AB-WORKER THEN
  I . ." ," AB-BASE @ . ." ," AB-KERNEL @ . ." ," AB-TASK @ .
  ." ," AB-REQUEST @ . ." ," AB-SUBMIT @ . ." ," AB-WAIT @ .
  ." ," AB-DECODE @ . CR
 LOOP
 AT-SNAPSHOT @ TASK-SNAPSHOT-RELEASE THROW
 ." snapshot_us=" AB-SNAPSHOT-US @ . CR
 ." packet_bytes=" PT-PACKET-BYTES . ." checks=" AT-CHECKS @ . CR
 ." AUDIO-TASK-BENCH-OK" CR ;
AB-RUN BYE
