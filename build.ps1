# Builds ArctisOledDashboard.exe and the portable version with the C# compiler that ships with Windows
param([switch]$Store)   # -Store: only the program for the Store package, see build-store.ps1
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$md = "$env:WINDIR\System32\WinMetadata"
$all = @('ArctisOledDashboard', '/define:INSTALL'), @('ArctisOledDashboard-Portable', '/define:PORTABLE')
if ($Store) { $all = , @('ArctisOledDashboard-Store', '/define:STORE') }
foreach ($x in $all) {
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ $x[1] `
  "/out:$PSScriptRoot\$($x[0]).exe" `
  "/resource:$PSScriptRoot\ArctisOledDashboard.ini,ArctisOledDashboard.ini" `
  "/resource:$PSScriptRoot\Panel.xaml,Panel.xaml" "/resource:$PSScriptRoot\icon.ico,icon.ico" "/win32icon:$PSScriptRoot\icon.ico" `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "/r:$fw\System.Xaml.dll" "/r:$fw\WPF\PresentationFramework.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\WindowsBase.dll" `
  "/r:$fw\System.Runtime.dll" "/r:$fw\System.Runtime.WindowsRuntime.dll" "/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll" `
  "/r:$md\Windows.Foundation.winmd" "/r:$md\Windows.Media.winmd" "/r:$md\Windows.UI.winmd" "/r:$md\Windows.ApplicationModel.winmd" "/r:$md\Windows.Storage.winmd" `
  "$PSScriptRoot\Dashboard.cs" "$PSScriptRoot\Panel.cs" "$PSScriptRoot\Mirror.cs" "$PSScriptRoot\Screens.cs" "$PSScriptRoot\Calendar.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
"Built: $($x[0]).exe"
}
