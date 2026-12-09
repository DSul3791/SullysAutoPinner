// FULL VERSION WITH TRANSLATIONS INCLUDED DIRECTLY

using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using SimpleJSON;

public class LocalizationManager
{
    private readonly Dictionary<string, string> _translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _reverseLookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _missingKeys = new HashSet<string>();
    private readonly ManualLogSource _logger;
    private readonly string _langCode;
    private readonly string _translationsFolder;
    private const string FallbackLang = "en";

    public LocalizationManager(ManualLogSource logger, string langCode)
    {
        _logger = logger;
        _langCode = string.IsNullOrWhiteSpace(langCode) ? FallbackLang : langCode.ToLowerInvariant();
        _currentLanguage = _langCode;
        _translationsFolder = Path.Combine(Paths.ConfigPath, "SullysAutoPinnerFiles", "Translations");

        BuildReverseLookup();
        LoadBuiltInDefaults(FallbackLang);
        LoadTranslations(FallbackLang);
        if (_langCode != FallbackLang)
        {
            LoadBuiltInDefaults(_langCode);
            LoadTranslations(_langCode);
        }
    }

    private string _currentLanguage = "";

    public string CurrentLanguage => _currentLanguage;

    public bool Reload(string newLanguageCode)
    {
        string normalized = string.IsNullOrWhiteSpace(newLanguageCode) ? FallbackLang : newLanguageCode.ToLowerInvariant();
        bool languageChanged = !_currentLanguage.Equals(normalized, StringComparison.OrdinalIgnoreCase);

        _currentLanguage = normalized;
        _translations.Clear();
        BuildReverseLookup();
        LoadBuiltInDefaults(FallbackLang);
        LoadTranslations(FallbackLang);
        if (!normalized.Equals(FallbackLang, StringComparison.OrdinalIgnoreCase))
        {
            LoadBuiltInDefaults(normalized);
            LoadTranslations(normalized);
        }

        return languageChanged;
    }

    private void BuildReverseLookup()
    {
        _reverseLookup.Clear();

        foreach (var langPair in GetDefaultTranslations())
        {
            foreach (var kv in langPair.Value)
            {
                string canonicalKey = NormalizeCanonicalKey(kv.Key);
                _reverseLookup[canonicalKey] = canonicalKey;
                if (!string.IsNullOrWhiteSpace(kv.Value))
                    _reverseLookup[kv.Value.Trim()] = canonicalKey;
            }
        }

        try
        {
            if (Directory.Exists(_translationsFolder))
            {
                foreach (string file in Directory.GetFiles(_translationsFolder, "*.json"))
                {
                    try
                    {
                        var parsed = JSON.Parse(File.ReadAllText(file));
                        if (parsed == null || !parsed.IsObject) continue;

                        foreach (var kv in parsed.AsObject)
                        {
                            string canonicalKey = NormalizeCanonicalKey(kv.Key);
                            string value = kv.Value.Value;
                            _reverseLookup[canonicalKey] = canonicalKey;
                            if (!string.IsNullOrWhiteSpace(value))
                                _reverseLookup[value.Trim()] = canonicalKey;
                        }
                    }
                    catch
                    {
                        // Ignore malformed user translation file during reverse indexing
                    }
                }
            }
        }
        catch
        {
            // Ignore directory read errors
        }
    }

    private static string NormalizeCanonicalKey(string key)
    {
        string upper = key.Trim().ToUpperInvariant();
        if (upper == "JOTUNNPUFFS")
            return "JOTUNPUFFS";
        return upper;
    }

    public bool TryResolveCanonicalKey(string pinLabel, out string canonicalKey)
    {
        canonicalKey = null;
        if (string.IsNullOrWhiteSpace(pinLabel))
            return false;

        return _reverseLookup.TryGetValue(pinLabel.Trim(), out canonicalKey);
    }

    private void LoadBuiltInDefaults(string lang)
    {
        var defaults = GetDefaultTranslations();
        if (defaults.TryGetValue(lang, out var dict))
        {
            foreach (var kv in dict)
                _translations[kv.Key.ToUpperInvariant()] = kv.Value;
        }
    }

    private void LoadTranslations(string lang)
    {
        try
        {
            string filePath = Path.Combine(_translationsFolder, $"{lang}.json");
            if (!File.Exists(filePath))
            {
                _logger.LogWarning($"[LocalizationManager] Translation file not found: {filePath}");
                return;
            }

            string json = File.ReadAllText(filePath);
            var parsed = JSON.Parse(json);

            if (parsed == null || !parsed.IsObject)
            {
                _logger.LogWarning($"[LocalizationManager] Failed to parse {filePath}");
                return;
            }

            foreach (var kv in parsed.AsObject)
                _translations[kv.Key.ToUpperInvariant()] = kv.Value.Value;

            _logger.LogWarning($"[LocalizationManager] Loaded {parsed.Count} entries from {lang}.json");
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"[LocalizationManager] Error loading {lang}.json: {ex.Message}");
        }
    }

    public string GetLabel(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return key;

        if (_translations.TryGetValue(key.ToUpperInvariant(), out var localized))
            return localized;

        if (_missingKeys.Add(key))
            _logger.LogWarning($"[LocalizationManager] Missing translation for label: {key}");

        return key;
    }

    public static void EnsureBaseLanguageFiles(ManualLogSource logger)
    {
        var folder = Path.Combine(Paths.ConfigPath, "SullysAutoPinnerFiles", "Translations");
        Directory.CreateDirectory(folder);

        var translations = GetDefaultTranslations();

        foreach (var pair in translations)
        {
            string lang = pair.Key;
            string path = Path.Combine(folder, lang + ".json");

            try
            {
                if (File.Exists(path))
                {
                    string existingJson = File.ReadAllText(path);
                    var parsed = JSON.Parse(existingJson);
                    if (parsed != null && parsed.IsObject)
                    {
                        var existingObj = parsed.AsObject;
                        bool updated = false;
                        foreach (var kv in pair.Value)
                        {
                            if (!existingObj.HasKey(kv.Key))
                            {
                                existingObj[kv.Key] = kv.Value;
                                updated = true;
                            }
                        }

                        if (updated)
                        {
                            File.WriteAllText(path, existingObj.ToString(2));
                            logger.LogWarning($"[LocalizationManager] Updated translation file with new keys: {lang}.json");
                        }
                    }
                    continue;
                }

                var root = new JSONObject();
                foreach (var kv in pair.Value)
                    root[kv.Key] = kv.Value;

                File.WriteAllText(path, root.ToString(2));
                logger.LogWarning($"[LocalizationManager] Created default translation file: {lang}.json");
            }
            catch (Exception ex)
            {
                logger.LogWarning($"[LocalizationManager] Failed to write {lang}.json: {ex.Message}");
            }
        }
    }

    private static Dictionary<string, Dictionary<string, string>> GetDefaultTranslations()
    {
        return new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = LocalizationTranslations.EN,
            ["ru"] = LocalizationTranslations.RU,
            ["fr"] = LocalizationTranslations.FR,
            ["de"] = LocalizationTranslations.DE,
            ["es"] = LocalizationTranslations.ES,
            ["pl"] = LocalizationTranslations.PL,
            ["zh"] = LocalizationTranslations.ZH,
            ["pt"] = LocalizationTranslations.PT,
        };
    }
}

// Re-initialize your dictionaries here using proper syntax, e.g.:
public static class LocalizationTranslations
{
    public static readonly Dictionary<string, string> EN = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Abomination",
        ["CRYPT"] = "Crypt",
        ["DRAUGRSPAWNER"] = "Draugr Spawner",
        ["DVERGERTHINGS"] = "Dvergr Remains",
        ["DWARFSPAWNER"] = "Greydwarf Nest",
        ["FIRE"] = "Campfire",
        ["FLAX"] = "Flax",
        ["IRON"] = "Iron",
        ["MUDPILE"] = "Mudpile",
        ["METEORITE"] = "Meteorite",
        ["MAGECAPS"] = "Magecaps",
        ["MARKER"] = "Marker",
        ["MUSHROOMS"] = "Mushrooms",
        ["OBSIDIAN"] = "Obsidian",
        ["SEEDS"] = "Seeds",
        ["SILVER"] = "Silver",
        ["SKELETON"] = "Skeleton",
        ["SMOKEPUFFS"] = "Smoke Puffs",
        ["TAR"] = "Tar Pit",
        ["THISTLE"] = "Thistle",
        ["TOTEM"] = "Fuling Totem",
        ["TROLLCAVE"] = "Troll Cave",
        ["TREASURE"] = "Buried Treasure",
        ["VOLTUREEGG"] = "Vulture Egg",
        ["YPCONES"] = "Yggdrasil Pine Cones",
        ["JOTUNNPUFFS"] = "Jotunn Puffs",
        ["RASPBERRIES"] = "Raspberries",
        ["BLUEBERRIES"] = "Blueberries",
        ["CLOUDBERRIES"] = "Cloudberries",
        ["BARLEY"] = "Barley",
        ["CLOTH"] = "Cloth",
        ["SHIPWRECKCHEST"] = "Shipwreck Chest",
        ["GIANTSWORD"] = "Giant Sword",
        ["GIANTRIBS"] = "Giant Ribs",
        ["GIANTSKULL"] = "Giant Skull",
        ["GIANTBRAIN"] = "Giant Brain",
        ["EXCAVATION"] = "Excavation Site",
        ["LANTERN"] = "Lantern",
        ["ASHLANDPOTGREEN"] = "Ashland Pot (Green)",
        ["ASHLANDPOTRED"] = "Ashland Pot (Red)",
        ["SEEKERBRUTE"] = "Seeker Brute",
        ["BONEMAWSERPENT"] = "Bonemaw Serpent",
        ["COPPER"] = "Copper",
        ["DRAGONEGG"] = "Dragon Egg",
        ["JOTUNPUFFS"] = "Jotun Puffs",
        ["MORKHALLA"] = "Morkhalla",
        ["WINDINGTUNNELS"] = "Winding Tunnels",
        ["THEDARKESTHOLE"] = "The Darkest Hole",
        ["DEEPNORTHBOSS"] = "Kall Fimbulbringer",
        ["NORTHVILLAGE"] = "North Village",
        ["NORTHMEMORIAL"] = "Memorial Site",
        ["LUMBERCAMP"] = "Lumber Camp",
        ["DEEPNORTHHUT"] = "Northern Hut",
        ["HOTSPRING"] = "Hot Spring",
        ["ICEPOND"] = "Ice Pond",
        ["DEEPNORTHSHIPWRECK"] = "Frozen Shipwreck",
        ["SHIPSETTING"] = "Ship Grave",
        ["PETRIFIEDGAMMELTROLL"] = "Petrified Gammeltroll",
        ["FROSTCORE"] = "Frostcore",
        ["LINGONBERRIES"] = "Lingonberries",
        ["KALESEEDS"] = "Kale Seeds",
        ["DEEPNORTHTREASURE"] = "Northern Treasure",
        ["GLOWWORM"] = "Luminous Larva",
        ["MALICIOUSICE"] = "Malicious Ice",
        ["HEXAHEDRICPULP"] = "Hexahedric Pulp",
        ["WARDROBESHAFT"] = "Wardrobe Shaft",
        ["GAMMELTROLL"] = "Gammeltroll",
        ["HEXEN"] = "Hexen",
        ["MOOSE"] = "Moose",
        ["SEAL"] = "Seal"
    };
    public static readonly Dictionary<string, string> RU = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Мерзость",
        ["CRYPT"] = "Крипта",
        ["DRAUGRSPAWNER"] = "Портал драугров",
        ["DVERGERTHINGS"] = "Останки двергров",
        ["DWARFSPAWNER"] = "Гнездо серого карлика",
        ["FIRE"] = "Костер",
        ["FLAX"] = "Лён",
        ["IRON"] = "Железо",
        ["MUDPILE"] = "Грязевая куча",
        ["METEORITE"] = "Метеорит",
        ["MAGECAPS"] = "Волшебные шляпки",
        ["MARKER"] = "Маркер",
        ["MUSHROOMS"] = "Грибы",
        ["OBSIDIAN"] = "Обсидиан",
        ["SEEDS"] = "Семена",
        ["SILVER"] = "Серебро",
        ["SKELETON"] = "Скелет",
        ["SMOKEPUFFS"] = "Клубы дыма",
        ["TAR"] = "Смоляная яма",
        ["THISTLE"] = "Чертополох",
        ["TOTEM"] = "Тотем фулингов",
        ["TROLLCAVE"] = "Пещера тролля",
        ["TREASURE"] = "Сокровище",
        ["VOLTUREEGG"] = "Яйцо стервятника",
        ["YPCONES"] = "Шишки Иггдрасиля",
        ["JOTUNNPUFFS"] = "Пух Йотуна",
        ["RASPBERRIES"] = "Малина",
        ["BLUEBERRIES"] = "Черника",
        ["CLOUDBERRIES"] = "Морошка",
        ["BARLEY"] = "Ячмень",
        ["CLOTH"] = "Ткань",
        ["SHIPWRECKCHEST"] = "Сундук кораблекрушения",
        ["GIANTSWORD"] = "Меч великана",
        ["GIANTRIBS"] = "Рёбра великана",
        ["GIANTSKULL"] = "Череп великана",
        ["GIANTBRAIN"] = "Мозг великана",
        ["EXCAVATION"] = "Место раскопок",
        ["LANTERN"] = "Фонарь",
        ["ASHLANDPOTGREEN"] = "Пот Зелёный",
        ["ASHLANDPOTRED"] = "Пот Красный",
        ["SEEKERBRUTE"] = "Ищущий Враг",
        ["BONEMAWSERPENT"] = "Костеглот",
        ["COPPER"] = "Медь",
        ["DRAGONEGG"] = "Яйцо дракона",
        ["JOTUNPUFFS"] = "Пух Йотуна",
        ["MORKHALLA"] = "Мёркхалла",
        ["WINDINGTUNNELS"] = "Извилистые тоннели",
        ["THEDARKESTHOLE"] = "Темнейшая дыра",
        ["DEEPNORTHBOSS"] = "Калл Фимбулбрингер",
        ["NORTHVILLAGE"] = "Северная деревня",
        ["NORTHMEMORIAL"] = "Мемориал",
        ["LUMBERCAMP"] = "Лагерь лесорубов",
        ["DEEPNORTHHUT"] = "Северная хижина",
        ["HOTSPRING"] = "Горячий источник",
        ["ICEPOND"] = "Ледяной пруд",
        ["DEEPNORTHSHIPWRECK"] = "Замёрзший корабль",
        ["SHIPSETTING"] = "Каменная ладья",
        ["PETRIFIEDGAMMELTROLL"] = "Окаменевший гаммельтролль",
        ["FROSTCORE"] = "Морозное ядро",
        ["LINGONBERRIES"] = "Брусника",
        ["KALESEEDS"] = "Семена капусты",
        ["DEEPNORTHTREASURE"] = "Северное сокровище",
        ["GLOWWORM"] = "Светящаяся личинка",
        ["MALICIOUSICE"] = "Зловещий лёд",
        ["HEXAHEDRICPULP"] = "Гексаэдрическая слизь",
        ["WARDROBESHAFT"] = "Шахта-шкаф",
        ["GAMMELTROLL"] = "Гаммельтролль",
        ["HEXEN"] = "Хексен",
        ["MOOSE"] = "Лось",
        ["SEAL"] = "Тюлень"
    };
    public static readonly Dictionary<string, string> FR = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Abomination",
        ["CRYPT"] = "Crypte",
        ["DRAUGRSPAWNER"] = "Portail Draugr",
        ["DVERGERTHINGS"] = "Restes de Dvergr",
        ["DWARFSPAWNER"] = "Nid de nain gris",
        ["FIRE"] = "Feu de camp",
        ["FLAX"] = "Lin",
        ["IRON"] = "Fer",
        ["MUDPILE"] = "Tas de boue",
        ["METEORITE"] = "Météorite",
        ["MAGECAPS"] = "Chapeaux de mage",
        ["MARKER"] = "Marqueur",
        ["MUSHROOMS"] = "Champignons",
        ["OBSIDIAN"] = "Obsidienne",
        ["SEEDS"] = "Graines",
        ["SILVER"] = "Argent",
        ["SKELETON"] = "Squelette",
        ["SMOKEPUFFS"] = "Nuages de fumée",
        ["TAR"] = "Fosse à goudron",
        ["THISTLE"] = "Chardon",
        ["TOTEM"] = "Totem de Fuling",
        ["TROLLCAVE"] = "Grotte du troll",
        ["TREASURE"] = "Trésor",
        ["VOLTUREEGG"] = "Œuf de vautour",
        ["YPCONES"] = "Cônes d’Yggdrasil",
        ["JOTUNNPUFFS"] = "Poussières de Jotunn",
        ["RASPBERRIES"] = "Framboises",
        ["BLUEBERRIES"] = "Myrtilles",
        ["CLOUDBERRIES"] = "Plaquebières",
        ["BARLEY"] = "Orge",
        ["CLOTH"] = "Tissu",
        ["SHIPWRECKCHEST"] = "Coffre d'épave",
        ["GIANTSWORD"] = "Épée de géant",
        ["GIANTRIBS"] = "Côtes de géant",
        ["GIANTSKULL"] = "Crâne de géant",
        ["GIANTBRAIN"] = "Cerveau de géant",
        ["EXCAVATION"] = "Site d’excavation",
        ["LANTERN"] = "Lanterne",
        ["ASHLANDPOTGREEN"] = "Pot des cendres (vert)",
        ["ASHLANDPOTRED"] = "Pot des cendres (rouge)",
        ["SEEKERBRUTE"] = "Brute Chercheuse",
        ["BONEMAWSERPENT"] = "Serpent Mâchoires d’Os",
        ["COPPER"] = "Cuivre",
        ["DRAGONEGG"] = "Œuf de dragon",
        ["JOTUNPUFFS"] = "Poussières de Jotunn",
        ["MORKHALLA"] = "Mörkhalla",
        ["WINDINGTUNNELS"] = "Tunnels sinueux",
        ["THEDARKESTHOLE"] = "Le Gouffre Sombre",
        ["DEEPNORTHBOSS"] = "Kall Fimbulbringer",
        ["NORTHVILLAGE"] = "Village du Nord",
        ["NORTHMEMORIAL"] = "Site mémorial",
        ["LUMBERCAMP"] = "Camp de bûcherons",
        ["DEEPNORTHHUT"] = "Cabane du Nord",
        ["HOTSPRING"] = "Source chaude",
        ["ICEPOND"] = "Étang gelé",
        ["DEEPNORTHSHIPWRECK"] = "Épave gelée",
        ["SHIPSETTING"] = "Tombe-navire",
        ["PETRIFIEDGAMMELTROLL"] = "Gammeltroll pétrifié",
        ["FROSTCORE"] = "Cœur de givre",
        ["LINGONBERRIES"] = "Airelles",
        ["KALESEEDS"] = "Graines de chou",
        ["DEEPNORTHTREASURE"] = "Trésor du Nord",
        ["GLOWWORM"] = "Larve lumineuse",
        ["MALICIOUSICE"] = "Glace malveillante",
        ["HEXAHEDRICPULP"] = "Pulpe hexaédrique",
        ["WARDROBESHAFT"] = "Puits d'armoire",
        ["GAMMELTROLL"] = "Gammeltroll",
        ["HEXEN"] = "Hexen",
        ["MOOSE"] = "Élan",
        ["SEAL"] = "Phoque"
    };
    public static readonly Dictionary<string, string> DE = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Abscheulichkeit",
        ["CRYPT"] = "Gruft",
        ["DRAUGRSPAWNER"] = "Draugr-Portal",
        ["DVERGERTHINGS"] = "Dvergr-Überreste",
        ["DWARFSPAWNER"] = "Grauzwergen-Nest",
        ["FIRE"] = "Lagerfeuer",
        ["FLAX"] = "Flachs",
        ["IRON"] = "Eisen",
        ["MUDPILE"] = "Schlammhaufen",
        ["METEORITE"] = "Meteorit",
        ["MAGECAPS"] = "Magierkappen",
        ["MARKER"] = "Markierung",
        ["MUSHROOMS"] = "Pilze",
        ["OBSIDIAN"] = "Obsidian",
        ["SEEDS"] = "Samen",
        ["SILVER"] = "Silber",
        ["SKELETON"] = "Skelett",
        ["SMOKEPUFFS"] = "Rauchwolken",
        ["TAR"] = "Teergrube",
        ["THISTLE"] = "Distel",
        ["TOTEM"] = "Fuling-Totem",
        ["TROLLCAVE"] = "Trollhöhle",
        ["TREASURE"] = "Schatz",
        ["VOLTUREEGG"] = "Geier-Ei",
        ["YPCONES"] = "Yggdrasil-Zapfen",
        ["JOTUNNPUFFS"] = "Jotunnflusen",
        ["RASPBERRIES"] = "Himbeeren",
        ["BLUEBERRIES"] = "Blaubeeren",
        ["CLOUDBERRIES"] = "Moltebeeren",
        ["BARLEY"] = "Gerste",
        ["CLOTH"] = "Stoff",
        ["SHIPWRECKCHEST"] = "Schiffswracktruhe",
        ["GIANTSWORD"] = "Schwert des Riesen",
        ["GIANTRIBS"] = "Rippen des Riesen",
        ["GIANTSKULL"] = "Schädel des Riesen",
        ["GIANTBRAIN"] = "Gehirn des Riesen",
        ["EXCAVATION"] = "Ausgrabungsstätte",
        ["LANTERN"] = "Laterne",
        ["ASHLANDPOTGREEN"] = "Aschenkrug (Grün)",
        ["ASHLANDPOTRED"] = "Aschenkrug (Rot)",
        ["SEEKERBRUTE"] = "Sucher-Brutalo",
        ["BONEMAWSERPENT"] = "Knochenrachen-Schlange",
        ["COPPER"] = "Kupfer",
        ["DRAGONEGG"] = "Drachenei",
        ["JOTUNPUFFS"] = "Jotunnflusen",
        ["MORKHALLA"] = "Mörkhalla",
        ["WINDINGTUNNELS"] = "Gewundene Tunnel",
        ["THEDARKESTHOLE"] = "Das dunkelste Loch",
        ["DEEPNORTHBOSS"] = "Kall Fimbulbringer",
        ["NORTHVILLAGE"] = "Norddorf",
        ["NORTHMEMORIAL"] = "Gedenkstätte",
        ["LUMBERCAMP"] = "Holzfällerlager",
        ["DEEPNORTHHUT"] = "Nordhütte",
        ["HOTSPRING"] = "Heiße Quelle",
        ["ICEPOND"] = "Eisteich",
        ["DEEPNORTHSHIPWRECK"] = "Gefrorenes Wrack",
        ["SHIPSETTING"] = "Schiffssetzung",
        ["PETRIFIEDGAMMELTROLL"] = "Versteinerter Gammeltroll",
        ["FROSTCORE"] = "Frostkern",
        ["LINGONBERRIES"] = "Preiselbeeren",
        ["KALESEEDS"] = "Kohlsamen",
        ["DEEPNORTHTREASURE"] = "Nordschatz",
        ["GLOWWORM"] = "Leuchtlarve",
        ["MALICIOUSICE"] = "Boshaftes Eis",
        ["HEXAHEDRICPULP"] = "Hexaedrisches Fleisch",
        ["WARDROBESHAFT"] = "Schrankschacht",
        ["GAMMELTROLL"] = "Gammeltroll",
        ["HEXEN"] = "Hexen",
        ["MOOSE"] = "Elch",
        ["SEAL"] = "Robbe"
    };
    public static readonly Dictionary<string, string> ES = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Abominación",
        ["CRYPT"] = "Cripta",
        ["DRAUGRSPAWNER"] = "Generador de Draugr",
        ["DVERGERTHINGS"] = "Restos de Dvergr",
        ["DWARFSPAWNER"] = "Nido de enano gris",
        ["FIRE"] = "Hoguera",
        ["FLAX"] = "Lino",
        ["IRON"] = "Hierro",
        ["MUDPILE"] = "Montón de barro",
        ["METEORITE"] = "Meteorito",
        ["MAGECAPS"] = "Sombreros de mago",
        ["MARKER"] = "Marcador",
        ["MUSHROOMS"] = "Hongos",
        ["OBSIDIAN"] = "Obsidiana",
        ["SEEDS"] = "Semillas",
        ["SILVER"] = "Plata",
        ["SKELETON"] = "Esqueleto",
        ["SMOKEPUFFS"] = "Nubes de humo",
        ["TAR"] = "Pozo de alquitrán",
        ["THISTLE"] = "Cardo",
        ["TOTEM"] = "Tótem de Fuling",
        ["TROLLCAVE"] = "Cueva del troll",
        ["TREASURE"] = "Tesoro enterrado",
        ["VOLTUREEGG"] = "Huevo de buitre",
        ["YPCONES"] = "Conos de Yggdrasil",
        ["JOTUNNPUFFS"] = "Pelusas de Jotunn",
        ["RASPBERRIES"] = "Frambuesas",
        ["BLUEBERRIES"] = "Arándanos",
        ["CLOUDBERRIES"] = "Moras árticas",
        ["BARLEY"] = "Cebada",
        ["CLOTH"] = "Tela",
        ["SHIPWRECKCHEST"] = "Cofre del naufragio",
        ["GIANTSWORD"] = "Espada gigante",
        ["GIANTRIBS"] = "Costillas de gigante",
        ["GIANTSKULL"] = "Cráneo de gigante",
        ["GIANTBRAIN"] = "Cerebro de gigante",
        ["EXCAVATION"] = "Sitio de excavación",
        ["LANTERN"] = "Linterna",
        ["ASHLANDPOTGREEN"] = "Tintero de ceniza (verde)",
        ["ASHLANDPOTRED"] = "Tintero de ceniza (rojo)",
        ["SEEKERBRUTE"] = "Bruto Buscador",
        ["BONEMAWSERPENT"] = "Serpiente Mandíbulas de Hueso",
        ["COPPER"] = "Cobre",
        ["DRAGONEGG"] = "Huevo de dragón",
        ["JOTUNPUFFS"] = "Pelusas de Jotunn",
        ["MORKHALLA"] = "Mörkhalla",
        ["WINDINGTUNNELS"] = "Túneles sinuosos",
        ["THEDARKESTHOLE"] = "El Hoyo Más Oscuro",
        ["DEEPNORTHBOSS"] = "Kall Fimbulbringer",
        ["NORTHVILLAGE"] = "Aldea del Norte",
        ["NORTHMEMORIAL"] = "Sitio memorial",
        ["LUMBERCAMP"] = "Campamento maderero",
        ["DEEPNORTHHUT"] = "Cabaña del Norte",
        ["HOTSPRING"] = "Aguas termales",
        ["ICEPOND"] = "Estanque helado",
        ["DEEPNORTHSHIPWRECK"] = "Naufragio helado",
        ["SHIPSETTING"] = "Tumba naval",
        ["PETRIFIEDGAMMELTROLL"] = "Gammeltroll petrificado",
        ["FROSTCORE"] = "Núcleo de escarcha",
        ["LINGONBERRIES"] = "Arándanos rojos",
        ["KALESEEDS"] = "Semillas de col",
        ["DEEPNORTHTREASURE"] = "Tesoro del Norte",
        ["GLOWWORM"] = "Larva luminosa",
        ["MALICIOUSICE"] = "Hielo malicioso",
        ["HEXAHEDRICPULP"] = "Pulpa hexaédrica",
        ["WARDROBESHAFT"] = "Pozo de armario",
        ["GAMMELTROLL"] = "Gammeltroll",
        ["HEXEN"] = "Hexen",
        ["MOOSE"] = "Alce",
        ["SEAL"] = "Foca"
    };
    public static readonly Dictionary<string, string> PL = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Abominacja",
        ["CRYPT"] = "Krypta",
        ["DRAUGRSPAWNER"] = "Pojawiacz Draugrów",
        ["DVERGERTHINGS"] = "Szczątki Dvergrów",
        ["DWARFSPAWNER"] = "Gniazdo szarego krasnoluda",
        ["FIRE"] = "Ognisko",
        ["FLAX"] = "Len",
        ["IRON"] = "Żelazo",
        ["MUDPILE"] = "Stos błota",
        ["METEORITE"] = "Meteoryt",
        ["MAGECAPS"] = "Kapelusze maga",
        ["MARKER"] = "Znacznik",
        ["MUSHROOMS"] = "Grzyby",
        ["OBSIDIAN"] = "Obsydian",
        ["SEEDS"] = "Nasiona",
        ["SILVER"] = "Srebro",
        ["SKELETON"] = "Szkielet",
        ["SMOKEPUFFS"] = "Kłęby dymu",
        ["TAR"] = "Dół smoły",
        ["THISTLE"] = "Oset",
        ["TOTEM"] = "Totem Fulingów",
        ["TROLLCAVE"] = "Jaskinia trolla",
        ["TREASURE"] = "Zakopany skarb",
        ["VOLTUREEGG"] = "Jajo sępa",
        ["YPCONES"] = "Szyszki Yggdrasila",
        ["JOTUNNPUFFS"] = "Puch Jotunna",
        ["RASPBERRIES"] = "Maliny",
        ["BLUEBERRIES"] = "Jagody",
        ["CLOUDBERRIES"] = "Maliny moroszki",
        ["BARLEY"] = "Jęczmień",
        ["CLOTH"] = "Tkanina",
        ["SHIPWRECKCHEST"] = "Skrzynia z wraku statku",
        ["GIANTSWORD"] = "Miecz olbrzyma",
        ["GIANTRIBS"] = "Żebra olbrzyma",
        ["GIANTSKULL"] = "Czaszka olbrzyma",
        ["GIANTBRAIN"] = "Mózg olbrzyma",
        ["EXCAVATION"] = "Miejsce wykopalisk",
        ["LANTERN"] = "Latarnia",
        ["ASHLANDPOTGREEN"] = "Popielniczka (zielona)",
        ["ASHLANDPOTRED"] = "Popielniczka (czerwona)",
        ["SEEKERBRUTE"] = "Brutalny Poszukiwacz",
        ["BONEMAWSERPENT"] = "Wąż Kościany",
        ["COPPER"] = "Miedź",
        ["DRAGONEGG"] = "Jajo smoka",
        ["JOTUNPUFFS"] = "Puch Jotunna",
        ["MORKHALLA"] = "Mörkhalla",
        ["WINDINGTUNNELS"] = "Kręte tunele",
        ["THEDARKESTHOLE"] = "Najciemniejsza dziura",
        ["DEEPNORTHBOSS"] = "Kall Fimbulbringer",
        ["NORTHVILLAGE"] = "Północna wioska",
        ["NORTHMEMORIAL"] = "Miejsce pamięci",
        ["LUMBERCAMP"] = "Obóz drwali",
        ["DEEPNORTHHUT"] = "Północna chata",
        ["HOTSPRING"] = "Gorące źródło",
        ["ICEPOND"] = "Lodowy staw",
        ["DEEPNORTHSHIPWRECK"] = "Zamarznięty wrak",
        ["SHIPSETTING"] = "Kamienny krąg łodzi",
        ["PETRIFIEDGAMMELTROLL"] = "Skamieniały Gammeltroll",
        ["FROSTCORE"] = "Mroźny rdzeń",
        ["LINGONBERRIES"] = "Borówki brusznice",
        ["KALESEEDS"] = "Nasiona jarmużu",
        ["DEEPNORTHTREASURE"] = "Północny skarb",
        ["GLOWWORM"] = "Świetlista larwa",
        ["MALICIOUSICE"] = "Złowrogi lód",
        ["HEXAHEDRICPULP"] = "Sześcienna pulpa",
        ["WARDROBESHAFT"] = "Szyb szafy",
        ["GAMMELTROLL"] = "Gammeltroll",
        ["HEXEN"] = "Hexen",
        ["MOOSE"] = "Łoś",
        ["SEAL"] = "Foka"
    };
    public static readonly Dictionary<string, string> ZH = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "憎恶",
        ["CRYPT"] = "地穴",
        ["DRAUGRSPAWNER"] = "尸鬼刷怪点",
        ["DVERGERTHINGS"] = "矮人遗骸",
        ["DWARFSPAWNER"] = "灰矮人巢穴",
        ["FIRE"] = "篝火",
        ["FLAX"] = "亚麻",
        ["IRON"] = "铁",
        ["MUDPILE"] = "泥堆",
        ["METEORITE"] = "陨石",
        ["MAGECAPS"] = "法师帽",
        ["MARKER"] = "标记",
        ["MUSHROOMS"] = "蘑菇",
        ["OBSIDIAN"] = "黑曜石",
        ["SEEDS"] = "种子",
        ["SILVER"] = "银",
        ["SKELETON"] = "骷髅",
        ["SMOKEPUFFS"] = "烟雾",
        ["TAR"] = "焦油坑",
        ["THISTLE"] = "蓟",
        ["TOTEM"] = "伏林图腾",
        ["TROLLCAVE"] = "巨魔洞穴",
        ["TREASURE"] = "埋藏宝藏",
        ["VOLTUREEGG"] = "秃鹫蛋",
        ["YPCONES"] = "世界树松果",
        ["JOTUNNPUFFS"] = "尤顿之绒",
        ["RASPBERRIES"] = "覆盆子",
        ["BLUEBERRIES"] = "蓝莓",
        ["CLOUDBERRIES"] = "云莓",
        ["BARLEY"] = "大麦",
        ["CLOTH"] = "布料",
        ["SHIPWRECKCHEST"] = "沉船宝箱",
        ["GIANTSWORD"] = "巨人之剑",
        ["GIANTRIBS"] = "巨人肋骨",
        ["GIANTSKULL"] = "巨人头骨",
        ["GIANTBRAIN"] = "巨人脑",
        ["EXCAVATION"] = "挖掘现场",
        ["LANTERN"] = "灯笼",
        ["ASHLANDPOTGREEN"] = "灰烬罐（绿色）",
        ["ASHLANDPOTRED"] = "灰烬罐（红色）",
        ["SEEKERBRUTE"] = "搜寻者蛮兵",
        ["BONEMAWSERPENT"] = "骨颚巨蛇",
        ["COPPER"] = "铜",
        ["DRAGONEGG"] = "龙蛋",
        ["JOTUNPUFFS"] = "尤顿之绒",
        ["MORKHALLA"] = "莫克哈拉",
        ["WINDINGTUNNELS"] = "蜿蜒隧道",
        ["THEDARKESTHOLE"] = "至暗之穴",
        ["DEEPNORTHBOSS"] = "卡尔·芬布尔布林格",
        ["NORTHVILLAGE"] = "北方村庄",
        ["NORTHMEMORIAL"] = "纪念遗址",
        ["LUMBERCAMP"] = "伐木营地",
        ["DEEPNORTHHUT"] = "北方小屋",
        ["HOTSPRING"] = "温泉",
        ["ICEPOND"] = "冰池",
        ["DEEPNORTHSHIPWRECK"] = "冰封沉船",
        ["SHIPSETTING"] = "石船墓",
        ["PETRIFIEDGAMMELTROLL"] = "石化古巨魔",
        ["FROSTCORE"] = "冰霜核心",
        ["LINGONBERRIES"] = "越橘",
        ["KALESEEDS"] = "羽衣甘蓝种子",
        ["DEEPNORTHTREASURE"] = "北方宝藏",
        ["GLOWWORM"] = "发光幼虫",
        ["MALICIOUSICE"] = "恶意寒冰",
        ["HEXAHEDRICPULP"] = "六面体肉团",
        ["WARDROBESHAFT"] = "衣柜竖井",
        ["GAMMELTROLL"] = "古巨魔",
        ["HEXEN"] = "女巫",
        ["MOOSE"] = "驼鹿",
        ["SEAL"] = "海豹"
    };
    public static readonly Dictionary<string, string> PT = new Dictionary<string, string>
    {
        ["ABOMINATION"] = "Abominação",
        ["CRYPT"] = "Cripta",
        ["DRAUGRSPAWNER"] = "Gerador de Draugr",
        ["DVERGERTHINGS"] = "Restos de Dvergr",
        ["DWARFSPAWNER"] = "Ninho de Anão Cinzento",
        ["FIRE"] = "Fogueira",
        ["FLAX"] = "Linho",
        ["IRON"] = "Ferro",
        ["MUDPILE"] = "Monturo de lama",
        ["METEORITE"] = "Meteorito",
        ["MAGECAPS"] = "Chapéus de mago",
        ["MARKER"] = "Marcador",
        ["MUSHROOMS"] = "Cogumelos",
        ["OBSIDIAN"] = "Obsidiana",
        ["SEEDS"] = "Sementes",
        ["SILVER"] = "Prata",
        ["SKELETON"] = "Esqueleto",
        ["SMOKEPUFFS"] = "Fumaça",
        ["TAR"] = "Poça de piche",
        ["THISTLE"] = "Cardo",
        ["TOTEM"] = "Totem de Fuling",
        ["TROLLCAVE"] = "Caverna do troll",
        ["TREASURE"] = "Tesouro enterrado",
        ["VOLTUREEGG"] = "Ovo de abutre",
        ["YPCONES"] = "Pinhas de Yggdrasil",
        ["JOTUNNPUFFS"] = "Pufs de Jotunn",
        ["RASPBERRIES"] = "Framboesas",
        ["BLUEBERRIES"] = "Mirtilos",
        ["CLOUDBERRIES"] = "Amoras árticas",
        ["BARLEY"] = "Cevada",
        ["CLOTH"] = "Tecido",
        ["SHIPWRECKCHEST"] = "Baú de naufrágio",
        ["GIANTSWORD"] = "Espada gigante",
        ["GIANTRIBS"] = "Costelas gigantes",
        ["GIANTSKULL"] = "Crânio gigante",
        ["GIANTBRAIN"] = "Cérebro gigante",
        ["EXCAVATION"] = "Local de escavação",
        ["LANTERN"] = "Lanterna",
        ["ASHLANDPOTGREEN"] = "Pote das Cinzas (Verde)",
        ["ASHLANDPOTRED"] = "Pote das Cinzas (Vermelho)",
        ["SEEKERBRUTE"] = "Bruto Buscador",
        ["BONEMAWSERPENT"] = "Serpente Mandíbula Óssea",
        ["COPPER"] = "Cobre",
        ["DRAGONEGG"] = "Ovo de dragão",
        ["JOTUNPUFFS"] = "Pufs de Jotunn",
        ["MORKHALLA"] = "Mörkhalla",
        ["WINDINGTUNNELS"] = "Túneis Sinuosos",
        ["THEDARKESTHOLE"] = "O Buraco Mais Escuro",
        ["DEEPNORTHBOSS"] = "Kall Fimbulbringer",
        ["NORTHVILLAGE"] = "Vila do Norte",
        ["NORTHMEMORIAL"] = "Local Memorial",
        ["LUMBERCAMP"] = "Acampamento Madeireiro",
        ["DEEPNORTHHUT"] = "Cabana do Norte",
        ["HOTSPRING"] = "Fonte Termal",
        ["ICEPOND"] = "Lago Congelado",
        ["DEEPNORTHSHIPWRECK"] = "Navio Congelado",
        ["SHIPSETTING"] = "Tumba Naval",
        ["PETRIFIEDGAMMELTROLL"] = "Gammeltroll Petrificado",
        ["FROSTCORE"] = "Núcleo Gélido",
        ["LINGONBERRIES"] = "Airelas",
        ["KALESEEDS"] = "Sementes de Couve",
        ["DEEPNORTHTREASURE"] = "Tesouro do Norte",
        ["GLOWWORM"] = "Larva Luminosa",
        ["MALICIOUSICE"] = "Gelo Malicioso",
        ["HEXAHEDRICPULP"] = "Polpa Hexaédrica",
        ["WARDROBESHAFT"] = "Poço do Armário",
        ["GAMMELTROLL"] = "Gammeltroll",
        ["HEXEN"] = "Hexen",
        ["MOOSE"] = "Alce",
        ["SEAL"] = "Foca"
    };
}
