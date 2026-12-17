\ Sigma FM-7. Load from the project root: INCLUDE src/fm7.fs puts the words into the vocabulary FM7.
\ FM7emu (MIT). The 6809 core is ported from the emulator of Chris Marrin (MIT), see src/cpu/6809.fs.
REQUIRE-EXTENSION
BASE @ DECIMAL
INCLUDE src/d88.fs
VOCABULARY FM7
ALSO EXTENSION ALSO FM7 DEFINITIONS
INCLUDE src/cpu/bus.fs
INCLUDE src/cpu/6809.fs
INCLUDE src/rom.fs
INCLUDE src/kanji.fs
INCLUDE src/disks.fs
INCLUDE src/shared.fs
INCLUDE src/keyboard.fs
INCLUDE src/timer.fs
INCLUDE src/fdc.fs
INCLUDE src/fdc-transfer.fs
INCLUDE src/video.fs
INCLUDE src/psg.fs
INCLUDE src/beep.fs
INCLUDE src/synth.fs
INCLUDE src/main.fs
INCLUDE src/sub.fs
INCLUDE src/machine.fs
PREVIOUS PREVIOUS DEFINITIONS
BASE !
