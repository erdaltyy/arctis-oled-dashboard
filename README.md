# Arctis OLED Dashboard

English | [Türkçe](README.tr.md)

A small Windows tray app that turns the OLED screen on the SteelSeries **Arctis Nova Pro Wireless** base station into a useful dashboard. The text on the screen, the settings file and the code comments are in Turkish for now.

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

You need Windows 11 and an Arctis Nova Pro Wireless base station connected by USB. Nothing else has to be installed; the app is built with the compiler that comes with Windows.

1. Choose **Code > Download ZIP** on this page and extract it.
2. Optional: enter your location for the weather in `ayarlar.ini` (`hava_enlem` is latitude, `hava_boylam` is longitude).
3. Open PowerShell in that folder and run these one after the other:

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File .\kur.ps1
```

The first command builds the app, the second installs it to `DockEkrani` in your user folder and starts it at every sign-in. You can change the settings later in the `ayarlar.ini` file there.

### Extra permission for FPS

FPS is counted from Windows' own event records, so games are not touched. Your account has to be in the **Performance Log Users** group for this. Run this once in PowerShell as administrator, then sign out and back in:

```powershell
Add-LocalGroupMember -SID S-1-5-32-559 -Member "$env:USERDOMAIN\$env:USERNAME"
```

The permission applies to every program running under your account. To undo it, use `Remove` instead of `Add`. Without it, everything except FPS works.

## Graphics cards

GPU load and FPS come from measurements Windows provides for every vendor, so NVIDIA, AMD, Intel and integrated graphics need no extra software. With more than one card, the busiest one is shown. To pin one card, put part of its name in `ayarlar.ini`: `ekran_karti = RTX`

So far it has only been tested with an Intel Arc A770 and Intel UHD 730. NVIDIA and AMD are expected to work but have not been tested yet. Reports are welcome.

## Keys

| Key | Action |
|---|---|
| Scroll Lock | Shows or hides the weather. While music plays: weather, then CPU, then back to music |
| Scroll Lock twice, quickly | Starts or stops the screensaver |
| Ctrl+Shift+F9 | Switches between music and CPU while music plays |

All of them can be changed in `ayarlar.ini`.

## Good to know

- Turning the volume wheel briefly shows the base station's own volume panel.
- The base station's own menu still works: hold the wheel.
- FPS only appears in full-screen or borderless games.
- The app only goes online for the weather ([Open-Meteo](https://open-meteo.com)) and sends nothing but the location you entered.
- It has been tested on one PC and one base station. Use it at your own risk.

## Something wrong?

[Open an issue](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose) and include what happened, your graphics card, your Windows version and the file `DockEkrani\dock.log` from your user folder. The log has no song titles or notification text, but it does contain the names of games you played and the local temperature, so look through it before sharing.

## Uninstalling

Choose **Çıkış** (Exit) from the tray icon, then delete the "Dock Ekrani" task in Task Scheduler and the `DockEkrani` folder in your user folder.

---

Not affiliated with SteelSeries. Released under the MIT License.
