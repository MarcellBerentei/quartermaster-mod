# Builds Quartermaster and copies it into Kenshi's mods folder.
param([string]$KenshiPath = $(if ($env:KENSHI_PATH) { $env:KENSHI_PATH } else { "C:\Program Files (x86)\Steam\steamapps\common\Kenshi" }))

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

dotnet build src -c Release
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed" -ForegroundColor Red; exit $LASTEXITCODE }

$target = Join-Path $KenshiPath "mods\Quartermaster"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "src\bin\Release\net11.0\Quartermaster.dll", "mod\meitou.json", "mod\quartermaster.json" $target -Force
Copy-Item -LiteralPath "mod\Quartermaster.mod" -Destination $target -Force
Write-Host "Installed to $target. Enable Quartermaster in the launcher, then start with Main menu." -ForegroundColor Green
