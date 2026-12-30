#Requires -Version 7.0
# Exercise the CLI from source or from an isolated distribution. No game media. MIT.
[CmdletBinding()]
param([string]$PayloadDirectory, [string]$RomDirectory)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = New-Item -ItemType Directory -Path (Join-Path $root ('build/boot-cli-' + [guid]::NewGuid().ToString('N')))
$arguments = @()
if ($PayloadDirectory) {
    $program = (Resolve-Path (Join-Path $PayloadDirectory 'FM7emu.exe')).Path
    $cwd = $work.FullName
} else {
    $program = (Get-Command sigma -CommandType Application).Source
    $arguments += (Join-Path $root 'play.fs')
    $cwd = $work.FullName
}
if ($RomDirectory) { $arguments += @('--roms',(Resolve-Path $RomDirectory).Path) }
$scriptPath = Join-Path $work.FullName '起動 test.boot'
function Test-BootScript([string[]]$Lines, [int]$Frames, [string]$Pattern, [switch]$Failure, [string[]]$Options) {
    Set-Content -LiteralPath $scriptPath -Value $Lines -Encoding utf8BOM
    $flags = @('--headless','--script',$scriptPath)
    if ($Frames) { $flags += @('--frames',$Frames) }
    $output = & $program @arguments @flags @Options 2>&1 | Out-String
    if (($LASTEXITCODE -ne 0) -ne [bool]$Failure -or $output -notmatch $Pattern) {
        throw "Unexpected exit $LASTEXITCODE for $Lines with $flags $Options`n$output"
    }
}
Push-Location $cwd
try {
    Test-BootScript @('RESET','WAIT "Ready"','KEY P','TYPE "RINT 12345+67890"','WAIT "80235"') 350 '(?s)PRINT 12345\+67890.* 80235 .*Frames: 350'
    Test-BootScript @('DISK 0 "absent.d77"','# 構文検査が先','UNKNOWN') 1 'line 3 invalid syntax' -Failure
    Test-BootScript @('TIMEOUT 1','WAIT "missing"') 10 'line 2 timed out' -Failure
    Test-BootScript @('SLEEP 500','RESET','SLEEP 100') 38 'Frames: 38'
    Test-BootScript @('SLEEP 500','RESET','SLEEP 100') 37 'line 3 frame limit' -Failure
    Test-BootScript @('TAPE "missing.t77"') 2 'line 1 command or file error' -Failure
    Test-BootScript @('RESET') 10 'cannot be combined' -Failure -Options @('--type','unused.txt')
    Test-BootScript @('RESET') 0 'FM7 error: -4900' -Failure
    Test-BootScript @('ROMS "a"','ROMS "b"') 1 'line 2 invalid syntax' -Failure
    Test-BootScript @('BOOT DOS','BOOT BASIC') 1 'line 2 invalid syntax' -Failure
    Test-BootScript @('BOOT DOS') 1 'line 1 BOOT DOS requires --model fm7' -Failure -Options @('--model','fm77av20ex')
    Test-BootScript @('MODEL fm7','MODEL fm77av20ex') 1 'line 2 invalid syntax' -Failure
    Test-BootScript @('MODEL fm77av20ex','BOOT DOS') 1 'line 2 BOOT DOS requires --model fm7' -Failure
    Test-BootScript @('MODEL fm77av20ex','RESET') 2 'Frames: 2' -Options @('--model','fm7')
    Test-BootScript @('BOOT DOS','WAIT "Ready"') 350 'Frames: 350' -Options @('--boot','basic')
    if ($RomDirectory) {
        Test-BootScript @('ROMS "absent"') 2 'Frames: 2'
    } else {
        $relative = if ($PayloadDirectory) { 'bundled/7032/fm7' } else { 'roms/fm7' }
        $base = if ($PayloadDirectory) { Split-Path -Parent $program } else { $root }
        Test-BootScript @("ROMS `"$relative`"") 2 'Frames: 2'
        Test-BootScript @('SLEEP 500','ROMS "absent"') 2 'line 2 command or file error' -Failure
        Test-BootScript @('ROMS "absent"') 2 'Frames: 2' -Options @('--roms',(Join-Path $base $relative))
    }
    Test-BootScript @('RESET') 2 'Frames: 2' -Options @('--png','frame.png')
    if (-not (Test-Path -LiteralPath 'frame.png' -PathType Leaf)) { throw 'Missing frame.png' }
    Test-BootScript @('RESET') 2 'Cannot save PNG: missing/frame\.png' -Failure -Options @('--png','missing/frame.png')
    'Boot script CLI checks passed.'
} finally { Pop-Location }
