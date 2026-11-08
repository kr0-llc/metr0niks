using System.Collections.Generic;
using System.IO;
using Metr0niks.MetroLab.GenBase;
using Metr0niks.MetroLab.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Metr0niks.MetroLab.Tests
{
    // Showcase Street, Stage 1 (design/city-planning.md sections 4, 8 and 9 check 8; metrolab-tdd.md section 7). One rule per test.
    // The plan is built once: it is hand-laid, so it takes a few hundred milliseconds and no seed.
    public class MetroShowcaseTests
    {
        static MetroPlan plan;
        static MetroPlan P => plan ??= MetroShowcase.Build();
        static ShowcaseInfo G => P.Gallery;
        const int A = ShowcaseManifest.Axis;

        static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        static IEnumerable<Box> BoxesOf(int row)
        {
            foreach (var o in G.Owners) if (o.Row == row) for (int k = o.Box0; k < o.Box1; k++) yield return P.Boxes[k];
        }
        static IEnumerable<Disc> DiscsOf(int row)
        {
            foreach (var o in G.Owners) if (o.Row == row) for (int k = o.Disc0; k < o.Disc1; k++) yield return P.Discs[k];
        }

        // ---- the manifest (check 8: the table is the doc's)

        [Test] public void Manifest_Has26Rows_20OfThemBuilt()
        {
            Assert.AreEqual(26, ShowcaseManifest.Rows.Length);
            for (int i = 0; i < 26; i++) Assert.AreEqual(i + 1, ShowcaseManifest.Rows[i].Row, "rows run 1 to 26 in order");
            int built = 0; foreach (var r in ShowcaseManifest.BuiltRows()) built++;
            Assert.AreEqual(20, built, "stage 1 builds the rows marked 1");
            foreach (var r in ShowcaseManifest.Rows) CollectionAssert.Contains(new[] { 1, 2 }, r.Stage);
        }

        [Test] public void Manifest_SpecAndCanonFilesExist_OrTheRowSaysNoArt()
        {
            string canon = Path.Combine(RepoRoot, "art", "levels", "megacity", "canon"), specs = Path.Combine(RepoRoot, "art", "specs");
            foreach (var r in ShowcaseManifest.Rows)
            {
                foreach (var f in r.Canon) Assert.IsTrue(File.Exists(Path.Combine(canon, f)), $"row {r.Row}: canon image {f}");
                foreach (var id in r.Spec) Assert.IsNotEmpty(Directory.GetFiles(specs, $"ASSET-{id}*.md"), $"row {r.Row}: spec ASSET-{id}");
                if (r.Spec.Length == 0) Assert.AreEqual("no art", r.SpecText, $"row {r.Row} says so");
                Assert.IsTrue(r.Status == "proposed" || r.Status == "canon name", $"row {r.Row} status");
            }
        }

        [Test] public void Manifest_KitCodes_AreTheTwelveTrimCodes()
        {
            var ok = new HashSet<string> { "tank", "dish", "ant", "esc", "shut", "balc", "ac", "vent", "pipe", "cable", "corn", "grille" };
            foreach (var r in ShowcaseManifest.Rows) if (r.Kit != null) foreach (var k in r.Kit) Assert.IsTrue(ok.Contains(k), $"row {r.Row}: kit code {k}");
        }

        [Test] public void Slots_DoNotOverlap_OnTheSameLayer()
        {
            var all = new List<(int row, Slot s)>();
            foreach (var r in ShowcaseManifest.Rows) foreach (var s in r.Slots) all.Add((r.Row, s));
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    if (all[i].s.Layer == all[j].s.Layer) Assert.IsFalse(all[i].s.Overlaps(all[j].s), $"rows {all[i].row} and {all[j].row} overlap on the {all[i].s.Layer}");
        }

        [Test] public void GroundSlots_SitOnThe8mGrid()
        {
            foreach (var r in ShowcaseManifest.Rows)
                foreach (var s in r.Slots)
                {
                    if (s.Layer != SlotLayer.Ground) continue;
                    Assert.AreEqual(0, s.X0 % 8, $"row {r.Row} x0"); Assert.AreEqual(0, s.X1 % 8, $"row {r.Row} x1");
                    Assert.AreEqual(0, (A + s.Z0) % 8, $"row {r.Row} z0"); Assert.AreEqual(0, (A + s.Z1) % 8, $"row {r.Row} z1");
                }
        }

        [Test] public void AxisSits_OnACellCentre()
        {
            Assert.AreEqual(4, A % 8, "plan z 508 is a cell centre, so the section's 4, 20, 28 and 36 fall on the grid");
            foreach (int d in new[] { 4, 20, 28, 36 }) { Assert.AreEqual(0, (A + d) % 8); Assert.AreEqual(0, (A - d) % 8); }
        }

        // ---- every built row stands in its slots and nowhere else

        [Test] public void EveryBuiltRow_StandsSomewhere()
        {
            foreach (var r in ShowcaseManifest.BuiltRows())
            {
                bool any = false;
                foreach (var _ in BoxesOf(r.Row)) { any = true; break; }
                foreach (var _ in DiscsOf(r.Row)) { any = true; break; }
                foreach (var s in r.Slots)
                    for (int x = s.X0; x < s.X1 && !any; x += 8)
                        for (int z = s.Z0; z < s.Z1 && !any; z += 8)
                        {
                            int px = x, pz = A + z;
                            if (P.InCity(px, pz) && P.LotId[P.CellIndex(px, pz)] != 0) any = true;
                        }
                Assert.IsTrue(any, $"row {r.Row} {r.Name} stands in the plan");
            }
        }

        [Test] public void Boxes_AndDiscs_OfARow_StayInItsSlots()
        {
            foreach (var r in ShowcaseManifest.BuiltRows())
            {
                foreach (var b in BoxesOf(r.Row))
                {
                    bool in1 = false;
                    foreach (var s in r.Slots) in1 |= b.X0 >= s.X0 - ShowcaseManifest.Apron && b.X1 <= s.X1 + ShowcaseManifest.Apron && b.Z0 - A >= s.Z0 - ShowcaseManifest.Apron && b.Z1 - A <= s.Z1 + ShowcaseManifest.Apron;
                    Assert.IsTrue(in1, $"row {r.Row} {r.Name}: box x {b.X0}..{b.X1}, z {b.Z0 - A}..{b.Z1 - A}, y {b.Y0}..{b.Y1} is outside its slots");
                }
                foreach (var d in DiscsOf(r.Row))
                {
                    bool in1 = false;
                    foreach (var s in r.Slots) in1 |= d.CX - d.R1 >= s.X0 - ShowcaseManifest.Apron && d.CX + d.R1 <= s.X1 + ShowcaseManifest.Apron && d.CZ - d.R1 - A >= s.Z0 - ShowcaseManifest.Apron && d.CZ + d.R1 - A <= s.Z1 + ShowcaseManifest.Apron;
                    Assert.IsTrue(in1, $"row {r.Row} {r.Name}: disc at {d.CX}, {d.CZ - A} r {d.R1} is outside its slots");
                }
            }
        }

        [Test] public void Lots_AndSites_StandOnlyInASlot()
        {
            for (int i = 0; i < P.NX * P.NZ; i++)
            {
                if (P.LotId[i] == 0 || G.Backdrop.Contains(P.LotId[i])) continue;   // the backdrop is not a row (city-planning.md section 8)
                int x = (i % P.NX) * 8 + 4, z = (i / P.NX) * 8 + 4 - A;
                ShowcaseRow hit = null;
                foreach (var r in ShowcaseManifest.BuiltRows()) foreach (var s in r.Slots) if (s.Layer == SlotLayer.Ground && s.Contains(x, z)) hit = r;
                Assert.IsNotNull(hit, $"lot cell at x {x}, z {z} is in no slot");
            }
            foreach (var s in P.Sites)
            {
                ShowcaseRow hit = null;
                foreach (var r in ShowcaseManifest.BuiltRows()) foreach (var sl in r.Slots) if (sl.X0 == s.X0 && sl.X1 == s.X1 && A + sl.Z0 == s.Z0 && A + sl.Z1 == s.Z1) hit = r;
                Assert.IsNotNull(hit, $"{s.Kind} site is a row's slot");
            }
        }

        [Test] public void StreetBand_IsStreet_KerbToKerb()
        {
            for (int z = A - 36; z < A + 36; z += 8)
                for (int x = ShowcaseManifest.Stage1X0; x < ShowcaseManifest.Stage1X1; x += 8)
                    Assert.AreEqual((byte)CellKind.Street, P.Kind[P.CellIndex(x, z)], $"street at x {x}, z {z - A}");
        }

        // ---- lanes, pavement, headroom

        [Test] public void Lanes_HoldNothing_ButMedianPillars()
        {
            foreach (var b in P.Boxes)
            {
                if (b.Y1 <= 0 || b.X1 <= ShowcaseManifest.Stage1X0 || b.X0 >= ShowcaseManifest.Stage1X1) continue;
                if (b.Z1 - A <= -ShowcaseManifest.LaneHalf || b.Z0 - A >= ShowcaseManifest.LaneHalf) continue;   // not over a lane
                if (b.Y0 >= 12) continue;                                                                       // overhead, 12 m up or more
                bool median = b.Z0 - A >= -4 && b.Z1 - A <= 4 && b.Colour == Ink.Pillar;
                Assert.IsTrue(median, $"a box in a lane: x {b.X0}..{b.X1}, z {b.Z0 - A}..{b.Z1 - A}, y {b.Y0}..{b.Y1}");
            }
            foreach (var d in P.Discs)
                if (d.Y1 > 0 && d.Y0 < 12 && d.CX + d.R1 > ShowcaseManifest.Stage1X0 && d.CX - d.R1 < ShowcaseManifest.Stage1X1)
                    Assert.IsFalse(d.CZ - d.R1 - A < ShowcaseManifest.LaneHalf && d.CZ + d.R1 - A > -ShowcaseManifest.LaneHalf, $"a disc in a lane at x {d.CX}");
        }

        [Test] public void Pavement_HoldsOnlyLamps_And_Headroom_IsAtLeast12m()
        {
            foreach (var b in P.Boxes)
            {
                if (b.Y1 <= 0 || b.X1 <= ShowcaseManifest.Stage1X0 || b.X0 >= ShowcaseManifest.Stage1X1) continue;
                if (b.Z1 - A <= ShowcaseManifest.LaneHalf && b.Z0 - A >= -ShowcaseManifest.LaneHalf) continue;   // the lanes have their own test
                bool overPavement = b.Z0 - A < ShowcaseManifest.PavementHalf && b.Z1 - A > ShowcaseManifest.LaneHalf || b.Z1 - A > -ShowcaseManifest.PavementHalf && b.Z0 - A < -ShowcaseManifest.LaneHalf;
                if (!overPavement) continue;
                bool pole = b.X1 - b.X0 == 2 && (b.X0 - 896) % 32 == 0 && b.X0 >= 896 && (b.Z0 - A == -26 || b.Z0 - A == 24) && b.Y1 <= 5;
                bool head = b.X1 - b.X0 == 4 && (b.X0 + 1 - 896) % 32 == 0 && b.X0 + 1 >= 896 && (b.Z0 - A == -27 || b.Z0 - A == 23) && b.Y0 == 5 && b.Y1 == 6;
                Assert.IsTrue(b.Y0 >= 12 || pole || head, $"over the pavement: x {b.X0}..{b.X1}, z {b.Z0 - A}..{b.Z1 - A}, y {b.Y0}..{b.Y1} leaves less than 12 m of headroom and is not one of the lamps (every 32 m from x 896)");
            }
        }

        [Test] public void Lanes_AreWalkable_ExceptTheMedianPillar()
        {
            int blocked = 0;
            for (int z = A - 20; z < A + 20; z += 8)
                for (int x = ShowcaseManifest.Stage1X0; x < ShowcaseManifest.Stage1X1; x += 8)
                {
                    if (P.NodeAt(x + 4, z + 4, 0) < 0) { blocked++; Assert.IsTrue(z + 4 - A >= -4 && z + 4 - A <= 4, $"a blocked lane cell at x {x + 4}, z {z + 4 - A}"); }
                }
            Assert.LessOrEqual(blocked, 3, "the Cross line's one pillar on the median");
        }

        // ---- the walk

        [Test] public void Walk_ReachesEveryStop_FromTheStreet()
        {
            var stops = G.Stops;
            Assert.AreEqual(20, stops.Count, "one stop a built row");
            var seen = MetroWalk.Macro(P, stops[0].StandX, stops[0].StandZ, 0);
            foreach (var s in stops)
            {
                int n = P.NodeAt(s.StandX, s.StandZ, 0);
                Assert.GreaterOrEqual(n, 0, $"stop {s.Row} {s.Name}: nowhere to stand at x {s.StandX}");
                Assert.IsTrue(seen[n], $"stop {s.Row} {s.Name}: the street does not reach it");
                int dz = s.StandZ - A;
                Assert.IsTrue(System.Math.Abs(dz) <= ShowcaseManifest.LaneHalf, $"stop {s.Row} stands in a lane, z {dz}");
            }
        }

        [Test] public void Walk_StepAlongTheLane_ReachesTheEnd_AtTheMechsSpeed()
        {
            float x = 420, z = A + 8; int y = 0;
            int steps = 0;
            while (x < 1890 && steps++ < 6000)
            {
                var r = ShowcaseWalk.Step(P, x, z, y, ShowcaseWalk.Speed * .05f, 0);
                Assert.GreaterOrEqual(r.x, x, "never backwards");
                if (r.x == x) Assert.Fail($"stuck at x {x}");
                x = r.x; z = r.z; y = r.y;
            }
            Assert.GreaterOrEqual(x, 1890);
            Assert.AreEqual(0, y, "the lane is flat");
            Assert.LessOrEqual(steps * .05f, (1890 - 420) / ShowcaseWalk.Speed + 1, "8 m/s: about three minutes the length of Stage 1");
        }

        [Test] public void Walk_IsStopped_ByAWall_And_SlidesAlongIt()
        {
            // the plain wall closing the street's west end: 16 m thick at x 384..400
            var a = ShowcaseWalk.Step(P, 404, A + 8, 0, -12, 0);
            Assert.AreEqual(404, a.x, "the wall stops it"); Assert.AreEqual(A + 8, a.z);
            var b = ShowcaseWalk.Step(P, 404, A + 8, 0, -12, 3);
            Assert.AreEqual(404, b.x); Assert.AreEqual(A + 11, b.z, 1e-4, "it slides along the wall");
        }

        [Test] public void Stops_AreNamedAndOrdered_AndSayWhatIsProposed()
        {
            var stops = G.Stops;
            for (int i = 1; i < stops.Count; i++) Assert.GreaterOrEqual(stops[i].StandX, stops[i - 1].StandX, "west to east");
            var rows = new HashSet<int>();
            foreach (var s in stops)
            {
                Assert.IsTrue(rows.Add(s.Row), "one stop a row");
                StringAssert.Contains(s.Name, s.Label);
                Assert.IsTrue(s.Label.EndsWith("proposed") || s.Label.EndsWith("canon name"), s.Label);
            }
            StringAssert.Contains("Night Bazaar  ASSET-028  canon name", G.Stops.Find(s => s.Row == 4).Label);
            StringAssert.Contains("Metro kiosk  no art  proposed", G.Stops.Find(s => s.Row == 9).Label);
        }

        [Test] public void EyeShots_AreNeverInsideASolid()
        {
            foreach (var s in G.Stops)
            {
                var e = ShowcaseLevel.EyeAt(P, s);
                Assert.IsFalse(ShowcaseInfo.Solid(P, e.x, e.y, e.z), $"stop {s.Row} {s.Name}: the eye shot at {e} is inside a solid");
                var h = ShowcaseLevel.HeroAt(P, s);
                Assert.IsFalse(ShowcaseInfo.Solid(P, h.x, h.y, h.z), $"stop {s.Row} {s.Name}: the hero shot at {h} is inside a solid");
            }
        }

        [Test] public void HeroShots_StayInThePlot_AndKeepTheTopInA50DegreeLens()
        {
            foreach (var st in G.Stops)
            {
                if (st.Out == 0) continue;
                var e = ShowcaseLevel.EyeAt(P, st); var h = ShowcaseLevel.HeroAt(P, st); var look = ShowcaseLevel.HeroLook(P, st);
                Assert.IsTrue(h.x >= 0 && h.x < P.SizeX && h.z >= 0 && h.z < P.SizeZ, $"row {st.Row} {st.Name}: the hero shot at {h} is outside the plot");
                Assert.GreaterOrEqual(Mathf.Abs(h.z - st.FaceZ), Mathf.Abs(e.z - st.FaceZ) - .01f, $"row {st.Row}: the hero shot is no nearer than the eye shot");
                var top = new Vector3(st.FaceX, st.Height, st.FaceZ + st.Out * st.Depth * .5f);
                float ang = Vector3.Angle(look - h, top - h);
                Assert.LessOrEqual(ang, 25f, $"row {st.Row} {st.Name}: the top is {ang:0.0} degrees off the axis, outside a 50 degree lens");
            }
        }

        // ---- networks and line ends

        [Test] public void LineEnds_AreLegal_AndBuilt()
        {
            var net = P.Net;
            Assert.AreEqual(1, net.Components(), "one connected graph");
            foreach (var l in net.Lines)
            {
                if (l.Nodes.Count == 0) continue;
                foreach (int n in new[] { l.Nodes[0], l.Nodes[l.Nodes.Count - 1] })
                {
                    var k = net.Nodes[n].Kind;
                    Assert.IsTrue(k == NodeKind.Terminal || k == NodeKind.Junction || k == NodeKind.Landing || k == NodeKind.Edge || k == NodeKind.Depot, $"{l.Name} ends at a {k}");
                    if (k != NodeKind.Edge) continue;
                    var end = G.Ends.Find(e => e.Node == n);
                    Assert.AreEqual(EndKind.Tunnel, end.Kind, $"{l.Name}: an edge end on the Showcase is a tunnel portal (no run-out: the overview sees both plot edges)");
                    AssertPortalBuilt(end);
                }
            }
            foreach (var e in G.Ends) Assert.IsTrue(e.Kind == EndKind.Tunnel || e.Kind == EndKind.Terminal || e.Kind == EndKind.Junction || e.Kind == EndKind.StairFoot, $"an end of kind {e.Kind}");
            Assert.AreEqual(2, G.Ends.FindAll(e => e.Kind == EndKind.Tunnel).Count, "both Cross line ends");
        }

        // The built object, not the kind: the wall pieces at the end are at least 64 m wide, 64 m deep and 64 m tall, with a 16 x 16 m opening over the deck and a solid block under it.
        void AssertPortalBuilt(ShowcaseInfo.End end)
        {
            int deck = MetroRail.Top; bool south = end.Z < P.SizeZ / 2;
            Box left = default, right = default, lintel = default, under = default; bool l = false, r = false, t = false, u = false;
            foreach (var b in BoxesOf(26))
            {
                if (b.Colour != Ink.Stone || !(south ? b.Z0 == 0 : b.Z1 == P.SizeZ)) continue;
                if (b.Y0 == 0 && b.Y1 == deck - 4) { under = b; u = true; }
                else if (b.Y0 == 0 && b.X1 <= ShowcaseManifest.CrossX) { left = b; l = true; }
                else if (b.Y0 == 0 && b.X0 > ShowcaseManifest.CrossX) { right = b; r = true; }
                else if (b.Y0 == deck + 16) { lintel = b; t = true; }
            }
            Assert.IsTrue(l && r && t && u, $"the {(south ? "south" : "north")} portal: two wall pieces, a lintel and a block under the deck");
            Assert.AreEqual(16, right.X0 - left.X1, "the opening is 16 m wide for the El");
            Assert.GreaterOrEqual(right.X1 - left.X0, 64, "an edge wall at least 64 m wide");
            Assert.GreaterOrEqual(left.Z1 - left.Z0, 64, "at least 64 m deep: a block of the city, not a fence"); Assert.GreaterOrEqual(right.Z1 - right.Z0, 64);
            Assert.AreEqual(deck + 24, left.Y1, "rising to the deck top plus 24 m, 64 m tall"); Assert.GreaterOrEqual(left.Y1, 64); Assert.AreEqual(deck + 24, lintel.Y1);
            Assert.AreEqual(16, lintel.Y0 - deck, "16 m clear above the deck");
            Assert.AreEqual(left.X1, lintel.X0); Assert.AreEqual(right.X0, lintel.X1);
            Assert.AreEqual(left.X1, under.X0); Assert.AreEqual(right.X0, under.X1); Assert.GreaterOrEqual(under.Z1 - under.Z0, 64, "solid under the deck for the block's depth");
            bool sign = false; foreach (var b in BoxesOf(26)) sign |= b.Colour == Ink.NeonCyan && b.Y0 == deck + 16 && b.X0 == left.X1 && (south ? b.Z1 == left.Z1 : b.Z0 == left.Z0);
            Assert.IsTrue(sign, "cyan El signage on the face");
        }

        [Test] public void NoRunOut_OnTheShowcase_And_NoPylonsAtTheOldRunOut()
        {
            foreach (var e in G.Ends) Assert.AreNotEqual(EndKind.RunOut, e.Kind);
            foreach (var b in P.Boxes)
                if (b.Colour == Ink.Pillar && b.Y0 == 0 && (b.X0 == 826 || b.X0 == 846) && b.Z0 - A >= 492) Assert.Fail($"a pylon of the old run-out at x {b.X0}, z {b.Z0 - A}");
            var run = P.Net.Lines.Find(ln => ln.Name == "Line 2").Runs[0];
            Assert.AreEqual(P.SizeZ, run.Z1, "the deck still reaches the edge, inside the tunnel");
        }

        [Test] public void Terminal_HasBufferStops_AtItsDeadEnd()
        {
            int n = 0;
            foreach (var b in BoxesOf(3)) if (b.X0 == 416 && b.Colour == Ink.Slate && b.Y0 == MetroRail.Top) n++;
            Assert.AreEqual(1, n);
            var l1 = P.Net.Lines.Find(ln => ln.Name == "Line 1");
            Assert.AreEqual(NodeKind.Terminal, P.Net.Nodes[l1.Nodes[0]].Kind);
            Assert.AreEqual(NodeKind.Junction, P.Net.Nodes[l1.Nodes[l1.Nodes.Count - 1]].Kind, "the El ends where it meets the Cross line");
        }

        [Test] public void ElDecks_ClearTheStreet_By36m()
        {
            foreach (var r in P.Net.Runs())
            {
                if (P.Net.Lines[r.Line].Kind == NetKind.Stair) continue;
                Assert.AreEqual(MetroRail.Top, r.YA); Assert.AreEqual(MetroRail.Top, r.YB);
                Assert.GreaterOrEqual(r.YA - 4 - 24, 12, "underside 36: at least 12 m over a 24 m highway's traffic, 36 over the street");
            }
        }

        [Test] public void Under_TheEl_NothingPasses32m()
        {
            foreach (var row in new[] { 4, 5, 6 })
                foreach (var b in BoxesOf(row))
                {
                    bool underEl = (b.X1 > 416 && b.X0 < 512 && b.Z1 - A > -72 && b.Z0 - A < -48) || (b.X1 > 512 && b.X0 < 808 && b.Z1 - A > ShowcaseManifest.ElZ0 && b.Z0 - A < ShowcaseManifest.ElZ1);
                    if (underEl && b.Colour != Ink.Pillar) Assert.LessOrEqual(b.Y1, 32, $"row {row}: box under the El reaches {b.Y1} m");
                }
            for (int cz = (A - 72) / 8; cz < (A - 48) / 8; cz++)
                for (int cx = 416 / 8; cx < 808 / 8; cx++)
                {
                    int i = cz * P.NX + cx;
                    if (P.LotId[i] != 0) Assert.LessOrEqual(P.Roof[i], 32, $"lot roof under the El at cell {cx},{cz}");
                }
        }

        // ---- rows

        [Test] public void ChopShop_ShutterIs16mWide_And10mHigh_ForAStandingMech()
        {
            var boxes = new List<Box>(BoxesOf(5));
            float zFront = A - 38;   // inside the front wall
            for (float y = .5f; y < 10; y += 1) for (float x = 600.5f; x < 616; x += 1) foreach (var b in boxes)
                    if (b.Macro && x >= b.X0 && x < b.X1 && zFront >= b.Z0 && zFront < b.Z1 && y >= b.Y0 && y < b.Y1) Assert.Fail($"the shutter opening is blocked at x {x}, y {y}");
            bool lintel = false, wallW = false, wallE = false;
            foreach (var b in boxes) { lintel |= b.X0 == 600 && b.X1 == 616 && b.Y0 == 10; wallW |= b.X1 == 600 && b.Y0 == 0; wallE |= b.X0 == 616 && b.Y0 == 0; }
            Assert.IsTrue(lintel && wallW && wallE, "walls either side of the 16 m opening and a lintel at 10 m");
            Assert.Greater(16, 6.5f * .75f); Assert.Greater(10, 6.5f);
        }

        [Test] public void ChopShop_HasCrewLightAndATag_AndStaysUnder32m()
        {
            int pink = 0, cyan = 0; float top = 0;
            foreach (var b in BoxesOf(5)) { if (b.Colour == Ink.NeonPink) pink++; if (b.Colour == Ink.NeonCyan) cyan++; if (b.Y1 > top) top = b.Y1; }
            foreach (var d in DiscsOf(5)) if (d.Y1 > top) top = d.Y1;
            Assert.Greater(pink, 0, "the crew's pink light and tag"); Assert.Greater(cyan, 0);
            Assert.LessOrEqual(top, 32, "under the El");
        }

        [Test] public void Bazaar_Has9SignKinds_AndTheKr0SignOnce_With_ThePink0()
        {
            int signs = 0, pinkZero = 0, creamLetters = 0;
            foreach (var b in BoxesOf(4))
            {
                if (b.Z0 - A == -40 && b.Z1 - A == -38 && b.X0 != 504) signs++;
                if (b.Colour == Ink.NeonPink && b.Z0 - A == -38 && b.X0 >= 440 && b.X1 <= 450) pinkZero++;
                if (b.Colour == Ink.Cream && b.Z0 - A == -38) creamLetters++;
            }
            Assert.AreEqual(9, signs, "cyber cafe, VR escape room, adult VR parlour, hugging lounge, hostess club, karaoke, capsule hotel, mahjong den, cyber clinic");
            Assert.Greater(pinkZero, 0, "the 0 in brand pink"); Assert.Greater(creamLetters, 0, "k and r in white tube");
            // brand pink at the sign is #ff4f9a exactly
            Assert.AreEqual(0xff4f9aU, Ink.Rgb[Ink.NeonPink]);
        }

        [Test] public void Bazaar_KeepsTheCrowdLaneClear_UnderTheEl()
        {
            foreach (var b in BoxesOf(4))
                if (b.Z0 - A < -48 && b.Z1 - A > -60 && b.Y0 < 12 && b.Colour != Ink.Pillar) Assert.Fail($"a box in the crowd lane: x {b.X0}..{b.X1}, y {b.Y0}..{b.Y1}");
        }

        [Test] public void ShopKinds_Rows6And7_UseAll8Kinds()
        {
            var kinds = new HashSet<int>();
            foreach (var l in P.Lots) if (l != null && (l.Use == Use.Slum || l.Use == Use.Market) && l.Shop >= 0) kinds.Add(l.Shop);
            Assert.AreEqual(8, kinds.Count);
        }

        [Test] public void Tenement_HasAMarketSquare_32x32_WithTrash()
        {
            Assert.AreEqual(1, P.Squares.Count);
            var a = P.Squares[0];
            Assert.AreEqual(32, a.X1 - a.X0); Assert.AreEqual(32, a.Z1 - a.Z0);
            Assert.AreEqual(528, a.X0); Assert.AreEqual(A + 36, a.Z0);
            int heaps = 0;
            foreach (var b in BoxesOf(7)) if (b.X0 >= a.X0 && b.X1 <= a.X1 && b.Z0 >= a.Z0 && b.Z1 <= a.Z1 && b.Y1 >= 4) heaps++;
            Assert.GreaterOrEqual(heaps, 6, "trash heaps 4 to 8 m");
        }

        [Test] public void Alleys_Are8mWide_AndEveryOneJoinsAStreet()
        {
            foreach (int i in P.Alleys)
            {
                int cx = i % P.NX, cz = i / P.NX; bool open = false;
                foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int j = (cz + dz) * P.NX + cx + dx;
                    if (j >= 0 && j < P.Kind.Length && P.Kind[j] == (byte)CellKind.Street) open = true;
                }
                Assert.IsTrue(open, $"an alley cell at {cx * 8}, {cz * 8 - A} has no street neighbour");
            }
            Assert.Greater(P.Alleys.Count, 0);
        }

        [Test] public void Heights_FollowTheTable()
        {
            int Top(int row) { int t = 0; foreach (var s in ShowcaseManifest.Find(row).Slots) for (int cz = (A + s.Z0) / 8; cz < (A + s.Z1) / 8; cz++) for (int cx = s.X0 / 8; cx < s.X1 / 8; cx++) { int i = cz * P.NX + cx; if (P.LotId[i] != 0 && P.Roof[i] > t) t = P.Roof[i]; } return t; }
            Assert.AreEqual(ShowcaseMegablockTop, Top(10), "megablock 200"); Assert.AreEqual(MetroShowcase.HqTop, Top(20), "HQ 280 to 416");
            Assert.GreaterOrEqual(Top(13), 24); Assert.LessOrEqual(Top(13), 40);
            Assert.AreEqual(120, Top(19), "hospital wards 120");
            Assert.GreaterOrEqual(Top(11), 96); Assert.LessOrEqual(Top(11), 200);
            Assert.GreaterOrEqual(Top(7), 16); Assert.LessOrEqual(Top(7), 80);
            // spire 64 to 160
            double top = 0; foreach (var b in BoxesOf(14)) top = System.Math.Max(top, b.Y1);
            Assert.GreaterOrEqual(top, 64); Assert.LessOrEqual(top, 160);
        }
        const int ShowcaseMegablockTop = MetroShowcase.MegaTop;

        [Test] public void Factory_HasHalls48To96_AndChimneys120To200()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Factory);
            Assert.GreaterOrEqual(s.Halls, 2);
            foreach (var d in DiscsOf(15)) if (d.Colour == Ink.Slate) { Assert.GreaterOrEqual(d.Y1, 120); Assert.LessOrEqual(d.Y1, 200); }
            Assert.GreaterOrEqual(s.Chimneys, 4);
        }

        [Test] public void PowerPlant_HasHyperboloidTowers160To200_InTheWestHalf()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Power);
            Assert.GreaterOrEqual(s.Towers, 3);
            Assert.GreaterOrEqual(s.TowerTop, 160); Assert.LessOrEqual(s.TowerTop, 200);
            int half = (s.X0 + s.X1) / 2;
            foreach (var d in DiscsOf(17))
                if (d.Colour == Ink.Stone && d.Macro && d.Y0 == 0) Assert.LessOrEqual(d.CX + d.R1, half, "the towers stand in the west half");
        }

        [Test] public void DataCentre_HasHalls48To64_AndStacks96()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Data);
            Assert.GreaterOrEqual(s.Halls, 3);
            int stacks = 0;
            foreach (var d in DiscsOf(16)) if (d.Y1 == 96 && d.Macro) stacks++;
            Assert.AreEqual(2, stacks);
            foreach (var b in BoxesOf(16)) if (b.Macro && b.Y0 == 0) Assert.LessOrEqual(b.Y1, 64);
        }

        [Test] public void Hospital_HasAPodium24_WardsOf120_ARamp_AndACyanRing()
        {
            var lot = P.Lots.Find(l => l != null && l.Use == Use.Hospital);
            Assert.AreEqual(96, lot.X1 - lot.X0); Assert.AreEqual(96, lot.Z1 - lot.Z0);
            bool podium = false, wards = false;
            for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++) for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++) { int i = cz * P.NX + cx; if (P.LotId[i] == lot.Id) { podium |= P.Roof[i] == 24; wards |= P.Roof[i] == 120; } }
            Assert.IsTrue(podium && wards);
            Assert.AreEqual(1, P.HospitalRamps.Count, "the ambulance ramp");
            bool ring = false; foreach (var d in DiscsOf(19)) ring |= d.Colour == Ink.NeonCyan && d.R0 == 12 && d.R1 == 16;
            Assert.IsTrue(ring, "the helipad's cyan ring glyph");
        }

        [Test] public void Hq_IsABladeOnAPodium_WithACrown()
        {
            var lot = P.Lots.Find(l => l != null && l.Use == Use.Hq);
            Assert.AreEqual(96, lot.X1 - lot.X0);
            Assert.GreaterOrEqual(lot.Roof, 280); Assert.LessOrEqual(lot.Roof, 416);
            int rings = 0; foreach (var d in DiscsOf(20)) if (d.Colour == Ink.Holo) { rings++; Assert.GreaterOrEqual(d.Y1 - d.Y0, 4, "a ring 4 m thick"); Assert.GreaterOrEqual(d.R1 - d.R0, 4); Assert.GreaterOrEqual(d.Y0 - lot.Roof, 8, "8 to 16 m above the roof"); Assert.LessOrEqual(d.Y0 - lot.Roof, 16); }
            Assert.GreaterOrEqual(rings, 2, "the hologram crown: continuous cyan rings");
        }

        // M5: a glass blade, not a slab: a 24 m podium over the whole lot, a 48 x 64 m blade whose top 28 percent slants down toward the street in 8 m steps.
        [Test] public void Hq_IsABlade_APodiumOf24_AndATopThatSlantsInSteps()
        {
            var lot = P.Lots.Find(l => l != null && l.Use == Use.Hq);
            var heights = new SortedSet<int>(); int podium = 0, blade = 0, max = 0, min = int.MaxValue;
            for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++) for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++)
            {
                int h = P.Roof[cz * P.NX + cx];
                if (h == 24) podium++; else { blade++; heights.Add(h); max = System.Math.Max(max, h); min = System.Math.Min(min, h); }
            }
            Assert.AreEqual(MetroShowcase.HqTop, max); Assert.AreEqual(144 - 48, podium, "the podium is the lot minus the blade's 6 x 8 cells");
            Assert.AreEqual(48, blade, "a blade 48 m (6 cells) by 64 m (8 cells)");
            Assert.GreaterOrEqual(heights.Count, 8, "a stepped slant, not a flat roof");
            Assert.LessOrEqual(min, MetroShowcase.HqTop * .75f, "the top 25 to 30 percent comes down");
            Assert.GreaterOrEqual(min, MetroShowcase.HqTop * .6f);
            // the slant falls toward the street (south, lower z): the south edge of the blade is lower than the north
            int south = P.Roof[(lot.Z0 / 8 + 3) * P.NX + lot.X0 / 8 + 5], north = P.Roof[(lot.Z0 / 8 + 9) * P.NX + lot.X0 / 8 + 5];
            Assert.Less(south, north);
        }

        [Test] public void Megablock_HasACourtyard_AndASkybridge()
        {
            var lot = P.Lots.Find(l => l != null && l.Use == Use.Mega);
            int low = 0, tall = 0;
            for (int cz = lot.Z0 / 8; cz < lot.Z1 / 8; cz++) for (int cx = lot.X0 / 8; cx < lot.X1 / 8; cx++) { int i = cz * P.NX + cx; if (P.Roof[i] == 8) low++; else if (P.Roof[i] == MetroShowcase.MegaTop) tall++; }
            Assert.Greater(low, 0, "a courtyard"); Assert.Greater(tall, 0);
            bool bridge = false; foreach (var b in BoxesOf(10)) bridge |= b.Y0 >= 100 && b.Macro;
            Assert.IsTrue(bridge);
        }

        // ---- the security base: its ring, its spire

        [Test] public void BaseRing_CapsNeighbours_At48m()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Base);
            const int ring = 64;
            bool Near(int x0, int z0, int x1, int z1) => x0 < s.X1 + ring && x1 > s.X0 - ring && z0 < s.Z1 + ring && z1 > s.Z0 - ring;
            for (int k = 0; k < P.Boxes.Count; k++)
            {
                var b = P.Boxes[k]; bool own = false;
                foreach (var o in G.Owners) if (o.Row == 18 && k >= o.Box0 && k < o.Box1) own = true;
                if (own || b.Y1 <= 48 || !Near(b.X0, b.Z0, b.X1, b.Z1)) continue;
                Assert.Fail($"a box {b.Y1} m tall inside the base's 64 m ring: x {b.X0}..{b.X1}, z {b.Z0 - A}..{b.Z1 - A}");
            }
            for (int k = 0; k < P.Discs.Count; k++)
            {
                var d = P.Discs[k]; bool own = false;
                foreach (var o in G.Owners) if (o.Row == 18 && k >= o.Disc0 && k < o.Disc1) own = true;
                if (!own && d.Y1 > 48 && Near(d.CX - d.R1, d.CZ - d.R1, d.CX + d.R1, d.CZ + d.R1)) Assert.Fail($"a disc {d.Y1} m tall in the ring at x {d.CX}");
            }
            foreach (var l in P.Lots) if (l != null && l.Roof > 48 && Near(l.X0, l.Z0, l.X1, l.Z1)) Assert.Fail($"lot {l.Id} ({l.Use}) is {l.Roof} m tall inside the ring");
        }

        [Test] public void BaseSpire_StandsAtLeast64mOver_AnythingWithin192m_AndSouthOfZ168()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Base);
            Assert.AreEqual(192, s.SpireTop);
            Disc spire = default; bool found = false;
            foreach (var d in DiscsOf(18)) if (d.Y1 == 192 && d.R1 == 3) { spire = d; found = true; }
            Assert.IsTrue(found, "the spire is a 192 m mast");
            Assert.LessOrEqual(spire.CZ - A, -168, "the spire stands at z -168 or further south");
            float Near(float x0, float z0, float x1, float z1) { float dx = Mathf.Max(x0 - spire.CX, 0, spire.CX - x1), dz = Mathf.Max(z0 - spire.CZ, 0, spire.CZ - z1); return Mathf.Sqrt(dx * dx + dz * dz); }
            for (int k = 0; k < P.Boxes.Count; k++)
            {
                var b = P.Boxes[k];
                bool spireItself = b.X0 >= spire.CX - 8 && b.X1 <= spire.CX + 8 && b.Z0 >= spire.CZ - 8 && b.Z1 <= spire.CZ + 8 && b.Y0 > 40;   // its own searchlights
                if (b.Y1 > 128 && !spireItself && Near(b.X0, b.Z0, b.X1, b.Z1) <= 192) Assert.Fail($"a box {b.Y1} m tall within 192 m of the spire: x {b.X0}..{b.X1}, z {b.Z0 - A}..{b.Z1 - A}");
            }
            foreach (var d in P.Discs) if (d.Y1 > 128 && !(d.CX == spire.CX && d.CZ == spire.CZ) && Near(d.CX - d.R1, d.CZ - d.R1, d.CX + d.R1, d.CZ + d.R1) <= 192) Assert.Fail($"a disc {d.Y1} m tall within 192 m of the spire");
            foreach (var l in P.Lots) if (l != null && l.Roof > 128 && Near(l.X0, l.Z0, l.X1, l.Z1) <= 192) Assert.Fail($"lot {l.Id} is {l.Roof} m tall within 192 m of the spire");
        }

        [Test] public void Base_HasAHeavyBay_Cradles_AndAGateFacingTheStreet()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Base);
            Assert.AreEqual(40, s.HeavyDoor); Assert.GreaterOrEqual(s.Cradles, 6); Assert.GreaterOrEqual(s.Bays, 3);
            Assert.Greater(s.GateZ - A, -228 + 100, "the gate is on the street side of the site (+z)");
        }

        // ---- the Crown

        [Test] public void Crown_Is560To640m_OnA48mPlinth_96mOverEverythingWithin512m()
        {
            float top = 0, cx = 1704, cz = A + 60;
            foreach (var b in BoxesOf(21)) top = Mathf.Max(top, b.Y1);
            foreach (var d in DiscsOf(21)) top = Mathf.Max(top, d.Y1);
            Assert.GreaterOrEqual(top, 560); Assert.LessOrEqual(top, 640);
            Assert.AreEqual(640, P.YMax, "chunks hold the Crown");
            bool plinth = false; foreach (var b in BoxesOf(21)) plinth |= b.X0 == 1680 && b.X1 == 1728 && b.Z1 - b.Z0 == 48 && b.Y0 == 0;
            Assert.IsTrue(plinth, "a 48 x 48 m concrete plinth");
            float Near(float x0, float z0, float x1, float z1) { float dx = Mathf.Max(x0 - cx, 0, cx - x1), dz = Mathf.Max(z0 - cz, 0, cz - z1); return Mathf.Max(dx, dz); }
            for (int k = 0; k < P.Boxes.Count; k++)
            {
                var b = P.Boxes[k]; bool own = false;
                foreach (var o in G.Owners) if (o.Row == 21 && k >= o.Box0 && k < o.Box1) own = true;
                if (!own && Near(b.X0, b.Z0, b.X1, b.Z1) <= 512) Assert.LessOrEqual(b.Y1 + 96, top, $"a box {b.Y1} m tall within 512 m of the Crown");
            }
            foreach (var l in P.Lots) if (l != null && Near(l.X0, l.Z0, l.X1, l.Z1) <= 512) Assert.LessOrEqual(l.Roof + 96, top, $"lot {l.Id} within 512 m of the Crown");
        }

        [Test] public void Crown_HasOchreBeacons_AndCyanSignalRings()
        {
            int ochre = 0, ring = 0;
            foreach (var b in BoxesOf(21)) if (b.Colour == Ink.Ochre) ochre++;
            foreach (var d in DiscsOf(21)) if (d.Colour == Ink.NeonCyan) ring++;
            Assert.Greater(ochre, 4); Assert.Greater(ring, 1);
        }

        // ---- plinths

        [Test] public void Plinths_Are8x8x2_24mApart()
        {
            foreach (var (x, z, _) in G.Plinths)
            {
                bool found = false;
                foreach (var b in P.Boxes) if (b.Y0 == 0 && b.Y1 == 2 && b.X1 - b.X0 == 8 && b.Z1 - b.Z0 == 8 && b.X0 + 4 == x && b.Z0 + 4 == z && b.Colour == Ink.Stone) { found = true; break; }
                Assert.IsTrue(found, $"a plinth at {x}, {z - A}");
            }
            Assert.Greater(G.Plinths.Count, 40);
            var sorted = new List<(int x, int z, int r)>(G.Plinths);
            sorted.Sort((a, b) => a.z != b.z ? a.z.CompareTo(b.z) : a.x.CompareTo(b.x));
            for (int i = 1; i < sorted.Count; i++) if (sorted[i].z == sorted[i - 1].z && sorted[i].x - sorted[i - 1].x < 1000) Assert.GreaterOrEqual(sorted[i].x - sorted[i - 1].x, 24, "24 m apart at the least");
        }

        // ---- the plan is deterministic, and the lab's plan fields are the generator's

        [Test] public void Build_IsDeterministic_AndHasNoSeed()
        {
            var a = MetroShowcase.Build(); var b = MetroShowcase.Build();
            Assert.AreEqual(a.PlanHash(), b.PlanHash()); Assert.AreEqual(a.Gallery.Hash(a), b.Gallery.Hash(b));
            Assert.AreEqual(2816, a.SizeX); Assert.AreEqual(1024, a.SizeZ);
            Assert.AreEqual(a.PlanHash(), P.PlanHash());
        }

        [Test] public void BlankPlan_SkipsClamped_ForThe1024mPlot()
        {
            Assert.AreEqual(1024, P.SizeZ);
            var clamped = MetroSettings.Default(); clamped.Width = 1024; clamped.Length = 2816;
            Assert.AreEqual(1280, clamped.Clamped().Width, "the knob floor would have made the plot 1280 m wide");
        }

        [Test] public void ShowcaseChunks_MeshWithoutError_AtTheStreetsEnds()
        {
            foreach (var (cx, cz) in new[] { (7, 7), (13, 7), (23, 7), (29, 7), (26, 7) })
            {
                var g = MetroChunks.Chunk(P, cx, cz, 2);
                Assert.AreEqual(P.YMax / 2 + 1, g.H);
            }
            var crown = MetroChunks.Chunk(P, 26, 8, 2);
            bool high = false; for (int y = 500 / 2; y < crown.H && !high; y++) for (int z = 0; z < crown.D && !high; z++) for (int x = 0; x < crown.W; x++) if (crown.Get(x, y, z) != 0) { high = true; break; }
            Assert.IsTrue(high, "the Crown's lattice reaches the chunk above 500 m");
        }

        [Test] public void CityPlan_StillHasTheCityHeight_AndNoGallery()
        {
            var c = MetroPlan.Generate(4);
            Assert.AreEqual(MetroPlan.HeightCap, c.YMax); Assert.IsNull(c.Gallery);
        }
        // ---- 2 m voxels: a thing thinner than a voxel, or on the wrong metre, draws nothing

        // At vm 2 a voxel's centre is on an odd metre on every axis. True when [a, b) holds one.
        static bool HoldsCentre(int a, int b) { for (int n = a; n < b; n++) if ((n & 1) != 0) return true; return false; }

        [Test] public void EveryBox_AndDisc_CoversAtLeastOneVoxelCentre_AtVm2()
        {
            var bad = new List<string>();
            for (int k = 0; k < P.Boxes.Count; k++)
            {
                var b = P.Boxes[k];
                if (b.Nav) continue;   // a deck's 1 m top plate: the body under it already draws the walking surface (the city's own stairs and decks)
                bool ok = HoldsCentre(b.X0, b.X1) && HoldsCentre(b.Z0, b.Z1) && (b.Y1 <= 0 || HoldsCentre(b.Y0, b.Y1));
                if (!ok) bad.Add($"box {k}: x {b.X0}..{b.X1}, y {b.Y0}..{b.Y1}, z {b.Z0 - A}..{b.Z1 - A}, colour {b.Colour}");
            }
            Assert.IsEmpty(bad, "boxes that draw nothing at 2 m voxels: " + string.Join(" | ", bad.GetRange(0, System.Math.Min(12, bad.Count))));
            for (int k = 0; k < P.Discs.Count; k++)
            {
                var d = P.Discs[k]; bool ok = d.Y1 <= 0 || HoldsCentre(d.Y0, d.Y1), ring = false;
                for (int x = d.CX - d.R1; x <= d.CX + d.R1 && ok && !ring; x++)
                    for (int z = d.CZ - d.R1; z <= d.CZ + d.R1; z++)
                    {
                        if (((x | z) & 1) == 0 || (x & 1) == 0 || (z & 1) == 0) continue;
                        long r2 = (long)(x - d.CX) * (x - d.CX) + (long)(z - d.CZ) * (z - d.CZ);
                        if (r2 >= (long)d.R0 * d.R0 && r2 < (long)d.R1 * d.R1) { ring = true; break; }
                    }
                Assert.IsTrue(ok && ring, $"disc {k} draws nothing at 2 m voxels: at x {d.CX}, z {d.CZ - A}, r {d.R0}..{d.R1}, y {d.Y0}..{d.Y1}, colour {d.Colour}");
            }
        }

        static int Count(VoxelGrid g, byte colour, int fromLayer = 0)
        {
            int n = 0;
            for (int y = fromLayer; y < g.H; y++) for (int z = 0; z < g.D; z++) for (int x = 0; x < g.W; x++) if (g.Get(x, y, z) == colour) n++;
            return n;
        }

        [Test] public void HospitalRing_IsInTheChunks_AboveTheRoof()
        {
            var lot = P.Lots.Find(l => l != null && l.Use == Use.Hospital);
            int cx = (lot.X0 + lot.X1) / 2 / 64 * 64, cz = (lot.Z0 + lot.Z1) / 2 / 64 * 64;
            var g = MetroChunks.Window(P, cx, cz, cx + 64, cz + 64, 2, P.YMax);
            Assert.Greater(Count(g, Ink.NeonCyan, 118 / 2), 0, "the helipad's cyan ring stands on the wards, above 118 m");
        }

        [Test] public void StacksKiosk_AndBaseTurret_AreInTheChunks()
        {
            int kx = 912 + 48, kz = A - 36;   // the Stacks stretch's third plinth is the kiosk
            var g = MetroChunks.Window(P, kx - 8, kz, kx + 24, kz + 16, 2, 16);
            Assert.Greater(Count(g, MetroInk.CorpAccent), 0, "the kiosk's magenta top");
            int bx = 1560 + 24 * 4, bz = A - 36;   // the Base stretch's fifth plinth is the wall turret
            var h = MetroChunks.Window(P, bx - 8, bz, bx + 24, bz + 16, 2, 16);
            Assert.Greater(Count(h, MetroInk.GovRed), 0, "the turret's red eye");
        }

        // ---- the garage, the power plant, the walk's stair, the alleys

        [Test] public void ElPillars_StayOutOfTheChopShop_AndSpansStayUnder72m()
        {
            var xs = new List<int>();
            foreach (var b in P.Boxes)
            {
                if (b.Colour != Ink.Pillar || b.Y0 != 0 || b.X1 - b.X0 != 4 || b.Z1 - b.Z0 != 4 || b.Z0 - A != -56) continue;
                xs.Add((b.X0 + b.X1) / 2);
            }
            xs.Sort();
            Assert.Greater(xs.Count, 4);
            foreach (int x in xs) Assert.IsFalse(x + 2 > 576 && x - 2 < 640, $"an El pillar at x {x} stands in the Chop Shop");
            foreach (var b in P.Boxes) if (b.Colour == Ink.Pillar && b.X1 > 576 && b.X0 < 640 && b.Z1 - A > -100 && b.Z0 - A < -36 && b.Z1 - b.Z0 == 4) Assert.Fail("a pillar box inside the garage");
            for (int i = 1; i < xs.Count; i++) Assert.LessOrEqual(xs[i] - xs[i - 1], 72, $"El span from {xs[i - 1]} to {xs[i]}");
        }

        [Test] public void NoElPillar_StandsInALot_OrThroughAnotherRowsSolid()
        {
            int n = 0;
            for (int k = 0; k < P.Boxes.Count; k++)
            {
                var b = P.Boxes[k];
                if (b.Colour != Ink.Pillar || b.Y0 != 0 || b.X1 - b.X0 != 4 || b.Z1 - b.Z0 != 4) continue;
                n++;
                for (int z = b.Z0 / 8; z <= (b.Z1 - 1) / 8; z++)
                    for (int x = b.X0 / 8; x <= (b.X1 - 1) / 8; x++)
                        Assert.AreEqual(0, P.LotId[z * P.NX + x], $"a pillar at x {b.X0}, z {b.Z0 - A} stands in lot {P.LotId[z * P.NX + x]}");
                for (int j = 0; j < P.Boxes.Count; j++)
                {
                    var o = P.Boxes[j];
                    if (j == k || o.Y1 <= 0 || !o.Macro || o.Colour == Ink.Pillar || o.Nav || o.Y0 >= b.Y1) continue;   // solids only: a tarp tied to a pillar is cloth
                    Assert.IsFalse(o.X0 < b.X1 && o.X1 > b.X0 && o.Z0 < b.Z1 && o.Z1 > b.Z0, $"a pillar at x {b.X0}, z {b.Z0 - A} pierces a box (colour {o.Colour}, y {o.Y0}..{o.Y1}) at x {o.X0}..{o.X1}, z {o.Z0 - A}..{o.Z1 - A}");
                }
            }
            Assert.Greater(n, 8, "the El's and the Cross line's pillars");
        }

        [Test] public void PowerPlant_StopLooksAtTheTowerGroup()
        {
            var st = G.Stops.Find(x => x.Row == 17);
            Assert.AreEqual(1252, st.FaceX, 4, "the middle of the two tower columns, not the site's middle");
        }

        [Test] public void PowerPlant_FacesTheStreet_TowersNear_InTheWestHalf()
        {
            var s = P.Sites.Find(x => x.Kind == SiteKind.Power);
            int mid = (s.Z0 + s.Z1) / 2, towers = 0;
            foreach (var d in DiscsOf(17)) if (d.Colour == Ink.Stone && d.Macro && d.Y0 == 0) { towers++; Assert.Greater(d.CZ, mid, "the cooling towers stand on the street half"); Assert.LessOrEqual(d.CX + d.R1, (s.X0 + s.X1) / 2); }
            Assert.GreaterOrEqual(towers, 3);
        }

        [Test] public void TheJunctionStair_CanBeWalked_FromTheStreetToTheHallDeck()
        {
            var seen = MetroWalk.Macro(P, G.Stops[0].StandX, G.Stops[0].StandZ, 0);
            int foot = P.NodeAt(852, A - 160, 0); Assert.GreaterOrEqual(foot, 0, "open ground just south of the stair's foot"); Assert.IsTrue(seen[foot], "the street reaches the stair's foot");
            int deck = P.NodeAt(852, A - 70, MetroRail.Top); Assert.GreaterOrEqual(deck, 0, "a standing layer on the hall's deck at the stair's top");
            Assert.IsTrue(seen[deck], "the street, up the stair, reaches the Junction hall's platform");
        }

        [Test] public void Alleys_KeepAtLeast12mOfHeadroom()
        {
            foreach (int i in P.Alleys)
            {
                int x0 = (i % P.NX) * 8, z0 = (i / P.NX) * 8;
                foreach (var b in P.Boxes) if (b.Y1 > 0 && b.X0 < x0 + 8 && b.X1 > x0 && b.Z0 < z0 + 8 && b.Z1 > z0) Assert.GreaterOrEqual(b.Y0, 12, $"a box in the alley at x {x0}, z {z0 - A}, y {b.Y0}..{b.Y1}");
                Assert.AreEqual(0, P.LotId[i], "an alley cell belongs to no lot");
            }
        }

        [Test] public void TunnelPortals_AreSolidUnderTheDeck_At_BothEnds()
        {
            int fill = 0;
            foreach (var b in BoxesOf(26)) if (b.X0 == 830 && b.X1 == 846 && b.Y0 == 0 && b.Y1 == MetroRail.Top - 4 && b.Z1 - b.Z0 == 64) fill++;
            Assert.AreEqual(2, fill, "the wall is solid under the deck for its whole 64 m, so the El enters a tunnel");
        }

        [Test] public void Row26_HasAGroundAndADeckSlot_AtEachEnd()
        {
            var r = ShowcaseManifest.Find(26);
            foreach (bool south in new[] { true, false })
            {
                bool deck = false, ground = false;
                foreach (var s in r.Slots) if (south ? s.Z1 <= -444 : s.Z0 >= 452) { deck |= s.Layer == SlotLayer.Deck; ground |= s.Layer == SlotLayer.Ground; }
                Assert.IsTrue(deck && ground, south ? "south end" : "north end");
            }
        }

        [Test] public void NoElPillar_StandsInATunnel()
        {
            foreach (var b in P.Boxes)
                if (b.Colour == Ink.Pillar && b.X0 >= 830 && b.X1 <= 846 && (b.Z1 <= MetroShowcase.PortalDepth || b.Z0 >= P.SizeZ - MetroShowcase.PortalDepth)) Assert.Fail($"a pillar inside a tunnel's mass at z {b.Z0}");
        }

        // ---- H3: the backdrop

        [Test] public void Backdrop_StandsBehindTheRows_To64mShortOfEachPlotEdge_AndTheLineHasACityBesideIt()
        {
            Assert.Greater(G.Backdrop.Count, 60, "a city behind the rows");
            int zLo = int.MaxValue, zHi = 0;
            foreach (int id in G.Backdrop) { var l = P.Lots[id]; zLo = System.Math.Min(zLo, l.Z0); zHi = System.Math.Max(zHi, l.Z1); }
            Assert.GreaterOrEqual(zLo, 64, "not nearer than 64 m to the south edge"); Assert.LessOrEqual(zHi, P.SizeZ - 64, "nor to the north edge");
            Assert.Less(zLo, 64 + 100, "it reaches the south portal"); Assert.Greater(zHi, P.SizeZ - 64 - 100, "and the north portal");
            // every 64 m stretch of the Cross line away from the street has lots within 100 m of it (the El never runs over bare paper)
            for (int z = 64; z + 64 <= P.SizeZ - 64; z += 64)
            {
                if (z < A - 100 && z + 64 > A - 100 || z >= A - 100 && z < A + 100 + 36) continue;   // the street's own stretch: rows stand there, or the street itself
                bool any = false;
                for (int zz = z; zz < z + 64 && !any; zz += 8) for (int x = 738; x < 938 && !any; x += 8) if (P.LotId[P.CellIndex(x, zz)] != 0) any = true;
                Assert.IsTrue(any, $"bare ground beside the Cross line at z {z}..{z + 64}");
            }
        }

        [Test] public void Backdrop_IsNotARow_StaysClearOfRowsAndTheLinesCorridor_AndKeepsItsHeights()
        {
            foreach (int id in G.Backdrop)
            {
                var l = P.Lots[id];
                Assert.IsTrue(l.X1 <= 816 || l.X0 >= 864, $"backdrop lot {id} stands in the Cross line's corridor");
                Assert.LessOrEqual(l.Roof, 128, "the base spire and the Crown stand over it");
                foreach (var r in ShowcaseManifest.Rows)
                    foreach (var s in r.Slots)
                        if (s.Layer == SlotLayer.Ground)
                            Assert.IsFalse(l.X0 < s.X1 + 16 && s.X0 < l.X1 + 16 && l.Z0 - A < s.Z1 + 16 && s.Z0 < l.Z1 - A + 16, $"backdrop lot {id} is within 16 m of row {r.Row}");
            }
        }

        [Test] public void TunnelPortals_AreEndFacesOfBlocks_WithBackdropOnBothSides()
        {
            foreach (bool south in new[] { true, false })
            {
                int faceZ = south ? MetroShowcase.PortalDepth : P.SizeZ - MetroShowcase.PortalDepth; bool west = false, east = false;
                foreach (int id in G.Backdrop)
                {
                    var l = P.Lots[id];
                    bool near = south ? l.Z0 >= faceZ && l.Z0 < faceZ + 160 : l.Z1 <= faceZ && l.Z1 > faceZ - 160;
                    if (!near) continue;
                    if (l.X1 <= 816 && l.X0 > (south ? 640 : 400)) west = true;   // north: x 640 to 792 stays open (section 8), so its west neighbour stands farther back
                     if (l.X0 >= 864 && l.X1 < 1040) east = true;
                }
                Assert.IsTrue(west && east, $"the {(south ? "south" : "north")} portal is the face of a block with the city either side of it");
            }
        }

        // ---- M1: the Uplink Crown

        [Test] public void Crown_BaseIsAtLeast40mAcross()
        {
            int lo = int.MaxValue, hi = int.MinValue;
            foreach (var b in BoxesOf(21)) if (b.Macro && b.Colour == Ink.Slate && b.Y0 >= 8 && b.Y0 < 72) { lo = System.Math.Min(lo, b.X0); hi = System.Math.Max(hi, b.X1); }
            Assert.GreaterOrEqual(hi - lo, 40, "a tower, not a pole");
        }

        [Test] public void Crown_TopDish_IsATiltedBowl_AtLeast8mDeep()
        {
            var cubes = new List<Box>();
            foreach (var b in BoxesOf(21)) if (b.Y0 >= 540 && b.X1 - b.X0 == 2 && b.Y1 - b.Y0 == 2 && b.Z1 - b.Z0 == 2) cubes.Add(b);
            Assert.Greater(cubes.Count, 200, "the giant dish is a bowl of 2 m cubes");
            int y0 = int.MaxValue, y1 = int.MinValue; foreach (var b in cubes) { y0 = System.Math.Min(y0, b.Y0); y1 = System.Math.Max(y1, b.Y1); }
            Assert.GreaterOrEqual(y1 - y0, 24, "tilted: a flat 2 m disc is 2 m tall");
            // along the dish's normal (up and south, 40 degrees from vertical) the bowl is at least 8 m deep
            var n = new Vector3(0, Mathf.Cos(40 * Mathf.Deg2Rad), -Mathf.Sin(40 * Mathf.Deg2Rad));
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var b in cubes) { float d = Vector3.Dot(new Vector3(b.X0 + 1, b.Y0 + 1, b.Z0 + 1), n); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); }
            Assert.GreaterOrEqual(hi - lo, 8f, "a stepped bowl at least 8 m deep");
            // the rim (Slate) is higher and further south than the middle (Cream): it faces the street
            Vector3 rim = default, mid = default; int nr = 0, nm = 0;
            foreach (var b in cubes) { var c = new Vector3(b.X0 + 1, b.Y0 + 1, b.Z0 + 1); if (b.Colour == Ink.Slate) { rim += c; nr++; } else { mid += c; nm++; } }
            Assert.Greater(nr, 20); Assert.Greater(nm, 50);
            rim /= nr; mid /= nm;
            Assert.Greater(Vector3.Dot(rim - mid, n), 3f, "the rim stands out from the middle along the dish's normal: a bowl facing up and toward the street");
        }

        [Test] public void Crown_HasSixToTenMidSizeDishes_OnTheLatticeFaces()
        {
            var cream = new List<Box>();
            foreach (var b in BoxesOf(21)) if (b.Colour == Ink.Cream && b.Y1 <= 520) cream.Add(b);
            var parent = new int[cream.Count]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < cream.Count; i++)
                for (int j = i + 1; j < cream.Count; j++)
                {
                    var a = cream[i]; var b = cream[j];
                    if (a.X0 <= b.X1 && b.X0 <= a.X1 && a.Y0 <= b.Y1 && b.Y0 <= a.Y1 && a.Z0 <= b.Z1 && b.Z0 <= a.Z1) parent[Find(i)] = Find(j);
                }
            var groups = new Dictionary<int, List<int>>();
            for (int i = 0; i < cream.Count; i++) { int r = Find(i); if (!groups.ContainsKey(r)) groups[r] = new List<int>(); groups[r].Add(i); }
            Assert.GreaterOrEqual(groups.Count, 6); Assert.LessOrEqual(groups.Count, 10);
            foreach (var g in groups.Values)
            {
                int x0 = int.MaxValue, x1 = int.MinValue, z0 = int.MaxValue, z1 = int.MinValue, y0 = int.MaxValue, y1 = int.MinValue;
                foreach (int i in g) { var b = cream[i]; x0 = System.Math.Min(x0, b.X0); x1 = System.Math.Max(x1, b.X1); z0 = System.Math.Min(z0, b.Z0); z1 = System.Math.Max(z1, b.Z1); y0 = System.Math.Min(y0, b.Y0); y1 = System.Math.Max(y1, b.Y1); }
                int w = System.Math.Max(x1 - x0, System.Math.Max(z1 - z0, y1 - y0));
                Assert.GreaterOrEqual(w, 4); Assert.LessOrEqual(w, 12, "a dish of 6 to 12 m (its Cream middle a little less)");
            }
        }

        [Test] public void Crown_RingsAndBeacons_AreThickEnoughToRead_AtSixHundredMetres()
        {
            int rings = 0, beacons = 0;
            foreach (var d in DiscsOf(21)) if (d.Colour == Ink.NeonCyan) { rings++; Assert.GreaterOrEqual(d.Y1 - d.Y0, 4, "a ring 4 m thick"); Assert.GreaterOrEqual(d.R1 - d.R0, 4); Assert.GreaterOrEqual(d.R0, 24, "well out from the lattice"); }
            foreach (var b in BoxesOf(21)) if (b.Colour == Ink.Ochre) { beacons++; Assert.GreaterOrEqual(System.Math.Min(b.X1 - b.X0, b.Y1 - b.Y0), 4, "a beacon 4 m across"); }
            Assert.AreEqual(3, rings); Assert.GreaterOrEqual(beacons, 16);
        }

        [Test] public void Crown_GuyCables_ReachAnchors96To128mFromTheAxis_FromAbout360m()
        {
            int anchors = 0; float far = 0, topY = 0; int posts = 0;
            foreach (var b in BoxesOf(21))
            {
                if (b.Macro && b.Colour == Ink.Stone && b.Y1 == 4 && b.X1 - b.X0 == 8)
                {
                    float d = Mathf.Sqrt(Mathf.Pow((b.X0 + b.X1) / 2f - 1704, 2) + Mathf.Pow((b.Z0 + b.Z1) / 2f - (A + 60), 2));
                    Assert.GreaterOrEqual(d, 96); Assert.LessOrEqual(d, 128); anchors++;
                }
                if (!b.Macro && b.Colour == Ink.Slate && b.X1 - b.X0 == 2 && b.Z1 - b.Z0 == 4)
                { posts++; far = Mathf.Max(far, b.Z0 - (A + 60)); topY = Mathf.Max(topY, b.Y1); }
            }
            Assert.AreEqual(5, anchors); Assert.GreaterOrEqual(posts, 100, "a post every 4 m so each cable reads as a line");
            Assert.GreaterOrEqual(far, 96); Assert.GreaterOrEqual(topY, 340);
        }

        // ---- M2: the surveillance spire

        [Test] public void Spire_IsAn8x8Shaft_WithABroadHeadOf12RedLights_AndTwoBanners()
        {
            Box shaft = default; bool found = false;
            foreach (var b in BoxesOf(14)) if (b.Macro && b.X1 - b.X0 == 8 && b.Z1 - b.Z0 == 8 && b.Y1 >= 120) { shaft = b; found = true; }
            Assert.IsTrue(found, "an 8 x 8 m shaft (row 14 says 8 x 8)");
            int lights = 0, banners = 0, platformW = 0;
            foreach (var b in BoxesOf(14))
            {
                if (b.Colour == MetroInk.GovRed && b.X1 - b.X0 == 4 && b.Y1 - b.Y0 == 4 && b.Z1 - b.Z0 == 4) { lights++; Assert.GreaterOrEqual(b.Y0, shaft.Y1, "on the head"); }
                if (b.Colour == MetroInk.GovRed && b.Y1 - b.Y0 == 24 && b.Z1 - b.Z0 == 16)
                { banners++; Assert.IsTrue(b.Y0 <= shaft.Y1 / 3 && shaft.Y1 / 3 <= b.Y1 || b.Y0 <= shaft.Y1 * 2 / 3 && shaft.Y1 * 2 / 3 <= b.Y1, "a banner at a third or two thirds of the height"); }
                if (b.Y0 == shaft.Y1 && b.Colour == Ink.Slate) platformW = System.Math.Max(platformW, b.X1 - b.X0);
            }
            Assert.GreaterOrEqual(lights, 12); Assert.AreEqual(2, banners);
            Assert.GreaterOrEqual(platformW, 16); Assert.LessOrEqual(platformW, 24, "a head 16 to 24 m across");
        }

        // ---- M3: the Junction's glass hall

        [Test] public void JunctionHall_IsGlazed_Lit_Signed_AndOpenForTheLines()
        {
            int deck = MetroRail.Top; float west = 0, east = 0, north = 0, south = 0; int band = 0, signs = 0;
            foreach (var b in BoxesOf(8))
            {
                if (b.Colour == Ink.Glass && b.Y0 == deck && b.Y1 == deck + 6)
                {
                    if (b.X0 == 808 && b.X1 == 810) west += b.Z1 - b.Z0;
                    if (b.X0 == 854 && b.X1 == 856) east += b.Z1 - b.Z0;
                    if (b.Z1 - A == -70 && b.X1 - b.X0 > 2) south += b.X1 - b.X0;
                    if (b.Z1 - A == 24 && b.X1 - b.X0 > 2) north += b.X1 - b.X0;
                }
                if (b.Colour == Ink.WinCyan) band++;
                if (b.Colour == Ink.NeonCyan && b.Y0 == deck + 12 && (b.X0 == 806 || b.X0 == 856)) signs++;
            }
            Assert.AreEqual(96, east, "a closed east face"); Assert.AreEqual(96 - 20, west, "the west face, open 20 m for Line 1's deck");
            Assert.AreEqual(44 - 20, south, "the Cross line's opening, 20 m, in the south wall"); Assert.AreEqual(44 - 20, north);
            Assert.GreaterOrEqual(band, 6, "a lit cyan band round the hall"); Assert.AreEqual(2, signs, "a cyan transit sign on each face the street sees");
            foreach (var b in BoxesOf(8))   // Line 1's deck (z -60..-48) enters the hall through the west wall unobstructed
                if ((b.Colour == Ink.Glass || b.Colour == Ink.WinCyan) && b.X0 == 808 && b.X1 == 810) Assert.IsFalse(b.Z0 - A < -48 && b.Z1 - A > -60, "glass across Line 1's entry");
        }

        [Test] public void JunctionStop_HasNoPillarInFrontOfItsEyeShot()
        {
            var st = G.Stops.Find(s => s.Row == 8);
            var e = ShowcaseLevel.EyeAt(P, st); var look = ShowcaseLevel.EyeLook(st);
            float dist = Mathf.Sqrt((look.x - e.x) * (look.x - e.x) + (look.z - e.z) * (look.z - e.z));
            Assert.IsFalse(ShowcaseInfo.PillarInView(P, e.x, e.z, look.x, look.z, 14f, dist - 4f), "a pillar stands in the foreground of the Junction's eye shot");
            Assert.Less(e.x, 808, "down the street from the west, at the hall's glass face"); Assert.LessOrEqual(Mathf.Abs(e.z - A), ShowcaseManifest.LaneHalf);
            Assert.AreEqual(0, st.Out, "along the street");
        }

        // ---- M6: the market

        [Test] public void Market_HasAwningsAndStalls_NoWindowGrid_WhileTheTenementKeepsItsWindows()
        {
            int cloth = 0, canopies = 0, stumps = 0;
            foreach (var b in BoxesOf(6))
            {
                if ((b.Colour == Ink.AwnRed || b.Colour == Ink.AwnTeal) && b.Y0 == 4 && b.Y1 == 6) cloth++;
                if ((b.Colour == Ink.AwnRed || b.Colour == Ink.AwnTeal) && b.X1 - b.X0 == 12 && b.Z1 - b.Z0 == 8 && b.Y1 - b.Y0 == 2) canopies++;
                if (b.Colour == Ink.Rust && b.X1 - b.X0 == 8 && b.Y1 - b.Y0 == 2 && b.Z1 - b.Z0 == 4) stumps++;
            }
            Assert.GreaterOrEqual(cloth, 6, "awning cloth every 16 m at 4 to 6 m"); Assert.GreaterOrEqual(canopies, 4, "stall canopies"); Assert.GreaterOrEqual(stumps, 4, "stalls on 2 m stumps");
            int Windows(int x0, int rz0, int x1, int rz1)
            {
                var g = MetroChunks.Window(P, x0, A + rz0, x1, A + rz1, 2, 40); int n = 0;
                for (int y = 16 / 2 + 1; y < 32 / 2 + 1; y++) for (int z = 0; z < g.D; z++) for (int x = 0; x < g.W; x++) { byte c = g.Get(x, y, z); if (c == Ink.WinWarm || c == Ink.Glass) n++; }
                return n;
            }
            Assert.AreEqual(0, Windows(656, -100, 720, -36), "no window grid on the market's walls");
            Assert.Greater(Windows(400, 36, 560, 100), 50, "the tenement's windows are still there");
        }

        // ---- review R1 to R6 (fix pass 2)

        static IEnumerable<ShowcaseInfo.Stop> TallStops() { foreach (var s in G.Stops) if (ShowcaseShots.Tall(s)) yield return s; }

        [Test] public void TallRows_EyeShots_HaveAClearLineOfSight_AtFootMiddleAndTop()
        {
            int n = 0;
            foreach (var s in TallStops())
            {
                n++;
                var e = ShowcaseLevel.EyeAt(P, s);
                foreach (float y in new[] { 8f, s.Height * .5f, s.Height - 4f })
                    Assert.IsFalse(ShowcaseInfo.Occluded(P, e.x, e.y, e.z, s.FaceX, y, s.FaceZ), $"row {s.Row} {s.Name}: the eye shot at {e} cannot see its row at {y} m");
            }
            Assert.AreEqual(9, n, "nine tall rows: megablock, block, factory, power plant, base, hospital, HQ, Crown, spire");
        }

        [Test] public void NoEyeShot_StandsUnderADeck_OrInTheJunctionHall()
        {
            foreach (var s in G.Stops)
            {
                var e = ShowcaseLevel.EyeAt(P, s);
                Assert.IsFalse(ShowcaseInfo.Covered(P, e.x, e.y, e.z), $"row {s.Row} {s.Name}: the eye shot at {e} is under a deck");
                if (s.Row != 8) Assert.IsFalse(ShowcaseShots.InJunction(e.x, e.z), $"row {s.Row} {s.Name}: the eye shot at {e} is inside the Junction hall");
            }
        }

        [Test] public void EveryEyeShot_HasTheMechOutline_InsideItsFrame_FeetAndHead()
        {
            var go = new GameObject("frustum"); var cam = go.AddComponent<Camera>();
            try
            {
                cam.fieldOfView = 50; cam.aspect = 16f / 9f;   // the narrowest lens the levels use
                foreach (var s in G.Stops)
                {
                    if (s.Height > 360) continue;   // the Crown (600 m) is aimed 300 m up: the ground is 35 degrees below the axis, outside any 50 degree lens; its outline cannot be framed (BOARD, Not done)
                    var e = ShowcaseLevel.EyeAt(P, s); var look = ShowcaseLevel.EyeLook(s); var at = ShowcaseLevel.OutlineAt(P, s);
                    go.transform.position = e; go.transform.rotation = Quaternion.LookRotation(look - e);
                    foreach (var pt in new[] { at, at + Vector3.up * LevelMarker.Height })
                    {
                        var v = cam.WorldToViewportPoint(pt);
                        Assert.Greater(v.z, 0f, $"row {s.Row} {s.Name}: the outline is behind the eye");
                        Assert.IsTrue(v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1, $"row {s.Row} {s.Name}: the outline at {pt} is out of frame ({v.x:0.00}, {v.y:0.00})");
                    }
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void Backdrop_KeepsTheNorthOpenGround_AndTheEastLegCorridor()
        {
            Assert.Greater(G.Backdrop.Count, 0, "there is a backdrop");
            foreach (int id in G.Backdrop)
            {
                var l = P.Lots[id];
                Assert.IsFalse(MetroShowcase.InNorthKeep(l.X0, l.Z0 - A, l.X1, l.Z1 - A), $"backdrop lot {id} ({l.X0},{l.Z0 - A})..({l.X1},{l.Z1 - A}) stands in x {MetroShowcase.KeepX0}..{MetroShowcase.KeepX1} north");
            }
            Assert.IsTrue(MetroShowcase.InNorthKeep(700, 60, 740, 100), "the helper catches a block in the bend");
            Assert.IsFalse(MetroShowcase.InNorthKeep(700, -100, 740, -60), "the south side is not reserved");
        }

        [Test] public void SinTable_IsTheSineTimes1024_AndSymmetric()
        {
            for (int d = -360; d <= 720; d += 7)
            {
                Assert.AreEqual(Mathf.RoundToInt(1024f * Mathf.Sin(d * Mathf.Deg2Rad)), ShowcaseInfo.Sin1024(d), 1, $"sin {d}");
                Assert.AreEqual(Mathf.RoundToInt(1024f * Mathf.Cos(d * Mathf.Deg2Rad)), ShowcaseInfo.Cos1024(d), 1, $"cos {d}");
            }
        }

        [Test] public void LowRowEyeShots_HaveNoPillarInFrame_OrAnOffsetOfZero()
        {
            int moved = 0;
            foreach (var s in G.Stops)
            {
                if (s.Out == 0 || ShowcaseShots.Tall(s)) continue;
                var e = ShowcaseLevel.EyeAt(P, s); var look = ShowcaseLevel.EyeLook(s);
                float dist = Mathf.Sqrt((look.x - e.x) * (look.x - e.x) + (look.z - e.z) * (look.z - e.z));
                bool pillar = ShowcaseInfo.PillarInView(P, e.x, e.z, look.x, look.z, 20f, dist - 4f);
                if (s.EyeDX != 0) moved++;
                Assert.IsTrue(!pillar || s.EyeDX == 0, $"row {s.Row} {s.Name}: a pillar stands in the frame of the eye shot at offset {s.EyeDX}");
                Assert.AreEqual(s.FaceX + s.EyeDX, e.x, .01f, $"row {s.Row}: the eye stands off the row by its offset");
            }
            Debug.Log($"[R5] {moved} low rows' eye shots stand off the row's middle");
        }

        [Test] public void PickDX_MovesTheEyeOffAPillar_AndFindsAClearSpot()
        {
            var p = MetroShowcase.Build();
            var s = p.Gallery.Stops.Find(t => t.Row == 4);   // a low row north or south of the street
            s.EyeDX = 0;
            int ez = (int)(s.FaceZ - s.Out * 48);
            // a pillar straight between the eye at offset 0 and the row
            int px = s.FaceX, pz = ez + (int)(s.Out * 12);
            p.Boxes.Add(new Box(px - 2, 0, pz - 2, px + 2, 24, pz + 2, Ink.Pillar) { Macro = true });
            Assert.IsTrue(ShowcaseInfo.PillarInView(p, s.FaceX, ez, s.FaceX, s.FaceZ, 20f, 44f), "the pillar is in the frame at offset 0");
            int dx = ShowcaseShots.PickDX(p, s);
            Assert.AreNotEqual(0, dx, "the eye moves off the pillar");
            var look = ShowcaseShots.Look(s); int x = s.FaceX + dx;
            float dist = Mathf.Sqrt((look.x - x) * (look.x - x) + (look.z - ez) * (look.z - ez));
            Assert.IsFalse(ShowcaseInfo.PillarInView(p, x, ez, look.x, look.z, 20f, dist - 4f), "no pillar in the new frame");
            Assert.AreEqual(Mathf.Abs(dx), 24 * (Mathf.Abs(dx) / 24), "offsets step by 24 m");
        }

        // ---- GF-2, GF-7: shots

        [Test] public void TallRows_ShowTheWholeBuilding_FromDownTheStreet_AimedAtMidHeight()
        {
            int tall = 0;
            foreach (var st in G.Stops)
            {
                if (st.Out == 0) continue;
                var e = ShowcaseLevel.EyeAt(P, st); var look = ShowcaseLevel.EyeLook(st);
                if (st.Height <= 96) { Assert.AreEqual(st.FaceZ - st.Out * 48, e.z, .01f, $"row {st.Row}: a low row keeps its 48 m out"); continue; }
                tall++;
                Assert.LessOrEqual(Mathf.Abs(e.x - st.FaceX), Mathf.Min(1.2f * st.Height, 400f) + .01f, $"row {st.Row}: no farther back than 1.2 x its height (at most 400 m)");
                Assert.LessOrEqual(Mathf.Abs(e.z - A), 20f, $"row {st.Row}: in a lane");
                Assert.AreEqual(st.Height * .5f, look.y, .01f, $"row {st.Row}: aimed at mid-height");
                var axis = look - e;
                var top = new Vector3(st.FaceX, st.Height, look.z) - e; var foot = new Vector3(st.FaceX, 0, look.z) - e;
                Assert.LessOrEqual(Vector3.Angle(axis, top), 25f, $"row {st.Row} {st.Name}: the top is out of a 50 degree lens");
                if (st.Height <= 360) Assert.LessOrEqual(Vector3.Angle(axis, foot), 26f, $"row {st.Row} {st.Name}: the foot is out of the lens (the Crown is too tall for one shot: its hero shot shows its top)");
            }
            Assert.GreaterOrEqual(tall, 8, "megablock, block, factory, power plant, base, hospital, HQ, Crown, spire");
        }

        [Test] public void CrownHeroShot_StandsWithin320m_SoTheRingsAndBeaconsAreOutOfTheHaze()
        {
            var st = G.Stops.Find(s => s.Row == 21);
            var h = ShowcaseLevel.HeroAt(P, st);
            float d = Mathf.Sqrt(Mathf.Pow(h.x - 1704, 2) + Mathf.Pow(h.z - (A + 60), 2));
            Assert.LessOrEqual(d, 320f, "the haze is about 20 percent at 540 m; the camera comes in, the fog stays");
            Assert.GreaterOrEqual(h.y, 200f, "high enough to see the top");
        }

        // ---- GF-3, GF-4, GF-6: labels, the list, the outline

        [Test] public void Labels_ShowWithin200m_FadeWithDistance_HideBehindSolids_AndTheCurrentStopAlwaysShows()
        {
            var st = G.Stops.Find(s => s.Row == 4); var at = ShowcaseLevel.LabelAt(st);
            Assert.AreEqual(1f, ShowcaseLevel.LabelFade(P, new Vector3(st.FaceX, 16, st.FaceZ + 48), st, false), "close, in the open");
            float mid = ShowcaseLevel.LabelFade(P, new Vector3(st.FaceX + 150, 16, st.FaceZ + 8), st, false);
            Assert.Greater(mid, ShowcaseLevel.LabelFloor); Assert.Less(mid, 1f);
            Assert.Less(ShowcaseLevel.LabelFade(P, new Vector3(st.FaceX + 190, 16, st.FaceZ + 8), st, false), mid, "fainter with distance");
            Assert.AreEqual(0f, ShowcaseLevel.LabelFade(P, new Vector3(st.FaceX + 260, 16, st.FaceZ + 8), st, false), "none beyond 200 m");
            Assert.AreEqual(1f, ShowcaseLevel.LabelFade(P, at + new Vector3(0, 0, 600), st, true), "the current stop always shows");
            var mega = G.Stops.Find(s => s.Row == 10);   // a camera behind the megablock cannot see its front label through it
            Assert.AreEqual(0f, ShowcaseLevel.LabelFade(P, new Vector3(mega.FaceX, 30, mega.FaceZ + 190), mega, false), "behind a solid");
            Assert.Greater(ShowcaseLevel.LabelFade(P, new Vector3(mega.FaceX, 16, mega.FaceZ - 80), mega, false), 0f, "from the street it shows");
        }

        // GF-7, the cause under the fog: past the live radius (320 m) a chunk is drawn as its skyline, which left out every box that was not a solid or neon,
        // so the Crown's dishes, beacons and cables, and every high ring, vanished. On the Showcase a landmark's high detail is in the far skyline.
        [Test] public void FarSkyline_CarriesTheCrownsDishes_Beacons_Cables_AndRings()
        {
            var far = MetroMesh.Skyline(P, 1536, 512, 512, 512, false);   // the 512 m far tile that holds the Crown
            CollectionAssert.Contains(far.Colours, (int)Ink.Cream, "the dishes"); CollectionAssert.Contains(far.Colours, (int)Ink.Ochre, "the beacons");
            CollectionAssert.Contains(far.Colours, (int)Ink.NeonCyan, "the signal rings"); CollectionAssert.Contains(far.Colours, (int)Ink.Holo, "the HQ crown");
            int withDetail = far.Triangles;
            var city = MetroPlan.Generate(MetroSettings.Default(4));
            var cityTile = MetroMesh.Skyline(city, 0, 0, 512, 512, false);
            Assert.Greater(cityTile.Triangles, 0, "the city's own skyline is untouched by the Showcase rule (Gallery is null there)");
            Assert.Greater(withDetail, 3000, "hundreds of boxes of dishes and cables, not just the legs");
        }


        [Test] public void JumpList_IsWideEnough_ForTheStatusWord()
        {
            int longest = 0; foreach (var s in G.Stops) longest = System.Math.Max(longest, s.Label.Length);
            float w = ShowcaseLevel.ListWidth(G.Stops);
            Assert.GreaterOrEqual(w, longest * 7f + 40f, "the longest row fits with 'proposed' or 'canon name' whole");
            Assert.Greater(w, 340f, "wider than the old 340 px list");
        }

        [Test] public void MechOutline_IsA6_5mStandingMech()
        {
            var o = LevelMarker.BuildOutline();
            try
            {
                Assert.AreEqual(LevelMarker.Height, LevelMarker.OutlineHeight(o), .01f, "6.5 m, like the marker");
                var lr = o.GetComponent<LineRenderer>(); Assert.IsTrue(lr.loop); Assert.Greater(lr.positionCount, 30);
            }
            finally { Object.DestroyImmediate(o); }
        }

        // ---- colour roles (city-planning.md section 4, check 6): who may wear which light

        // Which zone's rules a box answers to: the plinth strip by its stretch, else the row that built it, else the networks (decks at 36 m and up).
        static RowClass ClassOf(int k)
        {
            var b = P.Boxes[k];
            int z0 = b.Z0 - A, z1 = b.Z1 - A;
            bool strip = b.Y1 <= 40 && ((z0 >= 28 && z1 <= 36) || (z0 >= -36 && z1 <= -28));   // plinth objects stand up to 26 m: a spire's head at 128 is not one
            if (strip) foreach (var st in ShowcaseManifest.Stretches) if (b.X0 >= st.X0 && b.X1 <= st.X1 && st.North == (z0 >= 0)) return st.Class;
            foreach (var o in G.Owners) if (k >= o.Box0 && k < o.Box1) return ShowcaseManifest.Find(o.Row).Class;
            if (b.Colour == MetroInk.Sodium) return RowClass.Street;   // the kerb lamps
            Assert.GreaterOrEqual(b.Y0, 36, $"an emissive box with no owner: x {b.X0}..{b.X1}, z {z0}..{z1}, y {b.Y0}..{b.Y1}, colour {b.Colour}");
            return RowClass.Transit;
        }

        static RowClass ClassOfDisc(int k)
        {
            var d = P.Discs[k]; int zc = d.CZ - A;
            if (System.Math.Abs(zc) >= 28 && System.Math.Abs(zc) <= 36) foreach (var st in ShowcaseManifest.Stretches) if (d.CX >= st.X0 && d.CX <= st.X1 && st.North == (zc > 0)) return st.Class;
            foreach (var o in G.Owners) if (k >= o.Disc0 && k < o.Disc1) return ShowcaseManifest.Find(o.Row).Class;
            Assert.Fail($"a disc with no owner at x {d.CX}, z {zc}, colour {d.Colour}"); return RowClass.Street;
        }

        // Every box, then every disc, whose colour is picked, with the class of the row or stretch it belongs to.
        static void Each(System.Func<byte, bool> pick, System.Action<RowClass, Box> check, System.Action<RowClass, Disc> checkDisc = null)
        {
            for (int k = 0; k < P.Boxes.Count; k++) { var b = P.Boxes[k]; if (pick(b.Colour)) check(ClassOf(k), b); }
            for (int k = 0; k < P.Discs.Count; k++) { var d = P.Discs[k]; if (pick(d.Colour)) (checkDisc ?? ((c, dd) => check(c, new Box(dd.CX - dd.R1, dd.Y0, dd.CZ - dd.R1, dd.CX + dd.R1, dd.Y1, dd.CZ + dd.R1, dd.Colour)))).Invoke(ClassOfDisc(k), d); }
        }

        [Test] public void Sodium_IsStreetAndYardLight_NeverOnCorpMedicalOrKrewRows()
        {
            int n = 0;
            Each(c => c == MetroInk.Sodium, (cls, b) => { n++; Assert.IsFalse(cls == RowClass.Corp || cls == RowClass.Medical || cls == RowClass.Krew, $"sodium on a {cls} box: x {b.X0}, z {b.Z0 - A}, y {b.Y0}"); });
            Assert.Greater(n, 20, "the lamps, the yards and the platforms");
        }

        [Test] public void BrandPink_IsOneColour_NeonPink_And_PadPaint()
        {
            Assert.AreEqual(0xff4f9aU, Ink.Rgb[Ink.NeonPink]); Assert.AreEqual(0xff4f9aU, Ink.Rgb[Ink.PadPaint]);
            Assert.AreEqual(Ink.Rgb[Ink.NeonPink], MetroInk.Rgb[Ink.PadPaint]);
        }

        [Test] public void BrandPink_StandsOnlyOnSlumAndKrewPlaces_ShopsTagsAndTheKr0Sign()
        {
            int n = 0;
            Each(c => c == Ink.NeonPink || c == Ink.PadPaint, (cls, b) => { n++; Assert.IsTrue(cls == RowClass.Slum || cls == RowClass.Krew, $"brand pink on a {cls} box: x {b.X0}, z {b.Z0 - A}, y {b.Y0}"); });
            Assert.Greater(n, 20, "shop neon, the Chop Shop, tags and the kr0 sign");
        }

        [Test] public void GovRed_StandsOnlyOnStateRows_ThePowerPlantIncluded()
        {
            int n = 0;
            Each(c => c == MetroInk.GovRed, (cls, b) => { n++; Assert.AreEqual(RowClass.State, cls, $"GovRed on a {cls} box: x {b.X0}, z {b.Z0 - A}, y {b.Y0}"); });
            Assert.Greater(n, 8, "the base, the police post, the spire");
            foreach (var b in BoxesOf(17)) Assert.AreNotEqual(MetroInk.GovRed, b.Colour, "the power plant is megacorp-owned");
            foreach (var b in BoxesOf(15)) Assert.AreNotEqual(MetroInk.GovRed, b.Colour, "corporate chimneys use Ochre");
            foreach (var b in BoxesOf(16)) Assert.AreNotEqual(MetroInk.GovRed, b.Colour, "the data fence uses Ochre");
        }

        [Test] public void CorpAccent_IsOneEntry_AndStandsOnlyOnCorpRowsAndTheirPlinths()
        {
            Assert.AreEqual(29, MetroInk.CorpAccent); Assert.AreEqual(0xe23dd0U, MetroInk.Rgb[MetroInk.CorpAccent]);
            Assert.IsTrue(MetroInk.Glows(MetroInk.CorpAccent));
            for (int c = 1; c < MetroInk.Rgb.Length; c++) if (c != MetroInk.CorpAccent) Assert.AreNotEqual(MetroInk.Rgb[MetroInk.CorpAccent], MetroInk.Rgb[c], $"magenta is its own entry (also {c})");
            Assert.AreNotEqual(Ink.Rgb[Ink.NeonPink], MetroInk.Rgb[MetroInk.CorpAccent], "never brand pink");
            int n = 0;
            Each(c => c == MetroInk.CorpAccent, (cls, b) => { n++; Assert.IsTrue(cls == RowClass.Corp || cls == RowClass.Stacks, $"magenta on a {cls} box: x {b.X0}, z {b.Z0 - A}"); });
            Assert.GreaterOrEqual(n, 8, "the HQ podium ad, its bollards, vending machines and kiosks");
            bool ad = false; foreach (var b in BoxesOf(20)) ad |= b.Colour == MetroInk.CorpAccent && b.Y0 == 8;
            Assert.IsTrue(ad, "the HQ podium ad");
        }

        [Test] public void Cyan_StandsOnlyWhereTheTableAllowsIt()
        {
            int n = 0;
            Each(c => c == Ink.NeonCyan || c == Ink.WinCyan || c == Ink.Holo, (cls, b) =>
            {
                n++;
                Assert.IsTrue(cls == RowClass.Corp || cls == RowClass.Medical || cls == RowClass.Foundry || cls == RowClass.Slum || cls == RowClass.Krew || cls == RowClass.Transit, $"cyan on a {cls} box: x {b.X0}, z {b.Z0 - A}, y {b.Y0}");
            });
            Assert.Greater(n, 20);
            foreach (var b in BoxesOf(16)) Assert.AreNotEqual(Ink.NeonCyan, b.Colour, "the data centre's status strip is WinWarm");
            int warm = 0; foreach (var b in BoxesOf(16)) if (b.Colour == Ink.WinWarm && b.Y0 == 20) warm++;
            Assert.Greater(warm, 0);
        }

        [Test] public void Hospital_KeepsItsCyanRing_And_NoRedCross()
        {
            bool ring = false; foreach (var d in DiscsOf(19)) ring |= d.Colour == Ink.NeonCyan;
            Assert.IsTrue(ring);
            foreach (var b in BoxesOf(19)) Assert.AreNotEqual(MetroInk.GovRed, b.Colour);
        }

        [Test] public void SearchlightsOnTheBaseAndTheSpire_AreAllRed()
        {
            int lights = 0;
            foreach (var b in BoxesOf(14)) if (b.Colour == Ink.WinWarm) Assert.Fail("a white light on the surveillance spire");
            foreach (var b in BoxesOf(14)) if (b.Colour == MetroInk.GovRed) lights++;
            Assert.GreaterOrEqual(lights, 12, "the head carries a broad cluster of searchlights");
            var spire = new List<Disc>(DiscsOf(18)).Find(d => d.Y1 == 192);
            int red = 0;
            foreach (var b in BoxesOf(18))
                if (b.X1 - b.X0 == 2 && b.Z1 - b.Z0 == 2 && b.Y1 - b.Y0 == 2 && b.Y0 >= spire.Y1 - 12 && System.Math.Abs(b.X0 + 1 - spire.CX) <= 8) { Assert.AreEqual(MetroInk.GovRed, b.Colour, "a spire light"); red++; }
            Assert.AreEqual(12, red, "twelve lights round the spire");
        }

        [Test] public void LotWindows_WinCyan_StandOnlyOnCorpLots_AndNoLotCarriesNeon()
        {
            foreach (var l in P.Lots)
            {
                if (l == null) continue;
                Assert.IsFalse(l.Neon, $"lot {l.Id}: no strip of neon by dice");
                if (l.Window == Ink.WinCyan) Assert.IsTrue(l.Zone == Zone.Xenu, $"lot {l.Id} ({l.Use}) has cyan windows off a corporate lot");
            }
        }

        [Test] public void CrewTags_ClimbOnlySlumAndMarketLots()
        {
            Assert.IsTrue(G.Tags(new Lot { Use = Use.Slum })); Assert.IsTrue(G.Tags(new Lot { Use = Use.Market }));
            foreach (var u in new[] { Use.Mega, Use.Hq, Use.Hospital, Use.Post, Use.Ordinary, Use.Ministry }) Assert.IsFalse(G.Tags(new Lot { Use = u }), u.ToString());
            // in the voxels: the megablock shows no pink or cyan tag low on its walls
            var mega = P.Lots.Find(l => l != null && l.Use == Use.Mega);
            var g = MetroChunks.Window(P, mega.X0, mega.Z0, mega.X0 + 64, mega.Z0 + 64, 1, 16);
            for (int i = 0; i < g.Cells.Length; i++) { Assert.AreNotEqual(Ink.NeonPink, g.Cells[i], "no pink tag on the megablock"); Assert.AreNotEqual(Ink.NeonCyan, g.Cells[i], "no cyan tag on the megablock"); }
        }

        [Test] public void CityPlan_KeepsItsOldColours_TheRolesAreTheGalleryOnly()
        {
            // the city's power plant still has a GovRed beacon and its data strip is NeonCyan: moving them would move the Default goldens
            var city = MetroPlan.Generate(MetroSettings.Default(4));
            bool red = false, cyanStrip = false;
            foreach (var b in city.Boxes) { red |= b.Colour == MetroInk.GovRed; cyanStrip |= b.Colour == Ink.NeonCyan && b.Y0 == 20 && b.Y1 == 22; }
            Assert.IsTrue(red && cyanStrip);
            foreach (var b in city.Boxes) Assert.AreNotEqual(MetroInk.CorpAccent, b.Colour, "the city draws no magenta");
        }

        // ---- the plan's golden, recorded when the colour roles landed (2026-11-07)

        [Test] public void ShowcasePlan_MatchesItsGolden()
        {
            var got = $"0x{P.PlanHash():x16}UL 0x{G.Hash(P):x16}UL 0x{MetroChunks.Chunk(P, 8, 8, 2).Hash():x16}UL";   // plan, showcase, chunk 8,8 at vm 2: one string, so a re-record sees all three
            Assert.AreEqual($"0x{GoldenPlan:x16}UL 0x{GoldenInfo:x16}UL 0x{GoldenChunk:x16}UL", got);
        }
        const ulong GoldenPlan = 0xa565ffa7d19a333eUL, GoldenInfo = 0x0912404b84371f32UL, GoldenChunk = 0x8a7fabc31eea08e0UL;   // re-recorded 2026-11-07 for fix pass 2: integer bowls, tall-row eyes, backdrop keep-out, hospital, glass, guards (chunk 8,8 unchanged); the city's 17 literals are untouched
    }
}
