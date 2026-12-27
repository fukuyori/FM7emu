# FM7emu gamepad assignment view and data-only settings (MIT).
namespace eval ::fm7profiles {
    variable media {}
    variable current [list common 共通 [lrepeat 80 0]]
}
proc ::fm7profiles::activate {ids} {
    variable media
    variable current
    if {$ids ne $media} {
        set current [resolve $ids]
        set media $ids
    }
}
namespace eval ::fm7pad {
    variable window .fm7pad
    variable config_path {}
    variable devices {}
    variable active 0
    variable learning -1
    variable message {}
    variable saved [dict create version 1 ports {}]
    variable draft $saved
    variable selected
    variable labels
    variable chosen
    variable connection
    variable pending
    foreach p {0 1} {set pending($p) {}}
    foreach p {0 1} {set chosen($p) {}; set connection($p) {未接続}; set selected($p) {未接続}; set labels($p,0) {未登録}; set labels($p,1) {未登録}}
}
proc ::fm7pad::validate {data} {
    if {[catch {dict size $data}]} {error {設定ファイルの形式が正しくありません。}}
    if {![dict exists $data version] || [dict get $data version] ne "1" || ![dict exists $data ports]} {error {対応していない設定形式です。}}
    set ports [dict get $data ports]
    dict for {p s} $ports {
        if {$p ni {0 1} || [lsort [dict keys $s]] ne {b1 b2 guid}} {error {端子の設定が正しくありません。}}
        if {![regexp {^[0-9a-fA-F]{32}$} [dict get $s guid]]} {error {機器の識別情報が正しくありません。}}
        dict set ports $p guid [string tolower [dict get $s guid]]
        foreach k {b1 b2} {
            set b [dict get $s $k]
            if {![string is integer -strict $b] || $b < 0 || $b > 31} {error {ボタンの登録が完了していません。}}
        }
    }
    return [dict create version 1 ports $ports]
}
proc ::fm7pad::read_config {} {
    variable config_path
    if {$config_path eq "" || ![file exists $config_path]} {return [dict create version 1 ports {}]}
    if {[file size $config_path] > 16384} {error {設定ファイルが大きすぎます。}}
    set f [::open $config_path r]
    try {fconfigure $f -encoding utf-8; set data [read $f 16385]} finally {close $f}
    return [validate $data]
}
proc ::fm7pad::write_config {data} {
    variable config_path
    set data [validate $data]
    if {$config_path eq ""} {error {設定の保存先が設定されていません。}}
    file mkdir [file dirname $config_path]
    set temp "$config_path.[pid].[clock clicks].tmp"
    set f [::open $temp {WRONLY CREAT EXCL}]
    try {
        fconfigure $f -encoding utf-8 -translation lf
        puts $f $data
        close $f
        set f {}
        file rename -force $temp $config_path
    } finally {
        if {$f ne ""} {catch {close $f}}
        if {[file exists $temp]} {file delete $temp}
    }
}
proc ::fm7pad::apply_config {data} {
    variable saved
    variable draft
    set saved [validate $data]
    set draft $saved
    render
}
proc ::fm7pad::emit {args} {::fm7ui::emit {*}$args}
proc ::fm7pad::restore {} {
    set data [read_config]
    apply_config $data
    foreach p {0 1} {
        if {[dict exists $data ports $p]} {
            set s [dict get $data ports $p]
            emit padrestore $p [dict get $s guid] [dict get $s b1] [dict get $s b2]
        } else {emit padrestore $p - -1 -1}
    }
}
proc ::fm7pad::set_devices {rows} {
    variable devices
    set devices $rows
    render
}
proc ::fm7pad::set_port {p guid b1 b2 connected status} {
    if {$p ni {0 1}} {error {invalid port}}
    variable draft
    variable connection
    variable pending
    if {$pending($p) ne ""} {
        set expected $pending($p)
        if {$expected eq "-"} {set expected {}}
        if {[string tolower $guid] ne $expected || $b1 != -1 || $b2 != -1} {return}
        set pending($p) {}
    }
    set connection($p) [expr {$status ne "" ? $status : ($connected ? "接続中" : "未接続（機器を選び直してください）")}]
    if {$guid eq ""} {dict unset draft ports $p} else {
        dict set draft ports $p [dict create guid [string tolower $guid] b1 $b1 b2 $b2]
    }
    render
}
proc ::fm7pad::capture_status {p slot status {button -1}} {
    variable learning
    variable message
    variable draft
    if {$p ni {0 1} || $slot ni {0 1}} {error {invalid capture}}
    switch -- $status {
        release {set message {いったんすべてのボタンを離してください。}}
        waiting {set message {登録するボタンを1つ押してください。}}
        multiple {set message {複数のボタンが押されています。離してから1つだけ押してください。}}
        done {
            if {$button < 0 || $button > 31 || ![dict exists $draft ports $p]} {error {invalid button}}
            dict set draft ports $p b[expr {$slot+1}] $button
            set learning -1
            set message {登録しました。「保存して閉じる」で確定します。}
        }
        cancel {set learning -1; set message {ボタン登録を中止しました。}}
        error {set learning -1; set message {機器が切断されたか、登録できませんでした。}}
        default {error {invalid capture status}}
    }
    render
}
proc ::fm7pad::choose {p} {
    variable window
    variable devices
    variable chosen
    variable pending
    variable draft
    set i [$window.p$p.device current]
    if {$i <= 0} {disconnect $p; return}
    lassign [lindex $devices [expr {$i-1}]] index id guid name mapped
    set chosen($p) [list $index $id]
    set pending($p) [string tolower $guid]
    dict set draft ports $p [dict create guid $pending($p) b1 -1 b2 -1]
    render
    emit padselect $p $index $id
}
proc ::fm7pad::disconnect {p} {
    variable draft
    variable learning
    variable chosen
    variable connection
    variable pending
    set pending($p) -
    set chosen($p) {}
    set connection($p) {未接続}
    set learning -1
    dict unset draft ports $p
    emit padcancel
    emit padselect $p -1 0
    render
}
proc ::fm7pad::learn {p slot} {
    variable learning
    variable message
    set learning $p
    set message {いったんすべてのボタンを離してください。}
    emit padlearn $p $slot
    render
}
proc ::fm7pad::cancel_capture {} {
    variable learning
    variable message
    set learning -1
    set message {ボタン登録を中止しました。}
    emit padcancel
    render
}
proc ::fm7pad::cancel {} {
    variable active
    variable window
    variable draft
    variable saved
    variable pending
    foreach p {0 1} {set pending($p) {}}
    cancel_capture
    set draft $saved
    set active 0
    emit padclosecancel
    if {[winfo exists $window]} {destroy $window}
}
proc ::fm7pad::dismiss {} {
    variable active
    if {$active} {cancel}
}
proc ::fm7pad::save {} {
    variable draft
    variable saved
    variable active
    variable window
    variable message
    variable pending
    if {$pending(0) ne "" || $pending(1) ne ""} {set message {機器の選択を確認中です。少し待ってください。}; return}
    if {[catch {write_config $draft} problem]} {set message "保存できませんでした。$problem"; return}
    set saved $draft
    emit padcancel
    emit padapply
    set active 0
    destroy $window
}
proc ::fm7pad::render {} {
    variable window
    variable devices
    variable draft
    variable learning
    variable selected
    variable labels
    variable chosen
    variable pending
    if {![winfo exists $window]} {return}
    set names [list {未接続}]
    foreach row $devices {lassign $row i id guid name mapped; lappend names "$name （機器[expr {$i+1}]・[expr {$mapped ? {標準配置} : {個別登録}}]）"}
    foreach p {0 1} {
        set c $window.p$p
        $c.device configure -values $names
        set selected($p) {未接続}
        set assigned [dict exists $draft ports $p]
        if {$assigned} {
            set guid [dict get $draft ports $p guid]
            set selected($p) {設定済みの機器 · 未接続}
            set matching {}
            foreach row $devices {lassign $row i id g name mapped; if {$guid eq $g} {lappend matching $row}}
            if {[llength $matching] > 1} {set selected($p) {同じ機器が複数あります · 選び直してください}}
            foreach row $matching {
                lassign $row i id g name mapped
                if {[llength $matching] == 1 || $chosen($p) eq [list $i $id]} {
                    set selected($p) "$name （機器[expr {$i+1}]・[expr {$mapped ? {標準配置} : {個別登録}}]）"
                    break
                }
            }
        }
        foreach slot {0 1} {
            set b -1
            if {$assigned} {set b [dict get $draft ports $p b[expr {$slot+1}]]}
            set labels($p,$slot) [expr {$b >= 0 ? "ボタン番号 [expr {$b+1}]" : "未登録"}]
            $c.learn$slot state [expr {$assigned && $learning < 0 && $pending($p) eq "" ? "!disabled" : "disabled"}]
        }
        $c.device state [expr {$learning < 0 ? "readonly" : "disabled"}]
    }
    $window.actions.stop state [expr {$learning >= 0 ? "!disabled" : "disabled"}]
    set valid [expr {$learning < 0 && $pending(0) eq "" && $pending(1) eq "" && ![catch {validate $draft}]}]
    $window.actions.save state [expr {$valid ? "!disabled" : "disabled"}]
}
proc ::fm7pad::open {} {
    variable window
    variable active
    variable saved
    variable draft
    variable message
    variable learning
    variable chosen
    variable connection
    variable pending
    if {[winfo exists $window]} {raise $window; return}
    set draft $saved
    set active 1
    set learning -1
    foreach p {0 1} {set pending($p) {}; set chosen($p) {}; set connection($p) {接続状態を確認中…}}
    set message {機器を選び、使いたいボタンを押して登録してください。}
    toplevel $window
    wm title $window {FM-7 ゲームパッド設定}
    wm protocol $window WM_DELETE_WINDOW ::fm7pad::cancel
    bind $window <Escape> {::fm7pad::cancel; break}
    if {[winfo exists .fm7disk]} {wm transient $window .fm7disk}
    foreach p {0 1} {
        set c $window.p$p
        ttk::labelframe $c -text " ジョイスティック端子[expr {$p+1}] " -padding 12
        ttk::combobox $c.device -state readonly -textvariable ::fm7pad::selected($p) -width 44
        bind $c.device <<ComboboxSelected>> [list ::fm7pad::choose $p]
        grid $c.device -row 0 -column 0 -columnspan 2 -sticky ew
        foreach slot {0 1} {
            ttk::button $c.learn$slot -text "ボタン[expr {$slot+1}]を登録…" -command [list ::fm7pad::learn $p $slot]
            ttk::label $c.value$slot -textvariable ::fm7pad::labels($p,$slot)
            grid $c.learn$slot -row [expr {$slot+1}] -column 0 -sticky w -pady 5
            grid $c.value$slot -row [expr {$slot+1}] -column 1 -sticky w -padx 8
        }
        ttk::button $c.disconnect -text {接続を解除} -command [list ::fm7pad::disconnect $p]
        grid $c.disconnect -row 3 -column 0 -sticky w
        ttk::label $c.connection -textvariable ::fm7pad::connection($p) -wraplength 400
        grid $c.connection -row 4 -column 0 -columnspan 2 -sticky w -pady 4
        grid $c -sticky ew -padx 14 -pady 8
    }
    ttk::label $window.note -text {方向は十字キー。標準対応機器は左スティックも使えます。} -wraplength 420
    ttk::label $window.status -textvariable ::fm7pad::message -wraplength 420
    grid $window.note -sticky w -padx 14 -pady 4
    grid $window.status -sticky w -padx 14 -pady 4
    ttk::frame $window.actions -padding 12
    ttk::button $window.actions.stop -text {登録を中止} -command ::fm7pad::cancel_capture
    ttk::button $window.actions.cancel -text {キャンセル} -command ::fm7pad::cancel
    ttk::button $window.actions.save -text {保存して閉じる} -command ::fm7pad::save
    pack $window.actions.stop $window.actions.cancel $window.actions.save -side left -padx 4
    grid $window.actions -sticky e
    render
    emit padopen
}

# One data-only Tcl dictionary per medium. Profile names are dictionary keys,
# never file names or scripts. A read or selection must not create a file.
namespace eval ::fm7profiles {
    variable warning {}
    variable maxBytes 1048576
}
proc ::fm7profiles::path {id} {
    if {$id ne "common" && ![regexp {^[0-9a-f]{8}-(0|[1-9][0-9]*)$} $id]} {
        error {媒体の識別情報が正しくありません。}
    }
    if {$::fm7pad::config_path eq ""} {error {設定の保存先が設定されていません。}}
    return [file join [file dirname $::fm7pad::config_path] gamepads $id.pad]
}
proc ::fm7profiles::check_entry {id name mapping} {
    if {($id eq "common" && $name ne "共通") || [string trim $name] eq "" || [regexp {[[:cntrl:]]} $name]} {
        error {設定名が正しくありません。}
    }
    if {[llength $mapping] != 80} {error {端子ごとに40個のキー割り当てが必要です。}}
    foreach code $mapping {
        if {![regexp {^(0|[1-9][0-9]{0,2})$} $code] || ($code > 127 && ($code < 257 || $code > 266))} {
            error {割り当てるキーの番号が正しくありません。}
        }
    }
}
proc ::fm7profiles::read_data {id} {
    variable maxBytes
    set target [path $id]
    if {![file exists $target]} {return {}}
    if {![file isfile $target]} {error {設定の保存先がファイルではありません。}}
    set channel [open $target rb]
    try {set bytes [read $channel [expr {$maxBytes+1}]]} finally {close $channel}
    if {[string length $bytes] > $maxBytes} {error {設定ファイルが大きすぎます。}}
    set data [encoding convertfrom utf-8 $bytes]
    if {[encoding convertto utf-8 $data] ne $bytes || [llength $data] != 6 ||
        [lsort [dict keys $data]] ne {mappings selected version} || [dict get $data version] ne "1"} {
        error {設定ファイルの形式が正しくありません。}
    }
    set mappings [dict get $data mappings]
    if {[llength $mappings] != 2 * [dict size $mappings] || ![dict exists $mappings [dict get $data selected]]} {
        error {設定名の重複または選択中の設定の欠落があります。}
    }
    dict for {name mapping} $mappings {check_entry $id $name $mapping}
    return $data
}
proc ::fm7profiles::save {id name mapping} {
    variable maxBytes
    variable warning
    check_entry $id $name $mapping
    set target [path $id]
    # Refuse to replace a damaged file, including unselected profiles in it.
    set data [read_data $id]
    if {$data eq ""} {set data [dict create version 1]}
    dict set data selected $name
    dict set data mappings $name [list {*}$mapping]
    set bytes [encoding convertto utf-8 "$data\n"]
    if {[string length $bytes] > $maxBytes} {error {設定ファイルが大きすぎます。}}
    file mkdir [file dirname $target]
    set temp "$target.[pid].[clock clicks].tmp"
    set channel [open $temp {WRONLY CREAT EXCL} 0600]
    try {
        fconfigure $channel -translation binary
        puts -nonewline $channel $bytes
        close $channel
        set channel {}
        file rename -force -- $temp $target
    } finally {
        if {$channel ne ""} {catch {close $channel}}
        if {[file exists $temp]} {file delete -- $temp}
    }
    set warning {}
}
proc ::fm7profiles::lookup {id} {
    variable warning
    if {[catch {read_data $id} data]} {
        set warning "キー割り当て（$id）を読み込めません。$data"
        return {}
    }
    return $data
}
proc ::fm7profiles::names {id} {
    set data [lookup $id]
    if {$data eq ""} {return {}}
    return [dict keys [dict get $data mappings]]
}
proc ::fm7profiles::load {id name} {
    set data [lookup $id]
    if {$data eq ""} {return {}}
    if {$name eq ""} {set name [dict get $data selected]}
    if {![dict exists $data mappings $name]} {return {}}
    return [dict get $data mappings $name]
}
proc ::fm7profiles::resolve {ids} {
    variable warning
    set warning {}
    # Input order: tape, drive 1, drive 0. Absence is an empty string.
    foreach id [linsert $ids end common] {
        if {$id eq ""} {continue}
        set data [lookup $id]
        if {$data eq ""} {continue}
        set name [dict get $data selected]
        return [list $id $name [dict get $data mappings $name]]
    }
    return [list common 共通 [lrepeat 80 0]]
}
