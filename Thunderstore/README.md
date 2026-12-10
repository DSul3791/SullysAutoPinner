# Sully's Auto Pinner

A Valheim mod that pins ores, plants, dungeons and other points of interest on your map as you explore.

## Install

**With r2modman or Thunderstore Mod Manager:** install it from the mod list. That's it.

**By hand:** install [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/), then put `SullysAutoPinner.dll` in `BepInEx/plugins`.

## Settings

All settings are in one file: `BepInEx/config/sullys.autopinner.cfg`. It is created the first time you start the game with the mod.

- **r2modman / Thunderstore Mod Manager:** open *Config editor* and pick `sullys.autopinner.cfg`.
- **In game:** with [Configuration Manager](https://thunderstore.io/c/valheim/p/Azumatt/Official_BepInEx_ConfigurationManager/) press F1. Changes apply right away.
- **By hand:** edit the file with any text editor. Changes apply within a few seconds, even while you play.

| Section | What's in it |
|---|---|
| 1 - General | On/off, language, scan radius and interval, how close pins merge, removing depleted pins, extra names |
| Biome 1 to 9 | One on/off switch for each kind of pin, grouped by biome |
| Player Structures | Portals (off by default) |
| Pin Icons | Which map icon each kind of pin uses |
| Pin Labels | Your own map text for each kind of pin, for example `COPPER = C`. Empty uses the translated name |

## Console commands

Press F5 in game. No cheats needed.

| Command | What it does |
|---|---|
| `autopinner names [meters]` | Lists the real game names of everything near you (default 30 m) |
| `autopinner check` | Checks the mod's name list against your version of Valheim |
| `autopinner dump` | Writes every prefab and location name to `BepInEx/config/SullysAutoPinner/AllGameNames.log` |
| `autopinner clean` | Removes the mod's pins for kinds you switched off |
| `autopinner clear` | Removes every pin the mod made in this world. Your own pins stay |
| `autopinner forget` | Lets pins you deleted by hand be placed again |
| `autopinner rescan` | Scans right away |

## Something isn't getting pinned

1. Stand next to it and run `autopinner names 10`.
2. Find its name in the list, then add it to `ExtraPrefabs` in the config, for example `COPPER:rock4_copper`.
3. Please [open an issue](https://github.com/DSul3791/SullysAutoPinner/issues) with the name so it can go into the next version.

When a world loads, the mod also checks its own list against the game and writes any names that no longer exist to the BepInEx log (`LogOutput.log`), starting with `[NameCheck]`.

## Translations

Pin names follow the game's language. Built in: English, Russian, French, German, Spanish, Polish, Chinese and Portuguese.

To fix or add a language, create `BepInEx/config/SullysAutoPinner/translations/<code>.json`, for example `ru.json`:

```json
{
  "COPPER": "Медь",
  "TROLLCAVE": "Пещера тролля"
}
```

Any name you leave out falls back to the built-in one. Corrections are welcome as issues or pull requests.

## Where the mod keeps its data

- Settings: `BepInEx/config/sullys.autopinner.cfg`
- The list of pins the mod made, one file per world and character: `BepInEx/config/SullysAutoPinner/pins/`

## Upgrading from v1

Nothing to do. On first start, v2 moves your v1 settings into the new layout. The first time you load each world, it takes over the v1 pins on that map. After that you can delete the old `BepInEx/config/SullysAutoPinnerFiles` folder.

## Building

1. Install Valheim and BepInEx.
2. If Valheim isn't in the default Steam folder, copy `Environment.props.example` to `Environment.props` and set your paths.
3. Open `SullysAutoPinner.sln` in Visual Studio and build. A Release build also copies the DLL into `Thunderstore/plugins`.

The game's own DLLs are read from your install and are not included in this repository.

## Credits

Made by Dave (DSul3791). Deep North names and translations from bret17. Thanks to everyone who reported issues.
