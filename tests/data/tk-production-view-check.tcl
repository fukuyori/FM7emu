# Hidden widget/model checks. No mouse or keyboard automation. MIT.
namespace eval ::fm7ui {variable captured {}; variable checks 0}
proc ::fm7ui::capture {message} {variable captured; lappend captured $message}
proc ::fm7ui::check {expression} {
    variable checks
    if {![uplevel 1 [list expr $expression]]} {error "view check failed: $expression"}
    incr checks
}
proc ::fm7ui::cancel {args} {return {}}
proc ::fm7ui::parent_dir {args} {return {C:/救出先/[x] '}}
proc ::fm7ui::no {args} {return no}
proc ::fm7ui::yes {args} {return yes}
set ::fm7ui::eventCommand ::fm7ui::capture
::fm7ui::create 0
::fm7ui::check {![winfo viewable .fm7disk]}
::fm7ui::check {![winfo exists .fm7disk.footer.reset] && ![winfo exists .fm7disk.footer.preview]}
::fm7ui::check {![winfo exists .fm7disk.body.canvas.content.drives.d0.name] && ![winfo exists .fm7disk.body.canvas.content.drives.d1.name]}
::fm7ui::check {[font actual [ttk::style lookup FM7.TButton -font] -weight] eq "bold"}
::fm7ui::set_drive 0 1 0 SYSTEM {C:/日本語/[x].d77} {SYSTEM USER} 0
::fm7ui::check {[.fm7disk.body.canvas.content.drives.d0.path get] eq {C:/日本語/[x].d77}}
::fm7ui::check {[.fm7disk.body.canvas.content.drives.d0.actions.write instate !disabled]}
set ::fm7ui::checked(0) 1
::fm7ui::request_write 0
::fm7ui::check {[lindex $::fm7ui::captured end] eq {write 0 1} && $::fm7ui::checked(0) == 0}
::fm7ui::set_drive 0 1 1 SYSTEM {C:/日本語/[x].d77} {SYSTEM USER} 0
::fm7ui::check {$::fm7ui::checked(0) == 1}
::fm7ui::set_recovery 1 1 0
::fm7ui::check {[.fm7disk.footer.close instate disabled]}
::fm7ui::check {[.fm7disk.body.canvas.content.drives.d0.actions.choose instate disabled] && [.fm7disk.body.canvas.content.drives.d0.actions.write instate disabled] && [.fm7disk.body.canvas.content.drives.d0.images.choice instate disabled]}
::fm7ui::check {[winfo manager .fm7disk.body.canvas.content.drives.d0.rescue] eq "grid" && [winfo manager .fm7disk.body.canvas.content.drives.d1.rescue] eq ""}
set before [llength $::fm7ui::captured]
::fm7ui::request_close
::fm7ui::request insert 0 61
::fm7ui::request image 0 1
::fm7ui::check {[llength $::fm7ui::captured] == $before}
set ::fm7ui::directoryDialogCommand ::fm7ui::cancel
::fm7ui::choose_rescue 0
::fm7ui::check {[llength $::fm7ui::captured] == $before && ![dict get $::fm7ui::state(0) busy]}
set ::fm7ui::directoryDialogCommand ::fm7ui::parent_dir
::fm7ui::choose_rescue 0
::fm7ui::check {[lindex $::fm7ui::captured end] eq [list rescue 0 [binary encode hex [encoding convertto utf-8 {C:/救出先/[x] '}]]]}
::fm7ui::check {[dict get $::fm7ui::state(0) busy]}
::fm7ui::show_error 0 "保存に失敗"
::fm7ui::check {![dict get $::fm7ui::state(0) busy] && $::fm7ui::errors(0) ne ""}
set before [llength $::fm7ui::captured]
set ::fm7ui::confirmCommand ::fm7ui::no
::fm7ui::confirm_discard 0
::fm7ui::check {[llength $::fm7ui::captured] == $before}
set ::fm7ui::confirmCommand ::fm7ui::yes
::fm7ui::confirm_discard 0
::fm7ui::check {[lindex $::fm7ui::captured end] eq {discard 0}}
::fm7ui::set_drive 0 0 0 {} {} {} 0
::fm7ui::set_recovery 1 0 0
::fm7ui::check {[.fm7disk.footer.close instate !disabled]}
::fm7ui::request_close
::fm7ui::check {[lindex $::fm7ui::captured end] eq {close}}
::fm7ui::hide
::fm7ui::set_recovery 0 0 0
::fm7ui::check {[.fm7disk.body.canvas.content.drives.d0.actions.choose instate !disabled] && [winfo manager .fm7disk.body.canvas.content.drives.d0.rescue] eq ""}
set ::fm7ui::eventCommand sigma_event
set ::fm7ui::directoryDialogCommand tk_chooseDirectory
set ::fm7ui::confirmCommand tk_messageBox
list view-checks $::fm7ui::checks
