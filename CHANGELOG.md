# Changelog

> **Note:** Versions `v1.5.0` through `v1.5.2` (Valheim 1.0 Deep North support, existing pin retranslation, and bug fixes) were developed and compiled with AI assistance, and tested in-game on Valheim 1.0.

## v1.5.2 — Safe Unwanted Pin Cleanup
- **Fixed `RemoveUnwantedPins` safety bug (`PinManager.cs`)**: Previously, enabling `ClearAllUnwantedPins` removed every map pin whose name did not match an active mod label, which could delete manual player pins (bases, portals, custom markers) as well as boss/trader/bed markers. It now only removes saved player-icon pins (`Icon0`–`Icon4`) that resolve to a disabled mod category (in any supported language), preserving all manual and game markers.
- **Cold-start admin triggers (`SullysAutoPinner.cs`)**: `ClearAllUnwantedPins` and `ClearAllMapPinsAndHistory` now also execute reliably when enabled in the config file before launching the game (not only on hot-reload).

## v1.5.1 — Retranslate Existing Map Pins & Thread Safety
- **Automatic & on-demand retranslation of existing pins (`PinManager.cs`, `LocalizationManager.cs`, `ModConfig.cs`)**:
  - Added reverse translation lookup across all 8 built-in languages (`en`, `fr`, `ru`, `de`, `es`, `pl`, `zh`, `pt`), canonical keys, and custom `.json` translation files.
  - Existing mod pins on the map are updated to the active `LanguageCode` while preserving position, icon type, save flag, and checked/crossed-out (`m_checked`) state. Manual player pins are never modified.
  - Added `[Localization] AutoUpdatePinTranslations` (default: `true`) to automatically update pin labels on world load or language change.
  - Added `[Admin] UpdateExistingPinTranslations` (default: `false`) as a one-time trigger to force retranslation (for example after editing a `.json` translation file).
- **Main-thread config reload execution (`SullysAutoPinner.cs`)**: Deferred Unity `Minimap` operations triggered by `ConfigWatcher` onto Unity's main thread inside `Update()` to prevent cross-thread exceptions during hot-reloads.

## v1.5.0 — Valheim 1.0 Deep North Support
- **Added 25 Deep North pin types (`[DeepNorth]` config section in `ModConfig.cs`, `SullysAutoPinner.cs`)**, verified against Valheim 1.0 internal prefab and location names:
  - **Dungeons & Locations**: `Morkhalla` (`MorkBorg`, `Morkhalla_jotun_gate`), `WindingTunnels` (`TheHole01`), `TheDarkestHole` (`TheDarkestHole`), `DeepNorthBoss` (`DN_Bossroom`), `NorthVillage` (`NorthVillage`), `NorthMemorial` (`NorthMemorialPlace`), `LumberCamp` (`LumberCamp`), `DeepNorthHut` (`DN_hut01`), `HotSpring` (`HotSpring1`–`3`), `IcePond` (`IcePond1`, `IcePond_rock`), `DeepNorthShipwreck` (`ShipWreck01_DN`/`02_DN`, `FrozenShip01_DN`–`03_DN`), `ShipSetting` (`ShipSetting02`/`03`).
  - **Resources, Flora & Treasure**: `PetrifiedGammeltroll` (`DN_gammeltrollFrac`, `goldvein`, `TrollFrost_Dead`, `TrollFrost_Frac`), `FrostCore` (`Pickable_FrostCoreHanger`), `Lingonberries` (`LingonberryBush`), `KaleSeeds` (`Pickable_SeedKale`), `DeepNorthTreasure` (`TreasureChest_deepnorth_village`, `TreasureChest_memorial_buried`, `Morkhalla_ChestAncient`), `GlowWorm` (`Pickable_GlowWorm`).
  - **Spawners & Creatures**: `MaliciousIce` (`BlackIce_Core`), `HexahedricPulp` (`BlobMorkBig`), `WardrobeShaft` (`Spawner_Hole`), `Gammeltroll` (`TrollFrost`), `Hexen` (`JotunWitch`), `Moose` (`Moose`, `Moose_calf`), `Seal` (`Seal`, `Seal_Pup`).
- **Exact-match & longest-match prefab rules (`SullysAutoPinner.cs`)**:
  - Added `ExactPrefabToSettingInfo` for creature prefabs (`TrollFrost`, `JotunWitch`, `Moose`, `Seal`) to avoid false positives on trophies, rugs, VFX, projectiles, or ragdolls.
  - Sorted substring rules by length descending so specific prefabs (e.g. `treasurechest_deepnorth_village`, `trollfrost_dead`) always match before generic ones.
  - Cached `ModConfig` boolean toggle lookups instead of using reflection on every collider hit.
  - Expanded `fallbackExcludes` with common Deep North terrain/tree/snow prefabs.
- **Valheim 1.0 `Minimap.AddPin` compatibility (`PinManager.cs`)**: Added cached reflection invocation (`InvokeAddPin`) that adapts to additional optional parameters on `Minimap.AddPin`, avoiding `MissingMethodException` across game updates.
- **Localization updates (`LocalizationManager.cs`)**:
  - Added full translations for all 25 Deep North entries across all 8 languages (`en`, `fr`, `ru`, `de`, `es`, `pl`, `zh`, `pt`).
  - Merged missing translation keys automatically into existing `.json` files on startup without overwriting user customizations.
  - Fixed the `JOTUNPUFFS` / `JOTUNNPUFFS` key mismatch.
