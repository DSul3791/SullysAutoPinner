using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SullysAutoPinner;
using BepInEx.Configuration;

public class PinManager
{
    private const int PinFlushThreshold = 50;

    private readonly HashSet<string> _pinHashes = new HashSet<string>();
    private readonly ModConfig _config;
    private readonly ManualLogSource _logger;
    private readonly LocalizationManager _localizationManager;
    private readonly List<Tuple<Vector3, string>> _currentPins = new List<Tuple<Vector3, string>>();
    private readonly List<Tuple<Vector3, string>> _newPins = new List<Tuple<Vector3, string>>();

    private float _lastSaveTime;

    private static readonly string SaveFolder = Path.Combine(Paths.ConfigPath, "SullysAutoPinnerFiles");
    private static readonly string PinsFilePath = Path.Combine(SaveFolder, "Pins.txt");

    public PinManager(ModConfig config, ManualLogSource logger, LocalizationManager localizationManager)
    {
        _config = config;
        _logger = logger;
        _localizationManager = localizationManager;
        Directory.CreateDirectory(Path.GetDirectoryName(PinsFilePath));
        LoadPinsFromFile();
    }
    public void ReloadConfig()
    {
        // Reapply any config-driven behavior here if needed
        // Currently empty — included for future support
    }

    private static MethodInfo _addPinMethod;
    private static ParameterInfo[] _addPinParams;
    private static bool _addPinResolved;

    private void InvokeAddPin(Vector3 pos, Minimap.PinType icon, string name, bool save, bool isChecked)
    {
        if (!_addPinResolved)
        {
            _addPinResolved = true;
            _addPinMethod = typeof(Minimap)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m => m.Name == "AddPin")
                .Select(m => new { Method = m, Params = m.GetParameters() })
                .Where(x => x.Params.Length >= 5 &&
                            x.Params[0].ParameterType == typeof(Vector3) &&
                            x.Params[1].ParameterType == typeof(Minimap.PinType) &&
                            x.Params[2].ParameterType == typeof(string) &&
                            x.Params[3].ParameterType == typeof(bool) &&
                            x.Params[4].ParameterType == typeof(bool))
                .OrderBy(x => x.Params.Length)
                .Select(x => x.Method)
                .FirstOrDefault();

            if (_addPinMethod != null)
            {
                _addPinParams = _addPinMethod.GetParameters();
            }
        }

        if (_addPinMethod != null && _addPinParams != null)
        {
            var args = new object[_addPinParams.Length];
            args[0] = pos;
            args[1] = icon;
            args[2] = name;
            args[3] = save;
            args[4] = isChecked;

            for (int i = 5; i < _addPinParams.Length; i++)
            {
                var p = _addPinParams[i];
                if (p.HasDefaultValue)
                {
                    args[i] = p.DefaultValue;
                }
                else if (p.ParameterType.IsValueType)
                {
                    args[i] = Activator.CreateInstance(p.ParameterType);
                }
                else
                {
                    args[i] = null;
                }
            }

            _addPinMethod.Invoke(Minimap.instance, args);
            return;
        }

        Minimap.instance.AddPin(pos, icon, name, save, isChecked);
    }

    public void TryAddPin(Vector3 pos, string label, Minimap.PinType icon)
    {
        if (Minimap.instance == null) return;

        Vector3 roundedPos = RoundTo0_1(pos);
        string labelUpper = label.ToUpperInvariant();
        string hash = GetPinHash(roundedPos, labelUpper);

        if (_pinHashes.Contains(hash)) return;

        foreach (var existing in _currentPins)
        {
            if (Vector3.Distance(existing.Item1, roundedPos) < _config.PinMergeDistance.Value &&
                string.Equals(existing.Item2, labelUpper, StringComparison.OrdinalIgnoreCase))
                return;
        }

        string localizedLabel = _localizationManager.GetLabel(labelUpper);
        InvokeAddPin(roundedPos, icon, localizedLabel, true, false);

        _newPins.Add(new Tuple<Vector3, string>(roundedPos, labelUpper));
        _currentPins.Add(new Tuple<Vector3, string>(roundedPos, labelUpper));
        _pinHashes.Add(hash);

        if (_config.EnablePinSaving.Value && _newPins.Count >= PinFlushThreshold)
        {
            SavePinsToFile();
        }
    }

    public void TryPeriodicSave()
    {
        if (!_config.EnablePinSaving.Value || _newPins.Count == 0) return;

        if (_newPins.Count >= PinFlushThreshold || Time.time - _lastSaveTime > _config.SaveInterval.Value)
        {
            SavePinsToFile();
        }
    }

    public void SaveImmediate()
    {
        if (_config.EnablePinSaving.Value)
        {
            SavePinsToFile();
        }
    }

    public void RemoveAllPins()
    {
        if (Minimap.instance == null) return;
        _pinHashes.Clear();

        try
        {
            File.WriteAllText(PinsFilePath, string.Empty);
            _logger.LogWarning("SullysAutoPinner >>> All Map Pins Removed - Pin history file emptied.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning("SullysAutoPinner >>> Failed to clear Pins.txt: " + ex.Message);
            return;
        }

        var allPins = AccessTools.Field(typeof(Minimap), "m_pins").GetValue(Minimap.instance) as List<Minimap.PinData>;
        if (allPins == null) return;

        foreach (var pin in allPins.ToList())
        {
            Minimap.instance.RemovePin(pin);
        }

        _currentPins.Clear();
        _newPins.Clear();
        _pinHashes.Clear();

        _logger.LogWarning($"SullysAutoPinner >>> All Map Pins Removed: {allPins.Count} pins removed from the map.");
    }

    public void RemoveUnwantedPins(ModConfig config)
    {
        if (Minimap.instance == null) return;

        var allPins = AccessTools.Field(typeof(Minimap), "m_pins").GetValue(Minimap.instance) as List<Minimap.PinData>;
        if (allPins == null) return;

        // Step 1: Build a set of all canonical keys whose config toggle is currently disabled
        var disabledKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entryInfo in PinScanner.PinLabelMap.AllEntries())
        {
            string configKey = entryInfo.SettingKey;
            var field = typeof(ModConfig).GetField(configKey, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (field == null || field.FieldType != typeof(ConfigEntry<bool>)) continue;

            var entry = (ConfigEntry<bool>)field.GetValue(config);
            if (entry != null && !entry.Value)
            {
                disabledKeys.Add(configKey.ToUpperInvariant());
            }
        }

        // Step 2: Only remove saved player-icon pins that resolve to a disabled mod key
        // (never touches custom player pins, boss pins, traders, beds, or death markers)
        var toRemove = new List<Minimap.PinData>();

        foreach (var pin in allPins)
        {
            if (pin == null || !pin.m_save) continue;
            if (!IsPlayerPinIcon(pin.m_type)) continue;

            if (_localizationManager.TryResolveCanonicalKey(pin.m_name, out string canonicalKey) &&
                disabledKeys.Contains(canonicalKey))
            {
                toRemove.Add(pin);
            }
        }

        foreach (var pin in toRemove)
        {
            Minimap.instance.RemovePin(pin);
        }

        _logger.LogWarning($"[SullysAutoPinner] Removed {toRemove.Count} disabled mod pins from the map (manual pins preserved).");
    }

    private bool IsLabelEnabled(string label, ModConfig config)
    {
        if (!PinScanner.PinLabelMap.LabelToSettingInfo.TryGetValue(label, out var settingInfo))
            return true;

        var field = typeof(ModConfig).GetField(settingInfo.SettingKey);
        if (field == null || field.FieldType != typeof(ConfigEntry<bool>))
            return true;

        var entry = (ConfigEntry<bool>)field.GetValue(config);
        return entry.Value;
    }

    private void SavePinsToFile()
    {
        try
        {
            using (StreamWriter writer = File.AppendText(PinsFilePath))
            {
                foreach (var pin in _newPins)
                {
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:F1}|{1:F1}|{2:F1}|{3}",
                        pin.Item1.x, pin.Item1.y, pin.Item1.z, pin.Item2));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("SullyAutoPinner >>> Error saving pins: " + ex.Message);
        }

        _newPins.Clear();
        _lastSaveTime = Time.time;
    }

    private void LoadPinsFromFile()
    {
        try
        {
            if (!File.Exists(PinsFilePath)) return;

            string[] lines = File.ReadAllLines(PinsFilePath);
            foreach (var line in lines)
            {
                var parts = line.Split('|');
                if (parts.Length != 4) continue;

                if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) continue;
                if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) continue;
                if (!float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)) continue;
                string label = parts[3].Trim().ToUpperInvariant();

                Vector3 pos = RoundTo0_1(new Vector3(x, y, z));
                string hash = GetPinHash(pos, label);

                _pinHashes.Add(hash);
                _currentPins.Add(new Tuple<Vector3, string>(pos, label));
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning("SullyAutoPinner >>> Error loading pins: " + ex.Message);
        }
    }

    private string GetPinHash(Vector3 pos, string label)
    {
        Vector3 rounded = RoundTo0_1(pos);
        return string.Format(CultureInfo.InvariantCulture, "{0}:{1:F1},{2:F1},{3:F1}", label.ToUpperInvariant(), rounded.x, rounded.y, rounded.z);
    }

    private Vector3 RoundTo0_1(Vector3 v)
    {
        return new Vector3(
            Mathf.Round(v.x * 10f) / 10f,
            Mathf.Round(v.y * 10f) / 10f,
            Mathf.Round(v.z * 10f) / 10f
        );
    }

    public int UpdateExistingPinTranslations()
    {
        if (Minimap.instance == null) return 0;

        var allPins = AccessTools.Field(typeof(Minimap), "m_pins").GetValue(Minimap.instance) as List<Minimap.PinData>;
        if (allPins == null || allPins.Count == 0) return 0;

        var toReplace = new List<Tuple<Minimap.PinData, string>>();

        foreach (var pin in allPins)
        {
            if (pin == null || !pin.m_save) continue;
            if (!IsPlayerPinIcon(pin.m_type)) continue;

            if (!_localizationManager.TryResolveCanonicalKey(pin.m_name, out string canonicalKey))
                continue;

            string targetLabel = _localizationManager.GetLabel(canonicalKey);
            if (string.IsNullOrWhiteSpace(targetLabel))
                continue;

            if (!string.Equals(pin.m_name, targetLabel, StringComparison.Ordinal))
            {
                toReplace.Add(new Tuple<Minimap.PinData, string>(pin, targetLabel));
            }
        }

        foreach (var item in toReplace)
        {
            var oldPin = item.Item1;
            string newLabel = item.Item2;
            Vector3 pos = oldPin.m_pos;
            Minimap.PinType type = oldPin.m_type;
            bool save = oldPin.m_save;
            bool isChecked = oldPin.m_checked;

            Minimap.instance.RemovePin(oldPin);
            InvokeAddPin(pos, type, newLabel, save, isChecked);
        }

        if (toReplace.Count > 0)
        {
            _logger.LogWarning($"[SullysAutoPinner] Updated translations for {toReplace.Count} existing map pins to '{_localizationManager.CurrentLanguage}'.");
        }

        return toReplace.Count;
    }

    private static bool IsPlayerPinIcon(Minimap.PinType type)
    {
        return type == Minimap.PinType.Icon0 ||
               type == Minimap.PinType.Icon1 ||
               type == Minimap.PinType.Icon2 ||
               type == Minimap.PinType.Icon3 ||
               type == Minimap.PinType.Icon4;
    }

    public void RemoveNearbyFallbackPins(Vector3 center, float radius)
    {
        if (Minimap.instance == null) return;

        var allPins = AccessTools.Field(typeof(Minimap), "m_pins").GetValue(Minimap.instance) as List<Minimap.PinData>;
        if (allPins == null) return;

        var toRemove = new List<Minimap.PinData>();

        var knownLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entryInfo in PinScanner.PinLabelMap.AllEntries())
        {
            knownLabels.Add(entryInfo.SettingKey);
            knownLabels.Add(_localizationManager.GetLabel(entryInfo.SettingKey.ToUpperInvariant()));
        }

        foreach (var pin in allPins)
        {
            if (Vector3.Distance(center, pin.m_pos) > radius)
                continue;

            string label = pin.m_name;
            if (!knownLabels.Contains(label) && !PinScanner.PinLabelMap.LabelToSettingInfo.ContainsKey(label))
            {
                toRemove.Add(pin);
            }
        }

        foreach (var pin in toRemove)
        {
            Minimap.instance.RemovePin(pin);
        }

        _logger.LogWarning($"Removed {toRemove.Count} fallback pins within {radius}m.");
    }
}
