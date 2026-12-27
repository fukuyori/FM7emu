\ Profile keys use the selected uncompressed image, not the archive. MIT.
INCLUDE src/player.fs
INCLUDE tests/check.fs
ALSO GRAPHICS ALSO EXTENSION ALSO FM7 DEFINITIONS
CREATE PM-IMAGES 1920 ALLOT
: PM-MEDIA { | archive -- }
 PM-IMAGES 1920 ERASE
 2 0 DO PM-IMAGES I 960 * + { part }
  960 part 28 + L! 688 part 32 + L!
  1 part 690 + C! 1 part 692 + C! 1 part 703 + C!
  part 704 + 256 65 I + FILL
 LOOP
 S" build/pm-images.zip" ZIP-CREATE THROW TO archive
 PM-IMAGES 1920 S" pair.d77" archive ZIP-ADD THROW
 S" XM7 TAPE IMAGE 0" S" test.t77" archive ZIP-ADD THROW
 archive ZIP-CLOSE THROW ;
: PM-ID ( -- addr u ) S" lindex $::fm7profiles::current 0" TCL-EVAL ;
PM-MEDIA
S" build/pm-images.zip" 0 0 DISK-OPEN
S" build/pm-images.zip" 1 1 DISK-OPEN
S" build/pm-images.zip" 0 TAPE-OPEN
S" build/pad-media-test/gamepads.conf" PAD-UI-PATH PLAYER-PATH!
PAD-UI-INIT
S" set ::fm7pad::config_path [file join build pm-[pid]-[clock clicks] gamepads.conf]" TCL
PAD-UI-MEDIA
T{ PM-ID S" common" COMPARE -> 0 }T
T{ S" set ::fm7profiles::media" TCL-EVAL S" 24b4d6c4-16 837ef19f-960 3692f63d-960" COMPARE -> 0 }T
S" foreach id $::fm7profiles::media code {32 122 120} {::fm7profiles::save $id test [linsert [lrepeat 79 0] 0 $code]}" TCL
S" ::fm7pad::write_config {version 1 ports {}}; set ::fm7pad::config_path" TCL-EVAL PAD-UI-PATH PLAYER-PATH!
DISK-TK-CLEANUP PAD-UI-STARTUP
T{ PM-ID S" 24b4d6c4-16" COMPARE 0 0 HOST-PAD-KEY@ -> 0 32 }T
TAPE-CLOSE PAD-UI-MEDIA
T{ PM-ID S" 837ef19f-960" COMPARE 0 0 HOST-PAD-KEY@ -> 0 122 }T
1 DISK-DISCARD PAD-UI-MEDIA
T{ PM-ID S" 3692f63d-960" COMPARE 0 0 HOST-PAD-KEY@ -> 0 120 }T
0 DISK-STATE DISK>BUFFER + @ 704 + 0 SWAP C! PAD-UI-MEDIA
T{ PM-ID S" 3692f63d-960" COMPARE -> 0 }T
0 DISK-DISCARD PAD-UI-MEDIA
T{ PM-ID S" common" COMPARE 0 0 HOST-PAD-KEY@ -> 0 0 }T
S" file delete $::fm7pad::config_path" TCL
S" foreach id {24b4d6c4-16 837ef19f-960 3692f63d-960} {file delete [::fm7profiles::path $id]}; file delete [file dirname [::fm7profiles::path common]] [file dirname $::fm7pad::config_path]" TCL
DISK-TK-CLEANUP
T{ DEPTH -> 0 }T
CHECK-DONE
