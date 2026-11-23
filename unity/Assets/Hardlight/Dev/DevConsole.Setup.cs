using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Dev
{
    // Setting up a scene for QA (plan "Break-it QA agent and dev console scenarios", 2026-11-18): mk, item, setup, scenarios,
    // scenario (and scenario dump) and check. Registered by RegisterSetup at the end of Register, so DevConsole.cs keeps one line.
    // Scenarios and setup in a networked session sit behind DevScenario.CoopEnabled (TDD-D42 Accepted, on by default): with the
    // switch off, they answer "off in co-op" as `scenario` always did.
    public sealed partial class DevConsole
    {
        /// The scenario applied last (a file or `setup`): what `scenario dump` writes.
        public DevScenario LastScenario;

        /// The invariant oracles (`check`); DevWatch runs them once a raid second while `check watch on`.
        public readonly DevChecks Checks = new DevChecks();

        public static readonly string[] SetupKeys = { "level", "wave", "seed", "loadout", "fit", "mk", "netmk", "elites", "spawn", "bw", "scrap", "rscrap", "hand", "god", "freeze", "truckgod", "infinite", "cam", "item", "check", "frame" };

        void RegisterSetup()
        {
            Add("mk", "N [PART|weapons|netsight|all]", "set the Mk tier 1..3 on my own save: every fitted weapon (default), one weapon part (owned if needed), every Netsight ability, or all; in a solo mission it refits like fit", NetPolicy.Lobby, a => Mk(a), taints: Taint.Campaign);
            Add("item", "CODE|PART", "own a salvage crate item on my own save, as the crate does: a part id, supply, slot3 or an item code", NetPolicy.Lobby, a => Item(Arg(a, 1)), taints: Taint.Campaign);
            Add("setup", "KEY VALUE ...", "build and apply a scenario in one line, e.g. setup level 3 wave 4 elites 10 mk 3 (keys: " + string.Join(" ", SetupKeys) + ")", NetPolicy.Any, a => Setup(a));
            Add("scenarios", "", "list the built-in scenarios and their notes", NetPolicy.Any, a => Scenarios(), false);
            Add("scenario", "NAME|PATH | dump [PATH]", "apply a scenario JSON (a path, or a name in Assets/Hardlight/Dev/Scenarios); dump prints or writes the last one applied, for a repro", NetPolicy.Any,
                a => Arg(a, 1).ToLowerInvariant() == "dump" ? Dump(a.Length > 2 ? Rest(a, 2) : null) : CoopGate("scenario") ?? LoadScenario(Rest(a, 1)));
            Add("check", "[stall S | watch on|off]", "run the break-it oracles on the mission (read only): ok or FAIL <oracle>: ...; stall sets the softlock window (default 60 s); watch runs it every mission second and logs failures", NetPolicy.Any, a => Check(a), false);

            // the console's own wave jumps are not a skipped wave for `check`
            foreach (var c in cmds)
            {
                if (c.Name != "wave" && c.Name != "level" && c.Name != "restart") continue;
                // review #7: only a jump that happened (the wave moved or a new raid was built) is allowed; a failure throws first and a
                // no-op (the same wave) allows nothing. The co-op path is not wrapped: a host op marks the raid Dev.Used, which check exempts.
                var run = c.Run; c.Run = a =>
                {
                    var before = Ctx.Raid; int w = before != null ? before.Wave : -1;
                    var res = run(a);
                    var after = Ctx.Raid;
                    if (after != null && (after != before || after.Wave != w)) Checks.AllowJump();
                    return res;
                };
            }
        }

        /// The repository root (the folder above the Unity project): repro and plan paths such as feedback/synthetic/qa/repro/x.json are relative to it.
        public static string RepoRoot
        {
            get
            {
                // review R2-4: the first folder holding .git or CLAUDE.md, walking up from the working folder, then from the project's Assets;
                // in a build with neither, the working folder
                string cwd = Directory.GetCurrentDirectory();
                return FindRepoRoot(cwd) ?? FindRepoRoot(Application.dataPath) ?? Path.GetFullPath(cwd);
            }
        }

        /// The nearest folder at or above `from` that holds .git (a folder or a worktree file) or CLAUDE.md; null when there is none.
        public static string FindRepoRoot(string from)
        {
            if (string.IsNullOrEmpty(from)) return null;
            DirectoryInfo d;
            try { d = new DirectoryInfo(Path.GetFullPath(from)); } catch (Exception) { return null; }
            for (; d != null; d = d.Parent)
            {
                var git = Path.Combine(d.FullName, ".git");
                if (Directory.Exists(git) || File.Exists(git) || File.Exists(Path.Combine(d.FullName, "CLAUDE.md"))) return d.FullName;
            }
            return null;
        }

        /// A relative path against the repo root (review #2); an absolute path as given.
        public static string RepoPath(string path) => Path.IsPathRooted(path) ? Path.GetFullPath(path) : Path.GetFullPath(Path.Combine(RepoRoot, path));

        /// A scenario name or path as `scenario` and `-hlscenario` take it: a built-in name or a path as before, else the path from the repo root.
        public static string FindScenario(string name)
        {
            if (string.IsNullOrEmpty(name) || ResolveScenario(name) != null || Path.IsPathRooted(name)) return name;
            var p = RepoPath(name); if (File.Exists(p)) return p;
            var j = RepoPath(name + ".json"); return File.Exists(j) ? j : name;
        }

        string LoadScenario(string name) => RunScenario(FindScenario(name));

        /// Once a frame (DevWatch) and before a lobby deferral: the host's deferred raid side lives only while this machine is a co-op host
        /// out of the raid. Leaving the room, a disconnect, a solo raid or turning guest drops it (review #1, EX-2). Returns whether it dropped any.
        public bool DropStaleDeferral()
        {
            if (NetQueue.Deferred == 0) return false;
            if (Ctx.Net && !Ctx.Guest) return false;
            NetQueue.ClearDeferred();
            return true;
        }

        // TDD-D42: with the dev switch off a scenario or setup in co-op is refused, as before. Returns null when it may run.
        string CoopGate(string name)
        {
            if (Ctx.Net && !DevScenario.CoopEnabled) throw new Exception(name + " is off in co-op (dev switch off)");
            return null;
        }

        // ---- mk

        static readonly int[] NetMkIds = { NetsightRules.Blackout, NetsightRules.Ping, NetsightRules.Decoy, NetsightRules.Supply };

        static List<string> MkTargets(string[] fitted, bool weapons, string part)
        {
            var l = new List<string>();
            if (part != null) { l.Add(part); return l; }
            if (!weapons) return l;
            foreach (var id in fitted) { var p = Parts.Get(id); if (p != null && p.IsWeapon && !l.Contains(id)) l.Add(id); }
            return l;
        }

        string Mk(string[] a)
        {
            int n = Math.Max(1, Math.Min(3, Int(a, 1)));
            string what = a.Length > 2 ? a[2].ToLowerInvariant() : "weapons";
            bool weapons = what == "weapons" || what == "all", net = what == "netsight" || what == "all";
            string part = null;
            if (!weapons && !net)
            {
                var p = Parts.Get(what); if (p == null) throw new Exception("no part '" + a[2] + "' (or weapons, netsight, all)");
                if (!p.IsWeapon) throw new Exception(p.Name + " is not a weapon: only weapons have a Mk");
                part = p.Id;
            }
            Loadout l; List<string> done;
            var camp = Camp();
            if (camp != null)
            {
                EnsureSandbox();
                done = MkTargets(camp.Save.Fitted, weapons, part);
                foreach (var id in done)
                {
                    var o = camp.Owned(id);
                    if (o == null) { o = new OwnedPart { Id = id }; camp.Save.Owned.Add(o); }
                    o.Mk = n;
                }
                if (net) foreach (var id in NetMkIds) if (camp.Save.NetUnlocked[id]) camp.Save.NetMk[id] = (byte)n;   // a locked ability stays Mk 1 (CampaignSave.Validate)
                l = camp.ToLoadout();
            }
            else
            {
                l = Clone(NeedMech().Loadout);
                done = MkTargets(l.Fitted, weapons, part);
                foreach (var id in done) l.Mk[id] = n;
                if (net) foreach (var id in NetMkIds) l.NetMk[id] = (byte)n;
            }
            var said = new List<string>(done); if (net) said.Add("netsight");
            return Refit(l, "mk " + n + (said.Count > 0 ? " on " + string.Join(" ", said.ToArray()) : " (no fitted weapon)"));
        }

        // ---- item

        /// A salvage item from a part id, supply, slot3 or its code (SalvageRules).
        public static int ParseItem(string s)
        {
            var t = (s ?? "").ToLowerInvariant();
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int code))
            {
                if (!SalvageRules.IsItem(code)) throw new Exception("no item code " + code);
                return code;
            }
            if (t == CampaignSave.NewSupply) return SalvageRules.SupplyItem;
            if (t == CampaignSave.NewSlot3) return SalvageRules.Slot3Item;
            if (Parts.Get(t) == null) throw new Exception("no item '" + s + "' (a part id, supply, slot3 or a code)");
            return SalvageRules.PartItem(t);
        }

        /// Gives the item on a save as the crate does (SalvageRules.Apply).
        public static string GiveItem(CampaignSave save, int item)
        {
            var name = SalvageRules.NewId(item);
            return SalvageRules.Apply(save, item) ? "item " + name + " given" : "item " + name + ": already held";
        }

        string Item(string what)
        {
            int item = ParseItem(what);
            var camp = Camp(); if (camp == null) throw new Exception("item needs the running game (it changes the garage save)");
            EnsureSandbox();
            return GiveItem(camp.Save, item);
        }

        // ---- setup

        static int SetupInt(string key, string v)
        {
            if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) || float.IsNaN(f) || float.IsInfinity(f)) throw new Exception("setup " + key + ": '" + v + "' is not a number");
            return (int)Math.Round(f);
        }

        /// One `setup` line as a scenario ("setup" itself optional): key value pairs; spawn takes "KIND [elite] N" in quotes or the words up to the next key.
        public static DevScenario ParseSetup(string line) => ParseSetup(line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));

        public static DevScenario ParseSetup(string[] a)
        {
            int i = a.Length > 0 && a[0].ToLowerInvariant() == "setup" ? 1 : 0;
            if (i >= a.Length) throw new Exception("setup KEY VALUE ... (keys: " + string.Join(" ", SetupKeys) + ")");
            var s = new DevScenario { name = "setup" };
            bool IsKey(string t) => Array.IndexOf(SetupKeys, t.ToLowerInvariant()) >= 0;
            string One(string key) { if (i >= a.Length) throw new Exception("setup " + key + " needs a value"); return a[i++]; }
            int OneInt(string key) => SetupInt(key, One(key));
            bool OptOnOff()
            {
                if (i < a.Length) switch (a[i].ToLowerInvariant()) { case "on": case "true": case "1": i++; return true; case "off": case "false": case "0": i++; return false; }
                return true;
            }
            List<string> Words()
            {
                var l = new List<string>();
                if (i < a.Length && a[i].StartsWith("\""))
                {
                    while (i < a.Length)
                    {
                        var w = a[i++]; bool end = l.Count == 0 && w.Length == 1 ? false : w.EndsWith("\"") && (l.Count > 0 || w.Length > 1);
                        var t = w.Trim('"'); if (t.Length > 0) l.Add(t);
                        if (end) break;
                    }
                    return l;
                }
                while (i < a.Length && !IsKey(a[i])) l.Add(a[i++]);
                return l;
            }
            while (i < a.Length)
            {
                var k = a[i++].ToLowerInvariant();
                switch (k)
                {
                    case "level": s.level = OneInt(k); break;
                    case "wave": s.wave = OneInt(k); break;
                    case "seed": s.seed = One(k); break;
                    case "loadout":
                        s.loadout = One(k).ToLowerInvariant();
                        if (!Presets.ContainsKey(s.loadout)) throw new Exception("setup loadout: no preset '" + s.loadout + "' (" + string.Join(" ", new List<string>(Presets.Keys).ToArray()) + ")");
                        break;
                    case "fit": { var slot = One(k); var part = One(k); s.fit.Add(slot + " " + part); break; }
                    case "mk": s.mk = Math.Max(1, Math.Min(3, OneInt(k))); break;
                    case "netmk": s.netmk = Math.Max(1, Math.Min(3, OneInt(k))); break;
                    case "elites": s.elites = Math.Max(0, Math.Min(DevOps.MaxSpawn, OneInt(k))); break;
                    case "spawn": { var w = Words(); if (w.Count == 0) throw new Exception("setup spawn needs KIND [elite] [N]"); s.spawns.Add(string.Join(" ", w.ToArray())); break; }
                    case "bw": s.bandwidth = Math.Max(0, Math.Min((int)HlTune.BandwidthMax, OneInt(k))); break;
                    case "scrap": s.scrap = Math.Max(0, OneInt(k)); break;
                    case "rscrap": s.rscrap = Math.Max(0, OneInt(k)); break;
                    case "hand":
                        {
                            var w = Words(); if (w.Count < 2 || w.Count > 3) throw new Exception("setup hand needs two or three powers");
                            s.hand = new List<int>(); foreach (var p in w) s.hand.Add(PowerId(p));
                            if (s.hand.Count == 2) s.hand.Add(0);
                            break;
                        }
                    case "god": s.flags.god = OptOnOff(); break;
                    case "freeze": s.flags.freeze = OptOnOff(); break;
                    case "truckgod": s.flags.truckgod = OptOnOff(); break;
                    case "infinite":
                        {
                            var w = One(k).ToLowerInvariant();
                            if (w != "heat" && w != "bandwidth" && w != "ammo") throw new Exception("setup infinite heat|bandwidth|ammo");
                            if (!s.flags.infinite.Contains(w)) s.flags.infinite.Add(w);
                            break;
                        }
                    case "cam":
                        s.camera = One(k).ToLowerInvariant();
                        if (Array.IndexOf(CameraNames, s.camera) < 0) throw new Exception("setup cam chase|far|shoulder|topdown");
                        break;
                    case "item": { var it = One(k); ParseItem(it); s.items.Add(it.ToLowerInvariant()); break; }
                    case "check": s.check = OptOnOff(); break;
                    case "frame": throw new Exception("frames not built yet");
                    default: throw new Exception("setup: unknown key '" + a[i - 1] + "' (keys: " + string.Join(" ", SetupKeys) + ")");
                }
            }
            return s;
        }

        string Setup(string[] a)
        {
            CoopGate("setup");
            var s = ParseSetup(a);
            return "setup:\n" + s.Apply(this);
        }

        // ---- scenarios and dump

        static string ScenarioDir => Path.Combine(Application.dataPath, "Hardlight", "Dev", "Scenarios");

        string Scenarios()
        {
            var dir = ScenarioDir;
            if (!Directory.Exists(dir)) return "no scenarios folder here (the built-ins live in the project: Assets/Hardlight/Dev/Scenarios)";
            var files = Directory.GetFiles(dir, "*.json"); Array.Sort(files, StringComparer.Ordinal);
            var sb = new StringBuilder("scenarios (scenario NAME applies one):");
            foreach (var f in files)
            {
                string note;
                try { var s = DevScenario.Parse(File.ReadAllText(f)); note = s.note; } catch (Exception e) { note = "error: " + e.Message; }
                sb.Append("\n  ").Append(Path.GetFileNameWithoutExtension(f)).Append(string.IsNullOrEmpty(note) ? "" : " - " + note);
            }
            return sb.ToString();
        }

        string Dump(string path)
        {
            if (LastScenario == null) throw new Exception("no scenario applied yet (scenario NAME or setup ...)");
            var copy = DevScenario.Parse(LastScenario.ToJson());
            var r = Ctx.Raid;
            if (r != null)
            {
                // review #3: the seed and level are fields, so the repro replays this district. In co-op the seed cannot be set (seed is off there).
                if (!Ctx.Net && string.IsNullOrEmpty(copy.seed)) copy.seed = r.Seed.ToString(CultureInfo.InvariantCulture);
                if (copy.level <= 0) copy.level = r.LevelNo;
                copy.note = (string.IsNullOrEmpty(copy.note) ? "" : copy.note + " ") + "[dumped at tick " + r.Tick + ": mission seed " + r.Seed + ", level " + r.LevelNo + ", wave " + r.Wave
                    + (Ctx.Net ? "; co-op: the seed is not replayed (seed is off in co-op)" : "") + "]";
            }
            var json = copy.ToJson();
            if (string.IsNullOrEmpty(path)) return json;
            var full = RepoPath(path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? path : path + ".json");
            var dir = Path.GetDirectoryName(full); if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(full, json);
            return "scenario dump " + full;
        }

        // ---- check

        /// The oracles on the raid now (read only); the result, without logging.
        public string CheckNow()
        {
            var g = Ctx.Game;
            return Checks.Check(Ctx.Raid, g != null && g.Phase == Phase.Report);
        }

        string Check(string[] a)
        {
            if (a.Length >= 2)
            {
                var w = a[1].ToLowerInvariant();
                if (w == "stall") { Checks.StallSeconds = Mathf.Clamp(Num(a, 2), 1f, 3600f); return "check stall " + F(Checks.StallSeconds) + " s"; }
                if (w == "watch") { Checks.Watch = OnOff(a, 2); return "check watch " + (Checks.Watch ? "on (every mission second; failures are logged HLDEV check)" : "off"); }
                throw new Exception("check [stall S | watch on|off]");
            }
            var res = CheckNow();
            Debug.Log("HLDEV check " + res);
            return res;
        }

        // ---- co-op lobby (TDD-D42): the host's raid-side line deferred for the next co-op raid, one op a tick from its first input

        /// True for a line DeferRaidLine takes: a host raid command (god freeze infinite wave spawn killall clear boss).
        public static bool IsRaidLine(string line)
        {
            var w = (line ?? "").Trim().Split(' ')[0].ToLowerInvariant();
            return w == "god" || w == "freeze" || w == "truckgod" || w == "infinite" || w == "wave" || w == "spawn" || w == "killall" || w == "clear" || w == "boss";
        }

        /// A co-op spawn line without `ahead M` or `at X Z` (review #5): co-op drops 25 m ahead of the host (a boss 40 m). dropped says whether any went.
        public static string CoopSpawnLine(string line, out bool dropped)
        {
            var a = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries); var keep = new List<string>(); dropped = false;
            for (int i = 0; i < a.Length; i++)
            {
                var t = a[i].ToLowerInvariant();
                if (t == "ahead") { dropped = true; i += 1; }
                else if (t == "at") { dropped = true; i += 2; }
                else keep.Add(a[i]);
            }
            return string.Join(" ", keep.ToArray());
        }
        public const string AheadSkipped = " (ahead skipped in co-op: 25 m ahead of the host, a boss 40 m)";

        string Defer(byte op, short arg)
        {
            if (!NetQueue.DeferOp(op, arg)) throw new Exception("the lobby queue is full (" + NetDevQueue.MaxDeferred + " ops); the rest is refused");
            return null;
        }

        /// Turns one raid-side line (god|freeze|infinite X on|off, wave N, spawn KIND [elite] [n], killall, clear [queue], boss) into the NetQueue's deferred state.
        public string DeferRaidLine(string line)
        {
            if (Ctx.Guest) throw new Exception("host only in co-op");
            if (!Ctx.Net) throw new Exception("the lobby queue is for a co-op host");
            var a = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0) throw new Exception("empty line");
            const string Later = " (co-op: queued for the mission's first ticks)";
            switch (a[0].ToLowerInvariant())
            {
                case "god": NetQueue.DeferFlag(DevOps.God, OnOff(a, 1)); return "god " + Arg(a, 1) + Later;
                case "freeze": NetQueue.DeferFlag(DevOps.Freeze, OnOff(a, 1)); return "freeze " + Arg(a, 1) + Later;
                case "truckgod": NetQueue.DeferFlag(DevOps.TruckGod, OnOff(a, 1)); return "truckgod " + Arg(a, 1) + Later;
                case "infinite":
                    {
                        byte bit;
                        switch (Arg(a, 1).ToLowerInvariant()) { case "heat": bit = DevOps.InfHeat; break; case "bandwidth": bit = DevOps.InfBandwidth; break; case "ammo": bit = DevOps.InfAmmo; break; default: throw new Exception("infinite heat|bandwidth|ammo"); }
                        NetQueue.DeferFlag(bit, OnOff(a, 2)); return "infinite " + a[1] + " " + a[2] + Later;
                    }
                case "wave":
                    {
                        var rules = Ctx.Raid != null ? Ctx.Raid.Rules : RulesProfile.Default;   // review #9: the room's profile when a raid object is at hand
                        int n = Math.Max(1, Math.Min(rules.Waves.Length, Int(a, 1)));
                        Defer(DevOps.Wave, (short)n); return "wave " + n + Later;
                    }
                case "spawn":
                    {
                        if (!KindOf(Arg(a, 1), out var kind)) throw new Exception("kind: drone walker sniper tick bulwark boss");
                        bool elite = false; int n = 1;
                        a = CoopSpawnLine(line, out bool dropped).Split(' ');
                        for (int i = 2; i < a.Length; i++)
                        {
                            var t = a[i].ToLowerInvariant();
                            if (t == "elite") elite = true;
                            else if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out int c)) n = Math.Max(1, Math.Min(DevOps.MaxSpawn, c));
                            else throw new Exception("unexpected '" + a[i] + "'");
                        }
                        Defer(DevOps.Spawn, DevOps.PackSpawn(kind, elite, n));
                        return "spawn " + n + " " + (elite && kind == EnemyKind.Walker ? "elite " : "") + kind.ToString().ToLowerInvariant() + Later + (dropped ? AheadSkipped : "");
                    }
                case "boss": Defer(DevOps.Spawn, DevOps.PackSpawn(EnemyKind.Boss, false, 1)); return "boss" + Later;
                case "killall": Defer(DevOps.KillAll, 0); return "killall" + Later;
                case "clear":
                    {
                        bool q = a.Length > 1 && a[1].ToLowerInvariant() == "queue";
                        Defer(DevOps.Clear, (short)(q ? 1 : 0)); return "clear" + (q ? " and the wave queue" : "") + Later;
                    }
                default: throw new Exception("'" + a[0] + "' is not a mission-side line");
            }
        }
    }
}
