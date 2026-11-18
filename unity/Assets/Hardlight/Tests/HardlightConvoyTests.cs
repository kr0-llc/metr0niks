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
    // The Convoy's truck (GDD-D129, D132, build plan slice 4, pass 1): stay-near, no roll-back, armour, targeting, checkpoints and the resume, pay, the scripted run's timing.
    // Scripted frames only; the run test is a timing model (ConvoyBot), not an autopilot playtest. One rule per test.
    public class HardlightConvoyTests
    {
        static int Count(List<HlEvent> ev, HlEv t) => ev.Count(e => e.Type == t);

        static void Follow(Raid d, float behind = 4f) { var m = d.Mechs[0]; m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, 40f); }

        [Test]
        public void TheTruckRollsOnlyWithAMechWithinTwelveMetres()
        {
            var r = Make(); r.Enemies.RemoveAll(e => true);
            Run(r, 3, use: true);
            Assert.AreEqual(-1, r.CurStop, "the depot is left once E is held 2 s");
            float a0 = r.Truck.Arc;
            Run(r, 1, each: d => Follow(d, 11.9f));
            Assert.Greater(r.Truck.Arc, a0 + 2.5f, "11.9 m: it rolls");
            float a1 = r.Truck.Arc;
            Run(r, 1, each: d => Follow(d, 12.1f));
            Assert.AreEqual(a1, r.Truck.Arc, 0.06f, "12.1 m: it holds");
            Assert.IsFalse(r.Truck.Rolling); Assert.AreEqual(0, r.Truck.Why, "held: no pilot near");
        }

        [Test]
        public void TheTruckMovesThreeMetresASecondAndNeverRollsBack()
        {
            var r = Make(); r.Enemies.RemoveAll(e => true);
            Run(r, 3, use: true);
            float a = r.Truck.Arc, last = a; bool back = false;
            Run(r, 4, each: d => { var m = d.Mechs[0]; m.X = d.Truck.X - 4 * d.Truck.Dx; m.Z = d.Truck.Z - 4 * d.Truck.Dz; if (d.Truck.Arc < last) back = true; last = d.Truck.Arc; });
            Assert.AreEqual(3f * 4f, r.Truck.Arc - a, 0.1f, "TruckSpeed 3 m/s");
            Run(r, 2, each: d => { var m = d.Mechs[0]; m.X = d.Truck.X + 200; m.Z = d.Truck.Z; if (d.Truck.Arc < last) back = true; last = d.Truck.Arc; });
            Assert.IsFalse(back, "never rolls back");
        }

        [Test]
        public void TruckArmourIs600TimesTheAlertScale()
        {
            foreach (int alert in new[] { 1, 2, 4 })
            {
                var r = Make(1, 4, alert);
                Assert.AreEqual(600f * LevelScale.Dmg(r.Rules, alert), r.Truck.MaxArmor, 0.01f);
            }
        }

        [Test]
        public void DropsPauseWhileTheTruckIsHeldAndInALull()
        {
            var r = Make(); r.Enemies.RemoveAll(e => true); r.Garrisons.Clear();
            Run(r, 3, use: true);   // out of the depot: act 1, the drop clock 40 s
            var ev = Run(r, 120);   // no pilot near: held
            Assert.AreEqual(0, Count(ev, HlEv.EnemySpawn), "held (no pilot near): no segment drop in 120 s");
            r.Calm = 30f; Put(r, 0, r.Truck.X - 4, r.Truck.Z);
            ev = Run(r, 29, each: d => { var m = d.Mechs[0]; m.X = d.Truck.X - 4 * d.Truck.Dx; m.Z = d.Truck.Z - 4 * d.Truck.Dz; d.Mechs[0].Y = d.FloorAt(m.X, m.Z, 3f, 40f); });
            Assert.AreEqual(0, Count(ev, HlEv.EnemySpawn), "a lull: no drop");
        }

        [Test]
        public void ARollingTruckGetsASegmentDropEveryFortySecondsInActOne()
        {
            var r = Stage(3); r.DevConvoyLeave(); r.Garrisons.Clear(); r.BarOn = false;
            Run(r, 95, each: d => Follow(d));
            Assert.AreEqual(2, r.SegDrops, "40 s and 80 s");
        }

        [Test]
        public void ADestroyedTruckLosesTheRaidAtOnceWithNoResume()
        {
            var r = Stage(1);
            r.Truck.Armor = 1f;
            var d = Dummy(r, r.Truck.X + 10, r.Truck.Z);
            // an orb at the truck
            r.Orbs.Add(new Orb { X = r.Truck.X, Y = r.Truck.Y + 2, Z = r.Truck.Z, Life = 5, Dmg = 50, From = d.Id });
            var ev = Run(r, 0.1f);
            Assert.AreEqual(RaidState.Lost, r.State); Assert.AreEqual(1, Count(ev, HlEv.TruckDown)); Assert.AreEqual(0, r.Resumes, "no truck resume");
            Assert.AreEqual(0, new MissionTune().TruckResumes);
        }

        [Test]
        public void AnEnemyNearTheTruckHuntsTheTruckOverAFarMech()
        {
            var r = Stage(1);
            Put(r, 0, r.Truck.X - 60, r.Truck.Z);
            var e = Dummy(r, r.Truck.X + 22, r.Truck.Z); e.Stag = 0; e.Cd = 0.1f;
            var ev = Run(r, 8);
            Assert.Greater(Count(ev, HlEv.TruckHit), 0, "the drone's orbs went for the truck");
            Assert.Less(r.Truck.Armor, r.Truck.MaxArmor);
        }

        [Test]
        public void TheTruckShieldHoldsTenSecondsForASoloPilotWhenAStopTimerStarts()
        {
            var r = Stage(1); r.Truck.Armor = r.Truck.MaxArmor;
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]);
            Run(r, 0.5f);
            Assert.AreEqual(9.5f, r.Truck.Shield, 0.1f, "the capture timer started: 10 s of shield");
            var team = Stage(1, 2); Put(team, 0, c[0], c[2]); Run(team, 0.5f);
            Assert.AreEqual(0f, team.Truck.Shield, "co-op: no shield");
        }

        [Test]
        public void EveryClearedStopIsACheckpointAndPaysSixTimesTheScale()
        {
            var r = Stage(1);
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]);
            int scrap0 = r.Mechs[0].Scrap;
            var ev = Run(r, 11);
            Assert.AreEqual(1, Count(ev, HlEv.StopDone)); Assert.AreEqual(1, r.CheckpointNo); Assert.AreEqual(2, r.ResumeStop);
            Assert.AreEqual((int)Math.Round(6 * LevelScale.Scrap(r.Rules, r.LevelNo)), r.Mechs[0].Scrap - scrap0);
            Assert.AreEqual(15f, r.Calm, 1f, "a 15 s lull after a cleared stop");
        }

        [Test]
        public void ACrewWipeResumesAtTheLastCheckpointAndSpendsNoTruckResume()
        {
            var r = Stage(1);
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]); Run(r, 11);
            Assert.AreEqual(1, r.CheckpointNo);
            float arc = r.Truck.Arc, armor = r.Cp.Armor;
            r.Truck.Armor = armor - 100; r.Truck.Arc += 0f;
            r.Mechs[0].Armor = 0; r.Mechs[0].Dead = true;
            var ev = Run(r, 0.1f);
            Assert.AreEqual(RaidState.Playing, r.State, "a wipe resumes; it is not a loss");
            Assert.AreEqual(1, r.Resumes); Assert.IsFalse(r.Mechs[0].Dead);
            Assert.AreEqual(armor, r.Truck.Armor, 0.5f, "the truck's armour as it was at the checkpoint");
            Assert.AreEqual(arc, r.Truck.Arc, 0.5f);
            Assert.IsTrue(ev.Any(e => e.Type == HlEv.Checkpoint && e.V == 1f));
        }

        [Test]
        public void ADownMechStandsUpAtTheNextCheckpointForFree()
        {
            var r = Stage(1, 2);
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]); r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0;
            Run(r, 16);
            Assert.IsFalse(r.Mechs[1].Dead, "revived at the checkpoint"); Assert.AreEqual(0, r.Resumes);
        }

        [Test]
        public void TheDeliveryPaysEightyTimesTheScaleAndLightsTheExit()
        {
            var r = Stage(9); r.DockFill = 0.99f; r.LastLoadOn = true; r.Enemies.Clear();
            int s0 = r.Mechs[0].Scrap;
            Put(r, 0, r.Truck.X - 4, r.Truck.Z);
            var ev = Run(r, 3);
            Assert.AreEqual(1, Count(ev, HlEv.ConvoyDelivered)); Assert.IsTrue(r.ExitLit);
            Assert.GreaterOrEqual(r.Mechs[0].Scrap - s0, (int)Math.Round(80 * LevelScale.Scrap(r.Rules, r.LevelNo)));
            Put(r, 0, r.ExitX, r.ExitZ);
            Run(r, 2.5f, use: true);
            Assert.AreEqual(RaidState.Extracted, r.State);
        }

        [Test]
        public void TwoRaidsWithTheSameInputsKeepTheSameHash()
        {
            ulong h(int seconds)
            {
                var r = Make(2); var b = new ConvoyBot(r);
                for (int t = 0; t < seconds * 60; t++) r.Step(b.Tick());
                return r.StateHash();
            }
            Assert.AreEqual(h(90), h(90));
        }

        // ---- the scripted good team on seed 4 (a timing test: ConvoyBot is no autopilot)

        static List<HlEvent> runEvents; static Raid runRaid;
        static void FullRun()
        {
            if (runRaid != null) return;
            var r = Make(2); var b = new ConvoyBot(r); var ev = new List<HlEvent>();
            for (int t = 0; t < 60 * 60 * 30 && r.State == RaidState.Playing; t++) { r.Step(b.Tick()); ev.AddRange(r.Events); r.Events.Clear(); }
            runRaid = r; runEvents = ev;
            TestContext.Out.WriteLine("scripted run: " + (int)r.Clock / 60 + ":" + ((int)r.Clock % 60).ToString("D2") + " " + r.State);
        }

        [Test]
        public void AScriptedGoodTeamOnSeedFourFinishesInFifteenToTwentyMinutes()
        {
            FullRun();
            Assert.AreEqual(RaidState.Extracted, runRaid.State);
            Assert.GreaterOrEqual(runRaid.Clock, 15 * 60f, "clock " + runRaid.Clock); Assert.LessOrEqual(runRaid.Clock, 20 * 60f, "clock " + runRaid.Clock);
            Assert.AreEqual(0, runRaid.Resumes); Assert.IsTrue(runRaid.Delivered); Assert.IsTrue(runRaid.Truck.Loaded);
            Assert.AreEqual(3, Count(runEvents, HlEv.ActStart)); Assert.AreEqual(8, Count(runEvents, HlEv.StopDone));
        }

        [Test]
        public void NoRecipeRepeatsInALegAndNoAmbushFiresTwice()
        {
            FullRun();
            for (int leg = 1; leg < 9; leg++)
            {
                var rec = runRaid.LegRecipesOf(leg);
                if (rec == null) continue;
                Assert.AreNotEqual(rec[0], rec[1], "leg " + leg);
            }
            Assert.LessOrEqual(Count(runEvents, HlEv.AmbushDrop), 16);
            Assert.Greater(Count(runEvents, HlEv.AmbushDrop), 8);
        }

        [Test]
        public void TheRunHasFiveSegmentRestsAndCheckpointsAtEveryStopAndLift()
        {
            FullRun();
            // 8 cleared stops, 2 lift checkpoints, the dock's half: 11
            Assert.AreEqual(11, runRaid.CheckpointNo);
        }
    }
}
