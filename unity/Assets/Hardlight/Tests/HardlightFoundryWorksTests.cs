using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Slice G's war works in the sim and its pure view plan (design/plans/2026-11-23-foundry-war-works-g.md s7): every walk top stands,
    // nobody is stuck beside a piece or in the alcove, the view switch never moves the sim, and WorksPlan draws every piece inside its box.
    // Solo raids, scripted frames, one rule per test. The voxel placement is in FoundryWorksTests.
    public class HardlightFoundryWorksTests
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

        // ---- shapes stand: every S piece's highest box top 2 m wide or more is the floor a tick's foot finds at its centre

        [Test]
        public void EverySolidPiecesTopIsStandable_FloorAtItsCentreIsItsTop()
        {
            var r = Solo(Seed); int n = 0;
            foreach (var pc in F(r).Works)
            {
                if (!pc.Solid) continue;
                int[] top = null; foreach (var b in pc.Boxes) if (top == null || b[4] > top[4]) top = b;
                if (top[3] - top[0] < 2 || top[5] - top[2] < 2) continue;   // a 1 m top: no foot fits
                float x = (top[0] + top[3]) * 0.5f, z = (top[2] + top[5]) * 0.5f;
                Assert.AreEqual(1f + top[4], r.FloorAt(x, z, HlRoster.TickRadius, 1.5f + top[4]), 1e-3f, $"{pc.Group} {pc.Kind} at {x},{z}");
                n++;
            }
            Assert.Greater(n, 20, "walk tops checked");
        }

        // ---- no stuck spots: the mech set 5 m off each side of every S piece walks away under held input in 2 s (seed 4242 and 1)

        [Test, Timeout(3600000)]
        public void TheMechBesideEverySolidPiece_WalksAwayInTwoSeconds()
        {
            int n = 0;
            foreach (int seed in new[] { Seed, 1 })
            {
                var r = Solo(seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f; r.Dev.God = true;
                foreach (var pc in F(r).Works)
                {
                    if (!pc.Solid) continue;
                    var c = pc.Rect;
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        float x = dx > 0 ? c.X1 + 5f : dx < 0 ? c.X0 - 5f : (c.X0 + c.X1) * 0.5f, z = dz > 0 ? c.Z1 + 5f : dz < 0 ? c.Z0 - 5f : (c.Z0 + c.Z1) * 0.5f;
                        if (x < 6 || z < 6 || x > r.District.Level.Grid.W - 6 || z > r.District.Level.Grid.D - 6) continue;
                        if (r.FloorAt(x, z, Move.MechRadius, 2f) != 1f) continue;   // something else stands there
                        if (F(r).Works.Exists(q => q.Solid && q.Rect.Grow(2).Contains((int)Math.Floor(x), (int)Math.Floor(z)))) continue;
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
            Assert.Greater(n, 40, "spots walked");
        }

        // The mech set at the back of the assembly alcove, beside the frame's foot, walks out of the mouth (-z) in 4 s.
        [Test]
        public void TheMechInTheAlcove_WalksOutOfItsMouth()
        {
            var r = Solo(Seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f; r.Dev.God = true;
            var cut = F(r).Works.Find(pc => pc.Cut); var fr = F(r).Works.Find(pc => pc.Kind == WorksKind.AlcoveFrame);
            Assert.IsNotNull(cut); Assert.IsNotNull(fr);
            float x = (cut.Rect.X0 + fr.Rect.X0) * 0.5f, z = cut.Rect.Z1 - 3f;
            r.ClearEnemies();
            Place(r, m, x, z, 2f);
            Assert.AreEqual(1f, m.Y, 1e-3f, "on the hall floor beside the frame");
            Hold(r, 0f, -1f, 4f, () => m.Z < cut.Rect.Z0 - 2f);
            Assert.Less(m.Z, cut.Rect.Z0 - 2f, $"out of the alcove (now {m.X},{m.Z})");
        }

        // ---- the view switch never moves the sim (K3): WorksView.On on vs off, the same StateHash and grid hash over 240 ticks

        [Test]
        public void TheViewSwitchLeavesTheStateHashAndGrid()
        {
            ulong Run(bool on)
            {
                bool was = WorksView.On; WorksView.On = on;
                try
                {
                    var r = new Raid(RaidSpec.Strike(), 77, 1, false, Seed);
                    for (int t = 0; t < 240; t++) { r.Step(new[] { new PilotInput { MoveX = 200 } }); r.Events.Clear(); }
                    return r.StateHash() ^ r.District.Level.Grid.Hash() * 31;
                }
                finally { WorksView.On = was; }
            }
            Assert.AreEqual(Run(true), Run(false));
        }

        // ---- the pure view plan: every canon mesh's pivot is in its piece, every placeholder box is one of its piece's boxes, State lamps
        // draw GovRed, D parts carry their holders, the cut draws nothing

        [Test]
        public void WorksPlan_EveryInstanceIsInItsPiece_LampsAreStateRed_AndTheCutDrawsNothing()
        {
            var f = FoundryGen.Generate(Seed); var list = WorksPlan.Build(f);
            Assert.GreaterOrEqual(list.Count, f.Works.Count - 1);
            foreach (var i in list)
            {
                Assert.AreNotEqual(WorksKind.AlcoveCut, i.Kind);
                var pc = f.Works.Find(q => q.Kind == i.Kind && q.Group == i.Group && q.Rect.Grow(1).Contains((int)Math.Floor(i.X), (int)Math.Floor(i.Z)));
                Assert.IsNotNull(pc, $"{i.Group} {i.Kind} at {i.X},{i.Z} lies in its piece");
                if (i.Placeholder) Assert.IsTrue(pc.Boxes.Exists(b => b == i.Box), $"{i.Group} {i.Kind}: a placeholder draws its own box");
                else Assert.IsNotNull(i.Mesh);
                if (i.Kind == WorksKind.GateLamp || i.Kind == WorksKind.Beacon) Assert.AreEqual("GovRed", i.Role, "the Ministry's works: State lamps");
                if (!i.Solid && (i.Kind == WorksKind.Runway || i.Kind == WorksKind.RunwayLoad || i.Kind == WorksKind.StandBraces || i.Kind == WorksKind.AlcoveSpine))
                    Assert.Greater(i.Holders.Count, 0, $"{i.Group} {i.Kind} names its holders");
                Assert.AreEqual((int)Math.Floor(i.X / WorksPlan.Chunk), i.ChunkX);
            }
        }
    }
}
