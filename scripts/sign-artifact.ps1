<#
.SYNOPSIS
Signs and verifies one artifact using CODESIGN_CERT and the installed Windows SDK.
.DESCRIPTION
CODESIGN_CERT accepts a store subject, SHA1 thumbprint, or certificate-file path.
For password-protected PFX files CODESIGN_CERT_PASSWORD is optional. Values are not logged.
#>
[CmdletBinding()]
param([Parameter(Mandatory)][string]$FilePath,
      [string]$TimestampServer = $env:FM7EMU_TIMESTAMP_SERVER,
      [string]$SignTool)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (-not $env:CODESIGN_CERT) { throw 'Set CODESIGN_CERT before signing.' }
$artifact = (Resolve-Path -LiteralPath $FilePath).Path
if (-not $SignTool) {
    $command = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($command) { $SignTool = $command.Source }
    else {
        $sdkRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
        $versions = @(Get-ChildItem -LiteralPath $sdkRoot -Directory -ErrorAction SilentlyContinue |
            Where-Object Name -Match '^\d+\.\d+\.\d+\.\d+$' | Sort-Object { [version]$_.Name } -Descending)
        foreach ($version in $versions) {
            $path = Join-Path $version.FullName 'x64\signtool.exe'
            if (Test-Path -LiteralPath $path -PathType Leaf) { $SignTool = $path; break }
        }
    }
}
if (-not $SignTool) { throw 'Windows SDK signtool.exe was not found.' }
$arguments = @('sign', '/fd', 'SHA256')
$certificate = $env:CODESIGN_CERT
if (Test-Path -LiteralPath $certificate -PathType Leaf) {
    $arguments += @('/f', (Resolve-Path -LiteralPath $certificate).Path)
    if ($env:CODESIGN_CERT_PASSWORD) { $arguments += @('/p', $env:CODESIGN_CERT_PASSWORD) }
} elseif (($certificate -replace '\s', '') -match '^[0-9a-fA-F]{40}$') {
    $arguments += @('/sha1', ($certificate -replace '\s', ''))
} else { $arguments += @('/n', $certificate) }
if ($TimestampServer) {
    if (([uri]$TimestampServer).Scheme -notin @('http', 'https')) { throw 'TimestampServer must be an HTTP(S) URL.' }
    $arguments += @('/tr', $TimestampServer, '/td', 'SHA256')
}
$arguments += $artifact
& $SignTool @arguments
if ($LASTEXITCODE -ne 0) { throw "SignTool failed (exit $LASTEXITCODE)." }
& $SignTool verify /pa $artifact
if ($LASTEXITCODE -ne 0) { throw "Signature verification failed (exit $LASTEXITCODE)." }
