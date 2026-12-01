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

        static List<HlEvent> Run(Raid r, int ticks, byte dev = GodFreeze)
        {
            var ev = new List<HlEvent>();
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++)
            {
                var inp = new PilotInput[r.Mechs.Count];
                for (int i = 0; i < inp.Length; i++) inp[i] = RaidFixtures.Idle(r.Mechs[i]);
                inp[0] = inp[0].WithDev(dev, 0, 0);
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

        [Test] public void AStreamSwarmUnit_PaysHalfItsCubesRoundedUp_AWaveOrResponseOne_PaysFull()
        {
            var st = new Enemy { SwarmUnit = true, Stream = 1 };
            int[] cubes = { 0, 1, 2, 3, 4, 5 }, half = { 0, 1, 1, 2, 2, 3 };
            for (int i = 0; i < cubes.Length; i++) Assert.AreEqual(half[i], Raid.SwarmStreamCubes(st, Swarm, cubes[i]), cubes[i] + " cubes");
            Assert.AreEqual(4, Raid.SwarmStreamCubes(new Enemy { SwarmUnit = true, Stream = 0 }, Swarm, 4), "a wave or response swarm unit");
            Assert.AreEqual(4, Raid.SwarmStreamCubes(new Enemy { SwarmUnit = false, Stream = 1 }, Swarm, 4), "a plain stream unit");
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

        // ---- review 2026-12-01 fix pass

        // MF-2: the SwarmUnit flag alone moves the hash (nothing else differs)
        [Test] public void TheSwarmUnitFlag_AloneMovesTheStateHash()
        {
            var r = Lib(Swarm); r.DevLibJump(1); Run(r, 20 * Hz);
            Enemy d = null; foreach (var e in r.Enemies) if (e.Alive && e.SwarmUnit) { d = e; break; }
            Assert.IsNotNull(d);
            ulong with = r.StateHash();
            d.SwarmUnit = false; ulong without = r.StateHash();
            d.SwarmUnit = true;
            Assert.AreNotEqual(with, without);
            Assert.AreEqual(with, r.StateHash(), "the flag back, the hash back");
        }

        // Twin raids, the same draws: in the second the unit loses its swarm flag just before the kill. Returns the cubes each kill paid.
        static void TwinKill(Func<Raid> make, Func<Enemy, bool> pick, int ticks, int setCombo, out int swarmPaid, out int plainPaid, out int combo)
        {
            var a = make(); var b = make();
            Run(a, ticks); Run(b, ticks);
            Assert.AreEqual(a.StateHash(), b.StateHash(), "twins");
            Enemy ea = null, eb = null;
            foreach (var e in a.Enemies) if (e.Alive && !e.Dropping && pick(e)) { ea = e; break; }
            Assert.IsNotNull(ea, "a unit to kill");
            foreach (var e in b.Enemies) if (e.Id == ea.Id) eb = e;
            ea.LastBy = 0; eb.LastBy = 0; eb.SwarmUnit = false;
            if (setCombo > 0) { a.Mechs[0].Combo = setCombo; b.Mechs[0].Combo = setCombo; }
            a.Events.Clear(); b.Events.Clear();
            a.DevKill(ea); b.DevKill(eb);
            swarmPaid = (int)a.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == ea.Id).V;
            plainPaid = (int)b.Events.Find(e => e.Type == HlEv.EnemyKilled && e.A == eb.Id).V;
            combo = a.Mechs[0].Combo;
        }

        // MF-3 (build default kr0 can change, coordinator 2026-12-01): a stream swarm drone pays a clean half of a normal stream drone at every
        // combo, rounded up. A stream drone rolls 3 to 5 cubes x 0.5 (normal kill) x 0.5 (trickle), 1 cube at combo 1; so does its swarm twin.
        [Test] public void AStreamSwarmDrone_PaysHalfANormalOne_RoundedUp_AtCombo1()
        {
            TwinKill(() => Uplink(Swarm), e => e.Stream != 0 && e.SwarmUnit, (int)(DirTune.FirstA1 * Hz) + 4 * Hz, 1, out int sw, out int pl, out int combo);
            Assert.AreEqual(1, combo); Assert.AreEqual(1, pl, "the same unit unflagged pays the plain stream cube");
            Assert.AreEqual((pl + 1) / 2, sw); Assert.AreEqual(1, sw);
        }

        [Test] public void AStreamSwarmDrone_PaysHalfANormalOne_RoundedUp_AtCombo4()
        {
            TwinKill(() => Uplink(Swarm), e => e.Stream != 0 && e.SwarmUnit, (int)(DirTune.FirstA1 * Hz) + 4 * Hz, 4, out int sw, out int pl, out int combo);
            Assert.AreEqual(4, combo); Assert.Greater(pl, 0);
            Assert.AreEqual((pl + 1) / 2, sw);
        }

        // MF-3: a Liberation wave's swarm drone pays full (the same cubes as the same unit unflagged)
        [Test] public void AWaveSwarmDrone_PaysFull()
        {
            TwinKill(() => { var r = Lib(Swarm); r.DevLibJump(1); return r; }, e => e.Kind == EnemyKind.Drone && e.SwarmUnit, 20 * Hz, 0, out int sw, out int pl, out _);
            Assert.Greater(pl, 0); Assert.AreEqual(pl, sw);
        }

        // MF-4: with an odd hunter room (3) a drone card lands at most 3 bodies and is paid by cards: ceil(bodies / 2)
        [Test] public void AnOddHunterRoom_ClipsADroneCard_AndPaysByCards()
        {
            var r = Uplink(Swarm);
            Run(r, (int)(DirTune.FirstA1 * Hz) + 2);
            var m = r.Mechs[0];
            var opener = new List<Enemy>(); foreach (var e in r.Enemies) if (e.Alive && e.Stream != 0) opener.Add(e);
            Assert.AreEqual(4, opener.Count);
            r.DevKill(opener[0]); r.DevKill(opener[1]);
            int room = r.HunterRoom(m);
            Assert.AreEqual(3, room, "cap 5 less 2 standing");
            double spent = r.StreamSpent;
            HlEvent g = default; bool found = false;
            for (int t = 0; t < 40 * Hz && !found; t++)
            {
                var ev = Run(r, 1);
                foreach (var e in ev) if (e.Type == HlEv.StreamGroup) { g = e; found = true; }
            }
            Assert.IsTrue(found, "a group landed");
            Assert.AreEqual((int)EnemyKind.Drone, g.A);
            Assert.LessOrEqual(g.B, room, "never past the hunter room in bodies");
            Assert.AreEqual((g.B + 1) / 2 * DirTune.DroneCost, r.StreamSpent - spent, 1e-6, "paid by cards: ceil(bodies / 2)");
            Assert.LessOrEqual(r.Hunters(m), r.HunterCap);
        }

        // MF-4: through three splices under the vow, a pilot's hunters never pass the hunter cap on any tick
        [Test] public void ThroughThreeSplices_HuntersNeverPassTheCap()
        {
            var r = Uplink(Swarm);
            var m = r.Mechs[0];
            int spliced = 0;
            for (int t = 0; t < 150 * Hz && r.State == RaidState.Playing; t++)
            {
                if (t > 0 && t % (40 * Hz) == 0 && spliced < 3 && spliced < r.Relays.Count) r.DevSpliceRelay(spliced++, 0);
                Run(r, 1);
                int cap = r.HunterCap;
                if (cap != int.MaxValue) Assert.LessOrEqual(r.Hunters(m), cap, "tick " + r.Tick);
            }
            Assert.GreaterOrEqual(spliced, 1);
        }

        // MF-5: from Alert Level tier 6 a Liberation wave's Crackdown extras land plain, never swarm
        [Test] public void Tier6Extras_CarryNoSwarmBit()
        {
            var r = Lib(Swarm); r.DevCrackdown(HlTune.CrackTierAt(6)); r.DevLibJump(1);
            int extra = HlTune.CrackWaveExtra(r.CrackdownScaleTier);
            Assert.Greater(extra, 0);
            Assert.AreEqual(extra, Codes(r, 0) + Codes(r, 1), "the extras are plain codes");
            Assert.AreEqual(8, Codes(r, (byte)(0 | Raid.SwarmBit)), "the wave's own drones still double");
        }

        // MF-5: an Alert Level patrol landed under the vow is no swarm unit and lands at full health
        [Test] public void APatrol_UnderTheVow_IsNoSwarmUnit_AtFullHealth()
        {
            var r = Lib(Swarm); r.Dev.Freeze = false;
            r.DevCrackdown(HlTune.CrackTierAt(3));
            Enemy patrol = null;
            for (int t = 0; t < 120 * Hz && patrol == null; t++)
            {
                Run(r, 1, (byte)(DevOps.Set | DevOps.God));
                foreach (var e in r.Enemies) if (e.Alive && e.Crack) { patrol = e; break; }
            }
            Assert.IsNotNull(patrol, "a patrol landed");
            Assert.IsFalse(patrol.SwarmUnit);
            if (patrol.Kind == EnemyKind.Drone)
                Assert.AreEqual(r.Move.DroneHp * LevelScale.DroneHp(r.Rules, r.LevelNo) * HlTune.CrackHpMul(r.CrackdownScaleTier), patrol.MaxHp, 1e-3f);
        }
    }
}
