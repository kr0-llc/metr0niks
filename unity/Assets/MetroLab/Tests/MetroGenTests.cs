using System.Collections.Generic;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;
using NUnit.Framework;

namespace Metr0niks.MetroLab.Tests
{
    // Metro Lab generator rules, one per test. Golden hashes were recorded on the first green run (2026-11-02) and
    // re-recorded after review round 1 changed the geometry (flyover, site aprons, City sites at x4, lamps, neon).
    public class MetroGenTests
    {
        static readonly Dictionary<int, MetroPlan> plans = new Dictionary<int, MetroPlan>();
        static MetroPlan Plan(int seed) { if (!plans.TryGetValue(seed, out var p)) plans[seed] = p = MetroPlan.Generate(seed); return p; }

        static void Golden(ulong expected, ulong actual, string what) =>
            Assert.AreEqual(expected, actual, $"{what}: got 0x{actual:x16}UL");

        static int ChunkOf(int m) => m / MetroPlan.ChunkM;

        // ---- hashes ----

        [TestCase(1, 0x024ab7d0025c3dadUL)]
        [TestCase(4, 0x3c4966bbd7d1aa07UL)]
        [TestCase(42, 0xb87ee240437fca31UL)]
        public void PlanHash_MatchesGolden(int seed, ulong golden) => Golden(golden, Plan(seed).PlanHash(), $"PlanHash seed {seed}");

        [Test]
        public void ChunkHash_PlazaCentre_Vm2_MatchesGolden()
        {
            var p = Plan(4);
            Golden(0xe25e611dfe1569e2UL, MetroChunks.Chunk(p, ChunkOf(p.Plaza.CX), ChunkOf(p.Plaza.CZ), 2).Hash(), "plaza centre vm 2");
        }

        [Test]
        public void ChunkHash_AvenueMiddle_Vm2_MatchesGolden()
        {
            var p = Plan(4); var av = p.Avenue;
            Golden(0x973364090d3ef95cUL, MetroChunks.Chunk(p, ChunkOf(av.X0 + av.Length / 2), ChunkOf(av.CentreZ), 2).Hash(), "avenue middle vm 2");
        }

        [Test]
        public void ChunkHash_BrokenSpan_Vm2_MatchesGolden()
        {
            var p = Plan(4); var ic = p.Interchange;
            Golden(0x962d09aa44a81c18UL, MetroChunks.Chunk(p, ChunkOf(ic.XM), ChunkOf((ic.TiltZ0 + ic.TiltZ1) / 2), 2).Hash(), "broken span vm 2");
        }

        [Test]
        public void ChunkHash_PlazaCentre_Vm1_MatchesGolden()
        {
            var p = Plan(4);
            Golden(0xe722313edd56d961UL, MetroChunks.Chunk(p, ChunkOf(p.Plaza.CX), ChunkOf(p.Plaza.CZ), 1).Hash(), "plaza centre vm 1");
        }

        // ---- determinism and order ----

        [Test]
        public void SameSeed_GivesSamePlan() => Assert.AreEqual(MetroPlan.Generate(7).PlanHash(), MetroPlan.Generate(7).PlanHash());

        [Test]
        public void Seeds1And2_Differ() => Assert.AreNotEqual(Plan(1).PlanHash(), Plan(2).PlanHash());

        static (int cx, int cz) SpanChunk(MetroPlan p) => (ChunkOf(p.Interchange.XM), ChunkOf((p.Interchange.TiltZ0 + p.Interchange.TiltZ1) / 2));

        static bool SameAsCut(VoxelGrid chunk, VoxelGrid window, int ox, int oz)
        {
            for (int y = 0; y < chunk.H; y++)
                for (int z = 0; z < chunk.D; z++)
                    for (int x = 0; x < chunk.W; x++)
                        if (chunk.Get(x, y, z) != window.Get(x + ox, y, z + oz)) return false;
            return true;
        }

        [Test]
        public void Chunk_EqualsCutFrom3x3Window()
        {
            var p = Plan(4); var (cx, cz) = SpanChunk(p); const int C = MetroPlan.ChunkM;
            var w = MetroChunks.Window(p, (cx - 1) * C, (cz - 1) * C, (cx + 2) * C, (cz + 2) * C, 2, MetroPlan.HeightCap);
            Assert.IsTrue(SameAsCut(MetroChunks.Chunk(p, cx, cz, 2), w, C / 2, C / 2));
        }

        [Test]
        public void NineChunks_InReverseOrder_EqualTheWindow()
        {
            var p = Plan(4); var (cx, cz) = SpanChunk(p); const int C = MetroPlan.ChunkM;
            var w = MetroChunks.Window(p, (cx - 1) * C, (cz - 1) * C, (cx + 2) * C, (cz + 2) * C, 2, MetroPlan.HeightCap);
            for (int dz = 1; dz >= -1; dz--)
                for (int dx = 1; dx >= -1; dx--)
                    Assert.IsTrue(SameAsCut(MetroChunks.Chunk(p, cx + dx, cz + dz, 2), w, (dx + 1) * C / 2, (dz + 1) * C / 2), $"chunk {dx},{dz}");
        }

        // ---- sizes ----

        [Test]
        public void City_Is1536Metres()
        {
            Assert.AreEqual(1536, MetroPlan.Size);
            Assert.AreEqual(MetroPlan.N * MetroPlan.N, Plan(4).Kind.Length);
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Avenue_Is120MetresClear(int seed)
        {
            var p = Plan(seed); var av = p.Avenue;
            Assert.AreEqual(120, av.Z1 - av.Z0);
            for (int z = av.Z0; z < av.Z1; z += 8)
                for (int x = av.X0; x < av.X1; x += 8)
                    Assert.AreEqual((byte)CellKind.Avenue, p.Kind[p.CellIndex(x, z)], $"cell {x},{z}");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Avenue_Frontage_IsMostly200To400mTowers(int seed)
        {
            var p = Plan(seed); var av = p.Avenue; int n = 0, tall = 0;
            foreach (int z in new[] { av.Z0 - 4, av.Z1 + 4 })
                for (int x = av.X0 + 4; x < av.X1; x += 8)
                {
                    int i = p.CellIndex(x, z);
                    if (p.Kind[i] == (byte)CellKind.Street) continue;   // cross streets aside
                    n++;
                    if (p.LotId[i] != 0 && p.Roof[i] >= 200 && p.Roof[i] <= 400) tall++;
                }
            Assert.GreaterOrEqual(tall * 10, n * 9, $"{tall} of {n}");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Plaza_ClearDisc_IsAtLeast288Across_WithProjectorAtCentre(int seed)
        {
            var p = Plan(seed); var pz = p.Plaza;
            for (int i = 0; i < p.Kind.Length; i++)
            {
                if (p.Kind[i] != (byte)CellKind.Lot) continue;
                int x0 = (i % MetroPlan.N) * 8, z0 = (i / MetroPlan.N) * 8;
                long dx = System.Math.Max(0, System.Math.Max(x0 - pz.CX, pz.CX - (x0 + 8)));
                long dz = System.Math.Max(0, System.Math.Max(z0 - pz.CZ, pz.CZ - (z0 + 8)));
                Assert.GreaterOrEqual(dx * dx + dz * dz, 144L * 144, $"lot cell {x0},{z0}");
            }
            var proj = p.Marks.Find(m => m.Kind == MarkKind.Projector);
            Assert.AreEqual((pz.CX, pz.CZ), (proj.X, proj.Z));
            Assert.IsTrue(p.Discs.Exists(d => d.CX == pz.CX && d.CZ == pz.CZ && d.R0 == 0 && d.Y1 == 36), "mast at the centre");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Decks_SitAt24_48_72_96_AndAreAtLeast48Wide(int seed)
        {
            var ic = Plan(seed).Interchange; var spans = new List<Span>();
            int x2 = 2 * ic.XM + 1;
            foreach (int top in Interchange.Tops)
            {
                bool bottom = top == 24 || top == 72;
                int run = 0, best = 0;
                for (int z = ic.Z0; z < ic.Z1; z++)
                {
                    if (bottom ? z >= ic.ZB : z < ic.ZT) { run = 0; continue; }
                    spans.Clear(); ic.Spans(x2, 2 * z + 1, spans);
                    if (spans.Exists(s => s.Top == top)) best = System.Math.Max(best, ++run); else run = 0;
                }
                Assert.GreaterOrEqual(best, 48, $"deck at {top}");
            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void Areas_DoNotOverlap(int seed)
        {
            var p = Plan(seed); var av = p.Avenue; var pz = p.Plaza; var ic = p.Interchange;
            var rects = new List<(string n, int x0, int z0, int x1, int z1, int gap)>
            {
                ("avenue", av.X0, av.Z0 - Avenue.WallDepth, av.X1, av.Z1 + Avenue.WallDepth, 0),
                ("plaza", pz.CX - Plaza.R, pz.CZ - Plaza.R, pz.CX + Plaza.R, pz.CZ + Plaza.R, 0),
                ("interchange", ic.X0, ic.Z0, ic.X1, ic.Z1, 64),
            };
            foreach (var d in p.Districts) rects.Add(("district", d.X0, d.Z0, d.X1, d.Z1, 32));
            for (int a = 0; a < rects.Count; a++)
                for (int b = a + 1; b < rects.Count; b++)
                {
                    var r = rects[a]; var s = rects[b]; int g = System.Math.Max(r.gap, s.gap);
                    bool clash = r.x0 - g < s.x1 && s.x0 - g < r.x1 && r.z0 - g < s.z1 && s.z0 - g < r.z1;
                    Assert.IsFalse(clash, $"{r.n} and {s.n}");
                }
        }

        // ---- macro walk ----

        static bool ReachedNear(MetroPlan p, bool[] seen, int x, int z, int y, int cells)
        {
            for (int dz = -cells; dz <= cells; dz++)
                for (int dx = -cells; dx <= cells; dx++)
                {
                    int n = p.NodeAt(x + dx * 8, z + dz * 8, y);
                    if (n >= 0 && seen[n]) return true;
                }
            return false;
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void MacroWalk_FromInsertion_ReachesEveryStreetAndArea(int seed)
        {
            var p = Plan(seed);
            var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            for (int i = 0; i < p.Kind.Length; i++)
            {
                if (p.Kind[i] != (byte)CellKind.Street) continue;
                int n = p.NodeAt((i % MetroPlan.N) * 8 + 4, (i / MetroPlan.N) * 8 + 4, 0);
                Assert.IsTrue(n >= 0 && seen[n], $"street cell {i % MetroPlan.N},{i / MetroPlan.N}");
            }
            foreach (var m in p.Marks)
            {
                if (m.Kind == MarkKind.Projector) continue;   // the plinth stands there; the Holo ring mark is the target
                Assert.IsTrue(ReachedNear(p, seen, m.X, m.Z, m.Y, 2), $"{m.Kind} at {m.X},{m.Y},{m.Z}");
            }
        }

        // ---- voxel walk at vm 2 ----

        const int Vm = 2, YTop = 128;

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void VoxelWalk_Avenue_ReachesTheFarEnd(int seed)
        {
            var p = Plan(seed); var av = p.Avenue;
            var g = MetroChunks.Window(p, av.X0, av.Z0, av.X1, av.Z1, Vm, YTop);
            var f = new MetroWalk.Flood(g, MetroWalk.Rules.For(Vm));
            Assert.IsTrue(f.Run((av.NearX - av.X0) / Vm - 1, 60 / Vm - 1, 1), "start");
            Assert.IsTrue(f.Reached((av.FarX - av.X0) / Vm, 60 / Vm, 8, -1));
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void VoxelWalk_Plaza_ReachesTheProjectorRing(int seed)
        {
            var p = Plan(seed); var pz = p.Plaza; int x0 = pz.CX - 160, z0 = pz.CZ - 164;
            var g = MetroChunks.Window(p, x0, z0, pz.CX + 160, pz.CZ + 164, Vm, YTop);
            var f = new MetroWalk.Flood(g, MetroWalk.Rules.For(Vm));
            Assert.IsTrue(f.Run((pz.CX - p.Avenue.Dir * 130 - x0) / Vm, (pz.CZ - z0) / Vm, 1), "start");
            Assert.IsTrue(f.Reached((pz.CX - x0) / Vm, (pz.CZ - z0) / Vm, 10, 1));
        }

        static MetroWalk.Flood InterchangeFlood(MetroPlan p, bool fillRamp)
        {
            var ic = p.Interchange;
            var g = MetroChunks.Window(p, ic.X0, ic.Z0, ic.X1, ic.Z1, Vm, YTop);
            if (fillRamp)   // fill the 48-72 ramp (left lane, upper) solid
                g.FillBox((ic.XM - Interchange.ROut - ic.X0) / Vm, 1 + 44 / Vm, (ic.ZB - ic.Z0) / Vm,
                          (ic.XM - Interchange.RIn - ic.X0) / Vm, 1 + 80 / Vm, (ic.ZT - ic.Z0) / Vm, Ink.Stone);
            var f = new MetroWalk.Flood(g, MetroWalk.Rules.For(Vm));
            Assert.IsTrue(f.Run((ic.XM - Interchange.R - ic.X0) / Vm, (ic.ZT + 8 - ic.Z0) / Vm, 1), "start");
            return f;
        }

        static bool ReachedMark(MetroPlan p, MetroWalk.Flood f, Mark m) =>
            f.Reached((m.X - p.Interchange.X0) / Vm, (m.Z - p.Interchange.Z0) / Vm, 8, 1 + m.Y / Vm);

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void VoxelWalk_Interchange_ReachesEveryDeckTop(int seed)
        {
            var p = Plan(seed); var f = InterchangeFlood(p, false);
            foreach (var m in p.Marks) if (m.Kind == MarkKind.Deck) Assert.IsTrue(ReachedMark(p, f, m), $"deck at {m.Y}");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void VoxelWalk_WithThe48To72RampFilled_ReachesDeck3ByTheBrokenSpan(int seed)
        {
            var p = Plan(seed); var f = InterchangeFlood(p, true);
            var deck3 = p.Marks.Find(m => m.Kind == MarkKind.Deck && m.Y == 72);
            Assert.IsTrue(ReachedMark(p, f, deck3));
            Assert.IsTrue(ReachedMark(p, f, p.Marks.Find(m => m.Kind == MarkKind.BrokenFoot)), "on the broken span");
        }

        [Test]
        public void VoxelWalk_WithEveryRampFilled_CannotClimbToDeck1()
        {
            var p = Plan(4); var ic = p.Interchange;
            var g = MetroChunks.Window(p, ic.X0, ic.Z0, ic.X1, ic.Z1, Vm, YTop);
            foreach (int lane in new[] { ic.XM - Interchange.ROut, ic.XM + Interchange.RIn })
                g.FillBox((lane - ic.X0) / Vm, 1, (ic.ZB - ic.Z0) / Vm, (lane + 48 - ic.X0) / Vm, g.H, (ic.ZT - ic.Z0) / Vm, Ink.Stone);
            var f = new MetroWalk.Flood(g, MetroWalk.Rules.For(Vm));
            Assert.IsTrue(f.Run((ic.XM - Interchange.R - ic.X0) / Vm, (ic.ZT + 8 - ic.Z0) / Vm, 1), "start");
            Assert.IsFalse(ReachedMark(p, f, p.Marks.Find(m => m.Kind == MarkKind.Deck && m.Y == 24)));
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void VoxelWalk_Interchange_ReachesTheFlyover(int seed)
        {
            var p = Plan(seed); var f = InterchangeFlood(p, false);
            Assert.IsTrue(ReachedMark(p, f, p.Marks.Find(m => m.Kind == MarkKind.Flyover)));
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Flyover_StacksBetweenDecks1And3_With20mClear(int seed)
        {
            var p = Plan(seed); var ic = p.Interchange; var fly = p.Marks.Find(m => m.Kind == MarkKind.Flyover);
            var spans = new List<Span>(); ic.Spans(2 * fly.X + 1, 2 * fly.Z + 1, spans);
            spans.Sort((a, b) => a.Top.CompareTo(b.Top));
            CollectionAssert.AreEqual(new[] { 24, 48, 72 }, spans.ConvertAll(s => s.Top));
            for (int k = 1; k < spans.Count; k++) Assert.AreEqual(20, spans[k].Bottom - spans[k - 1].Top, "clear between tiers");
        }

        // ---- counts ----

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void FeatureCounts_AreInThePlansRanges(int seed)
        {
            var p = Plan(seed);
            Assert.That(p.Avenue.Bridges, Is.InRange(3, 6), "sky bridges");
            Assert.That(p.Avenue.Trams, Is.InRange(6, 10), "trams");
            Assert.That(p.Plaza.Plinths, Is.InRange(8, 12), "plinths");
            Assert.That(p.Domes.Count, Is.InRange(2, 3), "domes");
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void StreetNetwork_IsWholeBeforePruning(int seed)
        {
            var p = Plan(seed); int streets = 0;
            foreach (var k in p.Kind) if (k == (byte)CellKind.Street) streets++;
            Assert.Less(p.PrunedStreets * 50, streets + p.PrunedStreets, $"{p.PrunedStreets} of {streets + p.PrunedStreets} street cells cut off");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void MacroWalk_ReachesTheTailsTheMouthAndTheInterchangeGround(int seed)
        {
            var p = Plan(seed); var av = p.Avenue; var ic = p.Interchange;
            var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            int farTail = av.Dir > 0 ? av.X0 - 12 : av.X1 + 12, feed = p.Plaza.CX + av.Dir * (Plaza.FloorR + 16);
            Assert.IsTrue(ReachedNear(p, seen, farTail, av.CentreZ, 0, 0), "avenue tail");
            Assert.IsTrue(ReachedNear(p, seen, feed, av.CentreZ, 0, 0), "plaza feed street");
            Assert.IsTrue(ReachedNear(p, seen, av.Dir > 0 ? av.X1 + 4 : av.X0 - 4, av.CentreZ, 0, 0), "plaza mouth");
            Assert.IsTrue(ReachedNear(p, seen, ic.XM, (ic.ZB + ic.ZT) / 2, 0, 2), "interchange ground");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void VoxelWalk_FromTheApron_ReachesTheMiddleOfEveryDistrict(int seed)
        {
            var p = Plan(seed);
            foreach (var d in p.Districts)
            {
                int a = MetroDistricts.Apron, x0 = d.X0 - a, z0 = d.Z0 - a, size = d.Size + 2 * a;
                var g = MetroChunks.Window(p, x0, z0, x0 + size, z0 + size, Vm, YTop);
                var f = new MetroWalk.Flood(g, MetroWalk.Rules.For(Vm));
                Assert.IsTrue(f.Run(2, size / 2 / Vm, 1), $"{d.Kind} start");
                Assert.IsTrue(f.Reached(size / 2 / Vm, size / 2 / Vm, 24 / Vm, -1), $"{d.Kind} at {d.X0},{d.Z0}: {f.Visited} spots");
            }
        }

        // ---- districts ----

        [Test]
        public void ChunkHash_RaidSite_Vm2_MatchesGolden()
        {
            var p = Plan(4); var d = p.Districts.Find(x => x.Kind == DistrictKind.Raid);
            Golden(0x80abdcf13fbd761fUL, MetroChunks.Chunk(p, ChunkOf(d.X0 + 96), ChunkOf(d.Z0 + 96), 2).Hash(), "raid site vm 2");
        }

        [Test]
        public void ChunkHash_CitySite_Vm2_MatchesGolden()
        {
            var p = Plan(4); var d = p.Districts.Find(x => x.Kind == DistrictKind.City);
            Golden(0x020f6c2b2f03820dUL, MetroChunks.Chunk(p, ChunkOf(d.X0 + 64), ChunkOf(d.Z0 + 64), 2).Hash(), "city site vm 2");
        }

        [Test]
        public void CitySite_FacadesCarryTheLitWindowLattice()
        {
            var d = Plan(4).Districts.Find(x => x.Kind == DistrictKind.City);
            var g = MetroDistricts.Source(d); int lit = 0, panes = 0;
            foreach (var c in g.Cells) { if (c == Ink.WinWarm || c == Ink.WinCyan) lit++; if (c == Ink.Glass) panes++; }
            Assert.Greater(lit, 50, "lit windows");
            Assert.Greater(panes, lit, "most panes dark, as on every other building");
        }

        [Test]
        public void CityPalette_MapsGlowToGlow_AndSolidToSolid()
        {
            var map = MetroDistricts.CityToInk();
            for (byte c = 1; c < Palette.Rgb.Length; c++)
            {
                Assert.AreNotEqual(0, map[c], $"city colour {c}");
                Assert.AreEqual(Palette.Glows(c), Ink.Glows(map[c]), $"city colour {c}");
            }
        }

        [Test]
        public void District_IsTheOldLabsGrid_Unchanged()
        {
            var p = Plan(4);
            foreach (var d in p.Districts)
            {
                var src = MetroDistricts.Source(d);
                var w = MetroChunks.Window(p, d.X0, d.Z0, d.X0 + 64, d.Z0 + 64, 1, src.H - 1);
                for (int y = 0; y < w.H; y++)
                    for (int z = 0; z < w.D; z++)
                        for (int x = 0; x < w.W; x++)
                            if (w.Get(x, y, z) != src.Get(x, y, z)) Assert.Fail($"{d.Kind} at {x},{y},{z}");
            }
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void EveryPlan_HasTwoRaidAndTwoCityDistricts(int seed)
        {
            var p = Plan(seed);
            Assert.AreEqual(2, p.Districts.FindAll(d => d.Kind == DistrictKind.Raid).Count);
            Assert.AreEqual(2, p.Districts.FindAll(d => d.Kind == DistrictKind.City).Count);
        }
    }
}
