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
                int lx = r.AlongX ? (land.X == r.X0 ? r.X0 - 8 : r.X1) : land.X - 4, lz = r.AlongX ? land.Z - 4 : (land.Z == r.Z0 ? r.Z0 - 8 : r.Z1);
                Assert.AreEqual((byte)CellKind.Street, p.Kind[p.CellIndex(lx + 4, lz + 4)], $"{l.Name} lands at {lx},{lz}");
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

        [Test]
        public void HighwaysOff_BuildsNoNetwork() => Assert.AreEqual(0, MetroPlan.Generate(MetroSettings.Legacy(4)).Net.Lines.Count);
    }
}
