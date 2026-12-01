using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.QA
{
    // The playtester's passes (2026-11-03): the kiter (never fires) and the ace, over seeds and levels from tools/qa/.qa-config.json
    // ({"seeds":[4,5],"levels":[1,3,5],"outDir":"...","personas":"kiter","capSec":240}).
    //   Unity -batchmode -runTests -testPlatform EditMode -testFilter HardlightQAKiter
    [Explicit("QA harness: needs tools/qa/.qa-config.json, run by name")]
    public class HardlightQAKiterTests
    {
        [Serializable] class Cfg { public int[] seeds; public int[] levels; public string outDir; public string personas; public int capSec; public int aceCapSec; }
        static Cfg Load()
        {
            try { var f = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "qa", ".qa-config.json")); return File.Exists(f) ? JsonUtility.FromJson<Cfg>(File.ReadAllText(f)) ?? new Cfg() : new Cfg(); }
            catch (Exception) { return new Cfg(); }
        }

        [Test, Timeout(3000000)]
        public void PlaytesterPass([Values("kiter", "ace", "zace")] string persona, [Values(1, 3, 5)] int level)
        {
            var c = Load();
            if (c.levels == null || Array.IndexOf(c.levels, level) < 0) Assert.Ignore("level not selected");
            if (!string.IsNullOrWhiteSpace(c.personas) && Array.IndexOf(c.personas.Split(','), persona) < 0) Assert.Ignore("persona not selected");
            var who = QaRunner.Find(persona);
            var dir = string.IsNullOrWhiteSpace(c.outDir) ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "feedback", "synthetic", "qa", "runs")) : c.outDir;
            float cap = persona == "kiter" ? (c.capSec > 0 ? c.capSec : 240) : (c.aceCapSec > 0 ? c.aceCapSec : 900);
            foreach (int seed in c.seeds ?? new[] { 4 })
            {
                var run = QaRunner.Run(who, seed, level, cap);
                QaRunner.Write(dir, run);
                foreach (var kv in run) if (kv.Key == "exception") Assert.IsNull(kv.Value as string, $"{persona} seed {seed} L{level}");
            }
        }
    }
}
