using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // S10 of the Undercity look swarm: the ground dressing (UndercityGround): the podium's marks and fixtures, the night pools, the red wash toward the
    // hologram, the street marks. View only: it reads the grid and never writes it, every ground piece lies flat on bare slab or asphalt under 0.5 m,
    // every wall piece has a voxel wall behind it, nothing is pink, cyan or green, the red grows eastward, and the view adds no collider.
    public class HardlightUndercityGroundTests
    {
        const int Seed = 4;
        static District district; static GdPlan plan;
        static District D => district ??= new District(Seed, new List<HlEvent>());
        static GdPlan P => plan ??= UndercityGround.Plan(D);

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityGround.Enabled = true; }

        static IEnumerable<GdAcc> All(GdPlan p) { foreach (var m in new[] { p.Tone, p.Lit, p.Glow, p.Pool }) foreach (var a in m.Values) yield return a; }

        [Test] public void Plan_ReadsTheGrid_NeverWritesIt()
        {
            ulong before = D.Grid.Hash(); var p = UndercityGround.Plan(D);
            Assert.AreEqual(before, D.Grid.Hash(), "the plan changed the voxels"); Assert.IsNotNull(p);
        }

        [Test] public void Plan_IsDeterministic_ByPositionAlone()
        {
            var a = UndercityGround.Plan(D); var b = UndercityGround.Plan(D);
            Assert.AreEqual(a.TotalTris, b.TotalTris); Assert.AreEqual(a.Sources.Count, b.Sources.Count); Assert.AreEqual(a.Windows, b.Windows); Assert.AreEqual(a.Emblems, b.Emblems);
        }

        [Test] public void Podium_IsDressed_MarksFixturesAndLight()
        {
            Assert.That(P.Emblems, Is.GreaterThanOrEqualTo(2), "State emblems");
            Assert.That(P.Bands, Is.GreaterThanOrEqualTo(10), "walk line runs");
            Assert.That(P.Hatches, Is.GreaterThanOrEqualTo(20), "hazard hatching wedges round the terminal");
            Assert.That(P.Joints, Is.GreaterThanOrEqualTo(100), "plaza joint runs");
            Assert.That(P.Strips, Is.GreaterThanOrEqualTo(20), "wall-base light strips");
            Assert.That(P.Windows, Is.GreaterThanOrEqualTo(50), "lit windows");
            Assert.That(P.Banners + P.Boards, Is.GreaterThanOrEqualTo(4), "banners and notice boards");
            Assert.That(P.PodiumPools, Is.GreaterThanOrEqualTo(40), "night pools on the podium");
            Assert.That(P.PodiumPools, Is.LessThanOrEqualTo(UndercityGround.MaxPodiumPools + 20), "the pool cap");
        }

        [Test] public void GroundPieces_LieFlatOnSolid_UnderHalfAMetre()
        {
            var g = D.Grid; float surf = P.SurfY;
            foreach (var m in new[] { P.Tone, P.Lit, P.Glow })
                foreach (var a in m.Values)
                    for (int i = 0; i < a.V.Count; i++)
                    {
                        if (a.N[i].y < 0.99f) continue;
                        var v = a.V[i];
                        bool podium = v.y > surf - 0.01f && v.y < surf + UndercityGround.MaxFlat;
                        bool street = v.y > 1f - 0.01f && v.y < 1f + UndercityGround.MaxFlat;
                        Assert.IsTrue(podium || street, $"a ground vertex floats or sinks at {v}");
                        int top = Mathf.FloorToInt(v.y - 0.3f);
                        bool ground = false;   // a corner on a cell boundary belongs to the cells on both sides: some one of the four has ground
                        foreach (var dx in new[] { -0.02f, 0.02f }) foreach (var dz in new[] { -0.02f, 0.02f }) if (g.Get(Mathf.FloorToInt(v.x + dx), top, Mathf.FloorToInt(v.z + dz)) != 0) ground = true;
                        Assert.IsTrue(ground, $"no ground under {v}");
                    }
        }

        [Test] public void WallPieces_HaveAVoxelWallBehindThem()
        {
            var g = D.Grid; int bad = 0, n = 0;
            foreach (var m in new[] { P.Tone, P.Lit, P.Glow })
                foreach (var a in m.Values)
                    for (int i = 0; i < a.V.Count; i++)
                    {
                        if (a.N[i].y > 0.5f) continue;
                        var v = a.V[i] - a.N[i] * 0.2f; n++;
                        if (g.Get(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y), Mathf.FloorToInt(v.z)) == 0 && g.Get(Mathf.FloorToInt(v.x), Mathf.FloorToInt(v.y - 0.02f), Mathf.FloorToInt(v.z)) == 0) bad++;
                    }
            Assert.Greater(n, 100, "wall vertices"); Assert.AreEqual(0, bad, "wall vertices with no wall behind them");
        }

        static bool Off(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s < 0.25f || v < 0.05f) return false;
            return (h > 0.74f && h < 0.97f) || (h > 0.42f && h < 0.55f) || (h > 0.17f && h < 0.42f);   // violet, pink, magenta, cyan, teal, green, lime
        }

        [Test] public void Palette_HasNoPinkCyanOrGreen()
        {
            foreach (var h in new[] { UndercityGround.PaintWhite, UndercityGround.StateRed, UndercityGround.RedDeep, UndercityGround.Joint, UndercityGround.JointHi, UndercityGround.Grate, UndercityGround.StainDark, UndercityGround.StainLight, UndercityGround.Sodium, UndercityGround.WarmWhite, UndercityGround.ColdWhite, UndercityGround.Board })
                Assert.IsFalse(Off(UndercityGround.Hex(h)), "an off-palette hex " + h);
            foreach (var a in All(P)) foreach (var c in a.C) Assert.IsFalse(Off(c), "an off-palette vertex colour " + c);
        }

        [Test] public void RedWash_GrowsEastward_AndHasGroundWallsAndDecks()
        {
            float prev = -1f; for (float x = 24f; x <= 600f; x += 24f) { float k = UndercityGround.RedGrow(x); Assert.GreaterOrEqual(k, prev); prev = k; }
            Assert.Greater(UndercityGround.RedGrow(500f), UndercityGround.RedGrow(40f) * 2f, "the cue at the plaza is at least twice the slum's");
            Assert.That(P.RedGround, Is.GreaterThanOrEqualTo(20), "red ground pools along the route");
            Assert.That(P.RedWalls, Is.GreaterThanOrEqualTo(5), "red-lit wall faces");
            Assert.That(P.RedDecks, Is.GreaterThanOrEqualTo(1), "red-lit deck undersides");
        }

        [Test] public void SlumAsphalt_HasSodiumPools()
        {
            Assert.That(P.SlumPools, Is.GreaterThanOrEqualTo(40), "sodium pools on the open asphalt");
        }

        [Test] public void View_AddsNoCollider_AndFewDraws()
        {
            var v = UndercityGroundView.Sync(D);
            try
            {
                Assert.IsNotNull(v); Assert.AreEqual(0, v.GetComponentsInChildren<Collider>(true).Length, "the layer must never collide");
                Assert.That(v.Draws, Is.LessThanOrEqualTo(40), "all draws, every 256 m cell, three materials");
            }
            finally { UndercityGroundView.Clear(); }
        }
    }
}
