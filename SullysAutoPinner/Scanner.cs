using System;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SullysAutoPinner
{
    /// <summary>
    /// Looks at what the game has loaded around the player and pins what matches the catalog.
    ///
    /// Objects are matched by their exact prefab (the same id the game uses to save them), and locations
    /// by their exact location name. Nothing is guessed from partial names.
    /// </summary>
    public sealed class Scanner
    {
        private static readonly System.Reflection.FieldInfo InstancesField = AccessTools.Field(typeof(ZNetScene), "m_instances");

        private static Dictionary<ZDO, ZNetView> Instances(ZNetScene scene)
        {
            return InstancesField.GetValue(scene) as Dictionary<ZDO, ZNetView> ?? new Dictionary<ZDO, ZNetView>();
        }
        private static readonly System.Reflection.FieldInfo AllLocations = AccessTools.Field(typeof(Location), "s_allLocations");

        // Dungeon interiors sit far above the world. Nothing to pin up there.
        private const float DungeonHeight = 1000f;
        // A pin is only treated as depleted after this many scans in a row without its object.
        private const int MissesBeforeRemoval = 3;

        private readonly ManualLogSource _log;
        private readonly Settings _settings;
        private readonly PinStore _store;

        private readonly Dictionary<int, PinCategory> _byPrefabHash = new Dictionary<int, PinCategory>();
        private readonly Dictionary<string, PinCategory> _byLocationName =
            new Dictionary<string, PinCategory>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<Vector3>> _foundThisScan = new Dictionary<string, List<Vector3>>();

        public Scanner(ManualLogSource log, Settings settings, PinStore store)
        {
            _log = log;
            _settings = settings;
            _store = store;
            Rebuild();
        }

        /// <summary>All names the mod looks for, including ExtraPrefabs, with their category.</summary>
        public IEnumerable<KeyValuePair<string, PinCategory>> AllNames()
        {
            foreach (var c in PinCatalog.All)
                foreach (var n in c.Names)
                    yield return new KeyValuePair<string, PinCategory>(n, c);
            foreach (var extra in _settings.ParseExtraPrefabs(_log))
                yield return new KeyValuePair<string, PinCategory>(extra.Value, extra.Key);
        }

        public void Rebuild()
        {
            _byPrefabHash.Clear();
            _byLocationName.Clear();
            foreach (var pair in AllNames())
            {
                // Extra names go in both tables, since the player may not know which kind a name is.
                if (pair.Value.Kind == MatchKind.Location || IsExtra(pair))
                    _byLocationName[pair.Key] = pair.Value;
                if (pair.Value.Kind == MatchKind.Object || IsExtra(pair))
                    _byPrefabHash[pair.Key.GetStableHashCode()] = pair.Value;
            }
        }

        private static bool IsExtra(KeyValuePair<string, PinCategory> pair)
        {
            return Array.IndexOf(pair.Value.Names, pair.Key) < 0;
        }

        public void Scan(Vector3 playerPos)
        {
            if (!_store.IsReady || ZNetScene.instance == null) return;
            if (playerPos.y > DungeonHeight) return;

            float radius = _settings.ScanRadius.Value;
            foreach (var list in _foundThisScan.Values) list.Clear();

            // Networked objects: ores, pickables, spawners, chests, portals.
            foreach (var pair in Instances(ZNetScene.instance))
            {
                ZDO zdo = pair.Key;
                ZNetView view = pair.Value;
                if (zdo == null || view == null) continue;

                PinCategory category;
                if (!_byPrefabHash.TryGetValue(zdo.GetPrefab(), out category)) continue;

                Vector3 pos = view.transform.position;
                // Skip things inside dungeon interiors (they sit high above the world). v1 pinned the chests in
                // every crypt at the entrance, which is why it showed so much Treasure.
                if (pos.y > DungeonHeight) continue;
                if (Utils.DistanceXZ(pos, playerPos) > radius) continue;

                if (!category.IncludePlayerBuilt)
                {
                    var piece = view.GetComponent<Piece>();
                    if (piece != null && piece.GetCreator() != 0) continue; // built by a player
                }

                Found(category, pos);
            }

            // World locations: dungeon entrances, ruins, villages.
            var locations = AllLocations != null ? AllLocations.GetValue(null) as List<Location> : null;
            if (locations != null)
            {
                foreach (var location in locations)
                {
                    if (location == null) continue;
                    Vector3 pos = location.transform.position;
                    if (pos.y > DungeonHeight || Utils.DistanceXZ(pos, playerPos) > radius) continue;

                    PinCategory category;
                    if (_byLocationName.TryGetValue(Utils.GetPrefabName(location.gameObject), out category))
                        Found(category, pos);
                }
            }

            if (_settings.RemoveDepletedPins.Value) RemoveDepleted(playerPos, radius);
        }

        private void Found(PinCategory category, Vector3 pos)
        {
            List<Vector3> list;
            if (!_foundThisScan.TryGetValue(category.Id, out list))
                _foundThisScan[category.Id] = list = new List<Vector3>();
            list.Add(pos);

            if (_settings.IsEnabled(category) && !_store.HasNearby(category, pos))
                _store.Add(category, pos);
        }

        private void RemoveDepleted(Vector3 playerPos, float radius)
        {
            // Only judge pins well inside the loaded area, so objects still streaming in aren't mistaken for gone.
            float checkRadius = Mathf.Min(radius, 100f) * 0.6f;
            float near = Mathf.Max(_settings.PinMergeDistance.Value, 5f);

            foreach (var r in new List<PinStore.Record>(_store.Records))
            {
                if (r.Pin == null || r.Dismissed) continue;
                var category = PinCatalog.Get(r.CategoryId);
                if (category == null || !category.Depletable || category.Kind != MatchKind.Object) continue;
                if (Utils.DistanceXZ(r.Position, playerPos) > checkRadius) continue;
                if (ZoneSystem.instance == null || !ZoneSystem.instance.IsZoneLoaded(r.Position)) continue;

                bool stillThere = false;
                List<Vector3> found;
                if (_foundThisScan.TryGetValue(r.CategoryId, out found))
                {
                    foreach (var p in found)
                    {
                        if (Utils.DistanceXZ(p, r.Position) <= near) { stillThere = true; break; }
                    }
                }

                if (stillThere) { r.Misses = 0; continue; }
                if (++r.Misses >= MissesBeforeRemoval)
                {
                    _log.LogDebug("Removing depleted " + r.CategoryId + " pin at " + r.Position);
                    _store.Remove(r);
                }
            }
        }
    }
}
