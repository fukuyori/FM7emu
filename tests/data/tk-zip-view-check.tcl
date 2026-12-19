# ZIP member choice and save-as event checks, without visible dialogs. MIT.
namespace eval ::fm7ui {
    variable zipChecks 0
    variable zipEvents {}
    variable zipDestination {}
}
proc ::fm7ui::zip_check {expression} {
    variable zipChecks
    if {![uplevel 1 [list expr $expression]]} {error "ZIP view check failed: $expression"}
    incr zipChecks
}
proc ::fm7ui::zip_capture {message} {variable zipEvents; lappend zipEvents $message}
proc ::fm7ui::zip_save {args} {variable zipDestination; return $zipDestination}
set zipOldEvent $::fm7ui::eventCommand
set zipOldSave $::fm7ui::savingDialogCommand
set ::fm7ui::eventCommand ::fm7ui::zip_capture
set ::fm7ui::savingDialogCommand ::fm7ui::zip_save
::fm7ui::create 0
::fm7ui::set_recovery 0 0 0
::fm7ui::set_drive 0 1 0 old old.d77 {old} 0
::fm7ui::set_archive 0 1 {folder/日本語 [x].d77}
::fm7ui::zip_check {[dict get $::fm7ui::state(0) archive] == 1}
::fm7ui::zip_check {[.fm7disk.body.canvas.content.drives.d0.member cget -text] eq {ZIP内: folder/日本語 [x].d77}}
::fm7ui::choose_archive 0 {archive ' [x].zip} [list first.d77 {folder/日本語 [x].d88}] 0
::fm7ui::zip_check {[.fm7disk.archive.members size] == 2}
::fm7ui::cancel_archive
::fm7ui::zip_check {![winfo exists .fm7disk.archive] && [llength $::fm7ui::zipEvents] == 0}
::fm7ui::zip_check {[dict get $::fm7ui::state(0) path] eq "old.d77"}
::fm7ui::choose_archive 0 {archive ' [x].zip} [list first.d77 second.d88] 0
.fm7disk.archive.members selection clear 0 end
.fm7disk.archive.members selection set 1
::fm7ui::accept_archive 0 {archive ' [x].zip}
::fm7ui::zip_check {[lindex $::fm7ui::zipEvents end 0] eq "insertzip" && [lindex $::fm7ui::zipEvents end 3] == 1}
::fm7ui::zip_check {[encoding convertfrom utf-8 [binary decode hex [lindex $::fm7ui::zipEvents end 2]]] eq {archive ' [x].zip}}
::fm7ui::set_drive 0 1 0 old archive.zip {old} 0
::fm7ui::set_archive 0 1 {folder/日本語 [x].d77}
set zipBefore [llength $::fm7ui::zipEvents]
set ::fm7ui::checked(0) 1
::fm7ui::request_write 0
::fm7ui::zip_check {[llength $::fm7ui::zipEvents] == $zipBefore && $::fm7ui::checked(0) == 0}
set ::fm7ui::zipDestination [info script]
set ::fm7ui::checked(0) 1
::fm7ui::request_write 0
::fm7ui::zip_check {[llength $::fm7ui::zipEvents] == $zipBefore && $::fm7ui::errors(0) ne {} && $::fm7ui::checked(0) == 0}
set ::fm7ui::zipDestination {build/ZIP save 日本語 ' [x].d77}
set ::fm7ui::checked(0) 1
::fm7ui::request_write 0
::fm7ui::zip_check {[lindex $::fm7ui::zipEvents end 0] eq "writecopy"}
::fm7ui::zip_check {[encoding convertfrom utf-8 [binary decode hex [lindex $::fm7ui::zipEvents end 2]]] eq $::fm7ui::zipDestination}
::fm7ui::set_drive 0 1 1 saved saved.d77 {saved} 0
::fm7ui::set_archive 0 0 {}
::fm7ui::zip_check {[winfo manager .fm7disk.body.canvas.content.drives.d0.member] eq ""}
set ::fm7ui::checked(0) 0
::fm7ui::request_write 0
::fm7ui::zip_check {[lindex $::fm7ui::zipEvents end] eq {write 0 0}}
::fm7ui::set_drive 1 0 0 {} {} {} 0
::fm7ui::choose_archive 1 empty.zip {one.d77 two.d88} 0
::fm7ui::accept_archive 1 empty.zip
::fm7ui::zip_check {[lindex $::fm7ui::zipEvents end 0] eq "insertzip" && [lindex $::fm7ui::zipEvents end 1] == 1}
::fm7ui::set_drive 0 1 0 saved saved.d77 {saved} 0
::fm7ui::choose_archive 0 later.zip {one.d77 two.d77} 0
::fm7ui::set_recovery 1 0 0
::fm7ui::zip_check {![winfo exists .fm7disk.archive]}
::fm7ui::set_recovery 0 0 0
set ::fm7ui::eventCommand $zipOldEvent
set ::fm7ui::savingDialogCommand $zipOldSave
list zip-view-checks $::fm7ui::zipChecks
