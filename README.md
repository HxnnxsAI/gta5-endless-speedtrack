# Endless Speed Track (GTA V)

![Endless Speed Track](images/banner.png)

An endless straight speed-test track for GTA V **Story Mode**, built as a ScriptHookVDotNet 3 script.
Eine endlose, gerade Geschwindigkeits-Teststrecke für den **Story-Modus** von GTA V. [Deutsch ↓](#deutsch)

**Version 1.0** · Single player only, not for GTA Online. · **[⬇ Download v1.0 (ZIP)](https://github.com/HxnnxsAI/gta5-endless-speedtrack/raw/main/download/EndlessSpeedTrack_v1.0.zip)**

---

## English

### Features
- 13 km straight track across the whole map (south to north), 1000 m above ground, with walls on both sides
- **Truly endless**: shortly before the end you are moved back to the start seamlessly. Speed, direction and engine are kept
- Raises the game's speed cap for your vehicle to 36,000 km/h while on the track
- **Lane assist** (key L): keeps your car centered and pointing straight ahead
- On-screen speedometer, top speed and distance counter in km/h or mph (key U)
- All in-game messages in English
- Export to a **Menyoo** Spooner file (F7)

### Requirements
- [Script Hook V](http://www.dev-c.com/gtav/scripthookv/)
- [ScriptHookVDotNet 3](https://github.com/scripthookvdotnet/scripthookvdotnet/releases)
- Optional: [Menyoo](https://github.com/itsjustcurtis/MenyooSP/releases) for the Spooner export

### Installation
1. Install Script Hook V and ScriptHookVDotNet 3.
2. Copy `EndlessSpeedTrack.3.cs` into `Grand Theft Auto V\scripts` (create the folder if it does not exist). The file name must end in `.3.cs`.
3. Start the game in Story Mode.

### Controls
| Key | Action |
|---|---|
| **F5** | Build the track and teleport you (with your vehicle) to the start |
| **F6** | Remove the track |
| **L** | Lane assist on/off |
| **U** | Switch units: km/h + km ↔ mph + miles |
| **F7** | Write `menyooStuff\Spooner\EndlessSpeedTrack.xml` (load it in Menyoo: Object Spooner → Manage Saved Files) |

Tip: get into a fast car first, then press F5.

### Settings
Keys, track position, height, wall layers and models can be changed in the "Einstellungen" (settings) block at the top of the script. Set `StartImperial = true` to start in mph. Reload scripts in game with the `Insert` key.

### Known limits
At extreme speeds the game's physics may miss a collision, so the car can slip through a wall or the floor.

---

## Deutsch

### Funktionen
- 13 km gerade Strecke quer über die ganze Karte (Süd nach Nord), 1000 m hoch, mit Wänden links und rechts
- **Wirklich endlos**: Kurz vor dem Ende wirst du unbemerkt an den Anfang versetzt. Tempo, Richtung und Motor bleiben
- Hebt die Tempo-Grenze des Spiels für dein Auto auf 36.000 km/h an
- **Spurhalte-Modus** (Taste L): Auto bleibt mittig und zeigt geradeaus
- Tacho, Höchstgeschwindigkeit und Streckenzähler oben links, in km/h oder mph (Taste U)
- Alle Meldungen im Spiel auf Englisch
- Export als **Menyoo**-Datei (F7)

### Voraussetzungen
- [Script Hook V](http://www.dev-c.com/gtav/scripthookv/)
- [ScriptHookVDotNet 3](https://github.com/scripthookvdotnet/scripthookvdotnet/releases)
- Optional: [Menyoo](https://github.com/itsjustcurtis/MenyooSP/releases) für den Export

### Installation
1. Script Hook V und ScriptHookVDotNet 3 installieren.
2. `EndlessSpeedTrack.3.cs` in den Ordner `Grand Theft Auto V\scripts` legen (Ordner anlegen, falls er fehlt). Der Name muss auf `.3.cs` enden.
3. Spiel im Story-Modus starten.

### Tasten
| Taste | Was passiert |
|---|---|
| **F5** | Strecke bauen und dich (mit Auto) an den Start setzen |
| **F6** | Strecke entfernen |
| **L** | Spurhalte-Modus an/aus |
| **U** | Einheiten umschalten: km/h + km ↔ mph + Meilen |
| **F7** | Menyoo-Datei `menyooStuff\Spooner\EndlessSpeedTrack.xml` schreiben (in Menyoo: Object Spooner → Manage Saved Files) |

Tipp: Erst in ein schnelles Auto steigen, dann F5 drücken.

### Anpassen
Tasten, Lage, Höhe, Wände und Modelle stehen oben im Skript unter „Einstellungen“. Mit `StartImperial = true` startet es in mph. Im Spiel mit `Einfg` (Insert) die Skripte neu laden.

### Bekannte Grenzen
Bei extremem Tempo erkennt das Spiel Zusammenstöße manchmal nicht mehr, dann kann das Auto durch Wand oder Boden rutschen.

---

License: [MIT](LICENSE)
