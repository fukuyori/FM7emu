\ Speed of the 6809 core: a loop of typical instructions for 2,000,000 cycles. Headless, no ROM.
\   sigma tools/cpu-perf.fs
\ FM7emu (MIT).
INCLUDE src/fm7.fs
ALSO FM7
VARIABLE AT
: B, ( byte -- ) AT @ WRITE 1 AT +! ;
: 2B, ( n -- ) DUP 8 RSHIFT B, 255 AND B, ;
\ $1000: LDX #$2000  LDB #64
\ $1005: LDA ,X+  ADDA #1  STA -1,X  LDU 2,X  STU $3000  PSHS A,B  PULS A,B  JSR $1100  DECB  BNE $1005
\        BRA $1000
\ $1100: LEAY 1,Y  RTS
: PROGRAM ( -- )
 $1000 AT ! $8E B, $2000 2B, $C6 B, 64 B,
 $A6 B, $80 B, $8B B, 1 B, $A7 B, $1F B, $EE B, $02 B, $FF B, $3000 2B,
 $34 B, $06 B, $35 B, $06 B, $BD B, $1100 2B, $5A B, $26 B, $EB B, $20 B, $E4 B,
 $1100 AT ! $31 B, $21 B, $39 B,
 $3800 R.S ! $1000 R.PC ! 0 CYCLES ! ;
: MEASURE ( cycles -- us ) UTIME DROP SWAP RUN-UNTIL UTIME DROP SWAP - ;
PROGRAM
100000 RUN-UNTIL \ warm up
PROGRAM
2000000 MEASURE
." cycles " CYCLES @ . ." us " DUP . ." = " 2000000 SWAP 1000 SWAP */ . ." cycles/ms (FM-7 main CPU: about 2000)" CR
BYE
