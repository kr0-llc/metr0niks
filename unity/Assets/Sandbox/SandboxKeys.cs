using System.Collections.Generic;
using System.Text;
using Hardlight.Runtime;
using UnityEngine.InputSystem;

namespace Metr0niks.Sandbox
{
    /// What the Sandbox is doing this frame, for the key strip: only keys that do something now are shown.
    public struct SandboxState
    {
        public bool Panel, Playing, Paused, Frozen, Watching, FreeCam, CombatOn, HasLast, Possessing, Muted;
        public string Pick;                 // the unit F3 spawns again (when HasLast)
        public List<string> Puppet;         // the possessed enemy's controls; null when not possessing
    }

    // The Sandbox's own keys (kr0 2026-12-02). F2 is the shared feedback modal, F9 the game's autopilot (still works, no longer in the strip: F10 Watch is the Sandbox's way): not ours. Esc is the Sandbox's own pause (the scene has no HlGame to own it). None of these is a
    // KeyMap default or a rebindable key (KeyMap refuses F1 to F12), so a Sandbox press never also drives the mech. P (possess) is LabPossess's own.
    public static class SandboxKeys
    {
        public const Key Pause = Key.Escape, Panel = Key.F6, Again = Key.F3, Freeze = Key.F4, Combat = Key.F5, Clear = Key.F7, Watch = Key.F10, Step = Key.Period, Sound = Key.F12;
        public static readonly Key[] All = { Panel, Again, Freeze, Combat, Clear, Watch, Step, Sound };

        public static List<string> Strip(SandboxState s, KeyMap map)
        {
            var l = new List<string>();
            l.Add("F6 " + (s.Panel ? "hide panel" : "panel"));
            l.Add("F2 feedback");
            l.Add("F12 " + (s.Muted ? "sound on" : "sound off"));
            if (s.Playing && !s.Possessing)
            {
                if (s.HasLast) l.Add("F3 spawn " + (string.IsNullOrEmpty(s.Pick) ? "again" : s.Pick) + " at aim");
                l.Add("F4 " + (s.Frozen ? "unfreeze" : "freeze world"));
                if (s.Frozen) l.Add(". step one tick");
                l.Add(s.CombatOn ? "F5 stop combat" : "F5 start combat (FROZEN)");   // the state, not just the action (kr0 2026-12-09)
                l.Add("F7 clear enemies");
                l.Add("F10 " + (s.Watching ? "take the mech back" : "watch the AI"));
            }
            l.Add(s.Paused ? "Esc resume" : "Esc pause");
            if (s.Panel) { l.Add("mouse: click the panel"); return l; }
            if (s.Possessing && s.Puppet != null)
            {
                l.AddRange(s.Puppet);   // the puppet's own list ends with "P back to your mech": one P entry only (kr0 2026-12-09 playtest, finding 7)
                if (!s.Puppet.Exists(e => e.StartsWith("P ", System.StringComparison.Ordinal))) l.Add("P back to your mech");
                return l;
            }
            if (!s.Playing) { l.Add("R restart"); return l; }
            if (s.FreeCam) { l.Add("hold RMB look"); l.Add("WASD fly"); l.Add("Q/E down/up"); l.Add("Shift fast"); l.Add("wheel speed"); l.Add("Home back to the mech"); }   // LabFlyCam's keys: one fly camera everywhere
            else if (s.Watching) l.Add("the AI plays: the camera follows");
            else
            {
                l.Add("P possess the aimed enemy");
                l.Add($"{map.Label(Act.Forward)}{map.Label(Act.Left)}{map.Label(Act.Back)}{map.Label(Act.Right)} move"); l.Add("LMB fire"); l.Add("RMB heavy");
                l.Add(map.Label(Act.Dash) + " dash"); l.Add(map.Label(Act.Jet) + " jet"); l.Add(map.Label(Act.Ability) + " ability");
            }
            return l;
        }

        /// The longest a strip line may be: at the Sandbox's 22 px text 1920 px holds about 190 characters, so a line wraps at 150 and the strip is at most two or three lines.
        public const int LineChars = 150;

        /// The strip as lines of whole entries, each at most LineChars long (a single longer entry stays whole on its own line).
        public static List<string> StripLines(SandboxState s, KeyMap map, int maxChars = LineChars)
        {
            var lines = new List<string>(); var sb = new StringBuilder();
            foreach (var e in Strip(s, map))
            {
                if (sb.Length > 0 && sb.Length + 4 + e.Length > maxChars) { lines.Add(sb.ToString()); sb.Clear(); }
                if (sb.Length > 0) sb.Append("    ");
                sb.Append(e);
            }
            if (sb.Length > 0) lines.Add(sb.ToString());
            return lines;
        }

        public static string StripText(SandboxState s, KeyMap map)
        {
            var sb = new StringBuilder();
            foreach (var e in Strip(s, map)) { if (sb.Length > 0) sb.Append("    "); sb.Append(e); }
            return sb.ToString();
        }
    }
}
