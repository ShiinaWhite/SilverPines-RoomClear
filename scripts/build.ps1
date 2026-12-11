param([string]$GameDir = $env:SILVER_PINES_GAME_DIR)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_UI_LANGUAGE = 'en-US'
$env:PYTHONIOENCODING = 'utf-8'
Set-StrictMode -Version Latest
if (-not $GameDir -or -not (Test-Path -LiteralPath (Join-Path $GameDir 'BepInEx/interop'))) {
    throw 'Specify -GameDir or SILVER_PINES_GAME_DIR pointing to a local game with BepInEx IL2CPP core and generated interop.'
}
$projectRoot = Split-Path $PSScriptRoot -Parent
$env:SILVER_PINES_GAME_DIR = $GameDir
Push-Location -LiteralPath $projectRoot
try {
    & python -B -m unittest discover -s tests -p 'test_*.py' -v
    if ($LASTEXITCODE -ne 0) { throw 'Python tests failed' }
    & python -B tools/static_checks.py
    if ($LASTEXITCODE -ne 0) { throw 'Catalog static audit failed' }
    foreach ($project in @('RoomClear.Tests', 'RoomClear.RuntimeTests', 'RoomClear.RenderTests')) {
        & dotnet run --project "tests/$project" -c Release -- $projectRoot
        if ($LASTEXITCODE -ne 0) { throw "Tests failed: $project" }
    }
    & dotnet build src/SilverPines.RoomClear/SilverPines.RoomClear.csproj -c Release --nologo "-p:GameDir=$GameDir" "-p:PathMap=$projectRoot=/_/" -p:RestoreIgnoreFailedSources=true
    if ($LASTEXITCODE -ne 0) { throw 'Plugin compilation failed' }
    & python -B tools/audit_binary.py --game $GameDir
    if ($LASTEXITCODE -ne 0) { throw 'Hook signatures / embedded data audit failed' }
    Copy-Item -LiteralPath src/SilverPines.RoomClear/bin/Release/net6.0/SilverPines.RoomClear.dll -Destination artifacts/SilverPines.RoomClear.dll -Force
} finally { Pop-Location }
