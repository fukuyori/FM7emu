<#
.SYNOPSIS
Creates an Inno Setup installer from a release-build.ps1 payload. Requires PowerShell 7.
.PARAMETER Version
Required explicit product version, which must match the payload manifest.
.PARAMETER Sign
Signs the application, installer, uninstaller and Inno temporary self-copies.
Uses CODESIGN_CERT; an optional TimestampServer uses RFC3161/SHA256.
.EXAMPLE
./scripts/build-installer.ps1 -Version X.Y.Z -Sign
#>
#Requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+(\.\d+)?$')][string]$Version,
      [switch]$Sign, [string]$PayloadDirectory, [string]$OutputDirectory,
      [string]$TimestampServer, [string]$Iscc)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
if ($Sign -and -not $env:CODESIGN_CERT) { throw 'Set CODESIGN_CERT before using -Sign.' }
if (-not $PayloadDirectory) { $PayloadDirectory = Join-Path $root "build/release/FM7emu-$Version-win-x64" }
$payload = (Resolve-Path -LiteralPath $PayloadDirectory).Path
$manifestPath = Join-Path $payload 'build-manifest.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if ($manifest.version -ne $Version) { throw 'Version differs from the release payload manifest.' }
$expected = @('FM7emu.exe', 'SDL3.dll', 'LICENSE', 'INSTALL-NOTES.txt', 'src/disk-settings.tcl', 'src/gamepad-settings.tcl',
    'licenses/cmarrin-6809-MIT.txt', 'licenses/PC8801emu-MIT.txt', 'licenses/ymfm-BSD-3-Clause.txt',
    'licenses/Sigma/LICENSE', 'licenses/Sigma/SDL3-LICENSE.txt', 'licenses/Sigma/THIRD_PARTY_NOTICES.md')
. "$PSScriptRoot/7032-layout.ps1"
$bundle = @(Get-7032Layout)
$expected += $bundle.Path
$diskFiles = @(Get-ChildItem -LiteralPath $payload -File -Recurse -Force | ForEach-Object {
    [IO.Path]::GetRelativePath($payload, $_.FullName).Replace('\','/')
})
if (Compare-Object ($expected + 'build-manifest.json') $diskFiles) {
    throw 'Unexpected or missing file in the release directory.'
}
foreach ($item in $bundle) {
    Assert-7032File (Join-Path $payload $item.Path) $item.SHA256
}
$actual = @($manifest.files | ForEach-Object { $_.path.Replace('\', '/') })
if ($actual.Count -ne $expected.Count -or @(Compare-Object ($actual | Sort-Object) ($expected | Sort-Object)).Count) {
    throw 'Payload manifest must contain exactly the explicit distribution file allowlist.'
}
foreach ($file in $manifest.files) {
    $path = [IO.Path]::GetFullPath((Join-Path $payload $file.path))
    $relative = [IO.Path]::GetRelativePath($payload, $path)
    if ([IO.Path]::IsPathRooted($relative) -or $relative -eq '..' -or
        $relative.StartsWith('..' + [IO.Path]::DirectorySeparatorChar, [StringComparison]::Ordinal)) {
        throw 'Manifest contains a path outside its payload.'
    }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant() -ne $file.sha256) {
        throw "Payload changed since the release build: $($file.path)"
    }
}
$versionInfo = (Get-Item -LiteralPath (Join-Path $payload 'FM7emu.exe')).VersionInfo
if ($versionInfo.FileVersion -ne $Version -or $versionInfo.ProductVersion -ne $Version) {
    throw 'Application PE version does not match the installer version.'
}
if (-not $Iscc) {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { $Iscc = $command.Source }
    else { $Iscc = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6/ISCC.exe' }
}
if (-not (Test-Path -LiteralPath $Iscc -PathType Leaf)) { throw 'Inno Setup ISCC.exe was not found.' }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $root "build/installers/FM7emu-$Version" }
$out = [IO.Path]::GetFullPath($OutputDirectory)
if (Test-Path -LiteralPath $out) { throw "Installer output already exists: $out" }
New-Item -ItemType Directory -Path $out -Force | Out-Null
$arguments = @("/DAppVersion=$Version", "/DPayloadDir=$payload", "/O$out")
$oldTimestamp = $env:FM7EMU_TIMESTAMP_SERVER
try {
    if ($Sign) {
        # Sign only a fresh installer-stage copy; retain release-build hash evidence.
        $stage = Join-Path $out 'payload'
        New-Item -ItemType Directory -Path $stage | Out-Null
        foreach ($file in $manifest.files) {
            $destination = Join-Path $stage $file.path
            New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
            Copy-Item -LiteralPath (Join-Path $payload $file.path) -Destination $destination
        }
        Copy-Item -LiteralPath $manifestPath -Destination $stage
        & (Join-Path $PSScriptRoot 'sign-artifact.ps1') -FilePath (Join-Path $stage 'FM7emu.exe') -TimestampServer $TimestampServer
        # Signature verification alone does not prove the SAVESYS entry survived.
        # Check the signed stage before hashing it or invoking Inno Setup.
        Push-Location $stage
        try {
            $helpText = & (Join-Path $stage 'FM7emu.exe') --help 2>&1 | Out-String
            if ($LASTEXITCODE -ne 0 -or $helpText -notmatch '--fm-engine') {
                throw 'Signed installer-stage SAVESYS --help validation failed.'
            }
        } finally { Pop-Location }
        $manifest.signed = $true
        foreach ($file in $manifest.files) {
            $file.sha256 = (Get-FileHash -LiteralPath (Join-Path $stage $file.path) -Algorithm SHA256).Hash.ToLowerInvariant()
        }
        $manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $stage 'build-manifest.json') -Encoding utf8
        $arguments = @("/DAppVersion=$Version", "/DPayloadDir=$stage", "/O$out", '/DSignedBuild=1')
        $env:FM7EMU_TIMESTAMP_SERVER = $TimestampServer
        $shell = (Get-Process -Id $PID).Path.Replace('$', '$$')
        $signScript = (Join-Path $PSScriptRoot 'sign-artifact.ps1').Replace('$', '$$')
        # Inno documented substitutions: $q is a quote, $f is the quoted target.
        $signCommand = '$q' + $shell + '$q -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $q' + $signScript + '$q -FilePath $f'
        $arguments += '/Sfm7sign=' + $signCommand
    }
    $arguments += Join-Path $root 'installer/FM7emu.iss'
    & $Iscc @arguments
    if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed (exit $LASTEXITCODE)." }
    $setup = Join-Path $out "FM7emu-$Version-win-x64-setup.exe"
    if (-not (Test-Path -LiteralPath $setup -PathType Leaf)) { throw 'Installer output was not created.' }
    $setupVersion = (Get-Item -LiteralPath $setup).VersionInfo
    if ($setupVersion.FileVersion.Trim() -ne $Version -or $setupVersion.ProductVersion.Trim() -ne $Version) {
        throw 'Installer FileVersion/ProductVersion do not match the product version.'
    }
    Write-Output $setup
} finally { $env:FM7EMU_TIMESTAMP_SERVER = $oldTimestamp }
