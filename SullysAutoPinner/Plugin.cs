// Sully's Auto Pinner v2.0
//
// Pins ores, plants, dungeons and other points of interest on your map as you explore.
// Every setting lives in BepInEx/config/sullys.autopinner.cfg, so r2modman, Thunderstore Mod Manager
// and Configuration Manager all work with it.

using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SullysAutoPinner
{
    [BepInPlugin(Guid, Name, Version)]
    public class SullysAutoPinnerPlugin : BaseUnityPlugin
    {
        // Same GUID as v1 so the existing config file is kept and upgraded.
        public const string Guid = "sullys.autopinner";
        public const string Name = "Sullys Auto Pinner";
        public const string Version = "2.0.0";

        private const float LinkDelay = 5f;          // seconds after spawning before matching saved pins to the map
        private const float SaveEvery = 60f;
        private const float ConfigFileCheckEvery = 3f;

        public static SullysAutoPinnerPlugin Instance { get; private set; }

        public ManualLogSource Log { get { return Logger; } }
        public Settings Settings { get; private set; }
        public PinStore Store { get; private set; }
        public Scanner Scanner { get; private set; }

        private Localizer _localizer;
        private Harmony _harmony;
        private bool _settingsChanged;
        private float _worldOpenedAt;
        private bool _namesChecked;
        private float _nextScan;
        private float _nextSave;
        private float _nextConfigCheck;
        private DateTime _configWriteTime;

        private void Awake()
        {
            Instance = this;
            Settings = new Settings(Config, Logger);
            _localizer = new Localizer(Logger);
            Store = new PinStore(Logger, Settings, _localizer);
            Scanner = new Scanner(Logger, Settings, Store);

            Settings.Changed += () => _settingsChanged = true;
            _configWriteTime = ConfigWriteTime();

            _harmony = new Harmony(Guid);
            _harmony.PatchAll(typeof(Commands));

            NoteLegacyFolder();
            Logger.LogInfo(Name + " " + Version + " loaded. Settings: " + Config.ConfigFilePath);
        }

        private float _nextErrorLog;

        private void Update()
        {
            // A problem in the mod must never break the game. Log it (at most every 10 seconds) and carry on.
            try
            {
                Tick();
            }
            catch (Exception ex)
            {
                if (Time.time >= _nextErrorLog)
                {
                    _nextErrorLog = Time.time + 10f;
                    Logger.LogError(ex);
                }
            }
        }

        private void Tick()
        {
            WatchConfigFile();

            string key = CurrentWorldKey();
            if (key == null)
            {
                if (Store.Key != null) Store.Close(); // logged out
                return;
            }

            if (key != Store.Key)
            {
                _localizer.Load(Settings.Language.Value);
                Store.Open(key);
                _worldOpenedAt = Time.time;
                _namesChecked = false;
                _nextScan = Time.time + LinkDelay + 1f;
                _nextSave = Time.time + SaveEvery;
                return;
            }

            if (!Store.IsReady)
            {
                if (Time.time - _worldOpenedAt >= LinkDelay)
                {
                    Store.Sync();
                    _settingsChanged = true; // apply current names and icons to pins from last time (and from v1)
                }
                return;
            }

            if (!_namesChecked && ZNetScene.instance != null)
            {
                _namesChecked = true;
                if (Settings.CheckNamesOnLoad.Value) NameTools.CheckNames(Scanner, Logger);
            }

            if (_settingsChanged)
            {
                _settingsChanged = false;
                _localizer.Load(Settings.Language.Value);
                Scanner.Rebuild();
                int n = Store.RefreshAppearance();
                Logger.LogInfo("Settings applied. Updated the name or icon of " + n + " pins.");
            }

            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + Settings.ScanInterval.Value;
                Store.Sync();
                if (Settings.Enabled.Value) Scanner.Scan(Player.m_localPlayer.transform.position);
            }

            if (Time.time >= _nextSave)
            {
                _nextSave = Time.time + SaveEvery;
                Store.Save();
            }
        }

        public void ScanNow()
        {
            _nextScan = 0f;
        }

        private void OnApplicationQuit()
        {
            Store?.Save();
        }

        private void OnDestroy()
        {
            Store?.Save();
            _harmony?.UnpatchSelf();
        }

        /// <summary>One key per world and character, so pins never leak between them.</summary>
        private static string CurrentWorldKey()
        {
            if (Player.m_localPlayer == null || Minimap.instance == null || ZNet.instance == null || Game.instance == null)
                return null;
            var profile = Game.instance.GetPlayerProfile();
            if (profile == null) return null;
            return ZNet.instance.GetWorldUID() + "_" + profile.GetPlayerID();
        }

        /// <summary>
        /// Picks up edits made to the .cfg file while the game is running (for example in r2modman's
        /// config editor). Runs on the main thread, unlike v1's file watcher.
        /// </summary>
        private void WatchConfigFile()
        {
            if (Time.time < _nextConfigCheck) return;
            _nextConfigCheck = Time.time + ConfigFileCheckEvery;

            var t = ConfigWriteTime();
            if (t == _configWriteTime) return;
            _configWriteTime = t;
            try
            {
                Config.Reload();
                _configWriteTime = ConfigWriteTime();
                _settingsChanged = true;
                Logger.LogInfo("Settings file changed on disk, reloaded.");
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Could not reload settings: " + ex.Message);
            }
        }

        private DateTime ConfigWriteTime()
        {
            try { return File.Exists(Config.ConfigFilePath) ? File.GetLastWriteTimeUtc(Config.ConfigFilePath) : DateTime.MinValue; }
            catch { return DateTime.MinValue; }
        }

        private void NoteLegacyFolder()
        {
            string legacy = Path.Combine(Paths.ConfigPath, "SullysAutoPinnerFiles");
            if (!Directory.Exists(legacy)) return;
            Logger.LogWarning("Found the v1 folder " + legacy + ". v2 no longer uses it: all settings are in " +
                              Path.GetFileName(Config.ConfigFilePath) + ". v1 pins are taken over the first time you load each world. " +
                              "Custom translations go in " + Localizer.TranslationsFolder + ". You can delete the old folder once you have " +
                              "loaded your worlds.");
        }
    }
}
