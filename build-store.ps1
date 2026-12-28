# Builds the Microsoft Store package. Needs the Windows SDK (makeappx). The Store signs the package itself.
# Name, Publisher and PublisherName must match the values Partner Center shows for the app.
param($Name = 'Kodpen.DockOLEDDashboard', $Publisher = 'CN=2CC6424A-70C8-4150-9C90-4BDE5DB583AF', $PublisherName = 'Kodpen', $DisplayName = 'Dock OLED Dashboard')
$ErrorActionPreference = 'Stop'
$out = "$PSScriptRoot\store\out"; $pkg = "$out\package"
New-Item -ItemType Directory -Force "$pkg\Assets" | Out-Null
& "$PSScriptRoot\build.ps1" -Store
Move-Item -Force "$PSScriptRoot\ArctisOledDashboard-Store.exe" "$pkg\ArctisOledDashboard.exe"

Add-Type -AssemblyName System.Drawing
$b = [IO.File]::ReadAllBytes("$PSScriptRoot\icon.ico"); $i = 6 + 16 * ([BitConverter]::ToUInt16($b, 4) - 1)   # the last image is the largest
$m = [IO.MemoryStream]::new($b, [BitConverter]::ToInt32($b, $i + 12), [BitConverter]::ToInt32($b, $i + 8)); $img = [Drawing.Image]::FromStream($m)
foreach ($x in @('StoreLogo', 50), @('Square44x44Logo', 44), @('Square150x150Logo', 150)) {
  $t = [Drawing.Bitmap]::new($x[1], $x[1]); $g = [Drawing.Graphics]::FromImage($t); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
  $g.DrawImage($img, 0, 0, $x[1], $x[1]); $g.Dispose(); $o = [IO.MemoryStream]::new(); $t.Save($o, [Drawing.Imaging.ImageFormat]::Png); $t.Dispose()
  [IO.File]::WriteAllBytes("$pkg\Assets\$($x[0]).png", $o.ToArray())   # Save(path) fails when the path is longer than 260 characters
}
$v = [Diagnostics.FileVersionInfo]::GetVersionInfo("$pkg\ArctisOledDashboard.exe").FileVersion
$xml = [IO.File]::ReadAllText("$PSScriptRoot\store\AppxManifest.xml")
foreach ($x in @('{NAME}', $Name), @('{PUBLISHER}', $Publisher), @('{PUBLISHERNAME}', $PublisherName), @('{DISPLAYNAME}', $DisplayName), @('{VERSION}', $v)) { $xml = $xml.Replace($x[0], [Security.SecurityElement]::Escape($x[1])) }
[IO.File]::WriteAllText("$pkg\AppxManifest.xml", $xml)

$tool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue | Sort-Object FullName | Select-Object -Last 1
if (-not $tool) { throw 'makeappx.exe not found, install the Windows SDK' }
$log = & $tool.FullName pack /o /d $pkg /p "$out\DockOledDashboard.msix"
if ($LASTEXITCODE -ne 0) { $log; throw 'Packaging failed' }
"Built: store\out\DockOledDashboard.msix ($v)"
