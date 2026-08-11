# Publishes a standalone, single-file screensaver (nfgss.scr) into .\dist.
# A .scr is just an .exe; Windows launches it with /s, /p <hwnd>, or /c.
param(
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$dist = Join-Path $root "dist"

Write-Host "Publishing self-contained single-file build ($Runtime)..." -ForegroundColor Cyan

dotnet publish (Join-Path $root "nfgss.csproj") `
    -c Release `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true

if ($LASTEXITCODE -ne 0) { throw "publish failed" }

$publishDir = Join-Path $root "bin\Release\net10.0-windows\$Runtime\publish"
$exe = Join-Path $publishDir "nfgss.exe"
if (-not (Test-Path $exe)) { throw "expected output not found: $exe" }

New-Item -ItemType Directory -Force -Path $dist | Out-Null
$scr = Join-Path $dist "nfgss.scr"
Copy-Item $exe $scr -Force

Write-Host ""
Write-Host "Done: $scr" -ForegroundColor Green
Write-Host ""
Write-Host "Install options:" -ForegroundColor Yellow
Write-Host "  * Right-click nfgss.scr -> インストール (opens the screensaver dialog with it selected)"
Write-Host "  * Or run .\install.ps1 to copy it into System32 so it shows in the dropdown (needs admin)"
Write-Host "  * Configure folders: right-click -> 構成, or run 'nfgss.scr /c'"
