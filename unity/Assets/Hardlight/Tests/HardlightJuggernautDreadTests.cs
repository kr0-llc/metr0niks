using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // kr0 2026-11-18: "the juggernaut is way too easy. he should be much more terrifying." The dread kit (HlRoster): the enrage at half health, the quake
    // ring, the leap slam, the enraged charge-to-smash chain and throw volley, and the wave-3 Juggernaut's burning span. One rule per test. Scripted PilotInput only.
    public class HardlightJuggernautDreadTests
    {
        const int Hz = 60;
        const float Dt = 1f / 60f;

        static Raid Quiet(int level = 3)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, level);
            r.Dev.God = false; r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            return r;
        }

        static PilotInput[] Stand(Raid r) => BossStage.Frame(r);
        static void Step(Raid r) => r.Step(Stand(r));

        // The mech 8 m east of the uplink terminal (open floor), and a boss `dist` metres north of it with the dread kit on and every attack parked
        // (the test unparks the one it is about). phase 2 and 3 set the health share to match, so no phase change fires.
        static Enemy Boss(Raid r, float dist, out Mech m, int phase = 1)
        {
            m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 8f, r.ExtractZ);
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(m.X), (float)Math.Round(m.Z + dist));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = phase; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.SmashCd = 999; b.Hp = b.MaxHp = 100000f;
            if (phase == 2) b.Hp = b.MaxHp * 0.6f;
            if (phase >= 3) b.Hp = b.MaxHp * 0.4f;
            b.Dread = true; b.QuakeCd = 999; b.LeapCd = 999; b.HurlCd = 999; b.CallCd = 999;   // GDD-D147: the hurl and the call parked too
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            Step(r); r.Events.Clear();   // the mech settles on the floor
            return b;
        }

        static int RunTo(Raid r, Func<HlEvent, bool> want, int max, out HlEvent ev, List<HlEvent> seen = null)
        {
            for (int i = 1; i <= max; i++)
            {
                Step(r);
                seen?.AddRange(r.Events);
                foreach (var e in r.Events) if (want(e)) { ev = e; r.Events.Clear(); return i; }
                r.Events.Clear();
            }
            ev = default; return -1;
        }

        // ---- every new hit is telegraphed

        [Test]
        public void EveryNewTell_IsAtLeast0_8s()
        {
            Assert.GreaterOrEqual(HlRoster.QuakeRingTell, 0.8f, "the quake ring");
            Assert.GreaterOrEqual(HlRoster.LeapTell, 0.8f, "the leap's crouch");
            Assert.GreaterOrEqual(HlRoster.WreckArm, 0.8f, "a wreck catching fire");
            Assert.GreaterOrEqual(HlRoster.SmashTell, 0.8f, "the enraged chain's smash keeps the smash's tell");
        }

        // ---- the dread kit is live from the landing

        [Test]
        public void TheLanding_TurnsTheKitOn_WithItsFirstTimers()
        {
            var r = Quiet(); var m = r.Mechs[0];
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + 40f, m.Z);
            Assert.IsFalse(b.Dread, "not before it lands");
            for (int i = 0; i < 600 && b.Dropping; i++) Step(r);
            Assert.IsFalse(b.Dropping);
            Assert.IsTrue(b.Dread);
            Assert.AreEqual(HlRoster.QuakeRingFirst, b.QuakeCd, 2 * Dt); Assert.AreEqual(HlRoster.LeapFirst, b.LeapCd, 2 * Dt);
        }

        // ---- the enrage

        [Test]
        public void TheEnrage_StartsAtHalfHealth()
        {
            Assert.AreEqual(0.5f, HlRoster.BossPhase3);
            var r = Quiet(); var b = Boss(r, 30f, out _, 2);
            b.Hp = b.MaxHp * 0.51f; Step(r); Assert.AreEqual(2, b.Phase);
            b.Hp = b.MaxHp * 0.49f; Step(r); Assert.AreEqual(3, b.Phase);
        }

        [Test]
        public void Enraged_AChargeThatEndsWithAMechInRange_ChainsIntoTheSmash()
        {
            var r = Quiet(); var b = Boss(r, 15f, out _, 3);
            b.State = EState.Charge; b.T = Dt; b.Cx = 0f; b.Cz = -1f; b.HitDone = false; b.Retry = 0;
            var seen = new List<HlEvent>();
            Step(r); seen.AddRange(r.Events); r.Events.Clear();
            Assert.AreEqual(EState.Smash, b.State, "straight into the smash's tell");
            Assert.IsTrue(seen.Exists(e => e.Type == HlEv.SmashTell && e.B >= 0), "with its ring");
            Assert.AreEqual(HlRoster.SmashTell, b.T, Dt);
        }

        [Test]
        public void NotEnraged_AChargeEndsInItsRecover()
        {
            var r = Quiet(); var b = Boss(r, 15f, out _, 1);
            b.State = EState.Charge; b.T = Dt; b.Cx = 0f; b.Cz = -1f; b.HitDone = false; b.Retry = 0;
            Step(r);
            Assert.AreEqual(EState.Recover, b.State);
        }

        [Test]
        public void Enraged_AThrowIsAVolleyOfTwo()
        {
            var r = Quiet(); var b = Boss(r, 30f, out _, 3);
            var d1 = r.SpawnAt(EnemyKind.Drone, false, b.X + 6f, b.Z); d1.Dropping = false; d1.Vy = 0; d1.Y = b.Y + 8f; d1.Cd = 9999f;
            b.ThrowCd = 0; r.Events.Clear();
            Assert.Greater(RunTo(r, e => e.Type == HlEv.BossThrow, 4 * Hz, out _), 0, "the first throw");
            Assert.AreEqual(1, b.Volley); Assert.AreEqual(HlRoster.ThrowVolleyGap, b.ThrowCd, 2 * Dt, "the next grab right after");
            var d2 = r.SpawnAt(EnemyKind.Drone, false, b.X - 6f, b.Z); d2.Dropping = false; d2.Vy = 0; d2.Y = b.Y + 8f; d2.Cd = 9999f;
            Assert.Greater(RunTo(r, e => e.Type == HlEv.BossThrow, 4 * Hz, out _), 0, "the second throw");
            Assert.AreEqual(0, b.Volley); Assert.AreEqual(HlRoster.ThrowEveryEnraged, b.ThrowCd, 2 * Dt, "then the full enraged cooldown");
        }

        // ---- the quake ring

        [Test]
        public void TheQuakeRing_NeverInPhase1()
        {
            var r = Quiet(); var b = Boss(r, 20f, out _, 1); b.QuakeCd = 0;
            Assert.AreEqual(-1, RunTo(r, e => e.Type == HlEv.BossTell && e.B == 4, Hz, out _));
        }

        [Test]
        public void TheQuakeRing_TellsWithItsWholeReach_ThenTheWaveRunsOut()
        {
            var r = Quiet(); var b = Boss(r, 20f, out _, 2); b.QuakeCd = 0;
            Assert.AreEqual(1, RunTo(r, e => e.Type == HlEv.BossTell && e.B == 4, 3, out var tell));
            Assert.AreEqual(HlRoster.QuakeRingTell, tell.V, 1e-4f); Assert.AreEqual(HlRoster.QuakeRingR, tell.X2, 1e-4f);
            Assert.AreEqual(EState.Roar, b.State); Assert.IsTrue(b.Quaking);
            int n = RunTo(r, e => e.Type == HlEv.Shockwave && e.B == 1, 3 * Hz, out var wave);
            Assert.AreEqual(HlRoster.QuakeRingTell * Hz, n, 2);
            Assert.AreEqual(HlRoster.QuakeRingR, wave.V, 1e-4f); Assert.AreEqual(HlRoster.QuakeRingSpeed, wave.X2, 1e-4f);
            Assert.AreEqual(HlRoster.QuakeRingEvery, b.QuakeCd, 2 * HlRoster.QuakeRingTell, "the next one");
        }

        [Test]
        public void TheQuakeRing_HitsAGroundedMech20mOut_Once()
        {
            var r = Quiet(); var b = Boss(r, 20f, out var m, 2); b.QuakeCd = 0;
            RunTo(r, e => e.Type == HlEv.Shockwave && e.B == 1, 3 * Hz, out _);
            var hits = new List<HlEvent>();
            for (int i = 0; i < 2 * Hz; i++) { Step(r); hits.AddRange(r.Events.FindAll(e => e.Type == HlEv.MechHit && e.A == m.Idx)); r.Events.Clear(); }
            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual(Math.Round(HlRoster.QuakeRingDmg * b.DmgMul), hits[0].V, 1e-4f);
        }

        // A ring injected 10 m from the mech: a dash clears the quake ring (Dash), never the smash's wave.
        [TestCase(true, 1f, 0)]
        [TestCase(true, 0f, 1)]
        [TestCase(false, 1f, 1)]
        public void ADash_ClearsTheQuakeRing_NotTheSmashWave(bool dashOk, float dashT, int want)
        {
            var r = Quiet(); var m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 8f, r.ExtractZ); Step(r); r.Events.Clear();
            r.Quakes.Add(new Quake { X = m.X + 10f, Y = m.Y, Z = m.Z, R = 0, Dmg = 20f, From = 999, Max = HlRoster.QuakeRingR, Speed = HlRoster.QuakeRingSpeed, Dash = dashOk });
            int hits = 0;
            for (int i = 0; i < 40; i++)
            {
                if (dashT > 0) { m.DashT = dashT; m.Vx = 0; m.Vz = 0; }
                Step(r); hits += r.Events.FindAll(e => e.Type == HlEv.MechHit && e.A == m.Idx).Count; r.Events.Clear();
            }
            Assert.AreEqual(want, hits);
        }

        // ---- the leap slam

        [Test]
        public void TheLeap_CrouchesAtLeast0_8s_WithItsLandingRing()
        {
            var r = Quiet(); var b = Boss(r, 25f, out var m); b.LeapCd = 0;
            Assert.AreEqual(1, RunTo(r, e => e.Type == HlEv.BossTell && e.B == 5, 3, out var tell));
            Assert.AreEqual(HlRoster.LeapTell, tell.V, 1e-4f);
            Assert.AreEqual(EState.Jump, b.State);
            Assert.Less(Math.Abs(tell.X2 - m.X) + Math.Abs(tell.Z2 - m.Z), 25f * 0.5f, "at the mech (or stepped back toward the boss)");
        }

        [Test]
        public void TheLeap_LandsOnTheRingItShowed_SoMovingOutDodgesTheBlow()
        {
            var r = Quiet(); var b = Boss(r, 25f, out var m); b.LeapCd = 0;
            RunTo(r, e => e.Type == HlEv.BossTell && e.B == 5, 3, out var tell);
            r.DevTeleport(m, m.X + 15f, m.Z);   // out of the ring before the flight
            var seen = new List<HlEvent>();
            int n = RunTo(r, e => e.Type == HlEv.BossLeapLand, 4 * Hz, out var land, seen);
            Assert.AreEqual((HlRoster.LeapTell + HlRoster.LeapAir) * Hz, n, 2, "the crouch, then the flight");
            Assert.AreEqual(tell.X2, land.X, 1e-3f); Assert.AreEqual(tell.Z2, land.Z, 1e-3f);
            Assert.AreEqual(0, land.B, "nobody under it");
            Assert.IsTrue(seen.Exists(e => e.Type == HlEv.BossLeap), "it took off");
        }

        [Test]
        public void TheLeap_LandingOnAMech_HitsIt_ThenTheCoreOpens()
        {
            var r = Quiet(); var b = Boss(r, 25f, out var m); b.LeapCd = 0;
            var hits = new List<HlEvent>(); bool landed = false;
            for (int i = 0; i < 4 * Hz && !landed; i++)
            {
                Step(r);
                foreach (var e in r.Events) { if (e.Type == HlEv.BossLeapLand) landed = true; }
                if (landed) hits.AddRange(r.Events.FindAll(e => e.Type == HlEv.MechHit && e.A == m.Idx));
                r.Events.Clear();
            }
            Assert.IsTrue(landed);
            Assert.AreEqual(1, hits.Count, "the blow, once (the wave passes it by)");
            Assert.AreEqual(HlRoster.LeapDmg * b.DmgMul, hits[0].V, 1e-3f);
            Assert.AreEqual(HlRoster.LeapCore, b.Weak, 2 * Dt); Assert.AreEqual(EState.Recover, b.State);
            Assert.AreEqual(HlRoster.LeapEvery, b.LeapCd, 2 * Dt);
        }

        [Test]
        public void TheLeap_NotAtAMechCloserThan16m()
        {
            var r = Quiet(); var b = Boss(r, 10f, out _); b.LeapCd = 0;
            Assert.AreEqual(-1, RunTo(r, e => e.Type == HlEv.BossTell && e.B == 5, Hz / 2, out _));
        }

        [Test]
        public void APerfectInTheCrouch_CancelsTheLeap()
        {
            var r = Quiet(); var b = Boss(r, 25f, out _); b.LeapCd = 0;
            RunTo(r, e => e.Type == HlEv.BossTell && e.B == 5, 3, out _);
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreNotEqual(EState.Jump, b.State);
            Assert.AreEqual(-1, RunTo(r, e => e.Type == HlEv.BossLeap || e.Type == HlEv.BossLeapLand, 2 * Hz, out _));
        }

        [Test]
        public void InTheAir_TheLeapIsCommitted()
        {
            var r = Quiet(); var b = Boss(r, 25f, out _); b.LeapCd = 0;
            RunTo(r, e => e.Type == HlEv.BossLeap, 3 * Hz, out _);
            Step(r); r.Events.Clear();
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.Greater(RunTo(r, e => e.Type == HlEv.BossLeapLand, (int)(HlRoster.LeapAir * Hz) + 2, out _), 0, "it lands all the same");
        }

        // ---- the burning wrecks

        static Raid WithWreck(out Mech m, float off)
        {
            var r = Quiet(1); m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 8f, r.ExtractZ); Step(r); r.Events.Clear();
            r.Wrecks.Add(new Wreck { X = m.X + off, Y = m.Y, Z = m.Z, R = HlRoster.WreckR, T = HlRoster.WreckTime, Arm = HlRoster.WreckArm, Pulse = 0, Dmg = HlRoster.WreckDmg, From = 999 });
            return r;
        }

        [Test]
        public void AWreck_HurtsNothingInItsTell_ThenBurnsEveryHalfSecond()
        {
            var r = WithWreck(out var m, 1f);
            var hits = new List<int>();
            for (int i = 1; i <= (int)((HlRoster.WreckArm + 2f) * Hz); i++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.A == m.Idx) { hits.Add(i); Assert.AreEqual(Math.Round(HlRoster.WreckDmg), e.V, 1e-4f); Assert.AreEqual(2, e.B); }
                r.Events.Clear();
            }
            Assert.IsNotEmpty(hits);
            Assert.GreaterOrEqual(hits[0], (int)(HlRoster.WreckArm * Hz) - 1, "nothing in the tell");
            Assert.AreEqual(4, hits.Count, 1, "every WreckEvery over 2 s");
            for (int k = 1; k < hits.Count; k++) Assert.AreEqual(HlRoster.WreckEvery * Hz, hits[k] - hits[k - 1], 1);
        }

        [Test]
        public void AWreck_SparesAMechOutsideIt_AndBurnsOut()
        {
            var r = WithWreck(out var m, HlRoster.WreckR + 2f);
            int hits = 0;
            for (int i = 0; i < (int)((HlRoster.WreckTime + 0.5f) * Hz); i++) { Step(r); hits += r.Events.FindAll(e => e.Type == HlEv.MechHit && e.A == m.Idx).Count; r.Events.Clear(); }
            Assert.AreEqual(0, hits);
            Assert.AreEqual(0, r.Wrecks.Count, "burnt out after WreckTime");
        }

        // The wave-3 Juggernaut (GDD-D134 with the switch): the span it rides down burns, and it leaps as its 3 s guard ends.
        static Raid DeckLanded(out Enemy b, List<HlEvent> landTick)
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null, RulesProfile.WardenUplink);
            r.Dev.God = true;
            r.DevJumpWave(3); r.Events.Clear();
            for (int i = 0; i < 2 * Hz && BossStage.Boss(r) == null; i++) Step(r);
            b = BossStage.Boss(r); Assert.IsNotNull(b, "wave 3's first drop is the boss");
            r.Queue.Clear();
            for (int i = 0; i < 10 * Hz && b.Dropping; i++) Step(r);
            r.Events.Clear();
            for (int i = 0; i < 20 * Hz; i++)
            {
                Step(r);
                if (r.Events.Exists(e => e.Type == HlEv.DeckLand)) { landTick.AddRange(r.Events); r.Events.Clear(); return r; }
                r.Events.Clear();
            }
            Assert.Fail("it never rode the span down");
            return r;
        }

        [Test]
        public void TheDeckJuggernautsFallenSpan_Burns()
        {
            var ev = new List<HlEvent>(); var r = DeckLanded(out var b, ev);
            Assert.AreEqual(HlRoster.WreckCount, r.Wrecks.Count);
            var fires = ev.FindAll(e => e.Type == HlEv.Wreck);
            Assert.AreEqual(HlRoster.WreckCount, fires.Count);
            foreach (var f in fires) { Assert.AreEqual(HlRoster.WreckR, f.V, 1e-4f); Assert.AreEqual(HlRoster.WreckTime, f.X2, 1e-4f); Assert.AreEqual(HlRoster.WreckArm, f.Y2, 1e-4f); }
            foreach (var w in r.Wrecks) Assert.AreEqual(b.DmgMul * HlRoster.WreckDmg, w.Dmg, 1e-4f);
        }

        [Test]
        public void TheDeckJuggernaut_LeapsNoSoonerThanItsGuardEnds()
        {
            var ev = new List<HlEvent>(); var r = DeckLanded(out var b, ev);
            Assert.AreEqual(HlRoster.DeckLeapFirst, b.LeapCd, 1e-4f, "the leap's clock starts at the landing");
            Assert.AreEqual(HlRoster.DeckStreetSmashFirst, HlRoster.DeckLeapFirst, "the same 3 s as the guard");
            for (int i = 0; i < (int)(HlRoster.DeckLeapFirst * Hz) - 2; i++)
            {
                Step(r);
                Assert.IsFalse(r.Events.Exists(e => e.Type == HlEv.BossTell && e.B == 5 && e.A == b.Id), "no leap in the guard, tick " + i);
                r.Events.Clear();
            }
        }
    }
}
