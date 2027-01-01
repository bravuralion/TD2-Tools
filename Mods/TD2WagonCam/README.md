# TD2 Wagon Cam

Ein [MelonLoader](https://github.com/LavaGang/MelonLoader)-Mod für **Train Driver 2**, mit dem die Kamera per Hotkey auf die **Wagen hinter der Lok** umgeschaltet werden kann. Die Kamera folgt dem gewählten Wagen während der Fahrt und lässt sich frei um ihn herum bewegen. Mit der Taste **1** bist du sofort wieder im Führerstand.

## Warum?

Im Spiel schaltest du mit den Tasten 1–8 zwischen verschiedenen Positionen im Führerstand der Lok um. Eine Ansicht auf die angehängten Wagen gibt es nicht. Dieser Mod ergänzt genau das, zum Beispiel um den Zug in Kurven zu beobachten, beim Rangieren zu kontrollieren oder schöne Aufnahmen für Streams zu machen.

## Installation (für Spieler)

**Voraussetzung:** [MelonLoader](https://melonwiki.xyz/) muss bereits für Train Driver 2 installiert sein (Version mit **Il2CppInterop**-Unterstützung, getestet mit MelonLoader **0.7.5**).

1. Lade die aktuellste `TD2WagonCam.dll` aus den [Releases](../../releases) dieses Repos herunter.
2. Kopiere die Datei in den `Mods`-Ordner deiner TD2-Installation:
   ```
   <TD2-Installationsordner>\Mods\TD2WagonCam.dll
   ```
3. Spiel starten. Im MelonLoader-Konsolenfenster sollte beim Laden folgende Meldung erscheinen:
   ```
   === TD2 Wagon Cam geladen === Hotkeys: Strg+Alt+W = nächster Wagen, ...
   ```

## Bedienung

| Taste | Funktion |
|---|---|
| **Strg+Alt+W** | Kamera auf den ersten Wagen hinter der Lok. Jeder weitere Druck springt einen Wagen weiter nach hinten (am Zugende geht es wieder von vorne los). |
| **Strg+Alt+Q** | Einen Wagen zurück Richtung Lok |
| **1** (Zahlenreihe) | Wagenkamera beenden, sofort zurück in den Führerstand |
| **2–8** (Zahlenreihe, im Wagenmodus) | Feste Blickwinkel auf den Wagen (siehe unten) |
| **Strg+Alt+D** | Diagnose-Dump ins MelonLoader-Log (für Fehlersuche) |


## Konfiguration

Nach dem ersten Start legt MelonLoader die Einstellungen in `<TD2-Installationsordner>\UserData\MelonPreferences.cfg` unter der Kategorie `[WagonCam]` an. Änderungen werden beim nächsten Spielstart übernommen.

| Eintrag | Standard | Bedeutung |
|---|---|---|
| `NextWagonKey` | `W` | Taste für „nächster Wagen“ |
| `PrevWagonKey` | `Q` | Taste für „vorheriger Wagen“ |
| `DebugDumpKey` | `D` | Taste für den Diagnose-Dump |
| `RequireCtrl` / `RequireAlt` / `RequireShift` | `true` / `true` / `false` | Welche Zusatztasten für die drei Hotkeys gedrückt sein müssen |
| `MoveCloserKey` / `MoveAwayKey` | `W` / `S` | Näher ran / weiter weg |
| `OrbitLeftKey` / `OrbitRightKey` | `A` / `D` | Um den Wagen drehen |
| `ZoomSpeed` | `8` | Meter pro Sekunde für näher/weiter |
| `OrbitSpeed` | `60` | Grad pro Sekunde für links/rechts |
| `ShiftFactor` | `3` | Faktor mit gedrückter Shift-Taste |
| `MinDistance` | `1.5` | Minimaler Abstand zum Wagen-Mittelpunkt in Metern |
| `MouseSensitivity` | `0.25` | Empfindlichkeit beim Drehen mit der rechten Maustaste |
| `DebugLog` | `true` | Kamera-Infos und empfangene Hotkeys ins Log schreiben |

Tastennamen entsprechen Unitys [`KeyCode`](https://docs.unity3d.com/ScriptReference/KeyCode.html) (z.B. `W`, `Alpha9`, `Insert`).

## Für Entwickler – aus dem Quellcode selbst bauen

### Voraussetzungen

- Visual Studio 2022 (oder VS Code mit .NET SDK)
- .NET SDK mit Unterstützung für `net6.0` (das Targeting Pack wird beim ersten Build von NuGet geladen)
- MelonLoader bereits einmal für TD2 gestartet, damit die Il2Cpp-Assemblies generiert wurden (liegen danach unter `MelonLoader\Il2CppAssemblies\`)

### Projekt einrichten

1. Repo klonen bzw. Projektordner öffnen.
2. In `TD2WagonCam.csproj` den Pfad zu deiner TD2-Installation prüfen bzw. eintragen:
   ```xml
   <TD2GameDir>C:\Program Files (x86)\Steam\steamapps\common\Train Driver 2</TD2GameDir>
   ```
3. Alle Referenzen zeigen relativ zu `TD2GameDir` auf:
   - `MelonLoader\net6\MelonLoader.dll`
   - `MelonLoader\net6\0Harmony.dll`
   - `MelonLoader\net6\Il2CppInterop.Runtime.dll`
   - `MelonLoader\net6\Il2CppInterop.Common.dll`
   - `MelonLoader\Il2CppAssemblies\Il2Cppmscorlib.dll`
   - `MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll`
   - `MelonLoader\Il2CppAssemblies\UnityEngine.CoreModule.dll`
   - `MelonLoader\Il2CppAssemblies\UnityEngine.InputLegacyModule.dll`

### Bauen

```bash
dotnet build -c Release
```

Die fertige DLL liegt danach unter `bin\Release\net6.0\TD2WagonCam.dll`.

Soll die DLL nach jedem Build direkt ins Spiel kopiert werden, setze in der `.csproj` `<CopyToGameMods>true</CopyToGameMods>` oder baue mit:

```bash
dotnet build -c Release -p:CopyToGameMods=true
```

## Lizenz

Nutzung auf eigene Gefahr. Kein offizieller Bestandteil von Train Driver 2.
