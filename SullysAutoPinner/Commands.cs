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
            "autopinner undelete [count] - bring back the last pin(s) you deleted by hand (default 1)\n" +
            "autopinner restore [meters] - bring back all pins you deleted, or only those nearby\n" +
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
                    case "undelete":
                    {
                        // "autopinner undelete" brings back the last pin you deleted, "autopinner undelete 3" the last 3.
                        int count = 1;
                        if (args.Length > 2) int.TryParse(args[2], out count);
                        int n = plugin.Store.Undelete(count);
                        ctx.AddString(n == 0 ? "No deleted pins to bring back."
                            : "Bringing back the last " + n + " deleted pin" + (n == 1 ? "" : "s") + ". They reappear as you get near them.");
                        plugin.ScanNow();
                        break;
                    }
                    case "restore":
                    case "forget":
                    {
                        // "autopinner restore" brings back every pin you deleted in this world,
                        // "autopinner restore 50" only those within 50 meters of you.
                        int n;
                        float r;
                        if (args.Length > 2 && player != null &&
                            float.TryParse(args[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r))
                        {
                            n = plugin.Store.ForgetDismissed(player.transform.position, r);
                            ctx.AddString("Restoring " + n + " deleted pins within " + r + "m. They come back as you get near them.");
                        }
                        else
                        {
                            n = plugin.Store.ForgetDismissed();
                            ctx.AddString("Restoring " + n + " deleted pins. They come back as you get near them.");
                        }
                        plugin.ScanNow();
                        break;
                    }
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
