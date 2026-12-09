using System;
using System.Collections.Generic;
using System.IO;
using Metr0niks.Core;

namespace Hardlight.Dev
{
    // Tab completion and the suggestion list (kr0 2026-11-18). Everything comes from the registry: a command's name, and its Args spec
    // read as positional tokens ("on|off" gives on and off, "PART" gives the part ids through Placeholders). A new command completes with
    // no extra code; a command whose arguments do not fit that shape adds an entry to ArgHints. Read only and local: it never runs a
    // command, so it works the same in solo and co-op (a command this machine would refuse in co-op is marked, not hidden).
    public sealed partial class DevConsole
    {
        public struct Suggestion
        {
            public string Text, Hint; public bool Blocked;
            public override string ToString() => Text;
        }

        static readonly string[] Powers = { "blackout", "decoy", "supply" };
        static readonly string[] Kinds = { "drone", "walker", "sniper", "tick", "bulwark", "boss" };
        static readonly string[] Slots = { "core", "armr", "arml", "shoulder", "legs", "reactor" };
        static readonly string[] OneToFive = { "1", "2", "3", "4", "5" };

        /// Placeholder name in an Args spec -> its values.
        static readonly Dictionary<string, Func<IEnumerable<string>>> Placeholders = new Dictionary<string, Func<IEnumerable<string>>>
        {
            { "PART", PartIds }, { "KIND", () => Kinds }, { "SLOT", () => Slots }, { "PRESET", () => Presets.Keys },
            { "POWER", () => Powers }, { "P1", () => Powers }, { "P2", () => Powers }, { "P3", () => Powers },
            { "NAME", ScenarioNames }, { "KEY", () => SetupKeys }, { "CODE", () => new[] { "supply", "slot3" } },
        };

        /// Commands whose arguments are not positional: (words typed after the name, index of the word being completed) -> values.
        static readonly Dictionary<string, Func<string[], int, IEnumerable<string>>> ArgHints = new Dictionary<string, Func<string[], int, IEnumerable<string>>>
        {
            { "level", (w, i) => i == 1 ? OneToFive : null },
            { "wave", (w, i) => i == 1 ? OneToFive : null },
            { "look", LookHints },
            { "spawn", (w, i) => i == 1 ? Kinds : (Prev(w, i) == "at" || Prev(w, i) == "ahead" || (i >= 3 && w[i - 2].ToLowerInvariant() == "at")) ? null : new[] { "elite", "at", "ahead", "ring" } },
            { "mk", (w, i) => i == 1 ? new[] { "1", "2", "3" } : i == 2 ? Concat(PartIds(), new[] { "weapons", "netsight", "all" }) : null },
            { "scenario", (w, i) => i == 1 ? Concat(ScenarioNames(), new[] { "dump" }) : null },
            { "check", (w, i) => i == 1 ? new[] { "stall", "watch" } : i == 2 && Prev(w, i) == "watch" ? new[] { "on", "off" } : null },
            { "tune", (w, i) => i == 1 ? new[] { "reset", "profile", "MechScale", "GunRange", "DroneSight", "DroneRange", "WalkerEngage" } : null },
            { "cast", (w, i) => i == 1 ? Powers : i == 2 ? new[] { "ahead" } : null },
            { "tutorial", (w, i) => i == 1 ? new[] { "on", "skip", "beat" } : i == 2 && Prev(w, i) == "beat" ? new[] { "1", "2", "3", "4", "5" } : null },
            { "droids", (w, i) => i == 1 ? new[] { "list", "fix", "spawn" } : i == 2 && Prev(w, i) == "spawn" ? new[] { "repair", "overclock" } : i == 3 && Prev(w, i - 1) == "spawn" ? new[] { "broken" } : null },
            { "libcams", (w, i) => i == 1 ? new[] { "break" } : i == 2 && Prev(w, i) == "break" ? new[] { "all", "0", "1", "2" } : null },
            { "relays", (w, i) => i == 1 ? new[] { "splice", "tp" } : i == 2 ? (Prev(w, i) == "splice" ? new[] { "all", "0", "1", "2", "3" } : Prev(w, i) == "tp" ? new[] { "0", "1", "2", "3" } : null) : null },
            { "tp", (w, i) => i == 1 ? new[] { "pod", "enemy" } : null },
            { "setup", SetupHints },
        };

        static string Prev(string[] w, int i) => i >= 1 && i - 1 < w.Length ? w[i - 1].ToLowerInvariant() : "";
        static IEnumerable<string> PartIds() { foreach (var p in Parts.All) yield return p.Id; }
        static IEnumerable<string> Concat(IEnumerable<string> a, IEnumerable<string> b) { foreach (var x in a) yield return x; foreach (var x in b) yield return x; }

        static IEnumerable<string> ScenarioNames()
        {
            string[] files;
            try { files = Directory.Exists(ScenarioDir) ? Directory.GetFiles(ScenarioDir, "*.json") : new string[0]; } catch (Exception) { files = new string[0]; }
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files) yield return Path.GetFileNameWithoutExtension(f);
        }

        static IEnumerable<string> LookHints(string[] w, int i)
        {
            if (i == 1)
            {
                var all = new List<string> { "old", "new", "statefleet", "quality", "celband", "celline", "celenemy", "facadefade", "sodium", "roofvariety", "grime", "lineweight", "kitwalls", "heroes", "smoke", "ground", "undercity", "uchousing", "smog" };
                foreach (var n in Hardlight.Runtime.Dressing.LookProfile.Names) if (!all.Contains(n)) all.Add(n);
                return all;
            }
            if (i != 2) return null;
            switch (Prev(w, i))
            {
                case "old": case "new": return null;
                case "night": return new[] { "auto", "on", "off" };
                case "statefleet": return new[] { "0", "1", "2" };
                case "quality": return new[] { "low", "high" };
                case "kitwalls": return new[] { "warm", "slate" };
                case "lineweight": return null;
                case "celband": case "celline": case "celenemy": case "facadefade": case "sodium": case "roofvariety": case "grime": return null;
                default: return new[] { "on", "off" };
            }
        }

        // setup KEY VALUE ...: a key, or the value of the key just typed
        static IEnumerable<string> SetupHints(string[] w, int i)
        {
            switch (Prev(w, i))
            {
                case "level": case "wave": return OneToFive;
                case "mk": case "netmk": return new[] { "1", "2", "3" };
                case "loadout": return Presets.Keys;
                case "fit": return Slots;
                case "spawn": return Kinds;
                case "hand": return Powers;
                case "item": return Concat(PartIds(), new[] { "supply", "slot3" });
                case "cam": return CameraNames;
                case "infinite": return new[] { "heat", "bandwidth", "ammo" };
                case "god": case "freeze": case "truckgod": case "check": return Concat(new[] { "on", "off" }, SetupKeys);
                case "seed": case "elites": case "bw": case "scrap": case "rscrap": return null;
            }
            if (i >= 2) { var pp = w[i - 2].ToLowerInvariant(); if (pp == "fit") return PartIds(); if (pp == "hand") return Powers; if (pp == "infinite") return new[] { "on", "off" }; }
            return SetupKeys;
        }

        // The literal words and placeholder values one Args token allows ("[on|off]", "PART", "warden|juggernaut").
        static IEnumerable<string> SpecValues(string token)
        {
            foreach (var alt in token.Trim('[', ']').Split('|'))
            {
                if (alt.Length == 0 || alt.Contains("..") || alt.StartsWith("<")) continue;
                if (Placeholders.TryGetValue(alt, out var f)) { foreach (var v in f()) yield return v; continue; }
                bool literal = true;
                foreach (var ch in alt) if (!(char.IsLower(ch) || char.IsDigit(ch))) { literal = false; break; }
                if (literal) yield return alt;
            }
        }

        IEnumerable<string> ArgValues(Cmd c, string[] words, int index)
        {
            if (ArgHints.TryGetValue(c.Name, out var hint)) return hint(words, index) ?? new string[0];
            var spec = c.Args.Replace("[", " ").Replace("]", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return index - 1 < spec.Length ? SpecValues(spec[index - 1]) : new string[0];
        }

        /// The suggestions for the word under the cursor (the end of the line): command names first, then that command's arguments.
        public List<Suggestion> Suggest(string line, int max = 40)
        {
            var res = new List<Suggestion>();
            Split(line, out _, out var words, out int index, out var partial);
            if (index == 0)
            {
                foreach (var c in cmds)
                    if (c.Name.StartsWith(partial, StringComparison.Ordinal))
                        res.Add(new Suggestion { Text = c.Name, Hint = (c.Args.Length > 0 ? c.Args + "  " : "") + c.Help, Blocked = Ctx.Net && Refuse(c) != null });
            }
            else
            {
                var c = Find(words[0]); if (c == null) return res;
                bool blocked = Ctx.Net && Refuse(c) != null;
                var seen = new HashSet<string>();
                foreach (var v in ArgValues(c, words, index))
                    if (v.StartsWith(partial, StringComparison.OrdinalIgnoreCase) && seen.Add(v)) res.Add(new Suggestion { Text = v, Blocked = blocked });
            }
            if (res.Count > max) res.RemoveRange(max, res.Count - max);
            return res;
        }

        /// The usage line of the command being typed ("spawn KIND [elite] ..."), or null while the name is still being typed.
        public string Usage(string line)
        {
            Split(line, out _, out var words, out int index, out _);
            if (index == 0) return null;
            var c = Find(words[0]); if (c == null) return null;
            var no = Ctx.Net ? Refuse(c) : null;
            return c.Name + (c.Args.Length > 0 ? " " + c.Args : "") + " - " + c.Help + (no != null ? "  (" + no.Substring(7) + ")" : "");
        }

        /// What Tab does: one match completes the word and adds a space; several extend it to their common prefix.
        public string Complete(string line)
        {
            var s = Suggest(line, int.MaxValue);
            if (s.Count == 0) return line;
            Split(line, out var head, out _, out _, out var partial);
            if (s.Count == 1) return head + s[0].Text + " ";
            string pre = s[0].Text;
            foreach (var x in s) { int n = 0; while (n < pre.Length && n < x.Text.Length && char.ToLowerInvariant(pre[n]) == char.ToLowerInvariant(x.Text[n])) n++; pre = pre.Substring(0, n); }
            return pre.Length > partial.Length ? head + pre : line;
        }

        /// The line with its last word replaced by `word` and a space (cycling through the list with repeated Tab).
        public static string Replace(string line, string word) { Split(line, out var head, out _, out _, out _); return head + word + " "; }

        Cmd Find(string name) { name = name.ToLowerInvariant(); foreach (var c in cmds) if (c.Name == name) return c; return null; }

        // head = everything before the word being completed; words = the last command's words; index = which word (0 = the name); partial = its typed part
        static void Split(string line, out string head, out string[] words, out int index, out string partial)
        {
            line = line ?? "";
            int semi = line.LastIndexOfAny(new[] { ';', '\n' });
            var seg = line.Substring(semi + 1);
            words = seg.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            bool fresh = seg.Length == 0 || char.IsWhiteSpace(seg[seg.Length - 1]);
            index = fresh ? words.Length : Math.Max(0, words.Length - 1);
            partial = fresh || words.Length == 0 ? "" : words[words.Length - 1];
            head = line.Substring(0, line.Length - partial.Length);
            if (index == 0) partial = partial.ToLowerInvariant();
        }
    }
}
