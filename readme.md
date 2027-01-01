# 🚆 TD2-Tools

A collection of community tools for **[Train Driver 2](https://td2.info.pl)**: stream overlays, gameplay mods, hardware support and a Discord bot.

Each tool lives in its own folder with its own README containing setup details.

---

## 📦 Overview

| Tool | Category | Description | Tech |
|------|----------|-------------|------|
| [Timetable Overlay](OBS/timetable%20overlay/) | OBS | Shows your current timetable progress as an animated train on a progress bar in your stream | HTML / JS |
| [TD2 Poland Clock](Mods/TD2PolandClock/) | Mod | Forces the in-cab HUD clock to Polish time (Europe/Warsaw), regardless of your PC's time zone | C# / MelonLoader |
| [TD2 Poland Weather Time](Mods/TD2PolandWeatherTime/) | Mod | Bases the day/night and weather cycle on Polish time instead of your local system time | C# / MelonLoader |
| [TD2 Wagon Cam](Mods/TD2WagonCam/) | Mod | Hotkey camera that follows the carriages behind your loco, with free orbit/zoom controls; press 1 to jump back into the cab | C# / MelonLoader |
| [TD2 Wheelsupport](Hardware/TD2-Wheelsupport/) | Hardware | Turns a Logitech G29 wheel into a notched master controller for electric locos, with force-feedback detents and LED field-weakening display | Python / SDL2 |
| [TD2 Watchdog](Discord/TD2-Watchdog/) | Discord | Bot that DMs you as soon as an occupied dispatcher station becomes free | Python / discord.py |

---

## 🎥 OBS – Timetable Overlay

A browser-source overlay that fetches your active timetable from [Stacjownik](https://stacjownik.spythere.eu) and displays it live.

- Progress in kilometres, locomotive + carriages moving along a bar
- Colour gradient red → yellow → green
- German & English

➡️ [Setup & configuration](OBS/timetable%20overlay/readme.md)

---

## 🛠️ Mods (MelonLoader)

All mods require [MelonLoader](https://melonwiki.xyz/) (Il2CppInterop version) installed for TD2. Drop the DLL into `<TD2 folder>\Mods\` and start the game. The two Poland mods are useful especially if you play from outside Central Europe, since TD2 timetables are in Polish time.

### TD2 Poland Clock
Overrides the HUD clock (top right in the cab) with the current Polish time, including automatic CET/CEST switching.

➡️ [Installation, build instructions & technical details](Mods/TD2PolandClock/README.md)

### TD2 Poland Weather Time
Makes the Enviro day/night and weather system use Polish time as its base. The "Daily Cycle Offset" slider in the settings keeps working – it now shifts relative to Polish time.

➡️ Source: [`PolandWeatherTimeMod.cs`](Mods/TD2PolandWeatherTime/PolandWeatherTimeMod.cs) – installation is the same as for the Poland Clock.

### TD2 Wagon Cam
Adds a camera for the carriages behind your locomotive. `Ctrl+Alt+W` switches to the first carriage and steps further back with every press, `Ctrl+Alt+Q` goes back towards the loco, and `1` takes you straight back into the cab.

- Camera follows the carriage while driving
- `W`/`S` closer/further, `A`/`D` orbit, `Shift` for faster, right mouse drag + wheel
- Keys `2`–`8` (top row) give preset angles; the numpad is never used, so loco controls stay untouched
- All keys and speeds configurable in `MelonPreferences.cfg`

➡️ [Controls, configuration, build instructions & technical details (German)](Mods/TD2WagonCam/README.md)

> ⚠️ Use at your own risk. The mods are not an official part of Train Driver 2.

---

## 🎮 Hardware – TD2 Wheelsupport (Logitech G29)

Uses a Logitech G29 (G923 should work too) as a master controller for electric locomotives. The wheel physically snaps from notch to notch via force feedback, important transitions feel heavier, and each notch is sent to the game as a key press.

- Loco profiles: EP09, ET22, EP08/EP07, ST44 (extendable)
- Wheel buttons mapped to game functions, LED bar shows field weakening
- Resync button aligns wheel and in-game controller
- Requires Windows, Python, Logitech G HUB and [HidHide](https://github.com/nefarius/HidHide)

➡️ [Step-by-step guide (German)](Hardware/TD2-Wheelsupport/README.md)

---

## 🤖 Discord – TD2 Watchdog

Pick a currently occupied dispatcher station via `/watch` and the bot sends you a direct message as soon as it becomes free. Polls the official TD2 API every 30 seconds.

- Commands: `/watch`, `/watching`, `/unwatch`
- Run with Python or Docker (`docker compose up -d --build`)

➡️ [Setup, commands & configuration](Discord/TD2-Watchdog/README.md)

---

## 📁 Repository structure

```
TD2-Tools/
├── OBS/
│   └── timetable overlay/     # HTML overlay for OBS
├── Mods/
│   ├── TD2PolandClock/        # MelonLoader mod: HUD clock in Polish time
│   ├── TD2PolandWeatherTime/  # MelonLoader mod: day/night cycle in Polish time
│   └── TD2WagonCam/           # MelonLoader mod: camera on the carriages behind the loco
├── Hardware/
│   └── TD2-Wheelsupport/      # Logitech G29 as master controller
└── Discord/
    └── TD2-Watchdog/          # Discord bot: station-free notifications
```

---

## 🙏 Credits

- Author: [Bravura](https://github.com/bravuralion)
- Data sources: [Stacjownik TD2](https://stacjownik.spythere.eu), [TD2 API](https://api.td2.info.pl)

## 📄 License

[GNU GPL v3](LICENSE)
