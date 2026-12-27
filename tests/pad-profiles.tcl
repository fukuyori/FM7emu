# Run with tclsh tests/pad-profiles.tcl. No Tk, hardware or user files. MIT.
set root [file dirname [file dirname [file normalize [info script]]]]
source -encoding utf-8 [file join $root src gamepad-settings.tcl]
set work [file join $root build profiles-[pid]-[clock clicks]]
set ::fm7pad::config_path [file join $work gamepads.conf]
set folder [file join $work gamepads]
set checks 0
proc equal {actual expected} {
    if {$actual ne $expected} {error "Expected <$expected>, got <$actual>"}
    incr ::checks
}
proc raw {path} {
    set f [open $path rb]
    try {return [read $f]} finally {close $f}
}
proc putraw {path bytes} {
    set f [open $path wb]
    try {puts -nonewline $f $bytes} finally {close $f}
}
set common \u5171\u901a
set one "\u98db\u884c A"
set two {test $d; [set ::injected 1]}
set injected 0
set tape 0123aabb-654321
set d1 00abcd12-1024
set d0 deadbeef-1024
set noMatch 00abcd12-512
set zero [lrepeat 80 0]
set a [lreplace $zero 0 2 1 127 257]
set b [lreplace $zero 77 79 266 32 13]
set blank [list common $common $zero]
set fallback [list common $common $a]
set target [file join $folder $d1.pad]
set empty [list {} {} {}]

equal [::fm7profiles::resolve $empty] $blank
equal [::fm7profiles::names $d1] {}
equal [::fm7profiles::load $d1 {}] {}
equal [file exists $work] 0
foreach invalid [list ../dir 00AB0000-54 abcdef01--5 "00000000-7\n" $empty {}] {
    equal [catch {::fm7profiles::save $invalid x $b}] 1
}
equal [catch {::fm7profiles::save common other $b}] 1
equal [file exists $work] 0
::fm7profiles::save common $common $b
::fm7profiles::save common $common $a
equal [::fm7profiles::resolve $empty] $fallback
equal [::fm7profiles::names common] [list $common]
equal [file exists $::fm7pad::config_path] 0
::fm7profiles::save $d0 Drive0 $a
::fm7profiles::save $d1 $one $a
::fm7profiles::save $d1 $two $b
::fm7profiles::save $tape Tape $zero
equal [file isfile $target] 1
equal [::fm7profiles::resolve [list $tape $d1 $d0]] [list $tape Tape $zero]
equal [::fm7profiles::resolve [list {} $d1 $d0]] [list $d1 $two $b]
equal [::fm7profiles::resolve [list {} $noMatch $d0]] [list $d0 Drive0 $a]
equal [::fm7profiles::resolve [list {} $noMatch {}]] $fallback
equal [::fm7profiles::names $d1] [list $one $two]
equal [::fm7profiles::load $d1 {}] $b
equal [::fm7profiles::load $d1 $one] $a
equal [::fm7profiles::load $d1 absent] {}
::fm7profiles::save $d1 $one $zero
equal [::fm7profiles::load $d1 $two] $b
equal [::fm7profiles::resolve [list {} $d1 {}]] [list $d1 $one $zero]
equal $injected 0
set original [raw $target]
foreach bad [list {} " " "two\nlines"] {
    equal [catch {::fm7profiles::save $d1 $bad $a}] 1
}
foreach mapping [list [lrange $b 1 end] [linsert $b 0 0]] {
    equal [catch {::fm7profiles::save $d1 $one $mapping}] 1
}
foreach code {-1 128 256 267 1234 0x20 1.2 09 foo {}} {
    equal [catch {::fm7profiles::save $d1 $one [lreplace $a 40 40 $code]}] 1
}
equal [raw $target] $original

# Simulate a failed rename even on hosts where files can always be replaced.
proc ::fm7profiles::file {op args} {
    if {$op eq "rename"} {error "simulated rename failure"}
    ::file $op {*}$args
}
try {
    equal [catch {::fm7profiles::save $d1 $one $a} why] 1
    equal $why "simulated rename failure"
} finally {
    rename ::fm7profiles::file {}
}
equal [raw $target] $original
equal [glob -nocomplain -directory $folder *.tmp] {}

# Even an invalid unselected entry makes the whole file read-only.
set badSlot [dict create version 1 selected good mappings [dict create good $a bad {2}]]
set dup [list version 1 selected good mappings [list good $a good $b]]
set missing [dict create version 1 selected missing mappings [dict create good $a]]
foreach bad [list {} "\{" $badSlot $dup $missing [dict replace $missing version 2] \
                 {[set ::injected 1]} [string repeat x 1048577]] {
    putraw $target $bad
    equal [::fm7profiles::resolve [list {} $d1 $d0]] [list $d0 Drive0 $a]
    equal [string match "*$d1*" $::fm7profiles::warning] 1
    equal [::fm7profiles::names $d1] {}
    equal [::fm7profiles::load $d1 $one] {}
    equal [catch {::fm7profiles::save $d1 $one $a}] 1
    equal [raw $target] $bad
}
equal $injected 0
putraw $target $original
equal [::fm7profiles::resolve [list {} $d1 {}]] [list $d1 $one $zero]
equal $::fm7profiles::warning {}
putraw [file join $folder common.pad] bad
equal [::fm7profiles::resolve $empty] $blank
equal [string match *common* $::fm7profiles::warning] 1
foreach id [list common $tape $d1 $d0] {file delete [file join $folder $id.pad]}
file delete $folder $work
puts "pad profiles: $checks checks passed"
