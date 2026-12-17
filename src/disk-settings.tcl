# FM7emu Tcl/ttk disk settings (MIT).
# The Forth controller owns mounted media and acknowledges every request.
namespace eval ::fm7ui {
    variable window .fm7disk
    variable eventCommand sigma_event
    variable fileDialogCommand tk_getOpenFile
    variable directoryDialogCommand tk_chooseDirectory
    variable confirmCommand tk_messageBox
    variable recovery 0
    variable dirty
    variable state
    variable checked
    variable image
    variable errors
    variable path
    variable fitPending {}
    variable closing 0
    foreach d {0 1} {
        set dirty($d) 0
        set state($d) [dict create inserted 0 writable 0 name {} path {} labels {} index 0 busy 0]
        set checked($d) 0
        set image($d) {}
        set errors($d) {}
        set path($d) {}
    }
}

proc ::fm7ui::valid_drive {drive} {
    if {$drive ni {0 1}} {error "invalid drive"}
    return $drive
}

proc ::fm7ui::emit {args} {
    variable eventCommand
    {*}$eventCommand [list {*}$args]
}

proc ::fm7ui::render {drive} {
    variable recovery
    variable dirty
    variable window
    variable state
    variable checked
    variable image
    variable path
    if {![winfo exists $window]} {return}
    set s $state($drive)
    set c $window.drives.d$drive
    set inserted [dict get $s inserted]
    set busy [dict get $s busy]
    set checked($drive) [dict get $s writable]
    if {$inserted} {
        set mode [expr {$checked($drive) ? "書き込み可" : "読み取り専用"}]
        $c.status configure -text "挿入済み · $mode"
        set path($drive) [dict get $s path]
        $c.actions.choose configure -text "別のディスクに交換…"
    } else {
        $c.status configure -text "未挿入"
        set path($drive) {}
        $c.actions.choose configure -text "ディスクを選んで挿入…"
    }
    if {$busy} {$c.status configure -text "処理中…"}
    $c.actions.choose state [expr {$busy || $recovery ? "disabled" : "!disabled"}]
    foreach widget [list $c.actions.eject $c.actions.write] {
        $widget state [expr {$busy || !$inserted || $recovery ? "disabled" : "!disabled"}]
    }
    set labels [dict get $s labels]
    if {$inserted && [llength $labels] > 1} {
        $c.images.choice configure -values $labels
        $c.images.choice current [dict get $s index]
        set image($drive) [$c.images.choice get]
        $c.images.choice state [expr {$busy || $recovery ? "disabled" : "!disabled"}]
        grid $c.images
    } else {
        grid remove $c.images
    }
    if {$recovery && $dirty($drive)} {
        grid $c.rescue
        foreach w {save discard} {$c.rescue.$w state [expr {$busy ? "disabled" : "!disabled"}]}
    } else {grid remove $c.rescue}
    schedule_fit
}

# Coalesce geometry changes. Path length never influences the requested size;
# fonts, image selector visibility and wrapped notices still set a usable minimum.
proc ::fm7ui::schedule_fit {} {
    variable window
    variable fitPending
    if {[winfo exists $window.footer] && $fitPending eq ""} {
        set fitPending [after idle ::fm7ui::fit_minimum]
    }
}

proc ::fm7ui::fit_minimum {} {
    variable window
    variable fitPending
    set fitPending {}
    if {![winfo exists $window]} {return}
    update idletasks
    wm minsize $window [winfo reqwidth $window] [winfo reqheight $window]
}

proc ::fm7ui::set_drive {drive inserted writable basename fullpath imageLabels index} {
    valid_drive $drive
    variable state
    variable errors
    if {$inserted && [llength $imageLabels] > 0 &&
        ($index < 0 || $index >= [llength $imageLabels])} {error "invalid image index"}
    set state($drive) [dict create inserted [expr {!!$inserted}] \
        writable [expr {$inserted && $writable ? 1 : 0}] name $basename \
        path $fullpath labels $imageLabels index $index busy 0]
    set errors($drive) {}
    render $drive
}

proc ::fm7ui::request {operation drive args} {
    variable recovery
    variable dirty
    valid_drive $drive
    variable state
    variable errors
    if {[dict get $state($drive) busy]} {return}
    if {$operation ni {insert write image eject rescue discard}} {return}
    if {$recovery && $operation ni {rescue discard}} {return}
    if {$operation in {rescue discard} && (!$recovery || !$dirty($drive))} {return}
    if {$operation ne "insert" && ![dict get $state($drive) inserted]} {return}
    dict set state($drive) busy 1
    set errors($drive) {}
    render $drive
    emit $operation $drive {*}$args
}

proc ::fm7ui::choose {drive} {
    variable recovery
    variable window
    variable state
    variable fileDialogCommand
    if {$recovery || [dict get $state($drive) busy]} {return}
    set options [list -parent $window -title "ドライブ$drive のディスクを挿入" \
        -filetypes {{{D77 / D88 ディスク} {.d77 .d88 .D77 .D88}}} -multiple 0]
    set old [dict get $state($drive) path]
    if {$old ne "" && [file exists $old]} {
        lappend options -initialdir [file dirname $old] -initialfile [file tail $old]
    } elseif {[file isdirectory [file join [pwd] disks]]} {
        lappend options -initialdir [file join [pwd] disks]
    }
    if {[catch {{*}$fileDialogCommand {*}$options} selected]} {
        show_error $drive "ファイル選択画面を開けませんでした。"
        return
    }
    if {$selected ne ""} {
        request insert $drive [binary encode hex [encoding convertto utf-8 $selected]]
    }
}

proc ::fm7ui::request_write {drive} {
    variable checked
    set wanted $checked($drive)
    request write $drive $wanted
    render $drive
}

proc ::fm7ui::request_image {drive} {
    variable window
    set wanted [$window.drives.d$drive.images.choice current]
    request image $drive $wanted
    render $drive
}

proc ::fm7ui::show_error {drive message} {
    valid_drive $drive
    variable errors
    variable state
    set errors($drive) $message
    dict set state($drive) busy 0
    render $drive
}

proc ::fm7ui::set_recovery {active dirty0 dirty1} {
    variable recovery
    variable dirty
    variable window
    set recovery [expr {!!$active}]
    set dirty(0) [expr {!!$dirty0}]
    set dirty(1) [expr {!!$dirty1}]
    foreach d {0 1} {render $d}
    if {[winfo exists $window.footer]} {
        set blocked [expr {$recovery && ($dirty(0) || $dirty(1))}]
        $window.footer.close state [expr {$blocked ? "disabled" : "!disabled"}]
        $window.footer.notice configure -text [expr {$blocked ? "保存できませんでした。変更を別の場所へ救出するか、破棄してください。" : "設定中はエミュレーターを一時停止します。閉じると再開します。"}]
        schedule_fit
    }
}

proc ::fm7ui::choose_rescue {drive} {
    variable window
    variable recovery
    variable dirty
    variable state
    variable directoryDialogCommand
    if {!$recovery || !$dirty($drive) || [dict get $state($drive) busy]} {return}
    if {[catch {{*}$directoryDialogCommand -parent $window -title "救出先の親フォルダーを選択" -mustexist 1} selected]} {
        show_error $drive "フォルダー選択画面を開けませんでした。"; return
    }
    if {$selected ne ""} {request rescue $drive [binary encode hex [encoding convertto utf-8 $selected]]}
}

proc ::fm7ui::confirm_discard {drive} {
    variable window
    variable recovery
    variable dirty
    variable state
    variable confirmCommand
    if {!$recovery || !$dirty($drive) || [dict get $state($drive) busy]} {return}
    if {[catch {{*}$confirmCommand -parent $window -type yesno -icon warning -default no \
        -title "未保存の変更を破棄" -message "ドライブ$drive の未保存の変更を破棄して取り出しますか？"} answer]} {
        show_error $drive "確認画面を開けませんでした。"; return
    }
    if {$answer eq "yes"} {request discard $drive}
}

proc ::fm7ui::request_close {} {
    variable recovery
    variable dirty
    if {$recovery && ($dirty(0) || $dirty(1))} {return}
    variable closing
    if {!$closing} {set closing 1; emit close}
}

proc ::fm7ui::hide {} {
    variable window
    variable closing
    if {[winfo exists $window]} {wm withdraw $window}
    set closing 0
}

proc ::fm7ui::create {{visible 0}} {
    variable window
    variable state
    if {[winfo exists $window]} {if {$visible} {show}; return}
    toplevel $window
    wm withdraw $window
    wm title $window "FM-7 ディスク設定"
    wm protocol $window WM_DELETE_WINDOW ::fm7ui::request_close
    bind $window <Escape> {::fm7ui::request_close; break}
    bind $window <Control-F1> {focus .fm7disk.drives.d0.actions.choose; break}
    bind $window <Control-F2> {focus .fm7disk.drives.d1.actions.choose; break}
    if {[lsearch -exact [font names] ::fm7ui::titleFont] < 0} {
        font create ::fm7ui::titleFont {*}[font actual TkDefaultFont]
    }
    set size [font actual TkDefaultFont -size]
    if {$size < 0} {set size 11}
    font configure ::fm7ui::titleFont -size [expr {$size + 6}] -weight bold
    if {[lsearch -exact [font names] ::fm7ui::buttonFont] < 0} {
        font create ::fm7ui::buttonFont {*}[font actual TkDefaultFont]
    }
    font configure ::fm7ui::buttonFont -weight bold
    ttk::style configure FM7.TButton -font ::fm7ui::buttonFont
    ttk::frame $window.header -padding {18p 16p 18p 8p}
    ttk::label $window.header.title -text "ディスク設定" -font ::fm7ui::titleFont
    ttk::label $window.header.note -text "表示されるファイルは、現在挿入されているディスクです。"
    grid $window.header.title -sticky w
    grid $window.header.note -sticky w -pady {6p 0}
    grid $window.header -row 0 -column 0 -sticky ew
    ttk::frame $window.drives -padding {18p 0 18p 0}
    grid $window.drives -row 1 -column 0 -sticky nsew
    grid columnconfigure $window.drives 0 -weight 1
    foreach d {0 1} {
        set c $window.drives.d$d
        ttk::labelframe $c -text " ドライブ$d " -padding {14p 10p}
        ttk::label $c.status -text "未挿入"
        ttk::entry $c.path -state readonly -textvariable ::fm7ui::path($d) -width 54
        grid $c.status -row 0 -column 0 -sticky w
        grid $c.path -row 1 -column 0 -sticky ew -pady {8p 0}
        ttk::frame $c.images
        ttk::label $c.images.label -text "収録ディスク"
        ttk::combobox $c.images.choice -state readonly -textvariable ::fm7ui::image($d)
        bind $c.images.choice <<ComboboxSelected>> [list ::fm7ui::request_image $d]
        grid $c.images.label -row 0 -column 0 -padx {0 8p}
        grid $c.images.choice -row 0 -column 1 -sticky ew
        grid columnconfigure $c.images 1 -weight 1
        grid $c.images -row 2 -column 0 -sticky ew -pady {8p 0}
        ttk::frame $c.actions
        ttk::button $c.actions.choose -style FM7.TButton -text "ディスクを選んで挿入…" -command [list ::fm7ui::choose $d]
        ttk::button $c.actions.eject -style FM7.TButton -text "取り出す" -command [list ::fm7ui::request eject $d]
        ttk::checkbutton $c.actions.write -text "書き込みを許可" \
            -variable ::fm7ui::checked($d) -command [list ::fm7ui::request_write $d]
        grid $c.actions.choose -row 0 -column 0 -sticky w
        grid $c.actions.eject -row 0 -column 1 -padx {8p 14p}
        grid $c.actions.write -row 0 -column 2 -sticky e
        grid columnconfigure $c.actions 2 -weight 1
        grid $c.actions -row 3 -column 0 -sticky ew -pady {10p 0}
        ttk::label $c.error -textvariable ::fm7ui::errors($d) -foreground #a52828 \
            -wraplength [expr {[font measure TkDefaultFont M] * 64}]
        grid $c.error -row 4 -column 0 -sticky ew -pady {4p 0}
        ttk::frame $c.rescue
        ttk::button $c.rescue.save -style FM7.TButton -text "別の場所へ救出…" -command [list ::fm7ui::choose_rescue $d]
        ttk::button $c.rescue.discard -style FM7.TButton -text "変更を破棄して取り出す…" -command [list ::fm7ui::confirm_discard $d]
        grid $c.rescue.save -row 0 -column 0 -sticky w
        grid $c.rescue.discard -row 0 -column 1 -padx {8p 0}
        grid $c.rescue -row 5 -column 0 -sticky ew -pady {4p 0}
        grid columnconfigure $c 0 -weight 1
        grid $c -row $d -column 0 -sticky ew -pady {8p 0}
        render $d
    }
    ttk::frame $window.footer -padding {18p 12p 18p 16p}
    ttk::label $window.footer.rule -text "挿入時・リセット時は、読み取り専用に戻ります。"
    ttk::label $window.footer.notice -text "設定中はエミュレーターを一時停止します。閉じると再開します。" -wraplength 440p
    ttk::button $window.footer.close -style FM7.TButton -text "設定画面を閉じる" -command ::fm7ui::request_close
    grid $window.footer.rule -row 0 -column 0 -columnspan 2 -sticky w
    grid $window.footer.notice -row 1 -column 0 -columnspan 2 -sticky w -pady {3p 12p}
    grid $window.footer.close -row 2 -column 1 -sticky e
    grid columnconfigure $window.footer 1 -weight 1
    grid $window.footer -row 2 -column 0 -sticky ew
    grid columnconfigure $window 0 -weight 1
    grid rowconfigure $window 1 -weight 1
    update idletasks
    fit_minimum
    if {$visible} {show}
}

proc ::fm7ui::show {{drive 0}} {
    variable window
    variable closing
    valid_drive $drive
    if {![winfo exists $window]} {create}
    set closing 0
    wm deiconify $window
    raise $window
    focus $window.drives.d$drive.actions.choose
}
