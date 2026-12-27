# DockEkran.cs dosyasini Windows'un kendi derleyicisiyle DockEkran.exe yapar
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$md = "$env:WINDIR\System32\WinMetadata"
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ `
  "/out:$PSScriptRoot\DockEkran.exe" `
  "/resource:$PSScriptRoot\ayarlar.ini,ayarlar.ini" `
  "/resource:$PSScriptRoot\simge.ico,simge.ico" "/win32icon:$PSScriptRoot\simge.ico" `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  "/r:$fw\System.Runtime.dll" "/r:$fw\System.Runtime.WindowsRuntime.dll" "/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll" `
  "/r:$md\Windows.Foundation.winmd" "/r:$md\Windows.Media.winmd" "/r:$md\Windows.UI.winmd" "/r:$md\Windows.ApplicationModel.winmd" "/r:$md\Windows.Storage.winmd" `
  "$PSScriptRoot\DockEkran.cs" "$PSScriptRoot\AyarPenceresi.cs" "$PSScriptRoot\Ekler.cs" "$PSScriptRoot\Takvim.cs"
if ($LASTEXITCODE -ne 0) { throw 'Derleme basarisiz' }
'Derlendi: DockEkran.exe'
