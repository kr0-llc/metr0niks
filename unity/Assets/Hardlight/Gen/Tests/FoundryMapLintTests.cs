using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Slice M3 of design/plans/2026-11-23-foundry-authored-map.md: map lint. The Foundry is one file, Resources/Maps/foundry.json; these are
    // the generator's rule tests (F2 to F15 and the K rules of design/city-planning.md s12 and s13) and the plan's section 2 rules, run on
    // AuthoredMap.Build of that file: no generator, no seed sweep. One rule per test. Rules the lane edits of slice M4 will satisfy (24 m
    // streets, 16 m chokes, at most 3 side openings a leg, 40 x 40 pockets, nothing standable over the band) carry [Ignore("M4: ...")] with
    // the value measured on today's map; M4 removes the attribute when its edit makes the rule hold.
    // Street rects, the route polyline and the stop plazas the older rules read are DistrictProfile.Foundry's numbers (the file's route and
    // stops are asserted equal to them in TheFilesRouteAndStopsAreTheProfiles): when M4 moves one, it changes the profile line as well.
    public class FoundryMapLintTests
    {
        static DistrictProfile P => DistrictProfile.Foundry;
        RaidLevel M; FoundryLevel F; MapSpec spec; bool[] walkBuf;

        [OneTimeSetUp]
        public void Load()
        {
            var file = AuthoredMap.FileSource("foundry");
            Assume.That(file, Is.Not.Null, "Resources/Maps/foundry.json is missing (run from unity/)");
            spec = AuthoredMap.Parse(file);
            M = AuthoredMap.Build(spec, new FoundryKitShapes(), DistrictProfile.FoundrySeed);
            F = M.Foundry;
        }

        [OneTimeTearDown]
        public void Drop() { M = null; F = null; spec = null; walkBuf = null; }

        // Read-only tests share the one level; a test that edits the grid (the tunnel seal, the collapses) builds its own.
        IEnumerable<FoundryLevel> All() { yield return F; }
        IEnumerable<FoundryLevel> Fresh() { yield return AuthoredMap.Build(spec, new FoundryKitShapes(), DistrictProfile.FoundrySeed).Foundry; }

        bool[] Walk(FoundryLevel f, int[] from) =>
            walkBuf = FoundryGen.Walk(f.Level.Grid, from, f.Profile.WalkClear, f.Profile.WalkFoot, f.Profile.MaxDrop, walkBuf);

        // The floor a mech must reach to be in site i: site 3's inside its compound walls; site 2's compound lies inside the yard walls.
        static Rect2 Interior(DistrictProfile p, MissionLayout m, int i) => i == 2 ? p.SiteAnchors[2].Grow(-p.WallT) : m.Strike[i].Area;

        [Test]
        public void TheDistrictIs600By480By96()
        {
            var g = F.Level.Grid;
            Assert.AreEqual((600, 97, 480), (g.W, g.H, g.D));
        }

        // RaidGen is not touched: the Undercity profile mirrors its consts (RaidGenTests keeps the hash pins).
        [Test]
        public void TheUndercityProfileMirrorsRaidGen()
        {
            var u = DistrictProfile.Undercity;
            Assert.AreEqual((ProfileId.Undercity, RaidGen.L, RaidGen.D, RaidGen.H), (u.Id, u.L, u.D, u.H));
            Assert.AreEqual((RaidGen.DeckY, RaidGen.PodY, RaidGen.St, RaidGen.ExtractR), (u.DeckY, u.PodY, u.St, u.ExtractR));
        }

        // Build plan section 13: the profile's defaults are the plan's table; a change is one line here and one in the profile.
        [Test]
        public void Defaults_MatchThePlan()
        {
            var p = P;
            Assert.AreEqual((600, 480, 96), (p.L, p.D, p.H));
            Assert.AreEqual((3, 4), (p.StrikeSites, p.StrikeSitesHigh));
            Assert.AreEqual((60, 120), (p.SiteSize, p.SiteMinSpacing));
            Assert.AreEqual((1150, 1250, 120, 200), (p.ConvoyLenLo, p.ConvoyLenHi, p.BranchBExtraLo, p.BranchBExtraHi));   // GDD-D183: the dock road leg dropped
            Assert.AreEqual((24, 6, 8, 16), (p.FilletR, p.Fillets, p.TruckLaneW, p.ConvoyLaneW));
            Assert.AreEqual((40, 30, 45, 160), (p.StopMinGap, p.ControlLo, p.ControlHi, p.ControlWalkPct));
            Assert.AreEqual((143, 30, 64, 64), (p.BarricadeAt, p.BarricadeClear, p.TrainLen, p.ShuntClear));
            Assert.AreEqual((20, 60, 6, 4), (p.AmbushOffLo, p.AmbushOffHi, p.AmbushCoverR, p.AmbushCoverH));
            Assert.AreEqual((5, 1, 2), (p.CanyonHalls, p.EastHallsLo, p.EastHallsHi));
            Assert.AreEqual(8, p.MissionTries);
            Assert.AreEqual((55, 63), (p.ExtractR, p.ExtractR + p.DiscMargin));
            Assert.AreEqual((14, 60, 12), (p.DeckY, p.ChimneyH, p.Headroom));
            foreach (var a in p.SiteAnchors) Assert.AreEqual((p.SiteSize, p.SiteSize), (a.W, a.D));
            int n = p.StopKinds.Length;
            Assert.AreEqual(10, n, "depot, eight stops, dock");
            Assert.AreEqual((n, n, n, n), (p.StopNames.Length, p.TruckAt.Length, p.ControlAt.Length, p.StopPlaza.Length));
            Assert.AreEqual((StopKind.Depot, StopKind.Dock), (p.StopKinds[0], p.StopKinds[n - 1]));
            // review round 1: the walk is the nav's body (RaidGen.Clear, HlTune.NavClear 11), and the tunnel clears it like a street
            Assert.GreaterOrEqual(p.WalkClear, RaidGen.Clear);
            Assert.GreaterOrEqual(p.TunnelClear, p.WalkClear);
            Assert.AreEqual(p.Headroom, p.TunnelClear);
            Assert.AreEqual((0, 0), (p.SiteJitter[1], p.SiteJitter[2]), "walled sites do not slide off their walls");
        }


        [Test]
        public void TheFilesRouteAndStopsAreTheProfiles()
        {
            var r = FileRoute(); var a = P.ConvoyRoute;
            Assert.AreEqual(a.Length, r.Count, "route vertices");
            for (int i = 0; i < a.Length; i++) CollectionAssert.AreEqual(a[i], r[i], "vertex " + i);
            Assert.AreEqual(P.StopKinds.Length, F.Mission.Stops.Length, "stops");
            for (int i = 0; i < F.Mission.Stops.Length; i++)
                Assert.AreEqual((P.TruckAt[i][0], P.TruckAt[i][1]), (F.Mission.Stops[i].X, F.Mission.Stops[i].Z), "stop " + i + " truck spot");
        }

        // The Convoy route polyline (x, z) from the file's ext "convoy".
        List<int[]> FileRoute()
        {
            var a = spec.Ext["convoy"][0].Arr("route"); var o = new List<int[]>();
            for (int i = 0; i + 2 < a.Length; i += 3) o.Add(new[] { a[i], a[i + 2] });
            return o;
        }


        // Every street of the profile clear across its whole width with Headroom (12 m) of air, sampled every 4 m along it.
        [Test, Timeout(900000)]
        public void F2_EveryStreetIsClearAcrossItsWidthWith12mHeadroom()
        {
            foreach (var f in All())
            {
                var g = f.Level.Grid; var p = f.Profile;
                foreach (var s in p.Streets)
                {
                    Assert.GreaterOrEqual(s.Width, p.St, s.Name);
                    var a = s.Area;
                    for (int u = s.AlongX ? a.X0 : a.Z0; u < (s.AlongX ? a.X1 : a.Z1); u += 4)
                        for (int w = s.AlongX ? a.Z0 : a.X0; w < (s.AlongX ? a.Z1 : a.X1); w++)
                        {
                            int x = s.AlongX ? u : w, z = s.AlongX ? w : u;
                            if (g.Get(x, 0, z) == 0) Assert.Fail($"seed {f.Level.Seed}: {s.Name} has no floor at {x},{z}");
                            if (ConvoyLevel.Covers(f, x, z)) continue;   // GDD-D183: the Convoy level's bay, dock walls, deck and cover stand on streets by design (ConvoyLevel tests)
                            for (int y = 1; y <= p.Headroom; y++)
                                if (g.Get(x, y, z) != 0) Assert.Fail($"seed {f.Level.Seed}: {s.Name} blocked at {x},{y},{z}");
                        }
                }
            }
        }

        // ---- F3 the Convoy route (section 12, GDD-D132 proposed: branches A and B, nine stops)

        // The plan's stop arcs on branch A (section 12's table, metres from the depot), and the plate store's on B.
        static readonly int[] TableArc = { 0, 60, 130, 254, 561, 814, 910, 1003, 1134, 1186 };   // GDD-D183: the dock at the apron street's east end (was 1276)
        const int TablePlateStoreB = 953;

        [Test]
        public void F3_BranchesAAndBAreOnePolylineEachOfTheRightLength()
        {
            var p = P; var A = p.ConvoyRoute; var B = FoundryGen.BranchB(p);
            foreach (var r in new[] { A, B })
                for (int i = 1; i < r.Length; i++)
                {
                    Assert.IsFalse(r[i][0] == r[i - 1][0] && r[i][1] == r[i - 1][1], $"vertex {i} repeats");
                    Assert.IsTrue(r[i][0] == r[i - 1][0] || r[i][1] == r[i - 1][1], $"leg {i} runs along a street (x or z)");
                }
            // the fork and the rejoin: B leaves A at the fork (200,116) and meets it again at (200,305)
            CollectionAssert.AreEqual(new[] { 200, 116 }, A[p.ForkAt]); CollectionAssert.AreEqual(new[] { 200, 305 }, A[p.RejoinAt]);
            CollectionAssert.AreEqual(A[p.ForkAt], p.ConvoyBranchB[0]); CollectionAssert.AreEqual(A[p.RejoinAt], p.ConvoyBranchB[p.ConvoyBranchB.Length - 1]);
            double la = FilletedLength(A, p.FilletR, out string fa, out int ca), lb = FilletedLength(B, p.FilletR, out string fb, out int cb);
            Assert.IsNull(fa, fa ?? ""); Assert.IsNull(fb, fb ?? "");
            Assert.AreEqual((p.Fillets, p.Fillets), (ca, cb), "fillets on A and B");
            Assert.That(la, Is.InRange((double)p.ConvoyLenLo, p.ConvoyLenHi), "A filleted");
            Assert.That(lb - la, Is.InRange((double)p.BranchBExtraLo, p.BranchBExtraHi), "B longer than A");
            var m = F.Mission;
            Assert.AreEqual(Math.Round(la), m.ConvoyLen, 1, "the generator's integer A length");
            Assert.AreEqual(Math.Round(lb), m.ConvoyLenB, 1, "the generator's integer B length");
            Assert.IsTrue(p.Zones[0].Area.Contains(p.Depot.CX, p.Depot.CZ), "the depot is in the scrap yard");
            Assert.IsTrue(p.Zones[5].Area.Contains(p.Dock.CX, p.Dock.CZ), "the dock is on the quay");
            Assert.IsTrue(p.Depot.Contains(A[0][0], A[0][1]) && p.Dock.Contains(A[A.Length - 1][0], A[A.Length - 1][1]), "depot to dock");
        }

        // The truck spots lie on the route in order (depot, 1 to 8, dock), each out of every fillet, >= StopMinGap of route apart; the
        // generator's arcs match a float measure and section 12's table; the stops after the fork sit on B too.
        [Test]
        public void F3_TruckSpotsInRouteOrderAndApart()
        {
            var p = P; var A = p.ConvoyRoute; var B = FoundryGen.BranchB(p); var m = F.Mission;
            Assert.AreEqual(p.StopKinds.Length, m.Stops.Length);
            for (int i = 0; i < m.Stops.Length; i++)
            {
                var st = m.Stops[i];
                double arc = FloatArc(A, p.FilletR, st.X, st.Z);
                Assert.GreaterOrEqual(arc, 0, $"stop {i} on A");
                Assert.AreEqual(arc, st.Arc, 1.0, $"stop {i} arc");
                Assert.AreEqual(TableArc[i], st.Arc, 1, $"stop {i} ({st.Name}) arc against section 12");
                Assert.IsTrue(st.Plaza.Contains(st.X, st.Z), $"stop {i} truck spot in its plaza");
                for (int k = 1; k + 1 < A.Length; k++)
                    Assert.GreaterOrEqual(Math.Abs(st.X - A[k][0]) + Math.Abs(st.Z - A[k][1]), p.FilletR, $"stop {i} inside the fillet at {A[k][0]},{A[k][1]}");
                if (i > 0) Assert.GreaterOrEqual(st.Arc - m.Stops[i - 1].Arc, p.StopMinGap, $"stops {i - 1} and {i}");
            }   // GDD-D183: no fork, so no B arcs here (ArcB is still built for the gen's branch B tests)
            Assert.AreEqual(m.ConvoyLen, m.Stops[m.Stops.Length - 1].Arc, 1, "the dock ends the route");
        }

        // The spur is crossed exactly twice: the run at the rail crossing (the train there), then the avenue (plain); B adds none.
        [Test]
        public void F3_TheSpurIsCrossedTwiceTheTrainAtTheRun()
        {
            var p = P; var m = F.Mission; var band = FoundryGen.RailBand(p);
            foreach (var r in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
            {
                var cross = new List<int[]>(); bool inside = false;
                foreach (var pt in Samples(r))
                {
                    bool now = band.Exists(b => b.Contains(pt[0], pt[1]));
                    if (now && !inside) cross.Add(pt);
                    inside = now;
                }
                Assert.AreEqual(2, cross.Count, "spur crossings");
                int rail = Array.IndexOf(p.StopKinds, StopKind.RailCrossing);
                Assert.AreEqual(p.TruckAt[rail][1], cross[0][1], "the first crossing is the run at the rail crossing");
                Assert.AreEqual(p.ConvoyRoute[p.ForkAt][1], cross[1][1], "the second is the avenue");
                Assert.IsTrue(m.Stops[rail].Plaza.Contains(m.Train[0], m.Train[2]), "the train stands at the rail crossing");
                Assert.IsTrue(band.Exists(b => b.Contains(m.Train[0], m.Train[2])), "the train is on the spur");
            }
        }

        // The polyline's length less what the fillets cut off; each corner's tangent run (R tan(turn / 2)) must fit its two legs.
        static double FilletedLength(int[][] r, int R, out string bad, out int corners)
        {
            bad = null; double len = 0; int n = r.Length; corners = 0;
            var seg = new double[n - 1]; var tan = new double[n]; var turn = new double[n];
            for (int i = 0; i + 1 < n; i++) seg[i] = Math.Sqrt(Sq(r[i + 1][0] - r[i][0]) + Sq(r[i + 1][1] - r[i][1]));
            for (int i = 1; i + 1 < n; i++)
            {
                double t = Turn(r, i);
                turn[i] = t; tan[i] = R * Math.Tan(t / 2); if (t > 1e-9) corners++;
            }
            for (int i = 0; i + 1 < n; i++)
            {
                len += seg[i];
                if (tan[i] + tan[i + 1] > seg[i] + 1e-6) bad = $"segment {i} ({seg[i]:0.0} m) cannot hold its fillets of R {R}";
            }
            for (int i = 1; i + 1 < n; i++) len -= 2 * tan[i] - R * turn[i];
            return len;
        }

        static double Turn(int[][] r, int i)
        {
            double a0 = Math.Atan2(r[i][1] - r[i - 1][1], r[i][0] - r[i - 1][0]), a1 = Math.Atan2(r[i + 1][1] - r[i][1], r[i + 1][0] - r[i][0]);
            double t = Math.Abs(a1 - a0); if (t > Math.PI) t = 2 * Math.PI - t;
            return t;
        }

        // Float arc to (x, z) on the polyline: the polyline distance less the fillet cut of every corner passed; -1 off it.
        static double FloatArc(int[][] r, int R, int x, int z)
        {
            double cum = 0, cut = 0;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                if (i > 0) { double t = Turn(r, i); cut += 2 * R * Math.Tan(t / 2) - R * t; }
                int[] a = r[i], b = r[i + 1];
                double sl = Math.Sqrt(Sq(b[0] - a[0]) + Sq(b[1] - a[1])), d = Math.Sqrt(Sq(x - a[0]) + Sq(z - a[1])), e = Math.Sqrt(Sq(x - b[0]) + Sq(z - b[1]));
                if (Math.Abs(d + e - sl) < 1e-6) return cum + d - cut;
                cum += sl;
            }
            return -1;
        }

        static double Sq(double v) => v * v;

        // The lane: ConvoyLaneW (truck lane plus two mechs) clear LaneClearH up at every metre of both branches, on every seed.
        [Test, Timeout(900000)]
        public void F3_TheLaneIsClearAtEverySample()
        {
            foreach (var f in All())
            {
                var g = f.Level.Grid; var p = f.Profile; int h = p.ConvoyLaneW / 2;
                foreach (var pt in LaneSamples(p))
                    for (int z = pt[1] - h; z < pt[1] + h; z++)
                        for (int x = pt[0] - h; x < pt[0] + h; x++)
                        {
                            if (g.Get(x, 0, z) == 0) Assert.Fail($"seed {f.Level.Seed}: no floor in the lane at {x},{z}");
                            for (int y = 1; y <= p.LaneClearH; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {f.Level.Seed}: lane blocked at {x},{y},{z}");
                        }
            }
        }

        // Every whole metre along a polyline.
        static List<int[]> Samples(int[][] r)
        {
            var o = new List<int[]>();
            for (int i = 0; i + 1 < r.Length; i++)
            {
                int dx = r[i + 1][0] - r[i][0], dz = r[i + 1][1] - r[i][1], n = Math.Max(Math.Abs(dx), Math.Abs(dz));
                for (int k = 0; k <= n; k++) o.Add(new[] { r[i][0] + (int)Math.Round((double)dx * k / n), r[i][1] + (int)Math.Round((double)dz * k / n) });
            }
            return o;
        }

        // Every whole metre of branch A, then of branch B.
        static List<int[]> LaneSamples(DistrictProfile p) { var o = Samples(p.ConvoyRoute); o.AddRange(Samples(FoundryGen.BranchB(p))); return o; }   // GDD-D183: the truck takes A only, but B's road keeps its clear lane

        // The barricade (GDD-D132 slice 2 point 6, the architect's x 388): a mark across A's lane BarricadeAt m after the rail
        // crossing's truck spot, before the avenue's spur crossing, out of every fillet, BarricadeClear of route to every stop, and the
        // lane BarricadeClear clear both sides of it (no voxel, no rail band: the one scripted blocker is the mark itself).
        [Test]
        public void F3_TheBarricadeStandsOnTheAvenueWithClearLaneBothSides()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; var g = f.Level.Grid; int seed = f.Level.Seed; var A = p.ConvoyRoute;
                var b = m.Barricade; var band = FoundryGen.RailBand(p);
                Assert.AreEqual(m.Stops[p.BarricadeStop].Arc + p.BarricadeAt, m.BarricadeArc, 1, $"seed {seed}: barricade arc");
                Assert.AreEqual(m.BarricadeArc, FloatArc(A, p.FilletR, b[0], b[2]), 1.0, $"seed {seed}: barricade on A");
                Assert.IsTrue(p.Streets[1].Area.Contains(b[0], b[2]), $"seed {seed}: on the avenue");
                Assert.AreEqual((388, 116), (b[0], b[2]), "the architect's spot");
                foreach (var st in m.Stops) Assert.GreaterOrEqual(Math.Abs(st.Arc - m.BarricadeArc), p.BarricadeClear, $"seed {seed}: barricade and {st.Name}");
                Assert.AreEqual(1, m.Marks.FindAll(k => k.Kind == FoundryMarkKind.Barricade).Count);
                int lh = p.TruckLaneW / 2;
                for (int dx = -p.BarricadeClear; dx <= p.BarricadeClear; dx++)
                    for (int z = b[2] - lh; z < b[2] + lh; z++)
                    {
                        int x = b[0] + dx;
                        Assert.IsFalse(band.Exists(r => r.Contains(x, z)), $"seed {seed}: the spur within {p.BarricadeClear} m of the barricade at {x}");
                        for (int y = 1; y <= p.LaneClearH; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {seed}: lane blocked near the barricade at {x},{y},{z}");
                    }
            }
        }

        // The train's shunt: ShuntClear (64 m) of spur clear beyond the lane on one side at the rail crossing: south from the lane edge,
        // round the bend at (350,26), west along the z 26 band (the architect's side), nothing standing over it.
        [Test]
        public void F3_TheRailCrossingHas64mOfSpurClearForTheShunt()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var g = f.Level.Grid; int seed = f.Level.Seed, hw = p.RailW / 2;
                int[] corner = p.Rail[1]; int tx = p.TrainAt[0], laneEdge = p.TrainAt[1] - p.TruckLaneW / 2;
                Assert.AreEqual(tx, corner[0], "the train stands on the spur's north leg");
                int south = laneEdge - corner[1], west = p.ShuntClear - south;
                Assert.Greater(west, 0, "the shunt turns the bend");
                var cells = new List<Rect2> { new Rect2(tx - hw, corner[1] - hw, tx + hw, laneEdge), new Rect2(corner[0] - west, corner[1] - hw, corner[0] + hw, corner[1] + hw) };
                foreach (var r in cells)
                    for (int z = r.Z0; z < r.Z1; z++)
                        for (int x = r.X0; x < r.X1; x++)
                            for (int y = 1; y <= p.LaneClearH; y++)
                                if (g.Get(x, y, z) != 0) Assert.Fail($"seed {seed}: the shunt's spur blocked at {x},{y},{z}");
            }
        }

        // ---- F4 plazas and control spots

        // Fixtures a plaza may hold (section 12's table): the weigh-gate's scale house, the plate store's gantry legs and deck.
        static List<Rect2> Fixtures(DistrictProfile p, int stop)
        {
            var o = new List<Rect2>();
            var k = p.StopKinds[stop];
            if (k == StopKind.Capture) o.Add(p.ScaleHouse);
            if (k == StopKind.PlateStore) foreach (var l in p.GantryLegs) o.Add(new Rect2(l[0], l[1], l[0] + p.GantryLeg, l[1] + p.GantryLeg));
            return o;
        }

        [Test, Timeout(900000)]
        public void F4_PlazasAreClearButForTheirFixturesAndApart()
        {
            var p = P; int n = p.StopPlaza.Length; var pl = p.StopPlaza;
            for (int i = 0; i < n - 1; i++)                                   // the depot and stops 1 to 8 apart; all off the dock and Pickup
            {
                for (int j = i + 1; j < n - 1; j++) Assert.GreaterOrEqual(pl[i].GapSq(pl[j]), (long)p.PlazaGap * p.PlazaGap, $"plazas {i} and {j}");
                if (i > 0) Assert.GreaterOrEqual(pl[i].GapSq(p.Dock), (long)p.PlazaKeyGap * p.PlazaKeyGap, $"plaza {i} and the dock");
                Assert.GreaterOrEqual(pl[i].GapSq(p.Pickup), (long)p.PlazaKeyGap * p.PlazaKeyGap, $"plaza {i} and Pickup");
            }
            Assert.AreEqual(p.Depot, pl[0]); Assert.AreEqual(p.Dock, pl[n - 1]);
            Assert.GreaterOrEqual(p.Dock.GapSq(p.Pickup), (long)p.PlazaKeyGap * p.PlazaKeyGap, "dock and Pickup");
            // fixtures never in the truck lane (nor on the 12 x 3.5 m truck spot)
            int lh = p.TruckLaneW / 2;
            for (int i = 0; i < n; i++)
                foreach (var fx in Fixtures(p, i))
                    foreach (var s in LaneSamples(p)) Assert.IsFalse(fx.Grow(lh).Contains(s[0], s[1]) && fx.Overlaps(new Rect2(s[0] - lh, s[1] - lh, s[0] + lh, s[1] + lh)), $"stop {i} fixture {fx} in the lane");
            foreach (var f in All())
            {
                var g = f.Level.Grid;
                for (int i = 0; i < n; i++)
                {
                    var fx = Fixtures(p, i);
                    for (int z = pl[i].Z0; z < pl[i].Z1; z++)
                        for (int x = pl[i].X0; x < pl[i].X1; x++)
                        {
                            if (fx.Exists(r => r.Contains(x, z)) || ConvoyLevel.Covers(f, x, z)) continue;   // GDD-D183: the bay, the dock bay and the plaza cover are this plaza's fixtures
                            for (int y = 1; y <= p.Headroom; y++)
                                if (g.Get(x, y, z) != 0) Assert.Fail($"seed {f.Level.Seed}: plaza {i} ({p.StopNames[i]}) blocked at {x},{y},{z}");
                        }
                }
            }
        }

        // Each stop's control spots (both rings at the fork) ControlLo..ControlHi from the truck spot, on a standable cell (a mech's
        // footprint of floor with WalkClear of air); the depot and dock have none.
        [Test]
        public void F4_ControlSpotsAre30To45mFromTheTruckOnStandableFloor()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; var g = f.Level.Grid; int seed = f.Level.Seed;
                foreach (var st in m.Stops)
                {
                    int want = st.Kind == StopKind.Depot || st.Kind == StopKind.Dock ? 0 : st.Kind == StopKind.Fork ? 2 : 1;
                    Assert.AreEqual(want, st.Controls.Length, $"seed {seed}: {st.Name} control spots");
                    foreach (var c in st.Controls)
                    {
                        double d = Math.Sqrt(Sq(c[0] - st.X) + Sq(c[2] - st.Z));
                        Assert.That(d, Is.InRange((double)p.ControlLo, p.ControlHi), $"seed {seed}: {st.Name} control at {c[0]},{c[2]}");
                        Assert.IsTrue(FoundryGen.FreeSquare(g, c[0], c[2], p.WalkFoot, p.WalkClear), $"seed {seed}: {st.Name} control at {c[0]},{c[2]} standable");
                    }
                }
                var cap = m.Stops[Array.IndexOf(p.StopKinds, StopKind.Capture)]; var hc = m.Stops[Array.IndexOf(p.StopKinds, StopKind.RailCrossing)];
                Assert.AreEqual((12, 8), (cap.ControlR[0], hc.ControlR[0]), "the capture ring and the signal box ring");
            }
        }

        // ---- F15 control reach

        // Each control spot reached from its truck spot by a 4-connected walk of mech width (WalkFoot, WalkClear) on the ground,
        // no longer than ControlWalkPct of the straight distance.
        [Test, Timeout(900000)]
        public void F15_EveryControlIsAShortWalkFromItsTruck()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var g = f.Level.Grid; int seed = f.Level.Seed, W = p.L, D = p.D, ft = p.WalkFoot;
                // open: floor and WalkClear of air; stand: the whole footprint open (a 2D prefix sum)
                var open = new int[(W + 1) * (D + 1)];
                for (int z = 0; z < D; z++)
                    for (int x = 0; x < W; x++)
                    {
                        bool ok = g.Get(x, 0, z) != 0;
                        for (int y = 1; y <= p.WalkClear && ok; y++) ok = g.Get(x, y, z) == 0;
                        open[(z + 1) * (W + 1) + x + 1] = (ok ? 1 : 0) + open[z * (W + 1) + x + 1] + open[(z + 1) * (W + 1) + x] - open[z * (W + 1) + x];
                    }
                bool Stand(int x, int z)
                {
                    int x0 = x - ft, z0 = z - ft, x1 = x + ft + 1, z1 = z + ft + 1;
                    if (x0 < 0 || z0 < 0 || x1 > W || z1 > D) return false;
                    int s = open[z1 * (W + 1) + x1] - open[z0 * (W + 1) + x1] - open[z1 * (W + 1) + x0] + open[z0 * (W + 1) + x0];
                    return s == (2 * ft + 1) * (2 * ft + 1);
                }
                foreach (var st in f.Mission.Stops)
                    foreach (var c in st.Controls)
                    {
                        double straight = Math.Sqrt(Sq(c[0] - st.X) + Sq(c[2] - st.Z));
                        int cap = (int)(straight * p.ControlWalkPct / 100);
                        int walk = Bfs(st.X, st.Z, c[0], c[2], cap, Stand);
                        Assert.That(walk, Is.InRange(0, cap), $"seed {seed}: {st.Name} control {c[0]},{c[2]}: walk {walk} for {straight:0.0} m");
                    }
            }
        }

        // Steps of the shortest 4-connected walk over Stand cells, searched within a box round the two ends; -1 if none within cap.
        static int Bfs(int sx, int sz, int tx, int tz, int cap, Func<int, int, bool> stand)
        {
            int x0 = Math.Min(sx, tx) - cap, z0 = Math.Min(sz, tz) - cap, w = Math.Abs(sx - tx) + 2 * cap + 1, d = Math.Abs(sz - tz) + 2 * cap + 1;
            var dist = new int[w * d]; for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<int>(); int s0 = (sz - z0) * w + sx - x0; dist[s0] = 0; q.Enqueue(s0);
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int c = q.Dequeue(), cx = c % w, cz = c / w;
                if (cx + x0 == tx && cz + z0 == tz) return dist[c];
                if (dist[c] >= cap) continue;
                for (int k = 0; k < 4; k++)
                {
                    int nx = cx + dx[k], nz = cz + dz[k];
                    if (nx < 0 || nz < 0 || nx >= w || nz >= d) continue;
                    int n = nz * w + nx;
                    if (dist[n] >= 0 || !stand(nx + x0, nz + z0)) continue;
                    dist[n] = dist[c] + 1; q.Enqueue(n);
                }
            }
            return -1;
        }

        // ---- spawn pockets and sniper spots (the architect's additions, 2026-11-16)

        static bool RoofStand(VoxelGrid g, int x, int y, int z)
        {
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (g.Get(x + dx, y, z + dz) == 0) return false;
                    for (int k = 1; k <= 4; k++) if (g.Get(x + dx, y + k, z + dz) != 0) return false;
                }
            return true;
        }

        // The plate store's three lift pockets: PocketLo..PocketHi from its truck spot, out of its plaza, PocketSpreadDeg apart round
        // it, two on the ground (pipe farm and cooling-tower sides), one on a hall roof south of the north street.
        [Test]
        public void ThePlateStoreHasThreeLiftPocketsOnDifferentSides()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; var g = f.Level.Grid; int seed = f.Level.Seed;
                var st = m.Stops[Array.IndexOf(p.StopKinds, StopKind.PlateStore)];
                Assert.AreEqual(3, m.LiftPockets.Length, $"seed {seed}: lift pockets");
                var ang = new List<double>(); int roofs = 0;
                foreach (var q in m.LiftPockets)
                {
                    double d = Math.Sqrt(Sq(q[0] - st.X) + Sq(q[2] - st.Z));
                    Assert.That(d, Is.InRange((double)p.PocketLo, p.PocketHi), $"seed {seed}: pocket {q[0]},{q[2]}");
                    Assert.IsFalse(st.Plaza.Contains(q[0], q[2]), $"seed {seed}: pocket in the plaza");
                    if (q[1] == 0) Assert.IsTrue(FoundryGen.FreeSquare(g, q[0], q[2], p.WalkFoot, p.WalkClear), $"seed {seed}: ground pocket {q[0]},{q[2]}");
                    else { roofs++; Assert.IsTrue(RoofStand(g, q[0], q[1], q[2]), $"seed {seed}: roof pocket {q[0]},{q[1]},{q[2]}"); Assert.Less(q[2], p.Streets[2].Area.Z0, "south of the north street"); }
                    ang.Add(Math.Atan2(q[2] - st.Z, q[0] - st.X) * 180 / Math.PI);
                }
                Assert.AreEqual(1, roofs, $"seed {seed}: one roof pocket");
                for (int i = 0; i < ang.Count; i++)
                    for (int j = i + 1; j < ang.Count; j++)
                    {
                        double a = Math.Abs(ang[i] - ang[j]); if (a > 180) a = 360 - a;
                        Assert.GreaterOrEqual(a, p.PocketSpreadDeg, $"seed {seed}: pockets {i} and {j} on one side");
                    }
            }
        }

        // Every leg (stop to stop on A, and B's fork leg) has an ambush pocket on each side of the lane: free floor for a mech, off the
        // lane band and every plaza, AmbushOffLo..AmbushOffHi from the leg's lane; a covered spot (a wall or hall beside it) wins
        // over an open one when the scan finds one; most pockets have cover.
        [Test]
        public void EveryLegHasAmbushPocketsOnBothSides()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; var g = f.Level.Grid; int seed = f.Level.Seed, legs = p.StopKinds.Length;   // A's nine legs and B's old leg 9 (marks only since GDD-D183)
                for (int leg = 0; leg < legs; leg++)
                {
                    var mine = Array.FindAll(m.Ambush, a => a[0] == leg);
                    Assert.AreEqual(2, mine.Length, $"seed {seed}: leg {leg} pockets");
                    Assert.AreNotEqual(mine[0][1], mine[1][1], $"seed {seed}: leg {leg} pockets on one side");
                    foreach (var a in mine) Assert.AreEqual(a[5] == 1, MissionSites.Covered(g, p, a[2], a[4]), $"seed {seed}: leg {leg} pocket {a[2]},{a[4]} cover flag");
                    foreach (var a in mine)
                    {
                        Assert.IsTrue(FoundryGen.FreeSquare(g, a[2], a[4], p.WalkFoot, p.WalkClear), $"seed {seed}: leg {leg} pocket {a[2]},{a[4]} standable");
                        foreach (var pl in p.StopPlaza) Assert.IsFalse(pl.Contains(a[2], a[4]), $"seed {seed}: leg {leg} pocket in a plaza");
                        double near = double.MaxValue;
                        foreach (var s in LaneSamples(p)) near = Math.Min(near, Math.Max(Math.Abs(s[0] - a[2]), Math.Abs(s[1] - a[4])));
                        Assert.Greater(near, p.ConvoyLaneW / 2 + p.WalkFoot, $"seed {seed}: leg {leg} pocket {a[2]},{a[4]} on the lane");
                        Assert.LessOrEqual(near, p.AmbushOffHi + p.AmbushShift, $"seed {seed}: leg {leg} pocket far from the lane");
                    }
                }
                Assert.AreEqual(2 * legs, m.Marks.FindAll(k => k.Kind == FoundryMarkKind.Ambush).Count, $"seed {seed}: Ambush marks");
                Assert.GreaterOrEqual(Array.FindAll(m.Ambush, a => a[5] == 1).Length * 2, m.Ambush.Length, $"seed {seed}: at least half the pockets have cover");
            }
        }

        // Branch B: a pod pad on the west road near (130,210), and >= 2 sniper gantries overlooking it with a clear line to its lane.
        // Branch A: a standable roof edge within RoofEdgeR of the canyon street's lane on each side.
        [Test]
        public void TheBranchesHaveTheirPodPadSnipersAndRoofEdges()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; var g = f.Level.Grid; int seed = f.Level.Seed;
                var west = p.Streets[3].Area; var pad = p.PodPadB;
                Assert.IsTrue(west.Contains(pad.X0, pad.Z0) && west.Contains(pad.X1 - 1, pad.Z1 - 1), "B's pod pad on the west road");
                Assert.AreEqual((8, 8), (pad.W, pad.D));
                Assert.Less(Math.Abs(pad.CX - 130) + Math.Abs(pad.CZ - 210), 16, "B's pod pad near (130,210)");
                // pods and props off the 8 m truck lane of both branches (review 2026-11-16), like F4's fixtures
                int th = p.TruckLaneW / 2;
                var props = new List<(string, Rect2)> { ("B pod pad", pad), ("refuel pod pad", p.PodPad), ("cache", p.Cache), ("scale house", p.ScaleHouse) };
                foreach (var l in p.GantryLegs) props.Add(("gantry leg", new Rect2(l[0], l[1], l[0] + p.GantryLeg, l[1] + p.GantryLeg)));
                foreach (var pc in f.BranchPerches) props.Add(("B perch", new Rect2(pc[0] - p.PerchDeck / 2, pc[2] - p.PerchDeck / 2, pc[0] + p.PerchDeck / 2, pc[2] + p.PerchDeck / 2)));
                foreach (var s in LaneSamples(p))
                {
                    var cell = new Rect2(s[0] - th, s[1] - th, s[0] + th, s[1] + th);
                    foreach (var (nm, r) in props) if (cell.Overlaps(r)) Assert.Fail($"seed {seed}: {nm} {r} on the truck lane at {s[0]},{s[1]}");
                }
                Assert.AreEqual(2, m.Marks.FindAll(k => k.Kind == FoundryMarkKind.PodPad).Count, $"seed {seed}: pod pads");
                Assert.GreaterOrEqual(f.BranchPerches.Count, 2, $"seed {seed}: B sniper spots");
                int laneX = p.ConvoyBranchB[1][0];
                foreach (var pc in f.BranchPerches)
                {
                    int x = pc[0], y = pc[1], z = pc[2];
                    Assert.IsTrue(RoofStand(g, x, y, z), $"seed {seed}: B perch {x},{z} standable");
                    double ex = x + p.PerchDeck / 2 + 0.5, ey = y + 3.5, ez = z + 0.5, gx = laneX + 0.5, gy = 2.5, gz = z + 0.5;
                    double len = Math.Sqrt(Sq(gx - ex) + Sq(gy - ey));
                    Assert.IsFalse(g.Raycast((float)ex, (float)ey, (float)ez, (float)(gx - ex), (float)(gy - ey), 0f, (float)(len - 1), out int hx, out int hy, out int hz),
                        $"seed {seed}: B perch {x},{z} sight line blocked at {hx},{hy},{hz}");
                    Assert.That(z, Is.InRange(p.ConvoyBranchB[1][1], p.ConvoyBranchB[2][1]), "beside B's west road leg");
                }
                var cs = p.Streets[7].Area; int lx = p.ConvoyRoute[p.ForkAt][0], lh = p.TruckLaneW / 2; bool w = false, e = false;
                foreach (var k in f.Marks)
                {
                    if (k.Kind != FoundryMarkKind.RoofEdge || k.Z < cs.Z0 || k.Z >= cs.Z1) continue;
                    int gap = Math.Abs(k.X - lx) - lh;
                    if (gap > p.RoofEdgeR) continue;
                    Assert.IsTrue(RoofStand(g, k.X, k.Y, k.Z), $"seed {seed}: roof edge {k.X},{k.Y},{k.Z} standable");
                    if (k.X < lx) w = true; else e = true;
                }
                Assert.IsTrue(w && e, $"seed {seed}: roof edges west {w}, east {e} of the canyon street");
            }
        }

        // ---- F5 street reach

        // From the insertion, a mech (WalkFoot, WalkClear) reaches every site, the depot, the dock, Pickup, every route point and the terminal.
        [Test, Timeout(1800000)]
        public void F5_EverySpotIsReachableByStreet()
        {
            foreach (var f in All())
            {
                var lv = f.Level; var g = lv.Grid; var p = f.Profile; var m = f.Mission; int seed = lv.Seed;
                var seen = Walk(f, lv.Route[0]);
                for (int i = 0; i < lv.Route.Length; i++) Assert.IsTrue(RaidGen.Reaches(g, seen, lv.Route[i], 4), $"seed {seed} route point {i}");
                Assert.IsTrue(RaidGen.Reaches(g, seen, lv.Extract, 4), $"seed {seed}: the terminal");
                Assert.IsTrue(RaidGen.Reaches(g, seen, m.Depot, 4), $"seed {seed}: the depot");
                Assert.IsTrue(RaidGen.Reaches(g, seen, m.Dock, 4), $"seed {seed}: the dock");
                Assert.IsTrue(RaidGen.Reaches(g, seen, m.Pickup, 4), $"seed {seed}: Pickup");
                for (int i = 0; i < m.Strike.Length; i++) Assert.IsTrue(ReachesRect(g, seen, Interior(p, m, i)), $"seed {seed}: inside site {i + 1}");
                Assert.IsTrue(p.Zones[3].Area.Grow(-p.WallT).Contains(m.Strike[1].X, m.Strike[1].Z), $"seed {seed}: site 2 inside the yard walls");
            }
        }

        static bool ReachesRect(VoxelGrid g, bool[] seen, Rect2 r)
        {
            for (int z = r.Z0; z < r.Z1; z++)
                for (int x = r.X0; x < r.X1; x++)
                    if (g.InBounds(x, 1, z) && seen[g.Index(x, 1, z)]) return true;
            return false;
        }

        // Site 3's street way in is the service tunnel: open, the nav's body (WalkClear) walks through it into the walled compound;
        // sealed at the compound wall, no street reaches the compound.
        [Test, Timeout(900000)]
        public void F6_Site3ByStreetIsTheTunnelOnly()
        {
            foreach (var f in Fresh())
            {
                var g = f.Level.Grid; var p = f.Profile; var a3 = p.SiteAnchors[2]; int seed = f.Level.Seed;
                Assert.That(f.Tunnel.W, Is.InRange(p.TunnelLenLo, p.TunnelLenHi), "tunnel length");
                Assert.AreEqual(p.TunnelW, f.Tunnel.D, "tunnel width");
                Assert.IsTrue(ReachesRect(g, Walk(f, f.Level.Route[0]), a3.Grow(-p.WallT)), $"seed {seed}: the open tunnel leads into site 3");
                g.FillBox(a3.X1 - p.WallT, 1, f.Tunnel.Z0, a3.X1, 1 + p.WallH, f.Tunnel.Z1, Ink.Stone);
                Assert.IsFalse(ReachesRect(g, Walk(f, f.Level.Route[0]), a3.Grow(-p.WallT)), $"seed {seed}: the compound has another street way in");
            }
        }

        // ---- F6 roof routes: hops over the top-surface heightmap (climb <= RoofClimb a cell, gaps <= RoofGap, any drop)

        [Test, Timeout(900000)]
        public void F6_EverySiteIsReachableByRoof()
        {
            foreach (var f in All())
            {
                var g = f.Level.Grid; var p = f.Profile; int seed = f.Level.Seed; var tops = Tops(g); int W = g.W;
                int start = p.Insert[1] * W + p.Insert[0];

                // site 1: the gallery deck, from the apron's container stair
                var r1 = RoofReach(tops, W, g.D, start, p);
                bool deck = false; var gl = p.Gallery;
                for (int z = gl.Z0; z < gl.Z1 && !deck; z++) for (int x = gl.X0; x < gl.X1 && !deck; x++) deck = r1[z * W + x] && tops[z * W + x] == p.DeckY;
                Assert.IsTrue(deck, $"seed {seed}: site 1's gallery deck by roof");

                // site 2: over the smelter yard wall with its gate shut
                var t2 = (int[])tops.Clone(); var yard = p.Zones[3].Area;
                for (int z = p.YardGateZ; z < p.YardGateZ + p.YardGateW; z++) for (int x = yard.X1 - p.WallT; x < yard.X1; x++) t2[z * W + x] = p.WallH;
                Assert.IsTrue(AnyIn(RoofReach(t2, W, g.D, start, p), W, f.Mission.Strike[1].Area), $"seed {seed}: site 2 by roof");

                // site 3: tunnel shut. With the stack standing the roof route is closed; fallen due east (a body Stack.W high along
                // ChimneyFall) it opens: wall, chimney, then the pipe rack that bridges the 44 m the stack falls short of the compound
                var t3 = (int[])tops.Clone(); var a3 = p.SiteAnchors[2]; var cf = f.ChimneyFall;
                for (int z = f.Tunnel.Z0; z < f.Tunnel.Z1; z++) for (int x = a3.X1 - p.WallT; x < a3.X1; x++) t3[z * W + x] = p.WallH;
                Assert.IsFalse(AnyIn(RoofReach(t3, W, g.D, start, p), W, a3.Grow(-p.WallT)), $"seed {seed}: site 3 by roof while the chimney stands");
                for (int z = cf.Z0; z < cf.Z1; z++)
                    for (int x = cf.X0; x < cf.X1; x++)
                        t3[z * W + x] = p.Stack.Contains(x, z) ? p.Stack.W : Math.Max(t3[z * W + x], p.Stack.W);
                Assert.IsTrue(AnyIn(RoofReach(t3, W, g.D, start, p), W, a3.Grow(-p.WallT)), $"seed {seed}: site 3 by roof over the fallen chimney");
                Assert.AreEqual(cf.X1, p.PipeRack.X0, "the fallen chimney's tip meets the pipe rack (section 12's tip-on-the-roof does not fit: 136 + 60 = 196)");
            }
        }

        // Highest solid row of each column (0 is the street).
        static int[] Tops(VoxelGrid g)
        {
            var t = new int[g.W * g.D];
            for (int z = 0; z < g.D; z++)
                for (int x = 0; x < g.W; x++)
                {
                    int y = g.H - 1;
                    while (y > 0 && g.Get(x, y, z) == 0) y--;
                    t[z * g.W + x] = y;
                }
            return t;
        }

        static bool[] RoofReach(int[] t, int W, int D, int start, DistrictProfile p)
        {
            var seen = new bool[t.Length]; var q = new Queue<int>(); seen[start] = true; q.Enqueue(start);
            int[] dx = { 1, -1, 0, 0 }, dz = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int c = q.Dequeue(), cx = c % W, cz = c / W, h = t[c];
                for (int k = 0; k < 4; k++)
                    for (int s = 1; s <= p.RoofGap + 1; s++)
                    {
                        int nx = cx + dx[k] * s, nz = cz + dz[k] * s;
                        if (nx < 0 || nz < 0 || nx >= W || nz >= D) break;
                        int n = nz * W + nx;
                        if (s > 1)
                        {
                            if (h == 0) break;                                         // a jump starts from a roof
                            bool low = true;
                            for (int u = 1; u < s && low; u++) low = t[(cz + dz[k] * u) * W + cx + dx[k] * u] < Math.Min(h, t[n]);
                            if (!low) { if (t[(cz + dz[k]) * W + cx + dx[k]] >= h) break; continue; }
                        }
                        if (t[n] - h <= p.RoofClimb && !seen[n]) { seen[n] = true; q.Enqueue(n); }
                        if (s == 1 && t[n] >= h) break;                                // no jumping across a step up or level ground
                    }
            }
            return seen;
        }

        static bool AnyIn(bool[] seen, int W, Rect2 r)
        {
            for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) if (seen[z * W + x]) return true;
            return false;
        }

        // ---- F7 spacing

        [Test]
        public void F7_CompoundsAndKeySpotsDoNotOverlapAndKeepTheirSpacing()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; int seed = f.Level.Seed;
                Assert.AreEqual(p.StrikeSites, m.Strike.Length, $"seed {seed}");
                var keys = new[] { p.InsertPad, p.Depot, p.Pickup };
                for (int i = 0; i < m.Strike.Length; i++)
                {
                    var a = m.Strike[i].Area;
                    Assert.AreEqual((p.SiteSize, p.SiteSize), (a.W, a.D), $"seed {seed} site {i + 1} size");
                    Assert.IsTrue(a.Inside(p.L, p.D), $"seed {seed} site {i + 1} on the map");
                    Assert.IsFalse(a.Overlaps(p.Dock), $"seed {seed} site {i + 1} and the dock");
                    foreach (var k in keys) Assert.GreaterOrEqual(a.GapSq(k), (long)p.SiteKeyGap * p.SiteKeyGap, $"seed {seed} site {i + 1} and {k}");
                    Assert.GreaterOrEqual(RectToPoint(a, p.T[0], p.T[1]), p.ExtractR + p.DiscMargin + p.SiteKeyGap, $"seed {seed} site {i + 1} and the disc");
                    for (int j = i + 1; j < m.Strike.Length; j++)
                    {
                        var b = m.Strike[j].Area;
                        Assert.GreaterOrEqual(a.GapSq(b), (long)p.SiteGap * p.SiteGap, $"seed {seed} sites {i + 1} and {j + 1} edge to edge");
                        Assert.GreaterOrEqual(Sq(a.CX - b.CX) + Sq(a.CZ - b.CZ), Sq(p.SiteMinSpacing), $"seed {seed} sites {i + 1} and {j + 1} centres");
                    }
                    var sup = m.Strike[i].Support;
                    Assert.IsTrue(a.Contains(sup[0], sup[2]), $"seed {seed} site {i + 1} holds its support");
                }
                // the key spots apart from each other
                Assert.IsFalse(p.InsertPad.Overlaps(p.Depot) || p.Depot.Overlaps(p.Dock) || p.InsertPad.Overlaps(p.Dock));
            }
        }

        // Section 12's F7 for the Convoy: no stop plaza or lane cell touches a Strike support, the Pickup pad (but the dock's own
        // neighbour rule, F4), the insertion pad, the 63 m disc, the ladle-pit ring or the 63-90 m band (lane edge >= BandOuter from T).
        [Test]
        public void F7_TheRouteAndPlazasKeepOffSupportsPadsAndTheSlagYard()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; int seed = f.Level.Seed, lh = p.TruckLaneW / 2;
                var sup = new List<Rect2>();
                foreach (int lx in p.GalleryLegX) sup.Add(new Rect2(lx, p.GalleryLegZ, lx + p.LegSize, p.GalleryLegZ + p.LegSize));
                sup.Add(p.Stack); sup.Add(p.PumpHouse);
                var keys = new List<Rect2>(sup) { p.Pickup, p.InsertPad };
                foreach (var c in f.Pits) keys.Add(new Rect2(c[0] - p.PitSize / 2, c[1] - p.PitSize / 2, c[0] + p.PitSize / 2, c[1] + p.PitSize / 2));
                foreach (var st in m.Stops)
                {
                    foreach (var k in keys) Assert.IsFalse(st.Plaza.Overlaps(k), $"seed {seed}: {st.Name}'s plaza on {k}");
                    Assert.GreaterOrEqual(RectToPoint(st.Plaza, p.T[0], p.T[1]), p.BandOuter, $"seed {seed}: {st.Name}'s plaza in the slag yard's band");
                }
                foreach (var s in LaneSamples(p))
                {
                    var cell = new Rect2(s[0] - lh, s[1] - lh, s[0] + lh, s[1] + lh);
                    foreach (var k in keys) if (cell.Overlaps(k)) Assert.Fail($"seed {seed}: the lane at {s[0]},{s[1]} on {k}");
                    if (Math.Sqrt(Sq(s[0] - p.T[0]) + Sq(s[1] - p.T[1])) - lh < p.BandOuter) Assert.Fail($"seed {seed}: the lane at {s[0]},{s[1]} in the band");
                }
            }
        }

        static double RectToPoint(Rect2 r, int x, int z)
        {
            double dx = Math.Max(0, Math.Max(r.X0 - x, x - r.X1)), dz = Math.Max(0, Math.Max(r.Z0 - z, z - r.Z1));
            return Math.Sqrt(dx * dx + dz * dz);
        }

        // No mission spot takes the uplink raid's reserve (insertion pad, slag yard disc, yard apron).
        [Test]
        public void NoMissionSpotTakesTheUplinkReserve()
        {
            foreach (var f in All())
            {
                var m = f.Mission; int seed = f.Level.Seed;
                foreach (var r in m.Reserve)
                {
                    foreach (var s in m.Strike) Assert.IsFalse(s.Area.Overlaps(r), $"seed {seed}: a site in the reserve {r}");
                    foreach (var st in m.Stops) Assert.IsFalse(st.Plaza.Overlaps(r), $"seed {seed}: {st.Name}'s plaza in the reserve {r}");
                    foreach (var pt in new[] { m.Depot, m.Dock, m.Pickup }) Assert.IsFalse(r.Contains(pt[0], pt[2]), $"seed {seed}: a spot in the reserve {r}");
                }
            }
        }

        // ---- F8 the slag yard disc

        [Test, Timeout(900000)]
        public void F8_NothingStandsOnTheDisc()
        {
            foreach (var f in All())
            {
                var g = f.Level.Grid; var p = f.Profile; int tx = p.T[0], tz = p.T[1], r = p.ExtractR + p.DiscMargin, painted = 0;
                for (int z = tz - r; z <= tz + r; z++)
                    for (int x = tx - r; x <= tx + r; x++)
                    {
                        if (FoundryGen.Dd(x, z, tx, tz) >= 4L * r * r) continue;
                        if (g.Get(x, 0, z) == 0) Assert.Fail($"seed {f.Level.Seed}: no floor at {x},{z}");
                        for (int y = 1; y < g.H; y++) if (g.Get(x, y, z) != 0) Assert.Fail($"seed {f.Level.Seed}: solid at {x},{y},{z} on the disc");
                        if (g.Get(x, 0, z) == Ink.PadPaint) painted++;
                    }
                Assert.Greater(painted, 20, "the terminal's ring is painted");
                Assert.AreEqual(p.ExtractR, f.Level.ExtractR);
                CollectionAssert.AreEqual(f.Level.Route[f.Level.Route.Length - 1], f.Level.Extract);
            }
        }

        // GDD-D101: the terminal is 70% of the longer side or more from the insertion.
        [Test]
        public void TheTerminalIsFarFromTheInsertion()
        {
            var p = P; double d = Math.Sqrt(Sq(p.T[0] - p.Insert[0]) + Sq(p.T[1] - p.Insert[1]));
            Assert.GreaterOrEqual(d, 0.7 * Math.Max(p.L, p.D));
            var lv = F.Level;
            Assert.IsTrue(lv.Marks.Exists(mk => mk.Kind == MarkKind.Extract && mk.X == p.T[0] && mk.Z == p.T[1]));
            Assert.IsTrue(lv.Marks.Exists(mk => mk.Kind == MarkKind.Insert && mk.X == p.Insert[0] && mk.Z == p.Insert[1]));
        }

        // ---- F9 ladle pits and the edge band

        [Test]
        public void F9_EightPitsWithSixGapsAndAnOpenEdgeBand()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var g = f.Level.Grid; int seed = f.Level.Seed, tx = p.T[0], tz = p.T[1];
                Assert.GreaterOrEqual(f.Pits.Count, p.PitCount, $"seed {seed}: pits");
                var ang = new List<(double a, int[] c)>();
                foreach (var c in f.Pits)
                {
                    double d = Math.Sqrt(Sq(c[0] - tx) + Sq(c[1] - tz));
                    Assert.That(d, Is.InRange(p.PitRLo - 1.0, p.PitRHi + 1.0), $"seed {seed}: pit at {c[0]},{c[1]} (compass rounding allows 1 m)");
                    ang.Add((Math.Atan2(c[1] - tz, c[0] - tx), c));
                }
                ang.Sort((u, w) => u.a.CompareTo(w.a));
                int gaps = 0;
                for (int i = 0; i < ang.Count; i++)
                {
                    int[] a = ang[i].c, b = ang[(i + 1) % ang.Count].c;
                    double gx = Math.Max(0, Math.Abs(a[0] - b[0]) - p.PitSize), gz = Math.Max(0, Math.Abs(a[1] - b[1]) - p.PitSize);
                    if (Math.Sqrt(gx * gx + gz * gz) >= p.PitGapMin) gaps++;
                }
                Assert.GreaterOrEqual(gaps, p.PitGaps, $"seed {seed}: radial gaps of {p.PitGapMin} m");
                // props stand on at most BandPropPct of the band from the disc's edge out to BandOuter
                int r0 = p.ExtractR + p.DiscMargin, cells = 0, props = 0;
                for (int z = tz - p.BandOuter; z <= tz + p.BandOuter; z++)
                    for (int x = tx - p.BandOuter; x <= tx + p.BandOuter; x++)
                    {
                        long dd = FoundryGen.Dd(x, z, tx, tz);
                        if (dd < 4L * r0 * r0 || dd >= 4L * p.BandOuter * p.BandOuter || !g.InBounds(x, 0, z)) continue;
                        cells++;
                        for (int y = 1; y < g.H; y++) if (g.Get(x, y, z) != 0) { props++; break; }
                    }
                Assert.LessOrEqual(props * 100, cells * p.BandPropPct, $"seed {seed}: {props} of {cells} band cells hold a prop");
            }
        }

        // ---- F10 sniper perches

        [Test]
        public void F10_SixPerchesInEverySectorWithASightLine()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var g = f.Level.Grid; int seed = f.Level.Seed, tx = p.T[0], tz = p.T[1];
                var ok = new List<int[]>(); var sector = new int[3];
                foreach (var pc in f.Perches)
                {
                    int x = pc[0], y = pc[1], z = pc[2];
                    double d = Math.Sqrt(Sq(x - tx) + Sq(z - tz));
                    Assert.That(y, Is.InRange(p.PerchUpLo, p.PerchUpHi), $"seed {seed}: perch {x},{z} height");
                    Assert.That(d, Is.InRange((double)p.PerchRLo, p.PerchRHi), $"seed {seed}: perch {x},{z} distance");
                    // standable: a 4 x 4 deck with 4 m of air over it (grid row y is the deck's top)
                    for (int zz = z - 2; zz < z + 2; zz++)
                        for (int xx = x - 2; xx < x + 2; xx++)
                        {
                            Assert.AreNotEqual(0, g.Get(xx, y, zz), $"seed {seed}: perch {x},{z} deck");
                            for (int k = 1; k <= 4; k++) Assert.AreEqual(0, g.Get(xx, y + k, zz), $"seed {seed}: perch {x},{z} air");
                        }
                    // a sight line from 3 m over the deck's edge nearest T to the disc, 40 m out from T towards the perch, 2 m up
                    double ex = x + 0.5 - (x - tx) * (p.PerchDeck / 2) / d, ey = y + 3.5, ez = z + 0.5 - (z - tz) * (p.PerchDeck / 2) / d, gx = tx + (x - tx) * 40.0 / d + 0.5, gy = 2.5, gz = tz + (z - tz) * 40.0 / d + 0.5;
                    double len = Math.Sqrt(Sq(gx - ex) + Sq(gy - ey) + Sq(gz - ez));
                    Assert.IsFalse(g.Raycast((float)ex, (float)ey, (float)ez, (float)(gx - ex), (float)(gy - ey), (float)(gz - ez), (float)(len - 1), out int hx, out int hy, out int hz),
                        $"seed {seed}: perch {x},{z} sight line blocked at {hx},{hy},{hz}");
                    foreach (var o in ok) Assert.GreaterOrEqual(Sq(o[0] - x) + Sq(o[2] - z), Sq(p.PerchGap), $"seed {seed}: perches {x},{z} and {o[0]},{o[2]}");
                    ok.Add(pc);
                    double deg = Math.Atan2(z - tz, x - tx) * 180 / Math.PI; if (deg < 0) deg += 360;
                    sector[deg >= 330 || deg < 90 ? 0 : deg < 210 ? 1 : 2]++;
                }
                Assert.GreaterOrEqual(ok.Count, p.PerchCount, $"seed {seed}: perches");
                for (int s = 0; s < 3; s++) Assert.GreaterOrEqual(sector[s], p.PerchPerSector, $"seed {seed}: sector {s}");
            }
        }

        // ---- F11 after the Strike

        // The gallery, the chimney and the pump house down (rubble RubbleH, the chimney's body along its fall): Pickup still reached from every site.
        [Test, Timeout(1800000)]
        public void F11_PickupStaysReachableAfterTheThreeCollapses()
        {
            foreach (var f in Fresh())
            {
                var g = f.Level.Grid; var p = f.Profile; var m = f.Mission; int RubbleH = p.RubbleH;
                g.FillBox(p.Gallery.X0, 1, p.Gallery.Z0, p.Gallery.X1, g.H, p.Gallery.Z1, 0);
                foreach (int lx in p.GalleryLegX) g.FillBox(lx, 1, p.GalleryLegZ, lx + p.LegSize, g.H, p.GalleryLegZ + p.LegSize, 0);
                g.FillBox(p.Gallery.X0, 1, p.Gallery.Z0, p.Gallery.X1, 1 + RubbleH, p.Gallery.Z1, Ink.Rust);
                g.FillBox(p.Stack.X0, 1, p.Stack.Z0, p.Stack.X1, g.H, p.Stack.Z1, 0);
                g.FillBox(f.ChimneyFall.X0, 1, f.ChimneyFall.Z0, f.ChimneyFall.X1, 1 + p.Stack.W, f.ChimneyFall.Z1, Ink.Rust);
                g.FillBox(p.PumpHouse.X0, 1, p.PumpHouse.Z0, p.PumpHouse.X1, g.H, p.PumpHouse.Z1, 0);
                g.FillBox(p.PumpHouse.X0, 1, p.PumpHouse.Z0, p.PumpHouse.X1, 1 + RubbleH, p.PumpHouse.Z1, Ink.Rust);
                var seen = Walk(f, m.Pickup);
                for (int i = 0; i < m.Strike.Length; i++) Assert.IsTrue(ReachesRect(g, seen, Interior(p, m, i)), $"seed {f.Level.Seed}: Pickup from inside site {i + 1}");
            }
        }

        // ---- F12 line ends

        // The spur ends at the quay buffer or the edge; every street end meets another street, a plaza, a key spot or the map edge.
        [Test]
        public void F12_EveryLineEndMeetsSomething()
        {
            var p = P; var rail = p.Rail; int[] a = rail[0], b = rail[rail.Length - 1];
            Assert.IsTrue(a[0] == 0 || a[1] == 0 || a[0] == p.L || a[1] == p.D, "the spur's west end is at the edge");
            Assert.IsTrue(p.Zones[5].Area.Contains(b[0], b[1]), "the spur ends in its buffer at the quay");
            var meet = new List<Rect2> { p.InsertPad, p.Depot, p.Dock, p.QuayBerth, p.Pickup, p.YardApron };   // 1b: the avenue and dock road end on the quay berth
            meet.AddRange(p.StopPlaza);
            for (int i = 0; i < p.Streets.Length; i++)
            {
                var s = p.Streets[i]; var r = s.Area;
                var ends = s.AlongX ? new[] { new[] { r.X0, r.CZ, -1, 0 }, new[] { r.X1 - 1, r.CZ, 1, 0 } } : new[] { new[] { r.CX, r.Z0, 0, -1 }, new[] { r.CX, r.Z1 - 1, 0, 1 } };
                foreach (var e in ends)
                {
                    int bx = e[0] + e[2], bz = e[1] + e[3];
                    bool ok = bx < 0 || bz < 0 || bx >= p.L || bz >= p.D;
                    for (int j = 0; j < p.Streets.Length && !ok; j++) if (j != i && (p.Streets[j].Area.Contains(e[0], e[1]) || p.Streets[j].Area.Contains(bx, bz))) ok = true;
                    foreach (var mr in meet) if (mr.Contains(e[0], e[1]) || mr.Contains(bx, bz)) ok = true;
                    Assert.IsTrue(ok, $"{s.Name} end at {e[0]},{e[1]} meets nothing");
                }
            }
        }

        // ---- F13 nothing falls or spills into the lane

        // The lane band (truck lane plus LaneMargin) of both branches holds no fall footprint (chimney, pump house, halls and the shed,
        // perch gantries) and no spill (a vat's or pit's footprint grown by VatSize). The gallery is exempt: the Convoy draws it with
        // immune legs (section 12). The two scripted exceptions stay in their own stops: the crane's container in the furnace gate's
        // plaza, the spill crust on the lane between the spill's truck spot and the quay gate's, SpillLen long.
        [Test]
        public void F13_NoFallOrSpillFootprintInTheLane()
        {
            {
                var p = P; int cg = Array.IndexOf(p.StopKinds, StopKind.CraneGate), sp = Array.IndexOf(p.StopKinds, StopKind.SlagSpill);
                var pl = p.StopPlaza[cg]; var c = p.CraneDrop; var cr = p.SpillCrust;
                Assert.IsTrue(pl.Contains(c.X0, c.Z0) && pl.Contains(c.X1 - 1, c.Z1 - 1), "the crane's container inside the furnace gate");
                Assert.IsTrue(c.Contains(p.CraneHook[0], p.CraneHook[1]), "the container hangs under the hook");
                Assert.AreEqual(p.TruckAt[sp][0], cr.CX, "the crust on the spill's lane");
                Assert.AreEqual(p.TruckLaneW, cr.W);
                Assert.AreEqual(24, cr.D, "SpillLen");
                Assert.That(cr.Z1, Is.LessThanOrEqualTo(p.TruckAt[sp][1]), "ahead of the spill's truck spot");
                Assert.That(cr.Z0, Is.GreaterThan(p.TruckAt[sp + 1][1]), "before the quay gate");
                Assert.AreEqual(3, p.ValveAt.Length);
                foreach (var v in p.ValveAt) Assert.That(Math.Abs(v[1] - cr.CZ), Is.LessThanOrEqualTo(20), "the valves along 40 m beside the crust");
            }
            foreach (var f in All())
            {
                var p = f.Profile; int seed = f.Level.Seed, half = p.TruckLaneW / 2 + p.LaneMargin;
                var foot = new List<(string, Rect2)> { ("chimney", f.ChimneyFall), ("pump house", p.PumpHouse) };
                foreach (var h in f.Halls) foot.Add(("hall", h));
                foot.Add(("shed", f.Shed));
                foreach (var pc in f.BranchPerches) foot.Add(("B perch", new Rect2(pc[0] - p.PerchDeck / 2, pc[2] - p.PerchDeck / 2, pc[0] + p.PerchDeck / 2, pc[2] + p.PerchDeck / 2)));
                foreach (var pc in f.Perches) foot.Add(("perch", new Rect2(pc[0] - p.PerchDeck / 2, pc[2] - p.PerchDeck / 2, pc[0] + p.PerchDeck / 2, pc[2] + p.PerchDeck / 2)));
                foreach (var mk in f.Marks)
                    if (mk.Kind == FoundryMarkKind.Vat || mk.Kind == FoundryMarkKind.Pit) { int s = (mk.Kind == FoundryMarkKind.Pit ? p.PitSize : p.VatSize) / 2 + p.VatSize; foot.Add(("spill", new Rect2(mk.X - s, mk.Z - s, mk.X + s, mk.Z + s))); }
                foreach (var pt in LaneSamples(p))
                    foreach (var (name, r) in foot)
                        if (r.Grow(half).Contains(pt[0], pt[1])) Assert.Fail($"seed {seed}: {name} {r} reaches the lane at {pt[0]},{pt[1]}");
            }
        }

        // ---- F14 colour roles (the Ink palette until the look slice: AwnRed stands for GovRed)

        [Test, Timeout(900000)]
        public void F14_ColourRoles()
        {
            foreach (var f in All())
            {
                var g = f.Level.Grid; var p = f.Profile; int seed = f.Level.Seed, tx = p.T[0], tz = p.T[1], ring = p.TerminalPadR + 1;
                var warm = new List<Rect2>(f.Halls) { p.Smelter.Grow(1), p.Gallery.Grow(1) };
                foreach (var c in f.Pits) warm.Add(new Rect2(c[0] - p.PitSize / 2, c[1] - p.PitSize / 2, c[0] + p.PitSize / 2 + 1, c[1] + p.PitSize / 2 + 1));
                for (int y = 0; y < g.H; y++)
                    for (int z = 0; z < g.D; z++)
                        for (int x = 0; x < g.W; x++)
                        {
                            byte c = g.Cells[g.Index(x, y, z)];
                            if (c == 0) continue;
                            if (c == Ink.NeonPink || c == Ink.NeonCyan || c == Ink.Holo || c == Ink.WinCyan) Assert.Fail($"seed {seed}: crew colour {c} at {x},{y},{z}");
                            if (c == Ink.PadPaint && (y != 0 || FoundryGen.Dd(x, z, tx, tz) > 4L * ring * ring)) Assert.Fail($"seed {seed}: pink paint off the terminal's ring at {x},{y},{z}");
                            if (c == Ink.AwnRed && !f.StateRects.Exists(r => r.Contains(x, z))) Assert.Fail($"seed {seed}: State red off a State thing at {x},{y},{z}");
                            if (c == Ink.WinWarm && !warm.Exists(r => r.Contains(x, z))) Assert.Fail($"seed {seed}: furnace orange off a hall, the smelter, a vat or a pit at {x},{y},{z}");
                        }
            }
        }

        // ---- buildings and mission layout

        // CanyonHalls foundry halls in the canyon rows, EastHallsLo..EastHallsHi east of the spine, and the flank shed apart (review
        // 2026-11-16: the shed is not a hall); all HallMargin off every street and the rail band, on no plaza (a hall may border one: the
        // plate store is a loading bay), canyons >= CanyonLo between.
        [Test]
        public void TheCanyonsHoldFiveHallsTheEastOneOrTwoAndTheShed()
        {
            foreach (var f in All())
            {
                var p = f.Profile; int seed = f.Level.Seed;
                int canyon = f.Halls.FindAll(h => p.CanyonArea.Contains(h.X0, h.Z0)).Count, east = f.Halls.FindAll(h => Array.IndexOf(p.EastHalls, h) >= 0).Count;
                Assert.AreEqual(p.CanyonHalls, canyon, $"seed {seed}: canyon halls");
                Assert.That(east, Is.InRange(p.EastHallsLo, p.EastHallsHi), $"seed {seed}: east halls");
                Assert.AreEqual(canyon + east, f.Halls.Count, $"seed {seed}: no other halls");
                Assert.IsFalse(f.Halls.Contains(f.Shed), $"seed {seed}: the shed is not a hall");
                Assert.IsTrue(p.ShedArea.Contains(f.Shed.X0, f.Shed.Z0) && f.Shed.W == p.ShedArea.W, $"seed {seed}: the flank shed stands");
                Assert.That(f.Shed.D, Is.InRange(p.ShedDLo, p.ShedDHi), $"seed {seed}: shed depth");
                var keep = new List<Rect2>(FoundryGen.RailBand(p));
                foreach (var s in p.Streets) keep.Add(s.Area);
                var all = new List<Rect2>(f.Halls) { f.Shed };
                for (int i = 0; i < all.Count; i++)
                {
                    var h = all[i];
                    foreach (var k in keep) Assert.IsFalse(h.Grow(p.HallMargin).Overlaps(k), $"seed {seed}: hall {h} within {p.HallMargin} m of {k}");
                    foreach (var k in p.StopPlaza) Assert.IsFalse(h.Overlaps(k), $"seed {seed}: hall {h} on the plaza {k}");
                    for (int j = i + 1; j < all.Count; j++)
                        Assert.GreaterOrEqual(h.GapSq(all[j]), (long)p.CanyonLo * p.CanyonLo, $"seed {seed}: canyon between {h} and {all[j]}");
                }
            }
        }

        [Test]
        public void TheMissionLayoutHasItsSitesGatesAndPosts()
        {
            foreach (var f in All())
            {
                var p = f.Profile; var m = f.Mission; var g = f.Level.Grid; int seed = f.Level.Seed;
                Assert.AreEqual(p.StrikeSitesAt(2), m.Strike.Length, $"seed {seed}");
                for (int i = 0; i < m.Strike.Length; i++)
                {
                    var s = m.Strike[i];
                    Assert.AreEqual(p.SitePosts, s.Posts.Length, $"seed {seed} site {i + 1} posts");
                    foreach (var q in s.Posts)
                    {
                        Assert.IsTrue(s.Area.Contains(q[0], q[2]), $"seed {seed} site {i + 1} post inside");
                        Assert.IsTrue(FoundryGen.FreeSquare(g, q[0], q[2], p.WalkFoot, p.PostClear), $"seed {seed} site {i + 1} post on free floor");
                    }
                    Assert.IsNotNull(s.Entry, $"seed {seed} site {i + 1} street way in");
                    Assert.IsNotNull(s.AltEntry, $"seed {seed} site {i + 1} roof way in");
                    Assert.AreEqual(-1, s.SupportChunk);
                }
                Assert.IsNull(m.Strike[0].Perch, "site 1 has no sniper (plan 16.5)");
                CollectionAssert.AreEqual(new[] { p.TunnelPortal[0], 0, p.TunnelPortal[1] }, m.Strike[2].Entry, "site 3's street way in is the tunnel");
                Assert.LessOrEqual(m.Tries, p.MissionTries * m.Strike.Length);
                int gates = 0, sites = 0;
                foreach (var mk in m.Marks) { if (mk.Kind == FoundryMarkKind.Gate) gates++; if (mk.Kind == FoundryMarkKind.Site) sites++; }
                Assert.AreEqual((p.StopKinds.Length - 2, p.StrikeSites), (gates, sites), $"seed {seed} marks");
                Assert.AreEqual(3, m.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Valve).Count, $"seed {seed}: valves");
                Assert.AreEqual(2, m.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Crane).Count, $"seed {seed}: crane hook and gantry");
                Assert.AreEqual(1, m.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Train).Count, $"seed {seed}: train");
                Assert.AreEqual(3, m.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Pocket).Count, $"seed {seed}: lift pockets");
                for (int i = 1; i + 1 < m.Stops.Length; i++)
                {
                    Assert.AreEqual(p.StopPosts, m.Stops[i].Posts.Length, $"seed {seed} {m.Stops[i].Name} posts");
                    foreach (var q in m.Stops[i].Posts)
                    {
                        Assert.IsTrue(m.Stops[i].Plaza.Contains(q[0], q[2]), $"seed {seed} {m.Stops[i].Name} post inside");
                        Assert.IsTrue(FoundryGen.FreeSquare(g, q[0], q[2], p.WalkFoot, p.PostClear), $"seed {seed} {m.Stops[i].Name} post on free floor");
                        foreach (var s in LaneSamples(p)) Assert.Greater(Math.Max(Math.Abs(s[0] - q[0]), Math.Abs(s[1] - q[2])), p.TruckLaneW / 2 + p.LaneMargin, $"seed {seed} {m.Stops[i].Name} post in the lane");
                    }
                }
                Assert.AreEqual(1, f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Chimney).Count);
                // one owner for Support marks (MissionSites): every gallery leg, the stack, the pump house; pits are Pit, vats only on the deck
                Assert.AreEqual(0, f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Support).Count, $"seed {seed}: FoundryGen adds no Support");
                Assert.AreEqual(p.GalleryLegX.Length + 2, m.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Support).Count, $"seed {seed}: Support marks");
                Assert.AreEqual(f.Pits.Count, f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Pit).Count, $"seed {seed}: Pit marks");
                Assert.IsTrue(f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Vat).TrueForAll(mk => mk.Y == p.DeckY), $"seed {seed}: vats stand on the gallery deck");
            }
        }

        [Test]
        public void TheLevelCarriesTheMissionProfileAndEveryFoundryMark()
        {
            var f = F; var lv = f.Level;
            Assert.AreEqual(ProfileId.FoundryBelt, lv.Profile);
            Assert.AreSame(f.Mission, lv.Mission);
            // every FoundryMark (layout, then mission) is on Level.Marks by name, in order, after the standard marks
            var all = new List<FoundryMark>(f.Marks); all.AddRange(f.Mission.Marks);
            int std = lv.Marks.Count - all.Count;
            Assert.GreaterOrEqual(std, 3);
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i]; var b = lv.Marks[std + i];
                Assert.AreEqual(a.Kind.ToString(), b.Kind.ToString(), $"mark {i}");
                Assert.AreEqual((a.X, a.Y, a.Z), (b.X, b.Y, b.Z), $"mark {i}");
            }
            foreach (FoundryMarkKind k in Enum.GetValues(typeof(FoundryMarkKind))) Assert.IsTrue(Enum.IsDefined(typeof(MarkKind), k.ToString()), k.ToString());
            foreach (var k in new[] { MarkKind.Gate, MarkKind.Site, MarkKind.Support, MarkKind.Vat, MarkKind.Pit, MarkKind.Depot, MarkKind.Dock, MarkKind.Pickup })
                Assert.IsTrue(lv.Marks.Exists(m => m.Kind == k), k.ToString());
        }

        [Test]
        public void MarkKind_KeepsItsOldValuesAndAppendsTheFoundryKindsInOrder()
        {
            var old = new[] { "Insert", "Uplink", "Patrol", "Turret", "Camera", "Vault", "Extract", "Pillar", "Glass" };
            for (int i = 0; i < old.Length; i++) Assert.AreEqual(i, (int)Enum.Parse(typeof(MarkKind), old[i]), old[i]);
            int n = old.Length;
            foreach (FoundryMarkKind k in Enum.GetValues(typeof(FoundryMarkKind)))
                Assert.AreEqual(n + (int)k, (int)Enum.Parse(typeof(MarkKind), k.ToString()), k.ToString());
            int after = 1;   // kinds appended after the Foundry ones: Relay (GDD-D167)
            Assert.AreEqual((int)MarkKind.Relay, n + Enum.GetValues(typeof(FoundryMarkKind)).Length, "Relay is appended right after the Foundry kinds");
            Assert.AreEqual(n + Enum.GetValues(typeof(FoundryMarkKind)).Length + after, Enum.GetValues(typeof(MarkKind)).Length, "MarkKind count (review L4)");
        }
        // ================= the section 2 rules and the generator rules the file keeps (slice M3)

        // ---- the file's lane, measured from the grid

        // Every whole metre of the file's route.
        List<int[]> FileSamples() => Samples(FileRoute().ToArray());

        // Clear cells from (x, z) in direction (dx, dz): floor under it and no voxel at y 1 to upTo, up to max cells.
        static int Reach(VoxelGrid g, int x, int z, int dx, int dz, int upTo, int max)
        {
            int n = 0;
            while (n < max)
            {
                int cx = x + dx * (n + 1), cz = z + dz * (n + 1);
                if (!g.InBounds(cx, 0, cz) || g.Get(cx, 0, cz) == 0) break;
                bool open = true; for (int y = 1; y <= upTo && open; y++) open = g.Get(cx, y, cz) == 0;
                if (!open) break;
                n++;
            }
            return n;
        }

        // Wall to wall across the street at (x, z) on a leg running along x (alongX) or z: the open cells either side of the centre, plus it.
        static int StreetWidth(VoxelGrid g, int x, int z, bool alongX, int upTo)
        {
            int px = alongX ? 0 : 1, pz = alongX ? 1 : 0;
            return Reach(g, x, z, px, pz, upTo, 80) + Reach(g, x, z, -px, -pz, upTo, 80) + 1;
        }

        // Lane streets: the file's route legs, sampled every 4 m, not within a fillet's reach of a corner or inside a stop plaza.
        IEnumerable<(int[] a, int[] b, int x, int z, bool alongX)> LaneStreetSamples()
        {
            var r = FileRoute();
            for (int i = 0; i + 1 < r.Count; i++)
            {
                int[] a = r[i], b = r[i + 1]; bool alongX = a[1] == b[1];
                int len = Math.Abs(b[0] - a[0]) + Math.Abs(b[1] - a[1]), sx = Math.Sign(b[0] - a[0]), sz = Math.Sign(b[1] - a[1]);
                for (int u = P.FilletR; u <= len - P.FilletR; u += 4)
                {
                    int x = a[0] + sx * u, z = a[1] + sz * u;
                    bool inPlaza = false; foreach (var st in F.Mission.Stops) inPlaza |= st.Plaza.Contains(x, z);
                    if (!inPlaza) yield return (a, b, x, z, alongX);
                }
            }
        }

        // Slice M4 target: every lane street 24 m wall to wall (section 2, "Rules the lint checks").
        [Test, Ignore("M4: lane edits. Today the lane streets are 32 m (and the north street 56 m with the cooling zone): 24 m comes with the walls of M4")]
        public void EveryLaneStreetIs24mWallToWall()
        {
            int over = 0, n = 0, max = 0; string first = null;
            foreach (var s in LaneStreetSamples())
            {
                n++; int w = StreetWidth(F.Level.Grid, s.x, s.z, s.alongX, P.Headroom);
                if (w > 24) { over++; max = Math.Max(max, w); if (first == null) first = $"{s.x},{s.z} is {w} m"; }
            }
            Assert.AreEqual(0, over, $"{over} of {n} street samples wider than 24 m (widest {max} m), first at {first}");
        }

        // Slice M4 target: every choke is 16 m. A choke today is a stop's Gate mark: the open width across the route at it.
        [Test, Ignore("M4: lane edits. Chokes (16 m gates) are not in the file yet; today the stop gates open onto 32 m streets")]
        public void EveryChokeGateIs16m()
        {
            int n = 0; var bad = new List<string>();
            foreach (var mk in F.Mission.Marks)
            {
                if (mk.Kind != FoundryMarkKind.Gate) continue;
                n++; var r = FileRoute(); bool alongX = true; int bestD = int.MaxValue;
                for (int i = 0; i + 1 < r.Count; i++)
                {
                    bool ax = r[i][1] == r[i + 1][1];
                    int d = ax ? Math.Abs(mk.Z - r[i][1]) + Math.Max(0, Math.Max(Math.Min(r[i][0], r[i + 1][0]) - mk.X, mk.X - Math.Max(r[i][0], r[i + 1][0])))
                               : Math.Abs(mk.X - r[i][0]) + Math.Max(0, Math.Max(Math.Min(r[i][1], r[i + 1][1]) - mk.Z, mk.Z - Math.Max(r[i][1], r[i + 1][1])));
                    if (d < bestD) { bestD = d; alongX = ax; }
                }
                int w = StreetWidth(F.Level.Grid, mk.X, mk.Z, alongX, P.Headroom);
                if (w != 16) bad.Add($"{mk.X},{mk.Z}: {w} m");
            }
            Assert.Greater(n, 0, "gate marks");
            Assert.AreEqual(0, bad.Count, "chokes not 16 m wide: " + string.Join("; ", bad));
        }

        // Slice M4 target: at most 3 side openings a leg, each 8 or 16 m. A side opening is a run along the leg where the open reach to one
        // side exceeds the street's own half width by more than 1 m (a hall row gap, a yard, a connector, the open zone).
        [Test, Ignore("M4: lane edits. Today the legs have gaps between every hall pair and open zones; M4 walls them to at most 3 openings of 8 or 16 m")]
        public void EveryLegHasAtMost3SideOpenings_Each8Or16m()
        {
            var r = FileRoute(); var g = F.Level.Grid; int worst = 0; var bad = new List<string>(); var widths = new SortedSet<int>();
            for (int i = 0; i + 1 < r.Count; i++)
            {
                int[] a = r[i], b = r[i + 1]; bool alongX = a[1] == b[1];
                int len = Math.Abs(b[0] - a[0]) + Math.Abs(b[1] - a[1]), sx = Math.Sign(b[0] - a[0]), sz = Math.Sign(b[1] - a[1]), count = 0;
                foreach (int side in new[] { 1, -1 })
                {
                    int run = 0;
                    for (int u = 0; u <= len; u++)
                    {
                        int x = a[0] + sx * u, z = a[1] + sz * u;
                        int reach = Reach(g, x, z, alongX ? 0 : side, alongX ? side : 0, P.Headroom, 80);
                        bool open = reach > 12 + 1 + 4;   // beyond the 24 m street's half width, the lane's own 4 m strip included
                        if (open) run++;
                        if ((!open || u == len) && run > 0) { count++; widths.Add(run); if (run != 8 && run != 16 && run > 2) bad.Add($"leg {i} side {side}: opening {run} m"); run = 0; }
                    }
                }
                worst = Math.Max(worst, count);
                if (count > 3) bad.Add($"leg {i}: {count} side openings");
            }
            Assert.AreEqual(0, bad.Count, $"most openings on a leg {worst}: " + string.Join("; ", bad));
        }

        // Slice M4 target: every pocket (a stop's plaza) is 40 x 40 m or less.
        [Test, Ignore("M4: lane edits. Today checkpoint 2's plaza is 64 x 40 and the others up to 64 x 40: M4 walls each to 40 x 40")]
        public void EveryStopPocketIs40By40OrLess()
        {
            var bad = new List<string>();
            for (int i = 1; i + 1 < F.Mission.Stops.Length; i++)
            {
                var pl = F.Mission.Stops[i].Plaza;
                if (pl.W > 40 || pl.D > 40) bad.Add($"{F.Mission.Stops[i].Name} {pl.W} x {pl.D}");
            }
            Assert.AreEqual(0, bad.Count, "pockets over 40 x 40: " + string.Join("; ", bad));
        }

        // Nothing standable in the 16 m band over the Convoy lane (a surface a mech can stand on above the floor: a 3 x 3 top with 4 m of air),
        // but the dock crane's deck, which stays over the truck (GDD-D195).
        [Test, Ignore("M4: lane edits. Today the furnace gate's bay roof (12 to 13 m) is standable over the truck: M4 teeth it so no mech stands on it")]
        public void NothingIsStandableOverTheLaneBand_ButTheDockCraneDeck()
        {
            var g = F.Level.Grid; var seen = new HashSet<int>(); var bad = new List<string>(); var ds = F.DeckSpot;
            Assert.IsNotNull(ds, "the dock's crane deck");
            foreach (var s in FileSamples())
                for (int z = s[1] - 8; z < s[1] + 8; z++)
                    for (int x = s[0] - 8; x < s[0] + 8; x++)
                    {
                        if (!seen.Add(z * g.W + x)) continue;
                        if (Math.Abs(x - ds[0]) <= P.DeckHalfX && Math.Abs(z - ds[2]) <= P.DeckHalfZ) continue;   // the one perch, over the truck
                        for (int y = 1; y < g.H - 5; y++)
                            if (Top(g, x, y, z) && g.Get(x - 1, y, z - 1) != 0 && g.Get(x + 1, y, z + 1) != 0 && g.Get(x - 1, y, z + 1) != 0 && g.Get(x + 1, y, z - 1) != 0 && Air(g, x, y, z, 4))
                            { if (bad.Count < 5) bad.Add($"{x},{y},{z}"); bad.Add(null); break; }
                    }
            int cells = bad.FindAll(b => b == null).Count; bad.RemoveAll(b => b == null);
            Assert.AreEqual(0, cells, $"{cells} lane band cells standable above the floor, first at {string.Join(" ", bad)}");
        }

        static bool Top(VoxelGrid g, int x, int y, int z) => g.Get(x, y, z) != 0 && g.Get(x, y + 1, z) == 0;
        static bool Air(VoxelGrid g, int x, int y, int z, int n) { for (int k = 1; k <= n; k++) for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) if (g.Get(x + dx, y + k, z + dz) != 0) return false; return true; }

        // The dock crane's deck stands over the truck spot (kr0, GDD-D195): the one standable thing over the lane.
        [Test]
        public void TheDockCraneDeckStandsOverTheTrucksDockSpot()
        {
            var ds = F.DeckSpot; var g = F.Level.Grid; var dock = F.Mission.Stops[F.Mission.Stops.Length - 1];
            Assert.IsNotNull(ds);
            Assert.AreEqual((dock.X, dock.Z), (ds[0], ds[2]), "over the dock's truck spot");
            Assert.AreEqual(P.DeckTop, ds[1]);
            for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++) Assert.IsTrue(Top(g, ds[0] + dx, 1 + ds[1] - 1, ds[2] + dz) || g.Get(ds[0] + dx, ds[1], ds[2] + dz) != 0, "deck cell " + dx + "," + dz);
        }

        // ---- hazards: pools and fall boxes stay off the lane band and every control ring (section 2; K3)

        // Today's hazard footprints are the chimney's fall, the crane container's drop, the slag spill's crust and every vat's and pit's spill square;
        // M5's ext "hazards" records (rect [x0, z0, x1, z1] or disc [x, z, r], a stop index "stop") join them when they exist.
        List<(string, Rect2)> HazardBoxes()
        {
            var o = new List<(string, Rect2)> { ("chimney fall", F.ChimneyFall), ("crane drop", P.CraneDrop), ("spill crust", P.SpillCrust) };
            foreach (var mk in F.Marks)
                if (mk.Kind == FoundryMarkKind.Vat || mk.Kind == FoundryMarkKind.Pit)
                { int s = (mk.Kind == FoundryMarkKind.Pit ? P.PitSize : P.VatSize) / 2 + P.VatSize; o.Add((mk.Kind + " spill", new Rect2(mk.X - s, mk.Z - s, mk.X + s, mk.Z + s))); }
            if (spec.Ext.TryGetValue("hazards", out var hz))
                foreach (var h in hz)
                {
                    var r = h.Arr("rect"); var d = h.Arr("disc"); string id = h.Str("id", "hazard");
                    if (r != null) o.Add((id, new Rect2(r[0], r[1], r[2], r[3])));
                    else if (d != null) o.Add((id, new Rect2(d[0] - d[2], d[1] - d[2], d[0] + d[2], d[1] + d[2])));
                }
            return o;
        }

        // The band is the 16 m convoy lane (ConvoyLaneW) about the file's route; the scripted crust and container sit in their own stops (F13's rule).
        [Test]
        public void EveryHazardPoolAndFallBoxIsOffTheLaneBand_ButTheTwoScriptedInTheirOwnStops()
        {
            int sp = Array.IndexOf(P.StopKinds, StopKind.SlagSpill);
            foreach (var (name, r) in HazardBoxes())
            {
                if (name == "crane drop" || name == "spill crust") continue;   // F13 holds them to their own stops
                foreach (var s in FileSamples())
                    Assert.IsFalse(r.Overlaps(new Rect2(s[0] - 8, s[1] - 8, s[0] + 8, s[1] + 8)), $"{name} {r} on the lane band at {s[0]},{s[1]}");
            }
            Assert.GreaterOrEqual(sp, 0);
        }

        [Test]
        public void EveryHazardPoolAndFallBoxIsOffEveryControlRing()
        {
            foreach (var (name, r) in HazardBoxes())
                foreach (var st in F.Mission.Stops)
                    for (int c = 0; c < st.Controls.Length; c++)
                    {
                        int cx = st.Controls[c][0], cz = st.Controls[c][2], rad = st.ControlR[c];
                        Assert.IsFalse(r.Overlaps(new Rect2(cx - rad, cz - rad, cx + rad, cz + rad)), $"{name} {r} on {st.Name}'s control ring at {cx},{cz} (r {rad})");
                    }
        }

        // ---- the walk from the insertion

        [Test]
        public void TheWalkFromTheInsertionReachesTheTerminalEveryStopEveryVaultRelayAndStrikeSite()
        {
            var lv = F.Level; var g = lv.Grid; var m = F.Mission;
            var seen = Walk(F, lv.Route[0]);
            foreach (var st in m.Stops) Assert.IsTrue(RaidGen.Reaches(g, seen, new[] { st.X, 0, st.Z }, 4), $"stop {st.Name}");
            Assert.IsTrue(RaidGen.Reaches(g, seen, lv.Extract, 4), "the terminal");
            foreach (var mk in lv.Marks)
                if (mk.Kind == MarkKind.Vault || mk.Kind == MarkKind.Relay)
                    Assert.IsTrue(RaidGen.Reaches(g, seen, new[] { mk.X, mk.Y, mk.Z }, 4), $"{mk.Kind} at {mk.X},{mk.Y},{mk.Z}");
            for (int i = 0; i < m.Strike.Length; i++) Assert.IsTrue(ReachesRect(g, seen, Interior(P, m, i)), $"Strike site {i + 1}");
        }

        // ---- ground pass facts the file keeps: wall trench cuts and loading docks (was FoundryGroundTests, pinned to generator seeds)

        [Test]
        public void EveryTrenchCutIsAnOpenTwoWideGapWithItsRimsAndEndsIntact()
        {
            var g = F.Level.Grid; var p = F.Profile; int runs = 0, open = 0;
            foreach (var t in F.Trenches)
            {
                runs++;
                Assert.GreaterOrEqual(t.A1 - t.A0, p.TrenchMin, "run length");
                foreach (var o in t.Open)
                {
                    open++;
                    Assert.IsTrue(o[1] - o[0] >= p.OpenLo && o[1] - o[0] <= p.OpenHi, $"open length {o[1] - o[0]}");
                    Assert.GreaterOrEqual(o[0], t.A0 + p.TrenchKeep, "the near end keep");
                    Assert.LessOrEqual(o[1], t.A1 - p.TrenchKeep, "the far end keep");
                    for (int a = o[0]; a < o[1]; a++)
                    {
                        for (int b = t.Line - 1; b <= t.Line; b++)
                        {
                            int x = t.AlongX ? a : b, z = t.AlongX ? b : a;
                            Assert.AreEqual(0, g.Get(x, 0, z), $"cut {x},{z} has no floor voxel");
                            Assert.AreEqual(0, g.Get(x, 1, z), $"cut {x},{z} open above");
                        }
                        foreach (int b in new[] { t.Line - 2, t.Line + 1 }) Assert.AreNotEqual(0, g.Get(t.AlongX ? a : b, 0, t.AlongX ? b : a), $"rim {a},{b}");
                    }
                }
                for (int k = 0; k < p.TrenchKeep; k++)
                    foreach (int a in new[] { t.A0 + k, t.A1 - 1 - k })
                        for (int b = t.Line - 1; b <= t.Line; b++) Assert.AreNotEqual(0, g.Get(t.AlongX ? a : b, 0, t.AlongX ? b : a), $"end keep {a}");
            }
            Assert.Greater(runs, 0, "trench runs"); Assert.Greater(open, 0, "open lengths");
        }

        [Test]
        public void EveryDockIsEightByFourByOneAgainstAHallFaceWithAFreeApron()
        {
            var g = F.Level.Grid; var p = F.Profile; var perHall = new Dictionary<int, int>();
            Assert.GreaterOrEqual(F.Docks.Count, p.DockMin, "docks");
            foreach (var d in F.Docks)
            {
                perHall[d.Hall] = perHall.TryGetValue(d.Hall, out int n) ? n + 1 : 1;
                Assert.AreEqual(p.DockW * p.DockD, d.Rect.W * d.Rect.D, $"dock {d.Rect}");
                for (int z = d.Rect.Z0; z < d.Rect.Z1; z++)
                    for (int x = d.Rect.X0; x < d.Rect.X1; x++)
                    {
                        Assert.AreNotEqual(0, g.Get(x, 1, z), $"dock {x},{z} solid at 1");
                        Assert.AreEqual(0, g.Get(x, 2, z), $"dock {x},{z} 1 m high");
                    }
                var hall = F.Halls[d.Hall];
                bool against = d.Face == FoundryGround.North ? d.Rect.Z0 == hall.Z1 : d.Face == FoundryGround.South ? d.Rect.Z1 == hall.Z0 : d.Face == FoundryGround.East ? d.Rect.X0 == hall.X1 : d.Rect.X1 == hall.X0;
                Assert.IsTrue(against, $"dock {d.Rect} against hall {hall} face {d.Face}");
                for (int z = d.Apron.Z0; z < d.Apron.Z1; z++)
                    for (int x = d.Apron.X0; x < d.Apron.X1; x++) { Assert.AreEqual(0, g.Get(x, 1, z), $"apron {x},{z}"); Assert.AreNotEqual(0, g.Get(x, 0, z), $"apron floor {x},{z}"); }
            }
            foreach (var kv in perHall) Assert.LessOrEqual(kv.Value, p.DockPerHall, $"hall {kv.Key}");
        }

        // ---- K14 on the file: no ground pocket a mech fits and a walker cannot reach near the kit pieces (slices E and G), housing or fillers

        const int WalkerNear = 4;

        [Test, Timeout(900000)]
        public void K14_NoGroundPocketAMechFitsAndAWalkerCannotReach_NearTheIndustryWorksOrHousing()
        {
            var g = F.Level.Grid; var p = F.Profile; var buf = FoundryGen.Walk(g, F.Level.Route[0], p.WalkClear, 2, p.MaxDrop, null); int W = g.W;
            var groups = new List<(string, List<Rect2>)>();
            var ind = new List<Rect2>(); foreach (var pc in F.Industry) if (pc.Solid && !pc.Skin) ind.Add(pc.Rect.Grow(8));
            var wk = new List<Rect2>(); foreach (var pc in F.Works) if (pc.Solid) wk.Add(pc.Rect.Grow(8));
            var hs = new List<Rect2>(); foreach (var h in F.Housing) hs.Add(h.Rect.Grow(8));
            var fl = new List<Rect2>(); foreach (var x in F.Fillers) fl.Add(x.Rect.Grow(8));
            groups.Add(("industry (slice E)", ind)); groups.Add(("works (slice G)", wk)); groups.Add(("housing", hs));
            var msg = new StringBuilder();
            foreach (var (name, near) in groups)
            {
                Assert.Greater(near.Count, 0, name + " pieces on the file");
                var pockets = Pockets(g, buf, near, p.WalkClear);
                string at = null; foreach (var c in pockets) { at = $"{c % W},{c / W}"; break; }
                if (pockets.Count > 0) msg.AppendLine($"{name}: {pockets.Count} walker-proof ground pocket cells (one at {at})");
            }
            Assert.AreEqual(0, msg.Length, msg.ToString());
        }

        // Fillers (fences, yard walls): the walker-proof pockets near them are the ones the file's floor plan leaves anyway, as without them (the
        // old rule's "no new pocket": the grid with every filler lifted out is the baseline).
        [Test, Timeout(900000)]
        public void K14_TheFillersMakeNoNewGroundPocketAMechFitsAndAWalkerCannotReach()
        {
            var f = F; var p = f.Profile; var g = f.Level.Grid; int W = g.W;
            var near = new List<Rect2>(); foreach (var x in f.Fillers) near.Add(x.Rect.Grow(8));
            var buf = FoundryGen.Walk(g, f.Level.Route[0], p.WalkClear, 2, p.MaxDrop, null);
            var after = Pockets(g, buf, near, p.WalkClear);
            var bare = AuthoredMap.Build(spec, new FoundryKitShapes(), DistrictProfile.FoundrySeed).Grid;
            foreach (var x in f.Fillers) bare.FillBox(x.Rect.X0, 1, x.Rect.Z0, x.Rect.X1, 1 + x.Height, x.Rect.Z1, 0);
            buf = FoundryGen.Walk(bare, f.Level.Route[0], p.WalkClear, 2, p.MaxDrop, null);
            var before = Pockets(bare, buf, near, p.WalkClear);
            int count = 0, ex = -1, ez = -1; foreach (var c in after) if (!before.Contains(c)) { count++; ex = c % W; ez = c / W; }
            Assert.AreEqual(0, count, $"{count} new pocket cells the fillers make (one at {ex},{ez}); {before.Count} stand without them");
        }

        static HashSet<int> Pockets(VoxelGrid g, bool[] walker, List<Rect2> near, int clear)
        {
            int W = g.W, D = g.D; var reach = new int[(W + 1) * (D + 1)];
            for (int z = 0; z < D; z++) for (int x = 0; x < W; x++) reach[(z + 1) * (W + 1) + x + 1] = (walker[g.Index(x, 1, z)] ? 1 : 0) + reach[z * (W + 1) + x + 1] + reach[(z + 1) * (W + 1) + x] - reach[z * (W + 1) + x];
            int Sum(int x0, int z0, int x1, int z1) { x0 = Math.Max(0, x0); z0 = Math.Max(0, z0); x1 = Math.Min(W, x1); z1 = Math.Min(D, z1); return reach[z1 * (W + 1) + x1] - reach[z0 * (W + 1) + x1] - reach[z1 * (W + 1) + x0] + reach[z0 * (W + 1) + x0]; }
            var o = new HashSet<int>();
            foreach (var r in near)
                for (int z = Math.Max(1, r.Z0); z < Math.Min(D - 1, r.Z1); z++)
                    for (int x = Math.Max(1, r.X0); x < Math.Min(W - 1, r.X1); x++)
                    {
                        if (g.Get(x, 0, z) == 0) continue;
                        bool stand = true;
                        for (int dz = -1; dz <= 1 && stand; dz++) for (int dx = -1; dx <= 1 && stand; dx++) for (int y = 1; y < clear; y++) if (g.Get(x + dx, y, z + dz) != 0) { stand = false; break; }
                        if (stand && Sum(x - WalkerNear, z - WalkerNear, x + WalkerNear + 1, z + WalkerNear + 1) == 0) o.Add(z * W + x);
                    }
            return o;
        }

        // The street reach of the walk: every cell of every street, plaza and key pad the walk from the insertion reaches (a street no mech can walk is a cut).
        [Test, Timeout(900000)]
        public void K14_EveryStreetPlazaAndKeyPadCellIsReachedByTheWalk()
        {
            var g = F.Level.Grid; var p = F.Profile; var seen = Walk(F, F.Level.Route[0]); var open = new List<Rect2>();
            foreach (var st in p.Streets) open.Add(st.Area);
            open.AddRange(p.StopPlaza); open.Add(p.InsertPad); open.Add(p.Depot); open.Add(p.Dock); open.Add(p.Pickup); open.Add(p.YardApron);
            int miss = 0; string first = null;
            foreach (var r in open)
                for (int z = r.Z0; z < r.Z1; z++)
                    for (int x = r.X0; x < r.X1; x++)
                    {
                        if (ConvoyLevel.Covers(F, x, z)) continue;   // the bay, dock walls, deck and cover stand in streets by design
                        if (g.Get(x, 1, z) != 0 || seen[g.Index(x, 1, z)]) continue;
                        // a free cell the walk missed: only a cell with room for a mech counts
                        if (FoundryGen.FreeSquare(g, x, z, p.WalkFoot, p.WalkClear)) { miss++; if (first == null) first = $"{x},{z}"; }
                    }
            Assert.AreEqual(0, miss, $"{miss} street cells with room for a mech that the walk from the insertion misses, first at {first}");
        }

        // ---- K rules of section 13 on the file's facts

        // K9: every housing block inside its rect, on the lattice, off the keep-outs and marks.
        [Test, Timeout(900000)]
        public void K9_EveryHousingBlockIsInsideItsRectOnTheLattice_AndOffEveryKeepOutAndMark()
        {
            var f = F; var p = f.Profile; var keep = FoundryStructure.HousingKeep(f);
            Assert.Greater(f.Housing.Count, 0, "housing");
            foreach (var h in f.Housing)
            {
                var r = h.Rect; string at = $"H{h.H} {r}";
                Assert.That(h.H, Is.InRange(1, 6), at);
                var home = h.H == 6 ? p.CanyonArea : p.HousingAt[h.H - 1];
                Assert.IsTrue(home.Contains(r.X0, r.Z0) && home.Contains(r.X1 - 1, r.Z1 - 1), $"{at} outside its rect");
                Assert.AreEqual((0, 0), (r.X0 % p.Lattice, r.X1 % p.Lattice), $"{at}: x off the {p.Lattice} m lattice");
                if (h.H != 6) Assert.AreEqual((0, 0), (r.Z0 % p.Lattice, r.Z1 % p.Lattice), $"{at}: z off the lattice (H6 takes its hall row's z)");
                foreach (var k in keep) Assert.IsFalse(k.Overlaps(r), $"{at} on the keep-out {k}");
                if (h.H != 6) foreach (var z in p.Zones) Assert.IsFalse(z.Area.Overlaps(r), $"{at} in the zone {z.Name}");
                else foreach (var hall in f.Halls) Assert.GreaterOrEqual(r.GapSq(hall), (long)p.CanyonLo * p.CanyonLo, $"{at}: a canyon off the hall {hall}");
                Assert.IsFalse(FoundryStructure.InBand(p, r), $"{at} in the 63-90 m band");
                foreach (var mk in f.Level.Marks) Assert.IsFalse(r.Grow(p.HousingMarkM).Contains(mk.X, mk.Z), $"{at} touches the mark {mk.Kind} {mk.X},{mk.Z}");
                CollectionAssert.DoesNotContain(f.Halls, r, $"{at} counted as a hall");
            }
        }

        // K5: same-kind housing within 32 m is never alike in both floors and mass colour.
        [Test]
        public void K5_SameKindHousingWithin32m_IsNeverAlikeInBothFloorsAndMassColour()
        {
            var hs = F.Housing; var alike = new StringBuilder(); int pairs = 0;
            for (int i = 0; i < hs.Count; i++)
                for (int j = i + 1; j < hs.Count; j++)
                {
                    if (hs[i].Kind != hs[j].Kind || hs[i].Rect.GapSq(hs[j].Rect) > (long)FoundryStructure.AlikeM * FoundryStructure.AlikeM) continue;
                    pairs++;
                    if (hs[i].Floors == hs[j].Floors && hs[i].Mass == hs[j].Mass) alike.Append($" {hs[i].Kind} H{hs[i].H} {hs[i].Rect} / H{hs[j].H} {hs[j].Rect};");
                }
            Assert.AreEqual(0, alike.Length, "housing alike in floors and mass within 32 m:" + alike);
            Assert.Greater(pairs, 0, "same-kind pairs within 32 m");
        }

        // K8: height caps (tenements 19, 22 or 25 m in H1 to H3, workshop blocks 16 m at most in H4 to H6) and the voxels stand that tall.
        [Test]
        public void K8_HousingKeepsItsCaps_AndTheVoxelsStandThatTall()
        {
            var f = F; var p = f.Profile; var g = f.Level.Grid;
            foreach (var h in f.Housing)
            {
                string at = $"H{h.H} {h.Rect} {h.Height} m"; bool ten = h.Kind == HousingKind.Tenement;
                Assert.AreEqual(h.H <= 3, ten, $"{at}: tenements in H1 to H3, workshop blocks in H4 to H6");
                if (h.H != 6)
                {
                    int bas = ten ? p.TenBase : p.ShopBase, top = ten ? p.TenTop : p.ShopTop;
                    Assert.LessOrEqual(h.Height, ten ? p.TenCap : p.ShopCap, at);
                    Assert.AreEqual(bas + h.Floors * p.HousingFloor + top, h.Height, $"{at}: base, floors of {p.HousingFloor} m, top band");
                    if (ten) CollectionAssert.Contains(new[] { 19, 22, 25 }, h.Height, $"{at}: a tenement is 19, 22 or 25 m");
                    else Assert.LessOrEqual(h.Height, 16, $"{at}: a workshop block is 16 m at most");
                }
                Assert.AreEqual(h.Height, FoundryStructure.TopM(g, h.Rect.X0, h.Rect.Z0), $"{at}: the voxels stand that tall");
            }
            foreach (var c in f.RoofCover)
                if (c.House >= 0 && f.Housing[c.House].Kind == HousingKind.Tenement) Assert.LessOrEqual(c.Y + c.Height, p.CoverRoofCap, $"tenement roof cover {c.Kind} over the cap");
        }

        // K7: the conveyor bridge is flush with the lower roof, the other end within a climb, underside 14 m, span 25 m, over no lane or plaza.
        [Test]
        public void K7_TheBridgeIsFlushWithTheLowerRoof_Underside14_Span25_OverNoLaneOrPlaza()
        {
            var f = F; var p = f.Profile; var b = f.Bridge; var g = f.Level.Grid;
            if (!b.Built) { Assert.Inconclusive("the file has no bridge"); return; }
            string at = $"bridge {b.Rect}"; Rect2 s = f.Halls[b.South], nh = f.Halls[b.North];
            Assert.AreEqual((p.BridgeW, p.BridgeT), (b.Rect.W, b.Top - b.Bottom), at);
            Assert.LessOrEqual(nh.Z0 - s.Z1, p.BridgeSpanMax, $"{at}: span");
            Assert.GreaterOrEqual(b.Bottom, p.BridgeUnder, $"{at}: underside");
            int hs = FoundryStructure.TopM(g, s.X0 + 1, s.Z1 - 1), hn = FoundryStructure.TopM(g, nh.X0 + 1, nh.Z0 + p.ToothD);
            Assert.AreEqual(Math.Min(hs, hn), b.Top, $"{at}: top flush with the lower roof");
            Assert.LessOrEqual(Math.Max(hs, hn + p.ToothH) - b.Top, p.RoofClimb, $"{at}: the other end within a climb");
            for (int z = b.Rect.Z0; z < b.Rect.Z1; z++)
                for (int x = b.Rect.X0; x < b.Rect.X1; x++)
                {
                    Assert.AreEqual(b.Top, FoundryStructure.TopM(g, x, z), $"{at}: deck at {x},{z}");
                    for (int y = 1; y <= b.Bottom; y++) Assert.AreEqual(0, g.Get(x, y, z), $"{at}: under the deck at {x},{y},{z}");
                }
            foreach (var l in FoundryStructure.LaneBand(p)) Assert.IsFalse(l.Overlaps(b.Rect), $"{at}: over the lane {l}");
            foreach (var pl in p.StopPlaza) Assert.IsFalse(pl.Overlaps(b.Rect), $"{at}: over the plaza {pl}");
            foreach (var st in p.Streets) Assert.IsFalse(st.Area.Overlaps(b.Rect), $"{at}: over the {st.Name}");
        }

        // K11: every cover piece the structure adds is voxels, solid through its whole box.
        [Test]
        public void K11_EveryCoverPieceIsVoxels()
        {
            var g = F.Level.Grid;
            foreach (var c in F.RoofCover) Solid(g, c.Rect, c.Y, c.Height, $"roof {c.Kind} {c.Rect}");
            foreach (var x in F.Fillers) Solid(g, x.Rect, 0, x.Height, $"{x.Kind} {x.Rect}");
            foreach (var h in F.Housing) Solid(g, h.Rect, 0, h.Height, $"H{h.H} {h.Rect}");
        }

        static void Solid(VoxelGrid g, Rect2 r, int y0, int h, string at)
        {
            for (int z = r.Z0; z < r.Z1; z++)
                for (int x = r.X0; x < r.X1; x++)
                    for (int y = y0 + 1; y <= y0 + h; y++)
                        if (g.Get(x, y, z) == 0) Assert.Fail($"{at}: empty at {x},{y},{z}");
        }

        // K12: roof cover keeps the 4 m ring and the 8 m mark ring; the shed stays flat.
        [Test]
        public void K12_RoofCoverKeepsThe4mRingAndThe8mMarkRing_TheShedStaysFlat()
        {
            var f = F; var p = f.Profile; var g = f.Level.Grid;
            foreach (var c in f.RoofCover)
            {
                string at = $"{c.Kind} {c.Rect}";
                var roof = c.Hall >= 0 ? f.Halls[c.Hall] : f.Housing[c.House].Rect;
                Assert.AreEqual(c.Kind == RoofPieceKind.FlueStack, c.Hall >= 0, $"{at}: flues on halls only");
                if (c.Kind == RoofPieceKind.Shack) Assert.AreEqual(HousingKind.Tenement, f.Housing[c.House].Kind, $"{at}: shacks on tenements only");
                var inner = roof.Grow(-p.CoverEdgeIn);
                Assert.IsTrue(inner.Contains(c.Rect.X0, c.Rect.Z0) && inner.Contains(c.Rect.X1 - 1, c.Rect.Z1 - 1), $"{at}: inside the {p.CoverEdgeIn} m ring of {roof}");
                Assert.IsFalse(c.Rect.Overlaps(f.Shed), $"{at} on the shed");
                foreach (var mk in f.Level.Marks) Assert.IsFalse(c.Rect.Grow(p.CoverMarkM).Contains(mk.X, mk.Z), $"{at}: within {p.CoverMarkM} m of {mk.Kind} {mk.X},{mk.Z}");
                foreach (var mk in f.Level.Marks) if (mk.Kind == MarkKind.Perch || mk.Kind == MarkKind.SniperSpot) Assert.IsFalse(c.Rect.Grow(p.CoverPerchM).Contains(mk.X, mk.Z), $"{at}: a launch pad {p.CoverPerchM} m from {mk.Kind} {mk.X},{mk.Z}");
                Assert.AreEqual(c.Y + c.Height, FoundryStructure.TopM(g, c.Rect.X0, c.Rect.Z0), $"{at}: stands on its roof");
            }
            int sh = FoundryStructure.TopM(g, f.Shed.X0, f.Shed.Z0);
            for (int z = f.Shed.Z0; z < f.Shed.Z1; z++) for (int x = f.Shed.X0; x < f.Shed.X1; x++) Assert.AreEqual(sh, FoundryStructure.TopM(g, x, z), $"the shed's roof at {x},{z}");
            foreach (var h in f.Halls) Assert.LessOrEqual(f.RoofCover.FindAll(c => c.Hall >= 0 && f.Halls[c.Hall].Equals(h)).Count, p.FluesHi, $"flues on {h}");
        }

        // ---- the kit pieces of slices E (industry) and G (war works) as the file carries them

        static readonly IndustryKind[] IndustryD =
        {
            IndustryKind.BridgeSpan, IndustryKind.HeightGate, IndustryKind.ValveCluster, IndustryKind.Gallery, IndustryKind.SlewingJib,
            IndustryKind.PortalJib, IndustryKind.YardGantryBridge, IndustryKind.BottleRack, IndustryKind.YardMast16, IndustryKind.YardMast20,
        };

        static readonly WorksKind[] WorksD =
        {
            WorksKind.AlcoveSpine, WorksKind.LineTrack, WorksKind.StandBraces, WorksKind.Fence, WorksKind.SidingTrack, WorksKind.Turnout,
            WorksKind.Runway, WorksKind.RunwayLoad, WorksKind.Beacon, WorksKind.GateLamp,
        };

        // Every solid piece's boxes are voxels in the grid (the file's last word on a cell is its own).
        [Test]
        public void EverySolidIndustryAndWorksBoxIsSolidInTheGrid()
        {
            var g = F.Level.Grid; int n = 0;
            foreach (var pc in F.Industry)
            {
                if (!pc.Solid || pc.Skin) continue;
                foreach (var b in pc.Boxes) for (int y = b[1]; y < b[4]; y++) for (int z = b[2]; z < b[5]; z++) for (int x = b[0]; x < b[3]; x++) { Assert.AreNotEqual(0, g.Get(x, 1 + y, z), $"{pc.Group} {pc.Kind} cell {x},{y},{z}"); n++; }
            }
            foreach (var pc in F.Works)
            {
                if (!pc.Solid) continue;
                foreach (var b in pc.Boxes) for (int y = b[1]; y < b[4]; y++) for (int z = b[2]; z < b[5]; z++) for (int x = b[0]; x < b[3]; x++) { Assert.AreNotEqual(0, g.Get(x, 1 + y, z), $"{pc.Group} {pc.Kind} cell {x},{y},{z}"); n++; }
            }
            Assert.Greater(n, 1000, "solid kit cells");
        }

        // The solid rule: S pieces are at 14 m or under and never over open ground (skins aside); D pieces are the view kinds, and over open ground they hang high.
        [Test]
        public void TheSolidRule_NoSolidKitCellOverOpenGround_DPartsAreTheViewOnlyKinds_AndHangHighOverOpenGround()
        {
            var p = F.Profile; var open = FoundryIndustry.Open(p);
            foreach (var pc in F.Industry)
            {
                bool d = Array.IndexOf(IndustryD, pc.Kind) >= 0;
                Assert.AreEqual(!d, pc.Solid, $"{pc.Group} {pc.Kind} is {(d ? "D" : "S")}");
                foreach (var b in pc.Boxes)
                {
                    var r = new Rect2(b[0], b[2], b[3], b[5]);
                    foreach (var o in open)
                    {
                        if (!o.Overlaps(r)) continue;
                        if (pc.Solid) Assert.IsTrue(pc.Skin, $"{pc.Group} {pc.Kind} S box {r} over open ground {o}");
                        else Assert.GreaterOrEqual(b[1], p.IndOverMin, $"{pc.Group} {pc.Kind} hangs under {p.IndOverMin} m over {o} (K10)");
                    }
                }
            }
            foreach (var pc in F.Works)
            {
                if (pc.Cut) continue;
                bool d = Array.IndexOf(WorksD, pc.Kind) >= 0;
                Assert.AreEqual(!d, pc.Solid, $"{pc.Group} {pc.Kind} is {(d ? "D" : "S")}");
                foreach (var b in pc.Boxes)
                {
                    var r = new Rect2(b[0], b[2], b[3], b[5]);
                    foreach (var o in open)
                    {
                        if (!o.Overlaps(r)) continue;
                        if (pc.Solid) Assert.Fail($"{pc.Group} {pc.Kind} S box {r} over open ground {o}");
                        else if (!FoundryWorks.Flush(pc.Kind)) Assert.GreaterOrEqual(b[1], p.IndOverMin, $"{pc.Group} {pc.Kind} hangs under {p.IndOverMin} m over {o}");
                    }
                }
            }
        }

        // Every D part that hangs from S voxels names holder cells that are solid in the grid (the view hides the part when one falls).
        [Test]
        public void EveryHangingDPartNamesSolidHolderCells()
        {
            var g = F.Level.Grid; int n = 0;
            foreach (var pc in F.Industry)
                foreach (var h in pc.Holders) { Assert.AreNotEqual(0, g.Get(h[0], 1 + h[1], h[2]), $"{pc.Group} {pc.Kind}: holder {h[0]},{h[1]},{h[2]}"); n++; }
            foreach (var pc in F.Works)
                foreach (var h in pc.Holders) { Assert.AreNotEqual(0, g.Get(h[0], 1 + h[1], h[2]), $"{pc.Group} {pc.Kind}: holder {h[0]},{h[1]},{h[2]}"); n++; }
            foreach (var k in new[] { IndustryKind.BridgeSpan, IndustryKind.Gallery, IndustryKind.SlewingJib, IndustryKind.PortalJib, IndustryKind.YardGantryBridge })
                Assert.IsTrue(F.Industry.Exists(pc => pc.Kind == k && pc.Holders.Count > 0), $"{k} has holders");
            foreach (var k in new[] { WorksKind.StandBraces, WorksKind.AlcoveSpine })
                foreach (var pc in F.Works) if (pc.Kind == k) Assert.Greater(pc.Holders.Count, 0, $"{k} has holders");
            Assert.Greater(n, 10, "holder cells checked");
        }

        // R1: the gas main ends in two housings, a cradle under every module, a bellows every R1BellowsEvery modules.
        [Test]
        public void R1_TheGasMainEndsInTwoHousings_ACradleUnderEveryModule_ABellowsEvery64m()
        {
            var p = F.Profile; var r1 = F.Industry.FindAll(pc => pc.Group == "R1");
            var hs = r1.FindAll(pc => pc.Kind == IndustryKind.EndHousing); Assert.AreEqual(2, hs.Count);
            Assert.AreEqual(p.R1X0, hs[0].Rect.X0); Assert.AreEqual(p.R1X1, hs[1].Rect.X1);
            var pipes = r1.FindAll(pc => pc.Kind == IndustryKind.GiantPipe || pc.Kind == IndustryKind.Bellows);
            Assert.AreEqual(pipes.Count, r1.FindAll(pc => pc.Kind == IndustryKind.Cradle).Count, "a cradle a module");
            Assert.AreEqual(pipes.Count / p.R1BellowsEvery, r1.FindAll(pc => pc.Kind == IndustryKind.Bellows).Count);
            Assert.AreEqual(hs[1].Rect.X0 - hs[0].Rect.X1, pipes.Count * p.R1Module, "the pipe joins both housings");
            foreach (var pc in pipes) Assert.AreEqual(6, pc.Top, "the pipe's walk is at 6 m");
            Assert.AreEqual(p.D, hs[0].Rect.Z1, "no strip behind the main at the map edge");
        }

        // C1: the pipe bridge's span crosses the north street at 14 m or more, its towers stand off the street and the lane band, its gates 16 to 32 m off.
        [Test]
        public void C1_ThePipeBridgeSpansTheNorthStreetAbove14m_TowersOffTheStreet_GatesOff16To32()
        {
            var p = F.Profile; var st = p.Streets[2].Area;
            var towers = F.Industry.FindAll(pc => pc.Kind == IndustryKind.BridgeTower);
            var span = F.Industry.Find(pc => pc.Kind == IndustryKind.BridgeSpan);
            Assert.IsNotNull(span, "the pipe bridge");
            Assert.AreEqual(2, towers.Count);
            Assert.IsTrue(span.Rect.Z0 < st.Z0 && span.Rect.Z1 > st.Z1, "the span crosses the street whole");
            Assert.AreEqual(towers[0].Rect.X0, towers[1].Rect.X0, "perpendicular: both towers on one x");
            Assert.GreaterOrEqual(span.Bottom, p.IndSolidMax);
            Assert.AreEqual(2, span.Holders.Count, "the span hangs from both towers");
            foreach (var t in towers)
            {
                Assert.IsFalse(t.Rect.Grow(3).Overlaps(st), $"tower {t.Rect} 4 m off the street");
                foreach (var lb in FoundryStructure.LaneBand(p)) Assert.IsFalse(lb.Grow(p.IndLaneM).Overlaps(t.Rect), $"tower {t.Rect} off the lane band + 4");
            }
            int cx = span.Rect.CX;
            foreach (var g in F.Industry.FindAll(pc => pc.Kind == IndustryKind.HeightGate))
            {
                int d = Math.Abs(g.Rect.X0 - cx);
                Assert.IsTrue(d >= p.C1GateLo && d <= p.C1GateHi, $"gate {d} m off the bridge");
                Assert.GreaterOrEqual(g.Bottom, p.IndSolidMax);
            }
        }

        // Every industry group and every works group the plan lists is on the file.
        [Test]
        public void EveryIndustryGroupAndWorksGroupIsOnTheFile()
        {
            var log = new StringBuilder();
            foreach (var g in new[] { "R1", "C1", "G1", "G2", "T1", "T2", "K1", "K2", "K3", "K4", "F1", "P" }) if (!F.Industry.Exists(pc => pc.Group == g)) log.AppendLine("no industry " + g);
            foreach (var g in new[] { "W1", "W2", "W3", "W4", "W5", "W9" }) if (!F.Works.Exists(pc => pc.Group == g)) log.AppendLine("no works " + g);
            if (!F.Works.Exists(pc => pc.Kind == WorksKind.AlcoveFrame)) log.AppendLine("no stage-1 frame");
            Assert.AreEqual(0, log.Length, log.ToString());
        }

        // Yards: rows of limbs and racks, at most WorksYardBMax east yards, each at most WorksYardChunkMax chunk cells (Bandwidth); a cradle is 7 m at most.
        [Test]
        public void EveryYardStaysUnderItsChunkCap_AndTheEastQuarterHasAtMostThreeYards()
        {
            var p = F.Profile; var yards = new Dictionary<string, List<WorksPiece>>();
            foreach (var pc in F.Works)
            {
                if (pc.Yard < 0) continue;
                string key = pc.Group + "/" + pc.Yard;
                if (!yards.TryGetValue(key, out var l)) yards[key] = l = new List<WorksPiece>();
                l.Add(pc);
            }
            int east = 0;
            foreach (var kv in yards)
            {
                Assert.LessOrEqual(FoundryWorks.Chunks(p, kv.Value).Count, p.WorksYardChunkMax, $"yard {kv.Key}");
                if (kv.Key.StartsWith("W2")) east++;
            }
            Assert.LessOrEqual(east, p.WorksYardBMax, "east yards");
            foreach (var pc in F.Works)
            {
                if (pc.Yard < 0) continue;
                Assert.IsTrue(pc.Kind == WorksKind.ThighCradle || pc.Kind == WorksKind.ShinCradle || pc.Kind == WorksKind.ForearmCradle || pc.Kind == WorksKind.PlateRack);
                Assert.LessOrEqual(pc.Top, 7, "a cradle top is 7 m at most");
            }
        }

        // W3: the alcove's mouth is open its whole width and height, the frame stands back from the quay gate plaza, its top at 14 m or less.
        [Test]
        public void W3_TheAlcoveMouthIsOpenItsWholeWidth_AndTheFrameStandsBackFromThePlaza()
        {
            var p = F.Profile; var g = F.Level.Grid;
            var cut = F.Works.Find(pc => pc.Cut); Assert.IsNotNull(cut, "the alcove");
            Assert.AreEqual((p.AlcoveW, p.AlcoveD), (cut.Rect.W, cut.Rect.D));
            for (int x = cut.Rect.X0; x < cut.Rect.X1; x++) for (int y = 1; y <= p.AlcoveH; y++) Assert.AreEqual(0, g.Get(x, y, cut.Rect.Z0), $"mouth cell {x},{y}");
            for (int x = cut.Rect.X0; x < cut.Rect.X1; x++) Assert.AreNotEqual(0, g.Get(x, 1 + p.AlcoveH, cut.Rect.Z0 + 1), "the alcove keeps its ceiling");
            var fr = F.Works.Find(pc => pc.Kind == WorksKind.AlcoveFrame);
            Assert.GreaterOrEqual(fr.Rect.Z0, p.StopPlaza[8].Z1 + 8, "the frame 8 m back from the quay gate plaza");
            Assert.LessOrEqual(fr.Top, p.IndSolidMax);
            Assert.IsTrue(cut.Rect.Contains(fr.Rect.X0, fr.Rect.Z0) && cut.Rect.Contains(fr.Rect.X1 - 1, fr.Rect.Z1 - 1), "the frame stands in the alcove");
        }

        // W4: the stand's decks at 8 and 16 m are voxels, nothing solid above 16 (braces are view), wrecks 6 m at most.
        [Test]
        public void W4_TheStandHasDecksAt8And16Only_BracesAbove_WrecksAtMost6m()
        {
            var p = F.Profile;
            var st = F.Works.Find(pc => pc.Kind == WorksKind.TestStand);
            Assert.AreEqual(16, st.Top);
            var tops = new HashSet<int>(); foreach (var b in st.Boxes) if (b[3] - b[0] > 2) tops.Add(b[4]);
            CollectionAssert.AreEquivalent(new[] { 8, 16 }, tops, "two decks");
            var br = F.Works.Find(pc => pc.Kind == WorksKind.StandBraces);
            Assert.IsFalse(br.Solid); Assert.GreaterOrEqual(br.Bottom, 16);
            var wr = F.Works.FindAll(pc => pc.Kind == WorksKind.WreckTarget);
            Assert.IsTrue(wr.Count >= p.WreckLo && wr.Count <= p.WreckHi, $"{wr.Count} wrecks");
            foreach (var w in wr) Assert.LessOrEqual(w.Top, 6);
            foreach (var pc in F.Works) if (pc.Group == "W4" && pc.Solid) Assert.IsTrue(p.TestYard.Contains(pc.Rect.X0, pc.Rect.Z0) && p.TestYard.Contains(pc.Rect.X1 - 1, pc.Rect.Z1 - 1), $"{pc.Kind} in the test yard");
        }

        // W5: two tank cars and two flatcars between two buffer stops, the turnout reaching the spur's rail band.
        [Test]
        public void W5_TheSidingIsTwoTankCarsAndTwoFlatcarsBetweenBufferStops_JoinedToTheSpur()
        {
            var p = F.Profile; var w5 = F.Works.FindAll(pc => pc.Group == "W5" && pc.Solid);
            var kinds = new List<WorksKind>(); foreach (var pc in w5) kinds.Add(pc.Kind);
            CollectionAssert.AreEqual(new[] { WorksKind.BufferStop, WorksKind.TankCar, WorksKind.TankCar, WorksKind.FlatcarThigh, WorksKind.TorsoCar, WorksKind.BufferStop }, kinds);
            for (int i = 1; i < w5.Count; i++) Assert.Greater(w5[i].Rect.X0, w5[i - 1].Rect.X1 - 1, "in order along the track");
            var to = F.Works.Find(pc => pc.Kind == WorksKind.Turnout);
            bool joins = false; foreach (var rb in FoundryGen.RailBand(p)) if (rb.Overlaps(to.Rect.Grow(1))) joins = true;
            Assert.IsTrue(joins, "the turnout reaches the spur");
            foreach (var pc in w5) Assert.LessOrEqual(pc.Top, p.IndSolidMax);
        }

        // W6: the runway crosses the dock at 30 m or more, the load hangs at 16 m or more and never over the dock or the lane band.
        [Test]
        public void W6_TheRunwayCrossesTheDockAt30_TheLoadHangsAt16OrMoreOffTheDockAndLane()
        {
            var p = F.Profile;
            var rw = F.Works.Find(pc => pc.Kind == WorksKind.Runway);
            if (rw == null) { Assert.IsNull(F.Works.Find(pc => pc.Kind == WorksKind.RunwayLoad), "no runway, no load"); return; }   // the file's second east hall is not built
            Assert.IsTrue(rw.Rect.Z0 < p.Dock.Z0 && rw.Rect.Z1 >= p.Dock.Z1, "the runway spans the dock");
            Assert.GreaterOrEqual(rw.Bottom, p.RunwayY);
            Assert.AreEqual(4, rw.Holders.Count, "two legs and the hall wall");
            var ld = F.Works.Find(pc => pc.Kind == WorksKind.RunwayLoad);
            Assert.GreaterOrEqual(ld.Bottom, p.RunwayLoadY);
            Assert.IsFalse(ld.Rect.Overlaps(p.Dock));
            foreach (var r in FoundryStructure.LaneBand(p)) Assert.IsFalse(ld.Rect.Overlaps(r), "the load never hangs over the lane");
        }

    }
}
