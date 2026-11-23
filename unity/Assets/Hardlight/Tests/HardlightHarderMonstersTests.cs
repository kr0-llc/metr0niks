using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D138 (kr0 2026-11-18, release pass: "make the monsters harder"). One rule per test. Every hit keeps its tell: the tell
    // constants are asserted at or above their old lengths, and every new shot or ram is preceded by its usual tell event.
    public class HardlightHarderMonstersTests
    {
        const float Dt = FixedClock.Dt;

        static Raid Level(int level) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, level);

        static PilotInput Idle(Mech m) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }

        // ---- the numbers

        [Test]
        public void TheTells_KeepTheirLengths()
        {
            Assert.GreaterOrEqual(HlTune.WalkerTell, 0.5f);
            Assert.GreaterOrEqual(HlTune.DroneWindUp, 0.45f);
            Assert.GreaterOrEqual(HlRoster.SniperLockAt, 0.5f);
            Assert.GreaterOrEqual(HlRoster.BashTell, 0.55f);
        }

        [Test]
        public void TheDrone_FiresMoreOften_AShorterOpeningGrace_OrbsAsBefore()
        {
            Assert.AreEqual(1.7f, HlTune.DroneFireEvery); Assert.AreEqual(10f, HlTune.DroneShotSpeed); Assert.AreEqual(4f, HlTune.OpeningGrace);   // GDD-D138: orb speed 12 tried, backed off
            Assert.AreEqual(HlTune.DroneFireEvery, HlMoveTune.Default.DroneFireEvery, "the move tune follows HlTune");
            Assert.AreEqual(HlTune.DroneShotSpeed, HlMoveTune.Default.DroneShotSpeed);
        }

        [Test]
        public void TheWalker_KeepsItsWalk_AndRamsAgainSooner()
        {
            Assert.AreEqual(1.3f * HlTune.SpeedK, HlTune.WalkerSpeed, 1e-5f); Assert.AreEqual(1.1f, HlTune.WalkerCooldown);   // GDD-D138: walk 1.6 tried, backed off after the remeasure
            Assert.AreEqual(HlTune.WalkerSpeed, HlMoveTune.Default.WalkerSpeed);
        }

        [Test]
        public void TheBulwark_WalksFaster() => Assert.AreEqual(1.4f * HlTune.SpeedK, HlRoster.BulwarkSpeed, 1e-5f);

        [Test]
        public void AnElite_HitsForEliteDmg() => Assert.AreEqual(1.4f, HlTune.EliteDmg);

        // ---- drone burst (level DroneBurstFrom up)

        static Enemy Watcher(Raid r)
        {
            var m = r.Mechs[0];
            var d = new Enemy { Id = 50, Kind = EnemyKind.Drone, X = m.X + 30, Y = m.Y + HlTune.DroneHover, Z = m.Z, Hp = 999, MaxHp = 999, R = HlTune.DroneRadius, H = 2, Cd = 0, Head = -(float)Math.PI / 2 };
            r.Enemies.Add(d);
            return d;
        }

        // Runs until the drone has fired `shots` orbs; returns the ticks of each DroneTell and EnemyShot in order ('T' or 'S').
        static string Volley(Raid r, Enemy d, int shots, out int firstShot, out int lastShot)
        {
            var seq = new System.Text.StringBuilder(); int n = 0; firstShot = lastShot = -1;
            for (int t = 0; t < 60 * 12 && n < shots; t++)
            {
                r.Step(new[] { Idle(r.Mechs[0]) });
                foreach (var e in r.Events)
                {
                    if (e.Type == HlEv.DroneTell && e.A == d.Id) seq.Append('T');
                    if (e.Type == HlEv.EnemyShot && e.A == d.Id) { seq.Append('S'); n++; if (firstShot < 0) firstShot = t; lastShot = t; }
                }
                r.Events.Clear();
            }
            return seq.ToString();
        }

        [Test]
        public void ADrone_FiresABurstOfTwo_FromLevel3_EachOrbWithItsTell()
        {
            var r = Level(HlTune.DroneBurstFrom); var d = Watcher(r);
            string seq = Volley(r, d, 2, out int a, out int b);
            Assert.AreEqual("TSTS", seq, "a tell before each orb");
            float gap = (b - a) * Dt;
            Assert.That(gap, Is.LessThan(HlTune.DroneBurstGap + HlTune.DroneWindUp + 0.2f), "the second orb follows at once");
            Assert.That(gap, Is.GreaterThanOrEqualTo(HlTune.DroneWindUp), "its own wind-up");
            Assert.AreEqual(0, d.Burst, "the burst is spent");
            Assert.That(d.Cd, Is.GreaterThan(HlTune.DroneFireEvery * 0.85f - 2 * Dt), "then the normal cooldown");
        }

        [Test]
        public void ADrone_FiresOneOrbAtATime_BelowLevel3()
        {
            var r = Level(HlTune.DroneBurstFrom - 1); var d = Watcher(r);
            Volley(r, d, 1, out _, out _);
            Assert.AreEqual(0, d.Burst);
            Assert.That(d.Cd, Is.GreaterThan(HlTune.DroneFireEvery * 0.85f - 2 * Dt), "the full cooldown after one orb");
        }

        [Test]
        public void ADrone_ThatLosesSightMidBurst_DropsTheBurst_AndRunsTheFullCooldown()
        {
            var r = Level(HlTune.DroneBurstFrom); var m = r.Mechs[0];
            var d = Watcher(r); d.X = m.X + HlTune.DroneSight + 40f; d.Burst = 1; d.Cd = HlTune.DroneBurstGap;   // out of sight range
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, d.Burst, "the burst is off");
            Assert.That(d.Cd, Is.GreaterThan(HlTune.DroneFireEvery - 2 * Dt), "and its next orb waits the full cooldown");
        }

        // ---- sniper cadence

        static float CdAfterShot(int level)
        {
            var r = Level(level);
            r.Spawn(3); var s = r.Enemies[0];
            for (int i = 0; i < 600 && s.Dropping; i++) r.Step(null);
            s.Cd = 0; s.JumpIn = 999; s.Retry = 0; r.Events.Clear();
            for (int i = 0; i < 600; i++)
            {
                r.Step(new[] { Idle(r.Mechs[0]) });
                foreach (var e in r.Events) if (e.Type == HlEv.SniperShot && e.A == s.Id) return s.Cd;
                r.Events.Clear();
            }
            Assert.Fail("the sniper never fired"); return 0;
        }

        [Test]
        public void ASniper_ShootsEvery3Point2_FromLevel3()
        {
            Assert.AreEqual(3, HlRoster.SniperHardFrom); Assert.AreEqual(3.2f, HlRoster.SniperEveryHard);
            Assert.That(CdAfterShot(3), Is.InRange(HlRoster.SniperEveryHard * 0.9f - 2 * Dt, HlRoster.SniperEveryHard * 1.1f));
        }

        [Test]
        public void ASniper_KeepsEvery4_AtLevel2() =>
            Assert.That(CdAfterShot(2), Is.InRange(HlRoster.SniperEvery * 0.9f - 2 * Dt, HlRoster.SniperEvery * 1.1f));

        // ---- the Elite walker's double ram

        // A walker that has just missed: its charge ends this tick (pointed away), the mech still inside WalkerEngage.
        // Returns the seconds from the end of that charge to its next WalkerTell.
        static float ReTell(bool elite)
        {
            var r = Level(1); var m = r.Mechs[0];
            var w = new Enemy { Id = 4, Kind = EnemyKind.Walker, Elite = elite, X = m.X + HlTune.WalkerEngage - 2f, Z = m.Z, Hp = 1000, MaxHp = 1000,
                R = HlTune.WalkerRadius, H = HlTune.WalkerHeight, Head = (float)Math.PI / 2, State = EState.Charge, T = Dt * 0.5f, Cx = 1, Cz = 0 };
            w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 2); r.Enemies.Add(w);
            r.Step(new[] { Idle(m) }); r.Events.Clear();
            Assert.AreEqual(EState.Recover, w.State, "the charge ran out: a miss");
            for (int t = 1; t < 240; t++)
            {
                r.Step(new[] { Idle(m) });
                foreach (var e in r.Events) if (e.Type == HlEv.WalkerTell && e.A == w.Id) return t * Dt;
                r.Events.Clear();
            }
            Assert.Fail("no second tell"); return 0;
        }

        [Test]
        public void AnEliteWalker_TellsAgain_AsSoonAsItRecovers()
        {
            float s = ReTell(true);
            Assert.That(s, Is.LessThanOrEqualTo(HlTune.WalkerRecover + 2 * Dt), "the double ram: it tells again as soon as it is up");
            Assert.That(s, Is.LessThan(HlTune.WalkerCooldown));
        }

        [Test]
        public void APlainWalker_WaitsOutItsCooldown() =>
            Assert.That(ReTell(false), Is.GreaterThanOrEqualTo(HlTune.WalkerCooldown - 2 * Dt));

        // ---- tick drone

        [Test]
        public void ATick_LatchesFrom3Point8Metres()
        {
            var r = Level(1); var m = r.Mechs[0];
            var t = r.SpawnAt(EnemyKind.Tick, false, m.X + 3.8f, m.Z);
            t.Dropping = false; t.Y = r.FloorAt(t.X, t.Z, t.R, m.Y + 1.5f); t.Vy = 0; t.Cd = 0;
            r.Step(new[] { Idle(m) });
            Assert.AreEqual(0, t.Latch, "latched on the first tick, without running in");
        }

        [Test]
        public void ATick_BlastsForTen() => Assert.AreEqual(10f, HlRoster.TickBlastDmg);

        // ---- waves

        [Test]
        public void Level1_MeetsAWalkerInWave1_AndAFourthDroneInWave2()
        {
            var P = RulesProfile.Default;
            WaveTable.Counts(P, 1, 1, null, out int d, out int w, out int e); Assert.AreEqual((2, 1, 0), (d, w, e));   // GDD-D171: one drone fewer
            WaveTable.Counts(P, 2, 1, null, out d, out w, out e); Assert.AreEqual((2, 1, 0), (d, w, e));   // GDD-D171: two fewer (its tick pack opens it)
        }

        [Test]
        public void TheWave1Walker_IsALevel1And2OpenerOnly()
        {
            var P = RulesProfile.Default;
            Assert.AreEqual(2, P.Wave1WalkerMaxLevel);
            WaveTable.Counts(P, 1, 2, null, out _, out int w2, out _); Assert.That(w2, Is.GreaterThan(0), "level 2 still meets it");
            for (int level = 3; level <= P.MaxLevel; level++)
            {
                WaveTable.Counts(P, 1, level, null, out int d, out int w, out int e);
                Assert.AreEqual(0, w, $"level {level}: wave 1 is drones only, as before D138"); Assert.AreEqual(0, e);
                WaveTable.Counts(P, 2, level, null, out _, out int w2b, out _); Assert.That(w2b, Is.GreaterThan(0), "wave 2 keeps its walker");
            }
        }

        [Test]
        public void Waves4And5_AreUnchanged()
        {
            CollectionAssert.AreEqual(new[] { 3, 1, 0 }, RulesProfile.Default.Waves[3]);   // GDD-D171: wave 4 one drone fewer; wave 5 unchanged
            CollectionAssert.AreEqual(new[] { 3, 1, 1 }, RulesProfile.Default.Waves[4]);   // GDD-D179: wave 5 one drone fewer
        }

        // GDD-D138: the QA-1 stall fix. A far trickle unit hurries; a wave unit at the same spot does not.
        static float ClosedIn(bool trickle)
        {
            var r = Level(1); var m = r.Mechs[0];
            var d = r.SpawnAt(EnemyKind.Drone, false, m.X + 90f, m.Z); d.Dropping = false; d.Y = m.Y + HlTune.DroneHover; d.Vy = 0; d.Trickle = trickle; d.Cd = 999;
            float x0 = d.X, z0 = d.Z;
            for (int i = 0; i < 120; i++) r.Step(new[] { Idle(m) });
            return (float)Math.Sqrt((d.X - x0) * (d.X - x0) + (d.Z - z0) * (d.Z - z0));
        }

        [Test]
        public void AFarTrickleDrone_HurriesTowardThePilot_AWaveDroneDoesNot()
        {
            Assert.AreEqual(2f, HlTune.CatchUpMul); Assert.AreEqual(40f, HlTune.CatchUpRange);
            float slow = ClosedIn(false), fast = ClosedIn(true);
            Assert.That(fast, Is.GreaterThan(slow * 1.5f), $"trickle {fast} m vs wave {slow} m in 2 s");
        }
    }
}
