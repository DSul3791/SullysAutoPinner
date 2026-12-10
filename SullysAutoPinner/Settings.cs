using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace SullysAutoPinner
{
    /// <summary>
    /// Every setting lives in the standard BepInEx config file (BepInEx/config/sullys.autopinner.cfg),
    /// so r2modman, Thunderstore Mod Manager and Configuration Manager all see and edit the same file.
    /// Changes made in Configuration Manager apply right away through SettingChanged.
    /// </summary>
    public sealed class Settings
    {
        public const string GeneralSection = "1 - General";
        public const string IconSection = "Pin Icons";
        public const string LabelSection = "Pin Labels";

        public ConfigEntry<bool> Enabled;
        public ConfigEntry<string> Language;
        public ConfigEntry<float> ScanInterval;
        public ConfigEntry<float> ScanRadius;
        public ConfigEntry<float> PinMergeDistance;
        public ConfigEntry<bool> RemoveDepletedPins;
        public ConfigEntry<string> ExtraPrefabs;
        public ConfigEntry<bool> CheckNamesOnLoad;

        public readonly Dictionary<string, ConfigEntry<bool>> CategoryEnabled =
            new Dictionary<string, ConfigEntry<bool>>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, ConfigEntry<PinIcon>> CategoryIcon =
            new Dictionary<string, ConfigEntry<PinIcon>>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, ConfigEntry<string>> CategoryLabel =
            new Dictionary<string, ConfigEntry<string>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Raised on the main thread whenever any setting changes.</summary>
        public event Action Changed;

        public Settings(ConfigFile config, ManualLogSource log)
        {
            // Bind everything first without saving after each entry, then save once.
            bool saveOnSet = config.SaveOnConfigSet;
            config.SaveOnConfigSet = false;

            Enabled = config.Bind(GeneralSection, "Enabled", true,
                "Turn automatic pinning on or off.");
            Language = config.Bind(GeneralSection, "Language", "auto",
                "Language for pin names. 'auto' follows the game's language. Built in: en, ru, fr, de, es, pl, zh, pt. " +
                "Any other code works too if you add BepInEx/config/SullysAutoPinner/translations/{code}.json.");
            ScanInterval = config.Bind(GeneralSection, "ScanInterval", 5f,
                new ConfigDescription("Seconds between scans around the player.", new AcceptableValueRange<float>(1f, 60f)));
            ScanRadius = config.Bind(GeneralSection, "ScanRadius", 150f,
                new ConfigDescription(
                    "How far around you to look, in meters. The game only loads objects within roughly 150 to 200 meters, " +
                    "so larger values do not find more.", new AcceptableValueRange<float>(20f, 300f)));
            PinMergeDistance = config.Bind(GeneralSection, "PinMergeDistance", 30f,
                new ConfigDescription(
                    "Things of the same kind closer together than this many meters share one pin. 0 pins every single one.",
                    new AcceptableValueRange<float>(0f, 200f)));
            RemoveDepletedPins = config.Bind(GeneralSection, "RemoveDepletedPins", true,
                "Remove a pin once what it points to is gone, for example a copper deposit you mined out or treasure you dug up. " +
                "Only checked when you are close enough for the area to be loaded.");
            ExtraPrefabs = config.Bind(GeneralSection, "ExtraPrefabs", "",
                "Add prefab names to a category without waiting for an update. Format: CATEGORY:PrefabName, separated by commas. " +
                "Example: COPPER:rock4_copper_new, TIN:MineRock_Tin2. Use the console command 'autopinner names' to see real names near you.");
            CheckNamesOnLoad = config.Bind("2 - Troubleshooting", "CheckNamesOnLoad", true,
                "When a world loads, check every name in the pin list against the game and log any that no longer exist.");

            foreach (var category in PinCatalog.All)
            {
                CategoryEnabled[category.Id] = config.Bind(category.Section, category.Id, category.DefaultEnabled,
                    category.Description);
                CategoryIcon[category.Id] = config.Bind(IconSection, category.Id, category.DefaultIcon,
                    "Map icon for " + category.Id + ".");
                CategoryLabel[category.Id] = config.Bind(LabelSection, category.Id, "",
                    "Text shown on the map for " + category.Id + " pins, for example a short 'C'. " +
                    "Leave empty to use the translated name. Existing pins update when you change it.");
            }

            MigrateFromV1(config, log);

            config.Save();
            config.SaveOnConfigSet = saveOnSet;

            config.SettingChanged += (s, e) => Changed?.Invoke();
            config.ConfigReloaded += (s, e) => Changed?.Invoke();
        }

        public bool IsEnabled(PinCategory category)
        {
            ConfigEntry<bool> e;
            return Enabled.Value && CategoryEnabled.TryGetValue(category.Id, out e) && e.Value;
        }

        public Minimap.PinType IconFor(PinCategory category)
        {
            ConfigEntry<PinIcon> e;
            var icon = CategoryIcon.TryGetValue(category.Id, out e) ? e.Value : category.DefaultIcon;
            return (Minimap.PinType)(int)icon;
        }

        /// <summary>The player's own map text for a category, or null to use the translated name.</summary>
        public string CustomLabel(PinCategory category)
        {
            ConfigEntry<string> e;
            if (!CategoryLabel.TryGetValue(category.Id, out e)) return null;
            var text = (e.Value ?? "").Trim();
            return text.Length > 0 ? text : null;
        }

        /// <summary>Parses ExtraPrefabs into (category, name) pairs, skipping bad entries.</summary>
        public IEnumerable<KeyValuePair<PinCategory, string>> ParseExtraPrefabs(ManualLogSource log)
        {
            var raw = ExtraPrefabs.Value ?? "";
            foreach (var part in raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var pieces = part.Split(':');
                if (pieces.Length != 2)
                {
                    log.LogWarning("ExtraPrefabs: ignoring '" + part.Trim() + "'. Use CATEGORY:PrefabName.");
                    continue;
                }
                var category = PinCatalog.Get(pieces[0].Trim());
                if (category == null)
                {
                    log.LogWarning("ExtraPrefabs: unknown category '" + pieces[0].Trim() + "'.");
                    continue;
                }
                yield return new KeyValuePair<PinCategory, string>(category, pieces[1].Trim());
            }
        }

        // v1.4 stored pin toggles under [Pins] with different key names, and a few general settings
        // under other sections. BepInEx keeps unknown entries as "orphans"; carry their values over once.
        private static readonly Dictionary<string, string> V1PinKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Abomination", "ABOMINATION" }, { "AshlandPotGreen", "ASHLANDPOTGREEN" }, { "AshlandPotRed", "ASHLANDPOTRED" },
            { "Barley", "BARLEY" }, { "BlueBerries", "BLUEBERRIES" }, { "BonemawSerpent", "BONEMAWSERPENT" },
            { "CloudBerries", "CLOUDBERRIES" }, { "Copper", "COPPER" }, { "Crypt", "CRYPT" }, { "DragonEgg", "DRAGONEGG" },
            { "DraugrSpawner", "DRAUGRSPAWNER" }, { "DwarfSpawner", "DWARFSPAWNER" }, { "Excavation", "EXCAVATION" },
            { "Fire", "FIRE" }, { "Flax", "FLAX" }, { "GiantBrain", "GIANTBRAIN" }, { "GiantRibs", "GIANTRIBS" },
            { "GiantSkull", "GIANTSKULL" }, { "GiantSword", "GIANTSWORD" }, { "Iron", "IRON" }, { "JotunPuffs", "JOTUNPUFFS" },
            { "Lantern", "LANTERN" }, { "MageCaps", "MAGECAPS" }, { "Meteorite", "METEORITE" }, { "Mudpile", "MUDPILE" },
            { "Mushrooms", "MUSHROOMS" }, { "Obsidian", "OBSIDIAN" }, { "RaspBerries", "RASPBERRIES" }, { "Seeds", "SEEDS" },
            { "SeekerBrute", "SEEKERBRUTE" }, { "ShipwreckChest", "SHIPWRECKCHEST" }, { "Silver", "SILVER" },
            { "Skeleton", "SKELETON" }, { "Thistle", "THISTLE" }, { "Tin", "TIN" }, { "Totem", "TOTEM" },
            { "Treasure", "TREASURE" }, { "TrollCave", "TROLLCAVE" }, { "VoltureEgg", "VOLTUREEGG" }, { "YPCones", "YPCONES" },
        };

        private void MigrateFromV1(ConfigFile config, ManualLogSource log)
        {
            Dictionary<ConfigDefinition, string> orphans;
            try
            {
                orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                    ?.GetValue(config, null)
                    as Dictionary<ConfigDefinition, string>;
            }
            catch (Exception ex)
            {
                log.LogDebug("Could not read old config entries: " + ex.Message);
                return;
            }
            if (orphans == null || orphans.Count == 0) return;

            int moved = 0;
            foreach (var pair in new List<KeyValuePair<ConfigDefinition, string>>(orphans))
            {
                string section = pair.Key.Section, key = pair.Key.Key, value = pair.Value;
                bool handled = true;

                string id;
                ConfigEntry<bool> toggle;
                if (section == "Pins" && V1PinKeys.TryGetValue(key, out id) && CategoryEnabled.TryGetValue(id, out toggle))
                    toggle.SetSerializedValue(value);
                else if (section == "Pins" && key == "PinMergeDistance") PinMergeDistance.SetSerializedValue(value);
                else if (section == "Scanning" && key == "ScanRadius") ScanRadius.SetSerializedValue(value);
                else if (section == "Scanning" && key == "ScanInterval") ScanInterval.SetSerializedValue(value);
                else if (section == "Localization" && key == "LanguageCode")
                {
                    // v1 defaulted to "en". Only keep a language the player picked on purpose; otherwise follow the game.
                    if (!string.Equals(value.Trim(), "en", StringComparison.OrdinalIgnoreCase)) Language.SetSerializedValue(value);
                }
                else if (section == "Pins" || section == "Scanning" || section == "Localization" || section == "Admin" ||
                         section == "Persistence" || section == "Debug" || section == "Fallback")
                    { /* v1 setting with no v2 equivalent: drop it */ }
                else handled = false;

                if (handled)
                {
                    orphans.Remove(pair.Key);
                    moved++;
                }
            }

            if (moved > 0)
                log.LogInfo("Moved " + moved + " settings from the v1 config layout to v2. Your old choices were kept where they still apply.");
        }
    }
}
