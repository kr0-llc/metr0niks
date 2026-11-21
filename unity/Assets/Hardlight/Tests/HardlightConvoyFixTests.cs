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
    // Slice 4 fixes, rounds 1 and 2 (game-feel, exploit-hunter and the reviewer, 2026-11-18): one rule per test.
    public class HardlightConvoyFixTests
    {
        static int Count(List<HlEvent> ev, HlEv t) => ev.Count(e => e.Type == t);
        static int[] Ctl(Raid r, int stop, int k = 0) => r.Level.Mission.Stops[stop].Controls[k];
        static void Follow(Raid d, float behind = 4f) { foreach (var m in d.Mechs) { m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); } }
        static void Wipe(Raid r) { foreach (var m in r.Mechs) { m.Armor = 0; m.Dead = true; } }
        static void Inert(Raid d) { foreach (var e in d.Enemies) { e.Stag = 1e6f; e.Cd = 99; } }

        // GDD-D156's tunables are static fields of Raid: every test leaves them at their defaults.
        [TearDown]
        public void Defaults() { Raid.ResumeMechArmor = 1; Raid.ResumeTruckArmor = 1; Raid.ResumeTruckFloor = 0.25f; Raid.MaxResumes = 3; Raid.SoloBarricadeScale = 0.6f; }

        // ---- code fixes

        [Test]
        public void TheLastLiftWaitsForItsWaveToClearBeforeTheStopIsDone()
        {
            var r = Stage(5, 2); r.Lifts = 2; r.Truck.Armor = 1e6f;
            Run(r, 27, each: d => { Follow(d); Inert(d); });
            Assert.AreEqual(3, r.Lifts, "the third lift is in"); Assert.IsFalse(r.Truck.Loaded, "but its wave lives: the plate is not loaded"); Assert.AreEqual(5, r.CurStop);
            r.Enemies.Clear(); Run(r, 0.5f, each: d => Follow(d));
            Assert.IsTrue(r.Truck.Loaded); Assert.AreEqual(-1, r.CurStop, "the wave dead, the stop is done");
        }

        [Test]
        public void TheRefuelWaitsForAClearFieldOrFifteenSeconds()
        {
            var r = Stage(6); r.Truck.Armor = 1e6f;
            var e = Dummy(r, r.Truck.X + 40, r.Truck.Z); e.Cd = 99;
            Run(r, 10, each: d => Follow(d)); Assert.AreEqual(0f, r.StopT, 0.01f, "an enemy within 90 m: the refuel has not started");
            Run(r, 6, each: d => { Follow(d); Inert(d); }); Assert.Greater(r.StopT, 0.5f, "after 15 s it starts anyway");
            var q = Stage(6); Dummy(q, q.Truck.X + 40, q.Truck.Z).Cd = 99; q.Enemies.Clear();
            Run(q, 2, each: d => Follow(d)); Assert.AreEqual(2f, q.StopT, 0.1f, "a clear field: it starts at once");
        }

        [Test]
        public void TheShuntCalmStartsOnAClearFieldOrAfterFifteenSeconds()
        {
            var r = Stage(3, 2); var c = Ctl(r, 3); Put(r, 0, c[0], c[2]);
            Run(r, 31, each: d => { if (d.Calm > 0 || d.Act == 2) d.Enemies.Clear(); });
            Assert.AreEqual(2, r.Act); Assert.GreaterOrEqual(r.Calm, 24f, "a clear field: the 25 s calm at once");
        }

        [Test]
        public void TheChipReportsNoPilotWhenNobodyIsNearAtALiftTheRefuelAndTheDock()
        {
            foreach (int s in new[] { 5, 6, 9 })
            {
                var r = Stage(s); Put(r, 0, r.Truck.X + 60, r.Truck.Z); Run(r, 1);
                Assert.AreEqual(0, r.Truck.Why, "stop " + s + ": no pilot near");
            }
            var g = Stage(5); Follow(g); Run(g, 1, each: d => Follow(d)); Assert.AreEqual(1, g.Truck.Why, "a pilot near at the lift: stop work");
        }

        [Test]
        public void TheLeashHoldsAGraceOfThreeTenthsOfASecondAtTheEdge()
        {
            var r = Make(); r.Enemies.Clear(); LeaveDepot(r);
            Run(r, 1, each: d => Follow(d, 11f)); Assert.IsTrue(r.Truck.Rolling);
            Run(r, 0.2f, each: d => Follow(d, 14f)); Assert.IsTrue(r.Truck.Rolling, "0.2 s over the edge: still rolling");
            Run(r, 0.3f, each: d => Follow(d, 14f)); Assert.IsFalse(r.Truck.Rolling, "past the grace: held");
        }

        [Test]
        public void TheDepotNeedsTheCabWithinConsoleR()
        {
            var r = Make(); r.Enemies.Clear(); Put(r, 0, r.Truck.X - 8, r.Truck.Z); Run(r, 5, use: true); Assert.AreEqual(0, r.CurStop, "8 m: too far");
            Put(r, 0, r.Truck.X - 5, r.Truck.Z); Run(r, 2.5f, use: true); Assert.AreEqual(-1, r.CurStop, "5 m: the truck starts");
        }

        [Test]
        public void ASoloPilotsGarrisonIsSevenTenthsAndTheTruckAQuarterTougher()
        {
            var solo = Make(1); var team = Make(2);
            int Guards(Raid r) => r.Enemies.Count(e => e.Site >= 0);
            Assert.Less(Guards(solo), Guards(team)); Assert.AreEqual(1.25f * team.Truck.MaxArmor, solo.Truck.MaxArmor, 0.01f);
        }

        // ---- exploits

        [Test]
        public void EX1_TheDeliveryPaysOnceAndAWipeAtTheExitRestartsNothing()
        {
            var r = Stage(9); r.DockFill = 0.99f; r.Enemies.Clear(); r.LastLoadOn = true;
            var ev = Run(r, 3, each: d => Follow(d)); Assert.IsTrue(r.Delivered);
            int s = r.Mechs[0].Scrap; Wipe(r);
            ev = Run(r, 3); Assert.AreEqual(RaidState.Playing, r.State); Assert.IsFalse(r.Mechs[0].Dead, "the crew stands up");
            Assert.AreEqual(0, Count(ev, HlEv.StopStart), "no stop begins again"); Assert.AreEqual(0, Count(ev, HlEv.ConvoyDelivered), "no second delivery");
            Assert.AreEqual(s, r.Mechs[0].Scrap, "no second pay"); Assert.AreEqual(-1, r.CurStop); Assert.IsTrue(r.ExitLit);
        }

        [Test]
        public void EX2_TheSpillDropsThreeTimesAtMostUntilAValveBreaks()
        {
            var r = Stage(7); r.Truck.Armor = 1e6f;
            Run(r, 200, each: d => { Follow(d); d.Enemies.Clear(); });
            Assert.AreEqual(3, r.SpillDrops, "three groups, then no more");
        }

        [Test]
        public void EX3_TheDockLockLetsGoAfterSixtySecondsWithNoDamageToTheElite()
        {
            var r = Stage(9); r.DockFill = 0.59f; r.Truck.Armor = 1e6f;
            Run(r, 5, each: d => { Follow(d); Inert(d); }); Assert.IsTrue(r.LastLoadOn);
            r.DockFill = 0.95f; r.Enemies.RemoveAll(e => !e.Elite); foreach (var e in r.Enemies) e.Dropping = false;
            Run(r, 30, each: d => { Follow(d); Inert(d); }); Assert.IsTrue(r.DockLocked, "the Elite lives: locked at 95%");
            Run(r, 40, each: d => { Follow(d); Inert(d); });
            Assert.IsTrue(r.LockBroken); Assert.IsFalse(r.DockLocked); Assert.IsTrue(r.Delivered, "unhurt for 60 s: the lock lets go and the dock finishes");
        }

        [Test]
        public void EX3_TheLastLoadDropsAreCapped()
        {
            var r = Stage(9); r.DockFill = 0.59f; r.Truck.Armor = 1e6f;
            Run(r, 200, each: d => { Follow(d); d.DockFill = Math.Min(d.DockFill, 0.9f); d.Enemies.Clear(); });
            Assert.AreEqual(4, r.LastDrops);
        }

        [Test]
        public void EX4_AWipeAtTheDockHalfClearsTheLastLoadAndItStartsAfresh()
        {
            var r = Stage(9); r.DockFill = 0.49f; r.Truck.Armor = 1e6f;
            Run(r, 16, each: d => { Follow(d); Inert(d); });
            Assert.IsTrue(r.LastLoadOn); Assert.AreEqual(2, r.Cp.Phase);
            Wipe(r); var ev = Run(r, 0.2f);
            Assert.AreEqual(1, r.Resumes); Assert.IsFalse(r.LastLoadOn); Assert.IsFalse(r.DockLocked); Assert.AreEqual(9, r.CurStop, "back at the dock");
            Assert.AreEqual(r.Cp.Fill, r.DockFill, 0.01f, "the dock as it stood at the half");
            r.Enemies.Clear(); ev = Run(r, 14, each: d => { Follow(d); Inert(d); });
            Assert.AreEqual(1, Count(ev, HlEv.LastLoad), "the surge comes again at 60%"); Assert.IsTrue(r.Enemies.Any(e => e.Elite), "with its Elite");
        }

        [Test]
        public void EX5_ModesZeroZero_AResumeRevivesAtTheReviveShareCapsAtThreeAndNeverMendsTheTruck()   // the pre-D156 resume, kr0's "keep"
        {
            Raid.ResumeMechArmor = 0; Raid.ResumeTruckArmor = 0;
            var r = Stage(1); var c = Ctl(r, 1); Put(r, 0, c[0], c[2]); Run(r, 11); Assert.AreEqual(1, r.CheckpointNo);
            r.Truck.Armor = r.Cp.Armor * 0.4f; float low = r.Truck.Armor;
            for (int i = 1; i <= 3; i++)
            {
                r.Mechs[0].MaxArmor = 1000; Wipe(r); Run(r, 0.1f);
                Assert.AreEqual(RaidState.Playing, r.State, "resume " + i); Assert.AreEqual(i, r.Resumes);
                Assert.AreEqual(Revive.Armor(r.Rules, 1000), r.Mechs[0].Armor, 5f, "revived at the Revive share, not whole");
                Assert.AreEqual(low, r.Truck.Armor, 0.5f, "the truck keeps the lower armour");
            }
            Wipe(r); Run(r, 0.1f); Assert.AreEqual(RaidState.Lost, r.State, "the fourth wipe is the loss");
        }

        [Test]
        public void EX6_AnAlertCallsAtMostEightResponseDrones()
        {
            var r = Make(1); var g = r.Garrisons[0]; var st = r.Level.Mission.Stops[1];
            Put(r, 0, st.Plaza.CX, st.Plaza.CZ);
            var ev = Run(r, 300, each: d => { d.Truck.Armor = 1e6f; d.Enemies.RemoveAll(e => e.RespOf >= 0); foreach (var e in d.Enemies) { e.Cd = 99; e.Stag = 1e6f; } });
            Assert.AreEqual(8, Count(ev, HlEv.ResponseDrop));
        }

        [Test]
        public void EX9_OnlyAPilotWithTheTruckIsPaid()
        {
            var r = Stage(1, 2); var c = Ctl(r, 1); Put(r, 0, c[0], c[2]); Put(r, 1, r.Truck.X + 300, r.Truck.Z);
            int a = r.Mechs[0].Scrap, b = r.Mechs[1].Scrap; Run(r, 16);
            Assert.AreEqual(1, r.CheckpointNo); Assert.Greater(r.Mechs[0].Scrap, a); Assert.AreEqual(b, r.Mechs[1].Scrap, "300 m away: not paid");
            var u = Stage(1, 2); Put(u, 0, Ctl(u, 1)[0], Ctl(u, 1)[2]); u.Mechs[1].Y = u.Truck.Y + 30f; u.Mechs[1].X = u.Truck.X; u.Mechs[1].Z = u.Truck.Z - 3;
            Assert.IsFalse(Math.Abs(u.Mechs[1].Y - u.Truck.Y) <= u.Tune.PayDy, "30 m up is not with the truck");
        }

        // ---- resumes (reviewer round 2)

        [Test]
        public void AWipeBeforeTheFirstStopResumesOnTheRoadInActOneWithItsDrops()
        {
            var r = Make(2); r.Enemies.RemoveAll(e => e.Site < 0); LeaveDepot(r);
            Assert.AreEqual(1, r.Act); Assert.AreEqual(0, r.Cp.Next - 1, "the seed checkpoint is before stop 1");
            Wipe(r); var ev = Run(r, 0.2f);
            Assert.AreEqual(1, r.Resumes); Assert.AreEqual(1, r.Act, "act 1 on resume"); Assert.AreEqual(-1, r.CurStop, "no depot hold again"); Assert.AreEqual(0, Count(ev, HlEv.StopStart));
            Assert.IsTrue(r.Cp.Act == 1, "the seed checkpoint is act 1");
            r.Calm = 0; r.Garrisons.Clear(); r.Enemies.Clear(); r.BarOn = false;
            r.NextStop = 2; r.Truck.Arc = 0;   // far from the weigh-gate: nothing holds the truck for 40 s of rolling
            Run(r, 45, each: d => { Follow(d); d.Truck.Armor = 1e6f; });
            Assert.GreaterOrEqual(r.SegDrops, 1, "segment drops run");
        }

        [Test]
        public void AWipeMidLiftReturnsToThePlateStoreWithItsLiftsDone()
        {
            var r = Stage(5, 2); r.Truck.Armor = 1e6f;
            Run(r, 26, each: d => { Follow(d); Inert(d); }); Assert.AreEqual(1, r.Lifts); Assert.AreEqual(1, r.Cp.Phase);
            r.Enemies.Clear(); Run(r, 5, each: d => Follow(d));   // lift 2 under way
            Wipe(r); var ev = Run(r, 0.2f);
            Assert.AreEqual(1, r.Resumes); Assert.AreEqual(5, r.CurStop); Assert.AreEqual(1, r.Lifts); Assert.IsFalse(r.Truck.Loaded);
            ev.AddRange(Run(r, 1, each: d => { Follow(d); d.Truck.Armor = 1e6f; })); Assert.AreEqual(1, Count(ev, HlEv.LiftStart), "lift 2 starts again");
        }

        [Test]
        public void AWipeAfterTheRailCrossingRestoresTheBarricadeAndTheBulwark()
        {
            var r = Stage(3, 2); Put(r, 0, Ctl(r, 3)[0], Ctl(r, 3)[2]); Run(r, 31);
            Assert.AreEqual(4, r.Cp.Next);
            r.BarOn = false; r.BarHp = 0; Wipe(r); Run(r, 0.2f);
            Assert.IsTrue(r.BarOn, "the barricade stands again"); Assert.AreEqual(r.Tune.BarricadeHp, r.BarHp, 0.5f);
        }

        // ---- GDD-D156: a wipe resumes at the checkpoint's armour (Proposed, built at its defaults 2026-11-21)

        // Stop 1 cleared with mech armour held at `armor` (the second pilot, when there is one, down the whole time): the checkpoint snaps them.
        static Raid Checkpointed(float armor, int players = 1)
        {
            var r = Stage(1, players); var c = Ctl(r, 1);
            foreach (var m in r.Mechs) { m.MaxArmor = 100; m.Armor = armor; }
            if (players > 1) { r.Mechs[1].Armor = 0; r.Mechs[1].Dead = true; }
            Put(r, 0, c[0], c[2]); Run(r, players > 1 ? 16 : 11, each: d => { d.Enemies.Clear(); if (d.CheckpointNo == 0) d.Mechs[0].Armor = armor; });
            Assert.AreEqual(1, r.CheckpointNo, "stop 1 cleared");
            return r;
        }

        [Test]
        public void TheResumeNumbers()
        {
            Assert.AreEqual(1, Raid.ResumeMechArmor); Assert.AreEqual(1, Raid.ResumeTruckArmor); Assert.AreEqual(0.25f, Raid.ResumeTruckFloor);
            Assert.AreEqual(3, Raid.MaxResumes); Assert.AreEqual(0.6f, Raid.SoloBarricadeScale);
        }

        [Test]
        public void AWipeResumesEachMechAtItsCheckpointArmour_OrTheReviveShare()
        {
            var r = Checkpointed(69f); Assert.AreEqual(69f, r.Cp.MechArmor[0], 0.01f);
            r.Mechs[0].Armor = 10; Wipe(r); Run(r, 0.1f);
            Assert.AreEqual(1, r.Resumes); Assert.AreEqual(69f, r.Mechs[0].Armor, 0.01f, "as it stood at the checkpoint");

            var low = Checkpointed(20f, 2); float share = Revive.Armor(low.Rules, 100);
            Assert.AreEqual(0f, low.Cp.MechArmor[1], "a mech down at the checkpoint is snapped at 0");
            Wipe(low); Run(low, 0.1f);
            Assert.AreEqual(Math.Max(20f, share), low.Mechs[0].Armor, 0.01f, "made at 20: never under the Revive share");
            Assert.AreEqual(share, low.Mechs[1].Armor, 0.01f, "down at the checkpoint: the Revive share");
        }

        [Test]
        public void AWipeResumesTheTruckAtItsCheckpointArmour()
        {
            var r = Checkpointed(80f); float cp = r.Cp.Armor; r.Truck.Armor = cp * 0.6f;
            Wipe(r); Run(r, 0.1f);
            Assert.AreEqual(cp, r.Truck.Armor, 0.5f, "back as it stood");
        }

        [Test]
        public void EX1_ATruckUnderAQuarter_GainsOnlyAQuarter()
        {
            var r = Checkpointed(80f); float max = r.Truck.MaxArmor;
            Assume.That(r.Cp.Armor, Is.GreaterThan(0.3f * max));
            r.Truck.Armor = 0.05f * max; Wipe(r); Run(r, 0.1f);
            Assert.AreEqual(0.30f * max, r.Truck.Armor, 0.5f, "a wipe at 5% resumes at 30%, not the checkpoint's");
        }

        [Test]
        public void TheModes_ZeroZeroIsToday_TwoOneIsFull()
        {
            Raid.ResumeMechArmor = 0; Raid.ResumeTruckArmor = 0;
            var r = Checkpointed(69f); float cp = r.Cp.Armor; r.Truck.Armor = cp * 0.6f; Wipe(r); Run(r, 0.1f);
            Assert.AreEqual(Revive.Armor(r.Rules, 100), r.Mechs[0].Armor, 0.01f, "(0, 0): the Revive share"); Assert.AreEqual(cp * 0.6f, r.Truck.Armor, 0.5f, "and the lower truck");
            Raid.ResumeMechArmor = 2; Raid.ResumeTruckArmor = 1;
            var f = Checkpointed(69f); float fc = f.Cp.Armor; f.Truck.Armor = fc * 0.6f; Wipe(f); Run(f, 0.1f);
            Assert.AreEqual(100f, f.Mechs[0].Armor, 0.01f, "(2, 1): full"); Assert.AreEqual(fc, f.Truck.Armor, 0.5f);
        }

        [Test]
        public void TheFourthWipeLoses_AndAtMaxResumesZeroTheFirstDoes()
        {
            var r = Checkpointed(69f);
            for (int i = 1; i <= 3; i++) { Wipe(r); Run(r, 0.1f); Assert.AreEqual(RaidState.Playing, r.State, "resume " + i); }
            Wipe(r); Run(r, 0.1f); Assert.AreEqual(RaidState.Lost, r.State, "the fourth wipe is the loss");
            Raid.MaxResumes = 0;
            var z = Checkpointed(69f); Wipe(z); Run(z, 0.1f);
            Assert.AreEqual(RaidState.Lost, z.State, "no resumes: the first wipe before the delivery loses"); Assert.AreEqual(0, z.Resumes);
        }

        [Test]
        public void EX2_AResumeCostsTheLegsScrap_AndClearsTheCubesDroppedSince()
        {
            var r = Checkpointed(69f); int cp = r.Cp.MechScrap[0]; int floor = r.Scraps.Count;
            r.Mechs[0].Scrap = cp + 50; r.Scraps.Add(new ScrapCube { X = r.Truck.X + 30, Y = r.Truck.Y, Z = r.Truck.Z, Worth = 1 });
            Wipe(r); Run(r, 0.05f);
            Assert.AreEqual(cp, r.Mechs[0].Scrap, "back to the checkpoint's scrap"); Assert.AreEqual(floor, r.Scraps.Count, "the cube dropped since is gone");
            var s = Checkpointed(69f); s.Mechs[0].Scrap = s.Cp.MechScrap[0] - 5; Wipe(s); Run(s, 0.05f);
            Assert.AreEqual(s.Cp.MechScrap[0] - 5, s.Mechs[0].Scrap, "a spend since is never refunded");
        }

        // ---- the solo barricade (GF-2) and EX-4

        [Test]
        public void TheSoloBarricadeIs420_AtTheStartAndAfterAResume_TwoPilots700()
        {
            Assert.AreEqual(420f, Make(1).BarHp, 0.01f); Assert.AreEqual(700f, Make(2).BarHp, 0.01f);
            var r = Stage(3); Put(r, 0, Ctl(r, 3)[0], Ctl(r, 3)[2]); Run(r, 31);
            Assert.AreEqual(4, r.Cp.Next);
            r.BarOn = false; r.BarHp = 0; Wipe(r); Run(r, 0.2f);
            Assert.IsTrue(r.BarOn); Assert.AreEqual(420f, r.BarHp, 0.5f, "a solo resume stands it at 420 again");
        }
    }
}
