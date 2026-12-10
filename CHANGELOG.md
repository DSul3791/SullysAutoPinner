# Changelog

## 2.0.0

A full rewrite. Your old settings and pins carry over.

**Config that works with mod managers**
- Every setting is in the standard BepInEx file `BepInEx/config/sullys.autopinner.cfg`, grouped by biome, with a description and allowed values for each entry. r2modman, Thunderstore Mod Manager and Configuration Manager all edit the same file.
- Changes apply while you play, whether you make them in Configuration Manager or edit the file.
- v1 settings are moved over automatically the first time v2 starts.
- The old `SullysAutoPinnerFiles` folder is no longer used.

**Pins**
- Pins are matched by exact game names instead of partial names, so things stop being mislabeled (for example everything in the Ashlands showing as Tar Pit).
- Pins are kept per world and per character. v1 kept one list for every world.
- The mod only ever changes or removes pins it made. Your own pins are never touched.
- If you delete one of the mod's pins, it stays deleted.
- Pins are removed once what they point to is gone, such as a mined-out copper deposit or dug-up treasure (can be turned off).
- Choose the icon for each pin type, and optionally your own map text (for example "C" for copper).
- Pin names follow the game's language automatically. Translators can override any name.
- Your own buildings are never pinned, except portals if you switch them on.

**New pin types**
Tin, beehives, sunken crypts, frost caves, infested mines, Charred Fortresses, Morgen holes, portals, and the Deep North (thanks to bret17, PR #18).

**Finding names**
- When a world loads, the mod checks its whole name list against the game and logs anything that was renamed.
- Console (F5): `autopinner names` lists the real names of everything near you. `autopinner help` lists all commands.
- `ExtraPrefabs` setting lets you add a name without waiting for an update.

**Removed**
- The "set to true to clear" admin settings. Use the console commands `autopinner clear` and `autopinner clean` instead.
- `ShowUnmappedPrefabs` and prefab logging. Use `autopinner names` and `autopinner dump`.
- Deep North creatures from PR #18 (moose, seals, gammeltrolls, hexen) are not included, because pins on moving animals are wrong a minute later.
