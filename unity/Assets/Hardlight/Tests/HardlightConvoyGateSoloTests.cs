using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // The furnace gate, solo (BOARD plan "Convoy furnace gate solo tuning", 2026-11-21; GDD-D169 Proposed): the solo-only levers R1 (SoloStopRespMul),
    // R2 (SoloTruckArmor) and R3 (SoloGateRespEnd), and co-op untouched by any of them. Each test sets the tune it needs, so it holds whatever rung ships.
    public class HardlightConvoyGateSoloTests
    {
        static readonly MissionTune Old = MissionTune.Default.With(t => { t.SoloStopRespMul = 1f; t.SoloTruckArmor = 1.25f; t.SoloGateRespEnd = 0f; });
        static readonly MissionTune AllOn = MissionTune.Default.With(t => { t.SoloStopRespMul = 0.5f; t.SoloTruckArmor = 1.5f; t.SoloGateRespEnd = 1f; });

        static Raid MakeT(int players, MissionTune t, int seed = 4)
        {
            var r = new Raid(RaidSpec.Convoy(2).With(s => s.Tune = t), seed, players, true, seed);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            return r;
        }

        // The truck at the furnace gate, its guards on their posts (inert), every other body gone, the mechs on the plaza.
        static Raid GateT(int players, MissionTune t)
        {
            var r = MakeT(players, t); r.DevConvoyTo(2);
            r.Enemies.RemoveAll(e => e.Site != r.StopGarrisonOf(2)); r.Events.Clear();
            var p = r.Level.Mission.Stops[2].Plaza;
            // In the guards' sight on the plaza floor. 1b stood them at CX + 6 (east of the covered bay's roof); on M4 that spot is on the bay roof (y 15),
            // out of the guards' sight, so the site went quiet after QuietAfter before its first drop. Nearest open floor spot to it that a guard sees.
            int g = r.StopGarrisonOf(2); var guards = r.Enemies.Where(e => e.Site == g).ToList();
            var spots = new List<(float x, float z)>();
            for (float x = p.X0 + 2f; x <= p.X1 - 2f; x += 2f)
                for (float z = p.Z0 + 2f; z <= p.Z1 - 2f; z += 2f)
                {
                    float y = r.FloorAt(x, z, 3f, r.Truck.Y + 4f);
                    if (y > r.Truck.Y + 1f || r.Blocked(x, z, y, HlTune.MechRadius, HlTune.MechHeight) || r.TruckGap(x, z) < HlTune.MechRadius + 1f) continue;
                    if (guards.Any(e => r.Los(e.X, e.CentreY, e.Z, x, y + HlTune.ChestY, z))) spots.Add((x, z));
                }
            Assert.GreaterOrEqual(spots.Count, players, "the furnace gate's plaza has a floor spot in the guards' sight");
            spots = spots.OrderBy(q => (q.x - p.CX - 6f) * (q.x - p.CX - 6f) + (q.z - p.CZ) * (q.z - p.CZ)).ToList();
            for (int i = 0; i < players; i++)
            {
                var q = spots.First(c => Enumerable.Range(0, i).All(j => (r.Mechs[j].X - c.x) * (r.Mechs[j].X - c.x) + (r.Mechs[j].Z - c.z) * (r.Mechs[j].Z - c.z) >= 25f));
                var m = r.Mechs[i]; m.X = q.x; m.Z = q.z; m.Y = r.FloorAt(q.x, q.z, 3f, r.Truck.Y + 4f); m.Vx = m.Vz = 0;
            }
            return r;
        }

        static void Calm(Raid d) { d.Truck.Armor = 1e6f; foreach (var e in d.Enemies) { e.Cd = 99; e.Stag = 1e6f; } }
        static int RespAlive(Raid r, int g) => r.Enemies.Count(e => e.Alive && e.RespOf == g);

        [Test]
        public void R1_SoloStopGarrisonsCarryTheSoloResponseScaleAndCoopOne()
        {
            var solo = MakeT(1, AllOn); var duo = MakeT(2, AllOn);
            foreach (int stop in new[] { 1, 2 })   // GDD-D161: the race rolls past the quay gate (stop 8), so it places no garrison
            {
                Assert.AreEqual(0.5f, solo.Garrisons[solo.StopGarrisonOf(stop)].Mul, "solo stop " + stop);
                Assert.AreEqual(1f, duo.Garrisons[duo.StopGarrisonOf(stop)].Mul, "duo stop " + stop);
            }
            Assert.AreEqual(1f, MakeT(1, Old).Garrisons[0].Mul, "the lever off: 1");
            Assert.AreEqual(-1, solo.StopGarrisonOf(8), "GDD-D161: no quay gate garrison");
        }

        [Test]
        public void R1_ASoloAlertedGateCallsAResponseDroneEveryThirtySecondsAtMostTwoAlive()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var r = GateT(n, AllOn); int g = r.StopGarrisonOf(2); int alertT = -1, firstT = -1, peak = 0;
                for (int s = 0; s < 120; s++)
                {
                    var ev = Run(r, 1f, each: d => { Calm(d); peak = Math.Max(peak, RespAlive(d, g)); });
                    foreach (var e in ev)
                    {
                        if (e.Type == HlEv.SiteAlert && e.A == g && alertT < 0) alertT = s;
                        if (e.Type == HlEv.ResponseDrop && e.B == g && firstT < 0) firstT = s;
                    }
                }
                Assert.GreaterOrEqual(alertT, 0, n + " pilots: the gate saw them");
                Assert.AreEqual(n == 1 ? 2 : 4, peak, n + " pilots: the most response drones alive");
                Assert.AreEqual(n == 1 ? 30 : 15, firstT - alertT, 1.01, n + " pilots: seconds from the alert to the first drop");
            }
        }

        [Test]
        public void R2_ASoloTruckIsOneAndAHalfTimesTougherAndTheCoopTruckUnchanged()
        {
            float scale = LevelScale.Dmg(MakeT(2, AllOn).Rules, 2);
            Assert.AreEqual(800f * scale * 1.5f, MakeT(1, AllOn).Truck.MaxArmor, 0.01f, "solo, alert 2: 1,296");
            Assert.AreEqual(1296f, MakeT(1, AllOn).Truck.MaxArmor, 0.5f);
            Assert.AreEqual(864f * 1.15f, MakeT(2, AllOn).Truck.MaxArmor, 0.5f, "co-op, alert 2: 864 x DuoTruckArmor 1.15 (Convoy fun round 1) at every solo rung");
            Assert.AreEqual(MakeT(2, Old).Truck.MaxArmor, MakeT(2, AllOn).Truck.MaxArmor);
        }

        [Test]
        public void R3_OnceASoloGatesGuardsAreDeadItCallsNoMoreResponse_CoopStillDoes()
        {
            // R1 off here (Mul 1, a drop every 15 s), so the only thing that can stop a drop in the 20 s before the site goes quiet is R3
            var r3 = MissionTune.Default.With(t => { t.SoloStopRespMul = 1f; t.SoloGateRespEnd = 1f; });
            foreach (int n in new[] { 1, 2 })
            {
                var r = GateT(n, r3); int g = r.StopGarrisonOf(2);
                Run(r, 5f, each: Calm);
                Assert.IsTrue(r.Garrisons[g].Alerted, n + " pilots: alerted");
                foreach (var e in r.Enemies) if (e.Site == g) e.Alive = false;
                var ev = Run(r, 40f, each: d => { Calm(d); d.Enemies.RemoveAll(e => e.RespOf >= 0); });
                int drops = ev.Count(e => e.Type == HlEv.ResponseDrop && e.B == g);
                if (n == 1) Assert.AreEqual(0, drops, "solo: the gate has fallen, no more help");
                else Assert.Greater(drops, 0, "co-op: the site calls as before");
            }
            var off = GateT(1, r3.With(t => t.SoloGateRespEnd = 0f)); int g0 = off.StopGarrisonOf(2);
            Run(off, 5f, each: Calm); foreach (var e in off.Enemies) if (e.Site == g0) e.Alive = false;
            var ev0 = Run(off, 40f, each: d => { Calm(d); d.Enemies.RemoveAll(e => e.RespOf >= 0); });
            Assert.Greater(ev0.Count(e => e.Type == HlEv.ResponseDrop && e.B == g0), 0, "the lever off: solo calls as before");
        }

        // Co-op plays exactly as before: a duo at the furnace gate with the old solo values and with the new defaults, tick for tick.
        [Test]
        public void Coop_MatchesTheOldValuesTickForTick()
        {
            Raid a = GateT(2, Old), b = GateT(2, MissionTune.Default);
            foreach (var r in new[] { a, b }) foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 400f;   // the duo can die: the fight runs its course
            for (int t = 0; t < 900; t++)
            {
                var ea = Run(a, 1f / 60f, buttons: PilotInput.Fire); var eb = Run(b, 1f / 60f, buttons: PilotInput.Fire);
                Assert.AreEqual(a.Truck.Armor, b.Truck.Armor, "truck armour, tick " + t);
                Assert.AreEqual(a.Enemies.Count, b.Enemies.Count, "enemies, tick " + t);
                Assert.AreEqual(ea.Count, eb.Count, "events, tick " + t);
                for (int k = 0; k < ea.Count; k++) Assert.IsTrue(ea[k].Type == eb[k].Type && ea[k].A == eb[k].A && ea[k].B == eb[k].B && ea[k].V == eb[k].V, "event " + k + ", tick " + t);
            }
            Assert.AreEqual(a.Garrisons.Sum(g => g.RespCount), b.Garrisons.Sum(g => g.RespCount));
        }

        [Test]
        public void SameSeedSameHash()
        {
            Raid a = GateT(1, MissionTune.Default), b = GateT(1, MissionTune.Default);
            Run(a, 15f, buttons: PilotInput.Fire); Run(b, 15f, buttons: PilotInput.Fire);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }
    }
}
