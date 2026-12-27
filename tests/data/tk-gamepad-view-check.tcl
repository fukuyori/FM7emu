# Gamepad view/data persistence; no physical device simulation in Tcl. MIT.
namespace eval ::fm7pad {variable checks 0; variable captured {}}
proc ::fm7pad::check {condition} {
    variable checks
    if {![uplevel 1 [list expr $condition]]} {error "gamepad view check failed: $condition"}
    incr checks
}
proc ::fm7pad::capture {message} {variable captured; lappend captured $message}
set oldCommand $::fm7ui::eventCommand
set ::fm7ui::eventCommand ::fm7pad::capture
set oldPath $::fm7pad::config_path
set ::fm7pad::config_path [file join [pwd] build gamepad-view-[pid].conf]
set testPath $::fm7pad::config_path
set good [dict create version 1 ports [dict create 0 [dict create guid 03000000000000000000000000000000 b1 2 b2 9]]]
set ::fm7pad::checks 0
set ::fm7pad::captured {}
try {
    ::fm7pad::check {[dict get [::fm7pad::read_config] ports] eq {}}
    ::fm7pad::check {[catch {::fm7pad::validate {version 2 ports {}}}]}
    ::fm7pad::check {[catch {::fm7pad::validate {version 1 ports {2 {guid x b1 0 b2 1}}}}]}
    ::fm7pad::check {[catch {::fm7pad::validate {version 1 ports {0 {guid x b1 0 b2 1}}}}]}
    dict set good ports 0 b1 32
    ::fm7pad::check {[catch {::fm7pad::validate $good}]}
    dict set good ports 0 b1 2
    ::fm7pad::write_config $good
    ::fm7pad::check {[::fm7pad::read_config] eq $good}
    ::fm7pad::restore
    ::fm7pad::check {[llength $::fm7pad::captured] == 2}
    ::fm7pad::check {[lindex $::fm7pad::captured 0] eq {padrestore 0 03000000000000000000000000000000 2 9}}
    ::fm7pad::check {[lindex $::fm7pad::captured 1] eq {padrestore 1 - -1 -1}}
    ::fm7pad::set_devices {{0 17 03000000000000000000000000000000 {USB [safe] 日本語} 0}}
    ::fm7pad::open
    ::fm7pad::check {[winfo exists .fm7pad] && [lindex $::fm7pad::captured end] eq {padopen}}
    ::fm7pad::check {[.fm7pad.p0.learn0 instate !disabled] && [.fm7pad.p1.learn0 instate disabled]}
    ::fm7pad::learn 0 0
    ::fm7pad::check {[lindex $::fm7pad::captured end] eq {padlearn 0 0} && [.fm7pad.actions.save instate disabled]}
    ::fm7pad::capture_status 0 0 release
    ::fm7pad::check {[string match *離し* $::fm7pad::message]}
    ::fm7pad::capture_status 0 0 multiple
    ::fm7pad::check {[string match *複数* $::fm7pad::message]}
    ::fm7pad::capture_status 0 0 done 4
    ::fm7pad::check {[dict get $::fm7pad::draft ports 0 b1] == 4 && [.fm7pad.actions.save instate !disabled]}
    # Periodic connection refresh must not erase capture instructions/results.
    foreach phase {release waiting multiple done} {
        ::fm7pad::capture_status 0 0 $phase 4
        set instruction $::fm7pad::message
        ::fm7pad::set_port 0 03000000000000000000000000000000 4 9 1 {}
        ::fm7pad::set_port 1 {} -1 -1 0 {}
        ::fm7pad::check {$::fm7pad::message eq $instruction}
    }
    ::fm7pad::set_port 0 03000000000000000000000000000000 4 9 0 {機器を特定できません。選び直してください。}
    set portError $::fm7pad::connection(0)
    ::fm7pad::set_port 1 {} -1 -1 0 {}
    ::fm7pad::check {$::fm7pad::connection(0) eq $portError && [string match *特定* $::fm7pad::connection(0)]}
    # Selection is asynchronous: stale refreshes cannot acknowledge a new device.
    ::fm7pad::set_devices {{0 17 03000000000000000000000000000000 A 0} {1 18 aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa B 0}}
    .fm7pad.p0.device current 2
    ::fm7pad::choose 0
    ::fm7pad::check {[dict get $::fm7pad::draft ports 0 guid] eq {aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa} && [dict get $::fm7pad::draft ports 0 b1] == -1}
    ::fm7pad::check {[.fm7pad.actions.save instate disabled] && [.fm7pad.p0.learn0 instate disabled]}
    ::fm7pad::save
    ::fm7pad::check {[winfo exists .fm7pad] && [::fm7pad::read_config] eq $good}
    ::fm7pad::set_port 0 03000000000000000000000000000000 4 9 1 {}
    ::fm7pad::check {$::fm7pad::pending(0) ne "" && [dict get $::fm7pad::draft ports 0 guid] eq {aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa} && [.fm7pad.actions.save instate disabled]}
    ::fm7pad::set_port 0 aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa 4 9 1 {}
    ::fm7pad::check {$::fm7pad::pending(0) ne "" && [.fm7pad.actions.save instate disabled]}
    ::fm7pad::set_port 0 aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa -1 -1 1 {}
    ::fm7pad::check {$::fm7pad::pending(0) eq "" && [.fm7pad.p0.learn0 instate !disabled] && [.fm7pad.actions.save instate !disabled] && [.fm7pad.keysButton instate !disabled]}
    ::fm7pad::disconnect 0
    ::fm7pad::check {$::fm7pad::pending(0) eq "-" && [.fm7pad.actions.save instate disabled]}
    ::fm7pad::set_port 0 aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa -1 -1 1 {}
    ::fm7pad::check {$::fm7pad::pending(0) eq "-" && ![dict exists $::fm7pad::draft ports 0]}
    ::fm7pad::set_port 0 {} -1 -1 0 {}
    ::fm7pad::check {$::fm7pad::pending(0) eq "" && [.fm7pad.actions.save instate !disabled]}
    ::fm7pad::cancel
    ::fm7pad::check {![winfo exists .fm7pad] && [::fm7pad::read_config] eq $good}
    ::fm7pad::check {[lindex $::fm7pad::captured end] eq {padclosecancel}}
    ::fm7pad::open
    ::fm7pad::set_port 0 03000000000000000000000000000000 6 7 1 {}
    ::fm7pad::save
    ::fm7pad::check {![winfo exists .fm7pad] && [lindex $::fm7pad::captured end] eq {padapply}}
    ::fm7pad::check {[dict get [::fm7pad::read_config] ports 0 b1] == 6}
    set f [open $testPath w]; puts $f {[set ::fm7pad::executed 1]}; close $f
    set ::fm7pad::executed 0
    set before [llength $::fm7pad::captured]
    ::fm7pad::check {[catch {::fm7pad::restore}] && $::fm7pad::executed == 0 && [llength $::fm7pad::captured] == $before}
    ::fm7pad::write_config $good
    set ::fm7pad::config_path [file join $testPath impossible.conf]
    ::fm7pad::check {[catch {::fm7pad::write_config $good}]}
    set ::fm7pad::config_path $testPath
    ::fm7pad::check {[::fm7pad::read_config] eq $good}
    ::fm7pad::open
    ::fm7pad::disconnect 0
    ::fm7pad::check {![dict exists $::fm7pad::draft ports 0] && [lindex $::fm7pad::captured end] eq {padselect 0 -1 0}}
    ::fm7pad::dismiss
    ::fm7pad::check {![winfo exists .fm7pad]}
} finally {
    if {[winfo exists .fm7pad]} {destroy .fm7pad}
    set ::fm7pad::active 0
    set ::fm7pad::config_path $oldPath
    set ::fm7ui::eventCommand $oldCommand
    if {[file exists $testPath]} {file delete $testPath}
}
set result "gamepad-view-checks $::fm7pad::checks"
