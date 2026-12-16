\ FM-7 shared RAM and CPU handshake. FM7emu (MIT).
\ Hardware references: docs/SOURCES.md, main/sub I/O and interrupts.
CREATE SHARED-RAM 128 ALLOT
VARIABLE SUB-HALTED
VARIABLE SUB-BUSY
VARIABLE MAIN-ATTENTION
: SHARED-RESET ( -- )
 SHARED-RAM 128 ERASE FALSE SUB-HALTED ! TRUE SUB-BUSY ! FALSE MAIN-ATTENTION !
 SUB-CPU IRQ-OFF MAIN-CPU FIRQ-OFF ;
: SUB-CONTROL! ( byte -- )
 DUP $80 AND 0<> SUB-HALTED ! $40 AND IF SUB-CPU IRQ-ON THEN STOP-RUN ;
\ 7032 src/devtest/subsys/subsysrt.inc: FD05 bit7 is also high while HALTed.
: SUB-STATUS ( -- byte ) SUB-BUSY @ SUB-HALTED @ OR IF $80 ELSE 0 THEN ;
: ATTENTION-ON ( -- ) TRUE MAIN-ATTENTION ! MAIN-CPU FIRQ-ON ;
\ MAME fd04_r: reading the cause register acknowledges ATTENTION.
\ BREAK must be merged into the FIRQ line when the keyboard is implemented.
: ATTENTION-ACK ( -- ) FALSE MAIN-ATTENTION ! MAIN-CPU FIRQ-OFF ;
