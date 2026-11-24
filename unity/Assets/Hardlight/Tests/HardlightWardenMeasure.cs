using System;
using System.Text;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D133 probe, not a rule (BOARD plan "Warden, the Uplink boss", W1): a level-1 pair (and a solo for comparison) against the Warden alone
    // (the real activation and staged landing in the clear yard, the minors taken out). Scripted PilotInput only, no autopilot: each mech walks at its target until it is within Keep metres
    // on the floor plan, aims at the target's centre and holds fire (light gun; no heavy, no Netsight, no dash). God on, so the kill time is the guns'
    // time, not a survival time. Two plans: "parts" shoots the riders, then the legs (nearest first), then the hull; "hull" shoots only the hull.
    // Reports per seed: the kill time from the landing, when the collapse came, legs broken, riders down. Target (D133): pair 100 to 150 s at level 1; as tuned, the hull-only plan under about 200 s and slower than the parts plan.
    // Run: unity command test run --mode EditMode --filter HardlightWardenMeasure. Output: Assert.Pass text.
    public class HardlightWardenMeasure
    {
        const int Hz = BossStage.Hz;
        const float Keep = 24f, Cap = 400f;

        static Enemy Target(Raid r, Mech m, Enemy w, bool parts)
        {
            if (!parts) return w;
            Enemy best = null; float bd = float.MaxValue;
            foreach (var x in w.W.Riders)   // the nearer seated rider (a shot from below may take its platform first: the rider falls, also off the hull)
            {
                if (x == null || !x.Alive || x.Host == 0) continue;
                float d = (x.X - m.X) * (x.X - m.X) + (x.Z - m.Z) * (x.Z - m.Z);
                if (d < bd) { bd = d; best = x; }
            }
            if (best != null) return best;
            foreach (var l in w.W.Legs)
            {
                if (l == null || !l.Alive) continue;
                float d = (l.X - m.X) * (l.X - m.X) + (l.Z - m.Z) * (l.Z - m.Z);
                if (d < bd) { bd = d; best = l; }
            }
            return best ?? w;
        }

        static PilotInput Chase(Raid r, Mech m, Enemy w, bool parts)
        {
            if (w == null || !w.Alive) return BossStage.Idle(m);
            var t = Target(r, m, w, parts);
            float dx = w.X - m.X, dz = w.Z - m.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            float mx = d > Keep ? dx / d : 0f, mz = d > Keep ? dz / d : 0f;
            return PilotInput.Make(mx, mz, t.X, t.CentreY, t.Z, PilotInput.Fire);
        }

        // One run: (kill seconds after landing or -1, collapse seconds or -1, legs broken, riders shot, platforms broken).
        static (float kill, float collapse, int legs, int riders, int plats) Run(int seed, int players, bool parts)
            => Run(BossStage.Activate(HardlightWardenTests.AtApproach(players, 1, true, null, seed)), players, parts).Item1;

        // (the run, and the seconds from the landing at which the fourth leg broke, or -1)
        static ((float kill, float collapse, int legs, int riders, int plats), float legsAt) Run(Raid r, int players, bool parts)
        {
            // the real arrival: the point lit and activated, the staged landing in the Uplink's clear yard (a dev jump drops it among the buildings,
            // where the street blocks the shots: the first probe's 360 s hull-only runs)
            var w = HardlightWardenTests.LandBoss(r);
            if (w == null || w.W == null) return ((-1, -1, 0, 0, 0), -1);
            foreach (var e in r.Enemies) if (e != w && e.Host != w.Id && e.Owner != w.Id && e.Kind != EnemyKind.Part) e.Alive = false;
            int land = r.Tick; float kill = -1, collapse = -1, legsAt = -1; int legs = 0, riders = 0, plats = 0;
            var f = new PilotInput[players];
            for (int t = 0; t < Cap * Hz && kill < 0; t++)
            {
                for (int i = 0; i < players; i++) f[i] = Chase(r, r.Mechs[i], w, parts);
                r.Step(f);
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.WardenCollapse && e.B == 0 && collapse < 0) collapse = (r.Tick - land) / (float)Hz;
                    if (e.Type == HlEv.WardenLegBreak && ++legs == 4) legsAt = (r.Tick - land) / (float)Hz;
                    if (e.Type == HlEv.RiderFall && e.B == 1) riders++;
                    if (e.Type == HlEv.WardenPlatformBreak) plats++;
                    if (e.Type == HlEv.EnemyKilled && e.A == w.Id) kill = (r.Tick - land) / (float)Hz;
                }
                r.Events.Clear();
            }
            return ((kill, collapse, legs, riders, plats), legsAt);
        }

        // GDD-D187 probe (BOARD plan "Warden at the Foundry Uplink", tuning): the op-2 Uplink spec at alert 2, the starter kit and an op-2 kit
        // (QaOpRun.LoadoutFor Ace at level 2), solo and pair, parts and hull only. Target: a pair breaking the legs in about 100 s, solo median
        // under 4 min, hull only clearly slower than parts.
        [Test, Explicit("probe: kill times, no assertion")]
        public void KillTimes_FoundryUplink_Level2()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"HlWarden LegHp {HlWarden.LegHp}, PlatHp {HlWarden.PlatHp}, HullHp {HlWarden.HullHp} (x0.9 at alert 2)");
            foreach (bool op2Kit in new[] { false, true })
                foreach (bool parts in new[] { true, false })
                    foreach (int players in new[] { 2, 1 })
                    {
                        var kills = new System.Collections.Generic.List<float>(); var legT = new System.Collections.Generic.List<float>();
                        sb.AppendLine($"Foundry alert 2 {(players == 2 ? "pair" : "solo")}, kit {(op2Kit ? "op-2 (ace garage)" : "starter")}, plan {(parts ? "parts" : "hull only")}:");
                        for (int seed = 1; seed <= 6; seed++)
                        {
                            var lo = new Loadout[players];
                            for (int i = 0; i < players; i++) lo[i] = op2Kit ? QA.QaOpRun.LoadoutFor(QA.QaStyle.Ace, seed + 500 * i, 2) : Loadout.Starter();
                            var r = BossStage.Activate(HardlightFoundryWardenTests.AtApproach(seed, players, lo));
                            var ((kill, collapse, legs, riders, plats), legsAt) = Run(r, players, parts);
                            sb.AppendLine($"  seed {seed}: kill {(kill < 0 ? "not within " + Cap + " s" : kill.ToString("0.0") + " s")}, four legs {(legsAt < 0 ? "no" : legsAt.ToString("0.0") + " s")}, collapse {(collapse < 0 ? "none" : collapse.ToString("0.0") + " s")}, legs {legs}, platforms {plats}, riders shot {riders}");
                            kills.Add(kill < 0 ? Cap : kill); if (legsAt >= 0) legT.Add(legsAt);
                        }
                        kills.Sort(); legT.Sort();
                        sb.AppendLine($"  kill median {(kills[2] + kills[3]) / 2f:0.0} s, min {kills[0]:0.0}, max {kills[5]:0.0}" + (legT.Count > 0 ? $"; four legs median {legT[legT.Count / 2]:0.0} s ({legT.Count} of 6)" : ""));
                    }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass(sb.ToString());
        }

        // Game-feel re-audit GF-1/GF-2 (2026-11-23): can a solo pilot survive the Foundry Warden by the safe spot the rules give (under the hull,
        // where the riders can't see, the barrage can't land, the claws reach only past the front)? No god, the adds left in, an op-2 kit
        // (QaOpRun.LoadoutFor Ace at level 2) at full armour (best case; a real op carries armour from the earlier steps). The pilot walks to
        // under the hull's centre (within 3 m of it in plan) and shoots the adds in sight within 45 m first, then the nearest leg, then the hull, from there (the riders are out of the line under the hull). Per seed: win time or death time. Explicit.
        [Test, Explicit("probe: solo survival under the hull, no assertion")]
        public void SoloSurvival_UnderTheHull_Op2Kit_FoundryUplink()
        {
            var sb = new StringBuilder(); int wins = 0;
            for (int seed = 1; seed <= 3; seed++)
            {
                var lo = new[] { QA.QaOpRun.LoadoutFor(QA.QaStyle.Ace, seed, 2) };
                var r = BossStage.Activate(HardlightFoundryWardenTests.AtApproach(seed, 1, lo, god: false));
                var w = HardlightWardenTests.LandBoss(r);
                if (w == null || w.W == null) { sb.AppendLine($"seed {seed}: no Warden landed"); continue; }
                var m = r.Mechs[0]; int land = r.Tick; float kill = -1, death = -1, under = 0; float minArmor = m.Armor;
                var by = new System.Collections.Generic.SortedDictionary<int, float>();
                var seen = new System.Collections.Generic.HashSet<int>(); foreach (var e in r.Enemies) seen.Add(e.Id);
                var arrivals = new StringBuilder();
                for (int t = 0; t < Cap * Hz && kill < 0 && death < 0; t++)
                {
                    PilotInput f;
                    if (!w.Alive) f = BossStage.Idle(m);
                    else
                    {
                        // the adds first (a drone or walker within 45 m), as a player would; then the parts plan
                        Enemy tg = null; float ad = 45f * 45f;
                        foreach (var e in r.Enemies)
                        {
                            if (!e.Alive || e == w || e.Host != 0 || e.Owner == w.Id || e.Kind == EnemyKind.Part || e.Kind == EnemyKind.Boss) continue;
                            float d2 = (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z);
                            if (d2 < ad && (d2 < 20f * 20f || r.Los(m.X, m.Y + r.Move.EyeHeight, m.Z, e.X, e.CentreY, e.Z))) { ad = d2; tg = e; }   // one in close is turned on and shot
                        }
                        if (tg == null)   // under the hull the riders are out of the line: the nearest standing leg, then the hull
                        {
                            float ld = float.MaxValue;
                            foreach (var l in w.W.Legs) { if (l == null || !l.Alive) continue; float d2 = (l.X - m.X) * (l.X - m.X) + (l.Z - m.Z) * (l.Z - m.Z); if (d2 < ld) { ld = d2; tg = l; } }
                            if (tg == null) tg = w;
                        }
                        float dx = w.X - m.X, dz = w.Z - m.Z, d = (float)Math.Sqrt(dx * dx + dz * dz);
                        const float want = 3f;   // stays under the hull's centre (stepping out to 14 m once the legs went put it in the riders' line: worse)
                        float mx = d > want + 1f ? dx / d : 0f, mz = d > want + 1f ? dz / d : 0f;
                        if (d <= 3f) under += 1f / Hz;
                        f = PilotInput.Make(mx, mz, tg.X, tg.CentreY, tg.Z, PilotInput.Fire);
                    }
                    r.Step(new[] { f });
                    minArmor = Math.Min(minArmor, m.Armor);
                    foreach (var e in r.Enemies) if (seen.Add(e.Id) && e.Kind != EnemyKind.Part && e.Host == 0 && e.Owner != w.Id) arrivals.Append($" {(r.Tick - land) / (float)Hz:0}s {e.Kind}{(e.Crack ? "(crack)" : "")}{(e.Owner != 0 ? "(owned)" : "")};");
                    foreach (var e in r.Events)
                    {
                        if (e.Type == HlEv.EnemyKilled && e.A == w.Id) kill = (r.Tick - land) / (float)Hz;
                        if (e.Type == HlEv.MechHit && e.A == 0) { by.TryGetValue(e.B, out float v); by[e.B] = v + e.V; }
                    }
                    if (m.Dead && death < 0) death = (r.Tick - land) / (float)Hz;
                    r.Events.Clear();
                }
                if (kill >= 0) wins++;
                var near = new System.Collections.Generic.SortedDictionary<string, int>();
                foreach (var e in r.Enemies) if (e.Alive && e != w && (e.X - m.X) * (e.X - m.X) + (e.Z - m.Z) * (e.Z - m.Z) < 60f * 60f) { string k = e.Host != 0 ? "rider" : e.Kind.ToString(); near.TryGetValue(k, out int c); near[k] = c + 1; }
                sb.AppendLine($"  arrivals after the landing:{arrivals}");
                sb.AppendLine($"  damage by MechHit B (0 shot, 1 ram, 2 collapse, 4 spear): {string.Join(", ", System.Linq.Enumerable.Select(by, kv => kv.Key + "=" + kv.Value.ToString("0")))}; alive within 60 m at the end: {string.Join(", ", System.Linq.Enumerable.Select(near, kv => kv.Key + " " + kv.Value))}");
                sb.AppendLine($"seed {seed}: {(kill >= 0 ? "WIN at " + kill.ToString("0.0") + " s" : death >= 0 ? "DEAD at " + death.ToString("0.0") + " s" : "neither within " + Cap + " s")}, armour {m.MaxArmor:0} start, lowest {minArmor:0}, {under:0} s under the hull, legs left {CountLegs(w)}, hull {w.Hp:0}/{w.MaxHp:0}");
            }
            sb.Insert(0, $"Foundry Warden solo survival (no god, adds in, op-2 kit, under the hull): {wins} of 3 wins\n");
            TestContext.WriteLine(sb.ToString());
            Assert.Pass(sb.ToString());
        }

        static int CountLegs(Enemy w) { int n = 0; foreach (var l in w.W.Legs) if (l != null && l.Alive) n++; return n; }

        [Test, Explicit("probe: kill times, no assertion")]
        public void KillTimes_Level1_PairAndSolo()
        {
            var sb = new StringBuilder();
            foreach (bool parts in new[] { true, false })
                foreach (int players in new[] { 2, 1 })
                {
                    int kills = 0; float sum = 0, min = float.MaxValue, max = 0;
                    sb.AppendLine($"Level 1 {(players == 2 ? "pair" : "solo")}, plan {(parts ? "parts (riders, legs, hull)" : "hull only")}:");
                    for (int seed = 1; seed <= 6; seed++)
                    {
                        var (kill, collapse, legs, riders, plats) = Run(seed, players, parts);
                        sb.AppendLine($"  seed {seed}: kill {(kill < 0 ? "not within " + Cap + " s" : kill.ToString("0.0") + " s")}, collapse {(collapse < 0 ? "none" : collapse.ToString("0.0") + " s")}, legs {legs}, platforms {plats}, riders shot {riders}");
                        if (kill >= 0) { kills++; sum += kill; min = Math.Min(min, kill); max = Math.Max(max, kill); }
                    }
                    sb.AppendLine($"  kills {kills} of 6" + (kills > 0 ? $", kill time mean {sum / kills:0.0} s, min {min:0.0} s, max {max:0.0} s" : ""));
                }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass(sb.ToString());
        }
    }
}
