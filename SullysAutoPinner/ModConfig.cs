// Updated ModConfig.cs for SullysAutoPinner v1.5.1 (Deep North + Pin Retranslation)

using BepInEx.Configuration;
using BepInEx.Logging;

namespace SullysAutoPinner
{
    public class ModConfig
    {
        private readonly ManualLogSource _logger;

        // Core
        public ConfigEntry<string> PreferredLanguage;
        public ConfigEntry<bool> AutoUpdatePinTranslations;
        public ConfigEntry<float> ScanRadius;
        public ConfigEntry<float> ScanInterval;
        public ConfigEntry<float> SaveInterval;
        public ConfigEntry<float> PinMergeDistance;
        public ConfigEntry<bool> EnablePinSaving;
        public ConfigEntry<bool> EnablePrefabLogging;

        // One-time flags
        public ConfigEntry<bool> ClearAllMapPinsAndHistory;
        public ConfigEntry<bool> ClearAllUnwantedPins;
        public ConfigEntry<bool> ClearNearbyFallbackPinsOnNextScan;
        public ConfigEntry<bool> UpdateExistingPinTranslations;

        // Detection toggles
        public ConfigEntry<bool> ShowUnmappedPrefabs;

        // Pin toggles
        public ConfigEntry<bool> Abomination;
        public ConfigEntry<bool> AshlandPotGreen;
        public ConfigEntry<bool> AshlandPotRed;
        public ConfigEntry<bool> Barley;
        public ConfigEntry<bool> BlueBerries;
        public ConfigEntry<bool> BonemawSerpent;
        public ConfigEntry<bool> CloudBerries;
        public ConfigEntry<bool> Copper;
        public ConfigEntry<bool> Crypt;
        public ConfigEntry<bool> DragonEgg;
        public ConfigEntry<bool> DraugrSpawner;
        public ConfigEntry<bool> DvergerThings;
        public ConfigEntry<bool> DwarfSpawner;
        public ConfigEntry<bool> Excavation;
        public ConfigEntry<bool> Fire;
        public ConfigEntry<bool> Flax;
        public ConfigEntry<bool> GiantBrain;
        public ConfigEntry<bool> GiantRibs;
        public ConfigEntry<bool> GiantSkull;
        public ConfigEntry<bool> GiantSword;
        public ConfigEntry<bool> Iron;
        public ConfigEntry<bool> JotunPuffs;
        public ConfigEntry<bool> Lantern;
        public ConfigEntry<bool> MageCaps;
        public ConfigEntry<bool> Marker;
        public ConfigEntry<bool> Meteorite;
        public ConfigEntry<bool> MistlandsGiants;
        public ConfigEntry<bool> MistlandsSwords;
        public ConfigEntry<bool> Mudpile;
        public ConfigEntry<bool> Mushrooms;
        public ConfigEntry<bool> Obsidian;
        public ConfigEntry<bool> Onion;
        public ConfigEntry<bool> PickableSmokePuff;
        public ConfigEntry<bool> RaspBerries;
        public ConfigEntry<bool> Seeds;
        public ConfigEntry<bool> SeekerBrute;
        public ConfigEntry<bool> ShipwreckChest;
        public ConfigEntry<bool> Silver;
        public ConfigEntry<bool> Skeleton;
        public ConfigEntry<bool> SmokePuffs;
        public ConfigEntry<bool> Tar;
        public ConfigEntry<bool> Thistle;
        public ConfigEntry<bool> Tin;
        public ConfigEntry<bool> Totem;
        public ConfigEntry<bool> Treasure;
        public ConfigEntry<bool> TrollCave;
        public ConfigEntry<bool> Turnip;
        public ConfigEntry<bool> VoltureEgg;
        public ConfigEntry<bool> YPCones;

        // Deep North pin toggles
        public ConfigEntry<bool> Morkhalla;
        public ConfigEntry<bool> WindingTunnels;
        public ConfigEntry<bool> TheDarkestHole;
        public ConfigEntry<bool> DeepNorthBoss;
        public ConfigEntry<bool> NorthVillage;
        public ConfigEntry<bool> NorthMemorial;
        public ConfigEntry<bool> LumberCamp;
        public ConfigEntry<bool> DeepNorthHut;
        public ConfigEntry<bool> HotSpring;
        public ConfigEntry<bool> IcePond;
        public ConfigEntry<bool> DeepNorthShipwreck;
        public ConfigEntry<bool> ShipSetting;
        public ConfigEntry<bool> PetrifiedGammeltroll;
        public ConfigEntry<bool> FrostCore;
        public ConfigEntry<bool> Lingonberries;
        public ConfigEntry<bool> KaleSeeds;
        public ConfigEntry<bool> DeepNorthTreasure;
        public ConfigEntry<bool> GlowWorm;
        public ConfigEntry<bool> MaliciousIce;
        public ConfigEntry<bool> HexahedricPulp;
        public ConfigEntry<bool> WardrobeShaft;
        public ConfigEntry<bool> Gammeltroll;
        public ConfigEntry<bool> Hexen;
        public ConfigEntry<bool> Moose;
        public ConfigEntry<bool> Seal;

        public ModConfig(ConfigFile config, ManualLogSource logger)
        {
            _logger = logger;

            // Core
            PreferredLanguage = config.Bind("Localization", "LanguageCode", "en", "Language code for localization (en, fr, ru, etc).");
            AutoUpdatePinTranslations = config.Bind("Localization", "AutoUpdatePinTranslations", true, "Automatically update translations of existing mod pins on the map when loading a world or changing language.");
            ScanRadius = config.Bind("Scanning", "ScanRadius", 300f, "Radius (in meters) to scan for prefabs.");
            ScanInterval = config.Bind("Scanning", "ScanInterval", 12f, "Time (in seconds) between environment scans.");
            SaveInterval = config.Bind("Persistence", "SaveInterval", 120f, "How often to save pins to disk (in seconds).");
            PinMergeDistance = config.Bind("Pins", "PinMergeDistance", 50f, "Distance (in meters) at which duplicate pins are merged.");
            EnablePinSaving = config.Bind("Persistence", "EnablePinSaving", true, "Enable saving of detected pins.");
            EnablePrefabLogging = config.Bind("Debug", "EnablePrefabLogging", false, "Enable logging of prefab names and hierarchy for debugging.");

            // One-time flags
            ClearAllMapPinsAndHistory = config.Bind("Admin", "ClearAllMapPinsAndHistory", false, "Clear all pins and reset history file on next run.");
            ClearAllUnwantedPins = config.Bind("Admin", "ClearAllUnwantedPins", false, "Clear only pins that do not match active settings.");
            ClearNearbyFallbackPinsOnNextScan = config.Bind("Admin", "ClearNearbyFallbackPinsOnNextScan", false, "Remove fallback pins near the player on next scan.");
            UpdateExistingPinTranslations = config.Bind("Admin", "UpdateExistingPinTranslations", false, "One-time trigger: update translations of all existing mod pins on the map now.");

            // Behavior
            ShowUnmappedPrefabs = config.Bind("Fallback", "ShowUnmappedPrefabs", false, "Create pins for unknown prefabs using prefab name.");

            // Pins
            Mushrooms = config.Bind("Pins", "Mushrooms", false, "");
            RaspBerries = config.Bind("Pins", "RaspBerries", false, "");
            BlueBerries = config.Bind("Pins", "BlueBerries", false, "");
            Seeds = config.Bind("Pins", "Seeds", false, "");
            Thistle = config.Bind("Pins", "Thistle", false, "");
            CloudBerries = config.Bind("Pins", "CloudBerries", false, "");
            Copper = config.Bind("Pins", "Copper", true, "");
            Tin = config.Bind("Pins", "Tin", false, "");
            Skeleton = config.Bind("Pins", "Skeleton", false, "");
            DwarfSpawner = config.Bind("Pins", "DwarfSpawner", true, "");
            TrollCave = config.Bind("Pins", "TrollCave", true, "");
            Crypt = config.Bind("Pins", "Crypt", true, "");
            Totem = config.Bind("Pins", "Totem", true, "");
            Fire = config.Bind("Pins", "Fire", true, "");
            DraugrSpawner = config.Bind("Pins", "DraugrSpawner", false, "");
            Treasure = config.Bind("Pins", "Treasure", false, "");
            Barley = config.Bind("Pins", "Barley", false, "");
            Flax = config.Bind("Pins", "Flax", false, "");
            Tar = config.Bind("Pins", "Tar", true, "");
            DragonEgg = config.Bind("Pins", "DragonEgg", true, "");
            VoltureEgg = config.Bind("Pins", "VoltureEgg", true, "");
            SmokePuffs = config.Bind("Pins", "SmokePuffs", false, "");
            MageCaps = config.Bind("Pins", "MageCaps", true, "");
            YPCones = config.Bind("Pins", "YPCones", true, "");
            JotunPuffs = config.Bind("Pins", "JotunPuffs", true, "");
            Iron = config.Bind("Pins", "Iron", true, "");
            Mudpile = config.Bind("Pins", "Mudpile", true, "");
            Abomination = config.Bind("Pins", "Abomination", true, "");
            Meteorite = config.Bind("Pins", "Meteorite", true, "");
            Obsidian = config.Bind("Pins", "Obsidian", true, "");
            Silver = config.Bind("Pins", "Silver", true, "");
            MistlandsGiants = config.Bind("Pins", "MistlandsGiants", true, "");
            MistlandsSwords = config.Bind("Pins", "MistlandsSwords", true, "");
            DvergerThings = config.Bind("Pins", "DvergerThings", true, "");
            BonemawSerpent = config.Bind("Pins", "BonemawSerpent", true, "");
            GiantSword = config.Bind("Pins", "GiantSword", true, "");
            GiantRibs = config.Bind("Pins", "GiantRibs", true, "");
            GiantSkull = config.Bind("Pins", "GiantSkull", true, "");
            GiantBrain = config.Bind("Pins", "GiantBrain", true, "");
            Lantern = config.Bind("Pins", "Lantern", true, "");
            Excavation = config.Bind("Pins", "Excavation", true, "");
            AshlandPotGreen = config.Bind("Pins", "AshlandPotGreen", true, "");
            AshlandPotRed = config.Bind("Pins", "AshlandPotRed", true, "");
            ShipwreckChest = config.Bind("Pins", "ShipwreckChest", true, "");
            SeekerBrute = config.Bind("Pins", "SeekerBrute", true, "");
            Marker = config.Bind("Pins", "Marker", true, "");

            // Deep North Pins
            Morkhalla = config.Bind("DeepNorth", "Morkhalla", true, "Pin Morkhalla dungeons (MorkBorg / Gates of Morkhalla).");
            WindingTunnels = config.Bind("DeepNorth", "WindingTunnels", true, "Pin Winding Tunnels dungeons (TheHole01).");
            TheDarkestHole = config.Bind("DeepNorth", "TheDarkestHole", true, "Pin The Darkest Hole unique dungeon.");
            DeepNorthBoss = config.Bind("DeepNorth", "DeepNorthBoss", true, "Pin Kall Fimbulbringer boss arena (DN_Bossroom).");
            NorthVillage = config.Bind("DeepNorth", "NorthVillage", true, "Pin abandoned Deep North villages.");
            NorthMemorial = config.Bind("DeepNorth", "NorthMemorial", true, "Pin Deep North memorial sites.");
            LumberCamp = config.Bind("DeepNorth", "LumberCamp", true, "Pin Deep North lumber camps.");
            DeepNorthHut = config.Bind("DeepNorth", "DeepNorthHut", false, "Pin small Deep North huts.");
            HotSpring = config.Bind("DeepNorth", "HotSpring", true, "Pin Deep North hot springs.");
            IcePond = config.Bind("DeepNorth", "IcePond", false, "Pin frozen ice ponds and ice deposits.");
            DeepNorthShipwreck = config.Bind("DeepNorth", "DeepNorthShipwreck", true, "Pin Deep North shipwrecks and frozen ships.");
            ShipSetting = config.Bind("DeepNorth", "ShipSetting", false, "Pin stone ship graves (ShipSetting).");
            PetrifiedGammeltroll = config.Bind("DeepNorth", "PetrifiedGammeltroll", true, "Pin petrified Gammeltrolls / Bloodgold deposits.");
            FrostCore = config.Bind("DeepNorth", "FrostCore", true, "Pin Frostcore hangers.");
            Lingonberries = config.Bind("DeepNorth", "Lingonberries", true, "Pin wild Lingonberry bushes.");
            KaleSeeds = config.Bind("DeepNorth", "KaleSeeds", true, "Pin wild Kale seed plants.");
            DeepNorthTreasure = config.Bind("DeepNorth", "DeepNorthTreasure", true, "Pin Deep North village, memorial, and ancient chests.");
            GlowWorm = config.Bind("DeepNorth", "GlowWorm", false, "Pin Luminous Larva (GlowWorm) pickables.");
            MaliciousIce = config.Bind("DeepNorth", "MaliciousIce", true, "Pin Malicious Ice spawners (BlackIce_Core).");
            HexahedricPulp = config.Bind("DeepNorth", "HexahedricPulp", true, "Pin Hexahedric Pulp spawners (BlobMorkBig).");
            WardrobeShaft = config.Bind("DeepNorth", "WardrobeShaft", true, "Pin Wardrobe Shaft spawners (Spawner_Hole).");
            Gammeltroll = config.Bind("DeepNorth", "Gammeltroll", true, "Pin live Gammeltrolls (TrollFrost).");
            Hexen = config.Bind("DeepNorth", "Hexen", false, "Pin Hexen witches (JotunWitch).");
            Moose = config.Bind("DeepNorth", "Moose", false, "Pin wild Moose.");
            Seal = config.Bind("DeepNorth", "Seal", false, "Pin wild Seals.");
        }
    }
}
