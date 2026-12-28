# Privacy policy

English | [Türkçe](PRIVACY.tr.md)

This policy covers **Dock OLED Dashboard** (Microsoft Store) and **Arctis OLED Dashboard** (GitHub). They are the same app, made by Kodpen.

Last updated: December 29, 2026

**In short:** the app has no account, no ads and no tracking, and it sends nothing to us. It only goes online for the weather and your calendar, and only if you set them up.

## What the app uses on your PC

The app needs this information to draw the screen. It is not sent anywhere.

| Information | What it is used for |
|---|---|
| Song, artist, progress and album cover of what is playing | Music screen |
| Loudness of the sound your PC plays | Equalizer. The sound is only measured, never recorded. The microphone is not listened to |
| The part of the screen you select, only in mirror mode | Showing it on the base station. The picture is only processed in memory, never saved. Only the position and size of the area are stored |
| Number of notifications and the names of the apps that sent them | Count, app icon and the Claude alert. The app does not read the text of notifications |
| CPU, memory and graphics card load, and graphics card names | System screen |
| Name of the program in full screen and the times of its frames | FPS and the summary after a game |
| Time since you last used the keyboard or mouse, and whether the PC is locked | Burn-in protection. What you type is not read; the app only reacts to its own shortcut keys |
| Headset battery, volume, ANC and microphone mute state | Status icons |
| Your Windows user name, or the name you enter | Greeting when the app starts |

## What is sent over the internet

**Weather, only if you search for a city or set a location.** The app does not use Windows location. It sends these to [Open-Meteo](https://open-meteo.com):

- the city name you search for and your language (English or Turkish)
- the location you picked, rounded to about 1 km, each time it gets the weather (coordinates you type into the settings file yourself are sent as typed)

Like every website, Open-Meteo also sees your IP address. It says it deletes its logs after 90 days: [Open-Meteo privacy](https://open-meteo.com/en/terms#privacy).

**Calendar, only if you add a calendar link.** The app downloads the calendar from the address you enter, about every 5 minutes. That server, for example Google or Microsoft, sees the request and your IP address. Event names and times are not sent anywhere else.

These connections are encrypted (HTTPS). We do not receive this information, and we do not sell or share any data.

## What is stored

Everything is stored only on your PC:

- **Settings file:** your choices, the name you entered, your weather location and your calendar link. It is a plain text file, so do not share it: anyone who has the calendar link can read your calendar.
- **Log file:** technical messages with their time, the names of games you played, the graphics card, headset status and the local temperature. If the calendar cannot be reached, it may contain the name of its server, but not your link. It contains no song titles, event names or notification text. It is deleted and started again when it reaches about 200 KB.

Songs, album covers, calendar events and notifications are only kept in memory while the app runs.

## Your choices

- **See or change your data:** click the tray icon. The settings file opens from **All settings > General**.
- **Mirror mode:** choose **Dock mode** in the settings. The app then no longer reads the screen.
- **Weather:** choose **Remove location** in the settings.
- **Calendar:** clear the calendar link in the settings.
- **Notifications:** turn off **Notification count** and **Claude is waiting**, or remove the app's access to notifications in the Windows privacy settings.
- **Album cover, equalizer and FPS:** turning them off in the settings also stops the app from reading them, unless you choose a music screen that needs them: **Cover** reads the album cover and **Wide wave** measures the sound.
- **Now playing:** turning it off removes the song from the screen. The app still checks what is playing, only in memory, so that the cat can dance.
- **Delete everything:** uninstalling the Store version also deletes its settings and log. For the GitHub versions, delete the app's folder after uninstalling.

## Microsoft Store and GitHub

If you use the Microsoft Store, Microsoft handles your download under its [own privacy statement](https://www.microsoft.com/privacy/privacystatement). It may show us summary figures and crash reports. We do not use them to identify anyone.

If you open an issue on GitHub, everything you write or attach is public. Look through the log before you share it.

## Children

The app is not aimed at children and does not knowingly collect information from anyone.

## Changes and contact

If the app starts using information in a new way, this page is updated first. Earlier versions stay visible in the [page history](https://github.com/erdaltyy/arctis-oled-dashboard/commits/main/PRIVACY.md).

Because we do not receive your data, we have nothing we could show you or delete. For questions, [open an issue](https://github.com/erdaltyy/arctis-oled-dashboard/issues/new/choose), but do not include personal information.
