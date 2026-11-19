using System;
using System.Collections.Generic;
using System.Reflection;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D119 (Proposed): the Juggernaut's ground fist smash. One rule per test. Scripted PilotInput only.
    public class HardlightJuggernautSmashTests
    {
        const int Hz = BossStage.Hz;

        static Raid Quiet(int level = 3)
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, level);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();
            return r;
        }

        static PilotInput[] Stand(Raid r) => BossStage.Frame(r);
        static void Step(Raid r) => r.Step(Stand(r));

        // The mech 8 m east of the uplink terminal (open floor, no capped pillar within slam reach: findings section 1), and an idle boss `dist` metres north of it,
        // ready to smash (SmashCd 0) and nothing else (no charge, block, slam, throw or swarm).
        static Enemy Boss(Raid r, float dist, out Mech m, int phase = 1)
        {
            m = r.Mechs[0]; r.DevTeleport(m, r.ExtractX + 8f, r.ExtractZ);
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(m.X), (float)Math.Round(m.Z + dist));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = phase; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.SmashCd = 0; b.Hp = b.MaxHp = 100000f;
            if (phase >= 2) b.Hp = b.MaxHp * 0.6f;
            b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);
            r.Events.Clear();
            return b;
        }

        static int RunTo(Raid r, HlEv t, int max, out HlEvent ev, Action each = null)
        {
            for (int i = 1; i <= max; i++)
            {
                Step(r); each?.Invoke();
                foreach (var e in r.Events) if (e.Type == t) { ev = e; r.Events.Clear(); return i; }
                r.Events.Clear();
            }
            ev = default; return -1;
        }

        [Test]
        public void WithNoPillarInReach_ItSmashes_AtAGroundedMech15mAway()
        {
            var r = Quiet(); var b = Boss(r, 15f, out var m);
            int t = RunTo(r, HlEv.SmashTell, 3, out var tell);
            Assert.AreEqual(1, t); Assert.AreEqual(EState.Smash, b.State);
            Assert.AreEqual(b.Id, tell.A); Assert.AreEqual(m.Idx, tell.B); Assert.AreEqual(HlRoster.SmashTell, tell.V, 1e-4f);
            float d = (float)Math.Sqrt((tell.X - b.X) * (tell.X - b.X) + (tell.Z - b.Z) * (tell.Z - b.Z));
            Assert.AreEqual(HlRoster.SmashAhead, d, 0.05f, "the ring sits 8 m ahead of it");
            Assert.Less(Math.Abs(tell.X - m.X), 0.1f, "toward the mech");
        }

        [TestCase(5f), TestCase(26f)]
        public void OutsideEightTo22m_ItDoesNotSmash(float dist)
        {
            var r = Quiet(); Boss(r, dist, out _);
            Assert.AreEqual(-1, RunTo(r, HlEv.SmashTell, 10, out _));   // before its walk brings it into the band
        }

        [Test]
        public void TheTell_Lasts1_1s_ThenTheFistsComeDown()
        {
            var r = Quiet(); Boss(r, 15f, out _);
            RunTo(r, HlEv.SmashTell, 3, out _);
            int n = RunTo(r, HlEv.Smash, 3 * Hz, out _);
            Assert.AreEqual(HlRoster.SmashTell * Hz, n, 1);
        }

        [Test]
        public void TheRing_TracksTheMech_ThenLocksForTheLast35Hundredths()
        {
            var r = Quiet(); var b = Boss(r, 15f, out var m);
            RunTo(r, HlEv.SmashTell, 3, out _);
            for (int i = 0; i < 20; i++) Step(r);
            m.X += 4f; Step(r);
            float d = (float)Math.Sqrt((b.Ax - b.X) * (b.Ax - b.X) + (b.Az - b.Z) * (b.Az - b.Z));
            Assert.AreEqual(HlRoster.SmashAhead, d, 0.05f);
            Assert.Greater(b.Ax - m.X + 4f, 0.5f, "the ring swung toward the moved mech");
            for (int i = 0; i < 30; i++) Step(r);   // 0.85 s of 1.1: locked
            float ax = b.Ax, az = b.Az; m.X -= 8f; for (int i = 0; i < 5; i++) Step(r);
            Assert.AreEqual(ax, b.Ax, 1e-4f); Assert.AreEqual(az, b.Az, 1e-4f);
        }

        // Steps to the lock, moves the mech to `off` metres east of the locked impact point (on the ground or `up` metres in the air), and returns its hits.
        static List<HlEvent> HitsAt(float off, float up = 0f, int level = 3)
        {
            var r = Quiet(level); var b = Boss(r, 15f, out var m);
            RunTo(r, HlEv.SmashTell, 3, out _);
            while (b.T > HlRoster.SmashLock - 0.05f) Step(r);
            r.Events.Clear();
            var hits = new List<HlEvent>(); bool smashed = false;
            for (int i = 0; i < 2 * Hz; i++)
            {
                if (!smashed && b.T <= 2 * FixedClock.Dt)
                {
                    r.DevTeleport(m, b.Ax + off, b.Az);
                    if (up > 0) { m.Y += up; m.Grounded = false; }
                }
                Step(r);
                foreach (var e in r.Events) { if (e.Type == HlEv.MechHit) hits.Add(e); if (e.Type == HlEv.Smash) smashed = true; }
                r.Events.Clear();
                if (up > 0) m.Vy = Math.Max(m.Vy, 0f);   // hold the jump while the ring runs out
            }
            Assert.IsTrue(smashed);
            return hits;
        }

        [Test]
        public void TheBlow_Deals32WithinFiveMetres_AndTheWaveDoesNotHitAgain()
        {
            var h = HitsAt(3f);
            Assert.AreEqual(1, h.Count); Assert.AreEqual(Math.Round(HlRoster.SmashDmg * LevelScale.Dmg(RulesProfile.Default, 3)), Math.Round(h[0].V), 1);
        }

        [Test]
        public void TheShockwave_Deals16ToAGroundedMechOutTo18m()
        {
            var h = HitsAt(10f);
            Assert.AreEqual(1, h.Count); Assert.AreEqual(Math.Round(HlRoster.QuakeDmg * LevelScale.Dmg(RulesProfile.Default, 3)), h[0].V, 1);
        }

        [Test]
        public void TheShockwave_StopsAt18m()
        {
            Assert.AreEqual(0, HitsAt(HlRoster.QuakeR + 2f).Count);
        }

        [Test]
        public void AJumpOverTheShockwave_DodgesIt()
        {
            Assert.AreEqual(0, HitsAt(10f, 6f).Count);
        }

        [Test]
        public void TheShockwave_RunsAt30MetresASecond()
        {
            var r = Quiet(); Boss(r, 15f, out _);
            RunTo(r, HlEv.Smash, 3 * Hz, out _);
            Assert.AreEqual(1, r.Quakes.Count);
            Assert.AreEqual(HlRoster.QuakeSpeed * FixedClock.Dt, r.Quakes[0].R, 1e-3f, "one tick out (the smash tick runs it once)");
            int ticks = 1; while (r.Quakes.Count > 0 && ticks < 2 * Hz) { Step(r); ticks++; }
            Assert.AreEqual(HlRoster.QuakeR / HlRoster.QuakeSpeed * Hz, ticks, 1);
        }

        [Test]
        public void ASmash_OpensTheCoreFor2_5s()
        {
            var r = Quiet(); var b = Boss(r, 15f, out _);
            RunTo(r, HlEv.Smash, 3 * Hz, out _);
            Assert.AreEqual(HlRoster.SmashCore, b.Weak, 2 * FixedClock.Dt); Assert.AreEqual(1.8f, HlRoster.SmashCore);   // GDD-D147: 1.8 s (was 2.5)
        }

        [TestCase(1, 7f), TestCase(2, 5.5f)]   // kr0 2026-11-18 (were 10 and 8)
        public void TheCooldown_Is7sInPhase1_5_5sFromPhase2(int phase, float cd)
        {
            var r = Quiet(); var b = Boss(r, 15f, out _, phase);
            RunTo(r, HlEv.Smash, 3 * Hz, out _);
            Assert.AreEqual(cd, b.SmashCd, 2 * FixedClock.Dt);
        }

        [Test]
        public void AStaggerCancelsTheSmash()
        {
            var r = Quiet(); var b = Boss(r, 15f, out _);
            RunTo(r, HlEv.SmashTell, 3, out _);
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreNotEqual(EState.Smash, b.State);
            Assert.AreEqual(-1, RunTo(r, HlEv.Smash, 2 * Hz, out _));
        }

        [Test]
        public void ChunksWithinSixMetres_TakeTheSmash_FartherOnesDoNot()
        {
            var r = Quiet(); var g = r.District.Grid;
            Chunk c = null;
            foreach (var k in r.District.Chunks) if (k != null && k.Kind == ChunkKind.Block && k.State == ChunkState.Standing && k.Cells.Count > 0) { c = k; break; }
            Assert.IsNotNull(c);
            var smash = typeof(Raid).GetMethod("smashChunks", BindingFlags.NonPublic | BindingFlags.Instance);
            float hp = c.Hp;
            smash.Invoke(r, new object[] { c.MinX - HlRoster.SmashBreakR - 2f, (float)c.MinY, c.CentreZ });
            Assert.AreEqual(hp, c.Hp, "8 m off: untouched");
            smash.Invoke(r, new object[] { c.MinX - 4f, (float)c.MinY, c.CentreZ });
            Assert.IsTrue(c.State != ChunkState.Standing || c.Hp <= hp - HlRoster.SmashStruct + 1e-3f, "4 m off: it took the smash");
        }

        [Test]
        public void ThePillarSlam_IsPreferred_WhenAPillarIsInReach()
        {
            var r = Quiet(); var m = r.Mechs[0];
            Chunk best = null; float bd = float.MaxValue;
            var capOf = new Dictionary<int, int>();
            foreach (var c in r.District.Chunks) if (c != null && c.Kind == ChunkKind.Cap) foreach (int pid in c.Holds) capOf[pid] = c.Id;
            foreach (var c in r.District.Chunks) if (c != null && c.Kind == ChunkKind.Pillar && capOf.ContainsKey(c.Id)) { float d = (c.CentreX - m.X) * (c.CentreX - m.X) + (c.CentreZ - m.Z) * (c.CentreZ - m.Z); if (d < bd) { bd = d; best = c; } }
            r.DevTeleport(m, best.CentreX - 14f, best.CentreZ);
            var b = r.SpawnAt(EnemyKind.Boss, false, (float)Math.Round(m.X), (float)Math.Round(m.Z + 15f));
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 2; b.Aux = 0; b.Cd = 999; b.Swarm = 999; b.BlockCd = 999; b.ThrowCd = 999; b.SmashCd = 0; b.Hp = b.MaxHp * 0.6f;
            r.Events.Clear();
            bool slam = false, smashTell = false;
            for (int i = 0; i < 5 && !slam; i++) { Step(r); foreach (var e in r.Events) { if (e.Type == HlEv.BossTell && e.B == 2) slam = true; if (e.Type == HlEv.SmashTell) smashTell = true; } r.Events.Clear(); }
            Assert.IsTrue(slam, "the pillar slam"); Assert.IsFalse(smashTell, "not the ground smash");
        }

        [Test]
        public void TheFirstSmash_ComesNoSoonerThanFourSecondsAfterTheLanding()
        {
            var r = BossStage.Activate(BossStage.AtApproach(freeze: false));
            while (!r.BossLanded) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            r.Step(BossStage.Frame(r)); r.Events.Clear();
            var b = BossStage.Boss(r);
            Assert.AreEqual(HlRoster.SmashFirst, b.SmashCd, 2 * FixedClock.Dt);
        }

        // Staged at the terminal (kr0's case): the real activation, the mech stands in the zone and shoots nothing; smashes in the first `seconds` after the landing.
        static List<float> StagedSmashes(int level, float seconds)
        {
            var r = BossStage.Activate(BossStage.AtApproach(1, level, freeze: false));
            while (!r.BossLanded) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            int land = r.Tick; var at = new List<float>();
            for (int t = 0; t < (int)(seconds * Hz); t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.Smash || e.Type == HlEv.BossSlam) at.Add((r.Tick - land) / (float)Hz);
                r.Events.Clear();
            }
            return at;
        }

        [TestCase(1), TestCase(3)]
        public void AtTheTerminal_ASlamComesWithin30sOfTheLanding(int level)
        {
            var at = StagedSmashes(level, 30f);
            Assert.IsNotEmpty(at, $"level {level}: no smash or slam in 30 s");
        }

        [TestCase(1), TestCase(3)]
        public void AtTheTerminal_TwoOrMoreSmashesIn60s(int level)
        {
            var at = StagedSmashes(level, 60f);
            Assert.GreaterOrEqual(at.Count, 2, $"level {level}: smashes at {string.Join(", ", at)}");
        }
    }
}
