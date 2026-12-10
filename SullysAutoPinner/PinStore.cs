using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SullysAutoPinner
{
    /// <summary>
    /// Keeps track of the pins this mod made, per world and per character, so it only ever
    /// touches its own pins. Pins you place yourself are never changed or removed.
    ///
    /// If you delete one of the mod's pins on the map, it remembers that and won't put it back.
    /// </summary>
    public sealed class PinStore
    {
        public sealed class Record
        {
            public string CategoryId;
            public Vector3 Position;
            /// <summary>The player deleted this pin. Remember the spot so it is not pinned again.</summary>
            public bool Dismissed;
            /// <summary>When the player deleted it (UTC ticks), so the most recent deletions can be undone first.</summary>
            public long DismissedAt;
            public Minimap.PinData Pin; // not saved; found again on load by position
            public bool Legacy;         // came from the v1 Pins.txt and has not been matched to this map yet
            public int Misses;          // scans in a row where the object was not found (for depleted pins)
        }

        public static readonly string PinsFolder =
            Path.Combine(Path.Combine(Paths.ConfigPath, "SullysAutoPinner"), "pins");
        private static readonly string LegacyPinsFile =
            Path.Combine(Path.Combine(Paths.ConfigPath, "SullysAutoPinnerFiles"), "Pins.txt");

        private static readonly System.Reflection.FieldInfo MapPinsField = AccessTools.Field(typeof(Minimap), "m_pins");

        private const float LinkTolerance = 0.5f;
        private const float MinSameSpotDistance = 2f;

        private readonly ManualLogSource _log;
        private readonly Settings _settings;
        private readonly Localizer _localizer;
        private readonly List<Record> _records = new List<Record>();
        private string _file;
        private bool _dirty;
        private bool _linked;

        public string Key { get; private set; }
        public IList<Record> Records { get { return _records; } }

        public PinStore(ManualLogSource log, Settings settings, Localizer localizer)
        {
            _log = log;
            _settings = settings;
            _localizer = localizer;
        }

        public static List<Minimap.PinData> AllMapPins()
        {
            if (Minimap.instance == null) return null;
            return MapPinsField.GetValue(Minimap.instance) as List<Minimap.PinData>;
        }

        // ------------------------------------------------------------------ open / save

        public void Open(string key)
        {
            Save();
            _records.Clear();
            _linked = false;
            Key = key;
            Directory.CreateDirectory(PinsFolder);
            // Not .cfg or .txt, so mod managers do not list it next to the real settings.
            _file = Path.Combine(PinsFolder, key + ".pins");

            if (File.Exists(_file)) Load();
            else AdoptLegacyPins();

            _log.LogInfo("Pin list for this world and character: " + _file + " (" + _records.Count + " entries)");
        }

        public void Close()
        {
            Save();
            _records.Clear();
            Key = null;
            _file = null;
            _linked = false;
        }

        public void Save()
        {
            if (!_dirty || _file == null) return;
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("# SullysAutoPinner v2 pin list. One line per pin: CATEGORY|x|y|z|state|deletedAtTicks");
                foreach (var r in _records)
                {
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}|{1:F1}|{2:F1}|{3:F1}|{4}|{5}",
                        r.CategoryId, r.Position.x, r.Position.y, r.Position.z, r.Dismissed ? "dismissed" : "pin", r.DismissedAt));
                }
                string tmp = _file + ".tmp";
                File.WriteAllText(tmp, sb.ToString());
                if (File.Exists(_file)) File.Delete(_file);
                File.Move(tmp, _file);
                _dirty = false;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not save pins: " + ex.Message);
            }
        }

        private void Load()
        {
            try
            {
                foreach (var line in File.ReadAllLines(_file))
                {
                    if (line.Length == 0 || line[0] == '#') continue;
                    var p = line.Split('|');
                    if (p.Length < 4) continue;
                    float x, y, z;
                    if (!float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                        !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                        !float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;
                    _records.Add(new Record
                    {
                        CategoryId = p[0].Trim().ToUpperInvariant(),
                        Position = new Vector3(x, y, z),
                        Dismissed = p.Length > 4 && p[4].Trim() == "dismissed",
                        DismissedAt = p.Length > 5 ? ParseLong(p[5]) : 0
                    });
                }
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read " + _file + ": " + ex.Message);
            }
        }

        /// <summary>
        /// v1 kept one Pins.txt for every world. The pins themselves are already on your map, so on the first
        /// visit to each world we take over the v1 pins found on this map. That lets v2 relabel, clean up
        /// and remove them like its own.
        /// </summary>
        private void AdoptLegacyPins()
        {
            if (!File.Exists(LegacyPinsFile)) return;
            try
            {
                foreach (var line in File.ReadAllLines(LegacyPinsFile))
                {
                    var p = line.Split('|');
                    if (p.Length != 4) continue;
                    float x, y, z;
                    if (!float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                        !float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                        !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) continue;
                    var category = PinCatalog.Get(p[3].Trim());
                    if (category == null) continue;
                    _records.Add(new Record { CategoryId = category.Id, Position = new Vector3(x, y, z), Legacy = true });
                }
                _log.LogInfo("Found " + _records.Count + " pins from v1. Any that are on this world's map will be managed by v2.");
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not read the v1 pin list: " + ex.Message);
            }
        }

        // ------------------------------------------------------------------ linking to map pins

        /// <summary>
        /// Connects saved records with the pins on the map. Run once per world after the map has loaded,
        /// then on every scan to notice pins the player deleted.
        /// </summary>
        public void Sync()
        {
            var pins = AllMapPins();
            if (pins == null || Key == null) return;

            if (!_linked)
            {
                for (int i = _records.Count - 1; i >= 0; i--)
                {
                    var r = _records[i];
                    if (r.Dismissed) continue;
                    r.Pin = FindMapPin(pins, r.Position);
                    if (r.Pin == null)
                    {
                        // v1 pins from another world, or a pin deleted while the mod wasn't running.
                        if (r.Legacy) _records.RemoveAt(i);
                        else Dismiss(r);
                    }
                    r.Legacy = false;
                }
                _linked = true;
                _dirty = true;
                return;
            }

            var onMap = new HashSet<Minimap.PinData>(pins);
            foreach (var r in _records)
            {
                if (r.Pin != null && !onMap.Contains(r.Pin))
                {
                    Dismiss(r);
                }
            }
        }

        public bool IsReady { get { return _linked; } }

        private static Minimap.PinData FindMapPin(List<Minimap.PinData> pins, Vector3 pos)
        {
            foreach (var pin in pins)
            {
                if (!pin.m_save) continue;
                if (Mathf.Abs(pin.m_pos.x - pos.x) <= LinkTolerance && Mathf.Abs(pin.m_pos.z - pos.z) <= LinkTolerance)
                    return pin;
            }
            return null;
        }

        // ------------------------------------------------------------------ changes

        public bool HasNearby(PinCategory category, Vector3 pos)
        {
            float merge = Mathf.Max(_settings.PinMergeDistance.Value, MinSameSpotDistance);
            foreach (var r in _records)
            {
                if (r.CategoryId == category.Id && Utils.DistanceXZ(r.Position, pos) < merge) return true;
            }
            return false;
        }

        public void Add(PinCategory category, Vector3 pos)
        {
            if (Minimap.instance == null || !_linked) return;
            pos = new Vector3(Round(pos.x), Round(pos.y), Round(pos.z));
            var pin = GameApi.AddPin(pos, _settings.IconFor(category), LabelFor(category), true, false);
            _records.Add(new Record { CategoryId = category.Id, Position = pos, Pin = pin });
            _dirty = true;
        }

        public void Remove(Record r)
        {
            if (r.Pin != null && Minimap.instance != null) Minimap.instance.RemovePin(r.Pin);
            _records.Remove(r);
            _dirty = true;
        }

        /// <summary>Removes every pin this mod made in this world. Your own pins stay.</summary>
        public int RemoveAll()
        {
            int n = 0;
            foreach (var r in new List<Record>(_records))
            {
                if (r.Pin != null) n++;
                Remove(r);
            }
            return n;
        }

        /// <summary>Removes this mod's pins for categories that are now switched off.</summary>
        public int RemoveDisabled()
        {
            int n = 0;
            foreach (var r in new List<Record>(_records))
            {
                var category = PinCatalog.Get(r.CategoryId);
                if (category != null && _settings.IsEnabled(category)) continue;
                if (r.Pin != null) n++;
                Remove(r);
            }
            return n;
        }

        /// <summary>Brings back the most recently deleted pins, newest first.</summary>
        public int Undelete(int count)
        {
            var newest = _records.Where(r => r.Dismissed).OrderByDescending(r => r.DismissedAt).Take(Math.Max(count, 0)).ToList();
            foreach (var r in newest) _records.Remove(r);
            if (newest.Count > 0) _dirty = true;
            return newest.Count;
        }

        private void Dismiss(Record r)
        {
            r.Pin = null;
            r.Dismissed = true;
            r.DismissedAt = DateTime.UtcNow.Ticks;
            _dirty = true;
        }

        private static long ParseLong(string s)
        {
            long v;
            return long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        /// <summary>Forgets pins you deleted by hand (all, or only those near a point), so they can be pinned again.</summary>
        public int ForgetDismissed(Vector3? near = null, float radius = 0f)
        {
            int n = _records.RemoveAll(r => r.Dismissed &&
                (near == null || Utils.DistanceXZ(r.Position, near.Value) <= radius));
            if (n > 0) _dirty = true;
            return n;
        }

        /// <summary>Applies the current language, custom labels and icons to the pins this mod made.</summary>
        public int RefreshAppearance()
        {
            if (Minimap.instance == null) return 0;
            int n = 0;
            foreach (var r in _records)
            {
                if (r.Pin == null) continue;
                var category = PinCatalog.Get(r.CategoryId);
                if (category == null) continue;

                string label = LabelFor(category);
                var icon = _settings.IconFor(category);
                if (r.Pin.m_name == label && r.Pin.m_type == icon) continue;

                bool isChecked = r.Pin.m_checked;
                Minimap.instance.RemovePin(r.Pin);
                r.Pin = GameApi.AddPin(r.Pin.m_pos, icon, label, true, isChecked);
                n++;
            }
            return n;
        }

        public string LabelFor(PinCategory category)
        {
            return _settings.CustomLabel(category) ?? _localizer.Label(category.Id);
        }

        private static float Round(float v)
        {
            return Mathf.Round(v * 10f) / 10f;
        }
    }
}
