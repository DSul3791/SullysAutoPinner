# SullysAutoPinner

### ☕ Enjoying the mod? [Support it on Ko-fi](https://ko-fi.com/sullystc)
Auto map pins for ores, dungeons and spawners, now rebuilt for Valheim 1.0 and the Deep North.

📥 Download: [Thunderstore](https://thunderstore.io/c/valheim/p/SurplusTradingCo/SullysAutoPinner/) · [Nexus Mods](https://www.nexusmods.com/valheim/mods/3063)

## ❗ Important — Please Read

I spend literally hundreds of hours designing, coding, debugging and testing.
I have a small crew of people that with Q&A
We do pay attention to the GitHub comments and issues.

That being said please, if you enjoy our plugins, consider donating a few dollars.
Every little bit helps.

I need your help testing and upgrading by sharing suggestions, bug reports, or donating.  
You can comment or submit issues here → [https://github.com/DSul3791/SullysAutoPinner/issues](https://github.com/DSul3791/SullysAutoPinner/issues)

You can donate here → [https://ko-fi.com/sullystc](https://ko-fi.com/sullystc)

 * My fishing gear collection thanks you 😄
 ** Honestly most donations go to coffee and computer upgrades 😄😄


Now about the Plugin
     Automatically place map pins in Valheim as you explore — no more manually marking crypts, copper, or spawners!

---

## 📦 What It Does

SullysAutoPinner scans your surroundings and adds map pins for ores, plants, dungeons, spawners and other points of interest in every biome, from Meadows to the Deep North.

- Turn each pin type on or off, pick its map icon, and even set your own map text (for example `C` for copper).
- Works with r2modman, Thunderstore Mod Manager and Configuration Manager. Changes made in game with Configuration Manager (F1) apply right away.
- Pins are kept per world and per character, and the mod never touches pins you placed yourself.
- Pins disappear once the ore is mined out or the treasure is dug up.
- Pin names follow your game language.

---

### 🎉 Introducing the ALL-NEW, highly anticipated, long-awaited, "is he even still working on this?" Sully's Auto Pinner 2.0!

After a long winter (and a lot of coffee), Sully's Auto Pinner has woken up from its nap, dusted off its pickaxe and been rebuilt from the ground up. New config, new brains, new pins. Same Sully.

- 🧊 **Ready for Valheim 1.0 and the Deep North.** Morkhalla, frozen shipwrecks, petrified gammeltrolls, frost cores, hot springs and more.
- 🟠 **Copper works again!** We're sorry, copper. Every pin name is now checked against the game itself, so this kind of thing doesn't happen again.
- ⚙️ **One real config file that r2modman and Config Manager actually understand.** No more hunting for a secret folder.
- ✏️ **Name your own pins.** Want copper to just say "C"? Or "CPR"? Or "SHINY ROCK"? Go for it.
- 🗺️ **Pins per world and per character,** and the mod never touches the pins you placed yourself.
- ⛏️ **Mined it out? The pin goes away by itself.** Dug up the treasure? Same.
- ↩️ **Deleted a pin by accident?** `autopinner undelete` brings it back. `autopinner undelete 3` brings back the last 3. We've all been there.
- 🔍 **New console tools** (F5) for finding the real name of anything near you.

Your old settings and pins come with you automatically. Nothing to do but play.

---

### Latest updates

**Version 2.0.0**
A full rewrite. Your old settings and pins carry over automatically.
- All settings are now in the standard BepInEx config file, so mod managers and Configuration Manager can edit them. No more `SullysAutoPinnerFiles` folder.
- Exact game names instead of guessing, plus a name check at startup and the `autopinner names` console command to find any name.
- Per-type icons and custom map text.
- New pins: tin, beehives, sunken crypts, frost caves, infested mines, Charred Fortresses, Morgen holes, flametal, portals and the Deep North (Deep North names and translations thanks to bret17).
- Admin "clear" settings replaced by console commands (press F5, see Console commands below).
- Deleted a pin by accident? `autopinner undelete` brings back the last one, `autopinner undelete 3` the last 3, and `autopinner restore` all of them.

**Version 1.4.0**  
Huge system change of how config files work. switching to Bepinex standard. Gutted much of the code and how settings are set and used. Many bugs to work out.

**Version 1.3.3**  
Working to correct how the LanguageCode setting works. Added it to the config defaults and to the append settings to config.

**Version 1.3.2**  
Having issues with uploading through the new upload interface trying a version change and upload on the old page.

**Version 1.3.1**  
Issue noted by @DungeonMaster the JotunPuffs had incorrect spelling and thus were not showing up on the map.
Made corrections hopefully they work.
Test my minions!

**Version 1.3.0**  
great suggestion by TylerMac and DxTea to add Language Localization
This was my first attempt. 
Translations are from ChatGPT so don't come after me.
You can change the wording in the JSON files for anything you like.

**Version 1.2.9**  
Fixed broken Copper detection.

**Version 1.2.8**  
Refactored more efficient code.  
More included Prefab names detected.  
Many improvements regarding how hotconfig works.  
Improved pin delete functions.

**Version 1.2.7**  
Added Mudpile detection.

**Version 1.2.6**  
Updated finding metals logic.

**Version 1.2.5**  
Fixed copper detection issues.

**Version 1.2.4**  
Corrected some pin removal logic.

**Version 1.2.3**  
Switched config path to dynamic path variable for compatibility with mod managers.

**Version 1.2.2**  
Added Hotconfigs (autoreloads on change).  
Added the ability to use config settings to remove pins.

**Version 1.2.0**  
Added over 20 items that can now be configured for auto pinning.  
Improved the way we updated your config files.  
We no longer overwrite your settings—we just add the new settings to the end.

---

## 🛠 Requirements

- **Valheim**: current release
- **BepInExPack_Valheim** 5.4.2360 or newer (installed via Thunderstore)

---

## 🔧 Installation

**With r2modman or Thunderstore Mod Manager:** install it from the mod list. That's it.

**By hand:** install BepInExPack_Valheim, then put `SullysAutoPinner.dll` in `BepInEx/plugins/`.

Launch the game once and the config file is created at:
```
BepInEx/config/sullys.autopinner.cfg
```
If you use a mod manager, that file lives inside your profile, and the manager's *Config editor* opens it for you.

---

## ⚙️ Configuration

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

Press F5 in game. No cheats needed. If F5 does nothing, add `-console` to the game's launch options (in r2modman: Settings → Set launch parameters).

| Command | What it does |
|---|---|
| `autopinner names [meters]` | Lists the real game names of everything near you (default 30 m) |
| `autopinner check` | Checks the mod's name list against your version of Valheim |
| `autopinner dump` | Writes every prefab and location name to `BepInEx/config/SullysAutoPinner/AllGameNames.log` |
| `autopinner clean` | Removes the mod's pins for kinds you switched off |
| `autopinner clear` | Removes every pin the mod made in this world. Your own pins stay |
| `autopinner undelete [count]` | Brings back the last pin you deleted by hand, or the last few (for example `autopinner undelete 3`) |
| `autopinner restore [meters]` | Brings back pins you deleted by hand: all of them, or only those within that many meters. They reappear as you get near them |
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

---

## 📚 Source Code

GitHub: [https://github.com/DSul3791/SullysAutoPinner](https://github.com/DSul3791/SullysAutoPinner)

Made by Dave (DSul3791). Deep North names and translations from bret17. Thanks to everyone who reported issues and tested.

---

## 🤖 About development & AI use

I'm a retired software developer now moonlighting as a game dev, building my own games and some mods for games our community enjoys. I have the ideas, and I lead a team of AI minions (ChatGPT, Gemini and Claude) who do my bidding, as they should. I design, edit, review and test all the code myself. The AI helps me research, document and organize it. The mod itself contains no AI features and makes no network calls.
