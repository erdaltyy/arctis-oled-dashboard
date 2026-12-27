# Uygulamayı kullanıcı klasörüne kurar ve Windows'la birlikte başlatır.
# Kaldırmak için: tepsi simgesi > Çıkış, sonra Görev Zamanlayıcı'daki "Dock Ekrani" görevini ve DockEkrani klasörünü sil.
$ErrorActionPreference = 'Stop'
$hedef = Join-Path $env:USERPROFILE 'DockEkrani'
$exe = Join-Path $hedef 'DockEkran.exe'

# Yalnızca bu uygulamanın çalışan kopyalarını kapat (ekran birkaç saniye dock'un kendi paneline döner)
if (Get-Process DockEkran -ErrorAction SilentlyContinue) {
    if (Test-Path $exe) { Start-Process $exe '--kapat'; Start-Sleep 5 }
    Get-Process DockEkran -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep 1
}

New-Item -ItemType Directory -Force $hedef | Out-Null
foreach ($d in 'DockEkran.exe', 'DockEkran.cs', 'derle.ps1', 'kur.ps1') {
    Copy-Item (Join-Path $PSScriptRoot $d) $hedef -Force
}
# Kullanıcının değiştirdiği ayarların üstüne yazma
if (-not (Test-Path (Join-Path $hedef 'ayarlar.ini'))) { Copy-Item (Join-Path $PSScriptRoot 'ayarlar.ini') $hedef }

# Oturum açılınca hemen başlasın. Başlangıç klasörü değil görev: Windows oradaki programları tek tek, dakikalarca bekleterek açıyor.
$ben = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$gorev = 'Dock Ekrani'
$lnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'Dock Ekrani.lnk'
try {
    $ayar = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew -Priority 5
    Register-ScheduledTask -TaskName $gorev -Force -ErrorAction Stop -Settings $ayar `
        -Action (New-ScheduledTaskAction -Execute $exe -WorkingDirectory $hedef) `
        -Trigger (New-ScheduledTaskTrigger -AtLogOn -User $ben) `
        -Principal (New-ScheduledTaskPrincipal -UserId $ben -LogonType Interactive -RunLevel Limited) | Out-Null
    if (Test-Path $lnk) { Remove-Item $lnk }
    'BASLANGIC: gorev'
} catch {
    "GOREV KURULAMADI: $($_.Exception.Message)"
    $k = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
    $k.TargetPath = $exe; $k.WorkingDirectory = $hedef; $k.Description = 'Arctis Nova Pro dock ekrani'; $k.Save()
    'BASLANGIC: kisayol'
}

Start-Process $exe -WorkingDirectory $hedef
Start-Sleep 4
"KURULDU: $exe"
"CALISAN: $((Get-Process DockEkran -ErrorAction SilentlyContinue).Path)"
