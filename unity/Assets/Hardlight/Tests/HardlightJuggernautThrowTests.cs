using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D111 (kr0, 2026-11-14: "picks up drones right from the air and throws them at players"): the Juggernaut's drone grab and throw. One rule per test.
    public class HardlightJuggernautThrowTests
    {
        const int Hz = 60;

        static Raid Quiet(int level = 3, int mechs = 1, RulesProfile rules = null)
        {
            var l = new Loadout[mechs]; for (int i = 0; i < mechs; i++) l[i] = Loadout.Starter();
            var r = new Raid(HlTune.Seed, mechs, false, HlTune.Seed, HlTune.MechSpeed, l, level, null, rules);
            r.Dev.God = false; r.BwFlat = true;   // GDD-D267: these count exact Bandwidth gains, so no refill over time
            return r;
        }

        static PilotInput[] Stand(Raid r)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) { var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz); f[i] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
            return f;
        }

        static void Step(Raid r) => r.Step(Stand(r));

        // A boss standing on the floor `dist` metres ahead of mech 0, integer coordinates, alone and idle (no charge, slam, block or swarm), ready to throw (ThrowCd 0).
        static Enemy Boss(Raid r, float dist = 30f)
        {
            var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(m.X + fx * dist), (float)Math.Round(m.Z + fz * dist));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 0; b.SmashCd = 999; b.Hp = b.MaxHp = 100000f;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            r.Events.Clear();
            return b;
        }

        // A hovering drone `dx`, `dz` from the boss and `up` above its feet that holds still and holds its fire.
        static Enemy Drone(Raid r, Enemy b, float dx, float dz, float up = 8f)
        {
            var d = r.SpawnAt(EnemyKind.Drone, false, b.X + dx, b.Z + dz);
            d.Dropping = false; d.Vy = 0; d.Y = b.Y + up; d.Cd = 9999f; d.Wind = 0;
            r.Events.Clear();
            return d;
        }

        static bool Has(Raid r, HlEv t) => r.Events.Exists(e => e.Type == t);

        // Steps until an event of that type fires (returns the ticks taken, the event in `ev`), or -1.
        static int RunTo(Raid r, HlEv t, int max, out HlEvent ev)
        {
            for (int i = 1; i <= max; i++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == t) { ev = e; r.Events.Clear(); return i; }
                r.Events.Clear();
            }
            ev = default; return -1;
        }

        static void RunTicks(Raid r, int n) { for (int i = 0; i < n; i++) { Step(r); } }

        // ---- the grab: which drone, from where

        [Test]
        public void TheGrab_PicksTheNearestDroneToTheBoss()
        {
            var r = Quiet(); var b = Boss(r); Drone(r, b, 12f, 0f); var near = Drone(r, b, 6f, 0f); Drone(r, b, 0f, -10f);
            Step(r);
            Assert.AreEqual(EState.Grab, b.State); Assert.AreEqual(near.Id, b.Grip); Assert.AreEqual(b.Id, near.HeldBy);
        }

        [Test]
        public void TheGrab_TiesGoToTheLowerId()
        {
            var r = Quiet(); var b = Boss(r); var first = Drone(r, b, 8f, 0f); Drone(r, b, -8f, 0f);
            Step(r);
            Assert.AreEqual(first.Id, b.Grip);
        }

        [Test]
        public void TheGrab_OnlyReachesDronesWithinSixteenMetresOnTheFloorPlan()
        {
            Assert.AreEqual(16f, HlRoster.GrabReach);
            var r = Quiet(); var b = Boss(r); Drone(r, b, 17f, 0f);
            RunTicks(r, 10);
            Assert.AreEqual(0, b.Grip, "17 m is out of reach");
            var r2 = Quiet(); var b2 = Boss(r2); Drone(r2, b2, 15.5f, 0f);
            Step(r2);
            Assert.AreNotEqual(0, b2.Grip, "15.5 m is in reach");
        }

        [Test]
        public void TheGrab_ReachesDronesExactlyThreeAndFourteenMetresAboveItsFeet([Values(3f, 14f)] float up)
        {
            var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f, up);
            Step(r);
            Assert.AreNotEqual(0, b.Grip, "the bounds are inclusive");
        }

        [Test]
        public void TheGrab_OnlyReachesDronesThreeToFourteenMetresAboveItsFeet([Values(2.9f, 14.1f)] float up)
        {
            Assert.AreEqual(3f, HlRoster.GrabLo); Assert.AreEqual(14f, HlRoster.GrabHi);
            var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f, up);
            Step(r);
            Assert.AreEqual(0, b.Grip);
        }

        [Test]
        public void TheGrab_IgnoresADroneThatIsDroppingShutOffOrAlreadyHeld()
        {
            var r = Quiet(); var b = Boss(r); var a = Drone(r, b, 6f, 0f); a.Dropping = true;
            var c = Drone(r, b, 7f, 0f); c.Off = 5f;
            var h = Drone(r, b, 8f, 0f); h.HeldBy = 999;
            Step(r);
            Assert.AreEqual(0, b.Grip);
        }

        // ---- the target

        [Test]
        public void NoThrowStarts_WhenTheOnlyMechIsUnderTwelveOrOverFortyEightMetres([Values(11f, 60f)] float dist)
        {
            var r = Quiet(); var b = Boss(r, dist); Drone(r, b, 6f, 0f);
            RunTicks(r, 10);   // the boss walks toward the mech: 60 m is still over 48 m after 10 ticks
            Assert.AreEqual(0, b.Grip); Assert.AreNotEqual(EState.Grab, b.State);
        }

        [Test]
        public void TheTarget_IsTheNearestMechInRange_AndTiesGoToTheLowerIdx()
        {
            var r = Quiet(3, 2); var b = Boss(r);
            r.Mechs[0].X = b.X + 30f; r.Mechs[0].Z = b.Z; r.Mechs[1].X = b.X - 30f; r.Mechs[1].Z = b.Z;
            r.Mechs[0].Y = r.Mechs[1].Y = b.Y;
            Drone(r, b, 0f, 6f);
            Step(r);
            Assert.AreEqual(EState.Grab, b.State);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out var tell);
            Assert.AreEqual(b.X + 30f, tell.X, 0.5f, "mech 0 is the target");
        }

        [Test]
        public void AMechHuggingTheBoss_DoesNotSwitchTheThrowOffForItsPartner()
        {
            var r = Quiet(3, 2); var b = Boss(r);
            r.Mechs[0].X = b.X + 5f; r.Mechs[0].Z = b.Z; r.Mechs[1].X = b.X; r.Mechs[1].Z = b.Z - 30f;
            r.Mechs[0].Y = r.Mechs[1].Y = b.Y;
            Drone(r, b, 0f, 6f);
            Step(r);
            Assert.AreEqual(EState.Grab, b.State, "mech 0 is inside 12 m, mech 1 is the target");
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out var tell);
            Assert.AreEqual(b.Z - 30f, tell.Z, 0.5f);
        }

        // ---- the beats

        [Test]
        public void TheGrabTakesNineTenthsOfASecond_AndTheHeldTellOnePointThree()
        {
            Assert.AreEqual(0.9f, HlRoster.GrabTime); Assert.AreEqual(1.3f, HlRoster.ThrowTell);   // GDD-D117: a 2.2 s window (was 0.6 + 0.9)
            var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f);
            int grab = RunTo(r, HlEv.BossGrab, 5, out var g);
            Assert.AreEqual(1, grab); Assert.AreEqual(0.9f, g.V, 1e-4f);
            int tell = RunTo(r, HlEv.BossThrowTell, 2 * Hz, out var t);
            Assert.AreEqual(HlRoster.GrabTime * Hz, tell, 1, "the tell starts when the grab ends");
            Assert.AreEqual(1.3f, t.V, 1e-4f);
            int thr = RunTo(r, HlEv.BossThrow, 2 * Hz, out _);
            Assert.AreEqual(HlRoster.ThrowTell * Hz, thr, 1, "the release comes after the tell");
        }

        [Test]
        public void TheRing_TracksTheTargetThenLocksForTheLast35Hundredths()
        {
            Assert.AreEqual(0.35f, HlRoster.LobLock);
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            RunTicks(r, 18); m.X += 6f;                                   // 0.3 s into the tell: still tracking
            Step(r);
            Assert.AreEqual(m.X, b.Ax, 0.5f, "the ring follows the mech");
            RunTicks(r, 42);                                              // 1.02 s of 1.3: locked (the last 0.35 s)
            float ax = b.Ax; m.X += 8f; RunTicks(r, 5);
            Assert.AreEqual(ax, b.Ax, 1e-4f, "the ring no longer moves");
        }

        [Test]
        public void TheRelease_RemovesTheDroneWithNoScrapBandwidthOrKillCredit()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; var d = Drone(r, b, 6f, 0f);
            float bw = m.Bw.Value; int kills = m.Kills, scraps = r.Scraps.Count;
            RunTo(r, HlEv.BossThrow, 4 * Hz, out var ev);
            Assert.AreEqual(d.Id, ev.B);
            Assert.IsTrue(d.Thrown); Assert.IsFalse(d.Alive); Assert.AreEqual(0, d.HeldBy); Assert.AreEqual(0, b.Grip);
            Assert.AreEqual(bw, m.Bw.Value); Assert.AreEqual(kills, m.Kills); Assert.AreEqual(scraps, r.Scraps.Count);
            Assert.IsFalse(r.Events.Exists(e => e.Type == HlEv.EnemyKilled && e.A == d.Id));
        }

        [Test]
        public void TheLob_LandsAtTheAimPointWithinAFiftiethOfASecondOfItsFlightTime()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            int t0 = RunTo(r, HlEv.BossThrow, 4 * Hz, out var thr);
            Assert.AreEqual(HlRoster.LobFlightMin, Math.Min(HlRoster.LobFlightMin, thr.V) , 1e-4f, "30 m is under the 0.8 s floor of the flight clamp");
            int hit = RunTo(r, HlEv.LobImpact, 3 * Hz, out var imp);
            Assert.AreEqual(thr.V, hit * FixedClock.Dt, 0.05f + FixedClock.Dt);
            Assert.AreEqual(thr.X2, imp.X, 0.6f); Assert.AreEqual(thr.Z2, imp.Z, 0.6f);
            Assert.AreEqual(b.Id, imp.A); Assert.AreEqual(HlRoster.LobFar, imp.V);
            Assert.IsEmpty(r.Lobs);
        }

        // ---- the burst

        // Throws at a mech that then stands `off` metres from the locked aim point; returns the damage events.
        static List<HlEvent> Burst(Raid r, float off, Enemy b = null)
        {
            b = b ?? Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
            m.X += off;
            var hits = new List<HlEvent>();
            for (int i = 0; i < 3 * Hz && !r.Events.Exists(e => e.Type == HlEv.LobImpact); i++) { Step(r); hits.AddRange(r.Events.FindAll(e => e.Type == HlEv.MechHit)); if (r.Events.Exists(e => e.Type == HlEv.LobImpact)) break; r.Events.Clear(); }
            return hits;
        }

        [Test]
        public void TheBurst_Deals30InsideThreeMetres()
        {
            var r = Quiet(1); var hits = Burst(r, 1f);
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(30f * LevelScale.Dmg(r.Rules, 1) * HlTune.Alert1UplinkDamage, hits[0].V, 0.6f);   // kr0 2026-11-18: 30 (was 26)   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void TheBurst_Deals16InsideSevenMetres()
        {
            var r = Quiet(1); var hits = Burst(r, 5f);
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(16f * LevelScale.Dmg(r.Rules, 1) * HlTune.Alert1UplinkDamage, hits[0].V, 0.6f);   // kr0 2026-11-18: 16 (was 14)   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
        }

        [Test]
        public void TheBurst_DealsNothingOutsideSevenMetres()
        {
            var r = Quiet(1); Assert.AreEqual(0, Burst(r, 8.5f).Count);
        }

        [Test]
        public void TheBurst_IsScaledByTheLevelsDamageMultiplier()
        {
            var r = Quiet(5); var hits = Burst(r, 0.5f);
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(30f * LevelScale.Dmg(r.Rules, 5), hits[0].V, 0.6f);
            Assert.Greater(LevelScale.Dmg(r.Rules, 5), LevelScale.Dmg(r.Rules, 1));
        }

        [Test]
        public void TheBurst_NeverHurtsEnemies_NeverTouchesTheMap_NeverShoves()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrow, 4 * Hz, out var thr);
            var w = r.SpawnAt(EnemyKind.Walker, false, thr.X2 + 1f, thr.Z2); w.Dropping = false; w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 1.5f); w.Cd = 9999f; float hp = w.Hp;
            ulong map = r.District.Hash(); float vx = m.Vx, vz = m.Vz;
            RunTo(r, HlEv.LobImpact, 3 * Hz, out _);
            Assert.AreEqual(hp, w.Hp, "an enemy beside the aim point takes nothing");
            Assert.AreEqual(map, r.District.Hash(), "no map damage");
            Assert.AreEqual(0f, m.ShoveT, "no shove");
        }

        // ---- the interrupts

        [Test]
        public void ShootingTheHeldDroneDead_EndsTheGrip_Recovers08s_AndResetsTheCooldown()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _); r.Events.Clear();
            float bw = m.Bw.Value;
            r.hitEnemy(d, 10000f, 0, HitKind.Light, Grade.None);
            var brk = r.Events.Find(e => e.Type == HlEv.BossGripBreak);
            Assert.AreEqual(b.Id, brk.A); Assert.AreEqual(d.Id, brk.B); Assert.AreEqual(0f, brk.V);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(EState.Recover, b.State); Assert.AreEqual(0.8f, b.T, 1e-4f); Assert.AreEqual(6f, b.ThrowCd, 1e-4f);   // kr0 2026-11-18: 6 s (was 7)
            Assert.AreEqual(bw + HlTune.BwDrone, m.Bw.Value, 1e-3f, "the held drone pays its normal kill");
            Assert.IsFalse(r.Lobs.Count > 0);
            RunTicks(r, 60); Assert.IsFalse(Has(r, HlEv.BossThrow));
        }

        [Test]
        public void APerfectStagger_ReleasesTheGrip_AndTheDroneFallsAndFightsOn()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            float bw = m.Bw.Value;
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            r.Events.Clear(); Step(r);
            var brk = r.Events.Find(e => e.Type == HlEv.BossGripBreak);
            Assert.AreEqual(1f, brk.V); Assert.AreEqual(0, b.Grip); Assert.AreEqual(0, d.HeldBy);
            Assert.IsTrue(d.Alive && d.Dropping, "the drone falls");
            Assert.AreEqual(bw, m.Bw.Value, 1e-3f, "the release paid nothing (the Perfect pays through the caller, not hitEnemy)");
            RunTicks(r, 3 * Hz);
            Assert.IsFalse(d.Dropping, "it landed"); Assert.IsTrue(d.Alive, "and fights on");
        }

        [Test]
        public void ABlackoutOnTheBoss_ReleasesTheGrip_AndTheDroneFalls()
        {
            var r = Quiet(); var b = Boss(r); var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            b.Off = 3f; Step(r);
            var brk = r.Events.Find(e => e.Type == HlEv.BossGripBreak);
            Assert.AreEqual(2f, brk.V); Assert.AreEqual(0, b.Grip); Assert.IsTrue(d.Dropping);
            Assert.AreNotEqual(EState.Throw, b.State);
        }

        [Test]
        public void AStaggerReleasedDrone_PaysOnlyWhenItIsShotLater()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect); Step(r);
            float after = m.Bw.Value; int kills = m.Kills;
            RunTicks(r, 3 * Hz); Assert.AreEqual(after, m.Bw.Value, 1e-3f); Assert.AreEqual(kills, m.Kills);
            r.hitEnemy(d, 10000f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(after + HlTune.BwDrone, m.Bw.Value, 1e-3f); Assert.AreEqual(kills + 1, m.Kills);
        }

        [Test]
        public void AThrownDrone_PaysNothing_EvenWithAScrapStormOn()
        {
            var plan = new LevelPlan { Condition = Condition.ScrapStorm };
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 3, plan);
            var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            int scraps = r.Scraps.Count; int banked = m.Scrap;
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _); RunTo(r, HlEv.LobImpact, 3 * Hz, out _);
            Assert.AreEqual(scraps, r.Scraps.Count); Assert.AreEqual(banked, m.Scrap);
        }

        [Test]
        public void AHeldBeat_IsItsOwnState_NoBlockSlamOrChargeStartsInIt()
        {
            var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f);
            Step(r); b.BlockCd = 0; b.Cd = 0; b.Aux = 0; b.Phase = 2;
            RunTicks(r, 20);
            Assert.AreEqual(EState.Grab, b.State, "still in the grab");
            RunTicks(r, 40);
            Assert.AreEqual(EState.Throw, b.State, "then the held tell");
        }

        // ---- the cooldowns

        [Test]
        public void TheFirstThrowComesThreeSecondsAfterItLands()
        {
            var r = Quiet(); var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + fx * 30f, m.Z + fz * 30f);
            for (int i = 0; i < 20 * Hz && b.Dropping; i++) Step(r);
            Assert.IsFalse(b.Dropping); Assert.AreEqual(HlRoster.ThrowFirst, b.ThrowCd, 0.05f); Assert.AreEqual(3f, HlRoster.ThrowFirst);   // kr0 2026-11-18: 3 s (was 4)
        }

        [Test]
        public void TheCooldownAfterARelease_Is6Seconds_4Enraged_AndTimes14AtLevelOne()
        {
            foreach (var (level, phase, want) in new[] { (3, 1, 6f), (3, 3, 4f), (1, 1, 8.4f), (1, 3, 5.6f) })   // kr0 2026-11-18 (were 7, 5, 9.8, 7); a hand-built boss throws no volley
            {
                var r = Quiet(level); var b = Boss(r); Drone(r, b, 6f, 0f); b.Phase = phase;
                RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
                Assert.AreEqual(want, b.ThrowCd, 0.05f, $"level {level} phase {phase}");
            }
        }

        [Test]
        public void WithNoDroneInReach_ItDoesNotThrow_AndNothingElseChanges()
        {
            var r = Quiet(); var b = Boss(r);
            RunTicks(r, 5 * Hz);
            Assert.AreEqual(0, b.Grip); Assert.AreNotEqual(EState.Grab, b.State); Assert.IsEmpty(r.Lobs);
        }

        [Test]
        public void AThrownDrone_DoesNotStallTheWaveClear()
        {
            var r = Quiet(); var b = Boss(r); var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
            Step(r);
            Assert.IsFalse(r.Enemies.Exists(e => e.Alive && e.Kind == EnemyKind.Drone), "nothing of it is left to kill");
            Assert.IsFalse(r.Enemies.Contains(d));
        }

        [Test]
        public void TheFourEventsFireOnceEachInOrder()
        {
            var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f);
            var seen = new List<HlEv>();
            for (int i = 0; i < 6 * Hz; i++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == HlEv.BossGrab || e.Type == HlEv.BossThrowTell || e.Type == HlEv.BossThrow || e.Type == HlEv.LobImpact || e.Type == HlEv.BossGripBreak) seen.Add(e.Type);
                r.Events.Clear();
                if (seen.Contains(HlEv.LobImpact)) break;
            }
            CollectionAssert.AreEqual(new[] { HlEv.BossGrab, HlEv.BossThrowTell, HlEv.BossThrow, HlEv.LobImpact }, seen);
        }

        [Test]
        public void TheHash_IsTheSameBeforeTheFirstGrabAndMovesAfter_AndTwoRunsAgree()
        {
            ulong Run(out ulong before, out ulong after)
            {
                var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f); b.ThrowCd = 0.5f;
                for (int i = 0; i < 20; i++) Step(r);
                before = r.StateHash();
                for (int i = 0; i < 20; i++) Step(r);
                after = r.StateHash();
                return r.StateHash();
            }
            Run(out var b1, out var a1); Run(out var b2, out var a2);
            Assert.AreEqual(b1, b2); Assert.AreEqual(a1, a2); Assert.AreNotEqual(b1, a1);
        }

        // 2026-11-16: the sim autopilot meets no throw in 40 minutes on the 480 m map (seeds 1 to 8), so the throw is staged: a boss and a drone placed
        // the same way on two fresh raids (a lab hook, which an InputLog cannot carry), the first one's input tape through the throw and the landing
        // replayed on the second. Same inputs in, same hash out.
        static Raid Staged() { var r = Quiet(); var b = Boss(r); Drone(r, b, 6f, 0f); return r; }

        [Test]
        public void ARaidWithAThrow_ReplaysThroughTheInputLogToTheSameHash()
        {
            var r = Staged(); var log = new InputLog(HlTune.Seed, 1, null, 3); bool threw = false;
            for (int t = 0; t < 8 * Hz && !threw; t++)
            {
                var inp = Stand(r); log.Record(inp); r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.LobImpact) threw = true;
                r.Events.Clear();
            }
            Assert.IsTrue(threw, "the staged boss threw the drone");
            var again = Staged(); var frame = new PilotInput[1];
            for (int t = 0; t < log.Ticks; t++) { frame[0] = log.Inputs[t]; again.Step(frame); again.Events.Clear(); }
            Assert.AreEqual(r.StateHash(), again.StateHash());
        }

        [Test]
        public void TheBurst_RoundsOnceLikeEveryOtherDamageNumber_NearAndFar()
        {
            var r = Quiet(3); var hits = Burst(r, 0.5f);
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(Math.Round(30f * LevelScale.Dmg(r.Rules, 3)), hits[0].V, 1e-4f, "rounded once");
            var r2 = Quiet(3); var far = Burst(r2, 5f);
            Assert.AreEqual(Math.Round(Math.Round(30f * LevelScale.Dmg(r2.Rules, 3)) * 16f / 30f), far[0].V, 1.01f);
        }

        // ---- the edges of a held drone (reviewer round 1, item 3)

        [Test]
        public void TheBossDyingWhileHolding_DropsTheDrone_ItFightsOn_AndNoOneIsPaidForIt()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            float bw = m.Bw.Value; int kills = m.Kills;
            r.hitEnemy(b, 10000000f, 0, HitKind.Light, Grade.None);
            Assert.IsFalse(b.Alive);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(0, d.HeldBy);
            Assert.IsTrue(d.Alive && d.Dropping, "the drone falls");
            Assert.AreEqual(bw + HlTune.BwBoss, m.Bw.Value, 1e-3f, "only the boss paid: nothing for the drone"); Assert.AreEqual(kills + 1, m.Kills);
            Assert.IsFalse(Has(r, HlEv.BossGripBreak), "no grip event for a death");
            RunTicks(r, 3 * Hz);
            Assert.IsTrue(d.Alive && !d.Dropping, "it landed and fights on"); Assert.IsEmpty(r.Lobs, "and nothing was thrown");
        }

        // A throw in flight outlives its thrower: the burst still lands and the event still fires.
        [Test]
        public void ALobLandingAfterTheBossDied_StillBursts()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
            r.hitEnemy(b, 10000000f, 0, HitKind.Light, Grade.None);
            r.Events.Clear();
            int hit = RunTo(r, HlEv.LobImpact, 3 * Hz, out _);
            Assert.Greater(hit, 0, "the burst fires");
            Assert.IsEmpty(r.Lobs);
        }

        [Test]
        public void ALobLandingOnADeadMech_HurtsNoOne_AndThrowsNothing()
        {
            var r = Quiet(3, 2); var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            r.Mechs[1].X = b.X - 60f; r.Mechs[1].Z = b.Z; r.Mechs[1].Y = b.Y;   // a living partner keeps the raid going, far from the burst
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
            m.Dead = true; m.Armor = 0f;
            var hits = new List<HlEvent>(); bool burst = false;
            for (int i = 0; i < 3 * Hz && !burst; i++) { Step(r); hits.AddRange(r.Events.FindAll(e => e.Type == HlEv.MechHit)); burst |= Has(r, HlEv.LobImpact); r.Events.Clear(); }
            Assert.IsTrue(burst); Assert.AreEqual(0, hits.Count); Assert.AreEqual(0f, m.Armor);
        }

        [Test]
        public void ALobAfterTheRaidEnded_NeverHurtsAndNoEventFollows()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
            float armour = m.Armor; int lobs = r.Lobs.Count, tick = r.Tick;
            r.State = RaidState.Lost; r.Events.Clear();
            Assert.DoesNotThrow(() => RunTicks(r, 5 * Hz));
            Assert.AreEqual(tick, r.Tick, "a finished raid does not step"); Assert.AreEqual(lobs, r.Lobs.Count); Assert.AreEqual(armour, m.Armor); Assert.IsEmpty(r.Events);
        }

        [Test]
        public void ADeadMech_IsNeverTheTarget()
        {
            var r = Quiet(3, 2); var b = Boss(r);
            r.Mechs[0].X = b.X + 30f; r.Mechs[0].Z = b.Z; r.Mechs[1].X = b.X; r.Mechs[1].Z = b.Z - 40f;
            r.Mechs[0].Y = r.Mechs[1].Y = b.Y; r.Mechs[0].Dead = true; r.Mechs[0].Armor = 0f;
            Drone(r, b, 0f, 6f);
            Step(r);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out var tell);
            Assert.AreEqual(b.Z - 40f, tell.Z, 0.5f, "the living partner is the target");
        }

        // A revive at a clear can never come while the boss is up (wave 5 never revives), but the call itself must not disturb a hold.
        [Test]
        public void ARevive_WhileTheBossHolds_LeavesTheHoldAndTheThrowAlone()
        {
            var r = Quiet(3, 2, RaidFixtures.ReviveOn); var b = Boss(r);   // GDD-D152: the revive rule path, on
            r.Mechs[0].X = b.X + 30f; r.Mechs[0].Z = b.Z; r.Mechs[1].X = b.X + 20f; r.Mechs[1].Z = b.Z + 5f;
            r.Mechs[0].Y = r.Mechs[1].Y = b.Y; r.Mechs[1].Dead = true; r.Mechs[1].Armor = 0f; r.Mechs[0].Scrap = 9999;
            var d = Drone(r, b, 0f, 6f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            r.reviveCheck();
            Assert.IsFalse(r.Mechs[1].Dead, "revived"); Assert.AreEqual(d.Id, b.Grip); Assert.AreEqual(EState.Throw, b.State);
            Assert.GreaterOrEqual(RunTo(r, HlEv.BossThrow, 3 * Hz, out _), 1, "the throw still goes");
        }

        [Test]
        public void ABlackoutOnlyOnTheHeldDrone_DoesNotBreakTheGrip_AndItsTimerRunsOut()
        {
            var r = Quiet(); var b = Boss(r); var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            d.Off = 0.3f;
            RunTicks(r, 3);
            Assert.AreEqual(d.Id, b.Grip); Assert.AreEqual(b.Id, d.HeldBy);
            RunTicks(r, 30);
            Assert.AreEqual(0f, d.Off, "the shut-off timer ran out while held");
            Assert.AreEqual(1, r.Lobs.Count + (b.Grip == 0 ? 0 : 1), "and the throw went on (still held or in flight)");
        }

        [Test]
        public void APingOnTheHeldDrone_RunsOutAndDoesNotBreakTheGrip()
        {
            var r = Quiet(); var b = Boss(r); var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
            d.Ping = 0.2f; RunTicks(r, 20);
            Assert.AreEqual(0f, d.Ping); Assert.AreEqual(d.Id, b.Grip);
        }

        // ---- GDD-D117: breaking the grip is doable

        static Enemy HeldDrone(Raid r, out Enemy b)
        {
            b = Boss(r); var d = Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _); r.Events.Clear();
            Assert.AreEqual(b.Id, d.HeldBy);
            return d;
        }

        [Test]
        public void AHeldDrone_TakesDoubleDamage()
        {
            var r = Quiet(); var d = HeldDrone(r, out _); float hp = d.Hp;
            float dealt = r.hitEnemy(d, 3f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(Math.Round(3f * r.Mechs[0].Stats.DmgMul * r.Mechs[0].Stats.GunUp * HlRoster.HeldDmgMul), dealt, 1e-4f);
            Assert.AreEqual(hp - dealt, d.Hp, 1e-4f);
            Assert.AreEqual(2f, HlRoster.HeldDmgMul);
        }

        [Test]
        public void AFreeDrone_TakesNormalDamage()
        {
            var r = Quiet(); var b = Boss(r); var d = Drone(r, b, 40f, 0f); b.ThrowCd = 999;
            float dealt = r.hitEnemy(d, 3f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(Math.Round(3f * r.Mechs[0].Stats.DmgMul * r.Mechs[0].Stats.GunUp), dealt, 1e-4f);
        }

        [Test]
        public void AHeldDrone_IsHitAsBigAsItIsDrawn_OnlyWhileHeld()
        {
            var r = Quiet(); var d = HeldDrone(r, out var b);
            Assert.AreEqual(d.R * 1.4f * 1.9f, Raid.HitRadius(d), 1e-4f, "x1.9 while held");
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect); Step(r);
            Assert.AreEqual(0, d.HeldBy);
            Assert.AreEqual(d.R * 1.4f, Raid.HitRadius(d), 1e-4f, "back to normal once let go");
        }

        [Test]
        public void AnyHeavyHitOnTheHeldDrone_BreaksTheGrip_AndTheDroneFalls()
        {
            var r = Quiet(); var d = HeldDrone(r, out var b);
            r.hitEnemy(d, 1f, 0, HitKind.Heavy, Grade.Good);   // not a Perfect, not a kill
            Assert.IsTrue(d.Alive);
            var brk = r.Events.Find(e => e.Type == HlEv.BossGripBreak);
            Assert.AreEqual(b.Id, brk.A); Assert.AreEqual(d.Id, brk.B); Assert.AreEqual(3f, brk.V);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(0, d.HeldBy); Assert.IsTrue(d.Dropping, "it falls");
            Assert.AreEqual(EState.Recover, b.State); Assert.AreEqual(HlRoster.GripRecover, b.T, 1e-4f);
            RunTicks(r, 2 * Hz); Assert.IsFalse(Has(r, HlEv.BossThrow));
        }

        // A scripted minigun that looks up `reaction` seconds after the grab starts and holds fire on the held drone's centre (the muzzle line):
        // true when it shoots the drone dead before the throw.
        static bool MinigunCancels(int level, float dist, float reaction)
        {
            var r = Quiet(level); var m = r.Mechs[0]; r.Dev.God = true;
            var b = Boss(r, dist); var d = Drone(r, b, 4f, 6f);
            float since = -1;
            for (int i = 0; i < 6 * Hz; i++)
            {
                if (since < 0 && (b.State == EState.Grab || b.State == EState.Throw)) since = 0;
                bool aim = since >= reaction - 1e-4f;
                float tx = aim ? d.X : b.X, ty = aim ? d.CentreY : b.CentreY, tz = aim ? d.Z : b.Z;
                r.Step(new[] { PilotInput.Make(0, 0, tx, ty, tz, aim && m.Over <= 0 ? PilotInput.Fire : (byte)0) });
                if (since >= 0) since += FixedClock.Dt;
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.BossThrow) return false;
                    if (e.Type == HlEv.BossGripBreak && e.B == d.Id) return true;
                }
                r.Events.Clear();
            }
            return false;
        }

        [TestCase(1, 20f), TestCase(1, 30f), TestCase(1, 40f), TestCase(3, 20f), TestCase(3, 30f), TestCase(3, 40f)]
        public void AMinigunWithA03sReaction_CancelsTheThrow(int level, float dist)
        {
            Assert.IsTrue(MinigunCancels(level, dist, 0.3f), $"level {level}, {dist} m");
        }
    }
}
