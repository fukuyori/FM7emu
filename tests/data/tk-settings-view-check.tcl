# Hidden-widget checks; no mouse or keyboard automation. MIT.
namespace eval ::fm7ui {variable captured {}; variable checks 0}
proc ::fm7ui::capture {message} {variable captured; lappend captured $message}
proc ::fm7ui::check {expression} {
    variable checks
    if {![uplevel 1 [list expr $expression]]} {error "view check failed: $expression"}
    incr checks
}
set ::fm7ui::eventCommand ::fm7ui::capture
::fm7ui::create 0
::fm7ui::check {![winfo viewable .fm7disk]}
::fm7ui::check {[.fm7disk.drives.d0.status cget -text] eq "未挿入"}
::fm7ui::check {[.fm7disk.drives.d0.actions.write instate disabled]}
::fm7ui::set_drive 0 1 0 "日本語.d77" "C:/日本語/a ' \$().d77" {SYSTEM USER} 0
::fm7ui::check {[.fm7disk.drives.d0.path get] eq "C:/日本語/a ' \$().d77"}
::fm7ui::check {[.fm7disk.drives.d0.status cget -text] eq "挿入済み · 読み取り専用"}
set ::fm7ui::checked(0) 1
::fm7ui::request_write 0
::fm7ui::check {$::fm7ui::checked(0) == 0}
::fm7ui::check {[lindex $::fm7ui::captured end] eq {write 0 1}}
::fm7ui::check {[dict get $::fm7ui::state(0) busy]}
::fm7ui::show_error 0 "許可できませんでした"
::fm7ui::check {![dict get $::fm7ui::state(0) writable]}
::fm7ui::check {![dict get $::fm7ui::state(0) busy]}
proc ::fm7ui::cancel_dialog {args} {return {}}
set ::fm7ui::fileDialogCommand ::fm7ui::cancel_dialog
set eventCount [llength $::fm7ui::captured]
::fm7ui::choose 0
::fm7ui::check {[llength $::fm7ui::captured] == $eventCount}
::fm7ui::check {![dict get $::fm7ui::state(0) busy]}
proc ::fm7ui::selected_dialog {args} {return {C:/日本語/a ' $() [x].d77}}
set ::fm7ui::fileDialogCommand ::fm7ui::selected_dialog
::fm7ui::choose 0
set requested [lindex $::fm7ui::captured end]
::fm7ui::check {[lrange $requested 0 1] eq {insert 0}}
::fm7ui::check {[encoding convertfrom utf-8 [binary decode hex [lindex $requested 2]]] eq {C:/日本語/a ' $() [x].d77}}
::fm7ui::check {[dict get $::fm7ui::state(0) name] eq "日本語.d77"}
set ::fm7ui::fileDialogCommand tk_getOpenFile
::fm7ui::set_drive 0 1 1 "日本語.d77" "C:/日本語.d77" {SYSTEM USER} 1
::fm7ui::check {$::fm7ui::checked(0) == 1}
::fm7ui::check {[.fm7disk.drives.d0.images.choice current] == 1}
::fm7ui::request_reset
::fm7ui::check {[lindex $::fm7ui::captured end] eq {reset}}
::fm7ui::set_drive 0 1 0 "日本語.d77" "C:/日本語.d77" {SYSTEM USER} 1
::fm7ui::set_drive 1 0 0 {} {} {} 0
::fm7ui::check {$::fm7ui::checked(0) == 0}
::fm7ui::request_close
::fm7ui::check {[lindex $::fm7ui::captured end] eq {close}}
::fm7ui::hide
::fm7ui::check {![winfo viewable .fm7disk]}
::fm7ui::set_drive 0 1 0 "長いパス.d77" "C:/short.d77" {} 0
update idletasks
set smallHeight [winfo reqheight .fm7disk]
set smallWidth [winfo reqwidth .fm7disk]
set longPath "C:/[string repeat {長い folder/} 150]disk.d77"
::fm7ui::set_drive 0 1 0 "長いパス.d77" $longPath {} 0
update idletasks
::fm7ui::check {[winfo reqheight .fm7disk] == $smallHeight}
::fm7ui::check {[winfo reqwidth .fm7disk] == $smallWidth}
::fm7ui::check {[.fm7disk.drives.d0.path instate readonly] && [.fm7disk.drives.d0.path get] eq $longPath}
::fm7ui::set_drive 0 1 0 "長いパス.d77" $longPath {SYSTEM USER} 1
::fm7ui::show_error 0 "選択したディスクを挿入できませんでした。現在のディスクはそのままです。"
update idletasks
::fm7ui::check {[lindex [wm minsize .fm7disk] 1] == [winfo reqheight .fm7disk]}
set ::fm7ui::eventCommand sigma_event
list view-checks $::fm7ui::checks
