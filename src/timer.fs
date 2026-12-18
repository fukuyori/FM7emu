\ FM-7 main timer and IRQ cause acknowledgement. FM7emu (MIT).
\ SS p.1-28: approximately 2.03 ms. MAME fm7.cpp uses 2,034,500 ns,
\ giving 4069 cycles at 2 MHz. Only device facts were consulted; no code copied.
4069 CONSTANT TIMER-PERIOD
VARIABLE TIMER-NEXT
: TIMER-RESET ( -- )
 TIMER-PERIOD TIMER-NEXT ! FALSE TIMER-PENDING ! MAIN-IRQ-UPDATE ;
: TIMER-TO ( elapsed-main-cycles -- )
 \ Absolute elapsed clock since reset. Skip masked periods without queuing events.
 DUP TIMER-NEXT @ >= IF
  TIMER-NEXT @ - TIMER-PERIOD / 1+ TIMER-PERIOD * TIMER-NEXT +!
  MAIN-IRQ-MASK @ 4 AND IF TRUE TIMER-PENDING ! MAIN-IRQ-UPDATE THEN
 ELSE DROP THEN ;
: MAIN-IRQ-STATUS ( -- byte )
 \ FD03 returns active-low causes, then clears the timer latch. Keyboard ACK
 \ remains at its data ports. A latched timer survives subsequent mask changes.
 KEY-IRQ-STATUS TIMER-PENDING @ IF 4 INVERT AND THEN
 \ The internal MFD card shares EXT IRQ; FD03 does not acknowledge its INTRQ.
 MAIN-EXTERNAL-IRQ? IF 8 INVERT AND THEN
 FALSE TIMER-PENDING ! MAIN-IRQ-UPDATE ;
