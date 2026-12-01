using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D171 (kr0 2026-11-22 playtest): waves 1 to 4 end on a kill count (any mob), wave 2 opens with its tick pack, the Krew says to dash
    // ticks off, and mobs keep a spacing margin so a pack does not travel as one pile. One rule per test.
    public class HardlightKillWaveTests
    {
        const int Hz = FixedClock.Hz;

        static Raid AtWave(int n, int seed = HlTune.Seed)
        {
            var r = new Raid(seed, 1, true, seed, null, null, 1);
            r.Dev.God = true;
            r.DevJumpWave(n); r.Events.Clear();
            return r;
        }

        // GDD-D209: the Uplink raid has no counted waves now; the kill count is Liberation's (GDD-D208), so the count rules are tested there.
        static Raid AtLib(int n, int seed = HlTune.Seed)
        {
            var r = new Raid(RaidSpec.Liberation(1), seed, 1);
            r.Dev.God = true;
            r.DevLibJump(n); r.Events.Clear();
            return r;
        }

        static void Step(Raid r, int ticks, List<HlEvent> ev = null)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); if (ev != null) ev.AddRange(r.Events); r.Events.Clear(); }
        }

        static Enemy FirstLanded(Raid r, bool waveUnit)
        {
            foreach (var e in r.Enemies) if (e.Alive && !e.Dropping && Raid.isWaveUnit(e) == waveUnit) return e;
            return null;
        }

        static void Kill(Raid r, Enemy e) { e.LastBy = 0; e.LastKind = HitKind.Light; e.LastGrade = Grade.None; r.DevKill(e); }

        [Test]
        public void TheQuota_IsTheWavesRoster_AndTheHudCountsKillsStillNeeded()
        {
            var r = AtLib(3);
            Assert.Greater(r.WaveQuota, 0);
            Assert.AreEqual(r.Unlanded, r.WaveQuota, "the quota is the roster at the start");
            Assert.AreEqual(r.WaveQuota, HudText.Left(r));
            Step(r, 10 * Hz);
            var e = FirstLanded(r, true); Assert.IsNotNull(e);
            int before = HudText.Left(r);
            Kill(r, e);
            Assert.AreEqual(before - 1, HudText.Left(r), "one kill, one fewer left");
        }

        [Test]
        public void AnyMobKilled_Counts_NotOnlyTheWavesOwn()
        {
            var r = AtLib(2);
            Step(r, 2);
            // a Crackdown patrol drone (not the wave) still counts toward the wave
            r.DevCrackdown(HlTune.CrackTierAt(1));
            Step(r, (int)(HlTune.CrackEvery[1] + 5) * Hz);
            Enemy patrol = null; foreach (var x in r.Enemies) if (x.Alive && x.Crack) { patrol = x; break; }
            Assume.That(patrol != null, "a patrol landed on this seed");
            int kills = r.WaveKills;
            Kill(r, patrol);
            Assert.AreEqual(kills + 1, r.WaveKills);
        }

        [Test]
        public void MeetingTheCount_EndsTheWave_AndTheRestSpillOverAndHuntOn()
        {
            var r = AtLib(1);
            Step(r, 15 * Hz);   // the roster lands
            Assume.That(r.Queue.Count == 0);
            var ev = new List<HlEvent>();
            r.DevLibFill(1f / LibTune.Segments);   // GDD-D208: Liberation's wave also needs its segment full
            r.WaveKills = r.WaveQuota - 1;   // as if every other mob had already been killed: one more ends it
            var e = FirstLanded(r, true); Assert.IsNotNull(e);
            Kill(r, e);
            Step(r, 1, ev);
            Assert.IsTrue(ev.Exists(x => x.Type == HlEv.WaveCleared && x.A == 1), "the count is met: the wave clears");
            int spilled = 0; foreach (var x in r.Enemies) if (x.Alive && x.Spill) spilled++;
            Assert.Greater(spilled, 0, "units still up spill over");
            Step(r, (int)(LibTune.Breather + 2) * Hz, ev);
            Assert.AreEqual(2, r.Wave, "the next wave starts on the breather, the spilled units still up");
            foreach (var x in r.Enemies) if (x.Alive && x.Spill) Assert.IsFalse(Raid.isWaveUnit(x), "a spilled unit holds no wave");
        }

        [Test]
        public void MeetingTheCount_StopsTheRestOfTheWaveLanding()
        {
            var r = AtLib(2);
            Step(r, 1);
            Assume.That(r.Unlanded > 0);
            r.WaveKills = r.WaveQuota;
            Step(r, 1);
            Assert.AreEqual(0, r.Unlanded, "nothing more of the wave lands");
        }

        [Test]
        public void Wave2_OpensWithItsTickPack()
        {
            var r = AtWave(2);
            Assert.Greater(r.Queue.Count, 0);
            Assert.AreEqual(4, r.Queue[0], "the first unit queued is a tick");
            int ticks = 0; foreach (var k in r.Queue) if (k == 4) ticks++;
            for (int i = 0; i < ticks; i++) Assert.AreEqual(4, r.Queue[i], "the whole pack lands first, together");
        }

        [Test]
        public void TheFirstTickSpawn_IsTheKrewsDashTip_Once()
        {
            var p = new CommsPicker();
            var e = new HlEvent { Type = HlEv.EnemySpawn, A = 7, B = (int)EnemyKind.Tick };
            Assert.AreEqual(CommsBeat.TicksInbound, p.Note(e));
            Assert.AreEqual(CommsBeat.None, p.Note(e), "said once a raid");
            StringAssert.Contains("let go on the ring", CommsLines.For(CommsBeat.TicksInbound), "kr0 2026-12-01 (44dfcb32): the first ticks teach the heavy");
            Assert.AreEqual(KrewSpeaker.SpookyJ, CommsLines.SpeakerFor(CommsBeat.TicksInbound));
        }

        [Test]
        public void ATickOnTheLocalHull_IsTheKrewsDashCall_OnlyForThatPilot()
        {
            var p = new CommsPicker { LocalIdx = 0 };
            Assert.AreEqual(CommsBeat.None, p.Note(new HlEvent { Type = HlEv.TickLatched, A = 3, B = 1 }), "a partner's tick is theirs");
            Assert.AreEqual(CommsBeat.TickLatched, p.Note(new HlEvent { Type = HlEv.TickLatched, A = 3, B = 0 }));
        }

        [Test]
        public void TicksThatKeepCatchingThePilot_BringTheDashReminderBack()
        {
            // kr0 2026-12-01 (44dfcb32): onboarding or not, a pilot the ticks keep catching hears Spooky J again, every TicksAgainEvery-th latch
            var p = new CommsPicker { LocalIdx = 0 };
            var mine = new HlEvent { Type = HlEv.TickLatched, A = 3, B = 0 };
            Assert.AreEqual(CommsBeat.TickLatched, p.Note(mine));
            for (int round = 0; round < 2; round++)
            {
                for (int i = 1; i < CommsPicker.TicksAgainEvery; i++) Assert.AreEqual(CommsBeat.None, p.Note(mine), "not every latch");
                Assert.AreEqual(CommsBeat.TicksAgain, p.Note(mine), "the reminder");
            }
            Assert.AreEqual(CommsBeat.None, p.Note(new HlEvent { Type = HlEv.TickLatched, A = 3, B = 1 }), "a partner's ticks never count");
            StringAssert.Contains("Dash", CommsLines.For(CommsBeat.TicksAgain));
            Assert.AreEqual(KrewSpeaker.SpookyJ, CommsLines.SpeakerFor(CommsBeat.TicksAgain));
        }

        [Test]
        public void TwoDrones_KeepTheSpacingMargin_PastTouching()
        {
            var r = AtWave(1);
            r.Enemies.Clear();
            var m = r.Mechs[0];
            var a = new Enemy { Id = 9001, Kind = EnemyKind.Drone, Alive = true, R = HlTune.DroneRadius, H = 2f, X = m.X + 20f, Z = m.Z, Y = m.Y + HlTune.DroneHover };
            var b = new Enemy { Id = 9002, Kind = EnemyKind.Drone, Alive = true, R = HlTune.DroneRadius, H = 2f, X = a.X + 2 * HlTune.DroneRadius + 0.5f, Z = m.Z, Y = a.Y };
            r.Enemies.Add(a); r.Enemies.Add(b);
            float d0 = b.X - a.X;
            for (int i = 0; i < Hz; i++) r.Separate();
            float d1 = (float)System.Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Z - a.Z) * (b.Z - a.Z));
            Assert.Greater(d1, d0 + 1f, "touching plus half a metre: they ease apart toward the margin");
            Assert.LessOrEqual(d1, a.R + b.R + HlTune.SpaceGapDrone + 0.01f, "never past it");
        }

        [Test]
        public void ATick_AndAWalker_KeepApart()
        {
            var t = new Enemy { Kind = EnemyKind.Tick }; var w = new Enemy { Kind = EnemyKind.Walker }; var d = new Enemy { Kind = EnemyKind.Drone };
            Assert.IsTrue(Raid.Spaces(t, w) && Raid.Spaces(w, t), "ticks no longer run under the walkers' feet");
            Assert.IsFalse(Raid.Spaces(t, d), "a hovering drone and a crawling tick are on different floors");
        }

        [Test]
        public void MobsLandLighter_AtALowCrackdown_FullFromTier3_NeverTheBoss()
        {
            // GDD-D179 (kr0 2026-11-23): 70% of their health at tier 0, 80% at 1, 90% at 2, full from 3
            float Hp(int tier, EnemyKind kind)
            {
                var r = AtWave(1); r.Enemies.Clear();
                if (tier > 0) r.DevCrackdown(HlTune.CrackTierAt(tier));
                var m = r.Mechs[0];
                var e = r.SpawnAt(kind, false, m.X + 30f, m.Z);
                return e != null ? e.MaxHp : -1f;
            }
            float full = Hp(3, EnemyKind.Drone);
            Assert.Greater(full, 0f);
            Assert.AreEqual(full * 0.7f, Hp(0, EnemyKind.Drone), 0.01f);
            Assert.AreEqual(full * 0.8f, Hp(1, EnemyKind.Drone), 0.01f);
            Assert.AreEqual(full * 0.9f, Hp(2, EnemyKind.Drone), 0.01f);
            Assert.AreEqual(full, Hp(4, EnemyKind.Drone), 0.01f);
            Assert.AreEqual(full * HlTune.CrackHpMul(5), Hp(5, EnemyKind.Drone), 0.01f, "GDD-D158: from tier 5 the growth comes on top");
            Assert.AreEqual(Hp(3, EnemyKind.Boss), Hp(0, EnemyKind.Boss), 0.01f, "the boss keeps its health");
        }

        [Test]
        public void TheWave5Cap_Is4AtLevel1_6From2()
        {   // GDD-D186 (kr0 2026-11-23): fewer minors at once in the early boss fight
            Assert.AreEqual(4, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1).Wave5CapNow);
            Assert.AreEqual(HlTune.Wave5Cap, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 2).Wave5CapNow);
            Assert.AreEqual(HlTune.Wave5Cap, new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 3).Wave5CapNow);
        }

        [Test]
        public void Crackdown_Tier1At300_ThenEvery750()
        {
            Assert.AreEqual(300, HlTune.CrackTierAt(1));
            for (int i = 2; i <= 12; i++) Assert.AreEqual(750, HlTune.CrackTierAt(i) - HlTune.CrackTierAt(i - 1));
        }
    }
}
