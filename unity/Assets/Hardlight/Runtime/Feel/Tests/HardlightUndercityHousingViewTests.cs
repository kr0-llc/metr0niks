// The pass B house meshes were retired from the build 2026-11-23 (kr0 rejected the look; GLBs kept under Art/Meshes/UndercityKit/_retired/house, out of
// HlMeshRefs). These checks need the meshes, so the class is compiled out; define HL_PASS_B_HOUSE after moving them back and rebuilding the refs.
#if HL_PASS_B_HOUSE
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity pass B, the housing view (tech-artist; BOARD "Undercity pass B: plan"): every plan piece draws a kit mesh or falls back to the
    // voxels, no red, the gate stays 16 m wide and 14 m clear, nothing stands on a sniper perch, the draws stay bounded (+0 materials), the
    // pieces ride their chunk, HlDressing's own Undercity AC and trim step aside, and housing on or off gives the same sim hash. View only.
    public class HardlightUndercityHousingViewTests
    {
        static readonly int[] Seeds = { 4, 16, 42 };
        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static District D(int seed) { if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(seed, new List<HlEvent>()); return d; }

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); UndercityHousingView.ClearCache(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }

        static HlDressing Built(int seed, bool housing, out GameObject go)
        {
            LookProfile.Set("uchousing", housing);
            go = new GameObject("dressing");
            var dr = go.AddComponent<HlDressing>();
            dr.Build(D(seed), seed);
            return dr;
        }

        static void Call(HlDressing dr, string name) => typeof(HlDressing).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dr, null);

        [Test]
        public void EveryPiece_DrawsAKitMeshOrFallsBackToTheVoxels_KitIsTheMainSource()
        {
            foreach (int s in Seeds)
            {
                var dr = Built(s, true, out var go);
                try
                {
                    Assert.IsTrue(dr.HousingOn, "seed " + s);
                    Assert.Greater(dr.Housing.Count, 100, "seed " + s);
                    var drawn = new HashSet<int>(); var pieces = new SortedDictionary<string, int>();
                    foreach (var it in dr.HousingInst) { drawn.Add(it.Index); Assert.IsNotNull(it.Mesh); pieces.TryGetValue(it.Piece, out var n); pieces[it.Piece] = n + 1; }
                    Assert.AreEqual(dr.Housing.Count, drawn.Count + dr.HousingFellBack + dr.HousingSkipped, "seed " + s + ": every piece drawn, fallen back or kept bare");
                    int skins = 0; foreach (var it in dr.HousingInst) if (dr.Housing[it.Index].Shape == UcHouse.Facade) skins++;
                    Assert.Greater(skins, 20, "seed " + s + ": the tenements wear kit skins");
                    Assert.Less(dr.HousingFellBack, dr.Housing.Count / 10, "seed " + s + ": the kit is the main source (fell back " + dr.HousingFellBack + ")");
                    var line = new System.Text.StringBuilder("seed " + s + ": " + dr.Housing.Count + " pieces, " + dr.HousingInst.Count + " instances, fell back " + dr.HousingFellBack + ", skipped " + dr.HousingSkipped + ", triangles " + dr.HousingTriangles + ", AC stepped aside " + dr.SteppedAsideAc + ", trim " + dr.SteppedAsideTrim + "\n");
                    foreach (var kv in pieces) line.Append("  " + kv.Key + " x" + kv.Value + "\n");
                    TestContext.WriteLine(line.ToString());
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void NoRed_OnAnyHousingFace()
        {
            var cols = new List<Color>();
            foreach (int s in Seeds)
            {
                var dr = Built(s, true, out var go);
                try
                {
                    foreach (var it in dr.HousingInst)
                    {
                        cols.Clear(); UndercityHousingView.Sample(it, null, cols);
                        foreach (var c in cols) Assert.IsFalse(UndercityHousingView.IsRed(c), $"seed {s}: {it.Piece} draws red {c}");
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void TheGate_Stays16mWideAnd14mClear()
        {
            var verts = new List<Vector3>();
            foreach (int s in Seeds)
            {
                var dr = Built(s, true, out var go);
                try
                {
                    var w = D(s).Level.Under.Walled; Assume.That(w, Is.Not.Null);
                    float a = w.GateX + (w.GateW - 16f) * 0.5f, b = a + 16f;
                    int arches = 0;
                    foreach (var it in dr.HousingInst)
                    {
                        if (dr.Housing[it.Index].Shape == UcHouse.GateArch) arches++;
                        verts.Clear(); UndercityHousingView.Sample(it, verts, null);
                        foreach (var v in verts)
                            Assert.IsFalse(v.x > a + 0.01f && v.x < b - 0.01f && v.z >= w.Z && v.z <= w.Z + w.D && v.y > 1.3f && v.y < 1f + 14f,
                                $"seed {s}: {it.Piece} at {v} inside the gate's 16 x 14 m");
                    }
                    Assert.AreEqual(2, arches, "an arch at each mouth");
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void NothingStandsOnASniperPerch()
        {
            var verts = new List<Vector3>();
            foreach (int s in Seeds)
            {
                var d = D(s); var dr = Built(s, true, out var go);
                try
                {
                    var perch = UndercityHousing.PerchCells(d.Level, d);
                    var roofs = new Dictionary<long, int>();
                    foreach (var l in d.Level.Under.Lots)
                        for (int x = l.X; x < l.X + l.W; x++) for (int z = l.Z; z < l.Z + l.D; z++) roofs[((long)x << 20) | (uint)z] = l.Kind == UcLotKind.Tower && !(x >= l.ShaftX && x < l.ShaftX + l.ShaftW && z >= l.ShaftZ && z < l.ShaftZ + l.ShaftD) ? l.Base + 1 : l.Kind == UcLotKind.Tower ? l.ShaftTop : l.Roof;
                    foreach (var it in dr.HousingInst)
                    {
                        verts.Clear(); UndercityHousingView.Sample(it, verts, null);
                        var hp = dr.Housing[it.Index];
                        foreach (var v in verts)
                        {
                            // a skin's own wall: 0.25 m or less outside its box is the face skin over the voxel wall, not a thing on a roof
                            if (it.Clip && Mathf.Max(hp.Pos.x - hp.Size.x * 0.5f - v.x, v.x - hp.Pos.x - hp.Size.x * 0.5f, hp.Pos.z - hp.Size.z * 0.5f - v.z, v.z - hp.Pos.z - hp.Size.z * 0.5f) < 0.25f) continue;
                            long key = ((long)Mathf.FloorToInt(v.x) << 20) | (uint)Mathf.FloorToInt(v.z);
                            if (!perch.Contains(key) || !roofs.TryGetValue(key, out int roof)) continue;
                            Assert.IsFalse(v.y > roof + 1f + 0.6f && v.y < roof + 1f + 6f, $"seed {s}: {it.Piece} at {v} stands on a perch cell (roof {roof})");
                        }
                    }
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void Draws_Bounded_NoNewMaterial()
        {
            int s = 4;
            var off = Built(s, false, out var a); var on = Built(s, true, out var b);
            try
            {
                Assert.IsFalse(off.HousingOn); Assert.IsTrue(on.HousingOn);
                int ro = 0, rn = 0; var mo = new HashSet<Shader>(); var mn = new HashSet<Shader>();
                foreach (var r in a.GetComponentsInChildren<Renderer>(true)) { ro++; foreach (var m in r.sharedMaterials) if (m) mo.Add(m.shader); }
                foreach (var r in b.GetComponentsInChildren<Renderer>(true)) { rn++; foreach (var m in r.sharedMaterials) if (m) mn.Add(m.shader); }
                TestContext.WriteLine($"seed {s}: renderers off {ro}, on {rn}; housing triangles {on.HousingTriangles}; AC props {off.AcCount} -> {on.AcCount}");
                Assert.LessOrEqual(mn.Count, mo.Count, "no new shader or material kind");
                Assert.LessOrEqual(rn - ro, 16, "merged into the regions: a handful of new renderers at most (regions that had no dressing)");
                Assert.Less(on.HousingTriangles, 1200000, "triangles bounded");
                Assert.LessOrEqual(on.AcCount, off.AcCount);
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void StepsAside_HlDressingsUndercityAcAndTrim()
        {
            var dr = Built(4, true, out var go);
            try
            {
                Assert.Greater(dr.SteppedAsideAc, 0);
                var lv = D(4).Level;
                foreach (var it in dr.Items)
                    if (!it.Hidden && it.Kind == HlDressing.Kind.AcUnit && BuildingKinds.BandOf(lv, it.Cx) == Band.Undercity) Assert.IsTrue(dr.UcHidesItem(it));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Pieces_RideTheirChunk_RegionRebuildsWithoutThem()
        {
            var dr = Built(4, true, out var go);
            try
            {
                int j = dr.HousingInst.FindIndex(it => dr.Housing[it.Index].Shape == UcHouse.Facade && it.Chunks.Length > 0);
                Assume.That(j, Is.GreaterThanOrEqualTo(0));
                int t0 = dr.HousingTriangles;
                dr.OnChunkGone(dr.HousingInst[j].Chunks[0]);
                Call(dr, "LateUpdate");
                Assert.Less(dr.HousingTriangles, t0, "the skin over the broken chunk is gone");
                int k = dr.HousingInst.FindIndex(it => it.Rides && it.Chunks.Length == 1 && dr.Housing[it.Index].Shape == UcHouse.AcUnit);
                Assume.That(k, Is.GreaterThanOrEqualTo(0));
                int c = dr.HousingInst[k].Chunks[0];
                dr.OnChunkFall(c);
                Assert.IsNotNull(dr.FallingRoot(c));
                int riding = 0; foreach (var mf in dr.FallingRoot(c).GetComponentsInChildren<MeshFilter>(true)) riding += mf.sharedMesh.vertexCount;
                Assert.Greater(riding, 0, "an AC unit rides its falling chunk");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void HousingOnAndOff_GiveTheSameSimHash()
        {
            Play(false, 300, out ulong s0, out ulong g0); Play(true, 300, out ulong s1, out ulong g1);
            Assert.AreEqual(s0, s1, "sim state hash"); Assert.AreEqual(g0, g1, "grid bytes");
        }

        static void Play(bool housing, int ticks, out ulong state, out ulong grid)
        {
            LookProfile.Set("uchousing", housing);
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                var r = new Raid(77, 1);
                dr.Build(r.District, r.District.Level.Seed);
                Assert.AreEqual(housing, dr.HousingOn);
                var pilot = new HlAutopilot(0); var inp = new PilotInput[1];
                for (int t = 0; t < ticks; t++)
                {
                    inp[0] = pilot.Next(r); r.Step(inp);
                    foreach (var e in r.Events) { if (e.Type == HlEv.ChunkFall) dr.OnChunkFall(e.A); else if (e.Type == HlEv.ChunkBroken) dr.OnChunkGone(e.A); }
                    r.Events.Clear();
                }
                state = r.StateHash(); grid = r.District.Grid.Hash();
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
#endif
