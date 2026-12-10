using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace SullysAutoPinner
{
    /// <summary>
    /// Console commands (press F5 in game). These replace the v1 "set this to true to clear" settings.
    /// None of them need cheats or devcommands.
    /// </summary>
    [HarmonyPatch(typeof(Terminal), "InitTerminal")]
    public static class Commands
    {
        private const string Help =
            "autopinner names [meters]  - list the real names of everything near you (default 30m)\n" +
            "autopinner check           - check the pin list against this version of the game\n" +
            "autopinner dump            - write every prefab and location name to a file\n" +
            "autopinner clean           - remove this mod's pins for types you switched off\n" +
            "autopinner clear           - remove every pin this mod made in this world (your own pins stay)\n" +
            "autopinner forget          - allow pins you deleted by hand to be placed again\n" +
            "autopinner rescan          - scan now";

        [HarmonyPostfix]
        public static void Postfix()
        {
            // Never let a problem here break the game's console (and with it the main menu).
            try
            {
                Register();
            }
            catch (System.Exception ex)
            {
                SullysAutoPinnerPlugin.Instance?.Log.LogWarning("Console commands not available: " + ex);
            }
        }

        // ConsoleCommand's constructor gains optional parameters between game versions, and a direct call
        // compiled against one version throws MissingMethodException on another. Find it by reflection instead.
        private static void Register()
        {
            Terminal.ConsoleEvent handler = Run;
            foreach (var ctor in typeof(Terminal.ConsoleCommand).GetConstructors())
            {
                var ps = ctor.GetParameters();
                if (ps.Length < 3 || ps[0].ParameterType != typeof(string) || ps[1].ParameterType != typeof(string) ||
                    ps[2].ParameterType != typeof(Terminal.ConsoleEvent)) continue;

                var values = new object[ps.Length];
                values[0] = "autopinner";
                values[1] = "Sully's Auto Pinner tools. Type 'autopinner help'.";
                values[2] = handler;
                for (int i = 3; i < ps.Length; i++)
                {
                    values[i] = GameApi.DefaultFor(ps[i]);
                }
                ctor.Invoke(values);
                return;
            }
            throw new System.MissingMethodException("Terminal.ConsoleCommand constructor not found");
        }

        private static void Run(Terminal.ConsoleEventArgs args)
        {
            {
                var plugin = SullysAutoPinnerPlugin.Instance;
                var ctx = args.Context;
                if (plugin == null || ctx == null) return;

                string sub = args.Length > 1 ? args[1].ToLowerInvariant() : "help";
                var player = Player.m_localPlayer;

                switch (sub)
                {
                    case "names":
                    {
                        if (player == null) { ctx.AddString("Load into a world first."); return; }
                        float radius = 30f;
                        if (args.Length > 2) float.TryParse(args[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out radius);
                        var lines = NameTools.Nearby(player.transform.position, radius);
                        ctx.AddString("Names within " + radius + "m (" + lines.Count + "):");
                        foreach (var line in lines.Take(40)) ctx.AddString(line);
                        if (lines.Count > 40) ctx.AddString("... " + (lines.Count - 40) + " more in the BepInEx log.");
                        plugin.Log.LogInfo("[names] within " + radius + "m:\n" + string.Join("\n", lines.ToArray()));
                        break;
                    }
                    case "check":
                    {
                        var missing = NameTools.CheckNames(plugin.Scanner, plugin.Log);
                        ctx.AddString(missing.Count == 0
                            ? "All pin names exist in this version of Valheim."
                            : missing.Count + " names not found: " + string.Join(", ", missing.ToArray()));
                        break;
                    }
                    case "dump":
                        ctx.AddString("Wrote " + NameTools.DumpAll() + " names to " + NameTools.DumpFile);
                        break;
                    case "clean":
                        ctx.AddString("Removed " + plugin.Store.RemoveDisabled() + " pins for switched-off types.");
                        break;
                    case "clear":
                        ctx.AddString("Removed " + plugin.Store.RemoveAll() + " auto pins. Your own pins were not touched.");
                        break;
                    case "forget":
                        ctx.AddString("Forgot " + plugin.Store.ForgetDismissed() + " deleted pins. They can be pinned again.");
                        break;
                    case "rescan":
                        plugin.ScanNow();
                        ctx.AddString("Scanning.");
                        break;
                    default:
                        foreach (var line in Help.Split('\n')) ctx.AddString(line);
                        break;
                }
            }
        }
    }
}
