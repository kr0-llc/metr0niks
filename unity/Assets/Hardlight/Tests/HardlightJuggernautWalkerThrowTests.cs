using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D174 (Proposed, kr0 web feedback I1, 2026-11-22): the Juggernaut's grab and throw takes a plain walker on its floor as well as a drone in the air.
    // The drone rules stay in HardlightJuggernautThrowTests. One rule per test.
    public class HardlightJuggernautWalkerThrowTests
    {
        const int Hz = 60;

        static Raid Quiet(int level = 3, int mechs = 1)
        {
            var l = new Loadout[mechs]; for (int i = 0; i < mechs; i++) l[i] = Loadout.Starter();
            var r = new Raid(HlTune.Seed, mechs, false, HlTune.Seed, HlTune.MechSpeed, l, level);
            r.Dev.God = false;
            r.BwFlat = true;   // GDD-D267: exact Bandwidth gains, no refill over time
            return r;
        }

        static PilotInput[] Stand(Raid r)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) { var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz); f[i] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0); }
            return f;
        }

        static void Step(Raid r) => r.Step(Stand(r));
        static void RunTicks(Raid r, int n) { for (int i = 0; i < n; i++) Step(r); }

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

        // As HardlightJuggernautThrowTests.Boss: a boss on the floor `dist` metres ahead of mech 0, idle, ready to throw.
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

        // An enemy of `kind` standing on the boss's floor `dx`, `dz` from it (`up` above its feet), idle: no ram, sprint, stomp or shot ready.
        static Enemy Unit(Raid r, Enemy b, EnemyKind kind, float dx, float dz, float up = 0f, bool elite = false)
        {
            var w = r.SpawnAt(kind, elite, b.X + dx, b.Z + dz);
            w.Dropping = false; w.Vy = 0; w.Y = b.Y + up; w.Cd = 9999f; w.Wind = 0; w.SprintCd = 999f; w.StompCd = 999f;
            r.Events.Clear();
            return w;
        }

        static Enemy Walker(Raid r, Enemy b, float dx, float dz, float up = 0f) => Unit(r, b, EnemyKind.Walker, dx, dz, up);

        static Enemy Drone(Raid r, Enemy b, float dx, float dz, float up = 8f)
        {
            var d = r.SpawnAt(EnemyKind.Drone, false, b.X + dx, b.Z + dz);
            d.Dropping = false; d.Vy = 0; d.Y = b.Y + up; d.Cd = 9999f; d.Wind = 0;
            r.Events.Clear();
            return d;
        }

        static Enemy HeldWalker(Raid r, out Enemy b)
        {
            b = Boss(r); var w = Walker(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _); r.Events.Clear();
            Assert.AreEqual(b.Id, w.HeldBy, "lifted and held overhead");
            return w;
        }

        // ---- the grab: which walker

        [Test]
        public void TheGrab_TakesAPlainWalkerOnItsFloor()
        {
            var r = Quiet(); var b = Boss(r); var w = Walker(r, b, 6f, 0f);
            Step(r);
            var g = r.Events.Find(e => e.Type == HlEv.BossGrab);
            Assert.AreEqual(EState.Grab, b.State); Assert.AreEqual(w.Id, b.Grip); Assert.AreEqual(b.Id, w.HeldBy);
            Assert.AreEqual(w.Id, g.B, "BossGrab B is the walker");
        }

        [Test]
        public void TheGrab_PicksTheNearestOfADroneAndAWalker([Values(true, false)] bool walkerNearer)
        {
            var r = Quiet(); var b = Boss(r);
            var w = Walker(r, b, walkerNearer ? 5f : 10f, 0f); var d = Drone(r, b, 0f, walkerNearer ? 10f : 5f);
            Step(r);
            Assert.AreEqual(walkerNearer ? w.Id : d.Id, b.Grip);
        }

        [Test]
        public void TheGrab_TiesBetweenADroneAndAWalkerGoToTheLowerId()
        {
            var r = Quiet(); var b = Boss(r); var first = Walker(r, b, 8f, 0f); Drone(r, b, -8f, 0f);
            Step(r);
            Assert.AreEqual(first.Id, b.Grip);
        }

        [Test]
        public void TheGrab_ReachesAWalkerWithinSixteenMetresOnTheFloorPlan()
        {
            var r = Quiet(); var b = Boss(r); Walker(r, b, 17f, 0f);
            Step(r);
            Assert.AreEqual(0, b.Grip, "17 m is out of reach");
            var r2 = Quiet(); var b2 = Boss(r2); Walker(r2, b2, 15.5f, 0f);
            Step(r2);
            Assert.AreNotEqual(0, b2.Grip, "15.5 m is in reach");
        }

        [Test]
        public void TheGrab_ReachesAWalkerThreeMetresBelowToThreeAboveItsFeet([Values(-3f, 0f, 3f)] float up)
        {
            Assert.AreEqual(-3f, HlRoster.GrabWalkerLo); Assert.AreEqual(3f, HlRoster.GrabWalkerHi);
            var r = Quiet(); var b = Boss(r); Walker(r, b, 6f, 0f, up);
            Step(r);
            Assert.AreNotEqual(0, b.Grip, "the bounds are inclusive");
        }

        [Test]
        public void TheGrab_IgnoresAWalkerOffItsFloor([Values(-3.2f, 3.2f)] float up)
        {
            var r = Quiet(); var b = Boss(r); Walker(r, b, 6f, 0f, up);
            Step(r);
            Assert.AreEqual(0, b.Grip);
        }

        [TestCase(EnemyKind.Walker, true)]    // the Riot Captain
        [TestCase(EnemyKind.Bulwark, false)]
        [TestCase(EnemyKind.Sniper, false)]
        [TestCase(EnemyKind.Tick, false)]
        [TestCase(EnemyKind.Boss, false)]
        public void TheGrab_NeverTakesTheRiotCaptainABulwarkASniperATickOrABoss(EnemyKind kind, bool elite)
        {
            var r = Quiet(); var b = Boss(r); var u = Unit(r, b, kind, 6f, 0f, 0f, elite);
            if (kind == EnemyKind.Boss) { u.ThrowCd = 999; u.Cd = 999; u.Aux = 999; u.Swarm = 999; u.BlockCd = 999; u.SmashCd = 999; }
            Step(r);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(0, u.HeldBy);
        }

        public enum Busy { Dropping, ShutOff, Knocked, WinchStunned, Yanked, Latched, Held }

        [Test]
        public void TheGrab_IgnoresAWalkerThatIsDroppingShutOffKnockedOrOnAMechsMagWinch([Values] Busy how)
        {
            var r = Quiet(); var b = Boss(r); var w = Walker(r, b, 6f, 0f); var m = r.Mechs[0];
            switch (how)
            {
                case Busy.Dropping: w.Dropping = true; w.Y = b.Y + 1f; break;
                case Busy.ShutOff: w.Off = 5f; break;
                case Busy.Knocked: w.KnockT = 0.5f; break;
                case Busy.WinchStunned: w.WinchStun = true; w.Stag = 1.5f; break;
                case Busy.Yanked: w.YankBy = 1; break;
                case Busy.Latched: m.WinchOn = 3; m.WinchId = w.Id; m.WinchT = 3f; m.WinchLeft = 3; break;
                case Busy.Held: w.HeldBy = 999; break;
            }
            Step(r);
            Assert.AreEqual(0, b.Grip, how.ToString());
        }

        [Test]
        public void TheGrab_CancelsTheWalkersRamTell_AndItsPackRole()
        {
            var r = Quiet(); var b = Boss(r); var w = Walker(r, b, 6f, 0f);
            w.State = EState.Tell; w.T = 0.5f; w.Pk = 3; w.PkX = 4f;
            Step(r);
            Assert.AreEqual(w.Id, b.Grip);
            Assert.AreEqual(EState.Hunt, w.State); Assert.AreEqual(0, w.Pk); Assert.IsFalse(w.Lurking);
        }

        // ---- the hold

        [Test]
        public void TheWalkerThrow_KeepsTheDronesBeats_0Point9GrabAnd1Point3Tell()
        {
            var r = Quiet(); var b = Boss(r); Walker(r, b, 6f, 0f);
            Assert.AreEqual(1, RunTo(r, HlEv.BossGrab, 5, out _));
            int tell = RunTo(r, HlEv.BossThrowTell, 2 * Hz, out var t);
            Assert.AreEqual(HlRoster.GrabTime * Hz, tell, 1); Assert.AreEqual(HlRoster.ThrowTell, t.V, 1e-4f);
            int thr = RunTo(r, HlEv.BossThrow, 2 * Hz, out _);
            Assert.AreEqual(HlRoster.ThrowTell * Hz, thr, 1);
        }

        [Test]
        public void AHeldWalker_NeverPushesTheBoss()
        {
            var r = Quiet(); var b = Boss(r); Walker(r, b, 6f, 0f);
            Step(r); float bx = b.X, bz = b.Z;
            for (int i = 0; i < (int)((HlRoster.GrabTime + HlRoster.ThrowTell) * Hz) - 2; i++) { Step(r); Assert.AreEqual(bx, b.X, 1e-5f); Assert.AreEqual(bz, b.Z, 1e-5f); }
        }

        [Test]
        public void AHeldWalker_TakesDoubleDamage()
        {
            var rf = Quiet(); var bf = Boss(rf); bf.ThrowCd = 999; var free = Walker(rf, bf, 6f, 0f);
            float plain = rf.hitEnemy(free, 3f, 0, HitKind.Light, Grade.None);
            var r = Quiet(); var w = HeldWalker(r, out _);
            float held = r.hitEnemy(w, 3f, 0, HitKind.Light, Grade.None);
            Assert.Greater(plain, 0f);
            Assert.AreEqual(plain * HlRoster.HeldDmgMul, held, 1.01f, "x2, rounded once");
        }

        [Test]
        public void ShootingTheHeldWalkerDead_PaysItsNormalKill_AndBreaksTheGrip()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = HeldWalker(r, out var b);
            float bw = m.Bw.Value; int kills = m.Kills;
            r.hitEnemy(w, 100000f, 0, HitKind.Light, Grade.None);
            Assert.IsFalse(w.Alive); Assert.IsFalse(w.Thrown);
            Assert.AreEqual(bw + HlTune.BwWalker, m.Bw.Value, 1e-3f); Assert.AreEqual(kills + 1, m.Kills);
            var brk = r.Events.Find(e => e.Type == HlEv.BossGripBreak);
            Assert.AreEqual(b.Id, brk.A); Assert.AreEqual(w.Id, brk.B); Assert.AreEqual(0f, brk.V);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(EState.Recover, b.State);
            RunTicks(r, Hz); Assert.IsEmpty(r.Lobs, "nothing was thrown");
        }

        [Test]
        public void APerfectStagger_DropsTheWalker_ItLandsAndFightsOn()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = HeldWalker(r, out var b);
            float bw = m.Bw.Value;
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            r.Events.Clear(); Step(r);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(0, w.HeldBy); Assert.IsTrue(w.Alive && w.Dropping, "it falls");
            Assert.AreEqual(bw, m.Bw.Value, 1e-3f, "the drop pays nothing");
            RunTicks(r, 3 * Hz);
            Assert.IsTrue(w.Alive); Assert.IsFalse(w.Dropping, "it landed and fights on");
        }

        [Test]
        public void ABlackoutOnTheBoss_DropsTheWalker()
        {
            var r = Quiet(); var w = HeldWalker(r, out var b);
            b.Off = 3f; Step(r);
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(0, w.HeldBy); Assert.IsTrue(w.Alive && w.Dropping);
        }

        [Test]
        public void TheGrab_NeverTakesAnUnalertedGarrisonGuard_ButTakesAnAlertedOne([Values(false, true)] bool alerted)
        {
            var r = Quiet(); var b = Boss(r); var w = Walker(r, b, 6f, 0f);
            w.Site = 7; w.Alerted = alerted;   // a guard of a site that is not in this raid: it only stands or fights
            Step(r);
            Assert.AreEqual(alerted ? w.Id : 0, b.Grip);
        }

        [Test]
        public void AHeavyHitOnTheHeldWalker_DropsIt_ItLandsAndFightsOn()
        {
            var r = Quiet(); var w = HeldWalker(r, out var b);
            r.hitEnemy(w, 1f, 0, HitKind.Heavy, Grade.Good);
            var brk = r.Events.Find(e => e.Type == HlEv.BossGripBreak);
            Assert.AreEqual(w.Id, brk.B); Assert.AreEqual(3f, brk.V, "V 3: a heavy hit");
            Assert.AreEqual(0, b.Grip); Assert.AreEqual(EState.Recover, b.State); Assert.AreEqual(0, w.HeldBy);
            Assert.IsTrue(w.Alive && w.Dropping, "it falls");
            RunTicks(r, 3 * Hz);
            Assert.IsTrue(w.Alive); Assert.IsFalse(w.Dropping, "it landed and fights on");
        }

        [Test]
        public void TheBossDyingWhileHoldingAWalker_DropsIt_ItLivesAndPaysNothingExtra()
        {
            var r = Quiet(); var m = r.Mechs[0]; var w = HeldWalker(r, out var b);
            int kills = m.Kills;
            b.Hp = 1f; r.hitEnemy(b, 999f, 0, HitKind.Light, Grade.None);
            Assert.IsFalse(b.Alive, "the boss is down");
            Assert.AreEqual(0, w.HeldBy); Assert.IsTrue(w.Alive && w.Dropping, "the walker falls");
            Assert.AreEqual(kills + 1, m.Kills, "only the boss's kill");
            var seen = new List<HlEvent>(r.Events); r.Events.Clear();
            for (int i = 0; i < 3 * Hz; i++) { Step(r); seen.AddRange(r.Events); r.Events.Clear(); }
            Assert.IsTrue(w.Alive); Assert.IsFalse(w.Dropping, "it landed and fights on");
            Assert.IsFalse(seen.Exists(e => e.Type == HlEv.EnemyKilled && e.A == w.Id), "no kill for the walker");
            Assert.AreEqual(kills + 1, m.Kills);
        }

        // GDD-D174 (EX-5): let go over a roof, it falls at the nearest column whose floor is on the boss's floor.
        [Test]
        public void AWalkerDroppedOverARoof_LandsOnTheBosssFloor()
        {
            var r = Quiet(); var w = HeldWalker(r, out var b); var g = r.District.Grid;
            int cx = (int)Math.Floor(w.X), cz = (int)Math.Floor(w.Z), y0 = (int)Math.Floor(b.Y), top = y0 + 10;
            for (int y = y0; y < top; y++) g.Cells[g.Index(cx, y, cz)] = 1;   // a 10 m column right under the fist
            Assert.Greater(r.FloorAt(w.X, w.Z, w.R, w.Y), b.Y + HlRoster.GrabWalkerHi, "staged: a roof under the walker");
            r.hitEnemy(w, 1f, 0, HitKind.Heavy, Grade.Good);
            Assert.IsTrue(w.Dropping);
            RunTicks(r, 3 * Hz);
            Assert.IsTrue(w.Alive); Assert.IsFalse(w.Dropping, "it landed");
            Assert.That(w.Y, Is.InRange(b.Y + HlRoster.GrabWalkerLo, b.Y + HlRoster.GrabWalkerHi), "on the boss's floor, not the roof");
        }

        // GDD-D174 (EX-1, EX-2): a held unit's kill pays like a shut-off one's (GDD-D76): the normal half even on a Perfect.
        [Test]
        public void AHeldUnitsPerfectKill_PaysTheNormalHalf([Values(EnemyKind.Walker, EnemyKind.Drone)] EnemyKind kind)
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0];
            var u = kind == EnemyKind.Walker ? Walker(r, b, 6f, 0f) : Drone(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _); r.Events.Clear();
            Assert.AreEqual(b.Id, u.HeldBy, "held");
            u.Hp = 1f; r.hitEnemy(u, 999f, 0, HitKind.Heavy, Grade.Perfect);
            var k = r.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == u.Id);
            Assert.AreEqual(HlEv.EnemyKilled, k.Type, "it died");
            bool walker = kind == EnemyKind.Walker;
            int lo = walker ? HlTune.WalkerScrapMin : HlTune.DroneScrapMin, hi = walker ? HlTune.WalkerScrapMax : HlTune.DroneScrapMax;
            int Pay(int rolled, bool perfect, int combo) => ScrapPayout.Cubes(r.Rules, new ScrapPayout.Kill { Rolled = rolled, PerfectHeavy = perfect, EliteMul = 1f, Level = r.LevelNo, Combo = combo });
            Assert.Less(Pay(hi, false, m.Combo), Pay(lo, true, 1), "staged: the bands do not overlap");
            Assert.That((int)k.V, Is.InRange(Pay(lo, false, 1), Pay(hi, false, m.Combo)), "the normal half");
        }

        [Test]
        public void AFreeUnitsPerfectKill_StillPaysDouble()
        {
            var r = Quiet(); var b = Boss(r); b.ThrowCd = 999; var m = r.Mechs[0]; var u = Walker(r, b, 6f, 0f);
            u.Hp = 1f; r.hitEnemy(u, 999f, 0, HitKind.Heavy, Grade.Perfect);
            var k = r.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == u.Id);
            int Pay(int rolled, int combo) => ScrapPayout.Cubes(r.Rules, new ScrapPayout.Kill { Rolled = rolled, PerfectHeavy = true, EliteMul = 1f, Level = r.LevelNo, Combo = combo });
            Assert.That((int)k.V, Is.InRange(Pay(HlTune.WalkerScrapMin, 1), Pay(HlTune.WalkerScrapMax, m.Combo)));
        }

        // ---- the throw

        [Test]
        public void AThrownWalker_IsSpent_PaysNothing_AndFilesNoKill()
        {
            var r = Quiet(); var b = Boss(r); var m = r.Mechs[0]; var w = Walker(r, b, 6f, 0f);
            float bw = m.Bw.Value; int kills = m.Kills, scraps = r.Scraps.Count;
            RunTo(r, HlEv.BossThrow, 4 * Hz, out var thr);
            Assert.AreEqual(w.Id, thr.B);
            Assert.IsTrue(w.Thrown); Assert.IsFalse(w.Alive); Assert.AreEqual(0, w.HeldBy);
            var seen = new List<HlEvent>();
            for (int i = 0; i < 3 * Hz && !seen.Exists(e => e.Type == HlEv.LobImpact); i++) { Step(r); seen.AddRange(r.Events); r.Events.Clear(); }
            Assert.IsTrue(seen.Exists(e => e.Type == HlEv.LobImpact), "it lands");
            Assert.IsFalse(seen.Exists(e => e.Type == HlEv.EnemyKilled && e.A == w.Id), "no kill event");
            Assert.AreEqual(bw, m.Bw.Value, 1e-3f); Assert.AreEqual(kills, m.Kills); Assert.AreEqual(scraps, r.Scraps.Count);
            Assert.IsFalse(r.Enemies.Exists(e => e.Alive && e.Id == w.Id), "it leaves the wave (its room is free)");
        }

        [Test]
        public void AThrownWalkersBurst_HurtsTheMech_NotEnemies()
        {
            var r = Quiet(1); var b = Boss(r); var m = r.Mechs[0]; Walker(r, b, 6f, 0f);
            RunTo(r, HlEv.BossThrow, 4 * Hz, out var thr);
            m.X += 1f;
            var w2 = r.SpawnAt(EnemyKind.Walker, false, thr.X2 + 1.5f, thr.Z2); w2.Dropping = false; w2.Y = r.FloorAt(w2.X, w2.Z, w2.R, m.Y + 1.5f); w2.Cd = 9999f; float hp = w2.Hp;
            var hits = new List<HlEvent>();
            for (int i = 0; i < 3 * Hz; i++) { Step(r); hits.AddRange(r.Events.FindAll(e => e.Type == HlEv.MechHit)); bool done = r.Events.Exists(e => e.Type == HlEv.LobImpact); r.Events.Clear(); if (done) break; }
            Assert.AreEqual(1, hits.Count); Assert.AreEqual(Math.Round(HlRoster.LobDmgNear * LevelScale.Dmg(r.Rules, 1) * HlTune.Alert1UplinkDamage), hits[0].V, 1e-4f, "the drone's burst");   // GDD-D226 (4): an alert-1 Uplink's enemies hit for x0.75
            Assert.AreEqual(hp, w2.Hp, "an enemy beside the burst takes nothing");
        }

        // GDD-D120: a thrown walker leaves wave 5's minors, so its room under the cap is free.
        [Test]
        public void AThrownWalker_FreesItsRoomUnderTheWave5Cap()
        {
            var r = Quiet(); var b = Boss(r); Walker(r, b, 6f, 0f);
            int before = r.Wave5Minors();
            RunTo(r, HlEv.BossThrow, 4 * Hz, out _);
            Assert.AreEqual(before - 1, r.Wave5Minors());
        }

        // ---- co-op and determinism

        [Test]
        public void TwoMachines_PickTheSameWalkerAndTarget_AndHashAlike()
        {
            ulong Run(out int grip, out float ax)
            {
                var r = Quiet(3, 2); var b = Boss(r);
                r.Mechs[0].X = b.X + 30f; r.Mechs[0].Z = b.Z; r.Mechs[1].X = b.X - 30f; r.Mechs[1].Z = b.Z;
                Walker(r, b, 7f, 0f); Walker(r, b, -7f, 0f); Drone(r, b, 0f, 7f);
                RunTo(r, HlEv.BossThrowTell, 3 * Hz, out _);
                grip = b.Grip; ax = b.Ax;
                RunTicks(r, 3 * Hz);
                return r.StateHash();
            }
            ulong h1 = Run(out int g1, out float a1), h2 = Run(out int g2, out float a2);
            Assert.AreEqual(g1, g2); Assert.AreEqual(a1, a2); Assert.AreEqual(h1, h2);
        }

        static Raid Staged() { var r = Quiet(); var b = Boss(r); Walker(r, b, 6f, 0f); return r; }

        [Test]
        public void ARaidWithAWalkerThrow_ReplaysThroughTheInputLogToTheSameHash()
        {
            var r = Staged(); var log = new InputLog(HlTune.Seed, 1, null, 3); bool threw = false;
            for (int t = 0; t < 8 * Hz && !threw; t++)
            {
                var inp = Stand(r); log.Record(inp); r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.LobImpact) threw = true;
                r.Events.Clear();
            }
            Assert.IsTrue(threw, "the staged boss threw the walker");
            var again = Staged(); var frame = new PilotInput[1];
            for (int t = 0; t < log.Ticks; t++) { frame[0] = log.Inputs[t]; again.Step(frame); again.Events.Clear(); }
            Assert.AreEqual(r.StateHash(), again.StateHash());
        }
    }
}
