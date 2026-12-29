# sigma play.fs --script disks/scripts/os9.boot
BOOT DOS
DISK 0 "disks/OS9L1V12.D88"
RESET
TIMEOUT 60000
WAIT "Time ?"
KEY ENTER
WAIT "OS9:"
