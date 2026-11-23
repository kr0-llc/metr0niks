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
