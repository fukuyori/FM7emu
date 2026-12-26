\ MC6809 CPU. One word for each opcode, put together from texts while this file loads.
\ Ported to Sigma Forth from the 6809 emulator of Chris Marrin, emulator/MC6809.cpp and
\ emulator/MC6809.h, Copyright (c) 2018-2024 Chris Marrin, MIT license
\ (licenses/cmarrin-6809-MIT.txt). The form (opcode table, TEXT: macros, RUN-UNTIL) follows the
\ 6502 core of the C64emu project (MIT).
\ Differences from the C++ source are marked "Fix:" (wrong there, checked against the Motorola
\ MC6809 programming manual M6809PM) or "New:" (not in the C++ source).
\ The bus and the cells of the running CPU are in bus.fs.

\ ---- Registers and flags of the running CPU
CPU-CELL R.A  CPU-CELL R.B  CPU-CELL R.DP \ 0-255
CPU-CELL R.X  CPU-CELL R.Y  CPU-CELL R.U  CPU-CELL R.S  CPU-CELL R.PC \ 0-65535
CPU-CELL F.E  CPU-CELL F.F  CPU-CELL F.H  CPU-CELL F.I  CPU-CELL F.V  CPU-CELL F.C \ 0 or 1
CPU-CELL F.NZ \ N and Z: Z when bits 0-15 are 0, N when bit 15 or bit 16 is set (8-bit results times 256)
CPU-CELL INT-LINES \ New: the bits below; RUN-UNTIL looks at the interrupts only when this is not 0
CPU-CELL NMI-ARMED \ New: true after the first load of S (M6809PM 1.11.10.1)
CPU-CELL OP-PC     \ New: address of the running instruction (of its prefix byte)
#CPU-CELLS @ CELLS CONSTANT STATE-BYTES

1 CONSTANT NMI-BIT  \ an edge on NMI that is not served yet
2 CONSTANT FIRQ-BIT \ the FIRQ line is active
4 CONSTANT IRQ-BIT  \ the IRQ line is active
8 CONSTANT CWAI-BIT 16 CONSTANT SYNC-BIT \ the CPU waits after CWAI or SYNC

CREATE OPCODES 256 CELLS ALLOT    \ page 1
CREATE OPCODES-10 256 CELLS ALLOT \ page 2, after the prefix $10
CREATE OPCODES-11 256 CELLS ALLOT \ page 3, after the prefix $11
CREATE INDEXED 256 CELLS ALLOT    \ one word for each postbyte of the indexed mode ( -- address )
VARIABLE RUN-LIMIT                \ RUN-UNTIL stops at this cycle

\ TEXT: name text   defines a word that compiles the text in place, without a call.
: TEXT: ( "name" "text" -- )
 CREATE IMMEDIATE 0 PARSE DUP , HERE SWAP DUP ALLOT MOVE ALIGN DOES> DUP CELL+ SWAP @ EVALUATE ;

TEXT: +CY ( n -- ) CYCLES +!
\ Advance PC before the bus read so an I/O handler sees the next address.
TEXT: FETCH-AT-PC ( pc -- byte ) DUP 1+ 65535 AND R.PC ! DUP 8 RSHIFT CELLS READ-PAGES @ + @ DUP IF + C@ ELSE DROP IO-READ THEN
TEXT: FETCH ( -- byte ) R.PC @ FETCH-AT-PC
: FETCH16 ( -- n ) FETCH 8 LSHIFT FETCH OR ;
TEXT: SEXT8 ( byte -- n ) DUP 128 AND 2* -
TEXT: D@ ( -- n ) R.A @ 8 LSHIFT R.B @ OR
TEXT: D! ( n -- ) DUP 8 RSHIFT R.A ! 255 AND R.B !
TEXT: +PC ( offset -- ) R.PC @ + 65535 AND R.PC !

\ ---- Flags
TEXT: NZ8 ( byte -- byte ) DUP 8 LSHIFT F.NZ !
TEXT: NZ16 ( n -- n ) DUP F.NZ !
TEXT: N? ( -- flag ) F.NZ @ 98304 AND 0<>
TEXT: Z? ( -- flag ) F.NZ @ 65535 AND 0=
TEXT: V? ( -- flag ) F.V @ 0<>
TEXT: C? ( -- flag ) F.C @ 0<>
TEXT: LOGIC8 ( byte -- byte ) NZ8 0 F.V !
TEXT: LOGIC16 ( n -- n ) NZ16 0 F.V !
: NZ! ( n-flag z-flag -- ) IF IF 65536 ELSE 0 THEN ELSE IF 32768 ELSE 1 THEN THEN F.NZ ! ;
: Z! ( flag -- ) N? SWAP NZ! ; \ N stays
: CC@ ( -- byte ) \ E F H I N Z V C
 F.E @ 7 LSHIFT F.F @ 6 LSHIFT OR F.H @ 5 LSHIFT OR F.I @ 4 LSHIFT OR
 N? 8 AND OR Z? 4 AND OR F.V @ 2* OR F.C @ OR ;
: CC! ( byte -- )
 DUP 7 RSHIFT 1 AND F.E ! DUP 6 RSHIFT 1 AND F.F ! DUP 5 RSHIFT 1 AND F.H ! DUP 4 RSHIFT 1 AND F.I !
 DUP 8 AND 0<> OVER 4 AND 0<> NZ! DUP 1 RSHIFT 1 AND F.V ! 1 AND F.C ! ;

\ ---- Arithmetic, as updateH/updateV8/updateC8 of the C++ source: V is the carry into the top
\ bit XOR the carry out of it. Subtraction keeps the borrow in the sign bits of the cell.
: ADD8 ( l r carry -- result ) \ H N Z V C
 >R 2DUP + R> + DUP >R XOR XOR DUP 4 RSHIFT 1 AND F.H !
 R@ 1 RSHIFT XOR 7 RSHIFT 1 AND F.V ! R@ 8 RSHIFT 1 AND F.C ! R> 255 AND NZ8 ;
: SUB8 ( l r borrow -- result ) \ N Z V C; H is undefined (M6809PM) and stays
 >R 2DUP - R> - DUP >R XOR XOR
 R@ 1 RSHIFT XOR 7 RSHIFT 1 AND F.V ! R@ 8 RSHIFT 1 AND F.C ! R> 255 AND NZ8 ;
: ADD16 ( l r -- result )
 2DUP + DUP >R XOR XOR R@ 1 RSHIFT XOR 15 RSHIFT 1 AND F.V ! R@ 16 RSHIFT 1 AND F.C ! R> 65535 AND NZ16 ;
: SUB16 ( l r -- result )
 2DUP - DUP >R XOR XOR R@ 1 RSHIFT XOR 15 RSHIFT 1 AND F.V ! R@ 16 RSHIFT 1 AND F.C ! R> 65535 AND NZ16 ;

\ Operations of the accumulators A and B ( value register -- )
TEXT: SUB-R DUP >R @ SWAP 0 SUB8 R> !
TEXT: CMP-R @ SWAP 0 SUB8 DROP
TEXT: SBC-R DUP >R @ SWAP F.C @ SUB8 R> !
TEXT: AND-R DUP >R @ AND LOGIC8 R> !
TEXT: BIT-R @ AND LOGIC8 DROP \ Fix: the C++ source XORs instead of ANDing
TEXT: LD-R SWAP LOGIC8 SWAP !
TEXT: EOR-R DUP >R @ XOR LOGIC8 R> !
TEXT: ADC-R DUP >R @ SWAP F.C @ ADD8 R> !
TEXT: OR-R DUP >R @ OR LOGIC8 R> !
TEXT: ADD-R DUP >R @ SWAP 0 ADD8 R> !
\ Stores ( address register -- ). Fix: the C++ source sets N and Z from an old result.
TEXT: ST-R @ LOGIC8 SWAP WRITE
TEXT: ST16-R @ LOGIC16 SWAP WRITE16
\ 16-bit operations
TEXT: CMP16-R ( n register -- ) @ SWAP SUB16 DROP
TEXT: LD16-R ( n register -- ) SWAP LOGIC16 SWAP !
TEXT: SUBD ( n -- ) D@ SWAP SUB16 D!
TEXT: ADDD ( n -- ) D@ SWAP ADD16 D!
TEXT: CMPD ( n -- ) D@ SWAP SUB16 DROP
TEXT: LDD ( n -- ) LOGIC16 D!
TEXT: STD ( address -- ) D@ LOGIC16 SWAP WRITE16
TEXT: LDS ( n -- ) LOGIC16 R.S ! TRUE NMI-ARMED !

\ Operations that change a byte ( byte -- byte )
TEXT: NEG8 DUP 128 = 1 AND F.V ! NEGATE DUP 8 RSHIFT 1 AND F.C ! 255 AND NZ8
TEXT: COM8 255 XOR NZ8 0 F.V ! 1 F.C !
TEXT: LSR8 DUP 1 AND F.C ! 1 RSHIFT NZ8
TEXT: ROR8 F.C @ 7 LSHIFT OVER 1 RSHIFT OR SWAP 1 AND F.C ! NZ8
TEXT: ASR8 DUP 1 AND F.C ! DUP 128 AND SWAP 1 RSHIFT OR NZ8
TEXT: ASL8 DUP 7 RSHIFT F.C ! DUP 6 RSHIFT OVER 7 RSHIFT XOR 1 AND F.V ! 2* 255 AND NZ8
TEXT: ROL8 DUP 6 RSHIFT OVER 7 RSHIFT XOR 1 AND F.V ! 2* F.C @ OR DUP 8 RSHIFT F.C ! 255 AND NZ8
TEXT: DEC8 DUP 128 = 1 AND F.V ! 1- 255 AND NZ8
TEXT: INC8 DUP 127 = 1 AND F.V ! 1+ 255 AND NZ8
TEXT: TST8 LOGIC8
TEXT: CLR8 DROP 0 LOGIC8 0 F.C !

\ ---- Stacks. reg is R.S or R.U. Pushes go down, the high byte of a 16-bit value at the lower address.
: PUSH8 ( byte reg -- ) DUP @ 1- 65535 AND DUP ROT ! WRITE ;
: PUSH16 ( n reg -- ) OVER 255 AND OVER PUSH8 SWAP 8 RSHIFT SWAP PUSH8 ;
: PULL8 ( reg -- byte ) DUP @ DUP 1+ 65535 AND ROT ! READ ;
: PULL16 ( reg -- n ) DUP PULL8 8 LSHIFT SWAP PULL8 OR ;
\ PSH and PUL. pother is the other stack register, U for PSHS/PULS and S for PSHU/PULU.
: PUSH-REGS ( mask reg other -- ) { pmask pstk pother }
 pmask 128 AND IF R.PC @ pstk PUSH16 THEN
 pmask 64 AND IF pother @ pstk PUSH16 THEN
 pmask 32 AND IF R.Y @ pstk PUSH16 THEN
 pmask 16 AND IF R.X @ pstk PUSH16 THEN
 pmask 8 AND IF R.DP @ pstk PUSH8 THEN
 pmask 4 AND IF R.B @ pstk PUSH8 THEN
 pmask 2 AND IF R.A @ pstk PUSH8 THEN
 pmask 1 AND IF CC@ pstk PUSH8 THEN ;
: PULL-REGS ( mask reg other -- ) { pmask pstk pother }
 pmask 1 AND IF pstk PULL8 CC! THEN
 pmask 2 AND IF pstk PULL8 R.A ! THEN
 pmask 4 AND IF pstk PULL8 R.B ! THEN
 pmask 8 AND IF pstk PULL8 R.DP ! THEN
 pmask 16 AND IF pstk PULL16 R.X ! THEN
 pmask 32 AND IF pstk PULL16 R.Y ! THEN
 pmask 64 AND IF pstk PULL16 pother ! pother R.S = IF TRUE NMI-ARMED ! THEN THEN
 pmask 128 AND IF pstk PULL16 R.PC ! THEN ;
: BITS ( n -- count ) 0 SWAP BEGIN ?DUP WHILE DUP 1 AND ROT + SWAP 1 RSHIFT REPEAT ;
\ Fix: 5 cycles and 1 for each byte; the C++ source counts 1 for each register.
: PP-CYCLES ( mask -- n ) DUP 15 AND BITS SWAP 4 RSHIFT BITS 2* + 5 + ;
: STACK-ALL ( -- ) 1 F.E ! 255 R.S R.U PUSH-REGS ; \ Fix: the C++ source does not push CC
: VECTOR ( address -- ) READ16 R.PC ! ;

\ ---- Anything without a definition: PC goes back to the opcode (to its prefix byte).
\ The cycles already added stay.
-4500 CONSTANT BAD-OPCODE
: UNDEFINED ( -- ) OP-PC @ R.PC ! BAD-OPCODE THROW ;
: NO-OPCODES ( -- )
 256 0 DO ['] UNDEFINED DUP OPCODES I CELLS + ! DUP OPCODES-10 I CELLS + ! DUP OPCODES-11 I CELLS + !
 INDEXED I CELLS + ! LOOP ;
NO-OPCODES

\ ---- Effective addresses
TEXT: EA-DIR ( -- address ) R.DP @ 8 LSHIFT FETCH OR
TEXT: EA-EXT ( -- address ) FETCH16
TEXT: EA-IDX ( -- address ) FETCH CELLS INDEXED + @ EXECUTE

\ Indexed mode: one word for each postbyte, made from a text in which REG stands for the
\ register (R.X R.Y R.U R.S). Cycles beyond the base count of the instruction: M6809PM Table F-2.
\ Fix: the C++ source adds no cycles for the indirect forms and accepts the undefined postbytes.
CREATE MODE-TEXT 101 ALLOT CREATE REG-TEXT 9 ALLOT VARIABLE POSTBYTE
: SET-TEXT ( c-addr u buffer -- ) OVER 100 > ABORT" text too long" 2DUP C! 1+ SWAP MOVE ;
: MODE ( -- ) MODE-TEXT COUNT EVALUATE ; IMMEDIATE
: REG ( -- ) REG-TEXT COUNT EVALUATE ; IMMEDIATE
: IDX-ENTRY ( -- ) POSTBYTE @ S" :NONAME MODE ;" EVALUATE SWAP CELLS INDEXED + ! ;
: REG-OF ( rr -- ) 4 * S" R.X R.Y R.U R.S " DROP + 3 REG-TEXT SET-TEXT ;
: IDX-MODE ( low5 c-addr u -- ) \ the postbytes 1rr.xxxxx with these low 5 bits
 MODE-TEXT SET-TEXT 4 0 DO I REG-OF DUP 128 OR I 5 LSHIFT OR POSTBYTE ! IDX-ENTRY LOOP DROP ;
: IDX-5BIT ( -- ) \ 0rr.nnnnn: offset -16 to 15
 S" [ POSTBYTE @ 31 AND DUP 16 AND 2* - ] LITERAL REG @ + 65535 AND 1 +CY" MODE-TEXT SET-TEXT
 4 0 DO I REG-OF 32 0 DO J 5 LSHIFT I OR POSTBYTE ! IDX-ENTRY LOOP LOOP ;
IDX-5BIT
$04 S" REG @" IDX-MODE
$14 S" REG @ READ16 3 +CY" IDX-MODE
$08 S" FETCH SEXT8 REG @ + 65535 AND 1 +CY" IDX-MODE
$18 S" FETCH SEXT8 REG @ + 65535 AND READ16 4 +CY" IDX-MODE
$09 S" FETCH16 REG @ + 65535 AND 4 +CY" IDX-MODE
$19 S" FETCH16 REG @ + 65535 AND READ16 7 +CY" IDX-MODE
$06 S" R.A @ SEXT8 REG @ + 65535 AND 1 +CY" IDX-MODE
$16 S" R.A @ SEXT8 REG @ + 65535 AND READ16 4 +CY" IDX-MODE
$05 S" R.B @ SEXT8 REG @ + 65535 AND 1 +CY" IDX-MODE
$15 S" R.B @ SEXT8 REG @ + 65535 AND READ16 4 +CY" IDX-MODE
$0B S" D@ REG @ + 65535 AND 4 +CY" IDX-MODE
$1B S" D@ REG @ + 65535 AND READ16 7 +CY" IDX-MODE
$00 S" REG @ DUP 1+ 65535 AND REG ! 2 +CY" IDX-MODE
$01 S" REG @ DUP 2 + 65535 AND REG ! 3 +CY" IDX-MODE
$11 S" REG @ DUP 2 + 65535 AND REG ! READ16 6 +CY" IDX-MODE
$02 S" REG @ 1- 65535 AND DUP REG ! 2 +CY" IDX-MODE
$03 S" REG @ 2 - 65535 AND DUP REG ! 3 +CY" IDX-MODE
$13 S" REG @ 2 - 65535 AND DUP REG ! READ16 6 +CY" IDX-MODE
$0C S" FETCH SEXT8 R.PC @ + 65535 AND 1 +CY" IDX-MODE \ rr does not matter
$1C S" FETCH SEXT8 R.PC @ + 65535 AND READ16 4 +CY" IDX-MODE
$0D S" FETCH16 R.PC @ + 65535 AND 5 +CY" IDX-MODE
$1D S" FETCH16 R.PC @ + 65535 AND READ16 8 +CY" IDX-MODE
$1F S" FETCH16 READ16 5 +CY" IDX-MODE \ [n]; the manual lists $9F, rr is taken as "does not matter"
\ Undefined, stay UNDEFINED: 1rr.x0111, 1rr.x1010, 1rr.x1110, 1rr.01111, 1rr.10000, 1rr.10010

\ ---- Opcode words. Sigma does not compile :NONAME into another word, so it is evaluated.
VARIABLE OP-TABLE
: PAGE-1 ( -- ) OPCODES OP-TABLE ! ;
: PAGE-2 ( -- ) OPCODES-10 OP-TABLE ! ;
: PAGE-3 ( -- ) OPCODES-11 OP-TABLE ! ;
: OP: ( opcode -- opcode xt ) S" :NONAME" EVALUATE ;
: ;OP ( opcode xt -- ) POSTPONE ; SWAP CELLS OP-TABLE @ + ! ; IMMEDIATE

\ Groups: one operation in its address modes. OPERATION stands for the rest of the line after the
\ group word. Cycles from M6809PM Appendix C; the prefix of pages 2 and 3 adds 1.
CREATE GROUP-TEXT 101 ALLOT VARIABLE GROUP-BASE VARIABLE GROUP-CYCLES
: OPERATION ( -- ) GROUP-TEXT COUNT EVALUATE ; IMMEDIATE
: GROUP ( base cycles "text" -- ) GROUP-CYCLES ! GROUP-BASE ! 0 PARSE GROUP-TEXT SET-TEXT ;
: +OP: ( offset -- opcode xt ) GROUP-BASE @ + OP: ;
: READ8-GROUP ( base cycles "text" -- ) \ the text takes the byte: immediate, direct, indexed, extended
 GROUP
 S" $00 +OP: [ GROUP-CYCLES @ ] LITERAL +CY FETCH OPERATION ;OP" EVALUATE
 S" $10 +OP: [ GROUP-CYCLES @ 2 + ] LITERAL +CY EA-DIR READ OPERATION ;OP" EVALUATE
 S" $20 +OP: [ GROUP-CYCLES @ 2 + ] LITERAL +CY EA-IDX READ OPERATION ;OP" EVALUATE
 S" $30 +OP: [ GROUP-CYCLES @ 3 + ] LITERAL +CY EA-EXT READ OPERATION ;OP" EVALUATE ;
: READ16-GROUP ( base cycles "text" -- ) \ the same with a 16-bit value
 GROUP
 S" $00 +OP: [ GROUP-CYCLES @ ] LITERAL +CY FETCH16 OPERATION ;OP" EVALUATE
 S" $10 +OP: [ GROUP-CYCLES @ 2 + ] LITERAL +CY EA-DIR READ16 OPERATION ;OP" EVALUATE
 S" $20 +OP: [ GROUP-CYCLES @ 2 + ] LITERAL +CY EA-IDX READ16 OPERATION ;OP" EVALUATE
 S" $30 +OP: [ GROUP-CYCLES @ 3 + ] LITERAL +CY EA-EXT READ16 OPERATION ;OP" EVALUATE ;
: ADDRESS-GROUP ( base cycles "text" -- ) \ the text takes the address: direct, indexed, extended
 GROUP
 S" $10 +OP: [ GROUP-CYCLES @ ] LITERAL +CY EA-DIR OPERATION ;OP" EVALUATE
 S" $20 +OP: [ GROUP-CYCLES @ ] LITERAL +CY EA-IDX OPERATION ;OP" EVALUATE
 S" $30 +OP: [ GROUP-CYCLES @ 1+ ] LITERAL +CY EA-EXT OPERATION ;OP" EVALUATE ;
: CHANGE-GROUP ( base "text" -- ) \ the text changes a byte: direct, A, B, indexed, extended
 0 GROUP
 S" $00 +OP: 6 +CY EA-DIR DUP READ OPERATION SWAP WRITE ;OP" EVALUATE
 S" $40 +OP: 2 +CY R.A @ OPERATION R.A ! ;OP" EVALUATE
 S" $50 +OP: 2 +CY R.B @ OPERATION R.B ! ;OP" EVALUATE
 S" $60 +OP: 6 +CY EA-IDX DUP READ OPERATION SWAP WRITE ;OP" EVALUATE
 S" $70 +OP: 7 +CY EA-EXT DUP READ OPERATION SWAP WRITE ;OP" EVALUATE ;

PAGE-1
$00 CHANGE-GROUP NEG8
$03 CHANGE-GROUP COM8
$04 CHANGE-GROUP LSR8
$06 CHANGE-GROUP ROR8
$07 CHANGE-GROUP ASR8
$08 CHANGE-GROUP ASL8
$09 CHANGE-GROUP ROL8
$0A CHANGE-GROUP DEC8
$0C CHANGE-GROUP INC8
$0F CHANGE-GROUP CLR8 \ reads the byte first, as the 6809 does
\ TST does not write
$0D OP: 6 +CY EA-DIR READ TST8 DROP ;OP  $4D OP: 2 +CY R.A @ TST8 DROP ;OP  $5D OP: 2 +CY R.B @ TST8 DROP ;OP
$6D OP: 6 +CY EA-IDX READ TST8 DROP ;OP  $7D OP: 7 +CY EA-EXT READ TST8 DROP ;OP
\ JMP
$0E OP: 3 +CY EA-DIR R.PC ! ;OP  $6E OP: 3 +CY EA-IDX R.PC ! ;OP  $7E OP: 4 +CY EA-EXT R.PC ! ;OP

$80 2 READ8-GROUP R.A SUB-R
$81 2 READ8-GROUP R.A CMP-R
$82 2 READ8-GROUP R.A SBC-R
$84 2 READ8-GROUP R.A AND-R
$85 2 READ8-GROUP R.A BIT-R
$86 2 READ8-GROUP R.A LD-R
$88 2 READ8-GROUP R.A EOR-R
$89 2 READ8-GROUP R.A ADC-R
$8A 2 READ8-GROUP R.A OR-R
$8B 2 READ8-GROUP R.A ADD-R
$C0 2 READ8-GROUP R.B SUB-R
$C1 2 READ8-GROUP R.B CMP-R
$C2 2 READ8-GROUP R.B SBC-R
$C4 2 READ8-GROUP R.B AND-R
$C5 2 READ8-GROUP R.B BIT-R
$C6 2 READ8-GROUP R.B LD-R
$C8 2 READ8-GROUP R.B EOR-R
$C9 2 READ8-GROUP R.B ADC-R
$CA 2 READ8-GROUP R.B OR-R
$CB 2 READ8-GROUP R.B ADD-R
$87 4 ADDRESS-GROUP R.A ST-R
$C7 4 ADDRESS-GROUP R.B ST-R
$83 4 READ16-GROUP SUBD
$C3 4 READ16-GROUP ADDD
$8C 4 READ16-GROUP R.X CMP16-R
$8E 3 READ16-GROUP R.X LD16-R
$CC 3 READ16-GROUP LDD
$CE 3 READ16-GROUP R.U LD16-R
$8F 5 ADDRESS-GROUP R.X ST16-R
$CD 5 ADDRESS-GROUP STD
$CF 5 ADDRESS-GROUP R.U ST16-R
$8D 7 ADDRESS-GROUP R.PC @ R.S PUSH16 R.PC !
PAGE-2
$83 4 READ16-GROUP CMPD
$8C 4 READ16-GROUP R.Y CMP16-R \ Fix: the C++ source compares X with one byte for $9C, $109C and $119C
$8E 3 READ16-GROUP R.Y LD16-R
$8F 5 ADDRESS-GROUP R.Y ST16-R
$CE 3 READ16-GROUP LDS
$CF 5 ADDRESS-GROUP R.S ST16-R
PAGE-3
$83 4 READ16-GROUP R.U CMP16-R
$8C 4 READ16-GROUP R.S CMP16-R

\ ---- Branches. Fix: the C++ source counts 7 cycles for LBRA, 11 for LBSR and always 6 for a
\ long conditional branch; M6809PM: 5, 9 and 5 (not taken) or 6 (taken).
TEXT: BRANCH ( flag -- ) 3 +CY FETCH SWAP IF SEXT8 +PC ELSE DROP THEN
TEXT: LBRANCH ( flag -- ) 4 +CY FETCH16 SWAP IF +PC 1 +CY ELSE DROP THEN
: BRANCH-OP ( opcode "condition" -- ) \ the short branch and the long one of page 2
 DUP 0 GROUP PAGE-1 DUP S" OP: OPERATION BRANCH ;OP" EVALUATE
 PAGE-2 S" OP: OPERATION LBRANCH ;OP" EVALUATE PAGE-1 ;
PAGE-1
$20 OP: TRUE BRANCH ;OP
$21 BRANCH-OP FALSE
$22 BRANCH-OP C? Z? OR 0=
$23 BRANCH-OP C? Z? OR
$24 BRANCH-OP C? 0=
$25 BRANCH-OP C?
$26 BRANCH-OP Z? 0=
$27 BRANCH-OP Z?
$28 BRANCH-OP V? 0=
$29 BRANCH-OP V?
$2A BRANCH-OP N? 0=
$2B BRANCH-OP N?
$2C BRANCH-OP N? V? =
$2D BRANCH-OP N? V? <>
$2E BRANCH-OP N? V? = Z? 0= AND
$2F BRANCH-OP N? V? <> Z? OR
$16 OP: 5 +CY FETCH16 +PC ;OP \ LBRA
$17 OP: 9 +CY FETCH16 R.PC @ R.S PUSH16 +PC ;OP \ LBSR
$8D OP: 7 +CY FETCH SEXT8 R.PC @ R.S PUSH16 +PC ;OP \ BSR
$39 OP: 5 +CY R.S PULL16 R.PC ! ;OP \ RTS

\ ---- Registers
\ TFR and EXG. Codes 6, 7 and 12-15 are undefined: they read as $FFFF or $FF, writes are lost.
\ Mixed sizes (M6809PM: "only like size registers"): a 16-bit register gets $FF00 OR the byte, an
\ 8-bit register gets the low byte. New: the C++ source does not convert the sizes.
: TR@ ( code -- n )
 CASE 0 OF D@ ENDOF 1 OF R.X @ ENDOF 2 OF R.Y @ ENDOF 3 OF R.U @ ENDOF 4 OF R.S @ ENDOF
  5 OF R.PC @ ENDOF 8 OF R.A @ ENDOF 9 OF R.B @ ENDOF 10 OF CC@ ENDOF 11 OF R.DP @ ENDOF
  DUP 8 AND IF 255 ELSE 65535 THEN SWAP ENDCASE ;
: TR! ( n code -- )
 CASE 0 OF D! ENDOF 1 OF R.X ! ENDOF 2 OF R.Y ! ENDOF 3 OF R.U ! ENDOF 4 OF R.S ! TRUE NMI-ARMED ! ENDOF
  5 OF R.PC ! ENDOF 8 OF R.A ! ENDOF 9 OF R.B ! ENDOF 10 OF CC! ENDOF 11 OF R.DP ! ENDOF NIP ENDCASE ;
: TR-SIZE ( n from-code to-code -- n ) 8 AND SWAP 8 AND 2DUP = IF 2DROP EXIT THEN NIP IF 65280 OR ELSE 255 AND THEN ;
: TFR-REGS ( postbyte -- ) DUP 4 RSHIFT SWAP 15 AND { reg1 reg2 } reg1 TR@ reg1 reg2 TR-SIZE reg2 TR! ;
: EXG-REGS ( postbyte -- ) DUP 4 RSHIFT SWAP 15 AND { reg1 reg2 | val1 val2 }
 reg1 TR@ TO val1 reg2 TR@ TO val2 val2 reg2 reg1 TR-SIZE reg1 TR! val1 reg1 reg2 TR-SIZE reg2 TR! ;
$1E OP: 8 +CY FETCH EXG-REGS ;OP
$1F OP: 6 +CY FETCH TFR-REGS ;OP \ M6809PM Appendix C: 6 (Appendix F says 7)

\ LEAX and LEAY change Z, LEAS and LEAU no flag
$30 OP: 4 +CY EA-IDX DUP R.X ! 0= Z! ;OP
$31 OP: 4 +CY EA-IDX DUP R.Y ! 0= Z! ;OP
$32 OP: 4 +CY EA-IDX R.S ! TRUE NMI-ARMED ! ;OP
$33 OP: 4 +CY EA-IDX R.U ! ;OP
\ PSHS PULS PSHU PULU
$34 OP: FETCH DUP PP-CYCLES +CY R.S R.U PUSH-REGS ;OP
$35 OP: FETCH DUP PP-CYCLES +CY R.S R.U PULL-REGS ;OP
$36 OP: FETCH DUP PP-CYCLES +CY R.U R.S PUSH-REGS ;OP
$37 OP: FETCH DUP PP-CYCLES +CY R.U R.S PULL-REGS ;OP

\ DAA. Fix: C stays set when it was set before (M6809PM: "set if a carry is generated or if the
\ carry bit was set before the operation"); the C++ source takes only the new carry. V is undefined
\ in the manual; it is cleared as in the C++ source.
: DAA-A ( -- )
 R.A @ { acc } 0
 F.H @ acc 15 AND 9 > OR IF 6 + THEN
 F.C @ acc 4 RSHIFT 9 > OR acc 4 RSHIFT 8 > acc 15 AND 9 > AND OR IF 96 + THEN
 acc + DUP 8 RSHIFT F.C @ OR F.C ! 255 AND NZ8 R.A ! 0 F.V ! ;
$19 OP: 2 +CY DAA-A ;OP
\ SEX: N and Z from D. Fix: the C++ source sets them from an old result.
$1D OP: 2 +CY R.B @ 128 AND IF 255 ELSE 0 THEN R.A ! D@ NZ16 DROP ;OP
$3A OP: 3 +CY R.X @ R.B @ + 65535 AND R.X ! ;OP \ ABX
$3D OP: 11 +CY R.A @ R.B @ * DUP D! DUP 128 AND 0<> 1 AND F.C ! 0= Z! ;OP \ MUL: N stays
$12 OP: 2 +CY ;OP \ NOP
\ FIRQ-only masks still need the canonical N/Z representation produced by CC!.
$1A OP: 3 +CY FETCH DUP $40 = IF DROP 1 F.F ! N? Z? NZ! ELSE CC@ OR CC! THEN ;OP \ ORCC
$1C OP: 3 +CY FETCH DUP $BF = IF DROP 0 F.F ! N? Z? NZ! ELSE CC@ AND CC! THEN ;OP \ ANDCC

\ ---- Software interrupts, RTI, CWAI, SYNC.
\ Fix: the C++ source does not push CC in SWI/CWAI nor pull it in RTI, sets I and F in SWI2 and
\ SWI3, XORs in CWAI, and counts 6 cycles for RTI always.
$3F OP: 19 +CY STACK-ALL 1 F.I ! 1 F.F ! $FFFA VECTOR ;OP \ SWI
PAGE-2 $3F OP: 19 +CY STACK-ALL $FFF4 VECTOR ;OP \ SWI2: 20 with the prefix
PAGE-3 $3F OP: 19 +CY STACK-ALL $FFF2 VECTOR ;OP \ SWI3
PAGE-1
$3B OP: 6 +CY R.S PULL8 CC! F.E @ IF 9 +CY 254 ELSE 128 THEN R.S R.U PULL-REGS ;OP \ RTI: 6 or 15
\ CWAI: 20 cycles, then the CPU waits with everything stacked (New: the wait)
$3C OP: 20 +CY FETCH CC@ AND CC! STACK-ALL INT-LINES @ CWAI-BIT OR INT-LINES ! ;OP
\ SYNC: 4 cycles (Appendix C; Appendix F says 2), then the CPU waits for a line (New: the wait)
$13 OP: 4 +CY INT-LINES @ SYNC-BIT OR INT-LINES ! ;OP

\ ---- Prefixes. Fix: the C++ source runs any page-1 opcode after a prefix; here the opcodes that
\ the manual does not list for pages 2 and 3 are undefined.
$10 OP: 1 +CY FETCH CELLS OPCODES-10 + @ EXECUTE ;OP
$11 OP: 1 +CY FETCH CELLS OPCODES-11 + @ EXECUTE ;OP

\ ---- Hardware interrupts (New: the C++ source has none). The lines are looked at between
\ instructions. NMI is an edge, FIRQ and IRQ are levels; NMI before FIRQ before IRQ.
\ Cycles: 19 for NMI and IRQ, 10 for FIRQ (from the MC6809 data sheet, not from M6809PM); after
\ CWAI the state is already stacked, and 7 cycles are counted for the vector (a guess).
: END-WAIT ( -- ) INT-LINES @ CWAI-BIT SYNC-BIT OR INVERT AND INT-LINES ! ;
: ENTER-ENTIRE ( -- ) INT-LINES @ CWAI-BIT AND IF 7 +CY ELSE 19 +CY STACK-ALL THEN END-WAIT ;
: ENTER-FAST ( -- ) INT-LINES @ CWAI-BIT AND IF 7 +CY ELSE 10 +CY 0 F.E ! 129 R.S R.U PUSH-REGS THEN END-WAIT ;
: SERVICE ( -- run? ) \ an interrupt or the wait of CWAI and SYNC; true: the next instruction runs
 INT-LINES @
 DUP NMI-BIT AND IF
  INT-LINES @ NMI-BIT INVERT AND INT-LINES ! \ the edge is served now, or lost before S is loaded
  NMI-ARMED @ IF DROP ENTER-ENTIRE 1 F.I ! 1 F.F ! $FFFC VECTOR FALSE EXIT THEN THEN
 DUP FIRQ-BIT AND F.F @ 0= AND IF DROP ENTER-FAST 1 F.I ! 1 F.F ! $FFF6 VECTOR FALSE EXIT THEN
 DUP IRQ-BIT AND F.I @ 0= AND IF DROP ENTER-ENTIRE 1 F.I ! $FFF8 VECTOR FALSE EXIT THEN
 \ SYNC ends with any line, also a masked one; then the next instruction runs
 DUP SYNC-BIT AND IF DUP NMI-BIT FIRQ-BIT OR IRQ-BIT OR AND IF DROP END-WAIT TRUE EXIT THEN THEN
 CWAI-BIT SYNC-BIT OR AND IF RUN-LIMIT @ CYCLES @ MAX CYCLES ! FALSE EXIT THEN \ waits to the end of the run
 TRUE ;

\ ---- Running
TEXT: EXECUTE-ONE ( -- ) R.PC @ DUP OP-PC ! FETCH-AT-PC CELLS OPCODES + @ EXECUTE
: STEP ( -- ) INT-LINES @ IF SERVICE 0= IF EXIT THEN THEN EXECUTE-ONE ; \ one instruction or interrupt entry
: RUN-UNTIL ( cycle -- ) \ whole instructions until CYCLES reaches the cycle
 RUN-LIMIT !
 BEGIN CYCLES @ RUN-LIMIT @ < WHILE
  INT-LINES @ IF SERVICE ELSE TRUE THEN IF EXECUTE-ONE THEN
 REPEAT ;
: STOP-RUN ( -- ) 0 RUN-LIMIT ! ; \ from an I/O word: the run ends after this instruction

\ ---- CPU contexts. A context holds the saved cells of a CPU, its two page tables and its 64 KiB
\ of RAM. CPU-SWITCH saves the running CPU into its context and loads another.
STATE-BYTES 512 CELLS + 65536 + CONSTANT CONTEXT-BYTES
VARIABLE CURRENT-CPU 0 CURRENT-CPU !
: CTX-CELL ( context live-cell -- address ) CPU-LIVE - + ;
: CPU-FIELD ( context live-cell -- address ) \ the cell of a CPU, running or not
 OVER CURRENT-CPU @ = IF NIP ELSE CTX-CELL THEN ;
: CONTEXT-INIT ( context -- ) \ all pages plain RAM, no I/O, I and F set
 { ctx } ctx CONTEXT-BYTES ERASE
 ctx STATE-BYTES + DUP ctx READ-PAGES CTX-CELL !
 256 CELLS + DUP ctx WRITE-PAGES CTX-CELL ! 256 CELLS + DUP ctx CPU-RAM CTX-CELL !
 512 0 DO DUP ctx STATE-BYTES + I CELLS + ! LOOP DROP
 ['] NO-IO-READ ctx IO-READ-XT CTX-CELL ! ['] NO-IO-WRITE ctx IO-WRITE-XT CTX-CELL !
 1 ctx F.I CTX-CELL ! 1 ctx F.F CTX-CELL ! 1 ctx F.NZ CTX-CELL ! ;
: CPU-CONTEXT ( "name" -- ) CREATE HERE CONTEXT-BYTES ALLOT CONTEXT-INIT ;
: CPU-SWITCH ( context -- )
 CURRENT-CPU @ ?DUP IF 2DUP = IF 2DROP EXIT THEN CPU-LIVE SWAP STATE-BYTES MOVE THEN
 DUP CPU-LIVE STATE-BYTES MOVE CURRENT-CPU ! ;

\ Lines from devices, for a CPU that runs or not
: LINE-ON ( bit context -- ) INT-LINES CPU-FIELD TUCK @ OR SWAP ! ;
: LINE-OFF ( bit context -- ) INT-LINES CPU-FIELD TUCK @ SWAP INVERT AND SWAP ! ;
: IRQ-ON ( context -- ) IRQ-BIT SWAP LINE-ON ;
: IRQ-OFF ( context -- ) IRQ-BIT SWAP LINE-OFF ;
: FIRQ-ON ( context -- ) FIRQ-BIT SWAP LINE-ON ;
: FIRQ-OFF ( context -- ) FIRQ-BIT SWAP LINE-OFF ;
: NMI-EDGE ( context -- ) NMI-BIT SWAP LINE-ON ;

: CPU-RESET ( -- ) \ the running CPU; the levels of IRQ and FIRQ stay
 0 R.DP ! 1 F.I ! 1 F.F ! 0 NMI-ARMED ! INT-LINES @ FIRQ-BIT IRQ-BIT OR AND INT-LINES !
 $FFFE VECTOR ;

CPU-CONTEXT MAIN-CPU
CPU-CONTEXT SUB-CPU
MAIN-CPU CPU-SWITCH
