using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace SullysAutoPinner
{
    /// <summary>
    /// Turns a category id (COPPER) into the pin name shown on the map, in the chosen language.
    /// Lookup order: user override file, built-in language, built-in English, then the id itself.
    /// </summary>
    public sealed class Localizer
    {
        public static readonly string TranslationsFolder =
            Path.Combine(Path.Combine(Paths.ConfigPath, "SullysAutoPinner"), "translations");

        private readonly ManualLogSource _log;
        private readonly Dictionary<string, string> _active = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public string CurrentLanguage { get; private set; }

        public Localizer(ManualLogSource log)
        {
            _log = log;
        }

        /// <summary>Loads the language. Returns true when it changed.</summary>
        public bool Load(string setting)
        {
            string code = ResolveCode(setting);
            if (code == CurrentLanguage) return false;

            _active.Clear();
            Merge(Translations.BuiltIn["en"]);
            Dictionary<string, string> builtIn;
            if (Translations.BuiltIn.TryGetValue(code, out builtIn)) Merge(builtIn);
            MergeOverrideFile(code);

            CurrentLanguage = code;
            _log.LogInfo("Pin names language: " + code);
            return true;
        }

        public string Label(string categoryId)
        {
            string s;
            return _active.TryGetValue(categoryId, out s) && !string.IsNullOrEmpty(s) ? s : categoryId;
        }

        private void Merge(Dictionary<string, string> source)
        {
            foreach (var kv in source) _active[kv.Key] = kv.Value;
        }

        // Reads a flat JSON object of "KEY": "Name" pairs. The v1 translation files use the same shape.
        private static readonly Regex JsonPair = new Regex("\"((?:[^\"\\\\]|\\\\.)*)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");

        private void MergeOverrideFile(string code)
        {
            string path = Path.Combine(TranslationsFolder, code + ".json");
            if (!File.Exists(path)) return;
            try
            {
                int count = 0;
                foreach (Match m in JsonPair.Matches(File.ReadAllText(path)))
                {
                    _active[Regex.Unescape(m.Groups[1].Value).Trim()] = Regex.Unescape(m.Groups[2].Value);
                    count++;
                }
                _log.LogInfo("Loaded " + count + " pin names from " + path);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read " + path + ": " + ex.Message);
            }
        }

        private static string ResolveCode(string setting)
        {
            string s = (setting ?? "").Trim().ToLowerInvariant();
            if (s.Length > 0 && s != "auto") return s;
            return FromGameLanguage(GameLanguage());
        }

        private static string FromGameLanguage(string name)
        {
            if (string.IsNullOrEmpty(name)) return "en";
            name = name.ToLowerInvariant();
            if (name.StartsWith("russian")) return "ru";
            if (name.StartsWith("french")) return "fr";
            if (name.StartsWith("german")) return "de";
            if (name.StartsWith("spanish")) return "es";
            if (name.StartsWith("polish")) return "pl";
            if (name.StartsWith("chinese")) return "zh";
            if (name.StartsWith("portuguese")) return "pt";
            return "en";
        }

        // Localization lives in assembly_guiutils. Reach it by reflection so we don't need another reference.
        private static string GameLanguage()
        {
            try
            {
                var type = Type.GetType("Localization, assembly_guiutils");
                var instance = type?.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null, null);
                var method = type?.GetMethod("GetSelectedLanguage", BindingFlags.Public | BindingFlags.Instance);
                if (instance != null && method != null) return method.Invoke(instance, null) as string;
            }
            catch
            {
                // fall through to the saved preference
            }
            return PlayerPrefs.GetString("language", "English");
        }
    }
}
