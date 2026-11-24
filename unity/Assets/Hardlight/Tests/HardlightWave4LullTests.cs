using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D155: wave 4 is a fixed roster that lands in three groups with a lull between; only the wave's own units hold it open; a pack calls
    // at most twice a wave; Crackdown holds two patrol units before the Uplink lights. One rule per test.
    public class HardlightWave4LullTests
    {
        const int Hz = FixedClock.Hz;

        static Raid Wave4(int seed = HlTune.Seed)
        {
            var r = new Raid(seed, 1, true, seed, null, null, 1);
            r.Dev.God = true;
            r.DevSpliceRelays(); r.DevJumpWave(4); r.Events.Clear();
            return r;
        }

        static void Step(Raid r, int ticks, List<HlEvent> ev = null)
        {
            var inp = new PilotInput[r.Mechs.Count];
            for (int t = 0; t < ticks && r.State == RaidState.Playing; t++) { r.Step(inp); if (ev != null) ev.AddRange(r.Events); r.Events.Clear(); }
        }

        static int WaveAlive(Raid r) { int n = 0; foreach (var e in r.Enemies) if (Raid.isWaveUnit(e)) n++; return n; }

        sealed class Play
        {
            public readonly List<List<EnemyKind>> Groups = new List<List<EnemyKind>>();
            public readonly List<int> FirstLand = new List<int>(), Killed = new List<int>(), Left = new List<int>();
        }

        // Plays wave 4 to its clear: each group is killed the tick it has fully landed.
        static Play PlayOut(Raid r)
        {
            var p = new Play(); var seen = new HashSet<int>(); List<EnemyKind> cur = null;
            for (int t = 0; t < 600 * Hz && r.Phase == ExtractPhase.Waves; t++)
            {
                Step(r, 1);
                foreach (var e in r.Enemies)
                    if (Raid.isWaveUnit(e) && seen.Add(e.Id))
                    {
                        if (cur == null) { cur = new List<EnemyKind>(); p.Groups.Add(cur); p.FirstLand.Add(r.Tick); }
                        cur.Add(e.Kind);
                    }
                p.Left.Add(HudText.Left(r));
                if (r.Queue.Count == 0 && WaveAlive(r) > 0) { p.Killed.Add(r.Tick); r.DevKillAll(); cur = null; }
            }
            return p;
        }

        [Test]
        public void Wave4_LandsItsWholeRoster_InThreeGroups_InOrder()
        {
            RaidFixtures.WithBulwarks(() => {   // GDD-D190: Bulwarks off in missions; the group order runs with the switch on
            var r = Wave4();
            int total = r.Unlanded;
            var p = PlayOut(r);
            Assert.AreEqual(3, p.Groups.Count, "three groups");
            int n = 0; foreach (var g in p.Groups) n += g.Count;
            Assert.AreEqual(total, n, "the total never changes");
            Assert.IsFalse(p.Groups[0].Contains(EnemyKind.Bulwark) || p.Groups[0].Contains(EnemyKind.Sniper) || p.Groups[0].Contains(EnemyKind.Tick));
            Assert.IsTrue(p.Groups[0].Contains(EnemyKind.Walker) && p.Groups[0].Contains(EnemyKind.Drone), "Elites, walkers and half the drones first");
            Assert.IsFalse(p.Groups[1].Contains(EnemyKind.Walker) || p.Groups[1].Contains(EnemyKind.Tick));
            Assert.IsTrue(p.Groups[1].Contains(EnemyKind.Bulwark) || p.Groups[1].Contains(EnemyKind.Sniper), "Bulwarks, snipers and the other drones second");
            foreach (var k in p.Groups[2]) Assert.AreEqual(EnemyKind.Tick, k, "the tick pack last");
            Assert.AreEqual(ExtractPhase.Approach, r.Phase, "wave 4's clear lights the point");
            });
        }

        [Test]
        public void TheNextGroup_WaitsTheLull_AfterTheLastUnitIsDown()
        {
            var r = Wave4();
            var p = PlayOut(r);
            for (int g = 1; g < p.Groups.Count; g++)
            {
                float gap = (p.FirstLand[g] - p.Killed[g - 1]) / (float)Hz;
                Assert.GreaterOrEqual(gap, HlTune.Wave4Lull - 0.1f, "no sooner than the lull");
                Assert.LessOrEqual(gap, HlTune.Wave4Lull + 1.5f, "and not much later");
            }
        }

        [Test]
        public void ACalledDrone_AndAResponseDrone_NeitherHoldWave4_NorGetMarked()
        {
            var r = Wave4(); r.Dev.Freeze = true;
            r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            var a = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 20, r.Mechs[0].Z); a.Called = true;
            var b = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X - 20, r.Mechs[0].Z); b.RespOf = 0;
            var ev = new List<HlEvent>();
            Step(r, 3, ev);
            Assert.IsTrue(a.Alive && b.Alive);
            Assert.IsFalse(a.Marked || b.Marked, "never marked as the wave's last");
            int cleared = 0; foreach (var e in ev) if (e.Type == HlEv.WaveCleared) cleared++;
            Assert.AreEqual(1, cleared, "wave 4 cleared with both still hunting");
            Assert.AreEqual(0, HudText.Left(r));
        }

        const float RoofX = 292, RoofZ = 80;

        // The designed shape of the pack-call fixture as pure map queries: a flat roof over 12 m up under the mech, open street (air to 12 m, floor 1.5 m or less) 8 m south of it
        // and 16 m west of that, where the walkers stand. A map change that moves it fails here.
        [Test]
        public void TheFixtureShapeStandsOnTheMap()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            float roof = r.FloorAt(RoofX, RoofZ, HlTune.MechRadius, 60); Assert.Greater(roof, 12f, "a roof over 12 m up");
            for (int a = -3; a <= 3; a += 3) for (int c = -3; c <= 3; c += 3) Assert.AreEqual(roof, r.FloorAt(RoofX + a, RoofZ + c, HlTune.MechRadius, 60), 0.5f, "a flat roof under the mech");
            foreach (var x in new[] { RoofX, RoofX - 16 })
            {
                for (int y = 1; y <= 12; y++) Assert.IsFalse(r.District.Solid((int)x, y, (int)(RoofZ + 8)), $"street air at {x},{RoofZ + 8},{y}");
                Assert.LessOrEqual(r.FloorAt(x, RoofZ + 8, HlTune.MechRadius, 60), 1.5f, "street floor");
            }
        }

        [Test]
        public void APack_CallsAtMostTwice_AWave()
        {
            // A mech up out of reach on a roof with a lurking pack, its called drones shot down as they land.
            // Moved 2026-11-24 (S6b walled lanes): the roof at (120, 50) is 11 m now. The fixture's designed shape: a flat roof over 12 m up with open street 8 m south of it and
            // 16 m west of that. Found once by a map-query scan (nearest first, no behaviour run): the flat 16 m roof at (292, 80) with the street at z 88; the shape check below holds it.
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.Dev.God = true; r.WavesOn = false;
            var m = r.Mechs[0];
            m.X = RoofX; m.Z = RoofZ; m.Y = r.FloorAt(RoofX, RoofZ, HlTune.MechRadius, 60); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            Assert.Greater(m.Y, 12f, "up on a roof");
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            r.SpawnAt(EnemyKind.Walker, false, RoofX, RoofZ + 8); r.SpawnAt(EnemyKind.Walker, false, RoofX - 16, RoofZ + 8);
            int calls = 0;
            for (int t = 0; t < 90 * Hz; t++)
            {
                m.CampN = 0; m.CampT = 0;
                r.Step(new[] { PilotInput.Make(0, 0, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, 0) });
                foreach (var e in r.Events) if (e.Type == HlEv.BossCall && e.X2 == 2f) calls++;
                r.Events.Clear();
                foreach (var d in r.Enemies) if (d.PackOf != 0) d.Alive = false;
            }
            Assert.AreEqual(HlTune.PackCallsPerWave, calls, "two calls, then no more while the mech stays up");
            Assert.AreEqual(HlTune.PackCallsPerWave, m.PackCalls);
        }

        [Test]
        public void Crackdown_HoldsTwoPatrolUnits_UntilTheUplinkLights_ThenTheTable()
        {
            var r = Wave4();
            r.Queue.Clear(); r.Held.Clear(); r.ClearEnemies();
            var hold = r.SpawnAt(EnemyKind.Drone, false, r.Mechs[0].X + 30, r.Mechs[0].Z); hold.Hp = hold.MaxHp = 1e9f;   // a wave unit that keeps wave 4 open
            r.CrackdownNoise(HlTune.CrackTierAt(HlTune.CrackTableTop));   // GDD-D158: the table's top row (the meter has no top; past it only the stat scale grows)
            int most = 0;
            for (int s = 0; s < 120; s++)
            {
                Step(r, Hz); hold.Alive = true;
                int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) n++;
                most = System.Math.Max(most, n);
                Assert.AreEqual(ExtractPhase.Waves, r.Phase);
            }
            Assert.Greater(most, 0, "patrols came");
            Assert.LessOrEqual(most, HlTune.CrackWaveCap);
            hold.Alive = false; hold.Hp = 0;
            Step(r, 3);
            Assert.AreNotEqual(ExtractPhase.Waves, r.Phase, "the point is lit");
            most = 0;
            for (int s = 0; s < 120; s++)
            {
                Step(r, Hz);
                int n = 0; foreach (var e in r.Enemies) if (e.Alive && e.Crack) n++;
                most = System.Math.Max(most, n);
            }
            Assert.Greater(most, HlTune.CrackWaveCap, "the full table applies from the clear");
        }

        [Test]
        public void TheHudLeftCount_FallsToZeroAtTheClear_AndNeverRises()
        {
            var r = Wave4();
            int start = HudText.Left(r);
            Assert.AreEqual(r.Unlanded, start);
            var p = PlayOut(r);
            for (int i = 1; i < p.Left.Count; i++) Assert.LessOrEqual(p.Left[i], p.Left[i - 1], "never rises (tick " + i + ")");
            Assert.AreEqual(0, HudText.Left(r));
        }

        [Test]
        public void Wave4_SameSeed_SameHash_Twice()
        {
            ulong Run()
            {
                var r = Wave4(7);
                Step(r, 40 * Hz);
                return r.StateHash();
            }
            Assert.AreEqual(Run(), Run());
        }
    }
}
