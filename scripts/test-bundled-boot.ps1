#Requires -Version 7.0
# Run from a separate, initially empty working directory. No GUI or sound.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$PayloadDirectory, [string]$OriginalRomDirectory, [string]$OriginalAvRomDirectory)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = (Resolve-Path -LiteralPath (Join-Path $PayloadDirectory 'FM7emu.exe')).Path
if ($OriginalRomDirectory) {
    $OriginalRomDirectory = (Resolve-Path -LiteralPath $OriginalRomDirectory).Path
}
if ($OriginalAvRomDirectory) {
    $OriginalAvRomDirectory = (Resolve-Path -LiteralPath $OriginalAvRomDirectory).Path
}
$work = Join-Path $root ('build/boot check ' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
function Test-PlayerRun([string[]]$Options, [string]$Pattern, [switch]$ExpectError) {
    $output = & $exe @Options 2>&1 | Out-String
    if (($LASTEXITCODE -ne 0) -ne [bool]$ExpectError -or $output -notmatch $Pattern) {
        throw "Unexpected result for $Options ($LASTEXITCODE): $output"
    }
}
Push-Location -LiteralPath $work
try {
    Test-PlayerRun @('--help') 'bundled/7032/fm7'
    $headless = @('--headless','--mute','--frames','180')
    Test-PlayerRun $headless '(?s)@7032.*Ready.*Frames: 180'
    Test-PlayerRun @('--headless','--mute','--frames','700','--type',"$root/tests/data/basic.txt") '(?s)RUN.*80235 .*Ready'
    # Draw one glyph from the guest's Kanji ports and compare every pixel.
    @'
5 CLS
10 POKE &HFD20,120
20 FOR Y=0 TO 15
30 POKE &HFD21,32+Y
40 FOR X=0 TO 1
50 A=PEEK(&HFD22+X)
60 FOR J=0 TO 7
70 IF (A AND 2^(7-J))<>0 THEN PSET (X*8+J+100,Y+150),7
80 NEXT J
90 NEXT X
100 NEXT Y
110 PRINT "DONE"
120 GOTO 120
RUN
'@ | Set-Content -LiteralPath 'glyph.txt' -Encoding ascii
    foreach ($model in 'fm7','fm77av20ex') {
        Test-PlayerRun @('--model',$model,'--headless','--mute','--frames','1800','--type','glyph.txt','--png',"glyph-$model.png") '(?m)^DONE'
        $rom = [IO.File]::ReadAllBytes((Join-Path (Split-Path $exe) "bundled/7032/$model/kanji.rom"))
        Add-Type -AssemblyName System.Drawing
        $image = [Drawing.Bitmap]::new((Join-Path $work "glyph-$model.png"))
        try {
            foreach ($y in 0..15) {
                foreach ($x in 0..15) {
                    $bits = $rom[2 * (0x7820 + $y) + ($x -shr 3)]
                    $rgb = if ($bits -band (128 -shr ($x % 8))) { 0xffffff } else { 0 }
                    if (($image.GetPixel(100+$x,150+$y).ToArgb() -band 0xffffff) -ne $rgb) {
                        throw "Kanji pixel mismatch for $model at $x,$y"
                    }
                }
            }
        } finally { $image.Dispose() }
    }
    $av = @('--model','fm77av20ex','--headless','--mute','--frames','350')
    Test-PlayerRun ($av + @('--script',"$root/disks/scripts/ready.boot")) '(?s)@7032.*Ready.*80235 .*Frames: 350'
    Test-PlayerRun ($av + @('--roms','absent')) 'FM7 error:' -ExpectError
    Test-PlayerRun ($av + @('--roms',(Join-Path (Split-Path $exe) 'bundled/7032/fm7'))) 'FM7 error:' -ExpectError
    if ($OriginalAvRomDirectory) {
        Test-PlayerRun ($av + @('--roms',$OriginalAvRomDirectory,'--script',"$root/disks/scripts/ready.boot")) '(?s)F-BASIC Version 3.0.*Ready.*80235 '
    }
    if ($OriginalRomDirectory) {
        Test-PlayerRun ($headless + @('--roms',$OriginalRomDirectory)) '(?s)F-BASIC Version 3.0.*Ready'
    }
    Test-PlayerRun ($headless + @('--roms','absent')) 'FM7 error:' -ExpectError
    New-Item -ItemType Directory -Path 'broken set' | Out-Null
    Set-Content -LiteralPath 'broken set/fbasic30.rom' -Value 'invalid' -Encoding ascii
    Test-PlayerRun ($headless + @('--roms','broken set')) 'FM7 error: -4801' -ExpectError
    Write-Output "Bundled boot and glyph checks passed. Personal sets tested for FM-7 = $([bool]$OriginalRomDirectory), AV20EX = $([bool]$OriginalAvRomDirectory)"
} finally { Pop-Location }
