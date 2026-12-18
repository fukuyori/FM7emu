\ Self-authored four-second FM/SSG/base-PSG check, writes a WAV without ROMs (MIT).
\ Usage: sigma tools/fm-sound-check.fs. Open build/fm-card-check.wav to listen.
INCLUDE src/player.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
CREATE FC-PCM 384000 ALLOT VARIABLE FC-BYTES
CREATE FC-WAV 44 ALLOT CREATE FC-NOTES 617 , 777 , 925 ,
: FC-CAPTURE { data frames -- }
 FC-BYTES @ frames 2* + 384000 > ABORT" sound-check buffer overflow"
 data FC-PCM FC-BYTES @ + frames 2* MOVE frames 2* FC-BYTES +! ;
: FC16! ( value address -- ) >R DUP $FF AND R@ C! 8 RSHIFT R> 1+ C! ;
: FC32! ( value address -- ) >R DUP $FFFF AND R@ FC16! 16 RSHIFT R> 2 + FC16! ;
: FC-REG! { value reg -- }
 reg $FD16 WRITE 3 $FD15 WRITE 0 $FD15 WRITE
 value $FD16 WRITE 2 $FD15 WRITE 0 $FD15 WRITE ;
: FC-PSG! { value reg -- }
 reg $FD0E WRITE 3 $FD0D WRITE 0 $FD0D WRITE
 value $FD0E WRITE 2 $FD0D WRITE 0 $FD0D WRITE ;
: FC-TIME ( cycles -- ) CYCLES +! CYCLES @ SYNTH-FRAME ;
: FC-PATCH { channel -- }
 7 $B0 channel + FC-REG!
 4 0 DO
  1 $30 I 4 * + channel + FC-REG! 16 $40 I 4 * + channel + FC-REG!
  31 $50 I 4 * + channel + FC-REG! 0 $60 I 4 * + channel + FC-REG!
  0 $70 I 4 * + channel + FC-REG! 15 $80 I 4 * + channel + FC-REG!
 LOOP ;
: FC-NOTE { fnum channel -- }
 fnum 8 RSHIFT $30 OR $A4 channel + FC-REG!
 fnum $FF AND $A0 channel + FC-REG! $F0 channel OR $28 FC-REG! ;
: FC-SEQUENCE ( -- )
 TRUE FM-CARD-PRESENT ! FM7-POWER ['] FC-CAPTURE IS SYNTH-SINK 0 FC-BYTES !
 0 FC-PATCH
 3 0 DO FC-NOTES I CELLS + @ 0 FC-NOTE 1000000 FC-TIME
  0 $28 FC-REG! 250000 FC-TIME LOOP
 \ Card SSG: three separate square-wave notes, 0.375 seconds each.
 $3E 7 FC-REG!
 3 0 DO 100 I 20 * - 0 FC-REG! 0 1 FC-REG! 15 8 FC-REG!
  750000 FC-TIME LOOP
 0 8 FC-REG!
 \ Final second combines 3 FM, 3 card SSG, 3 base PSG and continuous BEEP.
 3 0 DO I FC-PATCH FC-NOTES I CELLS + @ I FC-NOTE
  100 I 20 * - I 2* FC-REG! 0 I 2* 1+ FC-REG! 15 8 I + FC-REG!
  200 I 40 * - I 2* FC-PSG! 0 I 2* 1+ FC-PSG! 15 8 I + FC-PSG!
 LOOP $38 7 FC-REG! $38 7 FC-PSG! $81 $FD03 WRITE 2000000 FC-TIME
 0 $FD03 WRITE ;
: FC-WRITE-WAV { | fid -- }
 FC-WAV 44 ERASE S" RIFF" FC-WAV SWAP MOVE FC-BYTES @ 36 + FC-WAV 4 + FC32!
 S" WAVEfmt " FC-WAV 8 + SWAP MOVE 16 FC-WAV 16 + FC32!
 1 FC-WAV 20 + FC16! 1 FC-WAV 22 + FC16! 48000 FC-WAV 24 + FC32!
 96000 FC-WAV 28 + FC32! 2 FC-WAV 32 + FC16! 16 FC-WAV 34 + FC16!
 S" data" FC-WAV 36 + SWAP MOVE FC-BYTES @ FC-WAV 40 + FC32!
 S" build/fm-card-check.wav" W/O BIN CREATE-FILE THROW TO fid
 FC-WAV 44 fid WRITE-FILE THROW FC-PCM FC-BYTES @ fid WRITE-FILE THROW
 fid CLOSE-FILE THROW
 ." wrote build/fm-card-check.wav: FM notes, card SSG notes, then combined sound" CR ;
FC-SEQUENCE FC-WRITE-WAV BYE
