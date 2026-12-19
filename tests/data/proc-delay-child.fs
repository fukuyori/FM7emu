\ Warm-up reply, then delay the second reply for the parent deadline test. MIT.
TRUE CONSTANT PB-CHILD-LIBRARY
INCLUDE prototypes/proc-binary-child.fs
: PD-RUN ( -- )
 PB-RECEIVE IF PB-REPLY THEN
 PB-RECEIVE IF 1000 MS PB-REPLY THEN ;
PD-RUN BYE
