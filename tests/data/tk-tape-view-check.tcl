# Hidden tape widget/events checks (MIT).
namespace eval ::fm7ui {variable tapeChecks 0; variable tapeCaptured {}}
proc ::fm7ui::tape_check {condition} {
    variable tapeChecks
    if {![uplevel 1 [list expr $condition]]} {error "tape view check failed: $condition"}
    incr tapeChecks
}
proc ::fm7ui::tape_capture {event} {variable tapeCaptured; lappend tapeCaptured $event}
set savedCommand $::fm7ui::eventCommand
set ::fm7ui::eventCommand ::fm7ui::tape_capture
::fm7ui::set_tape 0 {} {}
::fm7ui::set_tape_fast 1
::fm7ui::tape_check {[.fm7disk.body.canvas.content.tape.fast instate selected]}
.fm7disk.body.canvas.content.tape.fast invoke
::fm7ui::tape_check {[lindex $::fm7ui::tapeCaptured end] eq {tapefast 0}}
::fm7ui::set_tape_fast 0
::fm7ui::tape_check {![.fm7disk.body.canvas.content.tape.fast instate selected]}
::fm7ui::tape_check {[.fm7disk.body.canvas.content.tape.actions.rewind instate disabled]}
::fm7ui::set_tape 1 {C:/日本語/[x].zip} {a.t77}
::fm7ui::tape_check {[.fm7disk.body.canvas.content.tape.path get] eq {C:/日本語/[x].zip}}
::fm7ui::tape_check {![.fm7disk.body.canvas.content.tape.actions.rewind instate disabled]}
.fm7disk.body.canvas.content.tape.actions.rewind invoke
::fm7ui::tape_check {[lindex $::fm7ui::tapeCaptured end] eq {taperewind}}
::fm7ui::set_recovery 1 0 0
::fm7ui::tape_check {[.fm7disk.body.canvas.content.tape.actions.choose instate disabled]}
::fm7ui::tape_check {[.fm7disk.body.canvas.content.tape.fast instate disabled]}
::fm7ui::tape_check {[.fm7disk.body.canvas.content.tape.actions.eject instate disabled] && [.fm7disk.body.canvas.content.tape.actions.rewind instate disabled]}
set beforeEvents [llength $::fm7ui::tapeCaptured]
::fm7ui::tape_request taperewind
::fm7ui::tape_check {[llength $::fm7ui::tapeCaptured] == $beforeEvents}
::fm7ui::set_recovery 0 0 0
::fm7ui::choose_tape_archive {C:/test.zip} {first.t77 second.t77} 0
::fm7ui::tape_check {[wm title .fm7disk.archive] eq "ZIP内のテープを選択"}
::fm7ui::cancel_archive
::fm7ui::tape_check {[llength $::fm7ui::tapeCaptured] == $beforeEvents}
set savedDialog $::fm7ui::fileDialogCommand
proc ::fm7ui::tape_cancel {args} {return {}}
set ::fm7ui::fileDialogCommand ::fm7ui::tape_cancel
::fm7ui::choose_tape
::fm7ui::tape_check {[llength $::fm7ui::tapeCaptured] == $beforeEvents}
set ::fm7ui::fileDialogCommand $savedDialog
::fm7ui::choose_tape_archive {C:/test.zip} {first.t77 second.t77} 0
.fm7disk.archive.members selection clear 0 end
.fm7disk.archive.members selection set 1
.fm7disk.archive.ok invoke
::fm7ui::tape_check {[lindex [lindex $::fm7ui::tapeCaptured end] 0] eq {tapezip}}
::fm7ui::tape_check {[lindex [lindex $::fm7ui::tapeCaptured end] 2] eq {1}}
::fm7ui::tape_check {![winfo exists .fm7disk.archive]}
update idletasks
foreach action {choose eject rewind} {
    set tapeButton .fm7disk.body.canvas.content.tape.actions.$action
    ::fm7ui::tape_check {[font measure [ttk::style lookup TButton -font] [$tapeButton cget -text]] <= [winfo width $tapeButton]}
}
::fm7ui::tape_check {[winfo y .fm7disk.footer.close] + [winfo height .fm7disk.footer.close] <= [winfo height .fm7disk.footer]}
::fm7ui::tape_check {[winfo y .fm7disk.footer] + [winfo height .fm7disk.footer] <= [winfo height .fm7disk]}
set ::fm7ui::eventCommand $savedCommand
set result "tape-view-checks $::fm7ui::tapeChecks"
