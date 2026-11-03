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
    // Apply order: the garage side (bank, loadout, hand, seed, level), the drop-in when the level or seed changed or no raid is
    // running, then the raid side (bandwidth, raid scrap, flags, wave, spawns, camera, Netsight, commands) and last the script,
    // whose "t" is raid seconds since the scenario was applied.
    [Serializable]
    public sealed class DevScenario
    {
        [Serializable] public sealed class Flags { public bool god, noclip, freeze; public List<string> infinite = new List<string>(); }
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
            var ctx = c.Ctx;
            if (ctx.Net) return "error: dev commands are off in a networked session";
            bool hasGame = ctx.Game != null;
            bool restart = false;

            if (scrap >= 0) Do("scrap", () => c.SetBank(scrap));
            if (!string.IsNullOrEmpty(loadout)) Do("loadout", () => c.Preset(loadout));
            foreach (var f in fit) { var line = f; Do("fit " + line, () => c.Exec("fit " + line)); }
            if (hand != null && hand.Count == 3) Do("hand", () => c.SetHand(new[] { (byte)hand[0], (byte)hand[1], (byte)hand[2] }));
            if (!string.IsNullOrEmpty(seed)) { if (hasGame) { Do("seed", () => c.SetSeed(seed)); restart = true; } else log.Append("  seed: skipped (needs the running game)\n"); }
            if (level > 0) { if (hasGame) { Do("level", () => c.SetLevel(level, false)); restart = true; } else log.Append("  level: skipped (needs the running game)\n"); }
            if (hasGame && (restart || ctx.Game.Phase != Phase.Raid)) Do("restart", () => c.Restart());

            if (ctx.Raid == null) { log.Append("  no raid: the raid-side settings were skipped\n"); return log.ToString().TrimEnd(); }
            if (bandwidth >= 0f) Do("bandwidth", () => c.Bandwidth(bandwidth));
            if (rscrap >= 0) Do("rscrap", () => c.RaidScrap(rscrap));
            if (flags.god) Do("god", () => c.Flag("god", true));
            if (flags.noclip) Do("noclip", () => c.Flag("noclip", true));
            if (flags.freeze) Do("freeze", () => c.Flag("freeze", true));
            foreach (var w in flags.infinite ?? new List<string>()) { var what = w.ToLowerInvariant(); Do("infinite " + what, () => c.Flag("inf" + what, true)); }
            if (wave > 0) Do("wave", () => c.Exec("wave " + wave));
            foreach (var sp in spawns) { var line = "spawn " + sp; Do(line, () => c.Exec(line)); }
            if (!string.IsNullOrEmpty(camera)) Do("camera", () => c.Exec("cam " + camera));
            if (netsight) Do("netsight", () => c.Exec("netsight open"));
            foreach (var cmd in commands) { var line = cmd; Do(line, () => c.Exec(line)); }
            if (script != null && script.Count > 0) { c.StartScript(script); log.Append("  script: ").Append(script.Count).Append(" timed steps\n"); }
            return log.ToString().TrimEnd();
        }
    }
}
