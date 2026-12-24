# Regression: a short desktop must not hide the footer or focused media controls. MIT.
namespace eval ::fm7ui {variable layoutChecks 0}
proc ::fm7ui::layout_check {expression} {
    variable layoutChecks
    if {![uplevel 1 [list expr $expression]]} {error "layout check failed: $expression"}
    incr layoutChecks
}
proc ::fm7ui::layout_visible {widget} {
    set canvas .fm7disk.body.canvas
    expr {[winfo rooty $widget] >= [winfo rooty $canvas] &&
        [winfo rooty $widget] + [winfo height $widget] <= [winfo rooty $canvas] + [winfo height $canvas]}
}
set ::layoutScreenHeight [winfo pixels .fm7disk 360p]
rename winfo ::layout_original_winfo
proc winfo {operation args} {
    if {$operation eq "screenheight"} {return $::layoutScreenHeight}
    tailcall ::layout_original_winfo $operation {*}$args
}
try {
    wm geometry .fm7disk +20+[expr {$::layoutScreenHeight - 40}]
    ::fm7ui::show
    update
    set limit [expr {$::layoutScreenHeight - [winfo pixels .fm7disk 48p]}]
    ::fm7ui::layout_check {[winfo height .fm7disk] <= $limit}
    ::fm7ui::layout_check {[winfo rooty .fm7disk] + [winfo height .fm7disk] <= $::layoutScreenHeight}
    ::fm7ui::layout_check {[winfo rooty .fm7disk.footer] >= [winfo rooty .fm7disk]}
    ::fm7ui::layout_check {[winfo rooty .fm7disk.footer] + [winfo height .fm7disk.footer] <= [winfo rooty .fm7disk] + [winfo height .fm7disk]}
    ::fm7ui::layout_check {[winfo height .fm7disk.body.canvas] < [winfo reqheight .fm7disk.body.canvas.content]}
    ::fm7ui::layout_check {[winfo ismapped .fm7disk.body.scroll]}
    ::fm7ui::layout_check {[lindex [.fm7disk.body.canvas yview] 1] < 1}
    focus -force .fm7disk.body.canvas.content.tape.fast
    update
    ::fm7ui::layout_check {[lindex [.fm7disk.body.canvas yview] 0] > 0}
    ::fm7ui::layout_check {[::fm7ui::layout_visible .fm7disk.body.canvas.content.tape.fast]}
    focus -force .fm7disk.body.canvas.content.drives.d0.actions.choose
    update
    ::fm7ui::layout_check {[::fm7ui::layout_visible .fm7disk.body.canvas.content.drives.d0.actions.choose]}
    set mediaPosition [list [winfo rootx .fm7disk] [winfo rooty .fm7disk]]
    set ::layoutPositionRequests {}
    rename wm ::layout_original_wm
    proc wm {operation args} {
        if {$operation eq "geometry" && [llength $args] == 2 &&
            [regexp {[+-][0-9]+[+-][0-9]+$} [lindex $args 1]]} {
            lappend ::layoutPositionRequests $args
        }
        tailcall ::layout_original_wm $operation {*}$args
    }
    try {
    foreach {drive inserted writable path} {
        0 1 0 {C:/日本語/操作確認A.d77}
        0 1 0 {C:/日本語/操作確認B.d77}
        1 1 0 {C:/日本語/操作確認A.d77}
        0 1 1 {C:/日本語/操作確認B.d77}
        0 0 0 {}
        1 0 0 {}
    } {
        ::fm7ui::set_drive $drive $inserted $writable SYSTEM $path {SYSTEM USER} 0
        update
        set currentPosition [list [winfo rootx .fm7disk] [winfo rooty .fm7disk]]
        ::fm7ui::layout_check {$currentPosition eq $mediaPosition}
    }
    ::fm7ui::layout_check {$::layoutPositionRequests eq {}}
    } finally {
        rename wm {}
        rename ::layout_original_wm wm
    }
    ::fm7ui::set_recovery 1 1 0
    ::fm7ui::show_error 0 [string repeat "保存エラーの詳細\n" 12]
    update
    ::fm7ui::layout_check {[winfo height .fm7disk] <= $limit}
    ::fm7ui::layout_check {[winfo rooty .fm7disk.footer] + [winfo height .fm7disk.footer] <= [winfo rooty .fm7disk] + [winfo height .fm7disk]}
    focus -force .fm7disk.body.canvas.content.drives.d0.rescue.save
    update
    ::fm7ui::layout_check {[::fm7ui::layout_visible .fm7disk.body.canvas.content.drives.d0.rescue.save]}
} finally {
    rename winfo {}
    rename ::layout_original_winfo winfo
    ::fm7ui::hide
    ::fm7ui::set_recovery 0 0 0
}
list layout-checks $::fm7ui::layoutChecks
