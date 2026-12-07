using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D251 (kr0 2026-12-01, desk mark and change): only the First Light mission (RaidSpec.FirstLight) is the easier Liberation: three waves,
    // three zone segments, mobs at 75 percent health, wave 3 at 75 percent of its mobs, the Elite at full strength. Every other Liberation is as GDD-D208 made it.
    public class HardlightFirstLightEasierTests
    {
        static Raid Lib(bool firstLight, int alert = 1)
        {
            var spec = RaidSpec.Liberation(alert); spec.FirstLight = firstLight;
            var r = new Raid(spec, 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static void InZone(Raid r) => r.DevTeleport(r.Mechs[0], r.LibX, r.LibZ, r.LibY);

        // Every wave kills itself once landed while the mech stands in the zone; returns the Liberated count.
        static int PlayOut(Raid r, float secs = 400f)
        {
            InZone(r); var inp = new PilotInput[1]; int k = 0, lib = 0;
            for (int t = 0; t < (int)(secs * 60) && r.State == RaidState.Playing; t++)
            {
                r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.Liberated) lib++;
                r.Events.Clear();
                if (++k % 60 == 0 && !r.Liberated) foreach (var e in r.Enemies.ToArray()) if (e.Alive && !e.Dropping) r.DevKill(e);
            }
            return lib;
        }

        [Test] public void TheFlag_RidesTheWire_AndTheHash()
        {
            var fl = RaidSpec.Liberation(2).With(s => s.FirstLight = true); var plain = RaidSpec.Liberation(2);
            var b = fl.WireBytes(); Assert.AreEqual(5, b.Length); Assert.AreEqual(1, b[4]); Assert.AreEqual(0, plain.WireBytes()[4]);
            Assert.IsTrue(RaidSpec.FromWire(2, b[0], b[1], b[2], b[3], b[4]).FirstLight);
            Assert.IsFalse(RaidSpec.FromWire(2, b[0], b[1], b[2], b[3], 0).FirstLight);
            Assert.IsNull(RaidSpec.FromWire(2, b[0], b[1], b[2], b[3], 2), "out of range");
            var a = new Raid(fl, 77, 1); var c = new Raid(plain, 77, 1);
            Assert.AreNotEqual(a.StateHash(), c.StateHash());
        }

        // ---- a plain Liberation is as before

        [Test] public void APlainLiberation_IsFiveWaves_FiveSegments_FullHealth()
        {
            var r = Lib(false);
            Assert.AreEqual(5, r.Rules.Waves.Length); Assert.AreEqual(5, r.LibWaveCount); Assert.AreEqual(5, r.LibSegmentsTotal); Assert.IsFalse(r.LibFirstLight);
            var drone = r.SpawnAt(EnemyKind.Drone, false, r.LibX + 40f, r.LibZ);
            var plain = new Raid(HlTune.Seed, 1); var pd = plain.SpawnAt(EnemyKind.Drone, false, 5f, 0f);
            Assert.AreEqual(pd.MaxHp, drone.MaxHp, 0.001f * pd.MaxHp, "full health");
            r.DevLibJump(9); Assert.AreEqual(5, r.Wave, "the dev wave jump clamps to 5");
            r.DevLibJump(5);
            int roster = 0; foreach (var q in r.Queue) roster++; foreach (var q in r.Held) if (q != 255) roster++;
            Assert.AreEqual(roster, r.WaveQuota, "wave 5 at its full roster (no 75 percent)");
            int[] w4 = r.Rules.Waves[3], w5 = r.Rules.Waves[4]; Assert.AreEqual(w4[2] + 1, w5[2], "wave 5 holds its Elite");
        }

        [Test] public void APlainLiberation_IsLiberatedOnlyAfterWave5()
        {
            var r = Lib(false); r.DevLibCamBreak(); r.DevLibJump(3); r.DevLibFill(1f);
            Assert.AreEqual(0, PlayOut(r, 10f)); Assert.IsFalse(r.Liberated, "wave 3 is not the end");
            r = Lib(false); r.DevLibCamBreak(); r.DevLibJump(5); r.DevLibFill(1f);
            Assert.AreEqual(1, PlayOut(r, 200f)); Assert.IsTrue(r.Liberated); Assert.AreEqual(5, r.LibWavesEnded);
        }

        // ---- First Light is the easier one

        [Test] public void FirstLight_IsThreeWaves_ThreeSegments_AnEliteOnWave3Only()
        {
            var r = Lib(true);
            Assert.AreEqual(3, r.Rules.Waves.Length); Assert.AreEqual(3, r.LibWaveCount); Assert.AreEqual(3, r.LibSegmentsTotal);
            WaveTable.Counts(r.Rules, 3, 1, null, out _, out _, out int el); Assert.AreEqual(1, el);
            for (int n = 1; n <= 2; n++) { WaveTable.Counts(r.Rules, n, 1, null, out _, out _, out el); Assert.AreEqual(0, el); }
            r.DevLibJump(3); Assert.AreEqual(1f, r.LibCap, 1e-5f, "wave 3 is the whole bar");
        }

        // kr0 2026-12-01 (D251, "yes"): the Alert Level's time counts double from wave 2's end in First Light (wave 4's end in a plain Liberation); the early cap lifts when wave 3 lands
        [Test] public void FirstLight_CrackdownTimeCountsDoubleFromWave2sEnd_AndThePlainLiberationFromWave4sEnd()
        {
            var fl = Lib(true); fl.DevLibJump(2); Assert.IsFalse(fl.CrackdownLate, "wave 1 ended"); Assert.IsTrue(fl.PreClimax);
            fl.DevLibJump(3); Assert.IsTrue(fl.CrackdownLate, "wave 2 ended: x2"); Assert.IsFalse(fl.PreClimax, "wave 3 landed: the early cap is lifted");
            var plain = Lib(false); plain.DevLibJump(4); Assert.IsFalse(plain.CrackdownLate, "wave 3 ended"); plain.DevLibJump(5); Assert.IsTrue(plain.CrackdownLate, "wave 4 ended"); Assert.IsFalse(plain.PreClimax);
        }

        [Test] public void FirstLight_DevWaveJump_ClampsTo3()
        {
            var r = Lib(true); r.DevLibJump(4); Assert.AreEqual(3, r.Wave); Assert.AreEqual(2, r.LibWavesEnded);
        }

        [Test] public void FirstLight_FillTakes60Seconds()
        {
            var r = Lib(true); r.DevLibJump(1); InZone(r);
            var inp = new PilotInput[1]; for (int t = 0; t < 6 * 60; t++) { r.Step(inp); r.Events.Clear(); }
            Assert.AreEqual(6f / 60f, r.LibFill, 0.002f);
        }

        [Test] public void FirstLight_TheElite_IsFullStrength_WhileADroneIs75Percent()
        {
            var r = Lib(true); r.DevLibJump(3);
            var elite = r.SpawnAt(EnemyKind.Walker, true, r.LibX + 40f, r.LibZ); var drone = r.SpawnAt(EnemyKind.Drone, false, r.LibX - 40f, r.LibZ);
            var plain = new Raid(HlTune.Seed, 1); var pe = plain.SpawnAt(EnemyKind.Walker, true, 0f, 0f); var pd = plain.SpawnAt(EnemyKind.Drone, false, 5f, 0f);
            Assert.AreEqual(pe.MaxHp, elite.MaxHp, 0.001f * pe.MaxHp, "the Elite lands at full MaxHp");
            Assert.AreEqual(pd.MaxHp * HlTune.LibHpMul, drone.MaxHp, 0.001f * pd.MaxHp, "a drone lands at 75 percent");
        }

        [Test] public void FirstLight_IsLiberatedAfterWave3()
        {
            var r = Lib(true); r.Step(new PilotInput[1]); r.DevFlClearHunt(); r.DevLibJump(3); r.DevLibFill(1f);
            Assert.AreEqual(1, PlayOut(r, 200f)); Assert.IsTrue(r.Liberated); Assert.AreEqual(3, r.LibWavesEnded);
        }

        [Test] public void TheWinCommand_EndsFirstLightAsAVictory_FromTheTraining()
        {
            var spec = RaidSpec.FirstLightTraining(1); var r = new Raid(spec, 77, 1); r.Dev.God = true;
            var inp = new PilotInput[1]; r.Step(inp);
            r.DevLibWin();
            for (int t = 0; t < 300 * 60 && r.State == RaidState.Playing && !r.Liberated; t++) { r.Step(inp); r.Events.Clear(); }
            Assert.IsTrue(r.Liberated, "liberated by the win command"); Assert.AreEqual(3, r.LibWavesEnded);
        }

        [Test] public void FirstLight_Wave3_FieldsLibCountOfItsMobs_Waves1And2AndTheEliteUnchanged()
        {
            for (int n = 1; n <= 2; n++)
            {
                var e = Lib(true, 5); e.DevLibJump(n); var h = Lib(false, 5); h.DevLibJump(n);
                Assert.AreEqual(h.WaveQuota, e.WaveQuota, "wave " + n + " is the same in both");
            }
            var easy = Lib(true, 5); easy.DevLibJump(3); var hard = Lib(false, 5); hard.DevLibJump(3);
            var counts = new Dictionary<int, int>();
            foreach (var q in hard.Queue) counts[q & 0x3F] = counts.TryGetValue(q & 0x3F, out int c) ? c + 1 : 1;
            // the Elite (code 2) keeps its count; GDD-D281: the drones (code 0) are halved, the tick pack (code 4) lands FlTune.Wave3TickPacks times
            int expect = 0; foreach (var kv in counts) expect += kv.Key == 2 ? kv.Value : kv.Key == 0 ? HlTune.LibCount(kv.Value) / 2 : kv.Key == 4 ? HlTune.LibCount(kv.Value) * FlTune.Wave3TickPacks : HlTune.LibCount(kv.Value);
            Assert.AreEqual(expect, easy.WaveQuota);
            Assert.AreEqual(4, easy.Queue[0], "wave 3 opens with its tick pack");
            Assert.AreEqual(3, HlTune.LibCount(4)); Assert.AreEqual(1, HlTune.LibCount(1));
        }

        // GDD-D281 (kr0 2026-12-07, report 026e424a): First Light's wave 3 lands its tick pack again, spaced FlTune.Wave3PackGap apart, with half the drones
        [Test] public void FirstLight_Wave3_LandsSpacedTickPacks_AndHalfItsDrones()
        {
            var r = Lib(true); r.DevLibJump(3); r.Events.Clear();
            int pack = 0, drones = 0; foreach (var q in r.Queue) { if ((q & 0x3F) == 4) pack++; if ((q & 0x3F) == 0) drones++; }
            Assert.Greater(pack, 0, "the first pack opens the wave");
            Assert.AreEqual(FlTune.Wave3TickPacks - 1, r.FlPacksLeft, "the rest wait");
            var hard = Lib(false); hard.DevLibJump(3); int hardDrones = 0; foreach (var q in hard.Queue) if ((q & 0x3F) == 0) hardDrones++;
            Assert.AreEqual(HlTune.LibCount(hardDrones) / 2, drones, "half the drones");
            Assert.AreEqual(r.Queue.Count + (FlTune.Wave3TickPacks - 1) * pack, r.WaveQuota, "the kill count holds every pack");
            var inp = new PilotInput[1]; var landedAt = new List<float>();
            for (int t = 0; t < (int)((FlTune.Wave3PackGap * (FlTune.Wave3TickPacks - 1) + 4f) * 60); t++)
            {
                r.Step(inp);
                foreach (var e in r.Events) if (e.Type == HlEv.EnemySpawn && e.B == (int)EnemyKind.Tick) landedAt.Add(r.WaveT);
                r.Events.Clear();
            }
            Assert.AreEqual(pack * FlTune.Wave3TickPacks, landedAt.Count, "every pack landed");
            Assert.AreEqual(0, r.FlPacksLeft);
            Assert.GreaterOrEqual(landedAt[pack], FlTune.Wave3PackGap - 0.05f, "the second pack waits its gap");
            Assert.GreaterOrEqual(landedAt[2 * pack], 2 * FlTune.Wave3PackGap - 0.05f, "and the third its own");
            Assert.AreEqual(0, hard.FlPacksLeft, "a plain Liberation's wave 3 is as it was");
        }
    }
}
