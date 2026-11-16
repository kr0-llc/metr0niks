using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // A raid driven to the real activation: wave 4 cleared by hand, the mechs at the terminal, E held for the hold time. Scripted PilotInput only (no autopilot).
    public static class BossStage
    {
        public const int Hz = 60;

        public static PilotInput Idle(Mech m, bool use = false, float mx = 0, float mz = 0, byte buttons = 0)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            var p = PilotInput.Make(mx, mz, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, buttons);
            return use ? p.WithUse(true) : p;
        }

        public static PilotInput[] Frame(Raid r, bool use = false)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++) f[i] = Idle(r.Mechs[i], use);
            return f;
        }

        /// <summary>Wave 4 is clear and the point lit (god on; freeze when asked, so landed enemies stand still).</summary>
        public static Raid AtApproach(int players = 1, int level = 1, int seed = HlTune.Seed, bool freeze = true, bool god = true)
        {
            var l = new Loadout[players]; for (int i = 0; i < players; i++) l[i] = Loadout.Starter();
            var r = new Raid(seed, players, true, seed, HlTune.MechSpeed, l, level);
            r.Dev.God = god; r.Dev.Freeze = freeze;
            r.DevJumpWave(4); r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            r.Step(Frame(r));
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4 is clear");
            r.Events.Clear();
            return r;
        }

        /// <summary>Holds E at the terminal until the activation (mech i stands `dx + 2 i` metres east of it). The events of the activation tick are kept in `ev`.</summary>
        public static Raid Activate(Raid r, List<HlEvent> ev = null, float dx = 0f)
        {
            for (int i = 0; i < r.Mechs.Count; i++) r.DevTeleport(r.Mechs[i], r.ExtractX + dx + i * 2, r.ExtractZ);
            for (int t = 0; t < 4 * Hz && r.Phase == ExtractPhase.Approach; t++)
            {
                r.Step(Frame(r, use: true));
                ev?.AddRange(r.Events); r.Events.Clear();
            }
            Assert.AreEqual(ExtractPhase.Boss, r.Phase, "activated");
            return r;
        }

        public static Enemy Boss(Raid r) { foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Boss) return e; return null; }
    }

    // GDD-D116 (Proposed): the boss's arrival is staged. One rule per test.
    public class HardlightBossStagingTests
    {
        const int Hz = BossStage.Hz;
        static int Delay => (int)Math.Round(HlTune.BossLandDelay * Hz);

        [Test]
        public void TheActivation_FiresBossIncoming_WithTheFixedSpotAndTheLandingTick()
        {
            var ev = new List<HlEvent>();
            var r = BossStage.Activate(BossStage.AtApproach(), ev);
            var inc = ev.Find(e => e.Type == HlEv.BossIncoming);
            Assert.AreEqual(HlEv.BossIncoming, inc.Type);
            Assert.AreEqual(r.Activator, inc.A);
            Assert.AreEqual(r.ActivatedAt + Delay, inc.B); Assert.AreEqual(r.BossLandAt, inc.B);
            Assert.AreEqual(HlTune.BossLandDelay, inc.V, 1e-4f);
            Assert.AreEqual(r.BossLandX, inc.X); Assert.AreEqual(r.BossLandY, inc.Y); Assert.AreEqual(r.BossLandZ, inc.Z);
            Assert.AreEqual(r.Nav.NX[r.BossLandNode], r.BossLandX); Assert.AreEqual(r.Nav.NZ[r.BossLandNode], r.BossLandZ);
            float d = (float)Math.Sqrt((r.BossLandX - r.ExtractX) * (r.BossLandX - r.ExtractX) + (r.BossLandZ - r.ExtractZ) * (r.BossLandZ - r.ExtractZ));
            Assert.That(d, Is.InRange(HlRoster.LandNodeClear, r.ZoneFull), "GDD-D105's rule: off the terminal, inside the zone");
        }

        [Test]
        public void NoBoss_IsInTheRaidBeforeItsDrop()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            for (int t = 0; t < Delay - 2 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); Assert.IsNull(BossStage.Boss(r), $"tick {t}"); }
        }

        [Test]
        public void TheBoss_LandsExactlyBossLandDelayAfterTheActivation_OnTheSpot()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            int landed = -1; Enemy b = null;
            for (int t = 0; t < Delay + 2 * Hz && landed < 0; t++)
            {
                r.Step(BossStage.Frame(r));
                b = BossStage.Boss(r);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemyLanded && b != null && e.A == b.Id) landed = r.Tick;
                r.Events.Clear();
            }
            Assert.AreEqual(r.ActivatedAt + Delay, landed);
            Assert.AreEqual(r.BossLandX, b.X, 1e-4f); Assert.AreEqual(r.BossLandZ, b.Z, 1e-4f);
            Assert.IsTrue(r.BossLanded);
        }

        // Puts the mech `off` metres from the marked spot just before the landing and returns the damage it took at the landing.
        static float StompAt(float off)
        {
            var r = BossStage.Activate(BossStage.AtApproach(god: false));
            var m = r.Mechs[0];
            while (r.Tick < r.BossLandAt - 3) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            r.DevTeleport(m, r.BossLandX + off, r.BossLandZ);
            m.Armor = m.MaxArmor; float took = 0;
            for (int t = 0; t < 6; t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) if (e.Type == HlEv.MechHit && e.A == 0) took += e.V;
                r.Events.Clear();
            }
            return took;
        }

        [Test]
        public void TheLanding_StompsAMechOnTheMarker()
        {
            Assert.AreEqual(HlRoster.BossStompDmg * LevelScale.Dmg(RulesProfile.Default, 1), StompAt(3f), 0.6f);
        }

        [Test]
        public void TheLanding_SparesAMechTenMetresOff()
        {
            Assert.AreEqual(0f, StompAt(HlRoster.BossStompR + 1f));
        }

        [Test]
        public void TheCharge_StartsAtTheLanding_NotAtTheActivation()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            var ev = new List<(int, HlEvent)>();
            for (int t = 0; t < Delay + Hz; t++)
            {
                r.Step(BossStage.Frame(r));
                foreach (var e in r.Events) ev.Add((r.Tick, e));
                r.Events.Clear();
                if (r.Tick <= r.BossLandAt) { Assert.AreEqual(0f, r.Charge, $"no charge before the landing (tick {r.Tick})"); Assert.AreEqual(r.Tick == r.BossLandAt, r.Charging); }
            }
            var cs = ev.Find(x => x.Item2.Type == HlEv.ChargeStart);
            Assert.AreEqual(r.BossLandAt, cs.Item1); Assert.AreEqual(1, cs.Item2.B, "B 1: the landing");
            Assert.Greater(r.Charge, 0f, "it charges after the landing with the mech inside");
        }

        [Test]
        public void TheZone_StillGrowsFromTheActivation()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            for (int t = 0; t < 3 * Hz; t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(Math.Min(1f, 3f / HlTune.ZoneGrowTime), r.ZoneGrowth, 0.02f);
            Assert.Greater(r.ZoneR, 0f);
        }

        [Test]
        public void TheChargeStillHoldsAt100_UntilTheBossDies()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            while (!r.BossLanded) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            for (int t = 0; t < (int)((RulesProfile.Default.ChargeTime + 5) * Hz); t++) { r.Step(BossStage.Frame(r)); r.Events.Clear(); }
            Assert.AreEqual(1f, r.Charge); Assert.IsTrue(r.ChargedHold); Assert.AreEqual(ExtractPhase.Boss, r.Phase);
        }

        [Test]
        public void TheFirstMinorGroup_LandsThreeSecondsAfterTheBoss()
        {
            var r = BossStage.Activate(BossStage.AtApproach());
            var b = (Enemy)null; int first = -1;
            for (int t = 0; t < Delay + 6 * Hz && first < 0; t++)
            {
                r.Step(BossStage.Frame(r));
                b = b ?? BossStage.Boss(r);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemySpawn && (b == null || e.A != b.Id)) { first = r.Tick; break; }
                r.Events.Clear();
            }
            Assert.AreEqual(r.BossLandAt + (int)Math.Round(HlTune.Wave5First * Hz), first);
        }

        [Test]
        public void TwoCoopMachines_PickTheSameSpotAndTick()
        {
            var a = BossStage.Activate(BossStage.AtApproach(2)); var b = BossStage.Activate(BossStage.AtApproach(2));
            Assert.AreEqual(a.BossLandNode, b.BossLandNode); Assert.AreEqual(a.BossLandAt, b.BossLandAt);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void ADevJumpToWave5_IsNotStaged()
        {
            var r = new Raid(HlTune.Seed, 1); r.Dev.God = true;
            r.DevJumpWave(5);
            Assert.AreEqual(-1, r.BossLandAt); Assert.IsTrue(r.BossLanded);
        }
    }
}
