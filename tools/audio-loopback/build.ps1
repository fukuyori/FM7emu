[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$settings = @{
    DOTNET_CLI_HOME = (Join-Path $repoRoot 'build/dotnet-home')
    DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
    DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    DOTNET_NOLOGO = '1'
}
$saved = @{}
try {
    foreach ($key in $settings.Keys) {
        $saved[$key] = [Environment]::GetEnvironmentVariable($key, 'Process')
        [Environment]::SetEnvironmentVariable($key, $settings[$key], 'Process')
    }
    dotnet build (Join-Path $PSScriptRoot 'LoopbackCapture.csproj') -c Release -o (Join-Path $repoRoot 'build/audio-loopback/bin') --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Loopback diagnostic build failed.' }
} finally {
    foreach ($key in $saved.Keys) {
        [Environment]::SetEnvironmentVariable($key, $saved[$key], 'Process')
    }
}
