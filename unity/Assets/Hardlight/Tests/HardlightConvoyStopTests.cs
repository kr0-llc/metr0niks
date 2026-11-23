using System;
using System.Collections.Generic;
using System.Linq;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // One handler per StopKind (build plan slice 4, GDD-D132). Scripted frames; a stop is staged with Raid.DevConvoyTo; one rule per test.
    public class HardlightConvoyStopTests
    {
        static int Count(List<HlEvent> ev, HlEv t) => ev.Count(e => e.Type == t);
        static int[] Ctl(Raid r, int stop, int k = 0) => r.Level.Mission.Stops[stop].Controls[k];
        static void PutAt(Raid r, int i, int[] c) => Put(r, i, c[0], c[2]);
        static void Follow(Raid d, float behind = 4f) { foreach (var m in d.Mechs) { m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }

        // ---- Capture (stop 1)

        [Test]
        public void CaptureNeedsFifteenSecondsInTheRingAndTenSolo()
        {
            var team = Stage(1, 2); PutAt(team, 0, Ctl(team, 1));
            var ev = Run(team, 14.5f); Assert.AreEqual(0, Count(ev, HlEv.StopDone)); ev = Run(team, 1); Assert.AreEqual(1, Count(ev, HlEv.StopDone));
            var solo = Stage(1); PutAt(solo, 0, Ctl(solo, 1));
            ev = Run(solo, 9.8f); Assert.AreEqual(0, Count(ev, HlEv.StopDone), "solo: 15 x 0.67 = 10 s"); ev = Run(solo, 0.5f); Assert.AreEqual(1, Count(ev, HlEv.StopDone));
        }

        [Test]
        public void ACaptureFreezesWhileContestedNeverDrainsAndKeepsItsProgressWhenThePilotLeaves()
        {
            var r = Stage(1, 2); var c = Ctl(r, 1); PutAt(r, 0, c);
            Run(r, 5); float t5 = r.StopT; Assert.AreEqual(5f, t5, 0.1f);
            var e = Dummy(r, c[0] + 3, c[2]);
            Run(r, 5); Assert.AreEqual(t5, r.StopT, 0.02f, "contested: frozen"); Assert.AreEqual(3, r.StopWhy, "held because contested");
            r.Enemies.Remove(e); Put(r, 0, c[0] + 60, c[2]);
            Run(r, 20); Assert.AreEqual(t5, r.StopT, 0.02f, "the pilot left: nothing drains");
            PutAt(r, 0, c); Run(r, 5); Assert.AreEqual(t5 + 5f, r.StopT, 0.1f, "and it resumes where it was");
        }

        [Test]
        public void AnEnemySixMetresUpDoesNotContestTheRing()
        {
            var r = Stage(1, 2); var c = Ctl(r, 1); PutAt(r, 0, c);
            Dummy(r, c[0] + 2, c[2], up: 6.5f);   // a drone 6.5 m above the street
            Run(r, 3); Assert.AreEqual(3f, r.StopT, 0.1f, "a roof sniper never freezes it");
            r.Enemies.Clear(); Dummy(r, c[0] + 2, c[2], up: 5.5f); float t = r.StopT;
            Run(r, 3); Assert.AreEqual(t, r.StopT, 0.02f, "5.5 m up contests");
        }

        [Test]
        public void AContestingEnemyIsPingedAtFortyFiveSecondsAndTheRingGivesFiveSecondsAtNinety()
        {
            var r = Stage(1, 2); var c = Ctl(r, 1); PutAt(r, 0, c);
            var e = Dummy(r, c[0] + 3, c[2]);
            var ev = Run(r, 44); Assert.AreEqual(0f, e.Ping); Assert.AreEqual(0, ev.Count(x => x.Type == HlEv.Pinged));
            ev = Run(r, 2); Assert.Greater(e.Ping, 0f, "pinged as by Trace after 45 s"); Assert.AreEqual(0f, r.StopT, 0.01f);
            Run(r, 44.5f); Assert.AreEqual(5f, r.StopT, 0.3f, "90 s contested: 5 s of credit");
        }

        // ---- Gates (stops 2 and 8)

        [Test]
        public void AGateOpensOnlyWithTheGarrisonDeadThenHoldsEThreeSeconds()
        {
            var r = Stage(2, 1, keepGuards: true); var c = Ctl(r, 2); PutAt(r, 0, c);
            var guards = r.Enemies.Where(e => e.Site == r.StopGarrisonOf(2)).ToList(); Assert.Greater(guards.Count, 0);
            foreach (var g in guards) { g.Stag = 1e6f; g.Cd = 99; }
            var ev = Run(r, 5, use: true);
            Assert.AreEqual(0, Count(ev, HlEv.StopDone), "the garrison lives: the gate waits"); Assert.AreEqual(5, r.StopWhy, "waiting at a gate");
            foreach (var g in guards) g.Alive = false;
            ev = Run(r, 2.5f, use: true); Assert.AreEqual(0, Count(ev, HlEv.StopDone));
            ev = Run(r, 1f, use: true); Assert.AreEqual(1, Count(ev, HlEv.StopDone));
        }

        [Test]
        public void ShootingTheCraneHookDropsAContainerOnTheEnemiesUnderIt()
        {
            var r = Stage(2); var h = r.Level.Mission.CraneHook; var drop = DistrictProfile.Foundry.CraneDrop;
            Put(r, 0, h[0] - 10, h[2]);
            var e = Dummy(r, (drop.X0 + drop.X1) / 2f, (drop.Z0 + drop.Z1) / 2f, up: 0f); float hp = e.Hp = 400; e.MaxHp = 400;
            r.Mechs[0].AimX = h[0]; var m = r.Mechs[0];
            var ev = new List<HlEvent>();
            for (int t = 0; t < 180; t++)
            {
                m.Heat = 0; m.X = h[0] - 10; m.Z = h[2];
                var inp = PilotInput.Make(0, 0, h[0], h[1], h[2], PilotInput.Fire); r.Step(new[] { inp }); ev.AddRange(r.Events); r.Events.Clear();
            }
            Assert.AreEqual(1, Count(ev, HlEv.CraneHookDown)); Assert.Less(e.Hp, hp);
        }

        // ---- Held control (stop 3)

        [Test]
        public void TheSignalBoxHoldsThirtySecondsAnEnemyInTheRingPausesItAndTwoHalfWavesComeEightSecondsApart()
        {
            var r = Stage(3, 2); var c = Ctl(r, 3); PutAt(r, 0, c);
            var ev = Run(r, 29.5f); Assert.AreEqual(0, Count(ev, HlEv.StopDone));
            Assert.GreaterOrEqual(Count(ev, HlEv.EnemySpawn), 2, "two half-waves");
            ev = Run(r, 1f); Assert.AreEqual(1, Count(ev, HlEv.StopDone)); Assert.AreEqual(1, Count(ev, HlEv.TrainShunt));
            Assert.Less(r.Calm, 24f, "the 25 s shunt calm waits for a clear field (the half-waves are still near) or 15 s");
            Run(r, 15.2f); Assert.GreaterOrEqual(r.Calm, 24f, "then a 25 s calm: no drops");
            Assert.AreEqual(2, r.Act, "the act 2 card");
        }

        [Test]
        public void AnEnemyInTheSignalBoxRingPausesTheHold()
        {
            var r = Stage(3, 2); var c = Ctl(r, 3); PutAt(r, 0, c);
            Run(r, 5); r.Enemies.Clear(); var e = Dummy(r, c[0] + 2, c[2]); float t = r.StopT;
            Run(r, 5); Assert.AreEqual(t, r.StopT, 0.02f);
        }

        [Test]
        public void TheHalfWavesLandEightSecondsApart()
        {
            var r = Stage(3, 2); var c = Ctl(r, 3); PutAt(r, 0, c);
            var times = new List<float>();
            Run(r, 12, each: d => { if (d.Events.Any(e => e.Type == HlEv.EnemySpawn)) times.Add(d.Clock); });
            Assert.GreaterOrEqual(times.Count, 2);
            Assert.AreEqual(8f, times.Max() - times.Min(), 0.2f);
        }

        // ---- The fork (stop 4)

        [Test]
        public void TheFirstLaneHeldTwoSecondsIsLockedAndALongerCalmOpensTheStop()
        {
            var r = Stage(4); Assert.GreaterOrEqual(r.Calm, 19.9f, "a 20 s calm on arrival");
            PutAt(r, 0, Ctl(r, 4, 1));   // lane B's ring
            var ev = Run(r, 1.5f); Assert.AreEqual(0, Count(ev, HlEv.BranchLocked));
            ev = Run(r, 1f); Assert.AreEqual(1, Count(ev, HlEv.BranchLocked)); Assert.AreEqual(2, r.Branch);
            var a = Stage(4); PutAt(a, 0, Ctl(a, 4, 0)); Run(a, 2.2f); Assert.AreEqual(1, a.Branch);
        }

        [Test]
        public void BranchAPaysThirtyScrapAndRestsTwentyFiveSeconds()
        {
            var r = Make(); r.DevConvoyTo(4); r.Enemies.Clear(); r.Garrisons.Clear();
            var bot = new ConvoyBot(r) { Lane = 1 };
            int s0 = r.Mechs[0].Scrap; var ev = new List<HlEvent>(); bool lull = false;
            for (int t = 0; t < 60 * 140 && r.Truck.Arc < r.StopArc(5) && r.State == RaidState.Playing; t++)   // GDD-D161: the plate store is rolled past; branch A rejoins at its spot
            {
                r.Step(bot.Tick()); ev.AddRange(r.Events); r.Events.Clear();
                if (r.Branch == 1 && r.Calm > 24f && r.CurStop < 0) lull = true;
            }
            Assert.IsTrue(lull, "a 25 s lull at the end of branch A");
            Assert.GreaterOrEqual(r.Mechs[0].Scrap - s0, 30 + 6, "+30 for the lane and the stop's pay");
        }

        [Test]
        public void BranchBDropsEveryThirtySecondsAndLaysAPodThatRepairsTheTruckTenPercent()
        {
            var r = Make(); r.DevConvoyTo(4, 2); r.Enemies.Clear(); r.Garrisons.Clear(); r.Branch = 2;
            r.DevConvoyLeave();
            var bot = new ConvoyBot(r) { Lane = 2 };
            bool pod = false; int drops = 0; int lastSeg = 0; float pre = -1;
            for (int t = 0; t < 60 * 150 && r.Truck.Arc < r.StopArc(5) && r.State == RaidState.Playing; t++)
            {
                r.Step(bot.Tick());
                if (r.Pods.Any(p => p.TruckShare > 0)) pod = true;
                if (r.SegDrops != lastSeg) { lastSeg = r.SegDrops; drops++; }
                r.Events.Clear();
            }
            Assert.IsTrue(pod, "the supply pod at B's midpoint repairs the truck"); Assert.GreaterOrEqual(drops, 2);
        }

        // ---- Loading (stop 5)

        [Test]
        public void EachLiftWaitsForTheLastLiftsWaveAndEachIsACheckpoint()
        {
            var r = Stage(5, 2); Follow(r);
            var ev = new List<HlEvent>(); int lift1 = -1;
            for (int t = 0; t < 60 * 40; t++) { Follow(r); r.Step(null); ev.AddRange(r.Events); r.Events.Clear(); if (lift1 < 0 && r.Lifts == 1) lift1 = t; }
            Assert.AreEqual(1, r.Lifts, "lift 1 is done, but its wave lives: lift 2 does not start");
            Assert.AreEqual(1, Count(ev, HlEv.LiftStart)); Assert.AreEqual(1, Count(ev, HlEv.Checkpoint));
            r.Enemies.Clear();
            ev = new List<HlEvent>();
            for (int t = 0; t < 60 * 120 && !r.Truck.Loaded; t++) { Follow(r); r.Step(null); ev.AddRange(r.Events); r.Events.Clear(); if (r.Enemies.Count > 0 && r.Enemies.All(e => e.Dropping == false) && t % 600 == 0) r.Enemies.Clear(); }
            Assert.IsTrue(r.Truck.Loaded, "the plate shows after the third lift");
            Assert.AreEqual(2, Count(ev, HlEv.LiftStart));
        }

        [Test]
        public void ALiftRunsOnlyWhileAMechIsWithinTwelveMetres()
        {
            var r = Stage(5); Put(r, 0, r.Truck.X + 40, r.Truck.Z); r.Enemies.Clear();
            Run(r, 30); Assert.AreEqual(0, r.Lifts); Assert.AreEqual(0f, r.StopT, 0.01f);
        }

        // ---- Refuel (stop 6)

        [Test]
        public void RefuelDropsNothingForFortySecondsAndRepairsThirtyPercent()
        {
            var r = Stage(6); r.Truck.Armor = 100f; Follow(r);
            var ev = new List<HlEvent>(); bool done = false;
            for (int t = 0; t < 60 * 45 && !done; t++) { Follow(r); r.Step(null); ev.AddRange(r.Events); r.Events.Clear(); done = ev.Any(e => e.Type == HlEv.StopDone); }
            Assert.AreEqual(0, ev.Count(e => e.Type == HlEv.EnemySpawn));
            Assert.AreEqual(100f + r.Truck.MaxArmor * (0.30f + r.Tune.RaceStopRepair), r.Truck.Armor, 2f);   // the stop's own mend: RaceStopRepair (GDD-D161, R3)
            Assert.AreEqual(40f, r.Clock, 1f);
        }

        // ---- The slag spill (stop 7)

        [Test]
        public void TheCrustFrontCreepsAfterTheThirdValveAndTheTruckNeverPassesIt()
        {
            var r = Stage(7); var M = r.Level.Mission; var m = r.Mechs[0];
            float hold = r.Truck.Arc; float tOpen = -1; float maxLead = -999;
            var ev = new List<HlEvent>();
            for (int t = 0; t < 60 * 120 && r.CurStop == 7; t++)
            {
                int k = -1; for (int i = 0; i < r.ValveHp.Length; i++) if (r.ValveHp[i] > 0) { k = i; break; }
                if (k >= 0) { m.Heat = 0; m.X = M.Valves[k][0] - 8; m.Z = M.Valves[k][2]; m.Y = r.FloorAt(m.X, m.Z, 3f, 40f); r.Step(new[] { PilotInput.Make(0, 0, M.Valves[k][0], r.Truck.Y + 1.5f, M.Valves[k][2], PilotInput.Fire) }); }
                else { Follow(r); r.Step(null); if (tOpen < 0) tOpen = r.Clock; }
                ev.AddRange(r.Events); r.Events.Clear();
                if (r.ValvesBroken == 3) maxLead = Math.Max(maxLead, r.Truck.Arc - (r.CrustMoved + hold));
                if (r.ValvesBroken < 3) Assert.AreEqual(hold, r.Truck.Arc, 0.01f, "the lane is blocked until the valves break");
            }
            Assert.AreEqual(3, Count(ev, HlEv.ValveBroken)); Assert.AreEqual(9, r.NextStop, "the spill cleared (the quay gate is rolled past, GDD-D161)");
            Assert.AreEqual(24f, r.Clock - tOpen, 1.5f, "the lane clears 24 s after the third valve");
            Assert.LessOrEqual(maxLead, 20f, "the truck stays behind the front (it starts 20 m back)");
        }

        // ---- Dock

        [Test]
        public void TheDockFillsInItsUnloadTimeAndHalfAsFastWithAnEnemyWithinTenMetres()   // Convoy fun round 1: solo 70 s (was 90), contested x0.5 (was 0.33)
        {
            var r = Stage(9); Follow(r);
            Run(r, 10, each: d => Follow(d)); Assert.AreEqual(10f / 70f, r.DockFill, 0.01f);
            float f = r.DockFill; var e = Dummy(r, r.Truck.X + 5, r.Truck.Z); e.Cd = 99;
            Run(r, 6, each: d => Follow(d)); Assert.AreEqual(6f / 70f * 0.5f, r.DockFill - f, 0.01f);
        }

        [Test]
        public void TheDockCheckpointsAtHalfSurgesAtSixtyPercentAndHoldsAtNinetyFiveWhileTheEliteLives()
        {
            var r = Stage(9); r.DockFill = 0.49f; Follow(r);
            var ev = Run(r, 3, each: d => Follow(d)); Assert.AreEqual(1, Count(ev, HlEv.Checkpoint), "a checkpoint at 50%"); Assert.AreEqual(0, Count(ev, HlEv.LastLoad));
            int n0 = r.Enemies.Count;
            ev = Run(r, 12, each: d => Follow(d)); Assert.AreEqual(1, Count(ev, HlEv.LastLoad), "LAST LOAD at 60%"); Assert.Greater(r.Enemies.Count, n0 + 1);
            foreach (var e in r.Enemies) { e.Stag = 1e6f; e.Cd = 99; }
            r.DockFill = 0.94f; Run(r, 8, each: d => { Follow(d); foreach (var e in d.Enemies) { e.Stag = 1e6f; e.Cd = 99; } });
            Assert.AreEqual(0.95f, r.DockFill, 0.001f, "held at 95%"); Assert.IsTrue(r.DockLocked);
            r.Enemies.Clear(); ev = Run(r, 8, each: d => Follow(d));
            Assert.AreEqual(1, Count(ev, HlEv.ConvoyDelivered), "the Elite dead, it fills to 100%");
        }

        // ---- The barricade, lulls, acts, newcomers

        [Test]
        public void TheBarricadeBlocksTheTruckUntilItIsShotDown()
        {
            var r = Make(); r.DevConvoyTo(3); r.DevConvoyLeave(); r.Enemies.Clear(); r.Garrisons.Clear();
            var b = r.Level.Mission.Barricade; var m = r.Mechs[0];
            for (int t = 0; t < 60 * 120; t++) { Follow(r); r.Step(null); r.Events.Clear(); r.Enemies.Clear(); if (r.Truck.Why == 2) break; }
            Assert.IsTrue(r.BarOn); Assert.AreEqual(2, r.Truck.Why, "held: blocked"); Assert.Less(r.Truck.Arc, r.BarArc);
            var ev = new List<HlEvent>(); float t0 = r.Clock;
            for (int t = 0; t < 60 * 30 && r.BarOn; t++)
            {
                m.Heat = 0; m.X = b[0] - 12; m.Z = b[2]; m.Y = r.FloorAt(m.X, m.Z, 3f, 40f);
                r.Step(new[] { PilotInput.Make(0, 0, b[0], r.Truck.Y + 2f, b[2], PilotInput.Fire) }); ev.AddRange(r.Events); r.Events.Clear(); r.Enemies.Clear();
            }
            Assert.IsFalse(r.BarOn); Assert.AreEqual(1, Count(ev, HlEv.BarricadeDown));
            Assert.AreEqual(700f * r.Tune.SoloBarricadeScale / (Hardlight.Sim.HlTune.GunDmg * Hardlight.Sim.HlTune.GunRate), r.Clock - t0, 1.5f, "about 9.5 s for one mech at the solo scale (8 s for two at 700)");
        }

        [Test]
        public void ActsSwitchTheDropIntervalAtStopsThreeAndSeven()
        {
            var r = Stage(3); Assert.AreEqual(1, r.Act);
            PutAt(r, 0, Ctl(r, 3)); Run(r, 31); Assert.AreEqual(2, r.Act, "act 2 starts leaving the rail crossing");
            var s = Stage(7); Assert.AreEqual(3, s.Act, "act 3 starts at the slag spill");
        }

        [Test]
        public void TheFirstBulwarkStandsInTheAvenueOnTheStopThreeToFourLeg()   // with two pilots (GDD-D161, GF-2: not solo; HardlightConvoyRaceTests.T23)
        {
            var r = Make(2); r.DevConvoyTo(3); r.DevConvoyLeave(); r.Enemies.Clear(); r.Garrisons.Clear(); r.BarOn = false; r.Truck.Shield = 0;
            bool bulwark = false;
            for (int t = 0; t < 60 * 60 && !bulwark; t++) { Follow(r); r.Step(null); r.Events.Clear(); bulwark = r.Enemies.Any(e => e.Kind == EnemyKind.Bulwark); }
            Assert.IsTrue(bulwark);
        }

    }
}
