\ FM7emu ROM loader (MIT). CRC32 from local FM-7 (2026-12-16) and AV (2026-12-28) sets.
\ Original images: docs/PLAN.md SHA1 table; alternatives: 7032AltROMs/roms (MIT).
CREATE BASIC-ROM $7C00 ALLOT
CREATE BOOT-ROM $200 ALLOT
CREATE SUB-ROM $2800 ALLOT
VARIABLE AV20EX
FALSE AV20EX !
VARIABLE FM7-DOS-BOOT
FALSE FM7-DOS-BOOT !
CREATE AV-INIT-ROM $2000 ALLOT
CREATE AV-SUB-B $2000 ALLOT
CREATE AV-SUB-CG $2000 ALLOT
VARIABLE AV-B-READY
FALSE AV-B-READY !
131072 CONSTANT KANJI-ROM-BYTES
CREATE KANJI-ROM KANJI-ROM-BYTES ALLOT
VARIABLE KANJI-PRESENT VARIABLE KANJI-ADDRESS
: ROM-KANJI-CLEAR ( -- )
 FALSE KANJI-PRESENT ! 0 KANJI-ADDRESS ! KANJI-ROM KANJI-ROM-BYTES $FF FILL ;
ROM-KANJI-CLEAR
-4801 CONSTANT ROM-SIZE-ERROR
-4802 CONSTANT ROM-CRC-ERROR
-4803 CONSTANT ROM-PATH-ERROR
CREATE ROM-PATH 2048 ALLOT
VARIABLE ROM-DIRECTORY-LENGTH
: ROM-PATH! { directory length -- }
 length 0< length 2000 > OR IF ROM-PATH-ERROR THROW THEN
 directory ROM-PATH length MOVE
 length IF ROM-PATH length + 1- C@ DUP 47 = SWAP 92 = OR ELSE FALSE THEN
 0= IF 47 ROM-PATH length + C! length 1+ TO length THEN
 length ROM-DIRECTORY-LENGTH ! ;
: ROM-NAME { name length -- path total }
 length ROM-DIRECTORY-LENGTH @ + 2048 > IF ROM-PATH-ERROR THROW THEN
 name ROM-PATH ROM-DIRECTORY-LENGTH @ + length MOVE
 ROM-PATH length ROM-DIRECTORY-LENGTH @ + ;
: ROM-EXISTS? ( name length -- flag )
 ROM-NAME R/O BIN OPEN-FILE IF DROP FALSE ELSE CLOSE-FILE THROW TRUE THEN ;
: ROM-READ { fid destination expected | low high -- }
 fid FILE-SIZE THROW TO high TO low
 high 0<> low expected <> OR IF ROM-SIZE-ERROR THROW THEN
 destination expected fid READ-FILE THROW expected <> IF ROM-SIZE-ERROR THROW THEN ;
: ROM-IMAGE { name length destination expected crc1 crc2 | fid code checksum -- }
 name length ROM-NAME R/O BIN OPEN-FILE THROW TO fid
 fid destination expected ['] ROM-READ CATCH TO code
 code IF 2DROP DROP THEN
 fid CLOSE-FILE code IF DROP code THROW ELSE THROW THEN
 0 destination expected CRC32 TO checksum
 checksum crc1 <> checksum crc2 <> AND IF ROM-CRC-ERROR THROW THEN ;
: ROM-LOAD-KANJI { | fid failure closing checksum -- }
 ROM-KANJI-CLEAR
 S" kanji.rom" ROM-NAME R/O BIN OPEN-FILE TO failure TO fid
 failure IF failure -514 = IF EXIT THEN failure THROW THEN
 fid KANJI-ROM KANJI-ROM-BYTES ['] ROM-READ CATCH TO failure
 failure IF 2DROP DROP THEN
 fid CLOSE-FILE TO closing failure 0= IF closing TO failure THEN
 failure 0= IF
  0 KANJI-ROM KANJI-ROM-BYTES CRC32 TO checksum
  checksum $62402AC9 <> checksum $3EBFCFA4 <> AND IF ROM-CRC-ERROR TO failure THEN
 THEN
 failure IF ROM-KANJI-CLEAR failure THROW THEN TRUE KANJI-PRESENT ! ;
: ROM-LOAD-DOS ( -- )
 S" boot_dos_a.rom" ROM-EXISTS? IF S" boot_dos_a.rom" ELSE
  S" boot_dos.rom" ROM-EXISTS? 0= IF
   ." --boot dos requires boot_dos_a.rom or boot_dos.rom in the ROM directory." CR
   ROM-PATH-ERROR THROW
  THEN S" boot_dos.rom"
 THEN BOOT-ROM $200 $BF441864 $8D64D2CE ROM-IMAGE ;
: ROM-LOAD-FM7 ( -- )
 S" fbasic300.rom" ROM-EXISTS? IF S" fbasic300.rom" ELSE
 S" fbasic30.rom" ROM-EXISTS? IF S" fbasic30.rom" ELSE S" 7tbasic3.rom" THEN THEN
 BASIC-ROM $7C00 $87C98494 $5A75611F ROM-IMAGE
 FM7-DOS-BOOT @ IF ROM-LOAD-DOS ELSE
  S" boot_bas.rom" BOOT-ROM $200 $C70F0C74 $8016D771 ROM-IMAGE
 THEN ;
: ROM-LOAD-AV-INIT ( -- )
 \ Upstream 7032 also has an initiate.rom for a different model.
 S" initex.rom" ROM-EXISTS? IF S" initex.rom" ELSE S" initiate.rom" THEN
 AV-INIT-ROM $2000 $785CB06C $F1A94B11 ROM-IMAGE ;
: ROM-LOAD-AV ( -- )
 S" fbasic30.rom" ROM-EXISTS? IF S" fbasic30.rom" ELSE S" 7tbasic3.rom" THEN
 BASIC-ROM $7C00 $A96D19B6 $5A75611F ROM-IMAGE
 ROM-LOAD-AV-INIT ;
: ROM-LOAD-AV-B ( -- )
 \ A Type-C-only installation needs neither part of the Type-B pair.
 FALSE AV-B-READY !
 S" subsys_b.rom" ROM-EXISTS? 0= IF EXIT THEN
 S" subsyscg.rom" ROM-EXISTS? 0= IF EXIT THEN
 S" subsys_b.rom" AV-SUB-B $2000 $9BE69FAC $2D041A1A ROM-IMAGE
 \ The original Type-B executes keyboard code from the CG window. A
 \ font-only alternative CG image cannot be substituted for that window.
 S" subsyscg.rom" AV-SUB-CG $2000
 0 AV-SUB-B $2000 CRC32 $9BE69FAC = IF $E9F16C42 ELSE $8F261273 THEN DUP ROM-IMAGE
 TRUE AV-B-READY ! ;
: ROM-LOAD ( directory length -- )
 FALSE AV-B-READY !
 ROM-KANJI-CLEAR
 ROM-PATH!
 AV20EX @ IF ROM-LOAD-AV ELSE ROM-LOAD-FM7 THEN
 S" subsys_c.rom" SUB-ROM $2800 $24CEC93F $C3C39870 ROM-IMAGE
 ROM-LOAD-KANJI
 AV20EX @ IF ROM-LOAD-AV-B THEN ;
