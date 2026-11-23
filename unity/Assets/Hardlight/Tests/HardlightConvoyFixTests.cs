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

        // The Convoy tunables are static fields of Raid: every test leaves them at their defaults. The resume path is kept behind MaxResumes (0 since
        // kr0's 2026-11-21 rule: a team wipe loses); its tests turn it on with Resumable().
        [TearDown]
        public void Defaults() { Raid.MaxResumes = 0; }
        static void Resumable() => Raid.MaxResumes = 3;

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
            // Protocol 54: the reach is UseGap from the truck's box, not from its centre (8 m along the truck is under 2 m from its end).
            float far = ConvoyTruck.HalfW + ConvoyTruck.UseGap + 2f, near = ConvoyTruck.HalfW + HlTune.MechRadius + 0.5f;
            var r = Make(); r.Enemies.Clear(); Put(r, 0, r.Truck.X, r.Truck.Z + far); Run(r, 5, use: true); Assert.AreEqual(0, r.CurStop, "2 m past the cab's reach: too far");
            Put(r, 0, r.Truck.X, r.Truck.Z + near); Run(r, 2.5f, use: true); Assert.AreEqual(-1, r.CurStop, "beside the cab: the truck starts");
        }

        [Test]
        public void ASoloPilotsGarrisonIsSevenTenthsAndTheTruckAQuarterTougher()
        {
            var solo = Make(1); var team = Make(2);
            int Guards(Raid r) => r.Enemies.Count(e => e.Site >= 0);
            Assert.Less(Guards(solo), Guards(team)); Assert.AreEqual(1.5f / 1.15f * team.Truck.MaxArmor, solo.Truck.MaxArmor, 0.01f);   // Convoy fun round 1: x1.5 solo, x1.15 duo
        }

        // ---- exploits

        [Test]
        public void EX1_TheDeliveryPaysOnceAndAWipeAtTheExitLosesWithNoSecondPay()   // GDD-D161: no stand-up after the delivery
        {
            var r = Stage(9); r.DockFill = 0.99f; r.Enemies.Clear(); r.LastLoadOn = true;
            var ev = Run(r, 3, each: d => Follow(d)); Assert.IsTrue(r.Delivered); Assert.AreEqual(1, Count(ev, HlEv.ConvoyDelivered));
            Wipe(r);
            ev = Run(r, 3); Assert.AreEqual(RaidState.Lost, r.State, "the wipe after the delivery is the loss");
            Assert.AreEqual(0, Count(ev, HlEv.StopStart), "no stop begins again"); Assert.AreEqual(0, Count(ev, HlEv.ConvoyDelivered), "no second delivery");
            Assert.AreEqual(0, r.Banked, "nothing banked");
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
            Assert.AreEqual(2, r.LastDrops, "solo: LastLoadDropsCapSolo 2 (Convoy fun round 1; the duo's 4 is HardlightConvoyFunR1Tests)");
        }

        [Test]
        public void EX4_AWipeAtTheDockHalfClearsTheLastLoadAndItStartsAfresh()
        {
            Resumable();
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
        public void EX5_AResumeRevivesAtTheReviveShareCapsAtThreeAndNeverMendsTheTruck()   // with resumes on (MaxResumes 3)
        {
            Resumable();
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
            // GDD-D169 R1: a solo stop calls one every 30 s, so the cap takes about 4 minutes; the IMPOUND clock (GDD-D161) is held full so the truck is not impounded first
            var ev = Run(r, 400, each: d => { d.Truck.Armor = 1e6f; if (d.RaceT < 60f) d.DevRace(240f); d.Enemies.RemoveAll(e => e.RespOf >= 0); foreach (var e in d.Enemies) { e.Cd = 99; e.Stag = 1e6f; } });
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
            Resumable();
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
            Resumable();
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
            Resumable();
            var r = Stage(3, 2); Put(r, 0, Ctl(r, 3)[0], Ctl(r, 3)[2]); Run(r, 31);
            Assert.AreEqual(4, r.Cp.Next);
            r.BarOn = false; r.BarHp = 0; Wipe(r); Run(r, 0.2f);
            Assert.IsTrue(r.BarOn, "the barricade stands again"); Assert.AreEqual(r.Tune.BarricadeHp, r.BarHp, 0.5f);
        }

        // ---- kr0 2026-11-21: a Convoy team wipe loses the mission (MaxResumes 0)

        [Test]
        public void TheConvoyNumbers() { Assert.AreEqual(0, Raid.MaxResumes); Assert.AreEqual(0.5f, new MissionTune().SoloBarricadeScale); }

        [Test]
        public void TheFirstWipeBeforeTheDeliveryLosesTheRaid()
        {
            var r = Stage(1); var c = Ctl(r, 1); Put(r, 0, c[0], c[2]); Run(r, 11); Assert.AreEqual(1, r.CheckpointNo, "a checkpoint stands");
            Wipe(r); var ev = Run(r, 0.1f);
            Assert.AreEqual(RaidState.Lost, r.State, "no resume: the wipe is the loss"); Assert.AreEqual(0, r.Resumes);
            Assert.AreEqual(0, Count(ev, HlEv.Checkpoint), "no resume event");
        }

        // ---- the solo barricade (GF-2) and EX-4

        [Test]
        public void TheSoloBarricadeIs350_AtTheStartAndAfterAResume_TwoPilots700()   // GDD-D161 (GF-2): 0.6 to 0.5
        {
            Assert.AreEqual(350f, Make(1).BarHp, 0.01f); Assert.AreEqual(700f, Make(2).BarHp, 0.01f);
            Resumable();
            var r = Stage(3); Put(r, 0, Ctl(r, 3)[0], Ctl(r, 3)[2]); Run(r, 31);
            Assert.AreEqual(4, r.Cp.Next); Assert.AreEqual(350f, r.BarricadeMax, 0.01f);
            r.BarOn = false; r.BarHp = 0; Wipe(r); Run(r, 0.2f);
            Assert.IsTrue(r.BarOn); Assert.AreEqual(350f, r.BarHp, 0.5f, "a solo resume (resumes on) stands it at 350 again");
        }
    }
}
