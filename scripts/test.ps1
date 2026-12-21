[CmdletBinding()]
param([string]$Sigma = 'sigma')
# Runs every test in tests/ (except the harness). FM7emu (MIT), from scripts/test.ps1 of C64emu.
# Tests that need ROMs or disk images skip those parts when the files are not in roms/ or disks/.
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$sigmaExecutable = (Get-Command $Sigma -ErrorAction Stop).Source
Push-Location $projectRoot
try {
    $failed = @()
    # These supplementary tests assert internally and use a terminal success marker.
    $successMarkers = @{
        'audio-task-prototype.fs' = 'AUDIO-TASK-PROTOTYPE-OK'
        'proc-audio-reference.fs' = 'PROC-AUDIO-REFERENCE-OK'
        'proc-audio.fs' = 'PROC-AUDIO-OK'
        'proc-binary.fs' = 'PROC-BINARY-OK'
    }
    foreach ($test in Get-ChildItem -LiteralPath 'tests' -Filter '*.fs' | Where-Object Name -ne 'check.fs' | Sort-Object Name) {
        $output = & $sigmaExecutable "tests/$($test.Name)" 2>&1 | Out-String
        $summary = ($output -split "`n" | Where-Object { $_ -match '^passed ' } | Select-Object -Last 1)
        if (-not $summary -and $successMarkers.ContainsKey($test.Name)) {
            $marker = $successMarkers[$test.Name]
            $summary = ($output -split "`n" | Where-Object { $_.Trim() -eq $marker } | Select-Object -Last 1)
        }
        if ($LASTEXITCODE -ne 0 -or -not $summary) {
            $failed += $test.Name
            Write-Output "FAIL $($test.Name)"
            Write-Output $output
        } else {
            Write-Output ("ok   {0,-12} {1}" -f $test.Name, $summary.Trim())
        }
    }
    if ($failed.Count) { throw "Failed: $($failed -join ', ')" }
} finally { Pop-Location }
