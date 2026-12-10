using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SullysAutoPinner
{
    /// <summary>
    /// Helpers for finding the real names the game uses, so nobody has to guess them again.
    /// </summary>
    public static class NameTools
    {
        private static readonly System.Reflection.FieldInfo InstancesField = AccessTools.Field(typeof(ZNetScene), "m_instances");

        private static Dictionary<ZDO, ZNetView> Instances(ZNetScene scene)
        {
            return InstancesField.GetValue(scene) as Dictionary<ZDO, ZNetView> ?? new Dictionary<ZDO, ZNetView>();
        }
        private static readonly System.Reflection.FieldInfo AllLocations = AccessTools.Field(typeof(Location), "s_allLocations");

        public static readonly string DumpFile =
            Path.Combine(Path.Combine(Paths.ConfigPath, "SullysAutoPinner"), "AllGameNames.log");

        /// <summary>Every prefab and location name in the running game.</summary>
        public static HashSet<string> GameNames()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ZNetScene.instance != null)
                foreach (var n in ZNetScene.instance.GetPrefabNames()) names.Add(n);
            try { AddLocationNames(names); }
            catch (Exception) { /* location list layout differs in this game version; prefab names still checked */ }
            return names;
        }

        private static void AddLocationNames(HashSet<string> names)
        {
            if (ZoneSystem.instance != null && ZoneSystem.instance.m_locations != null)
            {
                foreach (var loc in ZoneSystem.instance.m_locations)
                {
                    if (loc == null) continue;
                    if (!string.IsNullOrEmpty(loc.m_prefabName)) names.Add(loc.m_prefabName);
                    if (!string.IsNullOrEmpty(loc.m_name)) names.Add(loc.m_name);
                }
            }
        }

        /// <summary>
        /// Checks every name the mod looks for against the game. Returns the names that don't exist,
        /// which usually means the game renamed something (this is what broke copper in v1).
        /// </summary>
        public static List<string> CheckNames(Scanner scanner, ManualLogSource log)
        {
            var missing = new List<string>();
            var game = GameNames();
            if (game.Count == 0) return missing;

            foreach (var pair in scanner.AllNames())
            {
                if (!game.Contains(pair.Key)) missing.Add(pair.Value.Id + ": " + pair.Key);
            }

            if (missing.Count == 0)
                log.LogInfo("[NameCheck] All " + scanner.AllNames().Count() + " pin names exist in this version of Valheim.");
            else
                log.LogWarning("[NameCheck] " + missing.Count + " pin names were not found in this version of Valheim. " +
                               "These won't be pinned until the name is fixed (or added through ExtraPrefabs): " +
                               string.Join(", ", missing.ToArray()));
            return missing;
        }

        /// <summary>Names of everything loaded within radius, nearest first, with how many of each.</summary>
        public static List<string> Nearby(Vector3 center, float radius)
        {
            var best = new Dictionary<string, KeyValuePair<float, int>>(StringComparer.OrdinalIgnoreCase);
            Action<string, float> add = (name, dist) =>
            {
                KeyValuePair<float, int> cur;
                best[name] = best.TryGetValue(name, out cur)
                    ? new KeyValuePair<float, int>(Mathf.Min(cur.Key, dist), cur.Value + 1)
                    : new KeyValuePair<float, int>(dist, 1);
            };

            if (ZNetScene.instance != null)
            {
                foreach (var view in Instances(ZNetScene.instance).Values)
                {
                    if (view == null) continue;
                    float d = Utils.DistanceXZ(view.transform.position, center);
                    if (d <= radius) add(Utils.GetPrefabName(view.gameObject), d);
                }
            }

            var locations = AllLocations != null ? AllLocations.GetValue(null) as List<Location> : null;
            if (locations != null)
            {
                foreach (var loc in locations)
                {
                    if (loc == null) continue;
                    float d = Utils.DistanceXZ(loc.transform.position, center);
                    if (d <= radius) add("[location] " + Utils.GetPrefabName(loc.gameObject), d);
                }
            }

            return best.OrderBy(kv => kv.Value.Key)
                .Select(kv => string.Format("{0,5:F0}m  {1}{2}", kv.Value.Key, kv.Key, kv.Value.Value > 1 ? "  x" + kv.Value.Value : ""))
                .ToList();
        }

        /// <summary>Writes every prefab and location name in the game to a file, for building the pin list.</summary>
        public static int DumpAll()
        {
            var names = GameNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
            Directory.CreateDirectory(Path.GetDirectoryName(DumpFile));
            File.WriteAllLines(DumpFile, names.ToArray());
            return names.Count;
        }
    }
}
