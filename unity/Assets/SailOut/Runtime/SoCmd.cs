using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SailOut
{
    // Marks a static method string Name(string[] args) as a console command. Any script in a SailOut or game assembly can add its own:
    //   [SoCommand("heal", "refill armour", Args = "on|off;@levels")]   // arguments by position, ';' apart; '|' lists words; @name is a registered completer
    //   static string Heal(string[] a) { ... return "done"; }
    // Or at runtime: SoCmd.Register(new SoCmd.Cmd { ... }).
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SoCommandAttribute : Attribute
    {
        public string Name, Help, Usage, Args;
        public SoCommandAttribute(string name, string help) { Name = name; Help = help; }
    }

    public static class SoCmd
    {
        public sealed class Cmd
        {
            public string Name, Help, Usage;
            public Func<string[], string> Run;
            // arg index, args typed so far (the token being typed last, maybe empty) -> candidate words
            public Func<int, string[], IEnumerable<string>> Complete;
        }

        public static readonly SortedDictionary<string, Cmd> All = new SortedDictionary<string, Cmd>(StringComparer.OrdinalIgnoreCase);
        // Named completers for [SoCommand(Args = "@levels")]
        public static readonly Dictionary<string, Func<IEnumerable<string>>> Completers = new Dictionary<string, Func<IEnumerable<string>>>(StringComparer.OrdinalIgnoreCase);
        static bool scanned;

        public static void Register(Cmd c) { All[c.Name] = c; }

        public static void Scan()
        {
            if (scanned) return;
            scanned = true;
            Completers["bool"] = () => new[] { "on", "off" };
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string n = asm.GetName().Name;
                if (!(n.StartsWith("SailOut") || n.StartsWith("Assembly-CSharp"))) continue;
                Type[] types;
                try { types = asm.GetTypes(); } catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                foreach (var t in types)
                    foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        var a = m.GetCustomAttribute<SoCommandAttribute>();
                        if (a == null) continue;
                        var run = (Func<string[], string>)Delegate.CreateDelegate(typeof(Func<string[], string>), m, false);
                        if (run == null) continue;
                        var slots = string.IsNullOrEmpty(a.Args) ? new string[0] : a.Args.Split(';');
                        All[a.Name] = new Cmd
                        {
                            Name = a.Name, Help = a.Help, Usage = a.Usage ?? (a.Name + (slots.Length > 0 ? " " + string.Join(" ", slots.Select(s => "<" + s.TrimStart('@') + ">")) : "")),
                            Run = run, Complete = (i, args) => Slot(slots, i)
                        };
                    }
            }
        }

        static IEnumerable<string> Slot(string[] slots, int i)
        {
            if (i >= slots.Length) return Array.Empty<string>();
            string s = slots[i];
            if (s.StartsWith("@")) return Completers.TryGetValue(s.Substring(1), out var f) ? f() : Array.Empty<string>();
            return s.Split('|');
        }

        // Splits a line into words; double quotes keep spaces together. A trailing space adds an empty last word.
        public static List<string> Split(string line)
        {
            var list = new List<string>(); var sb = new System.Text.StringBuilder(); bool q = false, any = false;
            foreach (char c in line)
            {
                if (c == '"') { q = !q; any = true; continue; }
                if (c == ' ' && !q) { if (any) { list.Add(sb.ToString()); sb.Clear(); any = false; } continue; }
                sb.Append(c); any = true;
            }
            if (any) list.Add(sb.ToString());
            else if (line.EndsWith(" ")) list.Add("");
            return list;
        }
    }
}
