using System;
using System.Collections.Generic;
using System.Text;
using Hardlight.Runtime;
using UnityEngine;

namespace Hardlight.Dev
{
    // A saved starting point for a playtest: any of level, wave, seed, scrap, loadout, hand, bandwidth, flags, spawns, camera and a
    // timed script. Plain JSON (Unity's JsonUtility), so a field left out keeps its default: -1 or empty means "not set".
    //   { "name": "wave3-boss", "level": 3, "wave": 3, "loadout": "tank", "flags": { "god": true }, "spawns": ["boss ahead 40"],
    //     "script": [ { "t": 5, "cmd": "spawn tick 6 ahead 30" } ] }
    // Apply order: the garage side (bank, loadout, fit, mk, netmk, hand, items, seed, level), the drop-in when the level or seed changed
    // or no raid is running, then the raid side (bandwidth, raid scrap, flags, wave, spawns, elites, camera, Netsight, commands), the
    // script, whose "t" is raid seconds since the scenario was applied, and last check (watch on). `setup KEY VALUE ...` builds one
    // from a line (DevConsole.ParseSetup); `scenario dump` writes the last one applied (DevConsole.LastScenario) for a repro.
    [Serializable]
    public sealed class DevScenario
    {
        [Serializable] public sealed class Flags { public bool god, noclip, freeze, truckgod; public List<string> infinite = new List<string>(); }
        [Serializable] public sealed class Step { public float t; public string cmd; }

        public string name = "";
        public string note = "";
        public int level;                        // 0 = leave
        public int wave;                         // 0 = leave
        public string seed = "";                 // a number, a word or a code like "1234-L2"; "" = leave
        public int scrap = -1;                   // the banked scrap (garage wallet); -1 = leave
        public int rscrap = -1;                  // the scrap carried in the raid; -1 = leave
        public string loadout = "";              // a preset name (starter tank sniper demolition runner brawler); "" = leave
        public List<string> fit = new List<string>();   // extra parts after the preset: "arml plasma"
        public List<int> hand = new List<int>(); // three power ids 1..5; empty = leave
        public float bandwidth = -1f;            // -1 = leave
        public Flags flags = new Flags();
        public List<string> spawns = new List<string>();  // arguments of the spawn command: "sniper 2 ahead 40"
        public string camera = "";               // chase far shoulder topdown
        public bool netsight;                    // open the Netsight map at the start
        public List<string> commands = new List<string>();  // any console lines, run after the rest
        public List<Step> script = new List<Step>();
        // QA plan (2026-11-18): the scene a break-it pass starts from
        public int mk;                           // every fitted weapon's Mk 1..3; 0 = leave
        public int netmk;                        // every Netsight ability's Mk 1..3; 0 = leave
        public int elites;                       // elite walkers dropped in after the wave (spawn walker elite N, at most 40); 0 = none
        public List<string> items = new List<string>();  // salvage crate items to own: a part id, supply, slot3 or a code
        public bool check;                       // check watch on: the invariant oracles run every raid second

        /// TDD-D42 (Accepted 2026-11-18): a scenario or setup in a networked session. On by default; kept as a static kill switch
        /// (false: refused in co-op again). With it on, each field runs through its own command's co-op rule (ApplyCoop).
        public static bool CoopEnabled = true;

        public static DevScenario Parse(string json)
        {
            var s = JsonUtility.FromJson<DevScenario>(json);
            if (s == null) throw new Exception("the scenario file is empty");
            if (s.flags == null) s.flags = new Flags();
            return s;
        }

        public string ToJson() => JsonUtility.ToJson(this, true);

        // Applies the scenario through a console. Returns one line per thing done or skipped.
        public string Apply(DevConsole c)
        {
            var log = new StringBuilder();
            void Do(string what, Func<string> f)
            {
                string r; try { r = f(); } catch (Exception e) { r = "error: " + e.Message; }
                log.Append("  ").Append(what).Append(": ").Append(r).Append('\n');
            }
            // TDD-D50: a field applied straight through a console method (not c.Exec) marks the campaign as its command would; a field that
            // goes through c.Exec is marked by Exec itself. Only on success. This is the solo path (co-op goes through ApplyCoop, all Exec).
            void DoMark(string what, Func<string> f)
            {
                string r; bool ok;
                try { r = f(); ok = r == null || !r.StartsWith("error", StringComparison.Ordinal); } catch (Exception e) { r = "error: " + e.Message; ok = false; }
                if (ok) c.MarkDevCampaign();
                log.Append("  ").Append(what).Append(": ").Append(r).Append('\n');
            }
            var ctx = c.Ctx;
            c.LastScenario = this;
            if (ctx.Net) return CoopEnabled ? ApplyCoop(c) : "error: scenarios are off in co-op (dev switch off)";
            bool hasGame = ctx.Game != null;
            bool restart = false;

            if (scrap >= 0) DoMark("scrap", () => c.SetBank(scrap));
            if (!string.IsNullOrEmpty(loadout)) DoMark("loadout", () => c.Preset(loadout));
            foreach (var f in fit) { var line = f; Do("fit " + line, () => c.Exec("fit " + line)); }
            if (mk > 0) Do("mk", () => c.Exec("mk " + mk));
            if (netmk > 0) Do("netmk", () => c.Exec("mk " + netmk + " netsight"));
            if (hand != null && hand.Count == 3) DoMark("hand", () => c.SetHand(new[] { (byte)hand[0], (byte)hand[1], (byte)hand[2] }));
            foreach (var it in items ?? new List<string>()) { var line = "item " + it; Do(line, () => c.Exec(line)); }
            if (!string.IsNullOrEmpty(seed)) { if (hasGame) { Do("seed", () => c.SetSeed(seed)); restart = true; } else log.Append("  seed: skipped (needs the running game)\n"); }
            if (level > 0) { if (hasGame) { DoMark("level", () => c.SetLevel(level, false)); restart = true; } else log.Append("  level: skipped (needs the running game)\n"); }
            if (hasGame && (restart || ctx.Game.Phase != Phase.Raid)) Do("restart", () => c.Restart());

            if (ctx.Raid == null) { log.Append("  no mission: the mission-side settings were skipped\n"); return log.ToString().TrimEnd(); }
            if (bandwidth >= 0f) DoMark("bandwidth", () => c.Bandwidth(bandwidth));   // (b) solo raid fields mark too
            if (rscrap >= 0) DoMark("rscrap", () => c.RaidScrap(rscrap));
            if (flags.god) DoMark("god", () => c.Flag("god", true));
            if (flags.noclip) DoMark("noclip", () => c.Flag("noclip", true));
            if (flags.freeze) DoMark("freeze", () => c.Flag("freeze", true));
            if (flags.truckgod) DoMark("truckgod", () => c.Flag("truckgod", true));
            foreach (var w in flags.infinite ?? new List<string>()) { var what = w.ToLowerInvariant(); DoMark("infinite " + what, () => c.Flag("inf" + what, true)); }
            if (wave > 0) Do("wave", () => c.Exec("wave " + wave));
            foreach (var sp in spawns) { var line = "spawn " + sp; Do(line, () => c.Exec(line)); }
            if (elites > 0) Do("elites", () => c.Exec("spawn walker elite " + elites + " ring"));   // a ring, not one stacked point (release pass 2026-11-18)
            if (!string.IsNullOrEmpty(camera)) Do("camera", () => c.Exec("cam " + camera));
            if (netsight) Do("netsight", () => c.Exec("netsight open"));
            foreach (var cmd in commands) { var line = cmd; Do(line, () => c.Exec(line)); }
            if (script != null && script.Count > 0) { c.StartScript(script); log.Append("  script: ").Append(script.Count).Append(" timed steps\n"); }
            if (check) Do("check", () => c.Exec("check watch on"));
            return log.ToString().TrimEnd();
        }

        // ---- co-op (TDD-D42 Accepted, behind the CoopEnabled kill switch): every field goes through c.Exec, so its own command's NetPolicy decides

        /// The garage-side lines (my own save: Lobby commands), in apply order.
        public List<string> GarageLines()
        {
            var l = new List<string>();
            if (scrap >= 0) l.Add("scrap " + scrap);
            if (!string.IsNullOrEmpty(loadout)) l.Add("loadout " + loadout);
            foreach (var f in fit) l.Add("fit " + f);
            if (mk > 0) l.Add("mk " + mk);
            if (netmk > 0) l.Add("mk " + netmk + " netsight");
            if (hand != null && hand.Count == 3)
            {
                var h = new StringBuilder("hand"); foreach (var p in hand) if (p != 0) h.Append(' ').Append(p);
                l.Add(h.ToString());
            }
            foreach (var it in items ?? new List<string>()) l.Add("item " + it);
            if (level > 0) l.Add("level " + level);
            return l;
        }

        /// The raid-side lines that ride the host's input (HostRaid commands), in apply order: flags, wave, spawns, elites.
        public List<string> RaidLines()
        {
            var l = new List<string>();
            if (flags.god) l.Add("god on");
            if (flags.freeze) l.Add("freeze on");
            if (flags.truckgod) l.Add("truckgod on");
            foreach (var w in flags.infinite ?? new List<string>()) l.Add("infinite " + w.ToLowerInvariant() + " on");
            if (wave > 0) l.Add("wave " + wave);
            foreach (var sp in spawns) l.Add("spawn " + sp);
            if (elites > 0) l.Add("spawn walker elite " + elites);
            return l;
        }

        string ApplyCoop(DevConsole c)
        {
            var ctx = c.Ctx;
            if (ctx.Guest && ctx.NetRaid) return "error: a guest's scenario works in the co-op lobby only (its mission side is host only)";
            var log = new StringBuilder("  co-op (TDD-D42): each field follows its command's co-op rule\n");
            void Line(string what, string r) => log.Append("  ").Append(what).Append(": ").Append(r).Append('\n');
            void Skip(string what) => Line(what, "skipped in co-op");

            foreach (var line in GarageLines()) Line(line, c.Exec(line));
            if (!string.IsNullOrEmpty(seed)) Skip("seed");
            if (rscrap >= 0) Skip("rscrap");
            if (bandwidth >= 0f) Skip("bandwidth");
            if (flags.noclip) Skip("noclip");

            // Raid side: host only. In the raid it rides NetQueue as typed; in the lobby it waits for the next co-op raid (NetDevQueue's deferral).
            // A spawn's `ahead M` or `at X Z` is dropped with a note: co-op drops 25 m ahead of the host (review #5).
            string RaidSide(string text)
            {
                var ln = text; string note = "";
                if (ln.StartsWith("spawn ", StringComparison.OrdinalIgnoreCase)) { ln = DevConsole.CoopSpawnLine(ln, out bool dropped); if (dropped) note = DevConsole.AheadSkipped; }
                if (ctx.NetRaid) return c.Exec(ln) + note;
                try { return c.DeferRaidLine(ln) + note; } catch (Exception e) { return "error: " + e.Message; }
            }
            foreach (var line in RaidLines()) Line(line, ctx.Guest ? "skipped: host only in co-op" : RaidSide(line));
            if (!string.IsNullOrEmpty(camera)) Line("camera", c.Exec("cam " + camera));
            if (netsight) Line("netsight", c.Exec("netsight open"));
            // review #14: a host raid command in commands[] is treated like the raid fields (deferred in the lobby); the rest runs where it is typed
            foreach (var cmd in commands) Line(cmd, !ctx.Guest && DevConsole.IsRaidLine(cmd) ? RaidSide(cmd) : c.Exec(cmd));
            if (script != null && script.Count > 0)
            {
                if (!ctx.Guest && ctx.NetRaid) { c.StartScript(script); Line("script", script.Count + " timed steps (host, each through its co-op rule)"); }
                else Line("script", "skipped (co-op: the host's mission only)");
            }
            if (check) Line("check", c.Exec("check watch on"));
            return log.ToString().TrimEnd();
        }
    }
}
