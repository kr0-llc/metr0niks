using System;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D105 (kr0, 2026-11-13): the Juggernaut's shield block, the ricochet and the chest core window. One rule per test. Where it lands on
    // wave 5 is tested with the extraction (HardlightExtractTests).
    public class HardlightJuggernautTests
    {
        const int Hz = 60;

        // GDD-D128: the single-bolt tests below pin RicochetSpray 1 (GDD-D105's bolt); the spray has its own tests (HardlightRicochetSprayTests).
        [TearDown] public void RestoreSpray() => HlRoster.RicochetSpray = 3;

        static Raid Quiet() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 3);
        static PilotInput Stand(Mech m, byte b = 0) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b); }
        static void Step(Raid r) => r.Step(new[] { Stand(r.Mechs[0]) });

        // A boss standing on the floor `dist` metres ahead of the mech, facing it, with nothing else to do: no charge, slam or swarm.
        // blockCd: seconds to its first block.
        static Enemy Boss(Raid r, out Mech m, float dist = 30f, float blockCd = 999f)
        {
            m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies(); r.Orbs.Clear();   // the boss alone
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + fx * dist, m.Z + fz * dist);
            b.Dropping = false; b.Y = r.FloorAt(b.X, b.Z, b.R, m.Y + 1.5f); b.Vy = 0;
            b.Phase = 1; b.Cd = 999; b.Aux = 999; b.Swarm = 999; b.BlockCd = blockCd; b.Hp = b.MaxHp = 100000f;
            Face(b, m);
            r.Events.Clear();
            return b;
        }

        static void Face(Enemy b, Mech m) => b.Head = (float)Math.Atan2(m.X - b.X, m.Z - b.Z);

        // The shield up and held for a long time, facing the mech.
        static Enemy Blocking(Raid r, out Mech m, bool ricochet = false)
        {
            var b = Boss(r, out m);
            b.State = EState.Block; b.Guard = true; b.T = 999f; b.Ricochet = ricochet;
            return b;
        }

        static int TickOf(Raid r, HlEv t, int max, Enemy b = null)
        {
            for (int i = 1; i <= max; i++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == t && (b == null || e.A == b.Id)) { r.Events.Clear(); return i; }
                r.Events.Clear();
            }
            return -1;
        }

        // Puts the mech `deg` degrees off the boss's heading, `dist` metres out, on the same floor.
        static void Around(Enemy b, Mech m, float deg, float dist = 20f)
        {
            float a = b.Head + deg * (float)Math.PI / 180f;
            m.X = b.X + (float)Math.Sin(a) * dist; m.Z = b.Z + (float)Math.Cos(a) * dist;
        }

        // ---- the block

        [Test]
        public void TheBlock_TellsForHalfASecond_ThenHoldsForThreeSeconds()
        {
            Assert.AreEqual(0.5f, HlRoster.BlockTell); Assert.AreEqual(3f, HlRoster.BlockHold);
            var r = Quiet(); var b = Boss(r, out _, 30f, 0f);
            int tell = TickOf(r, HlEv.BossBlockTell, 5, b);
            Assert.AreEqual(1, tell, "it starts at once when due");
            int up = TickOf(r, HlEv.BossBlockUp, 2 * Hz, b);
            Assert.AreEqual(HlRoster.BlockTell * Hz, up, 1, "the shield is up after the tell");
            int drop = TickOf(r, HlEv.BossBlockDrop, 5 * Hz, b);
            Assert.AreEqual(HlRoster.BlockHold * Hz, drop, 1, "it holds three seconds");
        }

        [Test]
        public void TheFirstBlock_ComesSixSecondsAfterItLands()
        {
            Assert.AreEqual(6f, HlRoster.BlockFirst);
            var r = Quiet(); var m = r.Mechs[0]; Raid.Forward(m.Aim, out float fx, out float fz);
            r.Queue.Clear(); r.ClearEnemies();
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + fx * 30f, m.Z + fz * 30f);
            int landed = TickOf(r, HlEv.EnemyLanded, 10 * Hz, b);
            Assert.Greater(landed, 0, "it landed");
            Assert.AreEqual(HlRoster.BlockFirst, b.BlockCd, 1e-4f, "the first block is due BlockFirst after the landing");
        }

        [Test]
        public void TheNextBlock_ComesTwelveSecondsAfterTheLastOneStarted()
        {
            Assert.AreEqual(12f, HlRoster.BlockEvery);
            var r = Quiet(); var b = Boss(r, out _, 30f, 0f);
            int first = TickOf(r, HlEv.BossBlockTell, 5, b);
            int second = first + TickOf(r, HlEv.BossBlockTell, 20 * Hz, b);
            Assert.AreEqual(HlRoster.BlockEvery * Hz, second - first, 2);
        }

        [Test]
        public void Enraged_ItBlocksEveryNineSeconds()
        {
            Assert.AreEqual(9f, HlRoster.BlockEveryEnraged);
            var r = Quiet(); var b = Boss(r, out _, 30f, 0f); b.Hp = b.MaxHp * 0.3f; b.Phase = 3;
            Assert.AreEqual(1, TickOf(r, HlEv.BossBlockTell, 5, b));
            Assert.AreEqual(HlRoster.BlockEveryEnraged, b.BlockCd, 1e-4f);
        }

        [Test]
        public void ItNeverBlocks_DuringAChargeOrASlam([Values(EState.Charge, EState.Slam)] EState state)
        {
            var r = Quiet(); var b = Boss(r, out _, 60f, 0f);
            b.State = state; b.T = 2f; b.Cx = 1; b.Cz = 0; b.Perch = -1; b.Ax = b.X; b.Ay = b.Y; b.Az = b.Z;
            for (int i = 0; i < Hz && (b.State == state); i++)
            {
                Step(r);
                if (b.State == state) Assert.IsFalse(r.Events.Exists(e => e.Type == HlEv.BossBlockTell), $"no block during the {state}");
                r.Events.Clear();
            }
        }

        [Test]
        public void ItNeverBlocks_WhileItsCoreIsOpen()
        {
            var r = Quiet(); var b = Boss(r, out _, 30f, 0f); b.Weak = 1f;
            int tell = TickOf(r, HlEv.BossBlockTell, 3 * Hz, b);
            Assert.AreEqual(Hz, tell, 1, "it waits for the core to close: the shield then covers it");
        }

        [Test]
        public void WhileItHolds_FrontHitsDoNothing()
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            Around(b, m, 50f);
            Assert.AreEqual(0f, r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None), "a gun shot");
            Assert.AreEqual(0f, r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Good), "a heavy that is not Perfect");
            Assert.AreEqual(b.MaxHp, b.Hp);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.ShieldBlock && e.A == b.Id));
        }

        [Test]
        public void WhileItHolds_SideAndBackHitsLandAsUsual([Values(70f, 120f, 180f, -90f)] float deg)
        {
            var r = Quiet(); var b = Blocking(r, out var m);
            Around(b, m, deg);
            Assert.Greater(r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None), 0f);
            Assert.Less(b.Hp, b.MaxHp);
        }

        [Test]
        public void TheTell_StopsNothing()
        {
            var r = Quiet(); var b = Boss(r, out var m); b.State = EState.Block; b.Guard = false; b.T = 0.4f;
            Around(b, m, 0f);
            Assert.Greater(r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None), 0f);
        }

        [Test]
        public void ACollapse_IsNeverStopped()
        {
            var r = Quiet(); var b = Blocking(r, out var m); Around(b, m, 0f);
            Assert.Greater(r.hitEnemy(b, 50f, -1, HitKind.Collapse, Grade.None), 0f);
        }

        [Test]
        public void APerfectIntoTheShield_StaggersItAndDropsTheBlock()
        {
            var r = Quiet(); var b = Blocking(r, out var m); Around(b, m, 0f, 8f);
            Assert.Greater(r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect), 0f, "its damage goes through");
            Assert.Greater(b.Stag, 0f, "staggered");
            Assert.IsFalse(b.Blocking, "the block is down");
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.BossBlockDrop && e.A == b.Id && e.B == 0), "dropped by mech 0");
        }

        // ---- the ricochet

        [Test]
        public void EverySecondBlock_IsARicochetBlock()
        {
            Assert.AreEqual(2, HlRoster.RicochetEvery);
            var r = Quiet(); var b = Boss(r, out _, 30f, 0f);
            var kinds = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 40 * Hz && kinds.Count < 4; i++)
            {
                Step(r);
                foreach (var e in r.Events) if (e.Type == HlEv.BossBlockTell && e.A == b.Id) kinds.Add(e.B);
                r.Events.Clear();
                b.Weak = 0;   // the core window does not delay the next block here
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 0, 1 }, kinds);
        }

        [Test]
        public void ARicochetBolt_DealsTheShotsDamageMinusHalf()
        {
            HlRoster.RicochetSpray = 1;
            Assert.AreEqual(0.5f, HlRoster.RicochetCut);
            var r = Quiet(); var b = Blocking(r, out var m, true); Around(b, m, 0f, 20f);
            float shot = 22f * m.Stats.DmgMul * m.Stats.GunUp;
            r.hitEnemy(b, 22f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(1, r.Orbs.Count, "one bolt");
            var o = r.Orbs[0];
            Assert.IsTrue(o.Red);
            Assert.AreEqual((float)Math.Round(shot * 0.5f, MidpointRounding.AwayFromZero), o.Dmg);
            var ev = r.Events.Find(e => e.Type == HlEv.Ricochet);
            Assert.AreEqual(0, ev.B, "it flies back at the shooter"); Assert.AreEqual(o.Dmg, ev.V);
        }

        [Test]
        public void ARicochetBolt_HitsTheShooter_WhoStandsStill()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m, true); Around(b, m, 0f, 20f); Face(b, m);
            r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None);
            float dmg = r.Orbs[0].Dmg, armour = m.Armor;
            for (int i = 0; i < 2 * Hz && r.Orbs.Count > 0; i++) Step(r);
            Assert.AreEqual(armour - dmg, m.Armor, 0.01f);
        }

        [Test]
        public void ARicochetBolt_CanBeDodged()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m, true); Around(b, m, 0f, 20f); Face(b, m);
            r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None);
            float armour = m.Armor;
            Around(b, m, 25f, 20f);   // a sidestep of about 9 m right after the shot
            for (int i = 0; i < 2 * Hz && r.Orbs.Count > 0; i++) Step(r);
            Assert.AreEqual(armour, m.Armor, "missed");
        }

        [Test]
        public void APlainBlock_SendsNothingBack_AndOnlyGunShotsRicochet()
        {
            var r = Quiet(); var b = Blocking(r, out var m, false); Around(b, m, 0f);
            r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(0, r.Orbs.Count, "a plain block");
            b.Ricochet = true;
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Good);
            Assert.AreEqual(0, r.Orbs.Count, "a heavy is stopped, not sent back");
        }

        [Test]
        public void ARicochetBolt_HitsTheWalkerInItsPath_AndStops()   // GDD-D263 (kr0 2026-12-07): was ARicochetBolt_NeverHitsAnEnemy
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m, true); Around(b, m, 0f, 24f); Face(b, m);
            var w = r.SpawnAt(EnemyKind.Walker, false, (b.X + m.X) * 0.5f, (b.Z + m.Z) * 0.5f);
            w.Dropping = false; w.Y = r.FloorAt(w.X, w.Z, w.R, m.Y + 1.5f); w.Cd = 999; float hp = w.Hp;
            r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None);
            for (int i = 0; i < 2 * Hz && r.Orbs.Count > 0; i++) Step(r);
            Assert.Less(w.Hp, hp, "the walker in its path takes the bolt");
            Assert.AreEqual(0, r.Orbs.Count, "and the bolt stops there");
        }

        // ---- the chest core window

        [Test]
        public void WhenTheBlockDrops_TheCoreOpensForTwoSeconds()
        {
            Assert.AreEqual(1.5f, HlRoster.CoreTime);   // GDD-D147: 1.5 s (was 2)
            var r = Quiet(); var b = Boss(r, out _); b.State = EState.Block; b.Guard = true; b.T = 1f / Hz;
            Step(r);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.BossBlockDrop && e.A == b.Id && e.B == -1), "it ran out");
            Assert.IsTrue(b.CoreOpen); Assert.AreEqual(HlRoster.CoreTime, b.Weak, 1e-4f);
            int ticks = 0; while (b.CoreOpen && ticks < 5 * Hz) { Step(r); ticks++; }
            Assert.AreEqual(HlRoster.CoreTime * Hz, ticks, 1);
        }

        [Test]
        public void InTheCoreWindow_HitsCountDouble_ArmourIgnored()
        {
            var r = Quiet(); var b = Boss(r, out var m); b.State = EState.Block; b.Guard = true; b.T = 1f / Hz;
            Step(r); Around(b, m, 0f);
            Assert.IsTrue(b.CoreOpen);
            Assert.AreEqual(8f * HlRoster.BossWeakMul * m.Stats.DmgMul * m.Stats.GunUp, r.hitEnemy(b, 8f, 0, HitKind.Light, Grade.None), 0.5f);
        }

        [Test]
        public void ABoltOnAHalf_RoundsUp()
        {
            HlRoster.RicochetSpray = 1;
            var r = Quiet(); var b = Blocking(r, out var m, true); Around(b, m, 0f, 20f);
            float baseDmg = 5f / (m.Stats.DmgMul * m.Stats.GunUp);   // a shot worth 5: the bolt is 2.5, rounded once, half up
            r.hitEnemy(b, baseDmg, 0, HitKind.Light, Grade.None);
            Assert.AreEqual(3f, r.Orbs[0].Dmg);
        }

        [Test]
        public void APerfectIntoTheShield_OpensTheCoreForExactlyTwoSeconds_ThroughTheStagger()
        {
            var r = Quiet(); var b = Blocking(r, out var m); Around(b, m, 0f, 8f);
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.Greater(b.Stag, 0f); Assert.IsTrue(b.CoreOpen);
            int ticks = 0; while (b.CoreOpen && ticks < 5 * Hz) { Step(r); ticks++; }
            Assert.AreEqual(HlRoster.CoreTime * Hz, ticks, 1, "the stagger does not stretch the window");
        }

        [Test]
        public void ASidePerfectDuringTheHold_BreaksTheBlock_WithoutOpeningTheCore()
        {
            var r = Quiet(); var b = Blocking(r, out var m); b.T = HlRoster.BlockHold; Around(b, m, 120f, 8f);
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.Greater(b.Stag, 0f);
            Assert.IsFalse(b.Blocking, "a staggered boss stops nothing");
            Step(r);
            Assert.AreNotEqual(EState.Block, b.State, "the block is broken");
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.BossBlockDrop && e.A == b.Id && e.B == -2));
            Assert.IsFalse(b.CoreOpen, "no core window");
        }

        [Test]
        public void ABlackoutOnABlockingBoss_BreaksTheBlock_WithoutOpeningTheCore()
        {
            var r = Quiet(); var b = Blocking(r, out var m); Around(b, m, 0f, 20f);
            b.Off = 3f;
            Assert.IsFalse(b.Blocking, "shut off, it stops nothing");
            Step(r);
            Assert.AreNotEqual(EState.Block, b.State);
            Assert.IsTrue(r.Events.Exists(e => e.Type == HlEv.BossBlockDrop && e.A == b.Id && e.B == -2));
            Assert.IsFalse(b.CoreOpen);
            Assert.Greater(r.hitEnemy(b, 20f, 0, HitKind.Light, Grade.None), 0f, "front hits land on a shut-off boss");
        }

        [Test]
        public void AHold_LastsExactlyThreeSeconds_UnderACryoSlow()
        {
            var r = Quiet(); var b = Boss(r, out _); b.State = EState.Block; b.Guard = true; b.T = HlRoster.BlockHold; b.SlowT = 999f;
            int ticks = 0; while (b.State == EState.Block && ticks < 10 * Hz) { Step(r); ticks++; }
            Assert.AreEqual(HlRoster.BlockHold * Hz, ticks, 1, "the hold runs in real time");
        }

        [Test]
        public void APerfectDuringTheTell_CancelsIt()
        {
            var r = Quiet(); var b = Boss(r, out var m); b.State = EState.Block; b.Guard = false; b.T = 0.4f; Around(b, m, 0f, 8f);
            r.hitEnemy(b, 20f, 0, HitKind.Heavy, Grade.Perfect);
            Assert.AreEqual(EState.Recover, b.State);
            Assert.IsFalse(b.CoreOpen, "the shield never went up: no core window");
        }

        // ---- determinism

        [Test]
        public void TwoRunsWithBlocksAndRicochets_HashTheSame()
        {
            ulong Run(out int ricochets)
            {
                var r = Quiet(); var b = Boss(r, out var m, 22f, 0f); ricochets = 0;
                for (int i = 0; i < 20 * Hz; i++)
                {
                    b.Cd = 999;
                    r.Step(new[] { PilotInput.Make(0, 0, b.X, b.CentreY, b.Z, PilotInput.Fire) });
                    foreach (var e in r.Events) if (e.Type == HlEv.Ricochet) ricochets++;
                    r.Events.Clear();
                }
                return r.StateHash();
            }
            ulong a = Run(out int na), c = Run(out _);
            Assert.Greater(na, 0, "the run saw a ricochet");
            Assert.AreEqual(a, c);
        }

        // ---- GDD-D108 to D110 (kr0, 2026-11-14): the Juggernaut is wave 5's boss, eased at levels 1 and 2, and runs faster

        static Raid AtLevel(int level) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, level);

        [Test]
        public void TheBossesHealth_IsEasedAtLevelsOneAndTwo([Values(1, 2, 3, 4, 5)] int level)
        {
            float[] want = { 750f, 1350f, 1785f, 2040f, 2295f };   // 1500 x WalkerHp x BossEase; levels 3 to 5 eased to 0.85 (2026-11-14 tuning; BossHp 900 to 1500 kr0 2026-11-18)
            var r = AtLevel(level); var m = r.Mechs[0];
            var b = r.SpawnAt(EnemyKind.Boss, false, m.X + 30f, m.Z);
            Assert.AreEqual(want[level - 1], b.MaxHp, 0.5f);
            Assert.AreEqual(new[] { 0.5f, 0.75f, 0.85f, 0.85f, 0.85f }[level - 1], HlRoster.BossEase(level));
        }

        [Test]
        public void TheBossesScrap_IsEasedWithItsHealth()
        {
            foreach (int level in new[] { 1, 2, 3 })
            {
                var r = AtLevel(level); var b = Boss(r, out var mm, 30f); int combo = mm.Combo;
                b.Hp = 1f;
                r.hitEnemy(b, 1000f, 0, HitKind.Light, Grade.None);
                var ev = r.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == b.Id);
                int lo = HlRoster.BossScrapMin, hi = HlRoster.BossScrapMax;
                int Cubes(int rolled) => ScrapPayout.Cubes(r.Rules, new ScrapPayout.Kill { Rolled = rolled, EliteMul = HlRoster.BossScrapMul * HlRoster.BossEase(level), Level = level, Combo = combo });
                Assert.That(ev.V, Is.InRange(Cubes(lo), Cubes(hi)), $"level {level}: the cubes the boss dropped");
            }
        }

        [Test]
        public void TheBossWalks6_GallopsOverThirtyMetres_AndIsCappedAtEightPointFour()   // GDD-D147 (6), kr0 2026-11-20: walk 3.3 x SpeedK (was 3.0, 5.46)
        {
            var r = AtLevel(3); var b = Boss(r, out var m, 40f); var p = m;
            float top = r.MechSpeed * p.Stats.TopSpeedMul;
            Assert.AreEqual(3.3f * HlTune.SpeedK, HlRoster.BossSpeed, 1e-4f); Assert.AreEqual(6.0f, HlRoster.BossSpeed, 0.01f);
            Assert.AreEqual(HlRoster.BossSpeed, r.bossSpeed(b, p, 20f, false), 1e-3f, "under 30 m: the walk");
            Assert.AreEqual(Math.Min(HlRoster.BossSpeed * 1.35f, top), r.bossSpeed(b, p, 40f, false), 1e-3f, "over 30 m: the gallop, 8.1 m/s, never past the mech's own top speed");
            Assert.AreEqual(Math.Min(HlRoster.BossSpeed * 1.25f, top), r.bossSpeed(b, p, 20f, true), 1e-3f, "enraged walk");
            Assert.LessOrEqual(r.bossSpeed(b, p, 40f, true), HlRoster.BossMaxSpeed, "enraged gallop never past BossMaxSpeed");
            Assert.AreEqual(8.4f, HlRoster.BossMaxSpeed);
        }

        [Test]
        public void TheBoss_NeverOutrunsTheMechItChases_AndNeverFallsBelowItsWalk([Values(60, 100, 130, 160)] int weight)
        {
            // EX-2: top speed 8 / (1 + 0.004 x (W - 100)); the boss's speed is capped at the nearest mech's own top speed, floored at its walk.
            float top = 8f / (1f + 0.004f * (weight - 100));
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, top, new[] { Loadout.Starter() }, 3); var b = Boss(r, out var m, 40f);
            float v = r.bossSpeed(b, m, 40f, true);
            Assert.LessOrEqual(v, Math.Max(HlRoster.BossSpeed, top) + 1e-4f);
            Assert.GreaterOrEqual(v, HlRoster.BossSpeed - 1e-4f);
            Assert.LessOrEqual(v, HlRoster.BossMaxSpeed + 1e-4f);
        }

        [Test]
        public void TheBossCharges13Point8_TellsFrom34_CoolsDown1Point6_AndHitsFor38()   // GDD-D147 (6): 7.6 x SpeedK (was 7, 12.7)
        {
            Assert.AreEqual(7.6f * HlTune.SpeedK, HlRoster.BossChargeSpeed, 1e-4f); Assert.AreEqual(13.83f, HlRoster.BossChargeSpeed, 0.01f);
            Assert.AreEqual(34f, HlRoster.BossTellRange); Assert.AreEqual(1.6f, HlRoster.BossCooldown); Assert.AreEqual(38f, HlRoster.BossDmg);   // kr0 2026-11-18 (were 30, 2.2, 28)
            Assert.AreEqual(0.8f, HlRoster.BossCooldown * HlRoster.BossEnrageCooldown, 0.001f, "enraged: x0.5");
            Assert.AreEqual(0.9f, HlRoster.BossTell, "the tell is kept: the dodge window stays");
        }

        [Test]
        public void TheBlockRicochetAndCoreNumbers_AreUnchanged()
        {
            Assert.AreEqual(0.5f, HlRoster.BlockTell); Assert.AreEqual(3f, HlRoster.BlockHold); Assert.AreEqual(6f, HlRoster.BlockFirst);
            Assert.AreEqual(12f, HlRoster.BlockEvery); Assert.AreEqual(9f, HlRoster.BlockEveryEnraged); Assert.AreEqual(60f, HlRoster.BlockHalfAngle);
            Assert.AreEqual(0.5f, HlRoster.RicochetCut); Assert.AreEqual(24f, HlRoster.RicochetSpeed); Assert.AreEqual(1.5f, HlRoster.CoreTime);
            Assert.AreEqual(18f, HlRoster.LandFromNode); Assert.AreEqual(0.6f, HlRoster.BossOutsideMul); Assert.AreEqual(2f, HlRoster.BossWeakMul);
        }
    }
}
