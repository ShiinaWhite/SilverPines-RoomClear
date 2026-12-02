param([string]$GameDir=$env:SILVER_PINES_GAME_DIR)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
& (Join-Path $PSScriptRoot 'build.ps1') -GameDir $GameDir
& python -B (Join-Path $root 'tools/package_public.py')
if($LASTEXITCODE -ne 0) { throw 'Local packaging failed' }
