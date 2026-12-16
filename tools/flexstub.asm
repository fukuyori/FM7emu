* Stand-ins for the FLEX entries that cputest.txt calls (MIT, Sigma FM-7).
* Output goes to I/O ports that the test runner maps at $FF00-$FF03:
*   $FF00 W  character      $FF01 W  stop the run (WARMS)
*   $FF02/$FF03 W  16-bit number to print in decimal (written high, then low)
OUTCH   equ   $FF00
STOP    equ   $FF01
NUMHI   equ   $FF02
NUMLO   equ   $FF03
EOT     equ   $04

        org   $CD03
        jmp   warms
        org   $CD18
        jmp   putchr
        org   $CD1E
        jmp   pstrng
        org   $CD24
        jmp   pcrlf
        org   $CD39
        jmp   outdec

        org   $C000
warms   sta   STOP
        bra   warms
putchr  sta   OUTCH
        rts
pcrlf   pshs  a
        lda   #13
        sta   OUTCH
        lda   #10
        sta   OUTCH
        puls  a,pc
pstrng  bsr   pcrlf
        pshs  a
pst1    lda   ,x+
        cmpa  #EOT
        beq   pst2
        sta   OUTCH
        bra   pst1
pst2    puls  a,pc
outdec  pshs  d
        ldd   ,x
        sta   NUMHI
        stb   NUMLO
        puls  d,pc
