# SilverPines-RoomClear

English | [简体中文](README.zh-CN.md)

**A low-spoiler map exploration helper mod for *Silver Pines*.**

Inspired by *Resident Evil 2 Remake*, **SilverPines-RoomClear** tints explored map areas red or blue so you can see at a glance whether an area is cleared or still has something left to find—without pointing out hidden items, spoiling puzzles, or getting in the way of exploring on your own.

> **Version:** [v2.0.3](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/tag/v2.0.3) · [Download](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/SilverPines-RoomClear-2.0.3.zip) · [Source archive](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/SilverPines-RoomClear-2.0.3-source.zip) · [SHA256 manifest](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/manifest.json) · [Repository](https://github.com/ShiinaWhite/SilverPines-RoomClear) · [Installation](docs/INSTALL.md)

**New in 2.0.3:** Improved sewer-valve completion checks, collection-state fixes for the clinic memento and underground areas, resolved legacy completion blockers, corrected tinting at the rear of the apartment basement laundry room, and stronger inventory/save-lifecycle safeguards. Existing features, configuration and performance optimizations are preserved. Final in-game player validation has passed.

Thanks to wrekklol, author of SilverPinesPlus, for the related issue leads. The fixes in this release are based on RoomClear's own independent investigation and implementation.

---

## Screenshots

![RoomClear in Outskirts](docs/images/outskirts.png)

In-game screenshot supplied by the player.

---

## Map Colors

| Color | Default | Meaning |
| --- | --- | --- |
| **Red** | `#DB757AFF` (Pale Red) | At least one tracked, currently applicable exploration task remains unfinished. |
| **Blue** | `#6EABE0FF` (Pale Blue) | All enabled, currently applicable exploration tasks in this area are complete. |
| **Original** | Unchanged | Unexplored area, insufficient evidence to confirm status, startup check still running, or mismatched game files. |

> A **blue** area means its *currently applicable* exploration tasks are done—not necessarily that the story there is over. Later story progression may add new items, paths, or objectives and turn an area red again.

---

## Features & Design

### What It Tracks

- **Finite Pickups:** Not just loose scene items—also verified container rewards, hidden collectibles, one-time interactive rewards, and permanent stat upgrades. Repeatable supplies and unreachable background props are excluded.
- **Permanent Passage Unlocks** *(toggleable)*: Locked doors, shortcuts, and other permanent passages that can be opened from an area.
- **Special Exploration Objectives** *(toggleable)*: Special interactive exploration targets once discovered in-game (excludes ordinary clues, repeatable dialogue, supply stations, and ending triggers).

### Low-Spoiler & Lightweight

- **Explore at your own pace:** Never reveals item locations, puzzle solutions, or story steps; never adds extra map pins, alters vanilla map icons, or touches your save files.
- **Startup-friendly performance:** Verifies game files in the background after launch and refreshes map tints on demand, designed to avoid noticeable hitching the first time you open the map. If you open the map immediately after launch, areas may briefly stay uncolored and refresh once verification finishes.

---

## Requirements & Compatibility

- **Game:** *Silver Pines* — Windows x64 (Steam), verified on App `2333000` / Build `26489514` (`Unity 6000.3.15f1`, IL2CPP)
- **Mod Loader:** **BepInEx 6 (Unity IL2CPP, x64)**, verified on `6.0.0-be.788`

Compatibility with future game updates is not guaranteed. Provided the plugin can still load normally after an update, areas affected by changed game files (or the entire map) fall back to their original appearance instead of showing misleading colors.

---

## Installation & Uninstallation

### Install

1. Close *Silver Pines*.
2. Install **BepInEx 6 (Unity IL2CPP, x64)** into your game folder, then launch the game once and exit so BepInEx finishes setup.
3. Extract [SilverPines-RoomClear-2.0.3.zip](https://github.com/ShiinaWhite/SilverPines-RoomClear/releases/download/v2.0.3/SilverPines-RoomClear-2.0.3.zip) into your game folder, preserving its `BepInEx/` directory structure. The included DLL belongs at:
   ```text
   <Silver Pines Folder>/BepInEx/plugins/SilverPines.RoomClear/SilverPines.RoomClear.dll
   ```
4. Launch the game and open the map to check explored areas.

*Upgrading:* Back up your old DLL and config file, and keep your existing `silverpines.roomclear.cfg` so your settings carry over.

### Uninstall

Close the game and delete `BepInEx/plugins/SilverPines.RoomClear/SilverPines.RoomClear.dll` (and optionally `BepInEx/config/silverpines.roomclear.cfg`). Your save files remain untouched.

---

## Configuration

First launch generates `BepInEx/config/silverpines.roomclear.cfg`. Edit the file and **restart the game** for changes to take effect.

| Key | Default | Description |
| --- | --- | --- |
| `General.Enabled` | `true` | Enable or disable map area tinting. |
| `General.IncludePermanentAccessUnlocks` | `true` | Count permanent passage unlocks toward area completion. |
| `General.IncludeSpecialExplorationObjectives` | `true` | Count discovered special exploration objectives toward area completion. |
| `General.DebugLogging` | `false` | Write diagnostic information to the BepInEx log for troubleshooting. |
| `Colors.Remaining` | `DB757AFF` | Incomplete area color (`RRGGBBAA` or `RRGGBB` hex). |
| `Colors.Complete` | `6EABE0FF` | Cleared area color (`RRGGBBAA` or `RRGGBB` hex). |
| `Colors.Strength` | `0.55` | Blend strength with the original map fill (`0.0`–`1.0`). |

### Exploration Modes

The two scope toggles work independently, letting you choose from four modes (colors and strength can also be freely adjusted, e.g., for colorblind-friendly palettes):

| Mode | `IncludePermanentAccessUnlocks` | `IncludeSpecialExplorationObjectives` | Tracked Scope |
| --- | :---: | :---: | --- |
| **Full Exploration** *(Default)* | `true` | `true` | Finite pickups + permanent passages + special objectives |
| **Pickups + Passages** | `true` | `false` | Finite pickups + permanent passages |
| **Pickups + Special** | `false` | `true` | Finite pickups + special objectives |
| **Pickups Only** | `false` | `false` | Finite pickups only |

---

## Known Limitations

- **Conservative by design:** Not every dynamic drop, complex story event, or edge case is guaranteed to be covered. When an area's state cannot be reliably confirmed, it keeps its original color rather than guessing blue.
- **Vanilla icons unchanged:** Only area fills are tinted; base-game map icon quirks are not modified.
- **Mod coexistence:** Compatibility with other mods—especially map UI mods—has not been exhaustively tested.

---

## Feedback & Bug Reports

Report problems through [GitHub Issues](https://github.com/ShiinaWhite/SilverPines-RoomClear/issues), using the [bug report template](.github/ISSUE_TEMPLATE/bug_report.md).

When reporting an issue, helpful details include:

- Mod version, game Steam Build, BepInEx version, and other installed mods
- Your settings in `silverpines.roomclear.cfg`
- Affected area name, current story stage, and a map screenshot
- Expected vs. actual behavior and brief reproduction steps

Please avoid posting full save files or unredacted logs directly in public issues or community threads. If needed for diagnosis, a maintainer may ask you to share them through an appropriate private channel.

---

## License & Disclaimer

- **Authored project content:** [MIT License](LICENSE), Copyright (c) 2026 shiinaWhite, limited to content the project has the right to license. See [scope and third-party notices](THIRD-PARTY-NOTICES.md).
- **Game-derived data:** Not covered by the project MIT grant; see [data distribution and rights](docs/DISTRIBUTION.md).

SilverPines-RoomClear is an unofficial fan-made mod and is not affiliated with or endorsed by the developers or publishers of *Silver Pines*. All rights to *Silver Pines*, Unity, BepInEx, and third-party assets belong to their respective owners.


Developer documentation: [Build](docs/BUILD.md) · [Configuration](docs/CONFIGURATION.md) · [Technical notes](docs/TECHNICAL.md) · [Changelog](CHANGELOG.md).
