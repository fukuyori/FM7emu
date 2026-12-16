\ Real ROM acceptance: input a program, LIST, RUN and draw through BASIC. FM7emu (MIT).
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
: BASIC-ROMS? ( -- flag )
 S" roms/fm7" ROM-PATH! S" fbasic300.rom" ROM-EXISTS?
 S" boot_bas.rom" ROM-EXISTS? AND S" subsys_c.rom" ROM-EXISTS? AND ;
BASIC-ROMS? [IF]
 S" roms/fm7" ROM-LOAD FM7-POWER
 S" tests/data/basic.txt" TYPE-LOAD
 : RUN-BASIC-CHECK ( -- ) 700 0 DO MACHINE-FRAME TYPE-FEED LOOP ;
 RUN-BASIC-CHECK
 T{ TYPE-POSITION @ TYPE-LENGTH @ = -> TRUE }T
 T{ S" 10 PRINT 12345+67890" CONSOLE-HAS? -> TRUE }T
 T{ S" 80235 " CONSOLE-HAS? -> TRUE }T
 T{ S" Syntax Error" CONSOLE-HAS? -> FALSE }T
 T{ S" Type Mismatch" CONSOLE-HAS? -> FALSE }T
 VIDEO-RENDER
 \ The prompt redraws the first pixels; check the red line away from that text.
 T{ VIDEO-PIXELS 190 640 * + 320 + C@ -> 2 }T
 T{ VIDEO-PIXELS 199 640 * + 639 + C@ -> 2 }T
 PLAYER-RESET
 T{ TYPE-BUFFER @ TYPE-INPUT-REQUESTED @ KEY-PENDING @ -> 0 FALSE FALSE }T
 : CTRL-F11-HELD? ( scan -- flag ) DUP SC-F11 = SWAP SC-LCTRL = OR ;
 ' CTRL-F11-HELD? IS HOST-SCAN?
 HOST-KEYS-READ
 T{ HOST-RESET-REQUEST @ -> TRUE }T
 PLAYER-RESET HOST-KEYS-READ
 T{ HOST-RESET-REQUEST @ -> FALSE }T
[ELSE] .( skip BASIC acceptance: local ROMs unavailable) CR [THEN]
CHECK-DONE
