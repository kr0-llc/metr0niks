using System;
using System.Collections.Generic;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // TDD-D35 (Proposed): the spatial grid in Raid.Separate gives the brute force's positions to the bit. The brute force
    // (Raid.SeparateBrute) is the oracle. Two raids built the same way run side by side, one on each pass, and must agree on
    // every enemy's X and Z (bit for bit) and on StateHash after every tick. The grid fails this only if it skips a pair the
    // brute force pushes or visits pairs in another order, so the mobs are dense on purpose: piles on one spot, clumps, and
    // ticks around the mech so some latch.
    public class HardlightSeparateGridTests
    {
        static int Bits(float v) => BitConverter.SingleToInt32Bits(v);

        // ---- one pass, called directly: piles that the first push spreads across several cells

        // Every kind in piles on single spots and in a tight box, some on the mech: one boss, Bulwarks, walkers (a third Elite),
        // drones, ticks (two latched, two climbing: both are skipped as a pair) and snipers (held still). All landed.
        static Raid Piles()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false);
            var m = r.Mechs[0];
            Raid.Forward(m.Aim, out float fx, out float fz);
            var kinds = new[] { EnemyKind.Walker, EnemyKind.Walker, EnemyKind.Bulwark, EnemyKind.Drone, EnemyKind.Tick, EnemyKind.Walker, EnemyKind.Sniper, EnemyKind.Drone, EnemyKind.Tick };
            var spots = new[] { 0f, 16f, 30f };   // metres ahead of the mech: 0 is on it, so the mech push runs too
            var rng = new Random(7);
            int i = 0;
            foreach (float ahead in spots)
                for (int k = 0; k < 30; k++, i++)
                {
                    var kind = kinds[i % kinds.Length];
                    bool onSpot = k % 3 != 0;   // two in three on the exact spot (the coincident push), the rest in a 4 m box
                    float x = m.X + fx * ahead + (onSpot ? 0f : (float)(rng.NextDouble() * 4 - 2));
                    float z = m.Z + fz * ahead + (onSpot ? 0f : (float)(rng.NextDouble() * 4 - 2));
                    Land(r, r.SpawnAt(kind, kind == EnemyKind.Walker && i % 3 == 0, x, z));
                }
            Land(r, r.SpawnAt(EnemyKind.Boss, false, m.X + fx * 16f, m.Z + fz * 16f));
            int ticks = 0;
            foreach (var e in r.Enemies)
            {
                if (e.Kind != EnemyKind.Tick) continue;
                if (ticks == 0 || ticks == 1) e.Latch = 0;
                if (ticks == 2 || ticks == 3) e.Climbing = true;
                ticks++;
            }
            return r;
        }

        static void Land(Raid r, Enemy e) { e.Dropping = false; e.Y = r.FloorAt(e.X, e.Z, e.R, e.Y); e.Vy = 0; }

        [Test]
        public void OnePassOnPilesMatchesTheBruteForceBitForBit()
        {
            Raid brute = Piles(), grid = Piles();
            grid.SeparateGridMin = 0;   // the grid even for a small mob
            Assert.AreEqual(brute.StateHash(), grid.StateHash(), "the two raids start the same");
            for (int pass = 1; pass <= 40; pass++)
            {
                brute.SeparateBrute();
                grid.Separate();
                AssertSame(brute, grid, $"pass {pass}");
                Assert.AreEqual(brute.StateHash(), grid.StateHash(), $"StateHash after pass {pass}");
            }
            Assert.AreEqual(40, grid.SeparateGridPasses, "every pass ran on the grid");
            // the two steps the proof leans on both happened: a pushed body changed cell, and a's own move made it gather again
            Assert.Greater(grid.sepGrid.Rebuckets, 0, "a pushed body changed cell mid-pass");
            Assert.Greater(grid.sepGrid.Regathers, 0, "a moved out of its cell mid-pass and gathered again");
        }

        [Test]
        public void TooFewEnemiesRunTheBruteForce()
        {
            var r = new Raid(HlTune.Seed, 1, waves: false);
            var m = r.Mechs[0];
            for (int i = 0; i < 5; i++) Land(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 20f, m.Z + i));
            r.Separate();
            Assert.AreEqual(0, r.SeparateGridPasses, "under SeparateGridMin the brute force runs");
        }

        // A position or radius the cell maths cannot vouch for (not a number, |x| or |z| from 16,384 m, R above 16 m or below 0) runs the brute force.
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void APositionOrRadiusOutOfRangeRunsTheBruteForce(int which)
        {
            var r = new Raid(HlTune.Seed, 1, waves: false);
            r.SeparateGridMin = 0;
            var m = r.Mechs[0];
            for (int i = 0; i < 30; i++) Land(r, r.SpawnAt(EnemyKind.Walker, false, m.X + 20f + (i % 6) * 3f, m.Z + (i / 6) * 3f));
            r.Separate();
            Assert.AreEqual(1, r.SeparateGridPasses, "in range, the grid runs");
            var e = r.Enemies[7];
            switch (which)
            {
                case 0: e.X = float.NaN; break;
                case 1: e.Z = 16384f; break;
                case 2: e.X = -20000f; break;
                case 3: e.R = 16.5f; break;
                default: e.R = -1f; break;
            }
            r.Separate();
            Assert.AreEqual(1, r.SeparateGridPasses, "out of range, the brute force runs");
        }

        // ---- whole raids in lockstep: 400 mobs on level 3 with the autopilot, waves on

        // n mobs 15 m to 60 m ahead of a godded mech: one boss, 5% Bulwarks, 35% walkers (a third Elite), 25% drones, 25% ticks
        // (a quarter of them on a ring 7 m to 12 m round the mech, to latch), 10% snipers, shuffled so the kinds interleave in the
        // list. One in eight lands on the spot of the one before. Built only from seed, so two calls give the same raid.
        static Raid Mob(int seed, int n)
        {
            var r = new Raid(seed, 1, true, 4242, null, null, 3);
            r.Dev.God = true;
            var m = r.Mechs[0];
            Raid.Forward(m.Aim, out float fx, out float fz);
            var rng = new Random(seed);
            var kinds = new List<EnemyKind> { EnemyKind.Boss };
            Add(kinds, EnemyKind.Bulwark, n * 5 / 100); Add(kinds, EnemyKind.Walker, n * 35 / 100); Add(kinds, EnemyKind.Drone, n * 25 / 100);
            Add(kinds, EnemyKind.Sniper, n * 10 / 100); Add(kinds, EnemyKind.Tick, n - kinds.Count);
            for (int i = kinds.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = kinds[i]; kinds[i] = kinds[j]; kinds[j] = t; }
            float px = m.X + fx * 30f, pz = m.Z + fz * 30f;
            for (int i = 0; i < kinds.Count; i++)
            {
                var kind = kinds[i];
                float x, z;
                if (rng.Next(8) == 0) { x = px; z = pz; }
                else if (kind == EnemyKind.Tick && rng.Next(4) == 0)
                {
                    double a = rng.NextDouble() * Math.PI * 2, d = 7 + rng.NextDouble() * 5;
                    x = m.X + (float)(Math.Sin(a) * d); z = m.Z + (float)(Math.Cos(a) * d);
                }
                else
                {
                    int c = rng.Next(6);
                    float ahead = 15f + c * 9f, side = (c % 3 - 1) * 14f;
                    x = m.X + fx * ahead + fz * side + (float)(rng.NextDouble() * 10 - 5);
                    z = m.Z + fz * ahead - fx * side + (float)(rng.NextDouble() * 10 - 5);
                }
                r.SpawnAt(kind, kind == EnemyKind.Walker && i % 3 == 0, x, z);
                px = x; pz = z;
            }
            return r;
        }

        static void Add(List<EnemyKind> l, EnemyKind k, int n) { for (int i = 0; i < n; i++) l.Add(k); }

        static void AssertSame(Raid brute, Raid grid, string when)
        {
            if (brute.Enemies.Count != grid.Enemies.Count) Assert.Fail($"{when}: {brute.Enemies.Count} enemies on the brute force, {grid.Enemies.Count} on the grid");
            for (int k = 0; k < brute.Enemies.Count; k++)
            {
                Enemy a = brute.Enemies[k], b = grid.Enemies[k];
                if (a.Id != b.Id || Bits(a.X) != Bits(b.X) || Bits(a.Z) != Bits(b.Z))
                    Assert.Fail($"{when}: enemy {k} (id {a.Id}/{b.Id}, {a.Kind}) brute ({a.X:R}, {a.Z:R}) grid ({b.X:R}, {b.Z:R})");
            }
        }

        // Runs both raids ticks ticks; returns what the grid raid met, and how many enemy-ticks a tick rode a mech.
        static string Lockstep(int seed, int mobs, int ticks, out int latched)
        {
            Raid brute = Mob(seed, mobs), grid = Mob(seed, mobs);
            Assert.AreEqual(brute.StateHash(), grid.StateHash(), $"seed {seed}: the two raids start the same");
            brute.SeparateBruteOnly = true;   // the oracle
            HlAutopilot apB = new HlAutopilot(0), apG = new HlAutopilot(0);
            PilotInput[] fB = new PilotInput[1], fG = new PilotInput[1];
            latched = 0; int climbing = 0, boss = 0, bulwark = 0, elite = 0, sniper = 0, most = 0;
            for (int t = 1; t <= ticks; t++)
            {
                fB[0] = apB.Next(brute); brute.Step(fB); brute.Events.Clear();
                fG[0] = apG.Next(grid); grid.Step(fG); grid.Events.Clear();
                AssertSame(brute, grid, $"seed {seed} tick {t}");
                if (brute.StateHash() != grid.StateHash()) Assert.Fail($"seed {seed} tick {t}: StateHash differs");
                most = Math.Max(most, grid.Enemies.Count);
                foreach (var e in grid.Enemies)
                {
                    if (!e.Alive || e.Dropping) continue;
                    if (e.Latch >= 0) latched++;
                    if (e.Climbing) climbing++;
                    if (e.Kind == EnemyKind.Boss) boss++;
                    if (e.Kind == EnemyKind.Bulwark) bulwark++;
                    if (e.Kind == EnemyKind.Sniper) sniper++;
                    if (e.Elite) elite++;
                }
            }
            Assert.AreEqual(0, brute.SeparateGridPasses, $"seed {seed}: the oracle never ran the grid");
            Assert.Greater(grid.SeparateGridPasses, ticks / 2, $"seed {seed}: the grid ran");
            Assert.Greater(boss, 0, $"seed {seed}: a landed boss"); Assert.Greater(bulwark, 0, $"seed {seed}: a landed Bulwark");
            Assert.Greater(elite, 0, $"seed {seed}: a landed Elite"); Assert.Greater(sniper, 0, $"seed {seed}: a landed sniper");
            return $"seed {seed}: {ticks} ticks, up to {most} enemies, {grid.SeparateGridPasses} grid passes, {grid.sepGrid.Rebuckets} re-buckets, {grid.sepGrid.Regathers} re-gathers; enemy-ticks latched {latched}, climbing {climbing}, boss {boss}, Bulwark {bulwark}, Elite {elite}, sniper {sniper}";
        }

        [Test]
        public void FourHundredMobsMatchTheBruteForceEveryTick_ThreeSeeds()
        {
            int latchedSeeds = 0; var log = new System.Text.StringBuilder();
            foreach (int seed in new[] { 1, 2, 3 })
            {
                log.AppendLine(Lockstep(seed, 400, 600, out int latched));
                if (latched > 0) latchedSeeds++;
            }
            Assert.Greater(latchedSeeds, 0, "a tick latched in at least one run (a latched tick is skipped as a pair)\n" + log);
            Assert.Pass(log.ToString());
        }

        [Explicit("the full proof: 20 seeds x 3,600 ticks x 400 mobs, several minutes")]
        [Test]
        public void FourHundredMobsMatchTheBruteForceEveryTick_TwentySeeds()
        {
            var log = new System.Text.StringBuilder();
            for (int seed = 1; seed <= 20; seed++) log.AppendLine(Lockstep(seed, 400, 3600, out _));
            UnityEngine.Debug.Log("[SeparateGrid]\n" + log);
            Assert.Pass(log.ToString());
        }
    }
}
