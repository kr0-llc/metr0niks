using System;
using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D244 (Accepted, kr0 2026-12-01): the Swarm vow, Risk of Rain 2's Artifact of Swarms. Twice the drones and tick drones of Liberation waves,
    // splice responses and the Uplink stream, each at half max health; the caps count a swarm unit as half, the hunter cap counts bodies; a stream
    // swarm unit pays half scrap and every swarm unit half Bandwidth (build defaults, exploit-hunter 2026-12-01). Engine-free, one rule per test.
    public class HardlightSwarmVowTests
    {
        const int Hz = FixedClock.Hz;
        const byte GodFreeze = DevOps.Set | DevOps.God | DevOps.Freeze;
        static readonly RulesProfile Swarm = Vows.Apply(RulesProfile.Default, 1 << 5);

        static Raid Lib(RulesProfile rules, int seed = 77)
        {
            var r = new Raid(RaidSpec.Liberation(1), seed, 1, rules: rules);
            r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static Raid Uplink(RulesProfile rules) => new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1, null, rules);

        static List<HlEvent> Run(Raid r, int ticks)
        {
            var ev = new List<HlEvent>();
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) inp[i] = RaidFixtures.Idle(r.Mechs[i]);
                inp[0] = inp[0].WithDev(GodFreeze, 0, 0);
                r.Step(inp); ev.AddRange(r.Events); r.Events.Clear();
            }
            return ev;
        }

        static int Codes(Raid r, byte code)
        {
            int n = 0;
            foreach (var k in r.Queue) if (k == code) n++;
            foreach (var k in r.Held) if (k == code) n++;
            return n;
        }

        // ---- the counts

        [Test] public void ALiberationWave_DoublesItsDronesAndTicks()
        {
            var lib = Swarm.ForLiberation();
            for (int n = 1; n <= RulesProfile.LibWaves; n++)
            {
                WaveTable.Counts(lib, n, 1, null, false, out int d0, out int w0, out _);
                WaveTable.Counts(lib, n, 1, null, true, out int d1, out int w1, out _);
                WaveTable.Roster(lib, n, 1, false, out _, out int t0, out _);
                WaveTable.Roster(lib, n, 1, true, out _, out int t1, out _);
                Assert.AreEqual(2 * d0, d1, "drones, wave " + n); Assert.AreEqual(2 * t0, t1, "ticks, wave " + n); Assert.AreEqual(w0, w1, "walkers stay");
            }
        }

        [Test] public void TheWaveDroneCap_CountsASwarmUnitAsHalf()
        {
            var tight = Swarm.With(p => p.DroneCap = 3).ForLiberation();
            WaveTable.Counts(tight, 1, 1, null, true, out int d, out _, out _);
            Assert.AreEqual(6, d, "4 drones capped at 3, then doubled: the cap is not eaten by the doubling");
        }

        [Test] public void TheWaveTickCap_CountsASwarmUnitAsHalf()
        {
            var tight = Swarm.With(p => p.TickCap = 1).ForLiberation();
            WaveTable.Roster(tight, 3, 1, true, out _, out int t, out _);
            Assert.AreEqual(2, t);
        }

        [Test] public void WithoutTheVow_NothingDoubles()
        {
            var r = Lib(RulesProfile.Default); r.DevLibJump(1);
            Assert.AreEqual(4, Codes(r, 0)); Assert.AreEqual(0, Codes(r, (byte)(0 | Raid.SwarmBit)));
        }

        // ---- the landing

        [Test] public void LiberationWave1_UnderTheVow_Lands8SwarmDrones_AtHalfHealth()
        {
            var plain = Lib(RulesProfile.Default); plain.DevLibJump(1); Run(plain, 20 * Hz);
            var r = Lib(Swarm); r.DevLibJump(1);
            Assert.AreEqual(8, Codes(r, (byte)(0 | Raid.SwarmBit)), "8 swarm drone codes queued");
            Run(r, 20 * Hz);
            float full = 0; foreach (var e in plain.Enemies) if (e.Kind == EnemyKind.Drone) { full = e.MaxHp; break; }
            Assert.Greater(full, 0f);
            int n = 0;
            foreach (var e in r.Enemies)
            {
                if (e.Kind != EnemyKind.Drone) continue;
                n++; Assert.IsTrue(e.SwarmUnit); Assert.AreEqual(full * 0.5f, e.MaxHp, 1e-3f, "half max health");
            }
            Assert.AreEqual(8, n);
        }

        [Test] public void ASpliceResponse_UnderTheVow_DoublesItsDronesAndTicks()
        {
            var plain = Uplink(RulesProfile.Default); plain.DevJumpWave(2);
            var r = Uplink(Swarm); r.DevJumpWave(2);
            Assert.AreEqual(2 * Codes(plain, 0), Codes(r, (byte)(0 | Raid.SwarmBit)), "drones");
            Assert.AreEqual(2 * Codes(plain, 4), Codes(r, (byte)(4 | Raid.SwarmBit)), "ticks");
            Assert.AreEqual(0, Codes(r, 0)); Assert.AreEqual(0, Codes(r, 4));
        }

        [Test] public void TheBossStagesAdds_AreNotDoubled()
        {
            var plain = Uplink(RulesProfile.Default); plain.DevJumpWave(5);
            var r = Uplink(Swarm); r.DevJumpWave(5);
            CollectionAssert.AreEqual(plain.Queue, r.Queue); CollectionAssert.AreEqual(plain.Held, r.Held);
        }

        // ---- the Uplink stream

        [Test] public void TheAlert1Opener_UnderTheVow_Lands4SwarmDrones()
        {
            var r = Uplink(Swarm);
            var ev = Run(r, (int)(DirTune.FirstA1 * Hz) + 2);
            var g = ev.Find(e => e.Type == HlEv.StreamGroup);
            Assert.AreEqual(HlEv.StreamGroup, g.Type); Assert.AreEqual(4, g.B);
            int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Stream != 0) { n++; Assert.IsTrue(e.SwarmUnit); Assert.AreEqual(EnemyKind.Drone, e.Kind); }
            Assert.AreEqual(4, n);
        }

        [Test] public void TheStreamAliveCap_CountsASwarmUnitAsHalf()
        {
            var r = Uplink(Swarm);
            Run(r, (int)(DirTune.FirstA1 * Hz) + 2);
            var m = r.Mechs[0];
            Assert.AreEqual(2, r.StreamLoad(m), "4 swarm drones load 2");
        }

        [Test] public void TheHunterCap_CountsBodies()
        {
            var r = Uplink(Swarm);
            Run(r, (int)(DirTune.FirstA1 * Hz) + 2);
            var m = r.Mechs[0];
            Assert.AreEqual(4, r.Hunters(m), "the 4 opener drones are 4 hunters");
        }

        // ---- pay and Bandwidth (build defaults)

        [Test] public void AStreamSwarmUnit_PaysHalfScrap_AWaveOrResponseOne_PaysFull()
        {
            Assert.AreEqual(0.5f, Raid.SwarmScrapMul(new Enemy { SwarmUnit = true, Stream = 1 }, Swarm));
            Assert.AreEqual(1f, Raid.SwarmScrapMul(new Enemy { SwarmUnit = true, Stream = 0 }, Swarm), "a wave or response swarm unit");
            Assert.AreEqual(1f, Raid.SwarmScrapMul(new Enemy { SwarmUnit = false, Stream = 1 }, Swarm), "a plain stream unit");
        }

        [Test] public void ASwarmUnit_PaysHalfItsBandwidth()
        {
            Assert.AreEqual(0.5f, Raid.SwarmBandwidthMul(new Enemy { SwarmUnit = true }, Swarm));
            Assert.AreEqual(1f, Raid.SwarmBandwidthMul(new Enemy { SwarmUnit = false }, Swarm));
        }

        [Test] public void AKilledSwarmWaveDrone_PaysHalfADronesBandwidth()
        {
            var r = Lib(Swarm); r.DevLibJump(1); Run(r, 20 * Hz);
            Enemy d = null; foreach (var e in r.Enemies) if (e.Alive && e.Kind == EnemyKind.Drone && !e.Dropping) { d = e; break; }
            Assert.IsNotNull(d);
            var m = r.Mechs[0]; float before = m.Bw.Value; d.LastBy = 0; r.DevKill(d);
            Assert.AreEqual(HlTune.BwDrone * 0.5f * m.Bw.Gain, m.Bw.Value - before, 1e-3f);
        }

        // ---- determinism

        [Test] public void ASwarmRaid_HashesTheSameTwice_AndUnlikeAPlainOne()
        {
            var a = Lib(Swarm); var b = Lib(Swarm); var c = Lib(RulesProfile.Default);
            foreach (var r in new[] { a, b, c }) { r.DevLibJump(1); Run(r, 10 * Hz); }
            Assert.AreEqual(a.StateHash(), b.StateHash());
            Assert.AreNotEqual(a.StateHash(), c.StateHash());
        }
    }
}
