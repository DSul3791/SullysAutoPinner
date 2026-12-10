# Changelog

## 2.0.0

After a long winter (and a lot of coffee), Sully's Auto Pinner has woken up from its nap, dusted off its pickaxe and been rebuilt from the ground up. New config, new brains, new pins. Same Sully.

- 🧊 **Ready for Valheim 1.0 and the Deep North.** Morkhalla, frozen shipwrecks, petrified gammeltrolls, frost cores, hot springs and more.
- 🟠 **Copper works again!** We're sorry, copper. Every pin name is now checked against the game itself, so this kind of thing doesn't happen again.
- ⚙️ **One real config file that r2modman and Config Manager actually understand.** No more hunting for a secret folder.
- ✏️ **Name your own pins.** Want copper to just say "C"? Or "CPR"? Or "SHINY ROCK"? Go for it.
- 🗺️ **Pins per world and per character,** and the mod never touches the pins you placed yourself.
- ⛏️ **Mined it out? The pin goes away by itself.** Dug up the treasure? Same.
- ↩️ **Deleted a pin by accident?** `autopinner undelete` brings it back. `autopinner undelete 3` brings back the last 3. We've all been there.
- 🔍 **New console tools** (F5) for finding the real name of anything near you.

**The details**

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
- If you delete one of the mod's pins, it stays deleted. Changed your mind? `autopinner undelete [count]` brings back the most recent ones, `autopinner restore [meters]` all of them or those nearby.
- Pins are removed once what they point to is gone, such as a mined-out copper deposit or dug-up treasure (can be turned off).
- Choose the icon for each pin type, and optionally your own map text (for example "C" for copper).
- Pin names follow the game's language automatically. Translators can override any name.
- Your own buildings are never pinned, except portals if you switch them on.

**New pin types**
Tin, beehives, sunken crypts, frost caves, infested mines, Charred Fortresses, Morgen holes, flametal, portals, and the Deep North (thanks to bret17, PR #18).

**Finding names**
- When a world loads, the mod checks its whole name list against the game and logs anything that was renamed.
- Console (F5): `autopinner names` lists the real names of everything near you. `autopinner help` lists all commands.
- `ExtraPrefabs` setting lets you add a name without waiting for an update.

**Removed**
- The "set to true to clear" admin settings. Use the console commands `autopinner clear` and `autopinner clean` instead.
- `ShowUnmappedPrefabs` and prefab logging. Use `autopinner names` and `autopinner dump`.
- Deep North creatures from PR #18 (moose, seals, gammeltrolls, hexen) are not included, because pins on moving animals are wrong a minute later.

## 1.4.0
Huge system change of how config files work. switching to Bepinex standard. Gutted much of the code and how settings are set and used. Many bugs to work out.

## 1.3.3
Working to correct how the LanguageCode setting works. Added it to the config defaults and to the append settings to config.

## 1.3.2
Having issues with uploading through the new upload interface trying a version change and upload on the old page.

## 1.3.1
Issue noted by @DungeonMaster the JotunPuffs had incorrect spelling and thus were not showing up on the map.
Made corrections hopefully they work.
Test my minions!

## 1.3.0
great suggestion by TylerMac and DxTea to add Language Localization
This was my first attempt. 
Translations are from ChatGPT so don't come after me.
You can change the wording in the JSON files for anything you like.

## 1.2.9
Fixed broken Copper detection.

## 1.2.8
Refactored more efficient code.  
More included Prefab names detected.  
Many improvements regarding how hotconfig works.  
Improved pin delete functions.

## 1.2.7
Added Mudpile detection.

## 1.2.6
Updated finding metals logic.

## 1.2.5
Fixed copper detection issues.

## 1.2.4
Corrected some pin removal logic.

## 1.2.3
Switched config path to dynamic path variable for compatibility with mod managers.

## 1.2.2
Added Hotconfigs (autoreloads on change).  
Added the ability to use config settings to remove pins.


## 1.2.0
Added over 20 items that can now be configured for auto pinning.  
Improved the way we updated your config files.  
We no longer overwrite your settings—we just add the new settings to the end.
