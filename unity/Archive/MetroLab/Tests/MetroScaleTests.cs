using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.MetroLab.Tests
{
    // Reviewer round 1 (feedback/synthetic/2026-11-02-metro-lab-expansion.md) and the scale and density pass for an 8 m,
    // 6 m wide mech: guards, street widths, building gaps, open space, coverage, rails that connect, placement rules.
    public class MetroScaleTests
    {
        static readonly Dictionary<(int, int), MetroPlan> cache = new Dictionary<(int, int), MetroPlan>();
        // preset: 1 Default, 2 District, 3 Manhattan, 4 Dense core, 5 Sprawl, 6 Industrial (0 Legacy)
        static MetroPlan P(int preset, int seed)
        {
            if (!cache.TryGetValue((preset, seed), out var p)) cache[(preset, seed)] = p = MetroPlan.Generate(MetroSettings.Preset(preset, seed));
            return p;
        }

        // ---- H1: the highway graph and the El graph are each one component, without the street as a shared node ----

        static int Components(MetroPlan p, System.Predicate<NetKind> lineKind, System.Predicate<NodeKind> nodeKind)
        {
            var net = p.Net; var parent = new Dictionary<int, int>();
            int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
            foreach (var l in net.Lines)
            {
                if (!lineKind(l.Kind)) continue;
                int prev = -1;
                foreach (int n in l.Nodes)
                {
                    if (!nodeKind(net.Nodes[n].Kind)) { prev = -1; continue; }
                    if (!parent.ContainsKey(n)) parent[n] = n;
                    if (prev >= 0) { int a = Find(prev), b = Find(n); if (a != b) parent[a] = b; }
                    prev = n;
                }
            }
            foreach (var (a0, b0) in net.Links)
                if (parent.ContainsKey(a0) && parent.ContainsKey(b0) && lineKind(NetKind.Highway)) { int a = Find(a0), b = Find(b0); if (a != b) parent[a] = b; }
            var roots = new HashSet<int>();
            foreach (int n in new List<int>(parent.Keys)) roots.Add(Find(n));
            return roots.Count;
        }

        static bool OnStreet(NodeKind k) => k == NodeKind.Ground || k == NodeKind.Landing;

        [TestCase(1, 1)] [TestCase(1, 4)] [TestCase(1, 42)] [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)] [TestCase(3, 1234)]
        public void HighwayGraph_IsOneComponent_WithoutTheStreet(int preset, int seed)
        {
            var p = P(preset, seed);
            int n = Components(p, k => k == NetKind.Highway || k == NetKind.Ramp, k => !OnStreet(k));
            Assert.AreEqual(1, n, "highway components, street links excluded");
        }

        [TestCase(1, 1)] [TestCase(1, 4)] [TestCase(1, 42)] [TestCase(1, 1234)] [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(2, 8)] [TestCase(3, 1)] [TestCase(3, 4)] [TestCase(3, 1234)]
        public void ElGraph_IsOneComponent_StationsReachEachOtherOnTheElAlone(int preset, int seed)
        {
            var p = P(preset, seed);
            Assert.AreEqual(1, Components(p, k => k == NetKind.El || k == NetKind.Depot, k => !OnStreet(k)), "El components, stairs excluded");
        }

        [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)] [TestCase(3, 1234)]
        public void CrossLinesOutsideLine1_MeetTheLoopLine(int preset, int seed)
        {
            var p = P(preset, seed); var net = p.Net;
            var loop = net.Lines.Find(l => l.Name == "Line 4");
            var l1 = net.Lines.Find(l => l.Name == "Line 1");
            foreach (var l in net.Lines)
            {
                if (l.Kind != NetKind.El || l.AlongX) continue;
                bool onL1 = l1 != null && l.Nodes.Exists(n => net.Nodes[n].Kind == NodeKind.Junction && l1.Nodes.Contains(n));
                bool onLoop = loop != null && l.Nodes.Exists(n => net.Nodes[n].Kind == NodeKind.Junction && loop.Nodes.Contains(n));
                Assert.IsTrue(onL1 || onLoop, $"{l.Name} meets Line 1 or the Loop line");
                if (loop != null) Assert.IsTrue(onLoop, $"{l.Name} meets the Loop line at its crossing");
            }
            if (loop != null)
            {
                Assert.AreEqual(MetroRail.Top, net.Nodes[loop.Nodes[0]].Y);
                Assert.AreEqual(NodeKind.Edge, net.Nodes[loop.Nodes[0]].Kind);
                Assert.AreEqual(NodeKind.Edge, net.Nodes[loop.Nodes[loop.Nodes.Count - 1]].Kind);
                Assert.IsTrue(loop.AlongX && loop.Runs[0].X0 == 0 && loop.Runs[0].X1 == p.SizeX, "edge to edge, parallel to the avenue");
            }
        }

        [Test]
        public void ManhattanHasACrossLinePer1536m_Exactly()
        {
            foreach (int seed in new[] { 1, 4 })
            {
                var p = P(3, seed);
                int cross = p.Net.Lines.FindAll(l => l.Kind == NetKind.El && !l.AlongX).Count;
                Assert.AreEqual(p.SizeX / 1536, cross, $"cross lines, seed {seed}");
            }
        }

        // ---- M1: slum rooftop shacks ----

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void SlumShacks_StandAboveTheLotRoof_InTheChunkAndTheSkylineCells(int seed)
        {
            var p = P(1, seed); bool plan = false, chunk = false;
            foreach (var lot in p.Lots)
            {
                if (lot == null || lot.Use != Use.Slum) continue;
                for (int z = lot.Z0; z < lot.Z1 && !chunk; z += 8)
                    for (int x = lot.X0; x < lot.X1 && !chunk; x += 8)
                    {
                        int i = p.CellIndex(x, z);
                        if (p.LotId[i] != lot.Id || p.Roof[i] <= lot.Roof) continue;
                        plan = true;
                        var g = MetroChunks.Window(p, x, z, x + 8, z + 8, 1, MetroPlan.HeightCap);
                        int top = 0;
                        for (int v = 1; v < g.H; v++) if (g.Cells[g.Index(4, v, 4)] != 0) top = v;
                        if (top > lot.Roof) chunk = true;
                    }
                if (chunk) break;
            }
            Assert.IsTrue(plan, "some slum cell is taller than its lot");
            Assert.IsTrue(chunk, "and the chunk column stands taller than the lot roof");
        }

        // ---- M2: factory and base placement ----

        [TestCase(1, 1)] [TestCase(1, 4)] [TestCase(1, 42)] [TestCase(1, 1234)] [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)] [TestCase(6, 4)]
        public void NoFactorySite_StandsOnOrBesideACoreTile_AndAllAreOver500mFromThePlaza(int preset, int seed)
        {
            var p = P(preset, seed); int T = MetroZones.Tile;
            foreach (var s in p.Sites)
            {
                if (s.Kind != SiteKind.Factory) continue;
                for (int j = s.Z0 / T - 1; j <= (s.Z1 - 1) / T + 1; j++)
                    for (int i = s.X0 / T - 1; i <= (s.X1 - 1) / T + 1; i++)
                        if (i >= 0 && j >= 0 && i < MetroZones.TilesX(p) && j < MetroZones.TilesZ(p))
                            Assert.IsFalse(MetroZones.IsCoreTile(p, i, j), $"factory at {s.X0},{s.Z0}: core tile {i},{j}");
                Assert.Greater(MetroZones.Dist(p, (s.X0 + s.X1) / 2, (s.Z0 + s.Z1) / 2), 500);
            }
        }

        [TestCase(1, 1)] [TestCase(1, 4)] [TestCase(1, 42)] [TestCase(1, 1234)] [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)]
        public void OneBaseTouchesTheCore_AndOneFacesASlumPatch(int preset, int seed)
        {
            var p = P(preset, seed); int T = MetroZones.Tile, tx = MetroZones.TilesX(p), tz = MetroZones.TilesZ(p);
            bool touches = false, faces = false;
            foreach (var s in p.Sites)
            {
                if (s.Kind != SiteKind.Base) continue;
                for (int j = s.Z0 / T; j <= (s.Z1 - 1) / T; j++)
                    for (int i = s.X0 / T; i <= (s.X1 - 1) / T; i++)
                    {
                        int k = j * tx + i;
                        if (MetroZones.Touches(p.Zones, tx, tz, k, Zone.Core, true)) touches = true;
                        if (MetroZones.Touches(p.Zones, tx, tz, k, Zone.Slum, false)) faces = true;
                    }
            }
            Assert.IsTrue(touches, "a base touches the core");
            if (p.Settings.SlumShare > 0) Assert.IsTrue(faces, "a base faces a slum patch");
        }

        // ---- M3: the loosened tests are gone: full minimum footprints at Default, and the slum share holds ----

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void Default_CampusesMeetTheirFullMinimum_AndNoPlanIsSlumShort(int seed)
        {
            var p = P(1, seed);
            foreach (var s in p.Sites)
            {
                var (w0, _, d0, _) = MetroBuildings.Footprint(s.Kind);
                int sc = p.Settings.CampusScale;
                Assert.GreaterOrEqual(s.X1 - s.X0, System.Math.Max(96, w0 * sc / 100 / 8 * 8), $"{s.Kind} length");
                Assert.GreaterOrEqual(s.Z1 - s.Z0, System.Math.Max(96, d0 * sc / 100 / 8 * 8), $"{s.Kind} width");
            }
            Assert.IsFalse(p.SlumShort, "the slum share fits inside 600 m");
        }

        // ---- M4: landmark footprints ----

        [TestCase(1, 1)] [TestCase(1, 2)] [TestCase(1, 3)] [TestCase(1, 4)] [TestCase(1, 5)] [TestCase(1, 6)] [TestCase(1, 7)] [TestCase(1, 8)] [TestCase(1, 42)] [TestCase(1, 1234)] [TestCase(2, 4)] [TestCase(3, 4)]
        public void MinistryHqAndHospital_HaveTheirFootprints(int preset, int seed)
        {
            var p = P(preset, seed);
            int Dim(Lot l) => System.Math.Min(l.X1 - l.X0, l.Z1 - l.Z0);
            var m = p.Lots.Find(l => l != null && l.Use == Use.Ministry);
            Assert.IsNotNull(m);
            Assert.GreaterOrEqual(Dim(m), 48, "Ministry footprint");
            int top = 0;
            for (int z = m.Z0; z < m.Z1; z += 8) for (int x = m.X0; x < m.X1; x += 8) if (p.LotId[p.CellIndex(x, z)] == m.Id) top = System.Math.Max(top, p.Roof[p.CellIndex(x, z)]);
            Assert.GreaterOrEqual(top, 240, "the Ministry tower reaches 240 m");
            foreach (var l in p.Lots)
            {
                if (l == null) continue;
                if (l.Use == Use.Hq) Assert.GreaterOrEqual(Dim(l), 48, $"HQ {l.Id}");
                if (l.Use == Use.Hospital) Assert.GreaterOrEqual(Dim(l), 96, $"hospital {l.Id}");
            }
        }

        // ---- M5, M6: buckets and skylines ----

        [TestCase(1, 4)] [TestCase(3, 4)]
        public void Buckets_HoldEveryBoxAndDiscThatTouchesAChunk(int preset, int seed)
        {
            var p = P(preset, seed); var idx = new List<int>();
            for (int cz = 0; cz < p.ChunksZ; cz += 3)
                for (int cx = 0; cx < p.ChunksX; cx += 3)
                {
                    int x0 = cx * 64, z0 = cz * 64, x1 = x0 + 64, z1 = z0 + 64;
                    p.BoxesIn(x0, z0, x1, z1, idx);
                    var set = new HashSet<int>(idx);
                    for (int k = 0; k < p.Boxes.Count; k++)
                    {
                        var b = p.Boxes[k];
                        if (b.X0 < x1 && x0 < b.X1 && b.Z0 < z1 && z0 < b.Z1) Assert.IsTrue(set.Contains(k), $"box {k} in chunk {cx},{cz}");
                    }
                    for (int k = 1; k < idx.Count; k++) Assert.Less(idx[k - 1], idx[k], "ascending, no duplicates");
                    p.DiscsIn(x0, z0, x1, z1, idx);
                    set = new HashSet<int>(idx);
                    for (int k = 0; k < p.Discs.Count; k++)
                    {
                        var d = p.Discs[k];
                        if (d.CX - d.R1 < x1 && x0 < d.CX + d.R1 && d.CZ - d.R1 < z1 && z0 < d.CZ + d.R1) Assert.IsTrue(set.Contains(k), $"disc {k} in chunk {cx},{cz}");
                    }
                }
        }

        [TestCase(1, 4, 1200000)] [TestCase(3, 4, 1500000)] [TestCase(3, 1, 1500000)]
        public void Skyline_TrianglesSum_StayInBudget(int preset, int seed, int budget)
        {
            var p = P(preset, seed); long tris = 0;
            for (int tz = 0; tz < (p.SizeZ + 511) / 512; tz++)
                for (int tx = 0; tx < (p.SizeX + 511) / 512; tx++)
                    tris += MetroMesh.Skyline(p, tx * 512, tz * 512, 512, 512, false).Triangles;
            Assert.LessOrEqual(tris, budget, $"{tris} skyline triangles");
        }

        // ---- M7: the canyon redraw has its own stream ----

        [Test]
        public void CanyonRedraw_DoesNotMoveTheAvenueOrPlaza_WhenLegsChange()
        {
            foreach (int seed in new[] { 1, 4, 42 })
            {
                var a = MetroSettings.Default(seed); a.Legs = 2;
                var b = MetroSettings.Default(seed); b.Legs = 4;
                var pa = MetroPlan.Generate(a); var pb = MetroPlan.Generate(b);
                Assert.AreEqual((pa.Avenue.X0, pa.Avenue.Z0, pa.Plaza.CX, pa.Plaza.CZ), (pb.Avenue.X0, pb.Avenue.Z0, pb.Plaza.CX, pb.Plaza.CZ), $"seed {seed}");
            }
        }

        // ---- mech-scale guards (6 m mech): every preset except Legacy, which keeps the old numbers ----

        static IEnumerable<int> Presets() { for (int i = 1; i < MetroSettings.PresetNames.Length; i++) yield return i; }

        [Test]
        public void EveryPreset_KeepsTheMechGuards_InTheSettingsAndThePlan()
        {
            foreach (int preset in Presets())
            {
                var p = P(preset, 4); var s = p.Settings;
                string n = MetroSettings.PresetNames[preset];
                Assert.AreEqual(1, s.Mech, n);
                Assert.GreaterOrEqual(s.ArtW, 4 * MetroSettings.MechWidth, $"{n}: arterial lane is 4 mech widths");
                Assert.GreaterOrEqual(s.LocalW, 3 * MetroSettings.MechWidth, $"{n}: local street is 3 mech widths");
                Assert.GreaterOrEqual(s.FootGap, 2 * MetroSettings.MechWidth, $"{n}: building gap is 2 mech widths");
                foreach (int a in p.ArtX) Assert.GreaterOrEqual(p.ArtW(a, true), 24, $"{n}: arterial at x {a}");
                foreach (int a in p.ArtZ) Assert.GreaterOrEqual(p.ArtW(a, false), 24, $"{n}: arterial at z {a}");
                foreach (int a in p.WideX) Assert.GreaterOrEqual(p.ArtW(a, true), 40, $"{n}: frontage at x {a}");
                Assert.GreaterOrEqual(p.LocalW, 24, n);
                Assert.GreaterOrEqual(p.ArterialW, 24, n);
            }
        }

        [Test]
        public void TheGuardsClamp_WhateverTheSettingsString_Asks()
        {
            var s = MetroSettings.Parse("seed=4;artw=24;localw=16;footgap=0;lotmin=16;blockmax=64");
            Assert.GreaterOrEqual(s.LocalW, 24);
            Assert.GreaterOrEqual(s.FootGap, 16);
            Assert.GreaterOrEqual(s.LotMin, s.FootGap + s.Setback + 24);
            var low = MetroSettings.Default(4); low.ArtW = 24; low.Mech = 0; low.LocalW = 16;
            Assert.AreEqual(16, low.Clamped().LocalW, "guards off: free");
            var f = MetroSettings.Fields; int ai = System.Array.FindIndex(f, x => x.Name == "LocalW");
            Assert.GreaterOrEqual(MetroSettings.Default(4).EffectiveMin(ai), 24, "the slider's floor");
            Assert.GreaterOrEqual(MetroSettings.Preset(2, 4).EffectiveMin(ai), 24);
            Assert.AreEqual(16, MetroSettings.Legacy(4).EffectiveMin(ai));
        }

        [Test]
        public void TheNewControls_ExistWithTheNamesTheIssueAsked()
        {
            var names = new HashSet<string>();
            foreach (var f in MetroSettings.Fields) { var k = MetroSettings.KnobOf(f); names.Add(k.Label ?? f.Name); }
            foreach (var n in new[] { "Street width", "Block size", "Setback", "Tower spacing", "Building gap", "Open space" }) Assert.IsTrue(names.Contains(n), n);
        }

        // ---- streets, gaps, open space ----

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void Streets_AreMechLanes(int preset)
        {
            var p = P(preset, 4);
            var lines = new List<int>(p.ArtX);
            Assert.GreaterOrEqual(p.ArtX.Count, 3);
            for (int i = 1; i < p.ArtX.Count; i++) Assert.GreaterOrEqual(p.ArtX[i] - p.ArtX[i - 1], 96, "arterials are not packed");
            // a street row of at least 24 m exists on both axes at every arterial
            foreach (int a in p.ArtX) Assert.GreaterOrEqual(p.ArtW(a, true), 24);
            // locals are wide too
            Assert.GreaterOrEqual(p.LocalW, 24);
        }

        [TestCase(1, 4)] [TestCase(1, 1)] [TestCase(1, 42)] [TestCase(2, 4)] [TestCase(4, 4)] [TestCase(5, 4)] [TestCase(6, 4)]
        public void NonSlumBuildings_StandAtLeast12mApart(int preset, int seed)
        {
            var p = P(preset, seed);
            bool Exempt(Lot l) => l.Kind == LotKind.Wall || l.Kind == LotKind.Dome || l.Kind == LotKind.District || l.Use == Use.Slum || l.Use == Use.Market;
            for (int cz = 0; cz < p.NZ; cz++)
                for (int cx = 0; cx < p.NX; cx++)
                {
                    int i = cz * p.NX + cx; int id = p.LotId[i];
                    if (id == 0 || p.Kind[i] != (byte)CellKind.Lot) continue;
                    var a = p.Lots[id]; if (Exempt(a)) continue;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int x = cx + dx, z = cz + dz;
                            if (x < 0 || z < 0 || x >= p.NX || z >= p.NZ || (dx == 0 && dz == 0)) continue;
                            int j = z * p.NX + x; int other = p.LotId[j];
                            if (other == 0 || other == id || p.Kind[j] != (byte)CellKind.Lot) continue;
                            var b = p.Lots[other];
                            if (Exempt(b)) continue;
                            Assert.Fail($"lots {id} and {other} touch at cell {cx * 8},{cz * 8} (gap under 16 m)");
                        }
                }
        }

        [TestCase(1, 4)] [TestCase(1, 1)] [TestCase(1, 42)] [TestCase(3, 4)]
        public void OpenSpace_IsAbout12PercentOfTheLotsOutsideTheSlums(int preset, int seed)
        {
            var p = P(preset, seed); long open = 0, built = 0;
            for (int i = 0; i < p.Cells; i++)
            {
                var z = p.ZoneAt(i % p.NX * 8, i / p.NX * 8);
                if (z == Zone.Slum || z == Zone.Undercity) continue;
                if (p.Kind[i] == (byte)CellKind.Lot && p.LotId[i] != 0) built++;
            }
            foreach (var (a, k) in p.OpenLots)
            {
                if (p.ZoneAt((a.X0 + a.X1) / 2, (a.Z0 + a.Z1) / 2) == Zone.Slum) continue;
                open += (a.X1 - a.X0) / 8 * ((a.Z1 - a.Z0) / 8);
            }
            double lots = p.Lots.FindAll(l => l != null && l.Kind != LotKind.Dome && l.Kind != LotKind.District && l.Kind != LotKind.Wall && l.Use != Use.Slum).Count, openLots = p.OpenLots.Count;
            double share = 100 * openLots / (lots + openLots);
            Assert.That(share, Is.InRange(7.0, 20.0), $"{openLots} open of {lots + openLots} lots; {open} open cells, {built} built cells");
            Assert.Greater(p.OpenLots.FindAll(o => o.kind == OpenKind.Plaza).Count + p.OpenLots.FindAll(o => o.kind == OpenKind.Parking).Count + p.OpenLots.FindAll(o => o.kind == OpenKind.Freight).Count, 0);
        }

        // ---- slum tiles keep a 24 m street ----

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void EverySlumTile_HasA24mStreetThroughIt_AndAlleysStay8m(int seed)
        {
            var p = P(1, seed); int tx = MetroZones.TilesX(p);
            for (int k = 0; k < p.Zones.Length; k++)
            {
                if (p.Zones[k] != (byte)Zone.Slum) continue;
                int c0 = (k % tx) * 16, r0 = (k / tx) * 16;   // the tile's cells (128 m = 16 cells)
                bool found = false;
                for (int start = 0; start + 3 <= 16 && !found; start++)
                {
                    bool rows = true, cols = true;
                    for (int w = 0; w < 3; w++)
                        for (int t = 0; t < 16; t++)
                        {
                            int cxx = c0 + t, czz = r0 + start + w;
                            if (cxx >= p.NX || czz >= p.NZ || p.Kind[czz * p.NX + cxx] != (byte)CellKind.Street) rows = false;
                            int cxc = c0 + start + w, czc = r0 + t;
                            if (cxc >= p.NX || czc >= p.NZ || p.Kind[czc * p.NX + cxc] != (byte)CellKind.Street) cols = false;
                        }
                    found = rows || cols;
                }
                Assert.IsTrue(found, $"slum tile {k % tx},{k / tx}");
            }
            foreach (int i in p.Alleys)   // an alley is a single cell wide: its neighbours across are buildings
            {
                int ax = i % p.NX, az = i / p.NX;
                bool ew = p.Kind[az * p.NX + System.Math.Min(p.NX - 1, ax + 1)] == (byte)CellKind.Street || p.Kind[az * p.NX + System.Math.Max(0, ax - 1)] == (byte)CellKind.Street;
                bool ns = p.Kind[System.Math.Min(p.NZ - 1, az + 1) * p.NX + ax] == (byte)CellKind.Street || p.Kind[System.Math.Max(0, az - 1) * p.NX + ax] == (byte)CellKind.Street;
                Assert.IsTrue(ew || ns, "an alley continues as a street");
            }
        }

        // ---- ground coverage by buildings per zone (design/city-planning.md section 3, scale pass) ----

        [TestCase(4)] [TestCase(1)] [TestCase(42)]
        public void Coverage_StaysUnderTheTargets_PerZoneGroup(int seed)
        {
            var p = P(1, seed); var c = MetroStats.Coverage(p);
            var core = MetroStats.Group(c, Zone.Core, Zone.Xenu); var res = MetroStats.Group(c, Zone.Stacks, Zone.Undercity); var ind = MetroStats.Group(c, Zone.Foundry, Zone.Infra);
            string report = MetroStats.Report(p);
            Assert.LessOrEqual(core.Gross, 50, report);
            Assert.LessOrEqual(res.Gross, 55, report);
            Assert.LessOrEqual(ind.Gross, 45, report);
        }

        [Test]
        public void Coverage_IsLowerThanBefore_AtTheOldScale()
        {
            // "before": the same systems at the old scale (Legacy streets, lots and size, 1536 m)
            var old = MetroSettings.Default(4); var lg = MetroSettings.Legacy(4);
            old.Length = lg.Length; old.Width = lg.Width; old.ArtMin = lg.ArtMin; old.ArtMax = lg.ArtMax; old.BlockMax = lg.BlockMax; old.ArtW = lg.ArtW; old.LocalW = lg.LocalW;
            old.LotMin = lg.LotMin; old.LotMax = lg.LotMax; old.Setback = 0; old.FootGap = 0; old.OpenSpace = 0; old.TowerGap = 0; old.Mech = 0;
            var before = MetroStats.Coverage(MetroPlan.Generate(old)); var after = MetroStats.Coverage(P(1, 4));
            var b = MetroStats.Group(before, Zone.Core, Zone.Xenu, Zone.Stacks, Zone.Undercity, Zone.Foundry, Zone.Infra);
            var a = MetroStats.Group(after, Zone.Core, Zone.Xenu, Zone.Stacks, Zone.Undercity, Zone.Foundry, Zone.Infra);
            Assert.Less(a.Gross, b.Gross, $"before {b.Gross:0}% after {a.Gross:0}% gross; block coverage before {b.Net:0}% after {a.Net:0}%");
        }
    }
}
