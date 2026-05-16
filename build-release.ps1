# One-click Release build + deploy for PostSteel.
# Runs the canonical deploy script from scripts/deploy-poststeel.ps1.
#
# Usage (from project root):
#   .\build-release.ps1

$ErrorActionPreference = "Stop"

$scriptPath = Join-Path $PSScriptRoot "scripts\deploy-poststeel.ps1"
if (-not (Test-Path $scriptPath)) {
    Write-Error "Deploy script not found: $scriptPath"
}

& $scriptPath
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
