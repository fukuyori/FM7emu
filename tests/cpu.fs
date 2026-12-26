\ 6809 instructions: address modes, flags, registers, stacks, branches, cycles, interrupts and
\ two CPU contexts. No ROM needed. Run from the project root: sigma tests/cpu.fs
\ FM7emu (MIT).
INCLUDE tests/check.fs
ALSO FM7
VARIABLE AT
: ORG ( address -- ) DUP AT ! R.PC ! ;
: B, ( byte -- ) AT @ WRITE 1 AT +! ;
: 2B, ( n -- ) DUP 8 RSHIFT B, 255 AND B, ;
: CY ( -- cycles ) CYCLES @ STEP CYCLES @ SWAP - ; \ one instruction and its cycles
: CLEAR ( -- ) 0 R.A ! 0 R.B ! 0 R.DP ! 0 R.X ! 0 R.Y ! 0 R.U ! $3000 R.S ! 0 CC! ;
CLEAR

\ ---- Address modes, with LDA
$1000 ORG $86 B, $42 B,                  T{ CY R.A @ -> 2 $42 }T \ #
$11 $1FFF WRITE $22 $2005 WRITE $33 $2000 WRITE $44 $1FF0 WRITE $55 $2100 WRITE $66 $2010 WRITE
$77 $1FFE WRITE
$20 R.DP ! $1000 ORG $96 B, $05 B,       T{ CY R.A @ -> 4 $22 }T \ direct
$1000 ORG $B6 B, $2005 2B,               T{ CY R.A @ -> 5 $22 }T \ extended
: IX ( -- ) $2000 R.X ! $1000 ORG $A6 B, ;
T{ IX $1F B, CY R.A @ -> 5 $11 }T                \ -1,X
T{ IX $05 B, CY R.A @ -> 5 $22 }T                \ 5,X
T{ $2000 R.Y ! $1000 ORG $A6 B, $25 B, CY R.A @ -> 5 $22 }T \ 5,Y
T{ $2000 R.U ! $1000 ORG $A6 B, $C4 B, CY R.A @ -> 4 $33 }T \ ,U
T{ $2000 R.S ! $1000 ORG $A6 B, $E8 B, $F0 B, CY R.A @ -> 5 $44 }T \ -16,S
$3000 R.S !
T{ IX $84 B, CY R.A @ -> 4 $33 }T                \ ,X
T{ IX $88 B, $F0 B, CY R.A @ -> 5 $44 }T         \ -16,X
T{ IX $89 B, $0100 2B, CY R.A @ -> 8 $55 }T      \ $100,X
T{ IX $86 B, $FF R.A ! CY R.A @ -> 5 $11 }T      \ A,X with A = -1
T{ IX $85 B, $10 R.B ! CY R.A @ -> 5 $66 }T      \ B,X
T{ IX $8B B, $01 R.A ! 0 R.B ! CY R.A @ -> 8 $55 }T \ D,X
T{ IX $80 B, CY R.A @ R.X @ -> 6 $33 $2001 }T    \ ,X+
T{ IX $81 B, CY R.A @ R.X @ -> 7 $33 $2002 }T    \ ,X++
T{ IX $82 B, CY R.A @ R.X @ -> 6 $11 $1FFF }T    \ ,-X
T{ IX $83 B, CY R.A @ R.X @ -> 7 $77 $1FFE }T    \ ,--X
$88 $1013 WRITE $99 $1104 WRITE
T{ $1000 ORG $A6 B, $8C B, $10 B, CY R.A @ -> 5 $88 }T     \ $10,PCR
T{ $1000 ORG $A6 B, $8D B, $0100 2B, CY R.A @ -> 9 $99 }T  \ $100,PCR
\ Indirect: pointers at $3000 ($2005) and $3002 ($2010)
$2005 $3000 WRITE16 $2010 $3002 WRITE16 $2005 $1010 WRITE16
: IY ( -- ) $3000 R.X ! $1000 ORG $A6 B, ;
T{ IY $94 B, CY R.A @ -> 7 $22 }T                \ [,X]
T{ IY $98 B, $02 B, CY R.A @ -> 8 $66 }T         \ [2,X]
T{ IY $99 B, $0002 2B, CY R.A @ -> 11 $66 }T     \ [$0002,X]
T{ IY $91 B, CY R.A @ R.X @ -> 10 $22 $3002 }T   \ [,X++]
T{ $3002 R.X ! $1000 ORG $A6 B, $93 B, CY R.A @ R.X @ -> 10 $22 $3000 }T \ [,--X]
T{ IY $96 B, 2 R.A ! CY R.A @ -> 8 $66 }T        \ [A,X]
T{ $1000 ORG $A6 B, $9F B, $3002 2B, CY R.A @ -> 9 $66 }T \ [$3002]
T{ $1000 ORG $A6 B, $9C B, $0D B, CY R.A @ -> 8 $22 }T    \ [$1010,PCR]
\ Undefined postbytes, opcodes and page 2/3 opcodes: PC stays at the instruction
T{ IX $87 B, ['] STEP CATCH R.PC @ -> BAD-OPCODE $1000 }T
T{ IX $90 B, ['] STEP CATCH R.PC @ -> BAD-OPCODE $1000 }T
T{ $1000 ORG $01 B, ['] STEP CATCH R.PC @ -> BAD-OPCODE $1000 }T
T{ $1000 ORG $10 B, $86 B, ['] STEP CATCH R.PC @ -> BAD-OPCODE $1000 }T
T{ $1000 ORG $11 B, $8E B, ['] STEP CATCH R.PC @ -> BAD-OPCODE $1000 }T

\ ---- Flags (CC = E F H I N Z V C)
\ F-only masks must normalize the previous ALU result in F.NZ just like CC!
T{ $1000 ORG $1A B, $40 B, $A1 CC! $8134 F.NZ ! CY R.PC @ CC@ F.NZ @ -> 3 $1002 $E9 $8000 }T
T{ $1000 ORG $1C B, $BF B, $52 CC! $4134 F.NZ ! CY R.PC @ CC@ F.NZ @ -> 3 $1002 $12 1 }T
T{ $1000 ORG $1A B, $04 B, $81 CC! CY CC@ -> 3 $85 }T \ ORCC: set Z
T{ $1000 ORG $1C B, $FB B, $85 CC! CY CC@ -> 3 $81 }T \ ANDCC: clear Z

: OP-A ( a cc opcode operand -- ) \ an immediate operation on A
 $1000 ORG SWAP B, B, CC! R.A ! STEP ;
: A&CC ( -- a hnzvc ) R.A @ CC@ $2F AND ;
T{ $7F 0 $8B $01 OP-A A&CC -> $80 $2A }T  \ ADDA: H N V
T{ $FF 0 $8B $01 OP-A A&CC -> $00 $25 }T  \ ADDA: H Z C
T{ $10 1 $89 $05 OP-A A&CC -> $16 $00 }T  \ ADCA with carry
T{ $00 0 $80 $01 OP-A A&CC -> $FF $09 }T  \ SUBA: N C
T{ $80 0 $80 $01 OP-A A&CC -> $7F $02 }T  \ SUBA: V
T{ $10 1 $82 $05 OP-A A&CC -> $0A $00 }T  \ SBCA with borrow
T{ $10 0 $81 $10 OP-A A&CC -> $10 $04 }T  \ CMPA equal
T{ $10 0 $81 $20 OP-A A&CC -> $10 $09 }T  \ CMPA lower
T{ $F0 0 $85 $0F OP-A A&CC -> $F0 $04 }T  \ BITA: AND, not XOR
T{ $F0 3 $84 $8F OP-A A&CC -> $80 $09 }T  \ ANDA: V cleared, C stays
: INH-A ( a cc opcode -- ) $1000 ORG B, CC! R.A ! STEP ;
T{ $80 0 $40 INH-A A&CC -> $80 $0B }T     \ NEGA $80: N V C
T{ $00 0 $40 INH-A A&CC -> $00 $04 }T     \ NEGA 0: Z, no C
T{ $01 0 $40 INH-A A&CC -> $FF $09 }T     \ NEGA 1
T{ $0F 0 $43 INH-A A&CC -> $F0 $09 }T     \ COMA: N C
T{ $C0 0 $48 INH-A A&CC -> $80 $09 }T     \ ASLA: N C, no V
T{ $40 0 $48 INH-A A&CC -> $80 $0A }T     \ ASLA: N V
T{ $01 0 $44 INH-A A&CC -> $00 $05 }T     \ LSRA: Z C
T{ $02 1 $46 INH-A A&CC -> $81 $08 }T     \ RORA with carry
T{ $80 1 $49 INH-A A&CC -> $01 $03 }T     \ ROLA with carry: V C
T{ $81 0 $47 INH-A A&CC -> $C0 $09 }T     \ ASRA
T{ $7F 0 $4C INH-A A&CC -> $80 $0A }T     \ INCA: V
T{ $80 1 $4A INH-A A&CC -> $7F $03 }T     \ DECA: V, C stays
T{ $55 $0F $4F INH-A A&CC -> $00 $04 }T   \ CLRA
T{ $80 3 $4D INH-A A&CC -> $80 $09 }T     \ TSTA: N, V cleared, C stays
\ DAA after ADDA
: ADD-DAA ( a b cc -- a' hnzvc ) $1000 ORG CC! $8B B, B, $19 B, R.A ! STEP STEP A&CC $0D AND ;
T{ $09 $01 0 ADD-DAA -> $10 $00 }T
T{ $99 $01 0 ADD-DAA -> $00 $05 }T
T{ $50 $50 0 ADD-DAA -> $00 $05 }T
T{ $19 $28 0 ADD-DAA -> $47 $00 }T       \ H from the addition
T{ $12 1 $19 INH-A A&CC -> $72 $01 }T     \ DAA keeps a carry that was set
\ 16-bit
T{ $1000 ORG $C3 B, $0001 2B, $7FFF D! 0 CC! STEP D@ CC@ 15 AND -> $8000 $0A }T \ ADDD: N V
T{ $1000 ORG $83 B, $0001 2B, $0000 D! 0 CC! STEP D@ CC@ 15 AND -> $FFFF $09 }T \ SUBD: N C
T{ $1000 ORG $8C B, $2000 2B, $1000 R.X ! 0 CC! STEP R.X @ CC@ 15 AND -> $1000 $09 }T \ CMPX
T{ $1000 ORG $10 B, $83 B, $1234 2B, $1234 D! 0 CC! STEP CC@ 15 AND -> $04 }T \ CMPD
T{ $1000 ORG $11 B, $8C B, $3000 2B, 0 CC! STEP CC@ 15 AND -> $04 }T \ CMPS ($3000)
T{ $20 R.DP ! $1000 ORG $10 B, $9C B, $00 B, $3300 R.Y ! 0 CC! STEP CC@ 15 AND -> $04 }T \ CMPY direct: 16 bits ($2000 holds $3300)
\ Stores set N and Z from the stored value
T{ $1000 ORG $97 B, $40 B, 0 R.A ! 3 CC! STEP CC@ 15 AND $2040 READ -> $05 0 }T \ STA: Z, V cleared, C stays
T{ $1000 ORG $ED B, $84 B, $4000 R.X ! $8001 D! 0 CC! STEP CC@ 15 AND $4000 READ16 -> $08 $8001 }T \ STD ,X
\ SEX, MUL, ABX
T{ $1000 ORG $1D B, $80 R.B ! 0 CC! STEP D@ CC@ 15 AND -> $FF80 $08 }T
T{ $1000 ORG $1D B, $00 R.B ! $55 R.A ! 0 CC! STEP D@ CC@ 15 AND -> $0000 $04 }T
T{ $1000 ORG $3D B, $0C R.A ! $0B R.B ! 0 CC! CY D@ CC@ 15 AND -> 11 $0084 $01 }T
T{ $1000 ORG $3D B, $FF R.A ! $FF R.B ! 8 CC! STEP D@ CC@ 15 AND -> $FE01 $08 }T \ N stays
T{ $1000 ORG $3D B, $00 R.A ! $FF R.B ! 0 CC! STEP D@ CC@ 15 AND -> $0000 $04 }T
T{ $1000 ORG $3A B, $FFF0 R.X ! $20 R.B ! CY R.X @ -> 3 $0010 }T

\ ---- TFR and EXG
CLEAR
T{ $1000 ORG $1F B, $12 B, $1234 R.X ! CY R.Y @ -> 6 $1234 }T  \ TFR X,Y
T{ $1000 ORG $1E B, $89 B, $12 R.A ! $34 R.B ! CY R.A @ R.B @ -> 8 $34 $12 }T \ EXG A,B
T{ $1000 ORG $1E B, $01 B, $1111 D! $2222 R.X ! STEP D@ R.X @ -> $2222 $1111 }T \ EXG D,X
T{ $1000 ORG $1F B, $A8 B, $C5 CC! STEP R.A @ -> $C5 }T        \ TFR CC,A
T{ $1000 ORG $1F B, $9A B, $0F R.B ! STEP CC@ -> $0F }T        \ TFR B,CC
T{ $1000 ORG $1F B, $15 B, $2000 R.X ! STEP R.PC @ -> $2000 }T \ TFR X,PC
T{ $1000 ORG $1F B, $81 B, $56 R.A ! STEP R.X @ -> $FF56 }T    \ TFR A,X: mixed sizes
T{ $1000 ORG $1F B, $19 B, $1234 R.X ! STEP R.B @ -> $34 }T    \ TFR X,B
T{ $1000 ORG $1E B, $81 B, $56 R.A ! $1234 R.X ! STEP R.A @ R.X @ -> $34 $FF56 }T \ EXG A,X
T{ $1000 ORG $1F B, $61 B, STEP R.X @ -> $FFFF }T              \ TFR (undefined),X

\ ---- PSH and PUL
CLEAR
T{ $1000 ORG $34 B, $FF B, $01 R.A ! $02 R.B ! $03 R.DP ! $0405 R.X ! $0607 R.Y ! $0809 R.U ! $0A CC!
   CY R.S @ -> 17 $2FF4 }T
T{ $2FF4 READ $2FF5 READ $2FF6 READ $2FF7 READ $2FF8 READ16 $2FFA READ16 $2FFC READ16 $2FFE READ16
   -> $0A $01 $02 $03 $0405 $0607 $0809 $1002 }T
T{ 0 R.A ! 0 R.B ! 0 R.DP ! 0 R.X ! 0 R.Y ! 0 R.U ! 0 CC! $35 B, $7F B, CY
   R.A @ R.B @ R.DP @ R.X @ R.Y @ R.U @ CC@ R.S @ -> 15 $01 $02 $03 $0405 $0607 $0809 $0A $2FFE }T
T{ $35 B, $80 B, CY R.PC @ R.S @ -> 7 $1002 $3000 }T        \ PULS PC
T{ $1000 ORG $36 B, $06 B, $4000 R.U ! $AB R.A ! $CD R.B ! CY R.U @ $3FFE READ $3FFF READ -> 7 $3FFE $AB $CD }T \ PSHU A,B
T{ $1000 ORG $36 B, $40 B, $4000 R.U ! CY $3FFE READ16 -> 7 $3000 }T \ PSHU S
T{ $1000 ORG $37 B, $40 B, $3FFE R.U ! $1234 $3FFE WRITE16 CY R.S @ R.U @ -> 7 $1234 $4000 }T \ PULU S
$3000 R.S !

\ ---- LEA
T{ $1000 ORG $30 B, $01 B, $FFFF R.X ! 0 CC! CY R.X @ CC@ -> 5 0 $04 }T   \ LEAX 1,X: Z
T{ $1000 ORG $30 B, $01 B, $0005 R.X ! 4 CC! STEP R.X @ CC@ -> 6 0 }T      \ LEAX: Z cleared
T{ $1000 ORG $32 B, $7F B, $3000 R.S ! 4 CC! CY R.S @ CC@ -> 5 $2FFF $04 }T \ LEAS -1,S: no flag
T{ $1000 ORG $33 B, $AB B, $1000 R.Y ! $0100 D! CY R.U @ -> 8 $1100 }T     \ LEAU D,Y
T{ $1000 ORG $30 B, $80 B, $2000 R.X ! CY R.X @ -> 6 $2000 }T              \ LEAX ,X+
$3000 R.S !

\ ---- Branches
T{ $1000 ORG $20 B, $10 B, CY R.PC @ -> 3 $1012 }T                   \ BRA
T{ $1000 ORG $26 B, $FE B, 4 CC! CY R.PC @ -> 3 $1002 }T             \ BNE, not taken
T{ $1000 ORG $26 B, $FE B, 0 CC! CY R.PC @ -> 3 $1000 }T             \ BNE, taken
T{ $1000 ORG $10 B, $27 B, $1000 2B, 4 CC! CY R.PC @ -> 6 $2004 }T   \ LBEQ, taken
T{ $1000 ORG $10 B, $27 B, $1000 2B, 0 CC! CY R.PC @ -> 5 $1004 }T   \ LBEQ, not taken
T{ $1000 ORG $10 B, $21 B, $1000 2B, CY R.PC @ -> 5 $1004 }T         \ LBRN
T{ $1000 ORG $10 B, $2D B, $FFFC 2B, 8 CC! CY R.PC @ -> 6 $1000 }T   \ LBLT, N <> V, backwards
T{ $1000 ORG $16 B, $F000 2B, CY R.PC @ -> 5 $0003 }T                \ LBRA, wraps
T{ $1000 ORG $17 B, $0100 2B, CY R.PC @ R.S @ $2FFE READ16 -> 9 $1103 $2FFE $1003 }T \ LBSR
T{ $1103 ORG $39 B, CY R.PC @ R.S @ -> 5 $1003 $3000 }T              \ RTS
T{ $1000 ORG $8D B, $10 B, CY R.PC @ $2FFE READ16 -> 7 $1012 $1002 }T \ BSR
$3000 R.S !
: COND ( cc opcode -- taken? ) $1000 ORG B, $10 B, CC! STEP R.PC @ $1012 = ;
T{ 0 $22 COND 1 $22 COND 4 $22 COND -> TRUE FALSE FALSE }T           \ BHI
T{ 0 $2C COND $0A $2C COND 8 $2C COND -> TRUE TRUE FALSE }T          \ BGE
T{ 0 $2E COND $04 $2E COND 2 $2E COND -> TRUE FALSE FALSE }T         \ BGT
T{ 0 $2F COND $04 $2F COND 2 $2F COND -> FALSE TRUE TRUE }T          \ BLE
T{ 0 $23 COND 1 $23 COND 4 $23 COND -> FALSE TRUE TRUE }T            \ BLS

\ ---- Cycles of more instructions (M6809PM Appendix C)
: CYC ( -- cycles ) $1000 ORG CY ; \ after the bytes were put at $1000
: AT1000 ( -- ) $1000 AT ! ;
$3000 R.S ! $2000 R.X ! $2000 R.Y ! 0 R.DP !
T{ AT1000 $12 B, CYC -> 2 }T                          \ NOP
T{ AT1000 $BD B, $1000 2B, CYC $3000 R.S ! -> 8 }T    \ JSR extended
T{ AT1000 $AD B, $84 B, CYC $3000 R.S ! -> 7 }T       \ JSR ,X
T{ AT1000 $9D B, $10 B, CYC $3000 R.S ! -> 7 }T       \ JSR direct
T{ AT1000 $7E B, $1000 2B, CYC -> 4 }T                \ JMP extended
T{ AT1000 $0E B, $10 B, CYC -> 3 }T                   \ JMP direct
T{ AT1000 $6E B, $89 B, $0010 2B, CYC -> 7 }T         \ JMP $10,X
T{ AT1000 $10 B, $8E B, $1234 2B, CYC -> 4 }T         \ LDY #
T{ AT1000 $10 B, $DE B, $00 B, CYC $3000 R.S ! -> 6 }T \ LDS direct
T{ AT1000 $11 B, $B3 B, $2000 2B, CYC -> 8 }T         \ CMPU extended
T{ AT1000 $10 B, $AF B, $84 B, CYC -> 6 }T            \ STY ,X
T{ AT1000 $10 B, $EF B, $84 B, CYC -> 6 }T            \ STS ,X
T{ AT1000 $CC B, $1234 2B, CYC -> 3 }T                \ LDD #
T{ AT1000 $FC B, $2000 2B, CYC -> 6 }T                \ LDD extended
T{ AT1000 $E3 B, $84 B, CYC -> 6 }T                   \ ADDD ,X
T{ AT1000 $7F B, $2100 2B, CYC -> 7 }T                \ CLR extended
T{ AT1000 $6C B, $84 B, CYC -> 6 }T                   \ INC ,X
T{ AT1000 $0D B, $10 B, CYC -> 6 }T                   \ TST direct
T{ AT1000 $1A B, $00 B, CYC -> 3 }T                   \ ORCC
T{ AT1000 $34 B, $06 B, CYC $3000 R.S ! -> 7 }T       \ PSHS A,B
T{ AT1000 $34 B, $30 B, CYC $3000 R.S ! -> 9 }T       \ PSHS X,Y
T{ AT1000 $B7 B, $2100 2B, CYC -> 5 }T                \ STA extended

\ ---- SWI, SWI2, SWI3 and RTI
CLEAR
$5000 $FFFA WRITE16 $5100 $FFF4 WRITE16 $5200 $FFF2 WRITE16 $3B $5000 WRITE $3B $5100 WRITE $3B $5200 WRITE
T{ $1000 ORG $3F B, $01 CC! CY R.PC @ R.S @ CC@ $2FF4 READ -> 19 $5000 $2FF4 $D1 $81 }T \ SWI: E pushed, I F set
T{ CY R.PC @ R.S @ CC@ -> 15 $1001 $3000 $81 }T                  \ RTI: entire state
T{ $1000 ORG $10 B, $3F B, 0 CC! CY R.PC @ CC@ -> 20 $5100 $80 }T \ SWI2: I F stay
T{ CY R.PC @ -> 15 $1002 }T
T{ $1000 ORG $11 B, $3F B, 0 CC! CY R.PC @ CC@ -> 20 $5200 $80 }T \ SWI3
T{ CY R.PC @ -> 15 $1002 }T

\ ---- Hardware interrupts
CLEAR
$6000 $FFF8 WRITE16 $6100 $FFF6 WRITE16 $6200 $FFFC WRITE16
$3B $6000 WRITE $3B $6100 WRITE $3B $6200 WRITE
$1000 ORG $12 B, $12 B, $12 B, $12 B,
T{ $1000 R.PC ! $10 CC! MAIN-CPU IRQ-ON CY R.PC @ -> 2 $1001 }T   \ IRQ masked
T{ 0 CC! CY R.PC @ R.S @ CC@ $2FF4 READ -> 19 $6000 $2FF4 $90 $80 }T \ IRQ: E, then I
MAIN-CPU IRQ-OFF
T{ CY R.PC @ R.S @ -> 15 $1001 $3000 }T
T{ 0 CC! MAIN-CPU FIRQ-ON CY R.PC @ R.S @ CC@ $2FFD READ -> 10 $6100 $2FFD $50 $00 }T \ FIRQ: no E
MAIN-CPU FIRQ-OFF
T{ CY R.PC @ R.S @ -> 6 $1001 $3000 }T
T{ 0 NMI-ARMED ! MAIN-CPU NMI-EDGE CY R.PC @ INT-LINES @ -> 2 $1002 0 }T           \ NMI before S was loaded: lost
T{ $1000 ORG $10 B, $CE B, $3000 2B, STEP MAIN-CPU NMI-EDGE CY R.PC @ CC@ $50 AND -> 19 $6200 $50 }T \ LDS arms NMI
T{ CY R.PC @ -> 15 $1004 }T
\ CWAI: everything stacked, then a wait to the end of the run; IRQ enters without stacking again
CLEAR
T{ $1000 ORG $3C B, $EF B, $12 B, $50 CC! CY R.S @ CC@ -> 20 $2FF4 $C0 }T
T{ CYCLES @ 100 + DUP RUN-UNTIL CYCLES @ = R.PC @ -> TRUE $1002 }T
T{ MAIN-CPU IRQ-ON CY R.PC @ R.S @ CC@ $10 AND -> 7 $6000 $2FF4 $10 }T
MAIN-CPU IRQ-OFF
T{ CY R.PC @ R.S @ -> 15 $1002 $3000 }T
\ SYNC: waits; a masked IRQ ends the wait and the next instruction runs
T{ $1000 ORG $13 B, $12 B, $10 CC! CY R.PC @ -> 4 $1001 }T
T{ CYCLES @ 50 + DUP RUN-UNTIL CYCLES @ = R.PC @ -> TRUE $1001 }T
T{ MAIN-CPU IRQ-ON CY R.PC @ INT-LINES @ -> 2 $1002 4 }T
MAIN-CPU IRQ-OFF

\ ---- RESET
T{ $8000 $FFFE WRITE16 0 CC! $12 R.DP ! CPU-RESET R.PC @ R.DP @ CC@ $50 AND NMI-ARMED @ -> $8000 0 $50 0 }T

\ ---- Two contexts with separate memory, registers, cycles and I/O
: IO-5A ( address -- byte ) DROP $5A ;
MAIN-CPU CPU-SWITCH CLEAR 0 CYCLES ! $AA $0100 WRITE $11 R.A !
SUB-CPU CPU-SWITCH CLEAR 0 CYCLES !
T{ $0100 READ -> 0 }T
$BB $0100 WRITE $22 R.A ! ' IO-5A IO-READ-XT ! $FD 1 MAP-IO
MAIN-CPU CPU-SWITCH
T{ $0100 READ R.A @ $FD00 READ -> $AA $11 0 }T
SUB-CPU CPU-SWITCH
T{ $0100 READ R.A @ $FD00 READ -> $BB $22 $5A }T
\ Both run a loop in turns: main INCA / BRA, sub INCB / BRA (5 cycles a turn)
$0200 ORG $5C B, $20 B, $FD B, 0 R.B ! $0200 R.PC !
MAIN-CPU CPU-SWITCH $0200 ORG $4C B, $20 B, $FD B, 0 R.A ! $0200 R.PC !
T{ 100 RUN-UNTIL R.A @ CYCLES @ -> 20 100 }T
T{ SUB-CPU CPU-SWITCH 50 RUN-UNTIL R.B @ CYCLES @ -> 10 50 }T
T{ MAIN-CPU CPU-SWITCH 200 RUN-UNTIL R.A @ CYCLES @ -> 40 200 }T
T{ SUB-CPU CPU-SWITCH R.B @ CYCLES @ R.A @ -> 10 50 $22 }T
\ A line of the CPU that does not run goes into its context
T{ MAIN-CPU CPU-SWITCH SUB-CPU IRQ-ON INT-LINES @ SUB-CPU CPU-SWITCH INT-LINES @ -> 0 4 }T
SUB-CPU IRQ-OFF MAIN-CPU CPU-SWITCH

\ ---- Fetch LDA #$5A across the wrap. I/O sees PC advanced and OP-PC fixed.
\ STOP-RUN on the opcode must still allow the operand and instruction to finish.
: FETCH-IO ( address -- byte )
 CASE
  $FFFF OF T{ R.PC @ OP-PC @ -> 0 $FFFF }T STOP-RUN $86 ENDOF
  0 OF T{ R.PC @ OP-PC @ -> 1 $FFFF }T $5A ENDOF
  ABORT" unexpected fetch address"
 ENDCASE ;
: FETCH-INIT ( -- ) $FFFF R.PC ! 0 OP-PC ! 0 R.A ! 0 CYCLES ! ;
' FETCH-IO IO-READ-XT ! $FF 1 MAP-IO 0 1 MAP-IO
FETCH-INIT STEP
T{ R.A @ R.PC @ CYCLES @ -> $5A 1 2 }T
FETCH-INIT 100 RUN-UNTIL
T{ R.A @ R.PC @ CYCLES @ RUN-LIMIT @ -> $5A 1 2 0 }T
PREVIOUS
CHECK-DONE
