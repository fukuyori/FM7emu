<#
.SYNOPSIS
Builds one Windows SAVESYS executable using installed PATH Sigma. Requires PowerShell 7.
.PARAMETER Version
Required explicit numeric product version (X.Y.Z or X.Y.Z.W). No repository version is changed.
.PARAMETER Sign
Signs FM7emu.exe with CODESIGN_CERT. Otherwise builds an unsigned test artifact.
.PARAMETER OutputDirectory
New output directory only. Existing artifacts are never replaced or deleted.
.PARAMETER AltRomRoot
7032AltROMs checkout containing roms/ and license texts. Defaults to ../../asm/7032AltROMs from the repository root.
.EXAMPLE
./scripts/release-build.ps1 -Version X.Y.Z -Sign
#>
#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')][string]$Version,
      [switch]$Sign, [string]$OutputDirectory, [string]$TimestampServer, [string]$AltRomRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (-not $IsWindows) { throw 'This script builds the Windows x64 product only.' }
$root = Split-Path -Parent $PSScriptRoot
. "$PSScriptRoot/7032-layout.ps1"
if (-not $AltRomRoot) { $AltRomRoot = Join-Path $root '../../asm/7032AltROMs' }
if (-not (Test-Path -LiteralPath $AltRomRoot -PathType Container)) {
    throw 'Provide the 7032AltROMs checkout with -AltRomRoot.'
}
$AltRomRoot = (Resolve-Path -LiteralPath $AltRomRoot).Path
$bundle = @(Get-7032Layout)
foreach ($item in $bundle) {
    Assert-7032File (Join-Path $AltRomRoot $item.Source) $item.SHA256
    if ($item.Path.StartsWith('licenses/')) {
        Assert-7032File (Join-Path $root $item.Path) $item.SHA256
    }
}
if (-not (Test-Path -LiteralPath (Join-Path $root 'LICENSE') -PathType Leaf)) {
    throw 'FM7emu LICENSE must exist before building the distribution.'
}
$sigma = (Get-Command sigma -CommandType Application -ErrorAction Stop).Source
$sigmaRoot = Split-Path -Parent $sigma
$binary = [IO.BinaryReader]::new([IO.File]::OpenRead($sigma))
try {
    $binary.BaseStream.Position = 0x3c
    $binary.BaseStream.Position = $binary.ReadInt32()
    if ($binary.ReadUInt32() -ne 0x4550 -or $binary.ReadUInt16() -ne 0x8664) {
        throw 'PATH Sigma must be a Windows x64 PE executable.'
    }
} finally { $binary.Dispose() }
if (-not (Test-Path -LiteralPath (Join-Path $root 'src/product-entry.fs') -PathType Leaf)) {
    throw 'src/product-entry.fs must exist and register the completed APP-ENTRY!.'
}
if ($Sign -and -not $env:CODESIGN_CERT) { throw 'Set CODESIGN_CERT before using -Sign.' }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $root "build/release/FM7emu-$Version-win-x64" }
$target = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $target) { throw "Output directory already exists: $target" }
foreach ($name in @('SDL3.dll', 'LICENSE', 'SDL3-LICENSE.txt', 'THIRD_PARTY_NOTICES.md')) {
    if (-not (Test-Path -LiteralPath (Join-Path $sigmaRoot $name) -PathType Leaf)) { throw "Installed Sigma resource missing: $name" }
}
New-Item -ItemType Directory -Path $target -Force | Out-Null
$work = Join-Path $root ('build/release-work/' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path (Join-Path $work 'src') -Force | Out-Null
try {
    # Compile only source in a fresh process. No ROM/game/image is loaded.
    Get-ChildItem -LiteralPath (Join-Path $root 'src') -File -Recurse |
        Where-Object Extension -In @('.fs', '.tcl') | ForEach-Object {
            $relative = [IO.Path]::GetRelativePath((Join-Path $root 'src'), $_.FullName)
            $destination = Join-Path (Join-Path $work 'src') $relative
            New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
            Copy-Item -LiteralPath $_.FullName -Destination $destination
        }
    @('INCLUDE src/product-entry.fs', ': BUILD-ENTRY-CHECK APP-ENTRY@ 0= ABORT" product entry is not registered" DROP ; BUILD-ENTRY-CHECK',
      'SAVESYS FM7emu.exe', 'BYE') | Set-Content -LiteralPath (Join-Path $work 'save-product.fs') -Encoding utf8
    Push-Location $work
    try {
        & $sigma 'save-product.fs' 2>&1 | Tee-Object -FilePath (Join-Path $work 'compiler.log') | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Sigma SAVESYS failed (exit $LASTEXITCODE)." }
    } finally { Pop-Location }
    $built = Join-Path $work 'FM7emu.exe'
    if (-not (Test-Path -LiteralPath $built -PathType Leaf)) { throw 'SAVESYS did not create FM7emu.exe.' }
    if (-not ('FM7ProductVersion' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'SetProductVersion.cs') }
    $productExecutable = Join-Path $target 'FM7emu.exe'
    [FM7ProductVersion]::CopyWithVersion($built, $productExecutable, $Version)
    $versionInfo = (Get-Item -LiteralPath $productExecutable).VersionInfo
    if ($versionInfo.FileVersion -ne $Version -or $versionInfo.ProductVersion -ne $Version) {
        throw 'SAVESYS FileVersion/ProductVersion do not match the requested product version.'
    }
    Copy-Item -LiteralPath (Join-Path $sigmaRoot 'SDL3.dll') -Destination $target
    New-Item -ItemType Directory -Path (Join-Path $target 'src') | Out-Null
    foreach ($name in @('disk-settings.tcl', 'gamepad-settings.tcl')) {
        Copy-Item -LiteralPath (Join-Path $work "src/$name") -Destination (Join-Path $target 'src')
    }
    New-Item -ItemType Directory -Path (Join-Path $target 'licenses/Sigma') -Force | Out-Null
    foreach ($name in @('LICENSE', 'SDL3-LICENSE.txt', 'THIRD_PARTY_NOTICES.md')) {
        Copy-Item -LiteralPath (Join-Path $sigmaRoot $name) -Destination (Join-Path $target 'licenses/Sigma')
    }
    foreach ($name in @('cmarrin-6809-MIT.txt', 'PC8801emu-MIT.txt', 'ymfm-BSD-3-Clause.txt')) {
        Copy-Item -LiteralPath (Join-Path $root "licenses/$name") -Destination (Join-Path $target 'licenses')
    }
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $target
    Copy-Item -LiteralPath (Join-Path $root 'installer/INSTALL-NOTES.txt') -Destination $target
    foreach ($item in $bundle) {
        $destination = Join-Path $target $item.Path
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $AltRomRoot $item.Source) -Destination $destination
        Assert-7032File $destination $item.SHA256
    }
    if ($Sign) { & (Join-Path $PSScriptRoot 'sign-artifact.ps1') -FilePath $productExecutable -TimestampServer $TimestampServer }
    # Validate the final bytes, including any Authenticode certificate appended
    # during signing: the saved-image locator must still reach APP-ENTRY.
    Push-Location $target
    try {
        $helpText = & $productExecutable --help 2>&1 | Out-String
        if ($LASTEXITCODE -ne 0 -or $helpText -notmatch '--fm-engine') { throw 'Final SAVESYS --help validation failed after the optional signing step.' }
    } finally { Pop-Location }
    $manifest = [ordered]@{ version = $Version; sigma_version = (& $sigma '--version' | Out-String).Trim();
        sigma_sha256 = (Get-FileHash -LiteralPath $sigma -Algorithm SHA256).Hash.ToLowerInvariant();
        signed = [bool]$Sign; files = @() }
    $manifest.files = @(Get-ChildItem -LiteralPath $target -File -Recurse | ForEach-Object {
            [ordered]@{ path = [IO.Path]::GetRelativePath($target, $_.FullName).Replace('\','/');
                sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
        })
    $manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $target 'build-manifest.json') -Encoding utf8
    Write-Output $target
} catch { throw "Release build failed; partial output: '$target'; compiler evidence: '$work'. $($_.Exception.Message)" }
