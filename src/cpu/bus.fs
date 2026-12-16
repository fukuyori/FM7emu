\ 6809 bus: 64 KiB of 256 pages of 256 bytes, with page tables for each CPU.
\ Written for FM7emu (MIT), after src/cpu/bus.fs of the C64emu project (MIT). Not from the
\ 6809 emulator of Chris Marrin.
\
\ Only one CPU runs at a time. Its state lives in one block of cells, CPU-LIVE; the words of
\ the CPU and the bus use the cells of that block. CPU-SWITCH (6809.fs) copies the block to the
\ context of the CPU that stops and fills it from the context of the CPU that starts.
\
\ Each page table has one cell for each page: host address of the page minus its guest address,
\ so that entry + guest address is the host address of the byte. 0 in the read or write table
\ means that the page is not plain memory, and the I/O word of the CPU is called.
\ Host addresses in Sigma start above 65535, so a real entry is never 0.
CREATE CPU-LIVE 64 CELLS ALLOT CPU-LIVE 64 CELLS ERASE
VARIABLE #CPU-CELLS 0 #CPU-CELLS !
: CPU-CELL ( "name" -- ) \ a cell of the running CPU, saved and loaded by CPU-SWITCH
 #CPU-CELLS @ 64 < 0= ABORT" CPU-LIVE is full" CPU-LIVE #CPU-CELLS @ CELLS + CONSTANT 1 #CPU-CELLS +! ;

CPU-CELL CYCLES      \ cycles of this CPU since its start
CPU-CELL READ-PAGES  \ address of the read table (256 cells)
CPU-CELL WRITE-PAGES \ address of the write table (256 cells)
CPU-CELL IO-READ-XT  \ ( address -- byte )
CPU-CELL IO-WRITE-XT \ ( byte address -- )
CPU-CELL CPU-RAM     \ address of the 64 KiB of RAM that belongs to the CPU

: PAGE-ENTRY! ( host page table -- ) OVER CELLS + >R 8 LSHIFT - R> ! ;
: MAP-READ ( host page -- ) READ-PAGES @ PAGE-ENTRY! ;
\ A page with plain writes must have plain reads, too, of the same or of other memory.
: MAP-WRITE ( host page -- ) WRITE-PAGES @ PAGE-ENTRY! ;
: MAP-RAM ( host page count -- )
 0 ?DO 2DUP MAP-READ 2DUP MAP-WRITE 1+ SWAP 256 + SWAP LOOP 2DROP ;
: MAP-ROM ( host page count -- ) \ writes go to the I/O word
 0 ?DO 2DUP MAP-READ DUP CELLS WRITE-PAGES @ + 0 SWAP ! 1+ SWAP 256 + SWAP LOOP 2DROP ;
: MAP-IO ( page count -- )
 0 ?DO DUP CELLS READ-PAGES @ + 0 SWAP ! DUP CELLS WRITE-PAGES @ + 0 SWAP ! 1+ LOOP DROP ;

: NO-IO-READ ( address -- byte ) DROP 0 ;
: NO-IO-WRITE ( byte address -- ) 2DROP ;
: BUS-RESET ( -- ) \ the running CPU: its own 64 KiB of RAM, no I/O
 CPU-RAM @ 0 256 MAP-RAM ['] NO-IO-READ IO-READ-XT ! ['] NO-IO-WRITE IO-WRITE-XT ! ;

\ The CPU adds the cycles of an instruction before its data accesses, so an I/O word sees
\ CYCLES at (about) the end of the instruction.
: IO-READ ( address -- byte ) IO-READ-XT @ EXECUTE ;
: IO-WRITE ( byte address -- ) IO-WRITE-XT @ EXECUTE ;
: READ ( address -- byte ) DUP 8 RSHIFT CELLS READ-PAGES @ + @ DUP IF + C@ ELSE DROP IO-READ THEN ;
: WRITE ( byte address -- ) DUP 8 RSHIFT CELLS WRITE-PAGES @ + @ DUP IF + C! ELSE DROP IO-WRITE THEN ;
\ 16-bit values are big-endian; the high byte is read and written first. The address wraps at 64 KiB.
: READ16 ( address -- n ) DUP READ 8 LSHIFT SWAP 1+ 65535 AND READ OR ;
: WRITE16 ( n address -- ) OVER 8 RSHIFT OVER WRITE 1+ 65535 AND SWAP 255 AND SWAP WRITE ;
