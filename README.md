# Arctis OLED Dashboard

English | [Türkçe](README.tr.md)

A small Windows tray app that turns the OLED screen on the SteelSeries **Arctis Nova Pro Wireless** base station into a useful dashboard. The screen, menu and settings are in English or Turkish, following Windows. The settings file and the code comments are in Turkish.

![The base station cycling through the music, album cover, game, meeting, alert, weather and screensaver screens](images/dock.png)

*3D render of the base station with real frames from the app.*

**[Get it free from the Microsoft Store](https://apps.microsoft.com/detail/9NVJCJFHTXZL?hl=en-US)** or [download it here](#installation). In the Store it is called Dock OLED Dashboard.

## What it shows

- **Always:** clock, short date, ANC state, headset and spare battery, volume
- **While music plays:** song, artist, progress and an equalizer that follows the sound
- **When no music plays:** CPU, RAM and GPU load. You can put CPU or GPU temperature in any of the three slots
- **During films:** the CPU screen stays. Browsers report videos as music, so anything over 20 minutes or in full screen counts as a film
- **In full-screen games:** FPS, CPU and GPU
- **On the left:** notification count and the icon of the latest app (notification text is never read)
- **For one minute every hour:** the weather, if you enter your location

And for a few seconds, when it matters:

- **New song:** the album cover in black and white
- **Headset battery low:** a warning, and whether the spare is charged
- **Microphone muted or unmuted:** a short notice; while muted, the headset icon becomes a crossed-out microphone
- **Meeting in 5 minutes:** its name and a countdown, if you add your calendar
- **After a game:** play time, average FPS and lowest FPS (the slowest 1% is left out). Needs the FPS permission below
- **Claude desktop app sends a notification:** "Claude is waiting for you"

Every one of them can be turned off. The weather key dismisses them early.

![All screens with their names](images/screens.png)

## Other looks

The CPU and music screens each have four designs. Pick one under **All settings > Screens**; **Restore the default look** there brings back the original.

![Numbers, Bars, Gauges and Live graph for the CPU screen; Simple, Cover, Wide wave and Record for the music screen](images/designs.png)

## Mirror mode

Shows any part of your screen live on the base station: a video, a map, a progress bar, a counter.

![One scene in the Picture, Clear video and Greys styles, and a counter in the Text style](images/mirror.png)

1. Click the tray icon and choose **Mirror mode**.
2. Press **Select an area on screen**. Drag the frame to move it, drag a corner or use the mouse wheel to resize it, then press **Use this area**. The base station shows the result live.

The frame keeps the shape of the base station screen, so the picture fills it. Click the lock button to choose any shape.

The area keeps its proportions. If it leaves room, the clock and the headset battery appear beside or above it. **Picture** shows shades with dots; **Clear video** boosts contrast and edges so films and photos are easier to make out; **Greys** shows real in-between tones for more depth, with a slight flicker; **Text** keeps only the writing and is easier to read. **Smooth** shows as many frames per second as it can and can use a lot more CPU. Small areas look sharper. Alerts and the weather key keep working.

The area belongs to a place on the screen, not to a window. Protected video, such as some streaming services, may appear black. The picture is only processed in memory; it is never saved or sent.

## Burn-in protection

Protection is always on and cannot be turned off:

- After 3 minutes without input, only a slowly drifting clock remains, with a small cat walking on it. It dances to music, sweats when the CPU is busy and sleeps at night. An alert may replace the clock for a few seconds.
- After 30 minutes the screen goes fully black. It goes black at once when the PC is locked. Alerts never light it up again.
- The clock and the icons swap sides every half hour.
- In mirror mode at most about half of the dots are lit, bright spots that stay the same are dimmed after a minute and again after five, and a picture that does not change for 10 minutes gives way to the drifting clock.

## Installation

You need Windows 11 and an Arctis Nova Pro Wireless base station connected by USB. SteelSeries GG is not required.

### Microsoft Store

Get **[Dock OLED Dashboard](https://apps.microsoft.com/detail/9NVJCJFHTXZL?hl=en-US)**, free. Windows shows no warning and the Store keeps it up to date. New versions reach the Store a few days after they appear here, once Microsoft has reviewed them.

Use either the Store version or the download below, not both at once. Settings do not carry over between them.

### Download from GitHub

1. Download **[ArctisOledDashboard.exe](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest/download/ArctisOledDashboard.exe)**.
2. Double-click it and choose **Yes**.

It installs to `ArctisOledDashboard` in your user folder, starts right away and at every sign-in. You can turn that off in the settings or in Windows under **Settings > Apps > Startup**. No administrator rights are needed. To update, download the new version and do the same; your settings are kept.

### Portable version

If you do not want to install anything, download **[ArctisOledDashboard-Portable.exe](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest/download/ArctisOledDashboard-Portable.exe)**, put it in a folder of its own and double-click it. It keeps its settings and log in that folder and does not start with Windows unless you turn that on in the settings. To remove it, turn that option off if you used it, exit the app and delete the folder.

### Windows shows a warning

SmartScreen may stop the file the first time you open it. The file is not signed and few people have downloaded it yet, so Windows does not know it. The warning can come back with each new version.

If you downloaded the file from this page, you can choose **More info > Run anyway**; the wording may differ. To check the file first, compare its SHA-256 with the one shown next to it on the [release page](https://github.com/erdaltyy/arctis-oled-dashboard/releases/latest):

```powershell
Get-FileHash .\ArctisOledDashboard.exe
```

If your antivirus names a specific threat, do not run the file and [open an issue](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose). You can also build the app yourself (below).

## Settings

Click the tray icon next to the clock, or type Arctis in the Start menu. Windows may hide the icon behind the **^** arrow; drag it out to keep it visible.

![Settings panel: dock mode, mirror mode and all settings](images/settings.png)

The panel shows the base station screen live. Point at a tile to see an example of its screen. Changes apply at once; there is no Save button. The arrow at the top right hides the panel, and so does clicking anywhere else. To close the app, choose **Exit** at the bottom.

For the weather, open **All settings > Weather**, search for your city and pick it from the list.

### Calendar

Paste your calendar's secret iCal link under **All settings > Calendar** and press **Test**. In Google Calendar you find it on the web under **Settings > your calendar > Integrate calendar > Secret address in iCal format**. Outlook and iCloud offer similar links when you publish or share a calendar.

Anyone who has this link can read your calendar, so do not share it. The app stores it only in `ArctisOledDashboard.ini` on your PC and never writes the link or event names to the log. All-day events are ignored.

### Temperatures

The temperature options appear under **All settings > Screens** only when your PC can report them. GPU temperature usually works by itself. Windows does not give apps the CPU temperature, so it is read from [Core Temp](https://www.alcpu.com/CoreTemp/) or [HWiNFO](https://www.hwinfo.com/) while one of them runs (in HWiNFO, turn on **Shared Memory Support**). This app installs no driver.

### FPS in games

FPS is counted from Windows' own event records, so games are not touched. Windows only allows this for accounts in the **Performance Log Users** group. In the settings panel open **All settings > Screens**, choose **Allow FPS once…**, approve the administrator prompt, then sign out and back in.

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
- The app only goes online for the weather and your calendar. [Open-Meteo](https://open-meteo.com) receives nothing but the city name you search for and the approximate location you picked. If you add a calendar, it is read from its own server every 5 minutes. Details: [Privacy policy](PRIVACY.md).
- For the Claude alert only the name of the notifying app is checked, never the text.
- It has been tested on one PC and one base station. Use it at your own risk.

## Something wrong?

[Open an issue](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose) and include what happened, your graphics card, your Windows version and the file `ArctisOledDashboard\dock.log` from your user folder (portable version: `dock.log` next to the app). Never share `ArctisOledDashboard.ini`: it may contain your calendar link. The log has no song titles or notification text, but it does contain the names of games you played and the local temperature, so look through it before sharing.

## Uninstalling

In the settings panel open **All settings > General** and choose **Uninstall the app…**, or use **Settings > Apps > Installed apps** in Windows. Your settings stay in the `ArctisOledDashboard` folder until you delete it.

## Building it yourself

Nothing has to be installed; the compiler that comes with Windows is used. Choose **Code > Download ZIP**, extract it, open PowerShell in that folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This creates both the normal and the portable version. Run `install.ps1` to install without questions.

---

Not affiliated with SteelSeries. Released under the MIT License.
