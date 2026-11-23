using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;
using Object = UnityEngine.Object;

namespace Hardlight.Tests
{
    // The Foundry industrial floor, slice F1 (design/plans/2026-11-22-foundry-industrial-floor.md item 4; the look paper's s4 and s8; the zones
    // paper's FG checks that a plan can answer without a capture): GroundPlan is pure and seeded, every street cell has one zone, the joints sit
    // on the 8 m world lattice, trenches never end open, the rail track is one connected line, stains sit near their causes, paint stays under
    // each zone's cap, GovRed only by the State's rects, the floor never competes with a gameplay ring, the pieces stay low and off the lanes;
    // the view adds no material and no draw call, the sim hash is the same with the floor on and off, and the Undercity is untouched.
    public sealed class HardlightFoundryGroundTests
    {
        const int ViewSeed = 4242;
        static readonly int[] Seeds = { 1, 2, 3, 5, 8, 13, 21, 34, 55, 4242 };

        sealed class Rec { public FoundryLevel F; public KitPlanResult Kit; public GroundPlanResult G; }
        static readonly Dictionary<int, Rec> cache = new Dictionary<int, Rec>();
        static Rec Of(int seed)
        {
            if (cache.TryGetValue(seed, out var r)) return r;
            var f = FoundryGen.Generate(seed); var kit = KitPlan.Build(f, seed);
            r = new Rec { F = f, Kit = kit, G = GroundPlan.Build(f, seed, kit) };
            cache[seed] = r; return r;
        }

        static District shared;
        static District D => shared ?? (shared = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt));

        [SetUp] public void Defaults() { GroundPlan.On = true; LookProfile.Ground = true; }
        [TearDown] public void Back() { GroundPlan.On = true; LookProfile.Ground = true; BoardPalette.FoundryGround = false; }
        [OneTimeTearDown] public void Forget() { cache.Clear(); shared = null; KitMeshes.ResetSources(); KitMeshes.SetStrips(null); KitCover.Forget(); BoardPalette.FoundryGround = false; }

        static DistrictView View(District d, bool ground, bool kit = true)
        {
            bool oldK = LookProfile.Kit, oldG = LookProfile.Ground; LookProfile.Kit = kit; LookProfile.Ground = ground;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.Init(d); } finally { LookProfile.Kit = oldK; LookProfile.Ground = oldG; }
            return dv;
        }
        static void Drop(DistrictView dv) { if (dv == null) return; dv.ReleaseFoundryKit(); Object.DestroyImmediate(dv.gameObject); }

        static Rect2 CellRect(int cx, int cz) => new Rect2(cx * 8, cz * 8, cx * 8 + 8, cz * 8 + 8);

        // ---- FG1: the zone map

        [Test]
        public void FG1_EveryCellHasOneZone_WaterIsTheWaterInk_AndConvoyCellsLieOnTheLaneOrAPlaza()
        {
            foreach (int seed in Seeds)
            {
                var r = Of(seed); var p = r.F.Profile; var lane = FoundryStructure.LaneBand(p);
                Assert.AreEqual((p.L + 7) / 8, r.G.W); Assert.AreEqual((p.D + 7) / 8, r.G.D);
                for (int cz = 0; cz < r.G.D; cz++)
                    for (int cx = 0; cx < r.G.W; cx++)
                    {
                        var c = r.G.At(cx, cz); int x = cx * 8 + 4, z = cz * 8 + 4;
                        Assert.AreNotEqual(GroundZone.None, c.Zone, $"seed {seed} cell {cx},{cz}");
                        Assert.AreEqual(r.F.Level.Grid.Get(x, 0, z) == RInk.Indigo, c.Zone == GroundZone.Water, $"seed {seed} cell {cx},{cz}: water is the dock's water ink");
                        if (c.Zone == GroundZone.Convoy)
                        {
                            bool on = false; foreach (var q in lane) on |= q.Contains(x, z); foreach (var pl in p.StopPlaza) on |= pl.Contains(x, z);
                            Assert.IsTrue(on, $"seed {seed} cell {cx},{cz}: a Convoy cell is on the lane or a plaza");
                        }
                        if (c.Zone == GroundZone.Water) Assert.AreEqual(GroundPlan.Water, c.Base);
                    }
            }
        }

        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void FG1_TheZonesFollowTheProfile_StreetsRailYardsQuayStateAndHousing()
        {
            var r = Of(ViewSeed); var p = r.F.Profile;
            GroundZone At(int x, int z) => r.G.At(x / 8, z / 8).Zone;
            Assert.AreEqual(GroundZone.Street, At(300, 100), "the avenue's south kerb row, off the lane, is a street");
            Assert.AreEqual(GroundZone.Convoy, At(300, 66), "the run under the Convoy lane");
            Assert.AreEqual(GroundZone.RailYard, At(20, 26), "the spur's band west of the depot");
            Assert.AreEqual(GroundZone.Water, At(588, 104), "the dock's water");
            Assert.AreEqual(GroundZone.Housing, At(p.HousingAt[0].CX, p.HousingAt[0].CZ));
            Assert.AreEqual(GroundZone.Assembly, At(470, 150), "the D5 test yard");
        }

        // ---- FG2: joints on the 8 m world lattice; a joint is dropped only at a wall foot

        [Test]
        public void FG2_JointsSitOnTheWorldLattice_AndAreDroppedOnlyWhereAWallStandsAtTheBorder()
        {
            var r = Of(ViewSeed); var g = r.F.Level.Grid; int dropped = 0;
            Assert.AreEqual(8, GroundPlan.Cell, "the slab is the mech unit, anchored at the grid origin (cell cx starts at x = 8 cx)");
            for (int cz = 0; cz < r.G.D; cz++)
                for (int cx = 0; cx < r.G.W; cx++)
                {
                    var c = r.G.At(cx, cz);
                    foreach (int side in new[] { GroundPlan.East, GroundPlan.West, GroundPlan.North, GroundPlan.South })
                    {
                        if ((c.DropJoints & side) == 0) continue;
                        dropped++;
                        bool vertical = side == GroundPlan.East || side == GroundPlan.West;
                        int b = side == GroundPlan.East ? cx * 8 + 8 : side == GroundPlan.West ? cx * 8 : side == GroundPlan.North ? cz * 8 + 8 : cz * 8;
                        bool wall = false;
                        for (int k = 0; k < 8 && !wall; k++)
                            for (int d = -2; d <= 1 && !wall; d++)
                            {
                                int x = vertical ? b + d : cx * 8 + k, z = vertical ? cz * 8 + k : b + d;
                                if (x >= 0 && z >= 0 && x < g.W && z < g.D && g.Get(x, 1, z) != 0) wall = true;
                            }
                        Assert.IsTrue(wall, $"cell {cx},{cz} drops its {side} joint with no wall at the border");
                    }
                }
            Assert.Greater(dropped, 0, "some joints meet a wall foot");
            Assert.Less(dropped, r.G.W * r.G.D, "most joints are drawn");
        }

        [Test]
        public void TheTileTurn_PutsTheTilesBottomEdgeOnTheNamedSide_TheShadersTwin()
        {
            for (int rot = 0; rot < 4; rot++)
            {
                // a point 0.5 m inside the side the turn names must land on the tile's bottom edge (v near 8)
                int side = GroundPlan.SideOfRot(rot);
                float lx = side == 1 ? 7.5f : side == 3 ? 0.5f : 4f, lz = side == 0 ? 0.5f : side == 2 ? 7.5f : 4f;
                GroundPlan.TileOf(lx, lz, rot, false, out float tu, out float tv);
                Assert.AreEqual(7.5f, tv, 1e-4f, $"turn {rot}");
                Assert.AreEqual(4f, tu, 1e-4f, $"turn {rot}");
            }
            foreach (int s in new[] { GroundPlan.South, GroundPlan.East, GroundPlan.North, GroundPlan.West })
                Assert.AreEqual(s, new[] { GroundPlan.South, GroundPlan.East, GroundPlan.North, GroundPlan.West }[GroundPlan.RotFacing(s)]);
            var src = System.IO.File.ReadAllText(System.IO.Path.Combine(Application.dataPath, "Hardlight/Shaders/HlGround.hlsl"));
            StringAssert.Contains("r < 1.5 ? float2(p.y, -p.x)", src, "the shader's turn is GroundPlan.TileOf's");
            StringAssert.Contains("float2 t = float2(mir ? -q.x : q.x, -q.y); return t + 4.0;", src);
            StringAssert.Contains("* 0.6;   // GroundPlan.PaintMax", src);
            Assert.AreEqual(0.6f, GroundPlan.PaintMax);
        }

        // ---- FG7: trenches never end open, never in a street, lane, plaza or quiet cell

        [Test]
        public void FG7_EveryTrenchIsClosedAtBothEndsByAHousing_AndRunsOnlyInYards()
        {
            int trenches = 0;
            foreach (int seed in Seeds)
            {
                var r = Of(seed);
                foreach (var t in r.G.Trenches)
                {
                    trenches++;
                    Assert.GreaterOrEqual(t.A1 - t.A0, GroundPlan.TrenchMin, $"seed {seed}");
                    int ends = 0;
                    foreach (var p in r.G.Pieces)
                    {
                        if (p.Kind != GroundPieceKind.TrenchEnd) continue;
                        GroundPlan.Footprint(p, out float x0, out float z0, out float x1, out float z1);
                        float a0 = t.AlongX ? x0 : z0, a1 = t.AlongX ? x1 : z1, b0 = t.AlongX ? z0 : x0, b1 = t.AlongX ? z1 : x1;
                        bool across = Math.Abs((b0 + b1) * 0.5f - t.Line) < 0.01f && b1 - b0 >= 2f * GroundPlan.TrenchHalf - 0.4f;
                        if (across && (Math.Abs(a0 - t.A0) < 0.01f || Math.Abs(a1 - t.A1) < 0.01f)) ends++;
                    }
                    Assert.AreEqual(2, ends, $"seed {seed}: the trench at {t.Line} ({t.A0}-{t.A1}) has a housing on each end (never open)");
                    for (float a = t.A0 + GroundPlan.TrenchEndLen; a < t.A1 - GroundPlan.TrenchEndLen; a += 1f)
                    {
                        int x = (int)(t.AlongX ? a : t.Line), z = (int)(t.AlongX ? t.Line : a);
                        var c = r.G.At(x / 8, z / 8);
                        Assert.IsTrue(c.Zone == GroundZone.WorksYard || c.Zone == GroundZone.FurnaceApron || c.Zone == GroundZone.PlantEdge || c.Zone == GroundZone.Assembly || c.Zone == GroundZone.StateApron,
                            $"seed {seed}: trench metre {x},{z} lies in {c.Zone}");
                        Assert.IsFalse(c.Clear, $"seed {seed}: trench metre {x},{z} near a gameplay mark");
                        bool drawn = (c.S0.Trench && c.S0.Line == t.Line) || (c.S1.Trench && c.S1.Line == t.Line);
                        Assert.IsTrue(drawn, $"seed {seed}: the cell under trench metre {x},{z} draws it");
                    }
                }
            }
            Assert.Greater(trenches, Seeds.Length, "the halls get wall trenches");
        }

        // ---- FG9: the rail track is one connected line from the grid edge to the buffer

        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void FG9_TheRailTrackConnects_FromTheGridEdgeThroughBothCurvesToTheBufferStop()
        {
            var r = Of(ViewSeed); var rails = r.G.Rails; var p = r.F.Profile;
            Assert.AreEqual(p.Rail.Length - 1 + p.Rail.Length - 2, rails.Count, "a straight a leg and a curve a corner");
            var ends = new List<Vector2>();
            foreach (var s in rails) { GroundPlan.Ends(s, out float ax, out float az, out float bx, out float bz); ends.Add(new Vector2(ax, az)); ends.Add(new Vector2(bx, bz)); }
            int open = 0;
            for (int i = 0; i < ends.Count; i++)
            {
                bool met = false;
                for (int j = 0; j < ends.Count; j++) if (j / 2 != i / 2 && (ends[i] - ends[j]).sqrMagnitude < 1e-4f) met = true;
                if (met) continue;
                open++;
                bool edge = ends[i].x <= 0.01f || ends[i].y <= 0.01f || ends[i].x >= p.L - 0.01f || ends[i].y >= p.D - 0.01f;
                bool buffer = false;
                foreach (var pc in r.G.Pieces) if (pc.Kind == GroundPieceKind.BufferStop) { GroundPlan.Footprint(pc, out float x0, out float z0, out float x1, out float z1); buffer |= ends[i].x >= x0 - 0.01f && ends[i].x <= x1 + 0.01f && ends[i].y >= z0 && ends[i].y <= z1; }
                Assert.IsTrue(edge || buffer, $"rail end {ends[i]} meets another, the grid edge or the buffer stop");
            }
            Assert.AreEqual(2, open, "one track: two ends");
            // every metre of the sim's centreline lies in a cell that draws a rail strip
            for (int i = 0; i + 1 < p.Rail.Length; i++)
            {
                int[] a = p.Rail[i], b = p.Rail[i + 1];
                int n = Math.Max(Math.Abs(b[0] - a[0]), Math.Abs(b[1] - a[1]));
                for (int k = 8; k < n - 8; k++)
                {
                    float x = a[0] + (b[0] - a[0]) * (float)k / n, z = a[1] + (b[1] - a[1]) * (float)k / n;
                    var c = r.G.At((int)x / 8, (int)z / 8);
                    bool rail = (c.S0.Kind != GroundStripKind.None && !c.S0.Trench) || (c.S1.Kind != GroundStripKind.None && !c.S1.Trench);
                    Assert.IsTrue(rail, $"the rail at {x},{z} is drawn");
                }
            }
        }

        [Test]
        public void TheRailCrossing_IsMarkedByHazardBandsFacingTheTrack()
        {
            var r = Of(ViewSeed); int bands = 0;
            for (int cz = 0; cz < r.G.D; cz++)
                for (int cx = 0; cx < r.G.W; cx++)
                {
                    var c = r.G.At(cx, cz);
                    if (c.Overlay != GroundOverlay.Hazard || c.Gov) continue;
                    if (c.Zone != GroundZone.Street && c.Zone != GroundZone.Convoy) continue;
                    // a street hazard band is either at the quay edge (east edge) or beside a rail cell on the side it faces
                    int side = GroundPlan.SideOfRot(c.OvRot); int nx = cx + (side == 1 ? 1 : side == 3 ? -1 : 0), nz = cz + (side == 2 ? 1 : side == 0 ? -1 : 0);
                    if (cx == r.G.W - 1 && side == 1) continue;
                    if (!r.G.In(nx, nz)) continue;
                    var o = r.G.At(nx, nz);
                    if (o.Zone == GroundZone.Water) continue;
                    Assert.IsTrue(o.S0.Kind != GroundStripKind.None && !o.S0.Trench, $"cell {cx},{cz}: a street hazard band faces the track");
                    bands++;
                }
            Assert.GreaterOrEqual(bands, 2, "the spur's crossing of the run is banded on both sides");
        }

        // ---- FG11 and FG4: stains near their causes; paint under each zone's cap; GovRed only on State ground

        [Test]
        public void FG11_StainsStayUnderEachZonesCap_AndMostLieNearACause()
        {
            int all = 0, near = 0;
            foreach (int seed in Seeds)
            {
                var r = Of(seed);
                var cells = new Dictionary<GroundZone, int>(); var stains = new Dictionary<GroundZone, int>();
                for (int cz = 0; cz < r.G.D; cz++)
                    for (int cx = 0; cx < r.G.W; cx++)
                    {
                        var c = r.G.At(cx, cz);
                        cells.TryGetValue(c.Zone, out int n); cells[c.Zone] = n + 1;
                        if (c.Overlay != GroundOverlay.Stain) continue;
                        stains.TryGetValue(c.Zone, out int s); stains[c.Zone] = s + 1;
                        all++; if (GroundPlan.NearCause(r.G, r.F, cx, cz)) near++;
                    }
                foreach (var kv in stains)
                    if (cells[kv.Key] >= 40) Assert.LessOrEqual(kv.Value * 100f / cells[kv.Key], GroundPlan.StainCap(kv.Key), $"seed {seed}: {kv.Key} stain coverage");
            }
            Assert.Greater(all, 0);
            Assert.GreaterOrEqual(near * 100 / all, 60, "at least 60 % of stains lie by a cause (door, track, trench, drain, truck spot)");
        }

        [Test]
        public void FG4_PaintStaysUnderEachZonesCap_IsWorn_AndGovRedIsOnlyBesideTheStatesRects()
        {
            foreach (int seed in Seeds)
            {
                var r = Of(seed);
                var area = new Dictionary<GroundZone, float>(); var cells = new Dictionary<GroundZone, int>();
                for (int cz = 0; cz < r.G.D; cz++)
                    for (int cx = 0; cx < r.G.W; cx++)
                    {
                        var c = r.G.At(cx, cz);
                        cells.TryGetValue(c.Zone, out int n); cells[c.Zone] = n + 1;
                        area.TryGetValue(c.Zone, out float a); area[c.Zone] = a + GroundPlan.PaintArea(c);
                        if (c.Gov)
                        {
                            bool beside = false; var cr = CellRect(cx, cz);
                            foreach (var s in r.F.StateRects) beside |= s.Grow(10).Overlaps(cr);
                            Assert.IsTrue(beside, $"seed {seed} cell {cx},{cz}: GovRed only by a State rect");
                            Assert.AreEqual(GroundOverlay.Hazard, c.Overlay);
                        }
                    }
                foreach (var n in r.G.Numerals) { area.TryGetValue(n.Zone, out float a); area[n.Zone] = a + GroundPlan.NumeralPaint(n); }   // F1b: numbers are strips
                foreach (var kv in area)
                {
                    if (cells[kv.Key] < 20 || kv.Key == GroundZone.Water) continue;
                    float pct = kv.Value * 100f / (cells[kv.Key] * 64f);
                    Assert.LessOrEqual(pct, GroundPlan.PaintCap(kv.Key), $"seed {seed}: {kv.Key} paint {pct:0.0} %");
                    Assert.LessOrEqual(pct, 12f, "no zone over 12 %");
                }
            }
            Assert.LessOrEqual(GroundPlan.PaintMax, 0.6f, "paint is worn: never a full key colour");
        }

        // ---- the floor never competes with a gameplay ring; it never draws a ring itself

        [Test]
        public void QuietCells_AroundTruckSpotsRingsAndPads_CarryNoPaintAndNoOverlay()
        {
            foreach (int seed in Seeds)
            {
                var r = Of(seed); var p = r.F.Profile;
                foreach (var t in p.TruckAt) Assert.IsTrue(r.G.At(t[0] / 8, t[1] / 8).Clear, $"seed {seed}: the truck spot {t[0]},{t[1]}");
                foreach (var cs in p.ControlAt) foreach (var c in cs) Assert.IsTrue(r.G.At(c[0] / 8, c[1] / 8).Clear, $"seed {seed}: the control spot {c[0]},{c[1]}");
                foreach (var c in r.G.Cells)
                    if (c.Clear) { Assert.AreEqual(GroundOverlay.None, c.Overlay, $"seed {seed}: a quiet cell has no overlay"); Assert.IsFalse(c.Gov); }
            }
        }

        // ---- the pieces: low, off the lanes and streets, on free floor

        [Test]
        public void ThePieces_AreUnder1p2m_OffTheLaneAndStreets_OnFreeFloor_AndSparing()
        {
            foreach (int seed in Seeds)
            {
                var r = Of(seed); var p = r.F.Profile; var lane = FoundryStructure.LaneBand(p); var g = r.F.Level.Grid;
                Assert.LessOrEqual(r.G.Pieces.FindAll(q => q.Kind != GroundPieceKind.TrenchOpen && q.Kind != GroundPieceKind.Dock).Count, 160, $"seed {seed}: sparing");
                foreach (var pc in r.G.Pieces)
                {
                    if (pc.Kind == GroundPieceKind.TrenchOpen || pc.Kind == GroundPieceKind.Dock) continue;   // slice F2: skins of voxel truth (HardlightFoundryTrenchTests)
                    GroundPlan.PieceSize(pc.Kind, out _, out _, out float h);
                    Assert.LessOrEqual(h, 1.2f, "under a mech's knee (the zones paper's D cap)");
                    GroundPlan.Footprint(pc, out float x0, out float z0, out float x1, out float z1);
                    for (int z = (int)Math.Floor(z0); z < (int)Math.Ceiling(z1); z++)
                        for (int x = (int)Math.Floor(x0); x < (int)Math.Ceiling(x1); x++)
                        {
                            Assert.AreEqual(0, g.Get(x, 1, z), $"seed {seed}: {pc.Name} at {x},{z} stands on open floor");
                            foreach (var q in lane) Assert.IsFalse(q.Contains(x, z), $"seed {seed}: {pc.Name} at {x},{z} in the Convoy lane");
                            if (pc.Kind == GroundPieceKind.Bollard || pc.Kind == GroundPieceKind.BufferStop) continue;   // bollards at plaza corners and the dock edge; the buffer on the track's end
                            foreach (var s in p.Streets) Assert.IsFalse(s.Area.Contains(x, z), $"seed {seed}: {pc.Name} at {x},{z} in {s.Name}");
                        }
                }
            }
        }

        [Test]
        public void TheGroundPieceGlbs_ReachTheRuntime_AtTheirSizes()
        {
            foreach (var k in new[] { GroundPieceKind.Plinth, GroundPieceKind.Bollard, GroundPieceKind.PumpStub, GroundPieceKind.TrenchEnd, GroundPieceKind.BufferStop })
            {
                var name = "kit-g-" + GroundPlan.PieceName(k) + "-lod0";
                var size = KitMeshes.GroundSize(name); var lo = KitMeshes.GroundLow(name);
                GroundPlan.PieceSize(k, out float w, out float d, out float h);
                Assert.Greater(size.y, 0f, name + " is in HlMeshRefs");
                Assert.AreEqual(GlbHeight(GroundPlan.PieceName(k)), size.y, 0.02f, name + " height is ground-pieces.json's");
                Assert.LessOrEqual(size.y, h + 0.02f, name + " is no taller than its PieceSize");
                Assert.LessOrEqual(size.y, 1.2f, name + " under the D cap"); Assert.LessOrEqual(size.x, w + 0.02f, name + " along"); Assert.LessOrEqual(size.z, d + 0.02f, name + " across");
                Assert.GreaterOrEqual(lo.x, -0.02f, name + " on +x"); Assert.GreaterOrEqual(lo.z, -0.02f, name + " on +z"); Assert.GreaterOrEqual(lo.y, -0.02f, name + " on the ground");
            }
            var atlas = HlMeshRefs.Texture(DistrictView.GroundAtlasName);
            Assert.IsNotNull(atlas, "atlas G is in HlMeshRefs");
            Assert.IsFalse(atlas.isDataSRGB, "atlas G is data: imported linear");
            Assert.IsTrue(atlas.width == 2048 || atlas.width == 1024, $"atlas G is 2048 (1024 under the WebGL override), got {atlas.width}");
        }

        // The piece's real mesh height from art/hardlight/kit/foundry/blender/ground/ground-pieces.json (bounds0, the top y).
        static float GlbHeight(string key)
        {
            string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../art/hardlight/kit/foundry/blender/ground/ground-pieces.json"));
            string t = System.IO.File.ReadAllText(path);
            int i = t.IndexOf("\"" + key + "\"", StringComparison.Ordinal); Assert.GreaterOrEqual(i, 0, key + " is in ground-pieces.json");
            i = t.IndexOf("\"bounds0\"", i, StringComparison.Ordinal) + 9;   // past the name (its own 0 is no number)
            var m = System.Text.RegularExpressions.Regex.Matches(t.Substring(i, 200), @"-?\d+(\.\d+)?");
            return float.Parse(m[4].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        // ---- FG3 tone, FG5 numbers, FG6 quay edge, FG8 drains

        [Test]
        public void FG3_EverySlabsToneLiesInItsZonesBand_AndNeighboursMostlyDiffer()
        {
            foreach (int seed in Seeds)
            {
                var g = Of(seed).G; int pairs = 0, same = 0;
                for (int cz = 0; cz < g.D; cz++)
                    for (int cx = 0; cx < g.W; cx++)
                    {
                        var c = g.At(cx, cz); if (c.Zone == GroundZone.Water || c.Zone == GroundZone.None) continue;
                        int zt = GroundPlan.ZoneTone(c.Zone);
                        Assert.GreaterOrEqual(c.Tone, zt - GroundPlan.ToneLow, $"seed {seed}: cell {cx},{cz} ({c.Zone}) tone");
                        Assert.LessOrEqual(c.Tone, zt + GroundPlan.ToneHigh, $"seed {seed}: cell {cx},{cz} ({c.Zone}) tone");
                        foreach (var (nx, nz) in new[] { (cx - 1, cz), (cx, cz - 1) })
                            if (g.In(nx, nz) && g.At(nx, nz).Zone != GroundZone.Water) { pairs++; if (g.At(nx, nz).Tone == c.Tone) same++; }
                    }
                Assert.LessOrEqual(same, pairs / 20, $"seed {seed}: {same} of {pairs} neighbour pairs share a tone (the bump keeps it under 5 %)");
            }
        }

        static bool Yardish(GroundZone z) => z == GroundZone.WorksYard || z == GroundZone.FurnaceApron || z == GroundZone.PlantEdge || z == GroundZone.Assembly || z == GroundZone.StateApron;

        // F1b: the numbers are 2.4 x 6 m glyphs placed in world metres before their door (F1's 1.6 x 4 m cell digits were cut by the wall and
        // read only from overhead), facing the approach, drawn as a strip by every cell the panel covers, never crossed by a trench
        [Test]
        public void FG5_BayNumbers_Are2p4x6mBeforeTheirDoor_FacingTheApproach_InYardsOnly_UniqueInAZone()
        {
            int total = 0, big = 0;
            foreach (int seed in Seeds)
            {
                var r = Of(seed); var g = r.G; var ds = GroundPlan.DoorsOf(r.Kit); var seen = new HashSet<(GroundZone, int)>();
                Assert.AreEqual(g.Numbers, g.Numerals.Count, $"seed {seed}: the plan counts its numbers");
                Assert.AreEqual(0, CountDigits(g), $"seed {seed}: F1's cell digits are gone");
                foreach (var n in g.Numerals)
                {
                    total++; if (n.H == GroundPlan.NumeralH) big++;
                    Assert.IsTrue(n.H == GroundPlan.NumeralH || n.H == GroundPlan.NumeralHSmall, $"seed {seed}: glyph height {n.H}");
                    Assert.IsTrue(Yardish(n.Zone), $"seed {seed}: a bay number in {n.Zone}");
                    Assert.IsTrue(seen.Add((n.Zone, n.Num)), $"seed {seed}: bay {n.Num} twice in {n.Zone}");
                    bool found = false;
                    foreach (var d in ds)
                    {
                        bool at = false; int rx = d.Ox, rz = d.Oz;
                        GroundPlan.ReadFrom(r.F, d, out int ax, out int az);
                        foreach (var (sx, sz) in new[] { (d.Ox, d.Oz), (ax, az) })
                            foreach (float inset in GroundPlan.NumeralInsets(r.F, d))
                            {
                                GroundPlan.NumeralRect(d, n.H, inset, sx, sz, out float x0, out float z0, out float x1, out float z1, out _, out _);
                                if (Math.Abs(x0 - n.X0) <= 0.01f && Math.Abs(z0 - n.Z0) <= 0.01f && Math.Abs(x1 - n.X1) <= 0.01f && Math.Abs(z1 - n.Z1) <= 0.01f) { at = true; rx = sx; rz = sz; }
                            }
                        if (!at) continue;
                        found = true;
                        int side = rx > 0 ? GroundPlan.East : rx < 0 ? GroundPlan.West : rz > 0 ? GroundPlan.North : GroundPlan.South;
                        Assert.AreEqual(GroundPlan.RotFacing(side), n.Rot, $"seed {seed}: bay {n.Num} reads from the approach (its bottom toward it: the door's front, or a dock's main approach)");
                        bool front = rx == d.Ox && rz == d.Oz;
                        if (!front) Assert.GreaterOrEqual(GroundPlan.DockOf(r.F, d), 0, $"seed {seed}: only a dock's number reads from along its wall");
                        float along = d.Ox != 0 ? n.Z1 - n.Z0 : n.X1 - n.X0, deep = d.Ox != 0 ? n.X1 - n.X0 : n.Z1 - n.Z0;
                        Assert.AreEqual(front ? 0.8f * n.H : n.H, along, 0.01f, "two 0.4 H glyphs along their reading line"); Assert.AreEqual(front ? n.H : 0.8f * n.H, deep, 0.01f);
                        float near = d.Ox > 0 ? n.X0 - d.Cx : d.Ox < 0 ? d.Cx - n.X1 : d.Oz > 0 ? n.Z0 - d.Cz : d.Cz - n.Z1;
                        // slice F2: at the door's apron inside the wall trench, past it, or on a dock's apron for a dock door
                        float want = GroundPlan.DockOf(r.F, d) >= 0 ? GroundPlan.NumeralDock : Math.Abs(near - GroundPlan.NumeralOut) < 0.01f ? GroundPlan.NumeralOut : GroundPlan.NumeralIn;
                        Assert.AreEqual(want, near, 0.01f, "the glyph box starts at the door's apron, past its trench, or on its dock's apron");
                    }
                    Assert.IsTrue(found, $"seed {seed}: bay {n.Num} stands before a loading door");
                    float m = GroundPlan.NumeralPad;
                    for (float z = n.Z0 - m + 0.25f; z < n.Z1 + m; z += 0.5f)
                        for (float x = n.X0 - m + 0.25f; x < n.X1 + m; x += 0.5f)
                        {
                            var c = g.At((int)x / 8, (int)z / 8);
                            bool drawn = (c.S0.Kind == GroundStripKind.Numeral && c.S0.Num == n.Num && c.S0.Cx == n.Cx) || (c.S1.Kind == GroundStripKind.Numeral && c.S1.Num == n.Num && c.S1.Cx == n.Cx);
                            Assert.IsTrue(drawn, $"seed {seed}: the cell under bay {n.Num}'s panel at {x},{z} draws it");
                            Assert.IsFalse(c.Clear, $"seed {seed}: bay {n.Num} near a gameplay mark");
                        }
                    foreach (var t in g.Trenches)
                    {
                        float tx0 = t.AlongX ? t.A0 : t.Line - GroundPlan.TrenchHalf, tx1 = t.AlongX ? t.A1 : t.Line + GroundPlan.TrenchHalf;
                        float tz0 = t.AlongX ? t.Line - GroundPlan.TrenchHalf : t.A0, tz1 = t.AlongX ? t.Line + GroundPlan.TrenchHalf : t.A1;
                        Assert.IsFalse(tx0 < n.X1 + m && n.X0 - m < tx1 && tz0 < n.Z1 + m && n.Z0 - m < tz1, $"seed {seed}: a trench crosses bay {n.Num}");
                    }
                }
            }
            Assert.Greater(total, Seeds.Length * 10, "most loading doors get a number");
            Assert.GreaterOrEqual(big * 100 / total, 80, "most numbers are the full 2.4 x 6 m glyphs");
        }

        // F1b ran trenches along the halls, the shed and the smelter from a view walk; slice F2 moved them into Gen (FoundryGround: the halls',
        // shed's and smelter's faces, as voxels), so the plan's runs are Gen's exactly and every seed still shows them along most halls
        [Test]
        public void F1b_WallTrenchesAreGensRuns_AlongMostHalls_OnEverySeed()
        {
            int shedOrSmelter = 0;
            foreach (int seed in Seeds)
            {
                var r = Of(seed);
                Assert.AreEqual(r.F.Trenches.Count, r.G.Trenches.Count, $"seed {seed}: the plan draws Gen's runs, no more");
                Assert.GreaterOrEqual(r.G.Trenches.Count, TrenchRunsMin, $"seed {seed}: wall trenches");
                var halls = new HashSet<int>(); foreach (var t in r.G.Trenches) if (t.Hall < r.F.Halls.Count) halls.Add(t.Hall);
                Assert.GreaterOrEqual(halls.Count * 2, r.F.Halls.Count, $"seed {seed}: at least half the halls have a wall trench");
                foreach (var t in r.G.Trenches) if (t.Hall >= r.F.Halls.Count) shedOrSmelter++;
            }
            Assert.Greater(shedOrSmelter, 0, "F1b's shed and smelter wall trenches are back (FoundryGround.TrenchRects)");
        }
        const int TrenchRunsMin = 6;

        static int CountDigits(GroundPlanResult g) { int n = 0; foreach (var c in g.Cells) if (c.Overlay == GroundOverlay.Digits) n++; return n; }

        [Test]
        public void FG6_EveryQuayCellOverWater_IsBandedUnlessAMarkIsNear()
        {
            int edge = 0;
            foreach (int seed in Seeds)
            {
                var g = Of(seed).G;
                for (int cz = 0; cz < g.D; cz++)
                    for (int cx = 0; cx < g.W; cx++)
                    {
                        if (g.At(cx, cz).Zone != GroundZone.Water) continue;
                        foreach (var (nx, nz) in new[] { (cx + 1, cz), (cx - 1, cz), (cx, cz + 1), (cx, cz - 1) })
                        {
                            if (!g.In(nx, nz)) continue; var o = g.At(nx, nz); if (o.Zone == GroundZone.Water) continue;
                            edge++;
                            Assert.AreEqual(GroundPlan.Chequer, o.Base, $"seed {seed}: the quay edge {nx},{nz} is a plate");
                            if (!o.Clear) Assert.AreEqual(GroundOverlay.Hazard, o.Overlay, $"seed {seed}: the quay edge {nx},{nz} over water is banded");
                        }
                    }
            }
            Assert.Greater(edge, 0, "the dock has a quay edge");
        }

        [Test]
        public void FG8_DrainsLieOnlyOnTheQuay_NeverInTheConvoyLaneOrAStreet()
        {
            // F1 builds the quay drains only (a random tenth of the quay cells); the every-16 m kerb drain row is F2's, with the real kerbs.
            int drains = 0;
            foreach (int seed in Seeds)
            {
                var g = Of(seed).G;
                foreach (var c in g.Cells)
                    if (c.Base == GroundPlan.Drain) { drains++; Assert.AreEqual(GroundZone.Quay, c.Zone, $"seed {seed}: a drain outside the quay"); }
            }
            Assert.Greater(drains, 0, "the quay has drains");
        }

        // ---- determinism and packing

        [Test]
        public void OneSeedGivesOneFloor_AndTheMapPacksAndReadsBack()
        {
            var f = FoundryGen.Generate(ViewSeed); var kit = KitPlan.Build(f, ViewSeed);
            Assert.AreEqual(Of(ViewSeed).G.Hash(), GroundPlan.Build(f, ViewSeed, kit).Hash(), "the same seed, the same floor");
            Assert.AreNotEqual(Of(1).G.Hash(), Of(2).G.Hash(), "another seed, another floor");
            var g = Of(ViewSeed).G; var b = GroundPlan.Pack(g);
            Assert.AreEqual(g.W * g.D * GroundPlan.Texels * 4, b.Length);
            for (int cz = 0; cz < g.D; cz++)
                for (int cx = 0; cx < g.W; cx++)
                {
                    var c = g.At(cx, cz); int i = (cz * g.W + cx) * GroundPlan.Texels * 4;
                    Assert.AreEqual(c.Base, b[i] & 15); Assert.AreEqual(c.Rot, (b[i] >> 4) & 3); Assert.AreEqual(c.Mirror, (b[i] & 64) != 0); Assert.AreEqual(c.Recolour, (b[i] & 128) != 0);
                    Assert.AreEqual((int)c.Overlay, b[i + 1] & 7); Assert.AreEqual(c.OvRot, (b[i + 1] >> 3) & 3); Assert.AreEqual(c.Gov, (b[i + 1] & 32) != 0); Assert.AreEqual(c.Sub, b[i + 2]);
                    Assert.AreEqual(c.Tone, (b[i + 3] - 128) / 8); Assert.AreEqual(c.DropJoints, b[i + 4]); Assert.AreEqual(c.Land, b[i + 6]);
                    if (c.S0.Kind == GroundStripKind.AlongX || c.S0.Kind == GroundStripKind.AlongZ)
                        Assert.AreEqual(c.S0.Line - (c.S0.Kind == GroundStripKind.AlongX ? cz * 8 : cx * 8), b[i + 9] / 10f - 8f, 0.051f, "the strip's line");
                    if (c.S0.Kind == GroundStripKind.Numeral)
                    {
                        Assert.AreEqual(4, b[i + 8] & 7, "a numeral strip"); Assert.AreEqual(c.S0.Quad, (b[i + 8] >> 4) & 3, "its turn");
                        Assert.AreEqual(c.S0.R < GroundPlan.NumeralH - 0.5f, (b[i + 8] & 64) != 0, "the small glyph bit");
                        Assert.AreEqual(c.S0.Cx - cx * 8, b[i + 9] / 10f - 8f, 0.051f); Assert.AreEqual(c.S0.Cz - cz * 8, b[i + 10] / 10f - 8f, 0.051f); Assert.AreEqual(c.S0.Num, b[i + 11], "the bay");
                    }
                }
        }

        // ---- the view: no material, no draw call; the Undercity untouched; the switch

        static void Draws(DistrictView dv, out int renderers, out int subs, out int mats)
        {
            renderers = 0; subs = 0; var set = new HashSet<Material>();
            foreach (var mr in dv.GetComponentsInChildren<MeshRenderer>(false))
            {
                var mf = mr.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                renderers++; subs += mf.sharedMesh.subMeshCount;
                foreach (var m in mr.sharedMaterials) if (m != null) set.Add(m);
            }
            mats = set.Count;
        }

        [Test]
        public void TheFloorOnAndOff_DrawsTheSameRenderersSubmeshesAndMaterials_AndBindsOnlyTheFloorInks()
        {
            DistrictView off = null, on = null;
            try
            {
                off = View(D, false); on = View(D, true);
                Assert.IsFalse(off.GroundMounted); Assert.IsTrue(on.GroundMounted, "the floor mounts on the Foundry");
                foreach (var dv in new[] { off, on }) { dv.SetKitEye(new Vector3(300, 8, 116)); dv.FoundryKitTick(); }
                Draws(off, out int r0, out int s0, out int m0); Draws(on, out int r1, out int s1, out int m1);
                Assert.AreEqual(r0, r1, "renderers"); Assert.AreEqual(s0, s1, "submeshes (a draw call a pass each)"); Assert.AreEqual(m0, m1, "materials");
                Assert.Greater(on.GroundPiecesMerged, 0, "some pieces join the kit's chunks");
                Debug.Log($"[ground] seed {ViewSeed}: renderers {r1}, submeshes {s1}, materials {m1} on and off; pieces {on.GroundPlanNow.Pieces.Count} planned, {on.GroundPiecesMerged} in kit chunks with set F; trenches {on.GroundPlanNow.Trenches.Count}, bay numbers {on.GroundPlanNow.Numbers}");
                for (int b = 0; b < 4; b++)
                    for (byte i = 1; i < RInk.Rgb.Length; i++)
                    {
                        Assert.AreEqual(0f, off.GroundModeOf((Band)b, i), "off: no ink draws the floor");
                        Assert.AreEqual(DistrictView.GroundModeFor(i), on.GroundModeOf((Band)b, i), $"on: ink {i} band {b}");
                    }
                Assert.AreEqual(GroundPlan.Texels * on.GroundPlanNow.W, on.GroundMapTexture.width);
                Assert.AreEqual(FilterMode.Point, on.GroundMapTexture.filterMode);
            }
            finally { Drop(off); Drop(on); }
        }

        [Test]
        public void OnTheUndercity_NoFloorMounts_TheStreetKeepsItsColour_AndItsDecalsAreTodays()
        {
            var u = new District(HlTune.Seed, null);
            var a = new List<HlDressing.Decal>(); var b = new List<HlDressing.Decal>(); var pa = new List<HlDressing.Pile>(); var pb = new List<HlDressing.Pile>();
            LookProfile.Ground = true; HlDressing.PlaceGround(u, 7, a, pa);
            LookProfile.Ground = false; HlDressing.PlaceGround(u, 7, b, pb);
            LookProfile.Ground = true;
            Assert.AreEqual(b.Count, a.Count, "the Undercity's decals do not see `look ground`");
            for (int i = 0; i < a.Count; i++) Assert.IsTrue(a[i].Pos == b[i].Pos && a[i].Kind == b[i].Kind && a[i].Colour == b[i].Colour, $"decal {i}");
            DistrictView dv = null;
            try
            {
                dv = View(u, true);
                Assert.IsFalse(dv.GroundMounted); Assert.IsFalse(BoardPalette.FoundryGround);
                for (int band = 0; band < 4; band++) Assert.AreEqual(0f, dv.GroundModeOf((Band)band, RInk.Street));
                Assert.AreNotEqual(BoardPalette.FoundryStreet, DistrictView.StreetColour(Band.Avenue), "the Undercity's road is its own");
            }
            finally { Drop(dv); }
        }

        [Test]
        public void OnTheFoundry_TheRoadMarksAreOff_AndOffTheyAreBack()
        {
            var on = new List<HlDressing.Decal>(); var off = new List<HlDressing.Decal>(); var pr = new List<HlDressing.Pile>();
            LookProfile.Ground = true; HlDressing.PlaceGround(D, 7, on, pr);
            LookProfile.Ground = false; HlDressing.PlaceGround(D, 7, off, pr);
            LookProfile.Ground = true;
            int Count(List<HlDressing.Decal> l, HlDressing.DecalKind k) { int n = 0; foreach (var d in l) if (d.Kind == k) n++; return n; }
            foreach (var k in new[] { HlDressing.DecalKind.Paint, HlDressing.DecalKind.Crack, HlDressing.DecalKind.Grime, HlDressing.DecalKind.Patch })
            {
                Assert.AreEqual(0, Count(on, k), $"no {k} on the works floor");
                Assert.Greater(Count(off, k), 0, $"`look ground off` brings the {k} decals back");
            }
            Assert.AreEqual(Count(off, HlDressing.DecalKind.Kerb), Count(on, HlDressing.DecalKind.Kerb), "kerb ink stays");
        }

        [Test]
        public void TheRoadMarks_GoOnlyWhereTheFloorReallyDraws_AtlasPresentOrNot()
        {
            Assert.IsTrue(DistrictView.GroundWantedFor(D), "the Foundry with the atlas and the look wants the floor");
            Assert.IsTrue(HlDressing.FoundryFloor(D));
            Assert.IsFalse(DistrictView.GroundWantedFor(new District(HlTune.Seed, null)), "not the Undercity");
            int Marks(District d) { var l = new List<HlDressing.Decal>(); HlDressing.PlaceGround(d, 7, l, new List<HlDressing.Pile>()); int n = 0; foreach (var x in l) if (x.Kind == HlDressing.DecalKind.Paint || x.Kind == HlDressing.DecalKind.Crack) n++; return n; }
            Assert.AreEqual(0, Marks(D), "floor drawn: marks off");
            GroundPlan.On = false;
            Assert.IsFalse(HlDressing.FoundryFloor(D)); Assert.Greater(Marks(D), 0, "GroundPlan.On off: the marks are back");
            GroundPlan.On = true;
            var field = typeof(HlMeshRefs).GetField("cached", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            var real = field.GetValue(null); var empty = ScriptableObject.CreateInstance<HlMeshRefs>();
            try
            {
                field.SetValue(null, empty);
                Assert.IsFalse(DistrictView.GroundWantedFor(D), "no atlas: no floor");
                Assert.IsFalse(HlDressing.FoundryFloor(D));
                Assert.Greater(Marks(D), 0, "no atlas: the road marks stay, so the Foundry is never a bare slab");
            }
            finally { field.SetValue(null, real); Object.DestroyImmediate(empty); }
            Assert.IsTrue(HlDressing.FoundryFloor(D), "the atlas is back");
        }

        [Test]
        public void TheKeptDecals_StillFollowTheirChunk_WithTheFloorOn()
        {
            var on = new List<HlDressing.Decal>(); var off = new List<HlDressing.Decal>(); var pr = new List<HlDressing.Pile>();
            LookProfile.Ground = true; HlDressing.PlaceGround(D, 7, on, pr);
            LookProfile.Ground = false; HlDressing.PlaceGround(D, 7, off, pr);
            LookProfile.Ground = true;
            var chunk = new Dictionary<(HlDressing.DecalKind, Vector3), int>();
            foreach (var d in off) chunk[(d.Kind, d.Pos)] = d.Chunk;
            Assert.Greater(on.Count, 0, "puddles, kerb ink and litter stay");
            int moving = 0;
            foreach (var d in on)
            {
                Assert.IsTrue(chunk.TryGetValue((d.Kind, d.Pos), out int c), $"a kept {d.Kind} decal is one of today's");
                Assert.AreEqual(c, d.Chunk, $"a kept {d.Kind} decal keeps its falling chunk");
                if (d.Chunk != 0) moving++;
            }
            Assert.Greater(moving, 0, "some kept decals belong to a chunk that can fall");
        }

        [Test]
        public void PhotoMode_KeepsTheFloor_AndTheRoadMarksStayOff()
        {
            DistrictView dv = null;
            try
            {
                dv = View(D, true);
                Assert.IsTrue(dv.GroundMounted);
                float mode = dv.GroundModeOf(Band.Avenue, RInk.Street); int merged = dv.GroundPiecesMerged;
                HlPhoto.On = true; dv.FoundryKitTick();
                Assert.IsTrue(dv.GroundMounted, "photo mode keeps the floor");
                Assert.AreEqual(mode, dv.GroundModeOf(Band.Avenue, RInk.Street), "the street ink is still the floor's");
                Assert.AreEqual(merged, dv.GroundPiecesMerged, "the raised pieces stay");
                var l = new List<HlDressing.Decal>(); HlDressing.PlaceGround(D, 7, l, new List<HlDressing.Pile>());
                foreach (var d in l) Assert.IsFalse(d.Kind == HlDressing.DecalKind.Paint || d.Kind == HlDressing.DecalKind.Crack, "no road marks in photo mode either");
            }
            finally { HlPhoto.On = false; Drop(dv); }
        }

        [Test]
        public void LookGround_IsASwitch_OnByDefault_OffUnderLookOld_KeptOutOfTheNamesList()
        {
            try
            {
                CollectionAssert.DoesNotContain(LookProfile.Names, "ground");
                LookProfile.SetAll(true); Assert.IsTrue(LookProfile.Ground); Assert.IsTrue(LookProfile.Get("ground"));
                StringAssert.Contains("ground on", LookProfile.Describe());
                LookProfile.Set("ground", false); Assert.IsFalse(LookProfile.Ground); StringAssert.Contains("ground off", LookProfile.Describe());
                LookProfile.SetAll(true); Assert.IsTrue(LookProfile.Ground, "look new");
                LookProfile.SetAll(false); Assert.IsFalse(LookProfile.Ground, "look old: the floor as before");
            }
            finally { LookProfile.SetAll(true); }
            DistrictView dv = null;
            try
            {
                dv = View(D, true); Assert.IsTrue(dv.GroundMounted);
                Assert.AreEqual(BoardPalette.FoundryStreet, DistrictView.StreetColour(Band.Avenue), "the street ink and the outskirts' skirt take the concrete");
                LookProfile.Ground = false; dv.GroundLookChanged();
                Assert.IsFalse(dv.GroundMounted); Assert.AreEqual(0f, dv.GroundModeOf(Band.Avenue, RInk.Street));
                Assert.AreNotEqual(BoardPalette.FoundryStreet, DistrictView.StreetColour(Band.Avenue));
                LookProfile.Ground = true; dv.GroundLookChanged(); Assert.IsTrue(dv.GroundMounted);
                GroundPlan.On = false; dv.GroundLookChanged(); Assert.IsFalse(dv.GroundMounted, "the A/B static");
            }
            finally { GroundPlan.On = true; LookProfile.Ground = true; Drop(dv); }
        }

        // ---- K3: the sim never sees the floor

        static void Play(bool ground, int ticks, out ulong state, out ulong grid, out ulong chunks, out bool mounted)
        {
            bool oldK = LookProfile.Kit; LookProfile.Kit = true; LookProfile.Ground = ground;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try
            {
                var r = new Raid(RaidSpec.Strike(2), ViewSeed, 1, true, ViewSeed);
                dv.Init(r.District);
                mounted = dv.GroundMounted;
                var pilots = new HlAutopilot[r.Mechs.Count];
                for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
                var inp = new PilotInput[pilots.Length];
                for (int t = 0; t < ticks; t++)
                {
                    for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                    r.Step(inp);
                    foreach (var e in r.Events) if (e.Type == HlEv.ChunkFall || e.Type == HlEv.ChunkBroken) dv.OnEvent(e);
                    r.Events.Clear();
                    if (t % 30 == 0) { dv.SetKitEye(new Vector3(r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z)); dv.FoundryKitTick(); }
                }
                state = r.StateHash(); grid = r.District.Grid.Hash(); chunks = r.District.Hash();
            }
            finally { LookProfile.Kit = oldK; LookProfile.Ground = true; dv.ReleaseFoundryKit(); Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void K3_TheFloorOnAndOff_GiveTheSameSimHashGridAndChunkBytes_Strike4242_240Ticks()
        {
            Play(false, 240, out ulong s0, out ulong g0, out ulong c0, out bool m0);
            Play(true, 240, out ulong s1, out ulong g1, out ulong c1, out bool m1);
            Assert.IsFalse(m0); Assert.IsTrue(m1);
            Assert.AreEqual(s0, s1, "sim state hash"); Assert.AreEqual(g0, g1, "grid bytes"); Assert.AreEqual(c0, c1, "chunk state");
        }
    }
}
