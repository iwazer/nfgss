# Copies dist\nfgss.scr into System32 so it appears in the Windows screensaver
# dropdown, and (optionally) selects it as the active screensaver.
# Re-launches itself elevated if not already running as admin.

$ErrorActionPreference = "Stop"

$scr = Join-Path $PSScriptRoot "dist\nfgss.scr"
if (-not (Test-Path $scr)) {
    throw "dist\nfgss.scr not found. Run .\build.ps1 first."
}

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
$isAdmin = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)

if (-not $isAdmin) {
    Write-Host "Elevation required to write to System32 — relaunching as admin..." -ForegroundColor Yellow
    Start-Process pwsh -Verb RunAs -ArgumentList "-NoProfile","-File","`"$PSCommandPath`""
    return
}

$target = Join-Path $env:WINDIR "System32\nfgss.scr"
Copy-Item $scr $target -Force
Write-Host "Installed: $target" -ForegroundColor Green

# Select it as the current screensaver.
$key = "HKCU:\Control Panel\Desktop"
Set-ItemProperty -Path $key -Name "SCRNSAVE.EXE" -Value $target
Set-ItemProperty -Path $key -Name "ScreenSaveActive" -Value "1"
Write-Host "Selected nfgss as the active screensaver." -ForegroundColor Green
Write-Host "Open Settings -> スクリーンセーバー to set the wait time and configure folders (構成)."
