# Deploy PostSteel: dotnet build Release + copy full mod folder into Vintage Story Mods.
# Destination:
#   $env:VS_MODS_TEST\poststeel if VS_MODS_TEST is set
#   else %AppData%\Roaming\VintagestoryData\Mods\poststeel
#
# Usage (from repository root):
#   .\vs-mod-post-steel\scripts\deploy-poststeel.ps1

$ErrorActionPreference = "Stop"

$modRoot = Split-Path $PSScriptRoot -Parent
$csproj = Join-Path $modRoot "PostSteel.csproj"
$buildOut = Join-Path $modRoot "bin\Release\Mods\poststeel"

if (-not (Test-Path $csproj)) {
    Write-Error "Project not found: $csproj"
}

$dstRoot = if ($env:VS_MODS_TEST -and $env:VS_MODS_TEST.Trim().Length -gt 0) {
    Join-Path $env:VS_MODS_TEST.TrimEnd('\', '/') "poststeel"
} else {
    Join-Path $env:APPDATA "VintagestoryData\Mods\poststeel"
}

Write-Host "Building Release..."
dotnet build $csproj -c Release
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not (Test-Path $buildOut)) {
    Write-Error "Build output missing: $buildOut"
}

Write-Host "Deploying to: $dstRoot"
New-Item -ItemType Directory -Path $dstRoot -Force | Out-Null
Remove-Item -Path (Join-Path $dstRoot "*") -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item -Path (Join-Path $buildOut "*") -Destination $dstRoot -Recurse -Force

$modinfo = Join-Path $dstRoot "modinfo.json"
if (Test-Path $modinfo) {
    $v = (Get-Content $modinfo -Raw | ConvertFrom-Json).version
    Write-Host "Done. modinfo version: $v"
} else {
    Write-Host "Done."
}
