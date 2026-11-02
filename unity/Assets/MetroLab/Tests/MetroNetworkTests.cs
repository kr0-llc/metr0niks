using System.Collections.Generic;
using NUnit.Framework;

namespace Metr0niks.MetroLab.Tests
{
    // The planner's network checks (design/city-planning.md section 7) on Default settings, seeds 1 to 8, 42, 1234.
    public class MetroNetworkTests
    {
        static readonly Dictionary<int, MetroPlan> plans = new Dictionary<int, MetroPlan>();
        internal static MetroPlan Plan(int seed)
        {
            if (!plans.TryGetValue(seed, out var p)) plans[seed] = p = MetroPlan.Generate(MetroSettings.Default(seed));
            return p;
        }

        static readonly NodeKind[] LineEnds = { NodeKind.Edge, NodeKind.Junction, NodeKind.Interchange, NodeKind.Terminal, NodeKind.Depot };

        // (1) every highway and El endpoint is an edge, a junction, the interchange, a terminal or the depot
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void EveryLineEnd_IsAnEdgeJunctionInterchangeTerminalOrDepot(int seed)
        {
            var net = Plan(seed).Net;
            foreach (var l in net.Lines)
            {
                Assert.GreaterOrEqual(l.Nodes.Count, 2, l.Name);
                foreach (int n in new[] { l.Nodes[0], l.Nodes[l.Nodes.Count - 1] })
                {
                    var k = net.Nodes[n].Kind;
                    if (l.Kind == NetKind.Ramp) Assert.That(k, Is.EqualTo(NodeKind.Junction).Or.EqualTo(NodeKind.Landing), l.Name);
                    else if (l.Kind == NetKind.Stair) CollectionAssert.Contains(new[] { NodeKind.Station, NodeKind.Terminal, NodeKind.Junction, NodeKind.Landing }, k, l.Name);
                    else CollectionAssert.Contains(LineEnds, k, $"{l.Name} ends at {k}");
                }
            }
        }

        // (2) the network graph is one connected component
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void NetworkGraph_IsOneComponent(int seed) => Assert.AreEqual(1, Plan(seed).Net.Components());

        // (3) overlapping decks of different lines differ by 12 m or more, except at junctions
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void CrossingDecks_KeepTwelveMetres_ExceptAtJunctions(int seed)
        {
            var p = Plan(seed); var runs = new List<Run>(p.Net.Runs());
            for (int a = 0; a < runs.Count; a++)
                for (int b = a + 1; b < runs.Count; b++)
                {
                    Run r = runs[a], s = runs[b];
                    if (r.Line == s.Line || !r.Overlaps(s.X0, s.Z0, s.X1, s.Z1)) continue;
                    for (int z = System.Math.Max(r.Z0, s.Z0); z < System.Math.Min(r.Z1, s.Z1); z += 8)
                        for (int x = System.Math.Max(r.X0, s.X0); x < System.Math.Min(r.X1, s.X1); x += 8)
                        {
                            if (p.Net.Junctions.Exists(j => j.Contains(x + 4, z + 4))) continue;
                            Assert.GreaterOrEqual(System.Math.Abs(r.Top(x, z) - s.Top(x, z)), 12,
                                $"{p.Net.Lines[r.Line].Name} and {p.Net.Lines[s.Line].Name} at {x},{z}");
                        }
                }
        }

        // (4) no highway or El deck over the plaza disc (only the Plaza terminal touches the mouth)
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void NoDeck_OverThePlazaDisc(int seed)
        {
            var p = Plan(seed); var pz = p.Plaza;
            foreach (var r in p.Net.Runs())
                for (int z = r.Z0; z < r.Z1; z += 8)
                    for (int x = r.X0; x < r.X1; x += 8)
                    {
                        long dx = x + 4 - pz.CX, dz = z + 4 - pz.CZ;
                        Assert.GreaterOrEqual(dx * dx + dz * dz, (long)Plaza.FloorR * Plaza.FloorR, $"{p.Net.Lines[r.Line].Name} at {x},{z}");
                    }
        }

        // (7) the macro walk from the insertion reaches every highway leg top
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void MacroWalk_ReachesEveryHighwayLegTop(int seed)
        {
            var p = Plan(seed); var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            foreach (var l in p.Net.Lines)
                if (l.Kind == NetKind.Highway)
                    foreach (var r in l.Runs)
                    {
                        int x = (r.X0 + r.X1) / 2 / 8 * 8 + 4, z = (r.Z0 + r.Z1) / 2 / 8 * 8 + 4;
                        Assert.IsTrue(Reached(p, seen, x, z, r.Top(x, z)), $"{l.Name} at {x},{r.Top(x, z)},{z}");
                    }
        }

        internal static bool Reached(MetroPlan p, bool[] seen, int x, int z, int y)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        int n = p.NodeAt(x + 8 * dx, z + 8 * dz, y + dy);
                        if (n >= 0 && seen[n]) return true;
                    }
            return false;
        }

        // ---- highway shape ----

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void FourLegs_LeaveTheInterchange_OnFourDifferentDecks(int seed)
        {
            var p = Plan(seed); var ic = p.Interchange; var tops = new HashSet<int>();
            var legs = p.Net.Lines.FindAll(l => l.Kind == NetKind.Highway);
            Assert.AreEqual(p.Net.CanyonBlocked ? 3 : 4, legs.Count);
            foreach (var l in legs)
            {
                Assert.AreEqual(NodeKind.Interchange, p.Net.Nodes[l.Nodes[0]].Kind, l.Name);
                var first = l.Runs.Find(r => r.Overlaps(ic.X0, ic.Z0, ic.X1, ic.Z1));
                Assert.IsNotNull(first, $"{l.Name} touches the interchange");
                bool lowEnd = l.AlongX ? first.X0 < ic.XM : first.Z0 < ic.ZB;
                tops.Add(lowEnd ? first.TopAt(first.Cells - 1) : first.TopAt(0));
            }
            Assert.AreEqual(legs.Count, tops.Count, "one deck per leg");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void GroundUnderAHighway_IsStreetOrArea_NeverABuilding(int seed)
        {
            var p = Plan(seed);
            foreach (var l in p.Net.Lines)
                if (l.Kind == NetKind.Highway)
                    foreach (var r in l.Runs)
                        for (int z = r.Z0; z < r.Z1; z += 8)
                            for (int x = r.X0; x < r.X1; x += 8)
                            {
                                int i = p.CellIndex(x, z);
                                Assert.IsFalse(p.Kind[i] == (byte)CellKind.Lot && p.LotId[i] != 0 && p.Lots[p.LotId[i]].Roof > r.Top(x, z) - 14,
                                    $"{l.Name} over a building at {x},{z}");
                            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void RampPairs_LandOnArterials_384mApartOnALeg(int seed)
        {
            var p = Plan(seed); var net = p.Net; int ramps = 0;
            foreach (var leg in net.Lines)
            {
                if (leg.Kind != NetKind.Highway) continue;
                var at = new List<int>();
                foreach (int n in leg.Nodes)
                    if (net.Nodes[n].Kind == NodeKind.Junction && net.Hub != n) at.Add(leg.AlongX ? net.Nodes[n].X : net.Nodes[n].Z);
                at.Sort();
                for (int i = 1; i < at.Count; i++)
                    if (at[i] != at[i - 1]) Assert.GreaterOrEqual(at[i] - at[i - 1], 384, $"{leg.Name} ramps at {at[i - 1]} and {at[i]}");
            }
            foreach (var l in net.Lines)
            {
                if (l.Kind != NetKind.Ramp) continue;
                ramps++;
                var land = net.Nodes[l.Nodes[1]];
                var r = l.Runs[0];
                int lx = r.AlongX ? (land.X == r.X0 ? r.X0 - 8 : r.X1) : r.X0, lz = r.AlongX ? r.Z0 : (land.Z == r.Z0 ? r.Z0 - 8 : r.Z1);
                Assert.AreEqual((byte)CellKind.Street, p.Kind[p.CellIndex(lx, lz)], $"{l.Name} lands at {lx},{lz}");
            }
            Assert.Greater(ramps, 0, "at least one ramp in the city");
        }

        [Test]
        public void InterchangeOff_HighwaysMeetAtATJunction()
        {
            var s = MetroSettings.Default(4); s.Interchange = 0;
            var net = MetroPlan.Generate(s).Net;
            Assert.AreEqual(NodeKind.Junction, net.Nodes[net.Hub].Kind);
            Assert.AreEqual(2, net.Lines.FindAll(l => l.Kind == NetKind.Highway).Count);
            Assert.AreEqual(1, net.Components());
        }

        [TestCase(2)] [TestCase(3)]
        public void LegsKnob_SetsTheLegCount(int legs)
        {
            var s = MetroSettings.Default(4); s.Legs = legs;
            Assert.AreEqual(legs, MetroPlan.Generate(s).Net.Lines.FindAll(l => l.Kind == NetKind.Highway).Count);
        }

        // ---- El rail (step 3) ----

        // (5) stations over streets (or the avenue), 256 m apart on a line; junctions 384 m apart on a line
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void Stations_OverStreets_256mApart_Junctions384mApart(int seed)
        {
            var p = Plan(seed); var net = p.Net;
            foreach (var l in net.Lines)
            {
                if (l.Kind != NetKind.El) continue;
                var st = new List<int>(); var jn = new List<int>();
                foreach (int i in l.Nodes)
                {
                    var n = net.Nodes[i]; int a = l.AlongX ? n.X : n.Z;
                    bool stop = n.Kind == NodeKind.Station || n.Kind == NodeKind.Terminal || i == p.JunctionStation;
                    if (stop)
                    {
                        st.Add(a);
                        if (l.Name == "Line 1" && n.Kind == NodeKind.Station)   // where Line 1 crosses an arterial
                            Assert.IsTrue(p.ArtX.Exists(x => n.X >= x && n.X < x + p.ArtW(x, true) + 8), $"{l.Name} station at {n.X},{n.Z}");
                        else
                        {
                            var k = (CellKind)p.Kind[p.CellIndex(l.AlongX ? n.X : n.X - 2, n.Z)];
                            Assert.That(k, Is.EqualTo(CellKind.Street).Or.EqualTo(CellKind.Avenue), $"{l.Name} {n.Kind} at {n.X},{n.Z}");
                        }
                    }
                    if (n.Kind == NodeKind.Junction) jn.Add(a);
                }
                foreach (var list in new[] { st, jn })
                {
                    list.Sort();
                    int min = list == st ? 256 : 384;
                    for (int i = 1; i < list.Count; i++) Assert.GreaterOrEqual(list[i] - list[i - 1], min, $"{l.Name} at {list[i - 1]} and {list[i]}");
                }
            }
        }

        // (7) the macro walk reaches every El platform and the depot deck
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)] [TestCase(42)] [TestCase(1234)]
        public void MacroWalk_ReachesEveryElPlatform_AndTheDepotDeck(int seed)
        {
            var p = Plan(seed); var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            foreach (var l in p.Net.Lines)
                if (l.Kind == NetKind.Depot || l.Kind == NetKind.El)
                    foreach (var r in l.Runs)
                    {
                        if (l.Kind == NetKind.El && !r.Station) continue;
                        int x = (r.X0 + r.X1) / 2 / 8 * 8 + 4, z = (r.Z0 + r.Z1) / 2 / 8 * 8 + 4;
                        Assert.IsTrue(Reached(p, seen, x, z, MetroRail.Top), $"{l.Name} platform at {x},{z}");
                    }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void Line1_EndsAtThePlazaTerminal_AndMeetsLine2AtTheJunction(int seed)
        {
            var p = Plan(seed); var net = p.Net;
            var l1 = net.Lines.Find(l => l.Name == "Line 1"); var l2 = net.Lines.Find(l => l.Name == "Line 2");
            Assert.IsNotNull(l1); Assert.IsNotNull(l2);
            var term = net.Nodes[l1.Nodes[l1.Nodes.Count - 1]];
            Assert.AreEqual(NodeKind.Terminal, term.Kind);
            Assert.Less(System.Math.Abs(term.X - p.Plaza.CX), Plaza.R + 96 + 64, "at the plaza mouth");
            Assert.IsTrue(l1.Nodes.Contains(p.JunctionStation) && l2.Nodes.Contains(p.JunctionStation));
            Assert.AreEqual(MetroRail.Top, net.Nodes[p.JunctionStation].Y, "one level");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Depot_Is128By192_At40_JoinedToLine2(int seed)
        {
            var p = Plan(seed); var d = p.Net.Lines.Find(l => l.Kind == NetKind.Depot);
            Assert.IsNotNull(d, "a depot");
            var r = d.Runs[0];
            Assert.AreEqual((128, 192, 40), (r.X1 - r.X0, r.Z1 - r.Z0, r.YA));
            Assert.AreEqual(NodeKind.Junction, p.Net.Nodes[d.Nodes[0]].Kind);
            Assert.IsTrue(p.Net.Lines.Find(l => l.Name == "Line 2").Nodes.Contains(d.Nodes[0]));
        }

        [Test]
        public void Line3_IsOffByDefault_AndRunsFromTheDepotWhenOn()
        {
            Assert.IsNull(Plan(4).Net.Lines.Find(l => l.Name == "Line 3"));
            int found = 0;
            foreach (int seed in new[] { 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                var s = MetroSettings.Default(seed); s.Freight = 1;
                var p = MetroPlan.Generate(s); var l3 = p.Net.Lines.Find(l => l.Name == "Line 3");
                if (l3 == null) continue;
                found++;
                Assert.AreEqual(NodeKind.Depot, p.Net.Nodes[l3.Nodes[0]].Kind);
                Assert.AreEqual(NodeKind.Edge, p.Net.Nodes[l3.Nodes[1]].Kind);
                Assert.AreEqual(1, p.Net.Components());
            }
            Assert.Greater(found, 0, "Line 3 fits in at least one of eight cities");
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void BuildingsUnderTheEl_Stop16mBelowTheDeck(int seed)
        {
            var p = Plan(seed);
            foreach (var l in p.Net.Lines)
                if (l.Kind == NetKind.El || l.Kind == NetKind.Depot)
                    foreach (var r in l.Runs)
                        for (int z = r.Z0 / 8 * 8; z < r.Z1; z += 8)
                            for (int x = r.X0 / 8 * 8; x < r.X1; x += 8)
                            {
                                int i = p.CellIndex(x, z);
                                if (p.Kind[i] == (byte)CellKind.Lot) Assert.LessOrEqual(p.Roof[i], MetroRail.Top - 16, $"{l.Name} at {x},{z}");
                            }
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)]
        public void Metro_M1EndsAtCentral_StationsHaveStreetKiosks(int seed)
        {
            var p = Plan(seed);
            Assert.AreEqual(1, p.Tubes.Count, "one metro line per 1536 m");
            Assert.AreEqual((p.Plaza.CX, p.Plaza.CZ), (p.Tubes[0].Stations[0].x, p.Tubes[0].Stations[0].z), "Central");
            foreach (var t in p.Tubes)
                for (int i = 1; i < t.Stations.Count; i++)
                {
                    var (x, z) = t.Stations[i];
                    Assert.GreaterOrEqual(System.Math.Abs(x - t.Stations[i - 1].x) + System.Math.Abs(z - t.Stations[i - 1].z), 256, t.Name);
                }
            foreach (var (x, z) in p.Kiosks)
            {
                var k = (CellKind)p.Kind[p.CellIndex(x, z)];
                Assert.That(k, Is.EqualTo(CellKind.Street).Or.EqualTo(CellKind.Plaza), $"kiosk at {x},{z}");
            }
            Assert.GreaterOrEqual(p.Kiosks.Count, 4);
        }

        [TestCase(1)] [TestCase(4)] [TestCase(42)] [TestCase(1234)]
        public void TramLoops_AreClosedRingsOfStreet(int seed)
        {
            var s = MetroSettings.Default(seed); s.Trams = 3;
            var p = MetroPlan.Generate(s);
            Assert.Greater(p.TramLoops.Count, 0);
            foreach (var a in p.TramLoops)
                for (int x = a.X0; x <= a.X1; x += 8)
                    for (int z = a.Z0; z <= a.Z1; z += 8)
                        if (x == a.X0 || x == a.X1 || z == a.Z0 || z == a.Z1)
                            Assert.AreEqual((byte)CellKind.Street, p.Kind[p.CellIndex(x, z)], $"loop cell {x},{z}");
        }

        // ---- bigger cities (kr0 round 1): District and Manhattan, seeds 1 and 4 ----

        static readonly Dictionary<(int, int), MetroPlan> big = new Dictionary<(int, int), MetroPlan>();
        static MetroPlan Big(int preset, int seed)
        {
            if (!big.TryGetValue((preset, seed), out var p)) big[(preset, seed)] = p = MetroPlan.Generate(MetroSettings.Preset(preset, seed));
            return p;
        }

        [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)]
        public void BigCity_OneInterchangePer3072m_JoinedByTheTrunk(int preset, int seed)
        {
            var p = Big(preset, seed); var net = p.Net;
            Assert.AreEqual((p.SizeX + 3071) / 3072, p.Interchanges.Count, "interchanges");
            Assert.AreEqual(p.Interchanges.Count - 1, net.Lines.FindAll(l => l.Name == "Trunk").Count, "trunk links");
            foreach (var t in net.Lines.FindAll(l => l.Name == "Trunk"))
                Assert.AreEqual((NodeKind.Interchange, NodeKind.Interchange), (net.Nodes[t.Nodes[0]].Kind, net.Nodes[t.Nodes[t.Nodes.Count - 1]].Kind));
            Assert.AreEqual(1, net.Components(), "one network");
        }

        [TestCase(2, 1)] [TestCase(2, 4)] [TestCase(3, 1)] [TestCase(3, 4)]
        public void BigCity_LineEnds_Gaps_AndTheWalk(int preset, int seed)
        {
            var p = Big(preset, seed); var net = p.Net;
            foreach (var l in net.Lines)
            {
                if (l.Kind == NetKind.Ramp || l.Kind == NetKind.Stair) continue;
                foreach (int n in new[] { l.Nodes[0], l.Nodes[l.Nodes.Count - 1] })
                    CollectionAssert.Contains(LineEnds, net.Nodes[n].Kind, $"{l.Name} ends at {net.Nodes[n].Kind}");
            }
            var runs = new List<Run>(net.Runs());
            for (int a = 0; a < runs.Count; a++)
                for (int b = a + 1; b < runs.Count; b++)
                {
                    Run r = runs[a], s = runs[b];
                    if (r.Line == s.Line || !r.Overlaps(s.X0, s.Z0, s.X1, s.Z1)) continue;
                    for (int z = System.Math.Max(r.Z0, s.Z0); z < System.Math.Min(r.Z1, s.Z1); z += 8)
                        for (int x = System.Math.Max(r.X0, s.X0); x < System.Math.Min(r.X1, s.X1); x += 8)
                            if (!net.Junctions.Exists(j => j.Contains(x + 4, z + 4)))
                                Assert.GreaterOrEqual(System.Math.Abs(r.Top(x, z) - s.Top(x, z)), 12, $"{net.Lines[r.Line].Name} and {net.Lines[s.Line].Name} at {x},{z}");
                }
            var seen = MetroWalk.Macro(p, p.InsertX, p.InsertZ, 0);
            foreach (var l in net.Lines)
                foreach (var r in l.Runs)
                {
                    if (l.Kind == NetKind.Ramp || l.Kind == NetKind.Stair || (l.Kind == NetKind.El && !r.Station)) continue;
                    int x = (r.X0 + r.X1) / 2 / 8 * 8 + 4, z = (r.Z0 + r.Z1) / 2 / 8 * 8 + 4;
                    Assert.IsTrue(Reached(p, seen, x, z, r.Top(x, z)), $"{l.Name} at {x},{z}");
                }
        }

        [Test]
        public void Manhattan_HasACrossLinePer1536m()
        {
            var p = Big(3, 4);
            Assert.GreaterOrEqual(p.Net.Lines.FindAll(l => l.Kind == NetKind.El && !l.AlongX).Count, p.SizeX / 1536 - 1);
        }

        [Test]
        public void HighwaysOff_BuildsNoNetwork() => Assert.AreEqual(0, MetroPlan.Generate(MetroSettings.Legacy(4)).Net.Lines.Count);
    }
}
