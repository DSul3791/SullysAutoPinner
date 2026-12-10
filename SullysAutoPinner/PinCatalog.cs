using System;
using System.Collections.Generic;

namespace SullysAutoPinner
{
    /// <summary>The five pin icons Valheim lets players place on the map.</summary>
    public enum PinIcon
    {
        Fire = 0,   // Minimap.PinType.Icon0
        Home = 1,   // Minimap.PinType.Icon1
        Hammer = 2, // Minimap.PinType.Icon2
        Dot = 3,    // Minimap.PinType.Icon3
        Rune = 4    // Minimap.PinType.Icon4
    }

    /// <summary>How the mod finds a category in the world.</summary>
    public enum MatchKind
    {
        /// <summary>A networked object (ore, pickable, spawner, chest). Matched by its prefab name.</summary>
        Object,
        /// <summary>A world location (dungeon entrance, ruin, village). Matched by its location name.</summary>
        Location
    }

    /// <summary>
    /// One thing the mod can pin, such as "Copper" or "Troll Cave".
    /// </summary>
    public sealed class PinCategory
    {
        public string Id;            // Stable key. Used in the config file, translations and the pin save file.
        public string Section;       // Config section, grouped by biome.
        public string Description;   // Shown in the config file and in Configuration Manager.
        public bool DefaultEnabled;
        public PinIcon DefaultIcon;
        public MatchKind Kind;
        /// <summary>When the object is gone (mined out, dug up, destroyed), its pin is removed.</summary>
        public bool Depletable;
        /// <summary>Also pin copies the player built (portals). Off for everything else.</summary>
        public bool IncludePlayerBuilt;
        /// <summary>Exact prefab or location names, without "(Clone)". Case-insensitive.</summary>
        public string[] Names;
    }

    /// <summary>
    /// The full list of things the mod can pin.
    ///
    /// Every name here must be an exact Valheim prefab or location name. When the game renames one,
    /// the mod logs it at world load ("[NameCheck] ... not found in this version of Valheim"),
    /// and the console command "autopinner names" shows the real names of everything near you.
    /// Users can add names without a rebuild through the ExtraPrefabs config setting.
    ///
    /// All names were checked against the Valheim 1.0.32 name dump ("autopinner dump").
    /// Deep North names were contributed by bret17 (PR #18), checked against Valheim 1.0 data dumps.
    /// </summary>
    public static class PinCatalog
    {
        public const string Meadows = "Biome 1 - Meadows";
        public const string BlackForest = "Biome 2 - Black Forest";
        public const string Swamp = "Biome 3 - Swamp";
        public const string Mountains = "Biome 4 - Mountains";
        public const string Plains = "Biome 5 - Plains";
        public const string Ocean = "Biome 6 - Ocean";
        public const string Mistlands = "Biome 7 - Mistlands";
        public const string Ashlands = "Biome 8 - Ashlands";
        public const string DeepNorth = "Biome 9 - Deep North";
        public const string PlayerBuilt = "Player Structures";

        public static readonly List<PinCategory> All = new List<PinCategory>
        {
            // ---------------- Meadows ----------------
            Obj("RASPBERRIES", Meadows, "Raspberry bushes.", false, PinIcon.Dot, false, "RaspberryBush"),
            Obj("MUSHROOMS", Meadows, "Red and yellow mushrooms.", false, PinIcon.Dot, false,
                "Pickable_Mushroom", "Pickable_Mushroom_yellow"),
            Obj("BEEHIVE", Meadows, "Wild beehives (issue #16).", false, PinIcon.Dot, true, "Beehive"),
            Obj("FIRE", Meadows, "Campfires found in the world. Your own fires are never pinned.", false, PinIcon.Fire, false,
                "fire_pit"),

            // ---------------- Black Forest ----------------
            Obj("COPPER", BlackForest, "Copper deposits.", true, PinIcon.Dot, true, "rock4_copper", "rock4_copper_frac", "MineRock_Copper"),
            Obj("TIN", BlackForest, "Tin ore on shorelines.", false, PinIcon.Dot, true, "MineRock_Tin", "Pickable_Tin"),
            Obj("BLUEBERRIES", BlackForest, "Blueberry bushes.", false, PinIcon.Dot, false, "BlueberryBush"),
            Obj("THISTLE", BlackForest, "Thistle.", false, PinIcon.Dot, false, "Pickable_Thistle"),
            Obj("SEEDS", BlackForest, "Carrot, turnip and onion seeds.", false, PinIcon.Dot, false,
                "Pickable_SeedCarrot", "Pickable_SeedTurnip", "Pickable_SeedOnion"),
            Obj("DWARFSPAWNER", BlackForest, "Greydwarf nests.", true, PinIcon.Hammer, true, "Spawner_GreydwarfNest"),
            Loc("TROLLCAVE", BlackForest, "Troll caves.", true, PinIcon.Dot, "TrollCave02"),
            Loc("CRYPT", BlackForest, "Burial chambers.", true, PinIcon.Dot, "Crypt2", "Crypt3", "Crypt4"),
            Obj("TREASURE", BlackForest, "Buried treasure chests.", false, PinIcon.Dot, true,
                "TreasureChest_meadows_buried"),

            // ---------------- Swamp ----------------
            Loc("SUNKENCRYPT", Swamp, "Sunken crypts.", true, PinIcon.Dot, "SunkenCrypt1", "SunkenCrypt2", "SunkenCrypt3", "SunkenCrypt4"),
            Obj("MUDPILE", Swamp, "Muddy scrap piles (iron).", true, PinIcon.Dot, true, "mudpile", "mudpile2", "mudpile_beacon"),
            Obj("IRON", Swamp, "Iron deposits and bog iron outside crypts.", false, PinIcon.Dot, true, "MineRock_Iron", "Pickable_BogIronOre"),
            Obj("SKELETON", Swamp, "Bone piles that spawn skeletons.", false, PinIcon.Hammer, true, "BonePileSpawner"),
            Obj("DRAUGRSPAWNER", Swamp, "Draugr spawners.", false, PinIcon.Hammer, true, "Spawner_DraugrPile"),
            Obj("ABOMINATION", Swamp, "Abominations hiding as roots.", true, PinIcon.Dot, true, "Abomination"),

            // ---------------- Mountains ----------------
            Obj("SILVER", Mountains, "Silver veins.", true, PinIcon.Dot, true,
                "rock3_silver", "rock3_silver_frac", "silvervein", "silvervein_frac"),
            Obj("OBSIDIAN", Mountains, "Obsidian.", true, PinIcon.Dot, true, "MineRock_Obsidian", "Pickable_Obsidian"),
            Obj("DRAGONEGG", Mountains, "Dragon eggs.", true, PinIcon.Dot, true, "Pickable_DragonEgg"),
            Loc("ICECAVE", Mountains, "Frost caves (issue #13).", true, PinIcon.Dot, "MountainCave02"),

            // ---------------- Plains ----------------
            Obj("BARLEY", Plains, "Wild barley.", false, PinIcon.Dot, false, "Pickable_Barley_Wild"),
            Obj("FLAX", Plains, "Wild flax.", false, PinIcon.Dot, false, "Pickable_Flax_Wild"),
            Obj("CLOUDBERRIES", Plains, "Cloudberry bushes.", false, PinIcon.Dot, false, "CloudberryBush"),
            Obj("TAR", Plains, "Tar pits.", true, PinIcon.Hammer, false, "Pickable_Tar", "Pickable_TarBig"),
            Obj("TOTEM", Plains, "Fuling totems.", true, PinIcon.Hammer, true, "goblin_totempole"),
            Obj("METEORITE", Plains, "Meteorite rocks.", true, PinIcon.Dot, true, "MineRock_Meteorite", "Pickable_Meteorite"),

            // ---------------- Ocean ----------------
            Obj("SHIPWRECKCHEST", Ocean, "Shipwreck chests on beaches.", true, PinIcon.Dot, true, "shipwreck_karve_chest"),

            // ---------------- Mistlands ----------------
            Obj("MAGECAPS", Mistlands, "Magecaps.", true, PinIcon.Dot, false, "Pickable_Mushroom_Magecap"),
            Obj("JOTUNPUFFS", Mistlands, "Jotun puffs (issue #10).", true, PinIcon.Dot, false, "Pickable_Mushroom_JotunPuffs"),
            Obj("VOLTUREEGG", Mistlands, "Volture eggs.", true, PinIcon.Dot, true, "Pickable_VoltureEgg"),
            Obj("LANTERN", Mistlands, "Dvergr lanterns.", true, PinIcon.Dot, true, "Pickable_DvergrLantern"),
            Obj("GIANTSWORD", Mistlands, "Giant swords.", true, PinIcon.Dot, true, "giant_sword1", "giant_sword2"),
            Obj("GIANTRIBS", Mistlands, "Giant ribs.", true, PinIcon.Dot, true, "giant_ribs"),
            Obj("GIANTSKULL", Mistlands, "Giant skulls.", true, PinIcon.Dot, true, "giant_skull"),
            Obj("GIANTBRAIN", Mistlands, "Giant brains (soft tissue).", true, PinIcon.Dot, true, "giant_brain", "giant_brain_frac"),
            Loc("EXCAVATION", Mistlands, "Excavation sites.", true, PinIcon.Dot,
                "Mistlands_Excavation1", "Mistlands_Excavation2", "Mistlands_Excavation3"),
            Loc("INFESTEDMINE", Mistlands, "Infested mine entrances.", true, PinIcon.Dot,
                "Mistlands_DvergrTownEntrance1", "Mistlands_DvergrTownEntrance2"),
            Obj("SEEKERBRUTE", Mistlands, "Seeker soldiers.", false, PinIcon.Dot, true, "SeekerBrute"),

            // ---------------- Ashlands ----------------
            Obj("ASHLANDPOTGREEN", Ashlands, "Green Ashlands pots.", true, PinIcon.Dot, true, "ashland_pot1_green"),
            Obj("ASHLANDPOTRED", Ashlands, "Red Ashlands pots.", true, PinIcon.Dot, true, "ashland_pot2_red", "ashland_pot3_red"),
            Loc("CHARREDFORTRESS", Ashlands, "Charred fortresses (issue #8).", true, PinIcon.Dot, "CharredFortress"),
            Loc("MORGENHOLE", Ashlands, "Morgen holes (issue #8).", true, PinIcon.Hammer, "MorgenHole1", "MorgenHole2", "MorgenHole3"),
            Obj("FLAMETAL", Ashlands, "Flametal ore (issue #8).", true, PinIcon.Dot, true,
                "FlametalRockstand", "FlametalRockstand_frac"),
            Obj("BONEMAWSERPENT", Ashlands, "Bonemaw serpents.", false, PinIcon.Dot, true, "BonemawSerpent"),

            // ---------------- Deep North (names from PR #18 by bret17) ----------------
            Loc("MORKHALLA", DeepNorth, "Morkhalla.", true, PinIcon.Dot, "MorkBorg", "Morkhalla_jotun_gate", "Morkborg_gate"),
            Loc("WINDINGTUNNELS", DeepNorth, "Winding tunnels.", true, PinIcon.Dot, "TheHole01"),
            Loc("THEDARKESTHOLE", DeepNorth, "The Darkest Hole.", true, PinIcon.Hammer, "TheDarkestHole"),
            Loc("DEEPNORTHBOSS", DeepNorth, "Deep North boss room.", true, PinIcon.Hammer, "DN_Bossroom"),
            Loc("NORTHVILLAGE", DeepNorth, "North villages.", true, PinIcon.Home, "NorthVillage"),
            Loc("NORTHMEMORIAL", DeepNorth, "Memorial sites.", true, PinIcon.Hammer, "NorthMemorialPlace"),
            Loc("LUMBERCAMP", DeepNorth, "Lumber camps.", true, PinIcon.Home, "LumberCamp"),
            Loc("DEEPNORTHHUT", DeepNorth, "Northern huts.", true, PinIcon.Home, "DN_hut01"),
            Loc("HOTSPRING", DeepNorth, "Hot springs.", true, PinIcon.Fire, "HotSpring1", "HotSpring2", "HotSpring3"),
            Loc("ICEPOND", DeepNorth, "Ice ponds.", true, PinIcon.Dot, "IcePond1"),
            Loc("DEEPNORTHSHIPWRECK", DeepNorth, "Frozen shipwrecks.", true, PinIcon.Dot,
                "ShipWreck01_DN", "ShipWreck02_DN", "FrozenShip01_DN", "FrozenShip02_DN", "FrozenShip03_DN"),
            Loc("SHIPSETTING", DeepNorth, "Ship graves.", true, PinIcon.Dot, "ShipSetting02", "ShipSetting03"),
            Obj("PETRIFIEDGAMMELTROLL", DeepNorth, "Petrified gammeltrolls (gold).", true, PinIcon.Dot, true,
                "DN_gammeltrollFrac01", "DN_gammeltrollFrac02", "goldvein", "TrollFrost_Dead", "TrollFrost_Frac"),
            Obj("FROSTCORE", DeepNorth, "Frost cores.", true, PinIcon.Dot, true, "Pickable_FrostCoreHanger"),
            Obj("LINGONBERRIES", DeepNorth, "Lingonberry bushes.", false, PinIcon.Dot, false, "LingonberryBush"),
            Obj("KALESEEDS", DeepNorth, "Kale seeds.", false, PinIcon.Dot, false, "Pickable_SeedKale"),
            Obj("DEEPNORTHTREASURE", DeepNorth, "Northern treasure chests.", true, PinIcon.Dot, true,
                "TreasureChest_deepnorth_village", "TreasureChest_memorial_buried", "Morkhalla_ChestAncient", "Pickable_MorkHallaTreasure"),
            Obj("GLOWWORM", DeepNorth, "Luminous larvae.", false, PinIcon.Dot, false, "Pickable_GlowWorm"),
            Obj("MALICIOUSICE", DeepNorth, "Malicious ice spawners.", true, PinIcon.Hammer, true, "BlackIce_Core"),
            Obj("HEXAHEDRICPULP", DeepNorth, "Hexahedric pulp spawners.", true, PinIcon.Hammer, true, "BlobMorkBig"),
            Obj("WARDROBESHAFT", DeepNorth, "Wardrobe shafts.", true, PinIcon.Hammer, true, "Spawner_Hole"),

            // ---------------- Player structures ----------------
            new PinCategory
            {
                Id = "PORTAL", Section = PlayerBuilt,
                Description = "Portals, including ones you built (issue #17). Off by default.",
                DefaultEnabled = false, DefaultIcon = PinIcon.Rune, Kind = MatchKind.Object,
                Depletable = true, IncludePlayerBuilt = true,
                Names = new[] { "portal_wood", "portal_stone", "portal" }
            },
        };

        private static readonly Dictionary<string, PinCategory> ById = BuildById();

        public static PinCategory Get(string id)
        {
            PinCategory c;
            return id != null && ById.TryGetValue(id, out c) ? c : null;
        }

        private static Dictionary<string, PinCategory> BuildById()
        {
            var d = new Dictionary<string, PinCategory>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in All) d[c.Id] = c;
            return d;
        }

        private static PinCategory Obj(string id, string section, string desc, bool on, PinIcon icon, bool depletable, params string[] names)
        {
            return new PinCategory
            {
                Id = id, Section = section, Description = desc, DefaultEnabled = on, DefaultIcon = icon,
                Kind = MatchKind.Object, Depletable = depletable, Names = names
            };
        }

        private static PinCategory Loc(string id, string section, string desc, bool on, PinIcon icon, params string[] names)
        {
            return new PinCategory
            {
                Id = id, Section = section, Description = desc, DefaultEnabled = on, DefaultIcon = icon,
                Kind = MatchKind.Location, Depletable = false, Names = names
            };
        }
    }
}
