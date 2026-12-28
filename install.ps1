# Installs or updates the ArctisOledDashboard.exe you built, same as double-clicking it but without questions
# To uninstall: click the tray icon > All settings > General
$ErrorActionPreference = 'Stop'
$p = Start-Process (Join-Path $PSScriptRoot 'ArctisOledDashboard.exe') '--kur --sessiz' -PassThru
$null = $p.Handle
if (-not $p.WaitForExit(60000)) { throw 'Installation did not finish' }
if ($p.ExitCode -ne 0) { throw "Installation failed, code $($p.ExitCode)" }
Start-Sleep 4
"Installed: $env:USERPROFILE\ArctisOledDashboard"
"Running: $(@(Get-Process ArctisOledDashboard -ErrorAction SilentlyContinue).Count)"
