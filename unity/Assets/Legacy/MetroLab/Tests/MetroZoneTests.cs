using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.MetroLab.Tests
{
    // Zones and building types (design/city-planning.md sections 3, 4 and 6), Default settings unless named.
    public class MetroZoneTests
    {
        static MetroPlan Plan(int seed) => MetroNetworkTests.Plan(seed);

        static readonly Dictionary<(int, int), MetroPlan> big = new Dictionary<(int, int), MetroPlan>();
        static MetroPlan Big(int preset, int seed)
        {
            if (!big.TryGetValue((preset, seed), out var p)) big[(preset, seed)] = p = MetroPlan.Generate(MetroSettings.Preset(preset, seed));
            return p;
        }

        static int Count(MetroPlan p, Use u) { int n = 0; foreach (var l in p.Lots) if (l != null && l.Use == u) n++; return n; }
        static int Sites(MetroPlan p, SiteKind k) => p.Sites.FindAll(s => s.Kind == k).Count;

        static void MinimumCounts(MetroPlan p)
        {
            int u = MetroBuildings.Units(p);
            Assert.AreEqual(1, Count(p, Use.Ministry), "exactly one Ministry tower");
            Assert.GreaterOrEqual(Sites(p, SiteKind.Base), u, "security bases");
            Assert.GreaterOrEqual(Count(p, Use.Post), 2 * u, "police posts");
            Assert.GreaterOrEqual(p.Spires.Count, 6 * u, "surveillance spires");
            Assert.GreaterOrEqual(Count(p, Use.Hq), 2 * u, "tech HQs");
            Assert.GreaterOrEqual(Sites(p, SiteKind.Data), u, "data campuses");
            Assert.GreaterOrEqual(Sites(p, SiteKind.Factory), u, "factories");
            Assert.GreaterOrEqual(Count(p, Use.Hospital), u, "hospitals");
            Assert.GreaterOrEqual(Count(p, Use.Mega), 3 * u, "megablocks");
            Assert.GreaterOrEqual(p.Patches.Count, MetroZones.MinPatches(p), "slum patches");
            Assert.GreaterOrEqual(Count(p, Use.Market), 3 * u, "markets");
            Assert.GreaterOrEqual(Sites(p, SiteKind.Power), System.Math.Max(1, (int)(((long)p.SizeX * p.SizeZ + 5999999) / 6000000)), "power plants");
        }

        // (6) every type meets its minimum, scaled by area
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void EveryType_MeetsItsMinimum(int seed) => MinimumCounts(Plan(seed));

        [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)]
        public void EveryType_MeetsItsMinimum_InBigCities(int preset, int seed) => MinimumCounts(Big(preset, seed));

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void Ministry_IsInsideTheCoreRadius(int seed)
        {
            var p = Plan(seed); var m = p.Lots.Find(l => l != null && l.Use == Use.Ministry);
            Assert.Less(MetroZones.Dist(p, (m.X0 + m.X1) / 2, (m.Z0 + m.Z1) / 2), p.Settings.CoreR);
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void NoFactoryTile_TouchesTheCore(int seed)
        {
            var p = Plan(seed); int tx = MetroZones.TilesX(p), tz = MetroZones.TilesZ(p);
            for (int k = 0; k < p.Zones.Length; k++)
                if (p.Zones[k] == (byte)Zone.Foundry) Assert.IsFalse(MetroZones.Touches(p.Zones, tx, tz, k, Zone.Core, true), $"tile {k % tx},{k / tx}");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void EveryMarket_TouchesAStationOrRamp(int seed)
        {
            var p = Plan(seed); var pts = new List<NetNode>();
            foreach (var n in p.Net.Nodes) if (n.Kind == NodeKind.Landing) pts.Add(n);
            foreach (var l in p.Lots)
                if (l != null && l.Use == Use.Market)
                    Assert.IsTrue(pts.Exists(n => n.X >= l.X0 - 32 && n.X < l.X1 + 32 && n.Z >= l.Z0 - 32 && n.Z < l.Z1 + 32), $"market {l.Id} at {l.X0},{l.Z0}");
        }

        // ---- (10) inner-city slum ----

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void Slum_ShareIsTheKnobPlusOrMinus5(int seed)
        {
            var p = Plan(seed); int tx = MetroZones.TilesX(p), near = 0, slum = 0;
            for (int k = 0; k < p.Zones.Length; k++)
            {
                if (MetroZones.Dist(p, (k % tx) * 128 + 64, (k / tx) * 128 + 64) >= MetroZones.SlumNear) continue;
                near++;
                if (p.Zones[k] == (byte)Zone.Slum) slum++;
            }
            int pct = 100 * slum / near;
            Assert.LessOrEqual(pct, p.Settings.SlumShare + 5, $"{slum} of {near}");
            if (!p.SlumShort) Assert.GreaterOrEqual(pct, p.Settings.SlumShare - 5, $"{slum} of {near}");   // short only when sites and the core fill the ring
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void SlumPatches_Are2To6Tiles_PressedAgainstPower_ClearOfThePlazaAvenueAndHospitals(int seed)
        {
            var p = Plan(seed); int tx = MetroZones.TilesX(p), tz = MetroZones.TilesZ(p);
            foreach (var patch in p.Patches)
            {
                Assert.That(patch.Count, Is.InRange(2, 6));
                Assert.IsTrue(patch.Exists(k => MetroZones.Touches(p.Zones, tx, tz, k, Zone.Core, false) || MetroZones.Touches(p.Zones, tx, tz, k, Zone.Xenu, false)), "touches core or Xenu Spire");
                foreach (int k in patch)
                {
                    int x0 = (k % tx) * 128, z0 = (k / tx) * 128; var av = p.Avenue; var pz = p.Plaza;
                    Assert.IsFalse(x0 < av.X1 && av.X0 < x0 + 128 && z0 < av.Z1 && av.Z0 < z0 + 128, "avenue floor");
                    long dx = System.Math.Max(0, System.Math.Max(x0 - pz.CX, pz.CX - (x0 + 128))), dz = System.Math.Max(0, System.Math.Max(z0 - pz.CZ, pz.CZ - (z0 + 128)));
                    Assert.GreaterOrEqual(dx * dx + dz * dz, (long)Plaza.FloorR * Plaza.FloorR, "plaza disc");
                    Assert.IsFalse(p.Lots.Exists(l => l != null && l.Use == Use.Hospital && l.X0 < x0 + 128 && x0 < l.X1 && l.Z0 < z0 + 128 && z0 < l.Z1), "hospital");
                }
            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void EverySlumTile_HasAMarketSquare_AndAStreetWithin96m(int seed)
        {
            var p = Plan(seed); int tx = MetroZones.TilesX(p);
            var lines = new List<int>(); lines.AddRange(p.ArtX); lines.AddRange(p.LocX);
            var linesZ = new List<int>(); linesZ.AddRange(p.ArtZ); linesZ.AddRange(p.LocZ);
            for (int k = 0; k < p.Zones.Length; k++)
            {
                if (p.Zones[k] != (byte)Zone.Slum) continue;
                int cx = (k % tx) * 128 + 64, cz = (k / tx) * 128 + 64;
                Assert.IsTrue(p.SquaredTiles.Contains(k), $"square in tile {k % tx},{k / tx}");
                Assert.IsTrue(lines.Exists(a => System.Math.Abs(a + 8 - cx) <= 96) || linesZ.Exists(a => System.Math.Abs(a + 8 - cz) <= 96), "a 16 m street within 96 m");
            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void NothingHangsBelow12m_OverAnAlley(int seed)
        {
            var p = Plan(seed); var alley = new HashSet<int>(p.Alleys);
            foreach (var b in p.Boxes)
            {
                if (b.Y0 <= 0 || b.Y0 >= 12) continue;   // hanging things: signs, cables, awnings, decks
                for (int z = b.Z0 / 8 * 8; z < b.Z1; z += 8)
                    for (int x = b.X0 / 8 * 8; x < b.X1; x += 8)
                        if (p.InCity(x, z) && alley.Contains(p.CellIndex(x, z)) && p.Kind[p.CellIndex(x, z)] == (byte)CellKind.Street)
                            Assert.Fail($"box {b.Colour} at {b.X0},{b.Y0},{b.Z0} over an alley");
            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void EveryPatch_Has6OfThe8ShopKinds(int seed)
        {
            var p = Plan(seed); int tx = MetroZones.TilesX(p);
            foreach (var patch in p.Patches)
            {
                var kinds = new HashSet<int>();
                foreach (var l in p.Lots)
                    if (l != null && l.Shop >= 0 && patch.Contains(((l.Z0 + l.Z1) / 2 / 128) * tx + (l.X0 + l.X1) / 2 / 128)) kinds.Add(l.Shop);
                Assert.GreaterOrEqual(kinds.Count, 6);
            }
        }

        // ---- (11) campuses ----

        static void Campuses(MetroPlan p, int pct)
        {
            foreach (var s in p.Sites)
            {
                var (w0, _, d0, _) = MetroBuildings.Footprint(s.Kind);
                int sc = p.Settings.CampusScale * pct / 100;
                Assert.GreaterOrEqual(s.X1 - s.X0, w0 * sc / 100 / 8 * 8, $"{s.Kind} length");
                Assert.GreaterOrEqual(s.Z1 - s.Z0, d0 * sc / 100 / 8 * 8, $"{s.Kind} width");
                if (s.Kind == SiteKind.Power) { Assert.GreaterOrEqual(s.Towers, 3); Assert.GreaterOrEqual(s.TowerTop, 160); }
                if (s.Kind == SiteKind.Factory) Assert.GreaterOrEqual(s.Chimneys, 4);
                if (s.Kind == SiteKind.Data) Assert.GreaterOrEqual(s.Halls, 3);
            }
        }

        [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)]
        public void Campuses_MeetTheirMinimumFootprints_InBigCities(int preset, int seed) => Campuses(Big(preset, seed), 100);

        // At the Legacy 1536 m size a site may shrink to half its minimum to fit (noted on BOARD.md).
        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void Campuses_AtLeastHalfTheirMinimum_At1536(int seed) => Campuses(Plan(seed), 50);

        // ---- (12) security base ----

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void SecurityBase_HasDronePortHangarsSpireAndAGateToTheStreet(int seed)
        {
            var p = Plan(seed); var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            foreach (var s in p.Sites)
            {
                if (s.Kind != SiteKind.Base) continue;
                Assert.GreaterOrEqual(s.Cradles, 6, "drone cradles");
                Assert.GreaterOrEqual(s.Bays, 3, "hangar bays");
                Assert.AreEqual(40, s.HeavyDoor, "the Warden's 40 m door");
                Assert.Greater(s.SpireLights, 0, "the searchlight spire");
                bool near = p.ArtX.Exists(a => System.Math.Abs(a - s.GateX) <= 192) || p.ArtZ.Exists(a => System.Math.Abs(a - s.GateZ) <= 192);
                Assert.IsTrue(near, "gate within 192 m of an arterial");
                Assert.IsTrue(MetroNetworkTests.Reached(p, seen, s.GateX / 8 * 8 + 4, s.GateZ / 8 * 8 + 4, 0), "the walk from the gate reaches the insertion");
            }
        }

        // ---- (7, 13) the macro walk reaches every hospital ramp and slum market square ----

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void MacroWalk_ReachesEveryHospitalRampAndMarketSquare(int seed)
        {
            var p = Plan(seed); var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            Assert.AreEqual(Count(p, Use.Hospital), p.HospitalRamps.Count, "a ramp per hospital");
            foreach (var (x, z) in p.HospitalRamps) Assert.IsTrue(MetroNetworkTests.Reached(p, seen, x / 8 * 8 + 4, z / 8 * 8 + 4, 22), $"hospital ramp at {x},{z}");
            foreach (var a in p.Squares) Assert.IsTrue(MetroNetworkTests.Reached(p, seen, a.X0 + 12, a.Z0 + 12, 0), $"market square at {a.X0},{a.Z0}");
        }

        [Test]
        public void TypesOff_LeavesEveryLotOrdinary() =>
            Assert.IsFalse(MetroPlan.Generate(MetroSettings.Legacy(4)).Lots.Exists(l => l != null && l.Use != Use.Ordinary));

        [Test]
        public void TypeWeightZero_RemovesTheType()
        {
            var s = MetroSettings.Default(4); s.THq = 0; s.TPower = 0;
            var p = MetroPlan.Generate(s);
            Assert.AreEqual(0, Count(p, Use.Hq));
            Assert.AreEqual(0, Sites(p, SiteKind.Power));
        }
    }
}
