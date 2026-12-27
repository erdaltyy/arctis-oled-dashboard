# Builds ArctisOledDashboard.exe and the portable version with the C# compiler that ships with Windows
$ErrorActionPreference = 'Stop'
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$md = "$env:WINDIR\System32\WinMetadata"
foreach ($x in @('ArctisOledDashboard', '/define:INSTALL'), @('ArctisOledDashboard-Portable', '/define:PORTABLE')) {
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ $x[1] `
  "/out:$PSScriptRoot\$($x[0]).exe" `
  "/resource:$PSScriptRoot\ArctisOledDashboard.ini,ArctisOledDashboard.ini" `
  "/resource:$PSScriptRoot\icon.ico,icon.ico" "/win32icon:$PSScriptRoot\icon.ico" `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  "/r:$fw\System.Runtime.dll" "/r:$fw\System.Runtime.WindowsRuntime.dll" "/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll" `
  "/r:$md\Windows.Foundation.winmd" "/r:$md\Windows.Media.winmd" "/r:$md\Windows.UI.winmd" "/r:$md\Windows.ApplicationModel.winmd" "/r:$md\Windows.Storage.winmd" `
  "$PSScriptRoot\Dashboard.cs" "$PSScriptRoot\SettingsWindow.cs" "$PSScriptRoot\Screens.cs" "$PSScriptRoot\Calendar.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
"Built: $($x[0]).exe"
}
