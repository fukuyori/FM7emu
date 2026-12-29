#Requires -Version 7.0
# Windows acceptance test with a generated one-track D77 and an original test IPL. MIT.
[CmdletBinding()]
param([string]$PayloadDirectory, [string]$RomDirectory)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = New-Item -ItemType Directory -Path (Join-Path $root ('build/av boot ' + [guid]::NewGuid().ToString('N')))
$options = @()
if ($PayloadDirectory) {
    $program = (Resolve-Path (Join-Path $PayloadDirectory 'FM7emu.exe')).Path
    $cwd = $work.FullName
} else {
    $program = (Get-Command sigma -CommandType Application).Source
    $options += 'play.fs'
    $cwd = $root
}
if ($RomDirectory) { $options += @('--roms',(Resolve-Path -LiteralPath $RomDirectory).Path) }
$options += @('--model','fm77av20ex','--headless','--mute')
function Test-AVRun([string[]]$Flags,[string]$Pattern) {
    $output = & $program @options @Flags 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0 -or $output -notmatch $Pattern) { throw "AV boot failed $Flags`n$output" }
}
# The first sector sets every digital palette entry to green and loops.
# LDA #4 / STA $FD38..$FD3F / BRA *
$disk = [byte[]]::new(688+16*272)
[BitConverter]::GetBytes([int]$disk.Length).CopyTo($disk,28)
[BitConverter]::GetBytes([int]688).CopyTo($disk,32)
foreach ($sector in 1..16) {
    $start = 688+($sector-1)*272
    $disk[$start+2] = $sector
    $disk[$start+3] = 1
    $disk[$start+4] = 16
    $disk[$start+15] = 1
}
$ipl = @(0x86,4)
foreach ($port in 0x38..0x3f) { $ipl += @(0xb7,0xfd,$port) }
$ipl += @(0x20,0xfe)
([byte[]]$ipl).CopyTo($disk,704)
$path = Join-Path $work.FullName 'probe.d77'

[IO.File]::WriteAllBytes($path,$disk)
Add-Type -AssemblyName System.Drawing
Push-Location $cwd
try {
    Test-AVRun @('--frames','350','--script',"$root/disks/scripts/ready.boot") '(?s)Ready.*80235 .*Frames: 350'
    foreach ($drive in 0,1) {
        $disk[27] = 16*$drive # 2D in drive 0, 2DD in drive 1
        [IO.File]::WriteAllBytes($path,$disk)
        $png = Join-Path $work.FullName "drive$drive.png"
        Test-AVRun @('--frames','300',"--disk$drive",$path,'--png',$png) 'Frames: 300'
        $image = [Drawing.Bitmap]::new($png)
        try {
            foreach ($x in 0,320,639) {
                if (($image.GetPixel($x,100).ToArgb() -band 0xffffff) -ne 0x00ff00) {
                    throw "IPL marker absent on drive $drive, x=$x. See $png"
                }
            }
        } finally { $image.Dispose() }
    }
    # Switch to 320x200, use X as the 12-bit palette index and program all
    # entries to RGB #BB7733 so the result is independent of the boot logo.
    $analog = @(0x86,0x40,0xb7,0xfd,0x12, 0x8e,0,0)
    $loop = $analog.Count
    $analog += @(0xbf,0xfd,0x30)
    foreach ($port in 0x32..0x34) {
        $level = @(3,11,7)[$port-0x32]
        $analog += @(0x86,$level,0xb7,0xfd,$port)
    }
    $analog += @(0x30,1, 0x8c,0x10,0)
    $analog += @(0x26,(256+$loop-$analog.Count-2), 0x20,0xfe)
    ([byte[]]$analog).CopyTo($disk,704)
    $disk[27] = 0
    [IO.File]::WriteAllBytes($path,$disk)
    $png = Join-Path $work.FullName 'analog.png'
    Test-AVRun @('--frames','300','--disk0',$path,'--png',$png) 'Frames: 300'
    $image = [Drawing.Bitmap]::new($png)
    try {
        if ($image.Width -ne 320 -or $image.Height -ne 200) { throw "Wrong analog dimensions: $png" }
        foreach ($x in 0,159,319) {
            foreach ($y in 0,99,199) {
                if (($image.GetPixel($x,$y).ToArgb() -band 0xffffff) -ne 0xbb7733) {
                    throw "Analog marker absent at $x,$y. See $png"
                }
            }
        }
    } finally { $image.Dispose() }
    'AV20EX BASIC, both IPL checks and analog PNG passed.'
} finally { Pop-Location }
