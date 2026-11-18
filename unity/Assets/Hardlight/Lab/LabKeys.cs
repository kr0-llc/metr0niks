using System.Collections.Generic;
using System.Text;
using Hardlight.Runtime;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    public enum LabMode { Arena, Tuning }

    // What the Lab's state is this frame, for the key strip: only the keys that do something now are shown.
    public struct LabState
    {
        public LabMode Mode; public bool Sidebar, CombatOn, HasLast, Playing;
        public string Pick;            // the unit F6 spawns (LabSpawner.Name), when HasLast
        public List<string> Puppet;   // L3: the possessed enemy's controls (LabPossess.Controls); null when driving the mech
    }

    // The Lab's own F-keys (Lab redesign L2, BOARD plan key table) and the bottom key strip. F2 is left free for the game's feedback panel (L5);
    // P possesses (L3). No Lab key is a KeyMap default or one of the game's own F-keys (F1 actor views, F8 reduced effects, F9 autopilot,
    // F11 ink): LabKeys_NoClash pins it.
    public static class LabKeys
    {
        public const Key Sidebar = Key.F3, Mode = Key.F4, Combat = Key.F5, Again = Key.F6, Clear = Key.F7, Possess = Key.P;
        public static readonly Key[] All = { Sidebar, Mode, Combat, Again, Clear, Possess };

        /// <summary>The game action kr0 has bound to P, if any (P then does both: the strip says so).</summary>
        public static Act? PossessClash(KeyMap map)
        {
            foreach (Act a in System.Enum.GetValues(typeof(Act))) if (map.Get(a) == Possess) return a;
            return null;
        }
        public static readonly Key[] GameFKeys = { Key.F1, Key.F2, Key.F8, Key.F9, Key.F11 };

        // The strip's entries in order: "key  what it does". Game keys come from the player's KeyMap (they may be rebound).
        public static List<string> Strip(LabState s, KeyMap map)
        {
            var l = new List<string>();
            l.Add("F3 " + (s.Sidebar ? "hide panel" : "panel"));
            l.Add("F4 " + (s.Mode == LabMode.Arena ? "tuning" : "arena"));
            if (s.Playing) l.Add("F5 " + (s.CombatOn ? "stop combat (shots in flight still land)" : "start combat"));
            if (s.Playing && s.Mode == LabMode.Arena && s.HasLast) l.Add("F6 spawn " + (string.IsNullOrEmpty(s.Pick) ? "again" : s.Pick) + " at aim");
            if (s.Playing) l.Add("F7 clear enemies");
            l.Add("F2 feedback");
            if (s.Sidebar) { l.Add("mouse: click the panel (the mech holds still)"); if (!s.Playing) l.Add("R restart"); return l; }
            if (!s.Playing) { l.Add("R restart"); return l; }
            if (s.Puppet != null) { l.AddRange(s.Puppet); l.Add("R restart"); return l; }   // possessing: only the puppet's controls
            var clash = PossessClash(map);
            if (s.Mode == LabMode.Arena) l.Add("P possess the aimed enemy" + (clash.HasValue ? $" (also {clash.Value}: rebind it)" : ""));
            l.Add($"{map.Label(Act.Forward)}{map.Label(Act.Left)}{map.Label(Act.Back)}{map.Label(Act.Right)} move");
            l.Add("LMB fire"); l.Add("RMB heavy");
            l.Add(map.Label(Act.Dash) + " dash"); l.Add(map.Label(Act.Jet) + " jet");
            l.Add(map.Label(Act.Ability) + " ability"); l.Add(map.Label(Act.Netsight) + " Netsight");
            l.Add("F9 autopilot");
            return l;
        }

        public static string StripText(LabState s, KeyMap map)
        {
            var sb = new StringBuilder();
            foreach (var e in Strip(s, map)) { if (sb.Length > 0) sb.Append("    "); sb.Append(e); }
            return sb.ToString();
        }
    }
}
