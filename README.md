# Arctis OLED Dashboard

English | [Türkçe](README.tr.md)

A small Windows tray app that turns the OLED screen on the SteelSeries **Arctis Nova Pro Wireless** base station into a useful dashboard. The menu and settings are in English or Turkish, following Windows. The text on the OLED itself, the settings file and the code comments are in Turkish for now.

![The base station cycling through the music, game, weather and screensaver screens](images/dock.png)

*3D render of the base station with real frames from the app. All screens at full size: [onizleme.png](onizleme.png)*

## What it shows

- **Always:** clock, short date, ANC state, headset and spare battery, volume
- **While music plays:** song, artist, progress and an equalizer that follows the sound
- **When no music plays:** CPU, RAM and GPU load
- **In full-screen games:** FPS, CPU and GPU
- **On the left:** notification count and the icon of the latest app (notification text is never read)
- **For one minute every hour:** the weather, if you enter your location

## Burn-in protection

Protection is always on and cannot be turned off:

- After 3 minutes without input, only a slowly drifting clock remains.
- After 30 minutes the screen goes fully black. It goes black at once when the PC is locked.
- The clock and the icons swap sides every half hour.

## Installation

You need Windows 11 and an Arctis Nova Pro Wireless base station connected by USB.

1. Download **[ArctisOledDashboard.exe](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest/download/ArctisOledDashboard.exe)**.
2. Double-click it and choose **Yes**.

It installs to `DockEkrani` in your user folder, starts right away and at every sign-in. You can turn that off in the settings or in Windows under **Settings > Apps > Startup**. No administrator rights are needed. To update, download the new version and do the same; your settings are kept.

**Windows may warn you** about an unknown publisher, because the file is not signed. If you would rather not trust a downloaded file, build it yourself (below).

## Settings

Double-click the tray icon next to the clock, or type Arctis in the Start menu. Windows may hide the icon behind the **^** arrow; drag it out to keep it visible.

![Settings window](images/settings.png)

For the weather, search for your city and pick it from the list.

### FPS in games

FPS is counted from Windows' own event records, so games are not touched. Windows only allows this for accounts in the **Performance Log Users** group. Right-click the tray icon, choose **Show FPS in games (allow)…**, approve the administrator prompt, then sign out and back in.

The permission applies to every program running under your account. Without it, everything except FPS works. To undo it, run this in PowerShell as administrator:

```powershell
Remove-LocalGroupMember -SID S-1-5-32-559 -Member "$env:USERDOMAIN\$env:USERNAME"
```

## Graphics cards

GPU load and FPS come from measurements Windows provides for every vendor, so NVIDIA, AMD, Intel and integrated graphics need no extra software. With more than one card, the busiest one is shown. You can pin one card in the settings.

So far it has only been tested with an Intel Arc A770 and Intel UHD 730. NVIDIA and AMD are expected to work but have not been tested yet. Reports are welcome.

## Keys

| Key | Action |
|---|---|
| Scroll Lock | Shows or hides the weather. While music plays: weather, then CPU, then back to music |
| Scroll Lock twice, quickly | Starts or stops the screensaver |
| Ctrl+Shift+F9 | Switches between music and CPU while music plays |

All of them can be changed in the settings.

## Good to know

- Turning the volume wheel briefly shows the base station's own volume panel.
- The base station's own menu still works: hold the wheel.
- FPS only appears in full-screen or borderless games.
- The app only goes online for the weather ([Open-Meteo](https://open-meteo.com)) and sends nothing but the city name you search for and the approximate location you picked.
- It has been tested on one PC and one base station. Use it at your own risk.

## Something wrong?

[Open an issue](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose) and include what happened, your graphics card, your Windows version and the file `DockEkrani\dock.log` from your user folder. The log has no song titles or notification text, but it does contain the names of games you played and the local temperature, so look through it before sharing.

## Uninstalling

Right-click the tray icon and choose **Uninstall…**, or use **Settings > Apps > Installed apps** in Windows. Your settings stay in the `DockEkrani` folder until you delete it.

## Building it yourself

Nothing has to be installed; the compiler that comes with Windows is used. Choose **Code > Download ZIP**, extract it, open PowerShell in that folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```

Then double-click `DockEkran.exe`, or run `kur.ps1` to install without questions.

---

Not affiliated with SteelSeries. Released under the MIT License.
