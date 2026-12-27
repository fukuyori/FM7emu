\ Synthetic 6809 short branches. FM7emu (MIT). Run via branch-4005.py.
INCLUDE src/fm7.fs
ALSO FM7 DEFINITIONS
VARIABLE B-READS
: B-IO ( address -- byte )
 1 B-READS +! STOP-RUN
 ." IO " DUP . R.PC @ . OP-PC @ . CYCLES @ . CR CPU-RAM @ + C@ ;
: B-CASE { op flags disp pc io -- }
 BUS-RESET 0 B-READS ! 0 CYCLES ! pc R.PC ! flags CC!
 op pc WRITE disp pc 1+ $FFFF AND WRITE
 io IF ['] B-IO IO-READ-XT ! pc 1+ $FFFF AND 8 RSHIFT 1 MAP-IO THEN
 3 RUN-UNTIL
 ." S " R.PC @ . OP-PC @ . CC@ . CYCLES @ . B-READS @ . RUN-LIMIT @ . CR
 DEPTH ABORT" branch stack" ;
: B-PAIR { op flags disp -- }
 op flags disp $20FF FALSE B-CASE
 op flags disp $20FF TRUE B-CASE
 op flags disp $FFFE FALSE B-CASE
 op flags disp $FFFE TRUE B-CASE
 op flags disp $FFFF FALSE B-CASE
 op flags disp $FFFF TRUE B-CASE ;
: B-CHECK
 $30 $20 DO 16 0 DO
  J I 127 B-PAIR J I 128 B-PAIR J I 254 B-PAIR J I 0 B-PAIR
 LOOP LOOP ." END" CR ;
VARIABLE B-AT
: B, ( byte -- ) B-AT @ WRITE 1 B-AT +! ;
: B-INIT
 $10FF DUP B-AT ! R.PC ! $80 $05 WRITE ;
: B-BIASED
 B-INIT $96 B, $05 B, $2B B, $FC B, ;  \ LDA direct / BMI back
: B-MIX
 B-INIT $2000 R.X !
 $A6 B, $84 B,   \ LDA ,X
 $8B B, $35 B,   \ ADDA #$35
 $A7 B, $84 B,   \ STA ,X
 $2A B, $01 B,   \ BPL skips INCB
 $5C B,          \ INCB
 $49 B,          \ ROLA
 $98 B, $05 B,   \ EORA <$05
 $D7 B, $05 B,   \ STB <$05
 $20 B, $F0 B, ; \ BRA back
: B-TIME
 100000 RUN-UNTIL
 UTIME DROP 10100000 RUN-UNTIL UTIME DROP SWAP - .
 CYCLES @ . R.PC @ . OP-PC @ . D@ . CC@ . R.X @ . $05 READ . $2000 READ . CR
 DEPTH ABORT" timing stack" ;
