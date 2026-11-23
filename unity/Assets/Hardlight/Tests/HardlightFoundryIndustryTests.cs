using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Slice E's industry in the sim and its pure view plan (design/plans/2026-11-22-foundry-industry-e.md s6 items 8 to 10): every walk top
    // stands, nobody is stuck beside or under a piece, the view switch never moves the sim, and IndustryPlan places every mesh it names.
    // Solo raids, scripted frames, one rule per test. The voxel placement is in FoundryIndustryTests.
    public class HardlightFoundryIndustryTests
    {
        const int Seed = 4242;
        static readonly HlMoveTune Move = new HlMoveTune();
        const int Hz = FixedClock.Hz;

        static Raid Solo(int seed) { var r = new Raid(RaidSpec.Convoy(), 77, 1, false, seed); r.Step(null); return r; }
        static FoundryLevel F(Raid r) => r.District.Level.Foundry;

        static void Place(Raid r, Mech m, float x, float z, float fromY)
        {
            m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, Move.MechRadius, fromY); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
        }

        static void Hold(Raid r, float dx, float dz, float secs, Func<bool> done = null)
        {
            for (int t = 0; t < secs * Hz; t++)
            {
                r.Step(new[] { new PilotInput { MoveX = (short)(dx * 256), MoveZ = (short)(dz * 256) } });
                r.Events.Clear();
                if (done != null && done()) break;
            }
        }

        // ---- shapes stand: every S piece's highest box top is the floor a tick's foot finds at its centre (y 1 is the street top)

        [Test]
        public void EverySolidPiecesTopIsStandable_FloorAtItsCentreIsItsTop()
        {
            var r = Solo(Seed); int n = 0;
            foreach (var pc in F(r).Industry)
            {
                if (!pc.Solid) continue;
                int[] top = null; foreach (var b in pc.Boxes) if (top == null || b[4] > top[4]) top = b;
                float x = (top[0] + top[3]) * 0.5f, z = (top[2] + top[5]) * 0.5f;
                if (top[3] - top[0] < 2 || top[5] - top[2] < 2) continue;   // a 1 m post top: no foot fits
                Assert.AreEqual(1f + top[4], r.FloorAt(x, z, HlRoster.TickRadius, 1.5f + top[4]), 1e-3f, $"{pc.Group} {pc.Kind} at {x},{z}");   // from just over it (a transformer stands under a tower deck)
                n++;
            }
            Assert.Greater(n, 45, "walk tops checked (foundry.json holds 49 solid pieces since M4; the generated seed had over 50)");
        }

        // ---- 8. no stuck spots: the mech set 5 m off each side of every S piece walks away from it under held input in 2 s

        [Test, Timeout(3600000)]
        public void TheMechBesideEverySolidPiece_WalksAwayInTwoSeconds()
        {
            int n = 0;
            foreach (int seed in new[] { Seed, 1 })
            {
                var r = Solo(seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f; r.Dev.God = true;
                int i = 0;
                foreach (var pc in F(r).Industry)
                {
                    if (!pc.Solid || pc.Skin) continue;
                    if (pc.Group == "R1" && i++ % 6 != 0) continue;   // the main's modules repeat: every sixth piece
                    var c = pc.Rect;
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        float x = dx > 0 ? c.X1 + 5f : dx < 0 ? c.X0 - 5f : (c.X0 + c.X1) * 0.5f, z = dz > 0 ? c.Z1 + 5f : dz < 0 ? c.Z0 - 5f : (c.Z0 + c.Z1) * 0.5f;
                        if (x < 6 || z < 6 || x > r.District.Level.Grid.W - 6 || z > r.District.Level.Grid.D - 6) continue;
                        if (r.FloorAt(x, z, Move.MechRadius, 2f) != 1f) continue;   // something else stands there
                        if (F(r).Industry.Exists(q => q.Solid && q.Rect.Grow(2).Contains((int)Math.Floor(x), (int)Math.Floor(z)))) continue;   // in or under another piece (the hopper's bin): no spot a mech can be
                        r.ClearEnemies();
                        Place(r, m, x, z, 2f);
                        float x0 = m.X, z0 = m.Z;
                        Hold(r, dx, dz, 2f, () => Math.Abs((m.X - x0) * dx + (m.Z - z0) * dz) > 4f);
                        if (Math.Abs((m.X - x0) * dx + (m.Z - z0) * dz) <= 4f)
                        {
                            Place(r, m, x, z, 2f);   // something beyond blocks this way: then it walks out along the piece
                            Hold(r, dz, dx, 2f, () => Math.Abs((m.X - x0) * dz + (m.Z - z0) * dx) > 4f);
                            if (Math.Abs((m.X - x0) * dz + (m.Z - z0) * dx) <= 4f) { Place(r, m, x, z, 2f); Hold(r, -dz, -dx, 2f, () => Math.Abs((m.X - x0) * dz + (m.Z - z0) * dx) > 4f); }
                            Assert.Greater(Math.Abs(m.X - x0) + Math.Abs(m.Z - z0), 4f, $"seed {seed}: the mech beside {pc.Group} {pc.Kind} {c} at {x},{z} is stuck");
                        }
                        n++;
                    }
                }
            }
            Assert.Greater(n, 100, "spots walked");
        }

        // A tick set in the 2 m gap under the gas main, between two cradles, is out from under the pipe within 1 s (it runs at the mech).
        [Test]
        public void ATickUnderTheGasMain_IsOutWithinASecond()
        {
            var r = Solo(Seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f; r.Dev.God = true;
            var pipes = F(r).Industry.FindAll(pc => pc.Kind == IndustryKind.GiantPipe);
            int n = 0;
            // on foundry.json a cradle can stand at a module joint (a tick set there stands on it, 4 m up): take the first spot along each
            // module, 1 m apart, where the floor under the main is the street
            float SpotX(IndustryPiece pc) { for (float sx = pc.Rect.X0 + 0.5f; sx < pc.Rect.X1; sx += 1f) if (Math.Abs(r.FloorAt(sx, (pc.Rect.Z0 + pc.Rect.Z1) * 0.5f, HlRoster.TickRadius, 2.5f) - 1f) < 1e-3f) return sx; return float.NaN; }
            var onStreet = pipes.FindAll(pc => !float.IsNaN(SpotX(pc)));
            if (onStreet.Count == 0)
            {
                // foundry.json (what op 2 plays): the main stands solid from the street to its top (no 2 m gap under it, unlike FoundryGen's
                // main), so no tick can be set under it and none can be stuck there: every module's column is solid from y 1 to 5
                foreach (var pc in pipes)
                {
                    int cx = pc.Rect.X0 + 3, cz = (pc.Rect.Z0 + pc.Rect.Z1) / 2;
                    for (int y = 1; y <= 5; y++) Assert.IsTrue(r.District.Solid(cx, y, cz), $"{pc.Group} at {cx},{cz}: solid at y {y}, no gap under the main");
                }
                return;
            }
            Assert.GreaterOrEqual(onStreet.Count, 3, "the main has street under it in places");
            foreach (var pc in new[] { onStreet[0], onStreet[onStreet.Count / 2], onStreet[onStreet.Count - 1] })
            {
                float x = SpotX(pc), z = (pc.Rect.Z0 + pc.Rect.Z1) * 0.5f;   // a street spot between two cradles
                r.ClearEnemies();
                Place(r, m, x, pc.Rect.Z0 - 12f, 2f);
                var e = r.SpawnAt(EnemyKind.Tick, false, x, z);
                Assert.AreEqual(1f, r.FloorAt(x, z, HlRoster.TickRadius, 2.5f), 1e-3f, "the tick stands on the street under the pipe");
                int k = 0;
                for (; k < 3 * Hz; k++)
                {
                    r.Step(new[] { new PilotInput() }); r.Events.Clear();
                    if (!e.Alive || e.Z < pc.Rect.Z0 - HlRoster.TickRadius) break;
                }
                if (!e.Alive) continue;
                Assert.Less(e.Z, pc.Rect.Z0 - HlRoster.TickRadius + 1e-3f, $"the tick under the main at {x} came out (now {e.X},{e.Y},{e.Z})");
                Assert.LessOrEqual(k, Hz + Hz / 2, $"the tick under the main at {x} took {k} ticks (1 s is {Hz}, plus its drop)");
                n++;
            }
            Assert.Greater(n, 0, "a tick ran out from under the main");
        }

        // Scrap dropped in the gap under the gas main is picked up by a mech beside the pipe.
        [Test]
        public void ScrapUnderTheGasMain_IsPickedUpFromBesideIt()
        {
            var r = Solo(Seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
            var pc = F(r).Industry.FindAll(q => q.Kind == IndustryKind.GiantPipe)[5];
            float x = pc.Rect.X0 - 0.5f, z = (pc.Rect.Z0 + pc.Rect.Z1) * 0.5f;
            Place(r, m, x, pc.Rect.Z0 - 3f, 2f);
            int before = m.Scrap;
            r.Scraps.Add(new ScrapCube { X = x, Y = 1.5f, Z = z, Worth = 1, Source = RaidStats.SrcKill });
            for (int k = 0; k < 4 * Hz && m.Scrap == before; k++) { r.Step(new[] { new PilotInput() }); r.Events.Clear(); }
            Assert.AreEqual(before + 1, m.Scrap, "picked up from beside the main");
        }

        // ---- 10. the view switch never moves the sim (K3): IndustryView.On on vs off, the same StateHash and grid hash over 240 ticks

        [Test]
        public void TheViewSwitchLeavesTheStateHashAndGrid()
        {
            ulong Run(bool on)
            {
                bool was = IndustryView.On; IndustryView.On = on;
                try
                {
                    var r = new Raid(RaidSpec.Strike(), 77, 1, false, Seed);
                    for (int t = 0; t < 240; t++) { r.Step(new[] { new PilotInput { MoveX = 200 } }); r.Events.Clear(); }
                    return r.StateHash() ^ r.District.Level.Grid.Hash() * 31;
                }
                finally { IndustryView.On = was; }
            }
            Assert.AreEqual(Run(true), Run(false));
        }

        // ---- the pure view plan: every instance stands in or on its piece, names a GLB that is in Art/Meshes/FoundryKit, merges into the
        // 64 m chunk under its pivot; D parts carry their holders

        [Test]
        public void IndustryPlan_EveryMeshIsInItsPiecesBox_AndItsGlbIsImported()
        {
            var f = FoundryGen.Generate(Seed); var list = IndustryPlan.Build(f);
            Assert.Greater(list.Count, f.Industry.Count, "a mesh or more a piece (runs and gates are modules)");
            var dir = Path.Combine(Application.dataPath, "Hardlight", "Art", "Meshes", "FoundryKit");
            var seen = new HashSet<string>();
            foreach (var i in list)
            {
                Assert.IsNotNull(i.Mesh, $"{i.Group} {i.Kind} has a mesh");
                if (seen.Add(i.Dir + "/" + i.Mesh)) Assert.IsTrue(File.Exists(Path.Combine(dir, i.Dir, i.Mesh + "-lod0.glb")), $"{i.Dir}/{i.Mesh}-lod0.glb is in Art/Meshes/FoundryKit");
                var pc = f.Industry.Find(q => q.Kind == i.Kind && q.Group == i.Group && q.Rect.Grow(1).Contains((int)Math.Floor(i.X), (int)Math.Floor(i.Z)) || (q.Kind == i.Kind && q.Holders.Count > 0 && q.Holders[0][0] == (int)Math.Floor(i.X)));
                Assert.IsNotNull(pc, $"{i.Group} {i.Mesh} at {i.X},{i.Z} lies in its piece");
                Assert.AreEqual((int)Math.Floor(i.X / IndustryPlan.Chunk), i.ChunkX);
                if (!i.Solid && i.Kind != IndustryKind.HeightGate && i.Kind != IndustryKind.BottleRack && i.Kind != IndustryKind.ValveCluster && i.Kind != IndustryKind.YardMast16 && i.Kind != IndustryKind.YardMast20)
                    Assert.Greater(i.Holders.Count, 0, $"{i.Group} {i.Mesh} names its holders");
            }
        }
    }
}
