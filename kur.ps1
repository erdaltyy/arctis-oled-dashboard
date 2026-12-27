# Derlenen DockEkran.exe'yi kullanıcı klasörüne kurar ya da oradaki sürümü günceller. Aynı işi exe'ye çift tıklamak da yapar.
# Kaldırmak için: tepsi simgesi > Kaldır
$ErrorActionPreference = 'Stop'
$p = Start-Process (Join-Path $PSScriptRoot 'DockEkran.exe') '--kur --sessiz' -PassThru
$null = $p.Handle
if (-not $p.WaitForExit(60000)) { throw 'Kurulum bitmedi' }
if ($p.ExitCode -ne 0) { throw "Kurulamadi, kod $($p.ExitCode)" }
Start-Sleep 4
"KURULDU: $env:USERPROFILE\DockEkrani"
"CALISAN: $(@(Get-Process DockEkran -ErrorAction SilentlyContinue).Count)"
