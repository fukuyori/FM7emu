#Requires -Version 7.0
# Unsigned, isolated packaging check. Requires Inno Setup and innoextract.
[CmdletBinding()]
param([string]$AltRomRoot)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$work = Join-Path $root ('build/package-check-' + [guid]::NewGuid().ToString('N'))
$payload = Join-Path $work 'release'
$setup = Join-Path $work 'setup'
$unpacked = Join-Path $work 'unpacked'
$extractor = (Get-Command innoextract -CommandType Application).Source
. "$PSScriptRoot/7032-layout.ps1"
& "$PSScriptRoot/release-build.ps1" -Version 0.0.0 -OutputDirectory $payload -AltRomRoot $AltRomRoot
$options = @{ Version='0.0.0'; PayloadDirectory=$payload; OutputDirectory=$setup }
& "$PSScriptRoot/build-installer.ps1" @options | Out-Null
& $extractor -s -d $unpacked "$setup/FM7emu-0.0.0-win-x64-setup.exe"
if ($LASTEXITCODE) { throw 'Installer extraction failed.' }
$app = Join-Path $unpacked 'app'
$files = @(Get-ChildItem -LiteralPath $payload -File -Recurse -Force)
if ($files.Count -ne 31 -or @(Get-ChildItem -LiteralPath $app -File -Recurse -Force).Count -ne $files.Count) {
    throw 'Unexpected file count in release or installer.'
}
foreach ($file in $files) {
    $relative = [IO.Path]::GetRelativePath($payload, $file.FullName)
    Assert-7032File (Join-Path $app $relative) (Get-FileHash -LiteralPath $file.FullName).Hash
}
foreach ($item in Get-7032Layout) {
    Assert-7032File (Join-Path $app $item.Path) $item.SHA256
}

# Mutate only a disposable copy. Recalculate manifest hashes to test the independent pins.
$scratch = Join-Path $work 'negative'
Copy-Item -LiteralPath $payload -Destination $scratch -Recurse
function Assert-PackageRejected([string]$Reason) {
    try {
        & "$PSScriptRoot/build-installer.ps1" -Version 0.0.0 -PayloadDirectory $scratch -OutputDirectory "$work/rejected" | Out-Null
    } catch {
        if ($_.Exception.Message -notlike "$Reason*") { throw }
        return
    }
    throw "Package accepted despite expected rejection: $Reason"
}
$manifest = Join-Path $scratch 'build-manifest.json'
foreach ($path in 'licenses/7032AltROMs/LICENSE-FONT.md','bundled/7032/fm7/fbasic30.rom') {
    $testFile = Join-Path $scratch $path
    Move-Item -LiteralPath $testFile -Destination "$work/held"
    Assert-PackageRejected 'Unexpected or missing file'
    Set-Content -LiteralPath $testFile -Value 'invalid'
    $data = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
    ($data.files | Where-Object path -eq $path).sha256 = (Get-FileHash -LiteralPath $testFile).Hash
    $data | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $manifest
    Assert-PackageRejected '7032 SHA256 mismatch'
    Copy-Item -LiteralPath "$payload/build-manifest.json" -Destination $manifest -Force
    Move-Item -LiteralPath "$work/held" -Destination $testFile -Force
}
Set-Content -LiteralPath "$scratch/bundled/7032/fm7/extra.rom" -Value 'unlisted'
Assert-PackageRejected 'Unexpected or missing file'
Write-Output "Installer matches all 31 files. Five negative checks passed. Evidence: $work"
