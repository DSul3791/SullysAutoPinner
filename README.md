# SullysAutoPinner (v1.5.2 — Deep North Fork)

A fork of [DSul3791/SullysAutoPinner](https://github.com/DSul3791/SullysAutoPinner) updated for **Valheim 1.0 (Deep North)**, with existing map pin retranslation, safer pin cleanup, and bug fixes.

> **Transparency Note:** Versions `v1.5.0` through `v1.5.2` were implemented and compiled with **AI assistance**, verified against Valheim 1.0 Jötunn prefab/location data, and tested in-game on Valheim 1.0.

## What's New in This Fork (`v1.5.0` – `v1.5.2`)

- **Valheim 1.0 Deep North Support (`[DeepNorth]` config section — 25 configurable pin types):**
  - **Dungeons & Locations:** Morkhalla (`MorkBorg`, `Morkhalla_jotun_gate`), Winding Tunnels (`TheHole01`), The Darkest Hole (`TheDarkestHole`), Kall Fimbulbringer Boss Arena (`DN_Bossroom`), North Villages (`NorthVillage`), Memorial Sites (`NorthMemorialPlace`), Lumber Camps (`LumberCamp`), Northern Huts (`DN_hut01`), Hot Springs (`HotSpring1`–`3`), Ice Ponds (`IcePond1`, `IcePond_rock`), Frozen Shipwrecks (`ShipWreck01/02_DN`, `FrozenShip01`–`03_DN`), and Ship Graves (`ShipSetting02/03`).
  - **Resources, Flora & Treasure:** Petrified Gammeltrolls / Bloodgold deposits (`DN_gammeltrollFrac`, `goldvein`, `TrollFrost_Dead`, `TrollFrost_Frac`), Frostcores (`Pickable_FrostCoreHanger`), Lingonberries (`LingonberryBush`), Kale Seeds (`Pickable_SeedKale`), Northern Treasure chests (`TreasureChest_deepnorth_village`, `TreasureChest_memorial_buried`, `Morkhalla_ChestAncient`), and Luminous Larvae (`Pickable_GlowWorm`).
  - **Spawners & Creatures:** Malicious Ice (`BlackIce_Core`), Hexahedric Pulp (`BlobMorkBig`), Wardrobe Shaft (`Spawner_Hole`), live Gammeltrolls (`TrollFrost`), Hexen (`JotunWitch`), Moose (`Moose`), and Seals (`Seal`).
- **Retranslate Existing Map Pins:**
  - `[Localization] AutoUpdatePinTranslations = true` automatically translates existing mod pins on your map when loading a world or changing `LanguageCode` (preserving icon, position, and crossed-out `m_checked` state without touching custom player pins).
  - `[Admin] UpdateExistingPinTranslations` lets you force an on-demand retranslation (for example after editing a custom `.json` translation file).
  - All 8 built-in languages (`en`, `fr`, `ru`, `de`, `es`, `pl`, `zh`, `pt`) updated with Deep North labels and auto-merged into existing translation `.json` files.
- **Safe Unwanted Pin Cleanup (`ClearAllUnwantedPins`):**
  - Fixed a bug in the original mod where `ClearAllUnwantedPins` could delete manual player pins (bases, portals) and game markers (bosses, traders, beds). It now strictly removes only disabled mod pin categories.
- **Matching Accuracy, Performance & Valheim 1.0 Compatibility:**
  - Exact-match rules for creature prefabs (preventing false positives on trophies, rugs, VFX, and ragdolls) and longest-match-first ordering for substring rules.
  - Cached `ModConfig` toggle lookups instead of per-hit reflection.
  - Main-thread execution of Unity `Minimap` operations on config hot-reload.
  - Resilient reflection-based `Minimap.AddPin` invocation to avoid `MissingMethodException` across Valheim updates.

See [CHANGELOG.md](CHANGELOG.md) for the complete version-by-version breakdown.

## Installation

1. Make sure **BepInExPack_Valheim** is installed.
2. Download `SullysAutoPinner.dll` from the [Releases](https://github.com/bret17/SullysAutoPinner/releases) page.
3. Place `SullysAutoPinner.dll` in `BepInEx/plugins/SullysAutoPinner/` (or replace the existing DLL in your mod manager profile).
4. Launch Valheim and configure `BepInEx/config/sullys.autopinner.cfg` (e.g., set `LanguageCode = fr` under `[Localization]` and toggle entries under `[DeepNorth]` and `[Pins]`).

## Credits

- Original mod by [DSul3791](https://github.com/DSul3791/SullysAutoPinner).
- Valheim 1.0 Deep North update, retranslation, and bug fixes (`v1.5.0`–`v1.5.2`) maintained in this fork with AI assistance.
