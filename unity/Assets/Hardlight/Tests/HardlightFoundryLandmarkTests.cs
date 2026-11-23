using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Foundry kit, slice 3: the landmarks, view only, in replace mode (design/plans/2026-11-20-foundry-city-kit.md sections 1, 2 and 4 row 3;
    // design/city-planning.md section 13 check K7; art/specs/ASSET-085-foundry-landmarks.md). One rule per test: where each landmark stands (K7),
    // the GLBs fit their footprints and the budget, the view takes the replaced voxels out of the columns and puts them back when a chunk under a
    // landmark breaks, the LOD rings, the casters, the hologram, `look kit off`, the State colours, and the pending spire top.
    public sealed class HardlightFoundryLandmarkTests
    {
        const int Seeds = 60, ViewSeed = 4242;
        static District shared;
        static District D => shared ?? (shared = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt));

        [OneTimeTearDown] public void Forget() { shared = null; KitMeshes.ResetSources(); KitMeshes.SetStrips(null); KitCover.Forget(); }

        static DistrictView View(District d, bool kit)
        {
            bool old = LookProfile.Kit; LookProfile.Kit = kit;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.Init(d); } finally { LookProfile.Kit = old; }
            return dv;
        }

        static void Drop(DistrictView dv) { if (dv == null) return; dv.ReleaseFoundryKit(); Object.DestroyImmediate(dv.gameObject); }

        static int Count(List<LandmarkPlace> l, LandmarkKind k) { int n = 0; foreach (var p in l) if (p.Kind == k) n++; return n; }

        // ---- K7: each block has exactly its landmark; at most one conveyor bridge, underside 14 m or more, over no lane or plaza cell

        [Test]
        public void K7_TheBuiltLandmarks_EachStandOnItsBlock_AtMostOneBridgeOverNoLaneOrPlaza_SPiecesWithoutVoxelsNotYet_Seeds1To60()
        {
            // not yet (S pieces with no sim voxels; they need a sim slice and a golden re-cut): the quay booth and barrier, the plate store crane,
            // the perch gantry, the scrap yard cranes
            CollectionAssert.AreEqual(new[] { "state-booth (quay gate)", "state-barrier (quay gate)", "plate store crane", "perch gantry (east margin)", "scrap yard cranes" }, FoundryLandmarks.NotYet);
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var f = FoundryGen.Generate(seed); var p = f.Profile; var g = f.Level.Grid;
                var l = FoundryLandmarks.Place(f, g);
                string at = $"seed {seed}";
                Assert.AreEqual(1, Count(l, LandmarkKind.SmelterStack), at + ": one smelter stack");
                string sizes = ""; foreach (int tx in p.TowerX) foreach (int tz in p.TowerZ) { bool okT = FoundryLandmarks.TowerSize(g, tx, tz, out int tr, out int th); sizes += $" ({tx},{tz}) {okT} r {tr} h {th} centre {g.Get(tx, FoundryLandmarks.MeasureY, tz)}"; }
                Assert.AreEqual(p.TowerX.Length * p.TowerZ.Length, Count(l, LandmarkKind.CoolingTower), at + ": a cooling tower on each tower;" + sizes);
                Assert.AreEqual(1, Count(l, LandmarkKind.LadleGantry), at + ": one ladle gantry");
                Assert.AreEqual(1, Count(l, LandmarkKind.SpireTop), at + ": one spire top");
                Assert.AreEqual(f.Bridge.Built ? 1 : 0, Count(l, LandmarkKind.ConveyorBridge), at + ": the bridge as the structure built it");
                Assert.AreEqual(0, Count(l, LandmarkKind.StateBooth), at + ": no booth until it has voxels");
                foreach (var lp in l)
                {
                    string w = at + " " + lp.Id;
                    switch (lp.Kind)
                    {
                        case LandmarkKind.SmelterStack: Assert.IsTrue(Inside(lp.Foot, p.Zones[3].Area), w + ": in the smelter yard"); Assert.AreEqual(p.Stack.X0, lp.Foot.X0, w); Assert.AreEqual(p.Stack.Z0, lp.Foot.Z0, w); break;
                        case LandmarkKind.CoolingTower: Assert.IsTrue(System.Array.IndexOf(p.TowerX, lp.Foot.CX) >= 0 && System.Array.IndexOf(p.TowerZ, lp.Foot.CZ) >= 0, w + ": on a tower centre"); Assert.That(lp.Foot.W, Is.InRange(p.TowerDLo - 1, p.TowerDHi + 1), w); Assert.That(lp.Y1 - FoundryLandmarks.G, Is.InRange(p.TowerHLo, p.TowerHHi), w); break;
                        case LandmarkKind.LadleGantry: Assert.AreEqual(p.Gallery.X0, lp.Foot.X0, w); Assert.AreEqual(p.Gallery.Z1, lp.Foot.Z1, w); break;
                        case LandmarkKind.SpireTop: Assert.IsTrue(Inside(lp.Foot, p.Spire), w + ": on the spire roof"); Assert.AreEqual(FoundryLandmarks.G + p.SpireH, lp.Y0, w); Assert.AreEqual(lp.Y0, (int)lp.Pivot.y, w + ": on the spire roof's top"); break;
                        case LandmarkKind.ConveyorBridge:
                            Assert.GreaterOrEqual(lp.Y0 - FoundryLandmarks.G, 14, w + ": underside 14 m or more");
                            foreach (var lane in FoundryStructure.LaneBand(p)) Assert.IsFalse(lp.Foot.Overlaps(lane), w + ": over no lane cell");
                            foreach (var pl in p.StopPlaza) Assert.IsFalse(lp.Foot.Overlaps(pl), w + ": over no plaza cell");
                            break;
                    }
                    var cells = FoundryLandmarks.Cells(lp, g);
                    Assert.Greater(cells.Count, 0, w + ": it replaces voxels that are there");
                    int top = 0; foreach (int c in cells) top = Mathf.Max(top, c / (g.W * g.D));
                    Assert.AreEqual(lp.Y1 - 1, top, w + ": its top row is the voxels' top row (the mesh stands on the street top, world y 1)");
                    Assert.AreEqual(lp.Y0, (int)lp.Pivot.y, w + ": the pivot on its lowest replaced row");
                    foreach (int c in cells)
                    {
                        int x = c % g.W, z = (c / g.W) % g.D, y = c / (g.W * g.D);
                        Assert.IsTrue(lp.Foot.Contains(x, z) && y >= lp.Y0 && y < lp.Y1, $"{w}: cell ({x},{y},{z}) inside its footprint");
                    }
                }
            }
        }

        // Look pass 3 (tech-artist, 2026-11-21): the bridge mesh replaces the whole landing lip (body and deck course) and draws it as a
        // landing; `LipPlate` off leaves the lip's voxels as Gen draws them.
        [Test]
        public void TheBridgeReplacesTheWholeLip_AndOffLeavesItsVoxels()
        {
            int seed = 0; FoundryLevel f = null;
            for (int s = 1; s <= Seeds && seed == 0; s++) { var t = FoundryGen.Generate(s); if (t.Bridge.Built && t.Bridge.Lip.W > 0) { seed = s; f = t; } }
            if (seed == 0) Assert.Inconclusive("no seed of 1 to 60 has a landing lip");
            var g = f.Level.Grid; var b = f.Bridge; int G = FoundryLandmarks.G;
            bool old = FoundryLandmarks.LipPlate;
            try
            {
                FoundryLandmarks.LipPlate = true;
                var br = FoundryLandmarks.Place(f, g).Find(l => l.Kind == LandmarkKind.ConveyorBridge);
                var cells = new HashSet<int>(FoundryLandmarks.Cells(br, g));
                int n = 0;
                foreach (int i in LipVoxels(g, b)) { Assert.IsTrue(cells.Contains(i), $"seed {seed}: lip cell {i} is replaced"); n++; }
                Assert.Greater(n, 0, "the lip has voxels");
                Assert.IsTrue(br.Foot.Contains(b.Lip.X0, b.Lip.Z0) && br.Foot.Contains(b.Lip.X1 - 1, b.Lip.Z1 - 1), "the footprint takes the lip in");
                FoundryLandmarks.LipPlate = false;
                var br0 = FoundryLandmarks.Place(f, g).Find(l => l.Kind == LandmarkKind.ConveyorBridge);
                Assert.AreEqual(0, br0.Lip.W, "off: no landing drawn");
                foreach (int i in FoundryLandmarks.Cells(br0, g)) { int x = i % g.W, z = (i / g.W) % g.D; Assert.IsFalse(b.Lip.Contains(x, z), "off: the lip's voxels as before"); }
            }
            finally { FoundryLandmarks.LipPlate = old; }
        }

        // the lip's voxels, read from the grid alone: over each lip column, the top solid run (the street slab and anything standing on the
        // street under the lip are below the air gap)
        static List<int> LipVoxels(VoxelGrid g, ConveyorBridge b)
        {
            var o = new List<int>();
            for (int z = b.Lip.Z0; z < b.Lip.Z1; z++)
                for (int x = b.Lip.X0; x < b.Lip.X1; x++)
                {
                    int y = g.H - 1; while (y >= 0 && g.Get(x, y, z) == 0) y--;
                    for (; y >= 0 && g.Get(x, y, z) != 0; y--) o.Add(g.Index(x, y, z));
                }
            return o;
        }

        // Fix round W pass 3: the landing plate sits exactly on the lip's voxels (x, z and its top row flush with the deck), and the drawn
        // bridge spans bridge, joint and lip and nothing more. Seed 4242 as the Strike raid builds it (its district, the one in the captures,
        // art/hardlight/playtest/2026-11-21-foundry-wfix/look-pass/lip-fixed-*.jpg) and the first lip seed of 1 to 60 that is another district.
        // foundry.json (what op 2 plays, M2): the bridge (296,193)-(300,216) ends 2 m short of the far hall's wall (z 218), a walkable K7 joint,
        // so the authored map has no lip (the map never listed a bridgelip lot); the lip plate's rule lives on with the generator, retired.
        [Test]
        public void TheAuthoredBridge_MeetsTheFarHallWithinAWalkableJoint_AndNeedsNoLip()
        {
            var d = new Raid(RaidSpec.Strike(1), 4242).District;
            var b = d.Level.Foundry.Bridge; string at = $"foundry.json: bridge {b.Rect}, joint {b.Joint}, lip {b.Lip}";
            Assert.IsTrue(b.Built, at);
            Assert.AreEqual(0, b.Lip.W, at + ": no lip");
            Assert.That(b.Joint, Is.InRange(1, 3), at + ": a joint a mech walks over (K7)");
            int far = b.HeldSouth ? b.North : b.South;
            Assert.GreaterOrEqual(far, 0, at + ": a far hall");
            var h = d.Level.Foundry.Halls[far];
            Assert.AreEqual(b.Joint, b.HeldSouth ? h.Z0 - b.Rect.Z1 : b.Rect.Z0 - h.Z1, at + ": the joint is the gap to the far hall's wall");
            var br = FoundryLandmarks.Place(d.Level.Foundry, d.Grid).Find(l => l.Kind == LandmarkKind.ConveyorBridge);
            Assert.AreEqual(0, br.Lip.W, at + ": no plate drawn");
        }

        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void TheLipPlate_MatchesTheLipVoxelBounds_Strike4242_AndAnotherLipSeed()
        {
            var strike = new Raid(RaidSpec.Strike(1), 4242).District;
            District other = null;
            for (int s = 1; s <= Seeds && other == null; s++)
                if (s != strike.Level.Seed) { var t = FoundryGen.Generate(s); if (t.Bridge.Built && t.Bridge.Lip.W > 0) other = new District(s, new List<HlEvent>(), ProfileId.FoundryBelt); }
            Assert.IsNotNull(other, "a second lip seed in 1 to 60");
            foreach (var d in new[] { strike, other })
            {
                var f = d.Level.Foundry; var b = f.Bridge; var g = d.Grid; string at = $"district seed {d.Level.Seed}: bridge {b.Rect}, lip {b.Lip}";
                Assert.IsTrue(b.Built && b.Lip.W > 0, at + ": has a lip");
                int x0 = int.MaxValue, y0 = int.MaxValue, z0 = int.MaxValue, x1 = -1, y1 = -1, z1 = -1;
                foreach (int i in LipVoxels(g, b))
                {
                    int x = i % g.W, z = (i / g.W) % g.D, y = i / (g.W * g.D);
                    x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x + 1); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y + 1); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z + 1);
                }
                var br = FoundryLandmarks.Place(f, g).Find(l => l.Kind == LandmarkKind.ConveyorBridge);
                Assert.AreEqual(new[] { x0, y0, z0, x1, y1, z1 }, new[] { br.Lip.X0, br.LipY0, br.Lip.Z0, br.Lip.X1, br.LipY1, br.Lip.Z1 }, at + ": the plate box is the lip's voxel box");
                Assert.AreEqual(FoundryLandmarks.G + b.Top, br.LipY1, at + ": the plate's top is the deck top");
                Assert.AreEqual(b.Rect.X0, br.Lip.X0, at); Assert.AreEqual(b.Rect.X1, br.Lip.X1, at + ": in line with the deck's x and width");
                Assert.AreEqual(b.HeldSouth ? b.Lip.Z1 : b.Lip.Z0, br.LipWallZ, at + ": the brackets meet the far hall's wall");
                var dv = View(d, true);
                try
                {
                    int k = -1; for (int i = 0; i < dv.FoundryLandmarksPlaced; i++) if (dv.FoundryLandmarkPlace(i).Kind == LandmarkKind.ConveyorBridge) k = i;
                    Assert.GreaterOrEqual(k, 0, at + ": the bridge is mounted");
                    for (int lod = 0; lod < 3; lod++)
                    {
                        var mf = dv.FoundryLandmarkRenderer(k, lod).GetComponent<MeshFilter>(); var bb = mf.sharedMesh.bounds;
                        var want = new Bounds(); want.SetMinMax(new Vector3(b.Rect.X0, FoundryLandmarks.G + b.Bottom, Mathf.Min(b.Rect.Z0, b.Lip.Z0)), new Vector3(b.Rect.X1, FoundryLandmarks.G + b.Top, Mathf.Max(b.Rect.Z1, b.Lip.Z1)));
                        Assert.Less((bb.min - want.min).magnitude + (bb.max - want.max).magnitude, 0.01f, $"{at}, lod {lod}: drawn {bb.min}-{bb.max}, voxels {want.min}-{want.max}");
                    }
                    foreach (int i in LipVoxels(g, b)) Assert.IsTrue(dv.FoundryLandmarkHides(i), at + ": every lip voxel is left out of the columns");
                }
                finally { Drop(dv); }
            }
        }

        static bool Inside(Rect2 a, Rect2 b) => a.X0 >= b.X0 && a.Z0 >= b.Z0 && a.X1 <= b.X1 && a.Z1 <= b.Z1;

        // ---- the meshes

        static readonly string[] Ids = { "smelter-stack", "cooling-tower", "ladle-gantry", "state-booth", "spire-top", "conveyor-bridge" };
        static readonly Vector3[] Sizes = { new Vector3(8, 60, 8), new Vector3(34, 50, 34), new Vector3(60, 33.6f, 12), new Vector3(4, 4, 4), new Vector3(10, 48, 10), new Vector3(4, 4, 4) };

        [Test]
        public void EveryLandmarkGlb_FitsItsFootprintFromItsPivot_AndHoldsTheLodBudget()
        {
            var white = new Color32(255, 255, 255, 255);
            for (int k = 0; k < Ids.Length; k++)
                for (int lod = 0; lod < 3; lod++)
                {
                    string name = FoundryLandmarks.MeshName(Ids[k], lod);
                    Assert.IsTrue(HlMeshRefs.TryGet(name, out var src, out _), name + " in HlMeshRefs");
                    Assert.IsTrue(src.isReadable, name + " readable");
                    var m = DistrictView.Bake(src, new LandmarkPlace { Id = Ids[k] }, white, white, white, white, out int tris);
                    try
                    {
                        Assert.LessOrEqual(tris, FoundryLandmarks.TriBudget[lod], name + ": triangle budget");
                        var b = m.bounds;
                        // every LOD inside its footprint box from the pivot; LOD0 starts on it (a lower LOD may be inset: spire-top LOD2 is 0.75 m in)
                        float slack = lod == 0 ? 0.6f : 1.5f;
                        Assert.That(b.min.x, Is.InRange(-0.05f, slack), name + ": min x on the pivot"); Assert.That(b.min.z, Is.InRange(-0.05f, slack), name + ": min z on the pivot");
                        Assert.That(b.min.y, Is.InRange(-0.05f, slack), name + ": stands on its pivot");
                        Assert.LessOrEqual(b.max.x, Sizes[k].x + 0.05f, name); Assert.LessOrEqual(b.max.z, Sizes[k].z + 0.05f, name); Assert.LessOrEqual(b.max.y, Sizes[k].y + 0.05f, name);
                        if (lod == 0) { Assert.Greater(b.max.x, Sizes[k].x * 0.8f, name + ": fills its width"); Assert.Greater(b.max.y, Sizes[k].y * 0.8f, name + ": fills its height"); }
                    }
                    finally { Object.DestroyImmediate(m); }
                }
        }

        // ---- the view: replace mode

        [Test]
        public void TheView_MountsEachLandmarkOverItsVoxels_AndLeavesThemOutOfTheColumns()
        {
            var d = D; ulong grid = d.Grid.Hash(), chunks = d.Hash();
            DistrictView off = null, on = null;
            try
            {
                off = View(d, false); on = View(d, true);
                Assert.AreEqual(0, off.FoundryLandmarksPlaced, "kit off: no landmark");
                var expect = FoundryLandmarks.Place(d.Level.Foundry, d.Grid);
                Assert.AreEqual(expect.Count, on.FoundryLandmarksPlaced, "every placed landmark mounts on a whole district");
                Assert.AreEqual(on.FoundryLandmarksPlaced, on.FoundryLandmarksLive);
                Assert.Less(on.Triangles, off.Triangles, "their voxels are out of the column meshes");
                for (int i = 0; i < on.FoundryLandmarksPlaced; i++)
                    foreach (int c in FoundryLandmarks.Cells(on.FoundryLandmarkPlace(i), d.Grid)) Assert.IsTrue(on.FoundryLandmarkHides(c), on.FoundryLandmarkPlace(i).Id + ": its voxels hide");
                Assert.AreEqual(grid, d.Grid.Hash(), "the grid is put back after each column is meshed"); Assert.AreEqual(chunks, d.Hash());
            }
            finally { Drop(off); Drop(on); }
        }

        [Test]
        public void ABrokenChunk_ShowsItsLandmarksVoxelsAgain_AndTheOthersStand()
        {
            var d = D; DistrictView off = null, on = null;
            try
            {
                off = View(d, false); on = View(d, true);
                int n = on.FoundryLandmarksPlaced; Assert.Greater(n, 1);
                var stack = on.FoundryLandmarkPlace(0); Assert.AreEqual(LandmarkKind.SmelterStack, stack.Kind);
                on.OnEvent(new HlEvent { Type = HlEv.ChunkBroken, A = on.FoundryLandmarkChunks(0)[0] });
                on.FoundryKitTick();
                Assert.AreEqual(n - 1, on.FoundryLandmarksLive, "the stack is gone");
                Assert.IsTrue(on.FoundryLandmarkDrawn(0), "its mesh draws on until its columns have the voxels back (no frame without a stack)");
                on.RemeshLandmarkColumns(); on.FoundryKitTick();
                Assert.IsFalse(on.FoundryLandmarkDrawn(0), "then it hides, in the frame the columns were remeshed");
                foreach (int c in FoundryLandmarks.Cells(stack, d.Grid)) Assert.IsFalse(on.FoundryLandmarkHides(c), "the stack's voxels show");
                foreach (int c in FoundryLandmarks.Cells(on.FoundryLandmarkPlace(1), d.Grid)) Assert.IsTrue(on.FoundryLandmarkHides(c), "a tower on other chunks stands");
                // every landmark broken: the columns are today's again
                for (int i = 1; i < n; i++) on.OnEvent(new HlEvent { Type = HlEv.ChunkBroken, A = on.FoundryLandmarkChunks(i)[0] });
                on.RemeshLandmarkColumns();
                Assert.AreEqual(0, on.FoundryLandmarksLive);
                Assert.AreEqual(off.Triangles, on.Triangles, "every replaced voxel is back in its column");
            }
            finally { Drop(off); Drop(on); }
        }

        [Test]
        public void Lod_FollowsTheKitRings_FromEachLandmarksFootprint()
        {
            DistrictView on = null;
            try
            {
                on = View(D, true);
                on.FoundryKitTick();
                foreach (var l in on.FoundryLandmarkList) Assert.AreEqual(1, l.lod, l.id + ": LOD1 before a camera is known");
                var stack = on.FoundryLandmarkPlace(0);
                on.SetKitEye(new Vector3(stack.Foot.CX, 2f, stack.Foot.CZ)); on.FoundryKitTick();
                int i = 0;
                foreach (var l in on.FoundryLandmarkList)
                {
                    var f = on.FoundryLandmarkPlace(i++).Foot;
                    float dx = Mathf.Max(Mathf.Max(f.X0 - stack.Foot.CX, 0f), stack.Foot.CX - f.X1), dz = Mathf.Max(Mathf.Max(f.Z0 - stack.Foot.CZ, 0f), stack.Foot.CZ - f.Z1);
                    int want = KitCatalog.LodFor(Mathf.Sqrt(dx * dx + dz * dz), false, 1);   // from LOD1, the slack included
                    Assert.AreEqual(want, l.lod, l.id + ": the kit's ring");
                }
                on.SetKitEye(new Vector3(5000f, 0f, 5000f)); on.FoundryKitTick();
                foreach (var l in on.FoundryLandmarkList) Assert.AreEqual(2, l.lod, l.id + ": LOD2 far off (a landmark never leaves the skyline)");
            }
            finally { Drop(on); }
        }

        [Test]
        public void TrianglesAndCasters_HoldThePlansBudget()
        {
            DistrictView on = null;
            try
            {
                on = View(D, true); on.FoundryKitTick();
                foreach (var l in on.FoundryLandmarkList)
                    for (int lod = 0; lod < 3; lod++) Assert.LessOrEqual(l.tris[lod], FoundryLandmarks.TriBudget[lod], $"{l.id} LOD{lod}");
                Assert.LessOrEqual(on.FoundryLandmarkCasters, FoundryLandmarks.MaxCasters, "at most 8 landmark casters");
                Assert.AreEqual(Mathf.Min(on.FoundryLandmarksLive, FoundryLandmarks.MaxCasters), on.FoundryLandmarkCasters, "each standing landmark casts, up to 8");
                for (int i = 0; i < on.FoundryLandmarksPlaced; i++)
                    for (int lod = 0; lod < 3; lod++)
                    {
                        var mr = on.FoundryLandmarkRenderer(i, lod); if (mr == null) continue;
                        Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, mr.shadowCastingMode);
                    }
                TestContext.WriteLine($"seed {ViewSeed}: {on.FoundryLandmarksPlaced} landmarks, triangles LOD0 {on.FoundryLandmarkTriangles(0)}, LOD1 {on.FoundryLandmarkTriangles(1)}, LOD2 {on.FoundryLandmarkTriangles(2)}, drawn now {on.FoundryLandmarkTrianglesDrawn}, casters {on.FoundryLandmarkCasters}");
                foreach (var l in on.FoundryLandmarkList) TestContext.WriteLine($"  {l.id}{(l.pending ? " (pending)" : "")}: {l.tris[0]} / {l.tris[1]} / {l.tris[2]}");
            }
            finally { Drop(on); }
        }

        [Test]
        public void TheSpireTop_IsPlaced_AndFlaggedPending()
        {
            Assert.IsTrue(FoundryLandmarks.IsPending("spire-top"), "spire-top is not a section 13 id yet");
            DistrictView on = null;
            try
            {
                on = View(D, true); int spire = 0;
                foreach (var l in on.FoundryLandmarkList)
                {
                    if (l.id == "spire-top") { spire++; Assert.IsTrue(l.pending, "flagged pending"); }
                    else Assert.IsFalse(l.pending, l.id + " is a section 13 id");
                }
                Assert.AreEqual(1, spire, "placed once, on the uplink tower");
            }
            finally { Drop(on); }
        }

        static bool AllDraw(DistrictView v, Material m)
        {
            for (int i = 0; i < v.FoundryLandmarksPlaced; i++)
                for (int lod = 0; lod < 3; lod++)
                {
                    var mr = v.FoundryLandmarkRenderer(i, lod); if (mr == null) continue;
                    foreach (var x in mr.sharedMaterials) if ((m == null && x == null) || (m != null && x != m)) return false;
                }
            return true;
        }

        static bool AnyDirty(District d) { foreach (bool b in d.Grid.Dirty) if (b) return true; return false; }

        [Test]
        public void UnderTheHologramOverride_TheLandmarksStayMounted_InItsMaterial_AndNothingRemeshes()
        {
            DistrictView on = null; var holo = new Material(Hardlight.Runtime.Feel.HlPalette.Lit);
            try
            {
                on = View(D, true); on.FoundryKitTick();
                int cell = FoundryLandmarks.Cells(on.FoundryLandmarkPlace(0), D.Grid)[0];
                Assert.IsFalse(AnyDirty(D));
                on.Override = holo; on.FoundryKitTick();
                Assert.IsTrue(on.FoundryLandmarksHolo); Assert.IsTrue(AllDraw(on, holo), "every landmark renderer draws the hologram");
                Assert.IsTrue(on.FoundryLandmarkHides(cell), "the voxels stay out"); Assert.IsFalse(AnyDirty(D), "no column is queued for a remesh");
                on.Override = null; on.FoundryKitTick();
                Assert.IsFalse(on.FoundryLandmarksHolo); Assert.IsFalse(AllDraw(on, holo), "their own materials back");
                Assert.AreSame(on.FoundryKitSetMaterial, on.FoundryLandmarkRenderer(0, 1).sharedMaterials[0]);
                Assert.IsFalse(AnyDirty(D), "closing remeshes nothing either");
            }
            finally { Drop(on); Object.DestroyImmediate(holo); }
        }

        [Test]
        public void UnderTheNetsightColumnSwap_TheLandmarksDrawTheHologram_AndTheProbeIsOffTheirColumns()
        {
            DistrictView on = null; var holo = new Material(Hardlight.Runtime.Feel.HlPalette.Lit) { name = "holo" };
            try
            {
                on = View(D, true); on.FoundryKitTick();
                Assert.IsFalse(on.FoundryKitProbeOnLandmark, "the kit's hologram probe is not on a landmark column");
                var swap = new ColumnSwap(); swap.Begin(on.transform, holo);
                on.FoundryKitTick();
                Assert.IsTrue(on.FoundryKitHidden, "the skins hide"); Assert.IsTrue(on.FoundryLandmarksHolo);
                Assert.IsTrue(AllDraw(on, holo), "the landmarks draw the swap's hologram"); Assert.IsFalse(AnyDirty(D));
                swap.End(); on.FoundryKitTick();
                Assert.IsFalse(on.FoundryKitHidden); Assert.IsFalse(on.FoundryLandmarksHolo);
                Assert.AreSame(on.FoundryKitSetMaterial, on.FoundryLandmarkRenderer(0, 1).sharedMaterials[0], "their own materials back");
                Assert.IsFalse(AnyDirty(D));
            }
            finally { Drop(on); Object.DestroyImmediate(holo); }
        }

        [Test]
        public void AChunkFall_UnderTheStack_ShowsItsVoxels_AndTheMeshGoesOnceTheyAreBack()
        {
            DistrictView on = null;
            try
            {
                on = View(D, true);
                var stack = on.FoundryLandmarkPlace(0); Assert.AreEqual(LandmarkKind.SmelterStack, stack.Kind);
                int n = on.FoundryLandmarksLive;
                on.OnEvent(new HlEvent { Type = HlEv.ChunkFall, A = on.FoundryLandmarkChunks(0)[0] });
                on.FoundryKitTick();
                Assert.AreEqual(n - 1, on.FoundryLandmarksLive);
                foreach (int c in FoundryLandmarks.Cells(stack, D.Grid)) Assert.IsFalse(on.FoundryLandmarkHides(c), "the stack's voxels show (and fall)");
                Assert.IsTrue(on.FoundryLandmarkDrawn(0));
                on.RemeshLandmarkColumns(); on.FoundryKitTick();
                Assert.IsFalse(on.FoundryLandmarkDrawn(0));
            }
            finally { Drop(on); }
        }

        [Test]
        public void LandmarksOff_IsSkinModeOnly_AndNoColumnLosesAVoxel()
        {
            bool old = DistrictView.LandmarksOn; DistrictView off = null, on = null;
            try
            {
                off = View(D, false);
                DistrictView.LandmarksOn = false; on = View(D, true);
                Assert.IsTrue(on.FoundryKitMounted); Assert.AreEqual(0, on.FoundryLandmarksPlaced);
                Assert.AreEqual(off.Triangles, on.Triangles);
            }
            finally { DistrictView.LandmarksOn = old; Drop(off); Drop(on); }
        }

        [Test]
        public void LookKitOff_UnmountsTheLandmarks_AndTheirVoxelsShow()
        {
            DistrictView on = null; bool old = LookProfile.Kit;
            try
            {
                on = View(D, true);
                int cell = FoundryLandmarks.Cells(on.FoundryLandmarkPlace(0), D.Grid)[0];
                Assert.IsTrue(on.FoundryLandmarkHides(cell));
                LookProfile.Kit = false; on.FoundryKitLookChanged();
                Assert.AreEqual(0, on.FoundryLandmarksPlaced); Assert.IsFalse(on.FoundryLandmarkHides(cell));
                Assert.IsNull(on.transform.Find("foundry landmarks"));
            }
            finally { LookProfile.Kit = old; Drop(on); }
        }

        [Test]
        public void StateLandmarks_GlowGovRed_AndFoundryLandmarks_GlowTheKitAmber()
        {
            DistrictView on = null;
            try
            {
                on = View(D, true);
                for (int i = 0; i < on.FoundryLandmarksPlaced; i++)
                {
                    var lp = on.FoundryLandmarkPlace(i); var mr = on.FoundryLandmarkRenderer(i, 0); if (mr == null) continue;
                    var mats = mr.sharedMaterials;
                    Assert.AreSame(on.FoundryKitSetMaterial, mats[0], lp.Id + ": the kit's set material");
                    if (mats.Length < 2) continue;
                    if (lp.State) { var c = mats[1].GetColor("_BaseColor"); Assert.Greater(c.r, 0.5f); Assert.Less(c.g, 0.3f, lp.Id + ": GovRed glow"); var gr = Hardlight.Runtime.Feel.HlPalette.GovRed; Assert.AreEqual(gr.r, c.r, 0.01f, "one GovRed: HlPalette's"); Assert.AreEqual(gr.g, c.g, 0.01f); Assert.AreEqual(gr.b, c.b, 0.01f); }
                    else Assert.AreSame(on.FoundryKitGlowMaterial, mats[1], lp.Id + ": the kit amber glow");
                }
            }
            finally { Drop(on); }
        }
    }
}
