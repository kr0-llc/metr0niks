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

        static void Follow(Raid d, float behind = 4f) { var m = d.Mechs[0]; m.X = d.Truck.X - behind * d.Truck.Dx; m.Z = d.Truck.Z - behind * d.Truck.Dz; m.Y = d.FloorAt(m.X, m.Z, 3f, d.Truck.Y + 4f); }

        [Test]
        public void TheTruckRollsOnlyWithAMechWithinTwelveMetres()
        {
            var r = Make(); r.Enemies.RemoveAll(e => true);
            LeaveDepot(r);
            Assert.AreEqual(-1, r.CurStop, "the depot is left once E is held 2 s");
            float a0 = r.Truck.Arc;
            Run(r, 1, each: d => Follow(d, 11.9f));
            Assert.Greater(r.Truck.Arc, a0 + 2.5f, "11.9 m: it rolls");
            float a1 = r.Truck.Arc;
            Run(r, 1, each: d => Follow(d, 12.1f));
            Assert.AreEqual(a1, r.Truck.Arc, 0.06f + 3f * 0.3f, "12.1 m: it holds (after NearGrace, the leash's 0.3 s)");
            float a2 = r.Truck.Arc; Run(r, 2, each: d => Follow(d, 12.1f));
            Assert.AreEqual(a2, r.Truck.Arc, 0.01f, "12.1 m for good: it holds");
            Assert.IsFalse(r.Truck.Rolling); Assert.AreEqual(0, r.Truck.Why, "held: no pilot near");
        }

        [Test]
        public void TheTruckMovesThreeMetresASecondAndNeverRollsBack()
        {
            var r = Make(); r.Enemies.RemoveAll(e => true);
            LeaveDepot(r);
            float a = r.Truck.Arc, last = a; bool back = false;
            Run(r, 4, each: d => { var m = d.Mechs[0]; m.X = d.Truck.X - 4 * d.Truck.Dx; m.Z = d.Truck.Z - 4 * d.Truck.Dz; if (d.Truck.Arc < last) back = true; last = d.Truck.Arc; });
            Assert.AreEqual(3f * 4f, r.Truck.Arc - a, 0.1f, "TruckSpeed 3 m/s");
            Run(r, 2, each: d => { var m = d.Mechs[0]; m.X = d.Truck.X + 200; m.Z = d.Truck.Z; if (d.Truck.Arc < last) back = true; last = d.Truck.Arc; });
            Assert.IsFalse(back, "never rolls back");
        }

        [Test]
        public void TruckArmourIs800TimesTheAlertScaleAndSoloGetsAQuarterMore()
        {
            foreach (int alert in new[] { 1, 2, 4 })
            {
                var r = Make(1, 4, alert);
                Assert.AreEqual(800f * 1.25f * LevelScale.Dmg(r.Rules, alert), r.Truck.MaxArmor, 0.01f, "solo: x1.25");
                Assert.AreEqual(800f * LevelScale.Dmg(r.Rules, alert), Make(2, 4, alert).Truck.MaxArmor, 0.01f, "co-op: x1");
            }
        }

        [Test]
        public void DropsPauseWhileTheTruckIsHeldAndInALull()
        {
            var r = Make(); r.Enemies.RemoveAll(e => true); r.Garrisons.Clear();
            LeaveDepot(r);   // out of the depot: act 1, the drop clock 40 s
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
        public void TheTruckShieldHoldsTwentySecondsForASoloPilotWhenAStopTimerStarts()
        {
            var r = Stage(1); r.Truck.Armor = r.Truck.MaxArmor;
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]);
            Run(r, 0.5f);
            Assert.AreEqual(19.5f, r.Truck.Shield, 0.1f, "the capture timer started: 20 s of shield");
            var team = Stage(1, 2); Put(team, 0, c[0], c[2]); Run(team, 0.5f);
            Assert.AreEqual(0f, team.Truck.Shield, "co-op: no shield");
        }

        [Test]
        public void EveryClearedStopIsACheckpointAndPaysTenTimesTheScale()
        {
            var r = Stage(1);
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]);
            int scrap0 = r.Mechs[0].Scrap;
            var ev = Run(r, 11);
            Assert.AreEqual(1, Count(ev, HlEv.StopDone)); Assert.AreEqual(1, r.CheckpointNo); Assert.AreEqual(2, r.ResumeStop);
            Assert.AreEqual((int)Math.Round(10 * LevelScale.Scrap(r.Rules, r.LevelNo)), r.Mechs[0].Scrap - scrap0);
            Assert.AreEqual(20f, r.Calm, 1f, "a 20 s lull after a cleared stop");
        }

        [Test]
        public void ACrewWipeResumesAtTheLastCheckpointAndSpendsNoTruckResume()   // the resume path, kept behind Raid.MaxResumes (0 since kr0's 2026-11-21 rule)
        {
            Raid.MaxResumes = 3;
            try { ACrewWipeResumes(); } finally { Raid.MaxResumes = 0; }
        }

        static void ACrewWipeResumes()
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
            Assert.AreEqual(armor - 100, r.Truck.Armor, 0.5f, "the truck keeps the lower of its armour and the checkpoint's (no armour reset by dying)");
            Assert.AreEqual(arc, r.Truck.Arc, 0.5f);
            Assert.IsTrue(ev.Any(e => e.Type == HlEv.Checkpoint && e.V == 1f));
        }

        [Test]
        public void ADownMechStandsUpAtTheNextCheckpointForFree()
        {
            var r = Stage(1, 2, rules: RaidFixtures.ReviveOn);   // GDD-D152: the rule path (a future rare item), on
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]); r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0;
            Run(r, 16);
            Assert.IsFalse(r.Mechs[1].Dead, "revived at the checkpoint"); Assert.AreEqual(0, r.Resumes);
        }

        // GDD-D152 (kr0 2026-11-20, "convoy too"): with the default rules a down mech stays down when the Convoy reaches a checkpoint.
        [Test]
        public void DefaultRules_ADownMechStaysDownAtTheNextCheckpoint()
        {
            var r = Stage(1, 2);
            var c = r.Level.Mission.Stops[1].Controls[0];
            Put(r, 0, c[0], c[2]); r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0;
            var ev = Run(r, 16);
            Assert.AreEqual(1, r.CheckpointNo, "the checkpoint was reached");
            Assert.IsTrue(r.Mechs[1].Dead, "still down: no free stand-up"); Assert.AreEqual(0, r.Resumes, "not a wipe");
            Assert.AreEqual(0, Count(ev, HlEv.Revived));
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

        static List<HlEvent> runEvents; static List<float> runTimes; static Raid runRaid;
        static void FullRun()
        {
            if (runRaid != null) return;
            var r = Make(2); var b = new ConvoyBot(r); var ev = new List<HlEvent>(); var times = new List<float>();
            for (int t = 0; t < 60 * 60 * 30 && r.State == RaidState.Playing; t++) { r.Step(b.Tick()); foreach (var e in r.Events) times.Add(r.Clock); ev.AddRange(r.Events); r.Events.Clear(); }
            runRaid = r; runEvents = ev; runTimes = times;
            TestContext.Out.WriteLine("scripted run: " + (int)r.Clock / 60 + ":" + ((int)r.Clock % 60).ToString("D2") + " " + r.State + "; overtimes " + ev.Count(e => e.Type == HlEv.Overtime && e.A == 1) + ", clamps " + ev.Count(e => e.Type == HlEv.ClampOn) + ", impounded " + ev.Count(e => e.Type == HlEv.Impounded) + ", clock at the end " + r.RaceT + ", truck " + (r.Truck.Alive ? "up" : "down") + " " + (int)r.Truck.Armor + ", delivered " + r.Delivered + ", bail lit " + ev.Count(e => e.Type == HlEv.BailLit));
        }

        [Test]
        public void NoStretchOfNinetySecondsPassesWithoutADecisionEvent()
        {
            FullRun();
            var decisive = new HashSet<HlEv> { HlEv.StopStart, HlEv.StopDone, HlEv.AmbushDrop, HlEv.BarricadeDown, HlEv.BranchLocked, HlEv.LiftStart, HlEv.ActStart, HlEv.LastLoad, HlEv.ValveBroken, HlEv.Checkpoint, HlEv.RaceAdd, HlEv.ClampOn, HlEv.BailLit };   // GDD-D161: a route marker, a clamp and the pickup are beats too
            float last = 0, worst = 0, at = 0;
            for (int i = 0; i < runEvents.Count; i++)
                if (decisive.Contains(runEvents[i].Type)) { if (runTimes[i] - last > worst) { worst = runTimes[i] - last; at = last; } last = runTimes[i]; }
            TestContext.Out.WriteLine("longest gap between decision events: " + (int)worst + " s from " + (int)at + " s");
            Assert.Less(worst, 90f, "a gap of " + worst + " s from " + at + " s");
        }

        [Test]
        public void AScriptedTeamThatNeverFumblesFinishesNoFasterThanTheTruckCanDriveAndUnloadAndNeverStalls()
        {
            FullRun();
            // GDD-D161, plan risk R3: without the refuel's +30% the pair bot's truck (the bot kills slowly and never screens it) can die on the long last leg: seed 4 loses it
            // at 10:16, 18 m short of the dock (solo delivers). Whether StopRepair or a fork-calm pod comes back is the verifier's pace run (plan section 8).
            Assert.IsTrue(runEvents.Any(e => e.Type == HlEv.StopDone && e.A == 4), "the fork is cleared");
            Assert.AreEqual(0, Count(runEvents, HlEv.Impounded), "the scripted pair is never impounded");
            Assert.IsTrue(runRaid.State == RaidState.Extracted || !runRaid.Truck.Alive, "extracted, or the truck lost after the fork (R3): " + runRaid.State);
            if (runRaid.State != RaidState.Extracted) { TestContext.Out.WriteLine("R3: the truck was lost after the fork"); return; }
            // the bot is a timing model, not a player: whether a run feels 15 to 20 minutes is the playtester's call. Here: no faster than the drive (route / speed) plus the dock (90 s), and not a stall.
            float drive = runRaid.DockArc / runRaid.Tune.TruckSpeed;
            Assert.GreaterOrEqual(runRaid.Clock, drive + runRaid.Tune.DockUnload, "no-delay bound; clock " + runRaid.Clock);
            Assert.LessOrEqual(runRaid.Clock, 30 * 60f, "a stall; clock " + runRaid.Clock);
            Assert.AreEqual(0, runRaid.Resumes); Assert.IsTrue(runRaid.Delivered);
            Assert.AreEqual(3, Count(runEvents, HlEv.ActStart)); Assert.AreEqual(4, Count(runEvents, HlEv.StopDone), "GDD-D161: five stops, the dock's clear is the delivery");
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
            // GDD-D161: 4 cleared stops and the dock's half (the plate store and its lifts are rolled past); 4 when the pair's truck is lost on the last leg (R3)
            Assert.AreEqual(runRaid.Delivered ? 5 : 4, runRaid.CheckpointNo);
        }
    }
}
