using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests.QA
{
    // Playtester run 3 (2026-11-03): do walkers, Bulwarks and the boss snag on buildings or clutter in the bigger district?
    // Waves off, god on; walkers, Bulwarks and one boss are dropped on random street nodes 60 m or more from the mech, which either stands
    // still (bait) or kites. Every enemy is tracked: first arrival within 20 m, snag windows (hunting, 6 s with under 1.5 m of travel, 25 m or more from a mech)
    // with position, teleports (a jump over 10 m in one tick = the unstick rule fired). Output: <outDir>/snag-<mode>-<seed>-L<level>.json
    //   Unity -batchmode -runTests -testPlatform EditMode -testFilter HardlightQASnag
    [Explicit("QA harness: needs tools/qa/.qa-config.json, run by name")]
    public class QaSnagTests
    {
        [Serializable] class Cfg { public int[] seeds; public int[] levels; public string outDir; }
        static Cfg Load()
        {
            try { var f = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "tools", "qa", ".qa-config.json")); return File.Exists(f) ? JsonUtility.FromJson<Cfg>(File.ReadAllText(f)) ?? new Cfg() : new Cfg(); }
            catch (Exception) { return new Cfg(); }
        }

        class Track { public Enemy E; public float Px, Pz, WinX, WinZ, WinT, FirstArrive = -1, Travel; public int Teleports; public List<JObj> Snags = new List<JObj>(), Tele = new List<JObj>(); public bool InSnag; public float Frac40; }

        [Test, Timeout(3000000)]
        public void SnagPass([Values("bait", "kite")] string mode)
        {
            var c = Load(); if (c.levels == null || c.seeds == null) Assert.Ignore("no config");
            var dir = string.IsNullOrWhiteSpace(c.outDir) ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "feedback", "synthetic", "qa", "runs3")) : c.outDir;
            Directory.CreateDirectory(dir);
            foreach (int level in c.levels) foreach (int seed in c.seeds)
            {
                var save = CampaignSave.NewCampaign(seed * 10); save.Level = level; save.Highest = level; save.Bank = QaRunner.EntryBank(level);
                var camp = new Campaign(save); var lo = camp.ToLoadout(); var plan = camp.PlanFor(seed); camp.BeginRaid(seed);
                var r = new Raid(seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { lo }, level, plan);
                r.WavesOn = false; r.Dev.God = true; r.Enemies.Clear(); r.Queue.Clear();
                var pol = new KiterPolicy(0, seed); var m = r.Mechs[0];
                for (int i = 0; i < 400; i++) r.Step(new[] { default(PilotInput) });   // let the drop-in land
                r.Enemies.Clear();
                var rng = new System.Random(seed * 131 + level); var N = r.Nav; var picks = new List<int>();
                for (int tries = 0; tries < 4000 && picks.Count < 8; tries++)
                {
                    int n = rng.Next(N.Count); if (N.NY[n] > 3) continue;
                    float dx = N.NX[n] - m.X, dz = N.NZ[n] - m.Z; if (dx * dx + dz * dz < 60f * 60f || dx * dx + dz * dz > 170f * 170f) continue;
                    picks.Add(n);
                }
                var kinds = new[] { EnemyKind.Walker, EnemyKind.Walker, EnemyKind.Walker, EnemyKind.Walker, EnemyKind.Bulwark, EnemyKind.Bulwark, EnemyKind.Boss, EnemyKind.Walker };
                var tr = new List<Track>();
                for (int i = 0; i < picks.Count; i++) { var e = r.SpawnAt(kinds[i], false, N.NX[picks[i]], N.NZ[picks[i]]); tr.Add(new Track { E = e, Px = e.X, Pz = e.Z, WinX = e.X, WinZ = e.Z }); }
                int cap = 240 * FixedClock.Hz; float dt = FixedClock.Dt; float t = 0;
                for (int k = 0; k < cap && r.State == RaidState.Playing; k++)
                {
                    PilotInput inp = mode == "kite" ? pol.Next(r) : default;
                    if (mode == "kite" && r.Choosing) inp = PilotInput.Make(0, 0, m.AimX, m.AimY, m.AimZ, PilotInput.Extract);
                    r.Step(new[] { inp }); r.Events.Clear(); t += dt;
                    foreach (var q in tr)
                    {
                        var e = q.E; if (!e.Alive) continue;
                        float jx = e.X - q.Px, jz = e.Z - q.Pz, jump = (float)Math.Sqrt(jx * jx + jz * jz);
                        if (jump > 10f && t > 1f) { q.Teleports++; q.Tele.Add(new JObj().Put("t", t).Put("x", q.Px).Put("z", q.Pz).Put("toX", e.X).Put("toZ", e.Z)); }   // an unstick or a recall, not a wedge
                        else q.Travel += jump;
                        q.Px = e.X; q.Pz = e.Z;
                        float md = (float)Math.Sqrt((e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z));
                        if (md < 20f && q.FirstArrive < 0) q.FirstArrive = t;
                        float wx = e.X - q.WinX, wz = e.Z - q.WinZ;
                        if (wx * wx + wz * wz > 1.5f * 1.5f || e.Dropping || e.State != EState.Hunt || md < 25f) { if (q.InSnag) { q.InSnag = false; } q.WinX = e.X; q.WinZ = e.Z; q.WinT = t; }
                        else if (t - q.WinT >= 6f && !q.InSnag) { q.InSnag = true; q.Snags.Add(new JObj().Put("t", t).Put("x", e.X).Put("z", e.Z).Put("y", e.Y).Put("mechDist", md).Put("mechX", m.X).Put("mechZ", m.Z)); }
                    }
                }
                var list = new List<object>(); int snagged = 0, teles = 0, arrived = 0;
                foreach (var q in tr)
                {
                    snagged += q.Snags.Count > 0 ? 1 : 0; teles += q.Teleports; arrived += q.FirstArrive >= 0 ? 1 : 0;
                    list.Add(new JObj().Put("kind", q.E.Kind.ToString()).Put("alive", q.E.Alive).Put("arriveSec", q.FirstArrive).Put("travelM", q.Travel).Put("teleports", q.Teleports).Put("snags", q.Snags).Put("teleportLog", q.Tele));
                }
                var o = new JObj().Put("mode", mode).Put("seed", seed).Put("level", level).Put("simSec", t).Put("enemies", tr.Count).Put("arrived", arrived).Put("snagged", snagged).Put("teleports", teles).Put("detail", list);
                File.WriteAllText(Path.Combine(dir, $"snag-{mode}-{seed}-L{level}.json"), QaJson.Write(o));
            }
        }
    }
}
