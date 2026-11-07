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
                if (P.LotId[i] == 0) continue;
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
                    Assert.IsTrue(end.Kind == EndKind.RunOut || end.Kind == EndKind.Tunnel || end.Kind == EndKind.Gantry, $"{l.Name}: an edge end is a run-out, a tunnel portal or a gantry");
                }
            }
            foreach (var e in G.Ends) Assert.IsTrue(e.Kind == EndKind.RunOut || e.Kind == EndKind.Tunnel || e.Kind == EndKind.Terminal || e.Kind == EndKind.Junction || e.Kind == EndKind.StairFoot);
        }

        [Test] public void TunnelPortal_Is16mWide_WithA64mWall_And16mClearAboveTheDeck()
        {
            int deck = MetroRail.Top;
            Box left = default, right = default, lintel = default; bool l = false, r = false, t = false;
            foreach (var b in BoxesOf(26))
            {
                if (b.Z0 != 0 || b.Y0 != 0 && b.Y0 != deck + 16) continue;
                if (b.Y0 == 0 && b.X1 <= ShowcaseManifest.CrossX) { left = b; l = true; }
                else if (b.Y0 == 0 && b.X0 > ShowcaseManifest.CrossX) { right = b; r = true; }
                else if (b.Y0 == deck + 16) { lintel = b; t = true; }
            }
            Assert.IsTrue(l && r && t, "two wall pieces and a lintel at the south edge");
            Assert.AreEqual(16, right.X0 - left.X1, "the opening is 16 m wide for the El");
            Assert.GreaterOrEqual(right.X1 - left.X0, 64, "an edge wall at least 64 m wide");
            Assert.AreEqual(deck + 24, left.Y1, "rising to the deck top plus 24 m"); Assert.AreEqual(deck + 24, lintel.Y1);
            Assert.AreEqual(16, lintel.Y0 - deck, "16 m clear above the deck");
            Assert.AreEqual(left.X1, lintel.X0); Assert.AreEqual(right.X0, lintel.X1);
        }

        [Test] public void RunOut_StandsAtTheNorthEdge_OnPylons()
        {
            int pylons = 0;
            foreach (var b in BoxesOf(26)) if (b.Z1 == P.SizeZ && b.Colour == Ink.Pillar && b.Y0 == 0) pylons++;
            Assert.AreEqual(2, pylons, "a pylon either side of the deck at the plot's edge");
            var run = P.Net.Lines.Find(ln => ln.Name == "Line 2").Runs[0];
            Assert.AreEqual(P.SizeZ, run.Z1, "the deck reaches the edge");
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
            int holo = 0; foreach (var b in BoxesOf(20)) if (b.Colour == Ink.Holo) holo++;
            Assert.Greater(holo, 8, "the hologram crown");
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

        [Test] public void TunnelPortal_IsSolidUnderTheDeck()
        {
            bool fill = false;
            foreach (var b in BoxesOf(26)) fill |= b.Z0 == 0 && b.X0 == 830 && b.X1 == 846 && b.Y0 == 0 && b.Y1 == MetroRail.Top - 4;
            Assert.IsTrue(fill, "the wall is solid under the deck, so the El enters a tunnel");
        }

        [Test] public void RunOut_HasAGroundSlotForItsPylons_AndADeckSlot()
        {
            var r = ShowcaseManifest.Find(26);
            bool deck = false, ground = false;
            foreach (var s in r.Slots) { if (s.Z0 == 500) { deck |= s.Layer == SlotLayer.Deck; ground |= s.Layer == SlotLayer.Ground; } }
            Assert.IsTrue(deck && ground);
        }

        // ---- colour roles (city-planning.md section 4, check 6): who may wear which light

        // Which zone's rules a box answers to: the plinth strip by its stretch, else the row that built it, else the networks (decks at 36 m and up).
        static RowClass ClassOf(int k)
        {
            var b = P.Boxes[k];
            int z0 = b.Z0 - A, z1 = b.Z1 - A;
            bool strip = (z0 >= 28 && z1 <= 36) || (z0 >= -36 && z1 <= -28);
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
            Assert.AreEqual(6, lights);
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
            Assert.AreEqual(GoldenPlan, P.PlanHash(), $"plan hash: got 0x{P.PlanHash():x16}UL");
            Assert.AreEqual(GoldenInfo, G.Hash(P), $"showcase hash: got 0x{G.Hash(P):x16}UL");
            Assert.AreEqual(GoldenChunk, MetroChunks.Chunk(P, 8, 8, 2).Hash(), $"chunk 8,8 vm 2: got 0x{MetroChunks.Chunk(P, 8, 8, 2).Hash():x16}UL");
        }
        const ulong GoldenPlan = 0xc665a012bb75206eUL, GoldenInfo = 0x30c8490cbff168bcUL, GoldenChunk = 0x8a7fabc31eea08e0UL;
    }
}
