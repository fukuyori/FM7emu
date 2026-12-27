# FM7emu Tcl/ttk disk settings (MIT).
# The Forth controller owns mounted media and acknowledges every request.
namespace eval ::fm7ui {
    variable window .fm7disk
    variable eventCommand sigma_event
    variable fileDialogCommand tk_getOpenFile
    variable savingDialogCommand tk_getSaveFile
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
        set state($d) [dict create inserted 0 writable 0 media2dd 0 name {} path {} labels {} index 0 busy 0 archive 0 member {}]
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

# Set the initial view after Tk has laid out the entry, without applying stale paths.
proc ::fm7ui::show_path_tail {widget expectedPath} {
    if {![winfo exists $widget] || [$widget get] ne $expectedPath} {return}
    $widget xview moveto 1.0
}

proc ::fm7ui::schedule_path_tail {widget} {
    after idle [list ::fm7ui::show_path_tail $widget [$widget get]]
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
    set c $window.body.canvas.content.drives.d$drive
    set inserted [dict get $s inserted]
    set busy [dict get $s busy]
    set checked($drive) [dict get $s writable]
    if {$inserted} {
        set mode [expr {$checked($drive) ? "書き込み可" : "読み取り専用"}]
        if {[dict get $s media2dd]} {set mode "2DD · 読み取り専用"}
        $c.status configure -text "挿入済み · $mode"
        set newPath [dict get $s path]
        $c.actions.choose configure -text "別のディスクに交換…"
    } else {
        $c.status configure -text "未挿入"
        set newPath {}
        $c.actions.choose configure -text "ディスクを選んで挿入…"
    }
    set pathChanged [expr {$path($drive) ne $newPath}]
    if {$pathChanged} {set path($drive) $newPath}
    if {$busy} {$c.status configure -text "処理中…"}
    if {$inserted && [dict get $s archive]} {
        $c.member configure -text "ZIP内: [dict get $s member]"
        grid $c.member
    } else {grid remove $c.member}
    $c.actions.choose state [expr {$busy || $recovery ? "disabled" : "!disabled"}]
    set locked [expr {$busy || !$inserted || $recovery}]
    $c.actions.eject state [expr {$locked ? "disabled" : "!disabled"}]
    $c.actions.write state [expr {$locked || [dict get $s media2dd] ? "disabled" : "!disabled"}]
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
    if {$pathChanged} {schedule_path_tail $c.path}
}

# Keep the header and footer visible; only media controls scroll on short screens.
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
    set content $window.body.canvas.content
    $window.body.canvas configure -width [winfo reqwidth $content] -height [winfo reqheight $content]
    update idletasks
    # Leave space for window decorations and the desktop taskbar as well.
    set limit [expr {max(1, [winfo screenheight $window] - [winfo pixels $window 48p])}]
    set height [expr {min([winfo reqheight $window], $limit)}]
    wm minsize $window [winfo reqwidth $window] $height
    wm geometry $window [format %dx%d \
        [expr {max([winfo reqwidth $window], [winfo width $window])}] \
        [expr {min($limit, max($height, [winfo height $window]))}]]
    # Media updates keep the user's position. Placement is handled when shown.
}

proc ::fm7ui::body_width {width} {
    variable window
    $window.body.canvas itemconfigure media -width $width
}

proc ::fm7ui::place_visible {} {
    variable window
    # Aqua can change decoration measurements on the first placement after map.
    # Re-measure once after that geometry is applied, without dispatching input.
    for {set pass 0} {$pass < 2} {incr pass} {
        update idletasks
        set x [winfo x $window]
        set y [winfo y $window]
        # Keep negative coordinates used by secondary desktops intact.
        if {$x < 0 || $y < 0} {return}
        set border [expr {max(0, [winfo rootx $window] - $x)}]
        set title [expr {max(0, [winfo rooty $window] - $y)}]
        set right [expr {$x + [winfo width $window] + 2 * $border}]
        set bottom [expr {$y + [winfo height $window] + $title + $border}]
        set edge [winfo pixels $window 4p]
        if {$right > [winfo screenwidth $window] - $edge} {
            set x [expr {max(0, $x + [winfo screenwidth $window] - $edge - $right)}]
        }
        if {$bottom > [winfo screenheight $window] - $edge} {
            set y [expr {max(0, $y + [winfo screenheight $window] - $edge - $bottom)}]
        }
        wm geometry $window +$x+$y
    }
    update idletasks
    # The window manager may clamp the requested top position below a menu bar.
    # Fit the client area to the space that is actually available there.
    set available [expr {max(1, [winfo screenheight $window] - $edge - \
        [winfo rooty $window] - $border)}]
    if {[winfo height $window] > $available} {
        wm minsize $window [winfo reqwidth $window] $available
        wm geometry $window [format %dx%d [winfo width $window] $available]
        update idletasks
    }
}

proc ::fm7ui::body_region {} {
    variable window
    $window.body.canvas configure -scrollregion [$window.body.canvas bbox all]
}

proc ::fm7ui::body_scrollbar {first last} {
    variable window
    $window.body.scroll set $first $last
    if {$first <= 0 && $last >= 1} {
        grid remove $window.body.scroll
    } else {
        grid $window.body.scroll -row 0 -column 1 -sticky ns
    }
}

proc ::fm7ui::body_wheel {units} {
    variable window
    set target [winfo containing [winfo pointerx $window] [winfo pointery $window]]
    if {$target eq "" || [winfo class $target] eq "TCombobox"} {return}
    foreach prefix [list $window.body $window.body.canvas.content.drives $window.body.canvas.content.tape] {
        if {$target eq $prefix || [string match $prefix.* $target]} {
            $window.body.canvas yview scroll $units units
            return
        }
    }
}

proc ::fm7ui::body_focus {target} {
    variable window
    if {![winfo exists $target] || ![winfo ismapped $window]} {return}
    if {![string match $window.body.canvas.content.drives.* $target] && ![string match $window.body.canvas.content.tape.* $target]} {return}
    set canvas $window.body.canvas
    set height [winfo height $window.body.canvas.content]
    set top [expr {[winfo rooty $target] - [winfo rooty $window.body.canvas.content]}]
    set bottom [expr {$top + [winfo height $target]}]
    set visibleTop [$canvas canvasy 0]
    set visibleHeight [winfo height $canvas]
    set margin [$canvas cget -yscrollincrement]
    if {$top < $visibleTop} {
        $canvas yview moveto [expr {double(max(0, $top - $margin)) / max(1, $height)}]
    } elseif {$bottom > $visibleTop + $visibleHeight} {
        $canvas yview moveto [expr {double($bottom - $visibleHeight + $margin) / max(1, $height)}]
    }
}

proc ::fm7ui::set_drive {drive inserted writable basename fullpath imageLabels index {media2dd 0}} {
    valid_drive $drive
    variable state
    variable errors
    if {$inserted && [llength $imageLabels] > 0 &&
        ($index < 0 || $index >= [llength $imageLabels])} {error "invalid image index"}
    set state($drive) [dict create inserted [expr {!!$inserted}] \
        writable [expr {$inserted && !$media2dd && $writable}] media2dd $media2dd name $basename \
        path $fullpath labels $imageLabels index $index busy 0 archive 0 member {}]
    set errors($drive) {}
    render $drive
}

proc ::fm7ui::set_archive {drive isZip memberName} {
    valid_drive $drive
    variable state
    dict set state($drive) archive [expr {!!$isZip}]
    dict set state($drive) member $memberName
    render $drive
}

proc ::fm7ui::request {operation drive args} {
    variable recovery
    variable dirty
    valid_drive $drive
    variable state
    variable errors
    if {[dict get $state($drive) busy]} {return}
    if {$operation ni {insert insertzip write writecopy image eject rescue discard}} {return}
    if {$recovery && $operation ni {rescue discard}} {return}
    if {$operation in {rescue discard} && (!$recovery || !$dirty($drive))} {return}
    if {$operation ni {insert insertzip} && ![dict get $state($drive) inserted]} {return}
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
        -filetypes {{{ディスク / ZIP} {.d77 .d88 .zip .D77 .D88 .ZIP}}} -multiple 0]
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
    variable state
    variable recovery
    variable window
    variable savingDialogCommand
    set wanted $checked($drive)
    if {[dict get $state($drive) media2dd]} {render $drive; return}
    if {$wanted && [dict get $state($drive) archive]} {
        if {$recovery || [dict get $state($drive) busy]} {render $drive; return}
        set initial [file tail [dict get $state($drive) member]]
        if {[catch {{*}$savingDialogCommand -parent $window -title "書き込み先のディスクを保存" \
            -initialfile $initial -defaultextension .d77 -confirmoverwrite 0 \
            -filetypes {{{D77 / D88 ディスク} {.d77 .d88 .D77 .D88}}}} selected]} {
            show_error $drive "保存先の選択画面を開けませんでした。"; return
        }
        if {$selected ne ""} {
            if {[file exists $selected]} {
                show_error $drive "既存のファイルには上書きできません。新しいファイル名を選んでください。"; return
            }
            request writecopy $drive [binary encode hex [encoding convertto utf-8 $selected]]
        }
        render $drive
        return
    }
    request write $drive $wanted
    render $drive
}

# The controller supplies filtered ZIP members; no filesystem extraction is done here.
# Keep this dialog asynchronous so TCL-EVAL can return to the Forth event loop.
proc ::fm7ui::choose_archive {drive fullpath memberNames {visible 1}} {
    valid_drive $drive
    variable window
    variable recovery
    if {$recovery} {return}
    set dialog $window.archive
    if {[winfo exists $dialog]} {destroy $dialog}
    toplevel $dialog
    wm withdraw $dialog
    wm title $dialog "ZIP内のディスクを選択"
    wm transient $dialog $window
    ttk::label $dialog.note -text "挿入するディスクを選んでください。"
    listbox $dialog.members -exportselection 0 -height 10 -width 60
    foreach member $memberNames {$dialog.members insert end $member}
    ttk::scrollbar $dialog.scroll -orient vertical -command [list $dialog.members yview]
    $dialog.members configure -yscrollcommand [list $dialog.scroll set]
    ttk::button $dialog.ok -text "選んで挿入" -command [list ::fm7ui::accept_archive $drive $fullpath]
    ttk::button $dialog.cancel -text "キャンセル" -command ::fm7ui::cancel_archive
    grid $dialog.note -row 0 -column 0 -columnspan 2 -sticky w -padx 12 -pady 10
    grid $dialog.members -row 1 -column 0 -sticky nsew -padx {12 0}
    grid $dialog.scroll -row 1 -column 1 -sticky ns -padx {0 12}
    grid $dialog.cancel -row 2 -column 0 -sticky w -padx 12 -pady 12
    grid $dialog.ok -row 2 -column 1 -sticky e -padx 12 -pady 12
    grid columnconfigure $dialog 0 -weight 1
    grid rowconfigure $dialog 1 -weight 1
    wm protocol $dialog WM_DELETE_WINDOW ::fm7ui::cancel_archive
    bind $dialog <Escape> {::fm7ui::cancel_archive; break}
    bind $dialog.members <Double-Button-1> [list $dialog.ok invoke]
    if {[llength $memberNames]} {$dialog.members selection set 0}
    focus $dialog.members
    if {$visible} {wm deiconify $dialog; update idletasks; grab $dialog}
}

proc ::fm7ui::cancel_archive {} {
    variable window
    set dialog $window.archive
    if {[winfo exists $dialog]} {grab release $dialog; destroy $dialog}
}

proc ::fm7ui::accept_archive {drive fullpath} {
    variable window
    set selected [$window.archive.members curselection]
    if {![llength $selected]} {return}
    cancel_archive
    request insertzip $drive [binary encode hex [encoding convertto utf-8 $fullpath]] [lindex $selected 0]
}

proc ::fm7ui::request_image {drive} {
    variable window
    set wanted [$window.body.canvas.content.drives.d$drive.images.choice current]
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
    if {$recovery} {cancel_archive}
    set dirty(0) [expr {!!$dirty0}]
    set dirty(1) [expr {!!$dirty1}]
    foreach d {0 1} {render $d}
    render_tape
    if {[winfo exists $window.footer]} {
        set blocked [expr {$recovery && ($dirty(0) || $dirty(1))}]
        $window.footer.close state [expr {$blocked ? "disabled" : "!disabled"}]
        if {[winfo exists $window.footer.gamepad]} {$window.footer.gamepad state [expr {$recovery ? "disabled" : "!disabled"}]}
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
    cancel_archive
    if {!$closing} {set closing 1; emit close}
}

proc ::fm7ui::hide {} {
    variable window
    variable closing
    cancel_archive
    if {[llength [info commands ::fm7pad::dismiss]]} {::fm7pad::dismiss}
    if {[winfo exists $window]} {wm withdraw $window}
    set closing 0
}

proc ::fm7ui::create {{visible 0}} {
    variable window
    variable state
    if {[winfo exists $window]} {if {$visible} {show}; return}
    toplevel $window
    wm withdraw $window
    wm title $window "FM-7 ディスク・テープ設定"
    wm protocol $window WM_DELETE_WINDOW ::fm7ui::request_close
    bind $window <Escape> {::fm7ui::request_close; break}
    bind $window <Control-F1> {focus .fm7disk.body.canvas.content.drives.d0.actions.choose; break}
    bind $window <MouseWheel> {::fm7ui::body_wheel [expr {-int(ceil(abs(%D) / 120.0)) * (%D < 0 ? -1 : 1)}]}
    bind $window <Button-4> {::fm7ui::body_wheel -1}
    bind $window <Button-5> {::fm7ui::body_wheel 1}
    bind $window <FocusIn> {::fm7ui::body_focus %W}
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
    ttk::label $window.header.title -text "ディスク・テープ設定" -font ::fm7ui::titleFont
    ttk::label $window.header.note -text "表示されるファイルは、現在挿入されているディスクとテープです。"
    grid $window.header.title -sticky w
    grid $window.header.note -sticky w -pady {6p 0}
    grid $window.header -row 0 -column 0 -sticky ew
    ttk::frame $window.body
    canvas $window.body.canvas -highlightthickness 0 -borderwidth 0 -height 1 -width 1 \
        -background [ttk::style lookup TFrame -background] -yscrollincrement 20 \
        -yscrollcommand ::fm7ui::body_scrollbar
    ttk::scrollbar $window.body.scroll -orient vertical -command [list $window.body.canvas yview]
    ttk::frame $window.body.canvas.content
    $window.body.canvas create window 0 0 -anchor nw -window $window.body.canvas.content -tags media
    bind $window.body.canvas <Configure> {::fm7ui::body_width %w}
    bind $window.body.canvas.content <Configure> ::fm7ui::body_region
    grid $window.body.canvas -row 0 -column 0 -sticky nsew
    grid columnconfigure $window.body 0 -weight 1
    grid rowconfigure $window.body 0 -weight 1
    grid columnconfigure $window.body.canvas.content 0 -weight 1
    grid $window.body -row 1 -column 0 -sticky nsew
    ttk::frame $window.body.canvas.content.drives -padding {18p 0 18p 0}
    grid $window.body.canvas.content.drives -in $window.body.canvas.content -row 0 -column 0 -sticky ew
    grid columnconfigure $window.body.canvas.content.drives 0 -weight 1
    foreach d {0 1} {
        set c $window.body.canvas.content.drives.d$d
        ttk::labelframe $c -text " ドライブ$d " -padding {14p 10p}
        ttk::label $c.status -text "未挿入"
        ttk::entry $c.path -state readonly -textvariable ::fm7ui::path($d) -width 54 -justify right
        ttk::label $c.member -wraplength 440p
        grid $c.status -row 0 -column 0 -sticky w
        grid $c.path -row 1 -column 0 -sticky ew -pady {8p 0}
        grid $c.member -row 2 -column 0 -sticky ew -pady {4p 0}
        ttk::frame $c.images
        ttk::label $c.images.label -text "収録ディスク"
        ttk::combobox $c.images.choice -state readonly -textvariable ::fm7ui::image($d)
        bind $c.images.choice <<ComboboxSelected>> [list ::fm7ui::request_image $d]
        grid $c.images.label -row 0 -column 0 -padx {0 8p}
        grid $c.images.choice -row 0 -column 1 -sticky ew
        grid columnconfigure $c.images 1 -weight 1
        grid $c.images -row 3 -column 0 -sticky ew -pady {8p 0}
        ttk::frame $c.actions
        ttk::button $c.actions.choose -style FM7.TButton -text "ディスクを選んで挿入…" -command [list ::fm7ui::choose $d]
        ttk::button $c.actions.eject -style FM7.TButton -text "取り出す" -command [list ::fm7ui::request eject $d]
        ttk::checkbutton $c.actions.write -text "書き込みを許可" \
            -variable ::fm7ui::checked($d) -command [list ::fm7ui::request_write $d]
        grid $c.actions.choose -row 0 -column 0 -sticky w
        grid $c.actions.eject -row 0 -column 1 -padx {8p 14p}
        grid $c.actions.write -row 0 -column 2 -sticky e
        grid columnconfigure $c.actions 2 -weight 1
        grid $c.actions -row 4 -column 0 -sticky ew -pady {10p 0}
        ttk::label $c.error -textvariable ::fm7ui::errors($d) -foreground #a52828 \
            -wraplength [expr {[font measure TkDefaultFont M] * 64}]
        grid $c.error -row 5 -column 0 -sticky ew -pady {4p 0}
        ttk::frame $c.rescue
        ttk::button $c.rescue.save -style FM7.TButton -text "別の場所へ救出…" -command [list ::fm7ui::choose_rescue $d]
        ttk::button $c.rescue.discard -style FM7.TButton -text "変更を破棄して取り出す…" -command [list ::fm7ui::confirm_discard $d]
        grid $c.rescue.save -row 0 -column 0 -sticky w
        grid $c.rescue.discard -row 0 -column 1 -padx {8p 0}
        grid $c.rescue -row 6 -column 0 -sticky ew -pady {4p 0}
        grid columnconfigure $c 0 -weight 1
        grid $c -row $d -column 0 -sticky ew -pady {8p 0}
        render $d
    }
    create_tape
    ttk::frame $window.footer -padding {18p 12p 18p 16p}
    ttk::label $window.footer.rule -text "ディスクは挿入時・リセット時に読み取り専用に戻ります。"
    ttk::label $window.footer.notice -text "設定中はエミュレーターを一時停止します。閉じると再開します。" -wraplength 440p
    ttk::button $window.footer.close -style FM7.TButton -text "設定画面を閉じる" -command ::fm7ui::request_close
    ttk::button $window.footer.gamepad -text "ゲームパッド設定…" -command ::fm7pad::open
    grid $window.footer.rule -row 0 -column 0 -columnspan 2 -sticky w
    grid $window.footer.notice -row 1 -column 0 -columnspan 2 -sticky w -pady {3p 12p}
    grid $window.footer.close -row 2 -column 1 -sticky e
    grid $window.footer.gamepad -row 2 -column 0 -sticky w
    grid columnconfigure $window.footer 1 -weight 1
    grid $window.footer -row 2 -column 0 -sticky ew
    grid columnconfigure $window 0 -weight 1
    grid rowconfigure $window 1 -weight 1
    update idletasks
    fit_minimum
    foreach d {0 1} {
        schedule_path_tail $window.body.canvas.content.drives.d$d.path
    }
    schedule_path_tail $window.body.canvas.content.tape.path
    if {$visible} {show}
}

proc ::fm7ui::show {{drive 0}} {
    variable window
    variable closing
    valid_drive $drive
    if {![winfo exists $window]} {create}
    set closing 0
    fit_minimum
    wm deiconify $window
    place_visible
    raise $window
    foreach d {0 1} {
        schedule_path_tail $window.body.canvas.content.drives.d$d.path
    }
    schedule_path_tail $window.body.canvas.content.tape.path
    focus $window.body.canvas.content.drives.d$drive.actions.choose
}

namespace eval ::fm7ui {
    variable tapeInserted 0
    variable tapePath {}
    variable tapeMember {}
    variable tapeError {}
    variable tapeFast 1
}
proc ::fm7ui::create_tape {} {
    variable window
    set c $window.body.canvas.content.tape
    ttk::labelframe $c -text " テープ · 読み取り専用 " -padding {14p 10p}
    ttk::label $c.status -text "未挿入"
    ttk::entry $c.path -state readonly -textvariable ::fm7ui::tapePath -width 54 -justify right
    ttk::label $c.member -textvariable ::fm7ui::tapeMember -wraplength 440p
    ttk::frame $c.actions
    ttk::checkbutton $c.fast -text "高速読込（読込中は消音）" -variable ::fm7ui::tapeFast \
        -command {::fm7ui::tape_request tapefast $::fm7ui::tapeFast}
    ttk::button $c.actions.choose -text "テープを挿入…" -command ::fm7ui::choose_tape
    ttk::button $c.actions.eject -text "取り出す" -command {::fm7ui::tape_request tapeeject}
    ttk::button $c.actions.rewind -text "巻き戻す" -command {::fm7ui::tape_request taperewind}
    grid $c.actions.choose -row 0 -column 0 -sticky w
    grid $c.actions.eject -row 0 -column 1 -padx 8p
    grid $c.actions.rewind -row 0 -column 2
    ttk::label $c.error -textvariable ::fm7ui::tapeError -foreground #a52828 -wraplength 440p
    grid $c.status -sticky w
    grid $c.path -sticky ew -pady {4p 0}
    grid $c.member -sticky ew
    grid $c.actions -sticky ew -pady {6p 0}
    grid $c.fast -sticky w -pady {6p 0}
    grid $c.error -sticky ew
    grid columnconfigure $c 0 -weight 1
    grid $c -in $window.body.canvas.content -row 1 -column 0 -sticky ew -padx 18p -pady {8p 0}
    render_tape
}
proc ::fm7ui::render_tape {} {
    variable window
    variable recovery
    variable tapeInserted
    if {![winfo exists $window.body.canvas.content.tape]} {return}
    $window.body.canvas.content.tape.status configure -text [expr {$tapeInserted ? "挿入済み · 読み取り専用" : "未挿入"}]
    $window.body.canvas.content.tape.actions.choose configure -text [expr {$tapeInserted ? "テープを交換…" : "テープを挿入…"}]
    $window.body.canvas.content.tape.actions.choose state [expr {$recovery ? "disabled" : "!disabled"}]
    $window.body.canvas.content.tape.fast state [expr {$recovery ? "disabled" : "!disabled"}]
    foreach action {eject rewind} {
        $window.body.canvas.content.tape.actions.$action state [expr {$recovery || !$tapeInserted ? "disabled" : "!disabled"}]
    }
}
proc ::fm7ui::set_tape {inserted path member} {
    variable window
    variable tapeInserted
    variable tapePath
    variable tapeMember
    set tapeInserted [expr {!!$inserted}]
    set pathChanged [expr {$tapePath ne $path}]
    if {$pathChanged} {set tapePath $path}
    set tapeMember [expr {$member eq "" ? "" : "ZIP内: $member"}]
    render_tape
    if {$pathChanged && [winfo exists $window.body.canvas.content.tape.path]} {
        schedule_path_tail $window.body.canvas.content.tape.path
    }
}
proc ::fm7ui::set_tape_fast {enabled} {
    variable tapeFast
    set tapeFast [expr {!!$enabled}]
    render_tape
}
proc ::fm7ui::show_tape_error {message} {
    variable tapeError
    set tapeError $message
    render_tape
}
proc ::fm7ui::tape_request {operation args} {
    variable recovery
    variable tapeError
    if {$recovery} {return}
    set tapeError {}
    emit $operation {*}$args
}
proc ::fm7ui::choose_tape {} {
    variable window
    variable recovery
    variable fileDialogCommand
    if {$recovery} {return}
    if {[catch {{*}$fileDialogCommand -parent $window -title "T77テープを選択" \
        -filetypes {{{T77 / ZIP} {.t77 .T77 .zip .ZIP}} {{すべてのファイル} *}}} selected]} {
        show_tape_error "ファイル選択画面を開けませんでした。"; return
    }
    if {$selected ne ""} {tape_request tapeinsert [binary encode hex [encoding convertto utf-8 $selected]]}
}
proc ::fm7ui::choose_tape_archive {fullpath memberNames {visible 1}} {
    variable window
    choose_archive 0 $fullpath $memberNames $visible
    wm title $window.archive "ZIP内のテープを選択"
    $window.archive.note configure -text "挿入するT77テープを選んでください。"
    $window.archive.ok configure -command [list ::fm7ui::accept_tape_archive $fullpath]
}
proc ::fm7ui::accept_tape_archive {fullpath} {
    variable window
    set selected [$window.archive.members curselection]
    if {![llength $selected]} {return}
    cancel_archive
    tape_request tapezip [binary encode hex [encoding convertto utf-8 $fullpath]] [lindex $selected 0]
}
