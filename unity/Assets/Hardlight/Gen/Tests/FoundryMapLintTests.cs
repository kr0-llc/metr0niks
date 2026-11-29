using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Hardlight.Gen.Maps;

namespace Hardlight.Gen.Tests
{
    // Slice M3 of design/plans/2026-11-23-foundry-authored-map.md: map lint. The Foundry is one file, Resources/Maps/foundry.json; these are
    // the generator's rule tests (F2 to F15 and the K rules of design/city-planning.md s12 and s13) and the plan's section 2 rules, run on
    // AuthoredMap.Build of that file: no generator, no seed sweep. One rule per test. Slice M4 (design/plans/2026-11-23-foundry-m4-lane-edits.md,
    // the Convoy lane) walled the lane: 24 m streets, 16 m chokes, at most 3 side openings a leg, 40 x 40 pockets, nothing standable over
    // the band now hold, with its L11 to L17 and the city-planner's rail rules R1 to R6 (feedback/synthetic/city-planner/2026-11-23-m4-walled-spur.md).
    // The lane's walls, openings, chokes and pockets are the plan's data in M4Lane below; the rules measure them on the grid.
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
            Assert.AreEqual((211, 30, 64, 64), (p.BarricadeAt, p.BarricadeClear, p.TrainLen, p.ShuntClear));   // M4b: the barricade in the pinch at x 320 (was 143, x 388)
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
                            if (M4Lane.InFixture(x, z)) continue;          // slice M4: the chokes' and gates' posts stand in the street by design (L2)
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

        // R1 (city-planner, 2026-11-23; was "crossed twice"): the spur ends at its buffer in the O3 pocket, so each branch crosses it exactly
        // once, on the run at the rail crossing, with the train there.
        [Test]
        public void F3_TheSpurIsCrossedOnceTheTrainAtTheRun()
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
                Assert.AreEqual(1, cross.Count, "spur crossings");
                int rail = Array.IndexOf(p.StopKinds, StopKind.RailCrossing);
                Assert.AreEqual(p.TruckAt[rail][1], cross[0][1], "the crossing is the run at the rail crossing");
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
                            if (M4Lane.StubBackWall.Contains(x, z)) continue;   // slice M4: B's old road through the stub is the stub pocket's back wall (D4); the truck takes A only (GDD-D183)
                            if (M4Lane.InPinchBlock(x, z)) continue;            // slice M4b: the one named exception, the 10 m pinch (its own test holds the 8 m truck band clear through it)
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
                Assert.AreEqual((320, 116), (b[0], b[2]), "in the pinch (slice M4b; was the architect's x 388)");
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
            // slice M4: the chokes' posts in a plaza, and the furnace bay's east wall and the run's wall stub beside it (the plaza runs to x 236 to hold the crane's container)
            foreach (var r in M4Lane.Fixtures()) if (r.Overlaps(p.StopPlaza[stop])) o.Add(r);
            if (k == StopKind.CraneGate) { o.Add(new Rect2(230, 42, 232, 54)); o.Add(new Rect2(232, 52, 236, 54)); o.Add(M4Lane.Catwalk); o.Add(M4Lane.CatwalkPlank); }   // M4b: the flank catwalk 8 m up; city-planner 2026-11-23: the plank from the bay roof down to it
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

        // The spur starts at the edge and ends at its buffer (R2); every street end meets another street, a plaza, a key spot, a back street
        // or the map edge, and never a wall: an end met only past it needs that cell open (R6).
        [Test]
        public void F12_EveryLineEndMeetsSomething()
        {
            var p = P; var rail = p.Rail; int[] a = rail[0];
            Assert.IsTrue(a[0] == 0 || a[1] == 0 || a[0] == p.L || a[1] == p.D, "the spur's west end is at the edge");
            var g = F.Level.Grid;
            var meet = new List<Rect2> { p.InsertPad, p.Depot, p.Dock, p.QuayBerth, p.Pickup, p.YardApron };   // 1b: the avenue and dock road end on the quay berth
            meet.AddRange(M4Lane.BackStreets);                                                                  // slice M4: the west road ends on the gallery apron
            meet.AddRange(p.StopPlaza);
            for (int i = 0; i < p.Streets.Length; i++)
            {
                var s = p.Streets[i]; var r = s.Area;
                var ends = s.AlongX ? new[] { new[] { r.X0, r.CZ, -1, 0 }, new[] { r.X1 - 1, r.CZ, 1, 0 } } : new[] { new[] { r.CX, r.Z0, 0, -1 }, new[] { r.CX, r.Z1 - 1, 0, 1 } };
                foreach (var e in ends)
                {
                    int bx = e[0] + e[2], bz = e[1] + e[3];
                    bool ok = bx < 0 || bz < 0 || bx >= p.L || bz >= p.D, past = false;
                    for (int j = 0; j < p.Streets.Length; j++) if (j != i) { ok |= p.Streets[j].Area.Contains(e[0], e[1]); past |= p.Streets[j].Area.Contains(bx, bz); }
                    foreach (var mr in meet) { ok |= mr.Contains(e[0], e[1]); past |= mr.Contains(bx, bz); }
                    bool open = !(bx >= 0 && bz >= 0 && bx < p.L && bz < p.D) || g.Get(bx, 1, bz) == 0;
                    ok |= past && open;                                                                                 // R6: a wall past the end is no meeting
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

        // Undercity thread 2026-11-23: a guard posted beyond the 40 m gunfire hearing range from a site's support never wakes to the charge's
        // shots; every Strike site posts one within HearPostR of its support (site 0: 176,64, about 29 m from the support at 173,93).
        const float HearPostR = 40f;
        [Test]
        public void EveryStrikeSite_PostsAGuardWithinHearingOfItsSupport()
        {
            var m = F.Mission;
            for (int i = 0; i < m.Strike.Length; i++)
            {
                var s = m.Strike[i]; float best = float.MaxValue;
                foreach (var q in s.Posts) best = Math.Min(best, (float)Math.Sqrt((q[0] - s.Support[0]) * (q[0] - s.Support[0]) + (q[2] - s.Support[2]) * (q[2] - s.Support[2])));
                Assert.LessOrEqual(best, HearPostR, $"site {i}: the nearest post is {best:0} m from its support at {s.Support[0]},{s.Support[2]}");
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
                    if (Array.IndexOf(M4Lane.SkippedStops, i) >= 0)
                    {
                        // slice M4: a skipped stop's posts (no garrison there, MissionTune.ConvoySkip) stand in its street strip, on open floor:
                        // a 24 m street has no room for a post's 7 m square off the 16 m band
                        foreach (var q in m.Stops[i].Posts)
                        {
                            Assert.IsTrue(m.Stops[i].Plaza.Contains(q[0], q[2]), $"seed {seed} {m.Stops[i].Name} post inside");
                            Assert.IsTrue(FoundryGen.FreeSquare(g, q[0], q[2], 0, p.PostClear), $"seed {seed} {m.Stops[i].Name} post on open floor");
                        }
                        continue;
                    }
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
            int spots = lv.Marks.FindAll(m => m.Kind == MarkKind.Relay || m.Kind == MarkKind.Vault || m.Kind == MarkKind.Camera).Count;   // M7b: the map's relays come last (SpotMarks)
            int std = lv.Marks.Count - all.Count - spots;
            Assert.GreaterOrEqual(std, 3);
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i]; var b = lv.Marks[std + i];   // (the relays follow these)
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

        // L1 (slice M4): every lane street 24 m wall to wall, sampled every 4 m off the fillets and plazas. A side whose reach runs past the
        // wall band (more than 18 m) is a side opening (L5 checks those); in a cover niche the side is 16 m (the street 28 m there).
        [Test]
        public void EveryLaneStreetIs24mWallToWall()
        {
            int over = 0, n = 0, max = 0; string first = ""; var g = F.Level.Grid;
            foreach (var s in LaneStreetSamples())
            {
                if (M4Lane.InStopBayLine(s.x, s.z, s.alongX)) continue;
                n++; int w = 1;
                foreach (int side in new[] { 1, -1 })
                {
                    int dx = s.alongX ? 0 : side, dz = s.alongX ? side : 0;
                    int r = Reach(g, s.x, s.z, dx, dz, P.Headroom, 80);
                    int half = side > 0 ? 11 : 12;                                                           // the centre cell is the low half's first
                    if (r > M4Lane.OpenReach) r = half;                                                      // an opening: L5's
                    else if (r <= 16 && M4Lane.InNiche(s.x + dx * 14, s.z + dz * 14)) r = Math.Min(r, half);   // a cover niche
                    w += r;
                }
                if (w > 24) { over++; max = Math.Max(max, w); if (over <= 8) first += $" {s.x},{s.z} is {w} m;"; }
            }
            Assert.Greater(n, 100, "street samples");
            Assert.AreEqual(0, over, $"{over} of {n} street samples wider than 24 m (widest {max} m):{first}");
        }

        // L2 (slice M4): every choke is a 16 m gate: the open cells between its two posts, both posts solid to 8 m.
        [Test]
        public void EveryChokeGateIs16m()
        {
            var g = F.Level.Grid; var bad = new List<string>();
            foreach (var c in M4Lane.Chokes)
            {
                bool acrossZ = c.A.Z1 <= c.B.Z0;   // the posts stand either side along z (the street runs along x), else along x
                int along = acrossZ ? c.A.CX : c.A.CZ, lo = acrossZ ? c.A.Z1 : c.A.X1, hi = acrossZ ? c.B.Z0 : c.B.X0, open = 0;
                for (int u = lo; u < hi; u++) { int x = acrossZ ? along : u, z = acrossZ ? u : along; if (g.Get(x, 0, z) != 0 && g.Get(x, 1, z) == 0 && g.Get(x, 7, z) == 0) open++; }
                foreach (var r in new[] { c.A, c.B })
                    for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) for (int y = 1; y <= 7; y++) if (g.Get(x, y, z) == 0) { bad.Add($"{c.Id} post open at {x},{y},{z}"); goto next; }
                next:
                if (open != 16 || hi - lo != 16) bad.Add($"{c.Id}: {open} m open of {hi - lo}");
            }
            Assert.AreEqual(0, bad.Count, "chokes: " + string.Join("; ", bad));
        }

        // L5 (slice M4): at most 3 side openings a leg (stop to stop), each 8 or 16 m. Measured: along every lane street (off the fillets,
        // plazas and stop bays) a side whose open reach runs past the wall band is an opening; each run must be one of the plan's openings,
        // whose wall gap is 8 or 16 m of open cells with wall at both ends.
        [Test]
        public void EveryLegHasAtMost3SideOpenings_Each8Or16m()
        {
            var g = F.Level.Grid; var bad = new List<string>(); var r = FileRoute();
            for (int i = 0; i + 1 < r.Count; i++)
            {
                int[] a = r[i], b = r[i + 1]; bool alongX = a[1] == b[1];
                int len = Math.Abs(b[0] - a[0]) + Math.Abs(b[1] - a[1]), sx = Math.Sign(b[0] - a[0]), sz = Math.Sign(b[1] - a[1]);
                for (int u = P.FilletR; u <= len - P.FilletR; u++)
                {
                    int x = a[0] + sx * u, z = a[1] + sz * u; bool inPlaza = false;
                    foreach (var st in F.Mission.Stops) inPlaza |= st.Plaza.Contains(x, z);
                    if (inPlaza || M4Lane.InStopBayLine(x, z, alongX)) continue;
                    foreach (int side in new[] { 1, -1 })
                    {
                        int dx = alongX ? 0 : side, dz = alongX ? side : 0;
                        if (Reach(g, x, z, dx, dz, P.Headroom, 80) <= M4Lane.OpenReach) continue;
                        int wx = x + dx * 13, wz = z + dz * 13; bool known = false;   // the wall band's cell on this side
                        foreach (var o in M4Lane.Openings) known |= o.Gap.Grow(1).Contains(wx, wz);
                        if (!known) { bad.Add($"undeclared opening at {wx},{wz}"); break; }
                    }
                    if (bad.Count > 6) break;
                }
            }
            for (int leg = 0; leg + 1 < P.StopKinds.Length; leg++)
            {
                int c = 0; foreach (var o in M4Lane.Openings) if (o.Leg == leg) c++;
                if (c > 3) bad.Add($"leg {leg}: {c} openings");
            }
            foreach (var o in M4Lane.Openings)
            {
                var q = o.Gap; bool alongX = q.W > q.D; int w = alongX ? q.W : q.D, open = 0;
                for (int z = q.Z0; z < q.Z1; z++) for (int x = q.X0; x < q.X1; x++) if (g.Get(x, 0, z) != 0 && g.Get(x, 1, z) == 0 && g.Get(x, 6, z) == 0) open++;
                if (w != 8 && w != 16) bad.Add($"{o.Id} is {w} m");
                if (open != q.W * q.D) bad.Add($"{o.Id}: {q.W * q.D - open} cells shut");
                // a wall or a post at each end (within 4 m across the gap's line: O2's ends are the rail crossing's posts, between two stop bays)
                bool End(int ex, int ez) { for (int k = -4; k <= 4; k++) if (g.Get(alongX ? ex : ex + k, 1, alongX ? ez + k : ez) != 0) return true; return false; }
                if (!End(alongX ? q.X0 - 1 : q.CX, alongX ? q.CZ : q.Z0 - 1) || !End(alongX ? q.X1 : q.CX, alongX ? q.CZ : q.Z1)) bad.Add($"{o.Id}: no wall at both ends");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // L8 (slice M4): every spawn pocket is 40 x 40 m or less and walled all round but for its opening(s): the cells just outside its rect
        // are solid at 1 to 6 m except in its opening's gap. (Back streets, the gallery apron, west stub, east lane and alcove strip, are not pockets.)
        [Test]
        public void EveryPocketIs40By40OrLess_AndWalledButForItsOpening()
        {
            var g = F.Level.Grid; var bad = new List<string>();
            foreach (var pk in M4Lane.Pockets)
            {
                var r = pk.Area;
                if (r.W > 40 || r.D > 40) bad.Add($"{pk.Id} {r.W} x {r.D}");
                var ring = r.Grow(1);
                for (int z = ring.Z0; z < ring.Z1; z++)
                    for (int x = ring.X0; x < ring.X1; x++)
                    {
                        if (r.Contains(x, z) || ((x == ring.X0 || x == ring.X1 - 1) && (z == ring.Z0 || z == ring.Z1 - 1))) continue;   // inside, or a corner (no 4-way way out)
                        bool gap = false; foreach (var o in M4Lane.Openings) if (o.Pocket == pk.Id) gap |= o.Gap.Contains(x, z);
                        if (gap) continue;
                        bool wall = true; for (int y = 1; y <= 6 && wall; y++) wall = g.Get(x, y, z) != 0;
                        if (!wall) { bad.Add($"{pk.Id} open at {x},{z}"); goto nextPocket; }
                    }
                nextPocket:;
            }
            Assert.AreEqual(0, bad.Count, "pockets: " + string.Join("; ", bad));
        }

        // Nothing standable in the 16 m band over the Convoy lane (a surface a mech can stand on above the floor: a 3 x 3 top with 4 m of air),
        // but the dock crane's deck, which stays over the truck (GDD-D195).
        // L3: the furnace bay's roof is toothed (2 m teeth at a 4 m pitch, slice M4) so no 3 x 3 top is left over the truck.
        [Test]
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
        // M4's ext "hazards" records (rects x0, z0, x1, z1 each, or a disc x, z, r) join them.
        List<(string, Rect2)> HazardBoxes()
        {
            var o = new List<(string, Rect2)> { ("chimney fall", F.ChimneyFall), ("crane drop", P.CraneDrop), ("spill crust", P.SpillCrust) };
            foreach (var mk in F.Marks)
                if (mk.Kind == FoundryMarkKind.Vat || mk.Kind == FoundryMarkKind.Pit)
                { int s = (mk.Kind == FoundryMarkKind.Pit ? P.PitSize : P.VatSize) / 2 + P.VatSize; o.Add((mk.Kind + " spill", new Rect2(mk.X - s, mk.Z - s, mk.X + s, mk.Z + s))); }
            foreach (var h in FoundryMapMissions.Hazards(spec))
            {
                for (int i = 0; i + 3 < h.Rects.Length; i += 4) o.Add((h.Id, new Rect2(h.Rects[i], h.Rects[i + 1], h.Rects[i + 2], h.Rects[i + 3])));
                if (h.Disc != null) o.Add((h.Id, new Rect2(h.Disc[0] - h.Disc[2], h.Disc[1] - h.Disc[2], h.Disc[0] + h.Disc[2], h.Disc[1] + h.Disc[2])));
                if (h.Kind == "sweep") o.Add((h.Id, FoundryMapMissions.SweepBox(h)));   // M4b: the swept circle's box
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
                {
                    bool jet = mk.Kind == MarkKind.Relay && RelaySites.KindOf(mk) == RelayKind.Roof && RelaySites.HasJet(mk, out int jx, out int jy, out int jz) && RaidGen.Reaches(g, seen, new[] { jx, jy, jz }, 4);   // a Roof relay: one jet from a walked cell (GDD-D197)
                    Assert.IsTrue(jet || RaidGen.Reaches(g, seen, new[] { mk.X, mk.Y, mk.Z }, 4), $"{mk.Kind} at {mk.X},{mk.Y},{mk.Z}");
                }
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
                pockets.RemoveWhere(c => M4Lane.InNiche(c % W, c / W));   // slice M4: behind a lane cover block, in its niche, a mech hides by design (GDD-D183's cover; the niche makes room for it)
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

        // W5: two tank cars and two flatcars between two buffer stops, the turnout reaching the quay yard track (R3: the spur ends in the O3 pocket since slice M4).
        [Test]
        public void W5_TheSidingIsTwoTankCarsAndTwoFlatcarsBetweenBufferStops_JoinedToTheQuayTrack()
        {
            var p = F.Profile; var w5 = F.Works.FindAll(pc => pc.Group == "W5" && pc.Solid);
            var kinds = new List<WorksKind>(); foreach (var pc in w5) kinds.Add(pc.Kind);
            CollectionAssert.AreEqual(new[] { WorksKind.BufferStop, WorksKind.TankCar, WorksKind.TankCar, WorksKind.FlatcarThigh, WorksKind.TorsoCar, WorksKind.BufferStop }, kinds);
            for (int i = 1; i < w5.Count; i++) Assert.Greater(w5[i].Rect.X0, w5[i - 1].Rect.X1 - 1, "in order along the track");
            var to = F.Works.Find(pc => pc.Kind == WorksKind.Turnout);
            Assert.IsTrue(p.QuayTrack.Overlaps(to.Rect.Grow(1)), "the turnout reaches the quay track");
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


        // ================= slice M4: the Convoy lane (design/plans/2026-11-23-foundry-m4-lane-edits.md) and the city-planner's rail ruling

        // The plan's lane as data (sections 3 to 8): what the walls leave open and what stands in the street on purpose. The rules above and
        // below measure each item on the grid; moving a wall in foundry.json means moving its line here.
        internal static class M4Lane
        {
            public struct Choke { public string Id; public Rect2 A, B; public int Beat; public bool Before; }
            public struct Opening { public string Id; public Rect2 Gap; public int Leg; public string Door, Pocket; }
            public struct Pocket { public string Id; public Rect2 Area; }

            // An open reach past this from the centreline (the 12 m half street and a 4 m niche) is a side opening.
            public const int OpenReach = 16;
            // GDD-D183's skipped stops (MissionTune.ConvoySkip: plate store, refuel, slag spill, quay gate): no garrison, posts in the street strip.
            public static readonly int[] SkippedStops = { 5, 6, 7, 8 };
            // Beat: the stop index the choke follows (C4: the barricade, which it stands before).
            public static readonly Choke[] Chokes =
            {
                new Choke { Id = "C1", A = new Rect2(168, 48, 184, 58), B = new Rect2(168, 74, 184, 78), Beat = 1 },     // the scale house is the south post
                new Choke { Id = "C2", A = new Rect2(218, 54, 222, 58), B = new Rect2(218, 74, 222, 78), Beat = 2 },
                new Choke { Id = "C3a", A = new Rect2(338, 54, 342, 58), B = new Rect2(338, 74, 342, 78), Beat = 3 },
                new Choke { Id = "C3b", A = new Rect2(358, 54, 362, 58), B = new Rect2(358, 74, 362, 78), Beat = 3 },
                new Choke { Id = "C4", A = new Rect2(404, 88, 408, 92), B = new Rect2(424, 88, 428, 92), Beat = -2 },   // the spine gate; since M4b the barricade's choke is the pinch
                new Choke { Id = "C5", A = new Rect2(188, 136, 192, 140), B = new Rect2(208, 136, 212, 140), Beat = 4 },   // the plan's z 132-136, x 209-213 left 17 m and stood in P3's band (L14)
                new Choke { Id = "C6", A = new Rect2(276, 293, 280, 297), B = new Rect2(276, 313, 280, 317), Beat = 5 },
                new Choke { Id = "C7", A = new Rect2(404, 250, 408, 254), B = new Rect2(424, 250, 428, 254), Beat = 7 },
                new Choke { Id = "C8", A = new Rect2(484, 172, 488, 176), B = new Rect2(484, 192, 488, 196), Beat = 8 },
            };
            // The gaps in the lane walls (the wall's own cells), the leg (stop to stop) each opens on, its door and what lies behind it.
            public static readonly Opening[] Openings =
            {
                new Opening { Id = "O1", Gap = new Rect2(222, 78, 238, 80), Leg = 2, Door = "D1", Pocket = "gallery apron" },
                new Opening { Id = "O2", Gap = new Rect2(342, 52, 358, 54), Leg = 3, Door = null, Pocket = "spur south" },   // the train's path: no door
                new Opening { Id = "O3", Gap = new Rect2(342, 78, 358, 80), Leg = 3, Door = "D2", Pocket = "spur" },
                new Opening { Id = "O4", Gap = new Rect2(258, 102, 266, 104), Leg = 3, Door = "D3", Pocket = "A1" },
                new Opening { Id = "O5", Gap = new Rect2(184, 108, 188, 124), Leg = 4, Door = "D4", Pocket = "stub" },
                new Opening { Id = "O6", Gap = new Rect2(186, 236, 188, 244), Leg = 4, Door = "D5", Pocket = "alley" },
                new Opening { Id = "O7", Gap = new Rect2(184, 297, 188, 313), Leg = 4, Door = "D6", Pocket = "west stub" },
                new Opening { Id = "O8", Gap = new Rect2(256, 317, 272, 319), Leg = 5, Door = "D7", Pocket = "plate" },
                new Opening { Id = "O10", Gap = new Rect2(264, 291, 272, 293), Leg = 5, Door = "D8", Pocket = "S5" },
                new Opening { Id = "O9", Gap = new Rect2(376, 317, 392, 319), Leg = 6, Door = "D9", Pocket = "east lane" },
                new Opening { Id = "O11", Gap = new Rect2(428, 226, 430, 242), Leg = 7, Door = "D10", Pocket = "margin" },
                new Opening { Id = "O12", Gap = new Rect2(460, 196, 476, 198), Leg = 7, Door = "D11", Pocket = "alcove" },
            };
            public static readonly Pocket[] Pockets =
            {
                new Pocket { Id = "spur", Area = new Rect2(342, 80, 358, 102) }, new Pocket { Id = "A1", Area = new Rect2(252, 80, 288, 102) },
                new Pocket { Id = "stub", Area = new Rect2(148, 104, 184, 128) }, new Pocket { Id = "alley", Area = new Rect2(148, 226, 186, 254) },
                new Pocket { Id = "plate", Area = new Rect2(248, 319, 288, 357) }, new Pocket { Id = "S5", Area = new Rect2(260, 271, 285, 291) },
                new Pocket { Id = "margin", Area = new Rect2(430, 210, 444, 250) },
            };
            // Back streets: open ground behind an opening that meets a real street (gallery apron: the west road; west stub; alcove strip).
            public static readonly Rect2[] BackStreets = { new Rect2(118, 80, 250, 102), new Rect2(118, 293, 188, 317), new Rect2(432, 198, 508, 206) };
            // Stop bays (lint exceptions: neither an opening nor a pocket): weigh-gate, furnace, rail crossing, the signal box ring, checkpoint 2.
            public static readonly Rect2[] StopBays = { new Rect2(128, 40, 168, 54), new Rect2(190, 40, 230, 54), new Rect2(326, 40, 342, 54), new Rect2(358, 38, 378, 54), new Rect2(213, 128, 252, 140) };
            // The recess behind each lane cover block (the wall steps out 4 m for 16 m, plan section 1).
            public static readonly Rect2[] Niches =
            {
                new Rect2(180, 78, 196, 82), new Rect2(280, 48, 296, 54), new Rect2(234, 98, 250, 104), new Rect2(282, 128, 298, 132),   // M4b: m490 moved to m516
                new Rect2(380, 78, 392, 82), new Rect2(362, 98, 378, 104), new Rect2(184, 270, 188, 282),                                 // M4b: m310, m436, m766
                new Rect2(182, 138, 188, 154), new Rect2(212, 208, 216, 224), new Rect2(228, 317, 246, 321), new Rect2(308, 287, 324, 293),
                new Rect2(368, 287, 384, 293), new Rect2(398, 258, 404, 274), new Rect2(442, 196, 458, 200),
            };
            // B's old road ran west through the stub: the stub pocket's back wall now stands on it.
            public static readonly Rect2 StubBackWall = new Rect2(146, 102, 148, 130);
            // Slice M4b (the Convoy thread's playtest ask, kr0's go): the one pinch, 10 m (z 111 to 121) for 40 m of the avenue, the barricade in
            // it; its two blocks; and the furnace bay's flank catwalk (a deck 8 m up over the stop bay's south wall).
            public static readonly Rect2 PinchOpen = new Rect2(300, 111, 340, 121);
            public static readonly Rect2[] PinchBlocks = { new Rect2(300, 104, 340, 111), new Rect2(300, 121, 340, 128) };
            public static readonly Rect2 Catwalk = new Rect2(190, 40, 230, 44);
            public static readonly Rect2 CatwalkPlank = new Rect2(206, 44, 210, 54);   // city-planner 2026-11-23 edit 3: bay roof to the catwalk relay, top 12
            public const int CatwalkY = 8;
            public static bool InPinchBlock(int x, int z) { foreach (var r in PinchBlocks) if (r.Contains(x, z)) return true; return false; }

            public static IEnumerable<Rect2> Fixtures()
            {
                foreach (var c in Chokes) { yield return c.A; yield return c.B; }
                foreach (var r in PinchBlocks) yield return r;
                yield return new Rect2(184, 104, 188, 108); yield return new Rect2(184, 124, 188, 128);   // O5's posts
                yield return new Rect2(184, 293, 188, 297); yield return new Rect2(184, 313, 188, 317);   // O7's posts
                yield return new Rect2(372, 317, 376, 319); yield return new Rect2(392, 317, 396, 319);   // O9's posts
            }
            public static bool InFixture(int x, int z) { foreach (var r in Fixtures()) if (r.Contains(x, z)) return true; return false; }
            public static bool InNiche(int x, int z)
            {
                foreach (var r in Niches)
                {
                    // the niche and the 8 m in front of it, up to the cover block's back (the mech's hiding place)
                    if (r.Grow(0).Contains(x, z)) return true;
                    bool alongX = r.W > r.D; var front = alongX ? new Rect2(r.X0, r.Z0 - 8, r.X1, r.Z1 + 8) : new Rect2(r.X0 - 8, r.Z0, r.X1 + 8, r.Z1);
                    if (front.Contains(x, z)) return true;
                }
                return false;
            }
            // A sample whose cross line runs into a stop bay (the line at the sample, either side, within 20 m).
            public static bool InStopBayLine(int x, int z, bool alongX)
            {
                foreach (var b in StopBays)
                    if (alongX ? x >= b.X0 && x < b.X1 && Math.Abs(b.CZ - z) <= 26 : z >= b.Z0 && z < b.Z1 && Math.Abs(b.CX - x) <= 26) return true;
                return false;
            }
        }

        // The filleted arc of (x, z): its nearest point on the file's route polyline, then FloatArc (the polyline less the fillets passed).
        double ArcOf(int x, int z)
        {
            var r = FileRoute().ToArray(); double best = double.MaxValue; int bx = 0, bz = 0;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                int x0 = Math.Min(r[i][0], r[i + 1][0]), x1 = Math.Max(r[i][0], r[i + 1][0]), z0 = Math.Min(r[i][1], r[i + 1][1]), z1 = Math.Max(r[i][1], r[i + 1][1]);
                int px = Math.Max(x0, Math.Min(x1, x)), pz = Math.Max(z0, Math.Min(z1, z)); double d = Sq(px - x) + Sq(pz - z);
                if (d < best) { best = d; bx = px; bz = pz; }
            }
            return FloatArc(r, P.FilletR, bx, bz);
        }

        // A voxel sight line: every 0.25 m from a to b, no solid cell (grid row 1 + y) but within skip m of b (the prop the latch is on).
        static bool Los(VoxelGrid g, double ax, double ay, double az, double bx, double by, double bz, double skip)
        {
            double dx = bx - ax, dy = by - ay, dz = bz - az, len = Math.Sqrt(dx * dx + dy * dy + dz * dz); int n = (int)(len / 0.25);
            for (int k = 1; k < n; k++)
            {
                double t = (double)k / n, x = ax + dx * t, y = ay + dy * t, z = az + dz * t;
                if (Math.Sqrt(Sq(x - bx) + Sq(y - by) + Sq(z - bz)) < skip) break;
                if (g.Get((int)Math.Floor(x), 1 + (int)Math.Floor(y), (int)Math.Floor(z)) != 0) return false;
            }
            return true;
        }

        // L11 (K5): a 16 m choke within 0 to 40 m past each beat (stop arcs on the filleted route). The barricade's choke is the 10 m pinch
        // it stands in (slice M4b, M4b_ThePinch...); C4 is the spine gate with no beat of its own.
        [Test]
        public void L11_EveryBeatHasA16mChokeWithin40mPastIt()
        {
            var m = F.Mission; var bad = new List<string>();
            foreach (var c in M4Lane.Chokes)
            {
                bool acrossZ = c.A.Z1 <= c.B.Z0;
                double a0 = acrossZ ? ArcOf(c.A.X0, (c.A.Z1 + c.B.Z0) / 2) : ArcOf((c.A.X1 + c.B.X0) / 2, c.A.Z0);
                double a1 = acrossZ ? ArcOf(c.A.X1, (c.A.Z1 + c.B.Z0) / 2) : ArcOf((c.A.X1 + c.B.X0) / 2, c.A.Z1);
                double near = Math.Min(a0, a1), far = Math.Max(a0, a1);
                if (c.Beat == -2) continue;                                                                       // a gate with no beat
                if (c.Before) { double gap = m.BarricadeArc - far; if (gap < 0 || gap > 45) bad.Add($"{c.Id} {gap:0} m before the barricade"); }
                else { double gap = near - m.Stops[c.Beat].Arc; if (gap < 0 || gap > 40) bad.Add($"{c.Id} {gap:0} m past {m.Stops[c.Beat].Name}"); }
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // L12: one door per opening (O2, the train's, has none), on a free floor cell, its mouth all walkable floor, its routeM within 2 m of
        // the filleted arc of its opening.
        [Test]
        public void L12_EveryOpeningHasItsDoor_OnFreeFloor_WithAWalkableMouth_AtItsArc()
        {
            var g = F.Level.Grid; var p = P; var doors = FoundryMapMissions.Doors(spec); var bad = new List<string>();
            Assert.AreEqual(M4Lane.Openings.Length - 1, doors.Count, "doors");
            foreach (var o in M4Lane.Openings)
            {
                var ds = doors.FindAll(d => d.Id == o.Door);
                if (o.Door == null) { Assert.AreEqual(0, ds.Count); continue; }
                if (ds.Count != 1) { bad.Add($"{o.Id}: {ds.Count} doors {o.Door}"); continue; }
                var d = ds[0];
                bool free = g.Get(d.Pos[0], 0, d.Pos[2]) != 0; for (int y = 1; y <= p.WalkClear && free; y++) free = g.Get(d.Pos[0], y, d.Pos[2]) == 0;
                if (!free) bad.Add($"{d.Id} pos {d.Pos[0]},{d.Pos[2]} not free");
                for (int z = d.Mouth[1]; z < d.Mouth[3]; z++)
                    for (int x = d.Mouth[0]; x < d.Mouth[2]; x++)
                    {
                        bool ok = g.Get(x, 0, z) != 0; for (int y = 1; y <= p.WalkClear && ok; y++) ok = g.Get(x, y, z) == 0;
                        if (!ok) { bad.Add($"{d.Id} mouth cell {x},{z} shut"); goto nextDoor; }
                    }
                double arc = ArcOf(o.Gap.CX, o.Gap.CZ);
                if (Math.Abs(arc - d.RouteM) > 2) bad.Add($"{d.Id} routeM {d.RouteM} vs {o.Id} at {arc:0}");
                nextDoor:;
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // L13: every hazard a pour or a drop whose trigger a pilot in the lane band sees (from 4 m up); a drop's door exists and its rubble
        // seals that door's way to its opening (a walker's walk); a drop with no door seals no door.
        [Test, Timeout(900000)]
        public void L13_EveryHazardTriggerIsSeenFromTheLane_AndADropSealsOnlyItsDoor()
        {
            var g = F.Level.Grid; var p = P; var hz = FoundryMapMissions.Hazards(spec); var doors = FoundryMapMissions.Doors(spec); var bad = new List<string>();
            Assert.AreEqual(9, hz.Count, "H1, H2a, H2b, H3, H4, H5, H6, and M4b's H7 (the furnace bay's slag spout) and H8 (the gantry's sweep)");
            var lane = FileSamples();
            foreach (var h in hz)
            {
                if (h.Kind != "pour" && h.Kind != "drop" && h.Kind != "sweep") bad.Add($"{h.Id} kind {h.Kind}");
                bool seen = ShotStands(g, h.Trigger, lane, 70).Count > 0;
                if (!seen) bad.Add($"{h.Id} trigger not shootable from the lane (muzzle height, through voxels, into its 3 m box)");
                if (h.Kind != "drop") continue;
                var sealedDoors = new List<string>();
                foreach (var d in doors)
                {
                    var o = Array.Find(M4Lane.Openings, q => q.Door == d.Id);
                    var fresh = Fresh().GetEnumerator(); fresh.MoveNext(); var fg = fresh.Current.Level.Grid;
                    if (h.Blocks != null) for (int i = 0; i + 5 < h.Blocks.Length; i += 6) fg.FillBox(h.Blocks[i], 1 + h.Blocks[i + 1], h.Blocks[i + 2], h.Blocks[i + 0] + h.Blocks[i + 3], 1 + h.Blocks[i + 1] + h.Blocks[i + 4], h.Blocks[i + 2] + h.Blocks[i + 5], Ink.Rust);
                    if (!o.Gap.Grow(48).Contains(h.Rects[0], h.Rects[1])) continue;   // only the doors near the drop
                    var seenW = FoundryGen.Walk(fg, new[] { (d.Mouth[0] + d.Mouth[2]) / 2, 0, (d.Mouth[1] + d.Mouth[3]) / 2 }, p.WalkClear, 2, p.MaxDrop, null);
                    if (!ReachesRect(fg, seenW, o.Gap)) sealedDoors.Add(d.Id);
                }
                string want = h.Door ?? ""; string got = string.Join(",", sealedDoors);
                if (got != want) bad.Add($"{h.Id} seals [{got}], wants [{want}]");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // A real shot at a hazard trigger, as RaidCombat.Muzzle and RaidConvoyHazards.segBox see it (2026-11-24: L13 used to cast from 4.5 m to the
        // voxel's centre and stop 1.5 m short of it, from any lane point 100 m round, so a lamp on top of a pillar behind the lane wall passed while a
        // pilot's minigun hit the wall; and it read the grid one voxel up (1 + floor(y)) while the sim's Raycast and the trigger box use the grid's own y,
        // so a box half inside a pillar's top passed). The muzzle: feet + EyeHeight (7 x MechScale 0.65) - 1.2 x 0.65 up, 4 x 0.65 forward and 2.8 x 0.65 right of
        // a mech facing the aim; the target: the trigger's 3 m box centred on the record (TX = x - 1.5 ...) padded 0.3 m. Aim points: the box's centre
        // and its four side and top/bottom middles. A stand is a lane sample within `range` m, 0 or +-3 or +-6 m across the lane (beside the truck).
        // Returns the stands (x, z) that put at least one shot into the box before a voxel stops it.
        static List<int[]> ShotStands(VoxelGrid g, int[] trigger, List<int[]> lane, double range)
        {
            const double S = 0.65, MuzzleUp = 7 * S - 1.2 * S, Fwd = 4 * S, Side = 2.8 * S, Half = 1.5 + 0.3;
            double cx = trigger[0], cy = trigger[1], cz = trigger[2];
            var aims = new[] { (0.0, 0.0, 0.0), (1.2, 0.0, 0.0), (-1.2, 0.0, 0.0), (0.0, 0.0, 1.2), (0.0, 0.0, -1.2), (0.0, 1.2, 0.0), (0.0, -1.2, 0.0) };
            var o = new List<int[]>();
            foreach (var s in lane)
                for (int off = -6; off <= 6; off += 3)
                    foreach (var (ox, oz) in new[] { (off, 0), (0, off) })
                    {
                        if (off == 0 && oz != 0) continue;
                        double fx = s[0] + ox + 0.5, fz = s[1] + oz + 0.5;
                        if (Sq(fx - cx) + Sq(fz - cz) > range * range) continue;
                        if (g.Get((int)Math.Floor(fx), 0, (int)Math.Floor(fz)) == 0 || g.Get((int)Math.Floor(fx), 1, (int)Math.Floor(fz)) != 0) continue;   // floor under, air at the feet
                        bool hit = false;
                        foreach (var (ax, ay, az) in aims)
                        {
                            double tx = cx + ax, ty = cy + ay, tz = cz + az, hx = tx - fx, hz = tz - fz, hl = Math.Sqrt(hx * hx + hz * hz);
                            if (hl < 1e-6) continue;
                            double ux = hx / hl, uz = hz / hl;
                            double mx = fx + ux * Fwd - uz * Side, my = 1 + MuzzleUp, mz = fz + uz * Fwd + ux * Side;   // feet on the street's top (grid y 1)
                            double dx = tx - mx, dy = ty - my, dz = tz - mz, len = Math.Sqrt(dx * dx + dy * dy + dz * dz); int n = (int)(len / 0.1) + 1;
                            for (int k = 1; k <= n; k++)
                            {
                                double t = (double)k / n, x = mx + dx * t, y = my + dy * t, z = mz + dz * t;
                                if (Math.Abs(x - cx) <= Half && Math.Abs(y - cy) <= Half && Math.Abs(z - cz) <= Half) { hit = true; break; }
                                if (g.Get((int)Math.Floor(x), (int)Math.Floor(y), (int)Math.Floor(z)) != 0) break;   // the sim's frame: VoxelGrid.Raycast reads Get(x, floor(y), z)
                            }
                            if (hit) break;
                        }
                        if (hit) o.Add(new[] { s[0] + ox, s[1] + oz });
                    }
            return o;
        }

        // Report: per hazard, how many lane stands within 70 m put a shot into its trigger box, and the nearest one.
        [Test, Timeout(900000)]
        public void L13b_HazardTriggerShotReport()
        {
            var g = F.Level.Grid; var lane = FileSamples(); var sb = new StringBuilder();
            foreach (var h in FoundryMapMissions.Hazards(spec))
            {
                var st = ShotStands(g, h.Trigger, lane, 70);
                int[] near = null; double nd = 1e9;
                foreach (var p in st) { double d = Math.Sqrt(Sq(p[0] - h.Trigger[0]) + Sq(p[1] - h.Trigger[2])); if (d < nd) { nd = d; near = p; } }
                sb.AppendLine($"{h.Id} trigger {h.Trigger[0]},{h.Trigger[1]},{h.Trigger[2]}: {st.Count} stands" + (near != null ? $", nearest {near[0]},{near[1]} at {nd:0} m" : ""));
            }
            TestContext.Out.WriteLine(sb.ToString());
        }

        // H5 (Convoy thread, 2026-11-24): its lamp is shot from the lane beside the truck at z 280 to 310 on the x 200 leg, where a pilot stands
        // when door D6's second walker comes out.
        [Test]
        public void L13c_H5sLampIsShotFromTheLaneByTheRejoin()
        {
            var g = F.Level.Grid; var h = FoundryMapMissions.Hazards(spec).Find(q => q.Id == "H5");
            var leg = new List<int[]>(); for (int z = 280; z <= 310; z += 2) leg.Add(new[] { 200, z });
            var st = ShotStands(g, h.Trigger, leg, 70);
            Assert.GreaterOrEqual(st.Count, 6, "H5's lamp shot from the lane at z 280 to 310: " + string.Join(" ", st.ConvertAll(p => p[0] + "," + p[1])));
        }

        // L14: the inner-corner chamfers: no voxel 1 to LaneClearH m up within 8 m of the filleted path at any of the six fillets.
        [Test]
        public void L14_EveryFilletKeepsItsBandClear()
        {
            var g = F.Level.Grid; var r = FileRoute(); int R = P.FilletR, h = P.ConvoyLaneW / 2, n = 0; var bad = new List<string>();
            for (int i = 1; i + 1 < r.Count; i++)
            {
                int d1x = Math.Sign(r[i][0] - r[i - 1][0]), d1z = Math.Sign(r[i][1] - r[i - 1][1]), d2x = Math.Sign(r[i + 1][0] - r[i][0]), d2z = Math.Sign(r[i + 1][1] - r[i][1]);
                double cx = r[i][0] - d1x * R + d2x * R, cz = r[i][1] - d1z * R + d2z * R; n++;
                for (int z = (int)cz - R - h - 1; z <= cz + R + h + 1; z++)
                    for (int x = (int)cx - R - h - 1; x <= cx + R + h + 1; x++)
                    {
                        double px = x + 0.5 - cx, pz = z + 0.5 - cz, dist = Math.Sqrt(px * px + pz * pz);
                        if (dist < R - h || dist > R + h) continue;
                        if (-(px * d2x + pz * d2z) < 0 || px * d1x + pz * d1z < 0) continue;   // the quarter the arc sweeps
                        for (int y = 1; y <= P.LaneClearH; y++) if (g.Get(x, y, z) != 0) { bad.Add($"fillet {i} at {x},{y},{z}"); break; }
                    }
            }
            Assert.AreEqual(6, n, "fillets");
            Assert.AreEqual(0, bad.Count, $"{bad.Count} cells: " + string.Join("; ", bad.GetRange(0, Math.Min(6, bad.Count))));
        }

        // L15: the route, the stop spots and their arcs are 1b's (the profile's, within 2 m), and the filleted route is ConvoyLenLo to ConvoyLenHi.
        [Test]
        public void L15_TheRouteStopsAndArcsAre1bs_AndTheLengthIsInRange()
        {
            var m = F.Mission;
            Assert.That(m.ConvoyLen, Is.InRange(P.ConvoyLenLo, P.ConvoyLenHi));
            for (int i = 0; i < m.Stops.Length; i++)
            {
                Assert.LessOrEqual(Math.Abs(m.Stops[i].X - P.TruckAt[i][0]) + Math.Abs(m.Stops[i].Z - P.TruckAt[i][1]), 2, m.Stops[i].Name);
                Assert.AreEqual(TableArc[i], m.Stops[i].Arc, 2, m.Stops[i].Name + " arc");
            }
        }

        // L16: the checkpoint 2 sniper keeps its sight line to the ring (1b): over the canyon's 3 m low wall, north of the H3 stack.
        [Test]
        public void L16_TheCheckpointSniperSeesTheRing()
        {
            var g = F.Level.Grid; var m = F.Mission; var st = m.Stops[Array.IndexOf(P.StopKinds, StopKind.Checkpoint)];
            var sn = F.Marks.Find(k => k.Kind == FoundryMarkKind.SniperSpot && k.Ref == 0);
            Assert.IsTrue(Los(g, sn.X + 0.5, sn.Y + 1.5, sn.Z + 0.5, st.Controls[0][0] + 0.5, 2.5, st.Controls[0][2] + 0.5, 0), $"sniper {sn.X},{sn.Y},{sn.Z} to the ring");
        }

        // L17 (the spawn picker): every door's mouth is reached by a walker's walk from the insertion (no door opens into a sealed dead space).
        [Test, Timeout(900000)]
        public void L17_EveryDoorsMouthIsReachedByTheWalkFromTheInsertion()
        {
            var g = F.Level.Grid; var p = P; var seen = FoundryGen.Walk(g, F.Level.Route[0], p.WalkClear, 2, p.MaxDrop, null); var bad = new List<string>();
            foreach (var d in FoundryMapMissions.Doors(spec))
                if (!ReachesRect(g, seen, new Rect2(d.Mouth[0], d.Mouth[1], d.Mouth[2], d.Mouth[3]))) bad.Add(d.Id);
            Assert.AreEqual(0, bad.Count, "doors whose mouth the walk misses: " + string.Join(", ", bad));
        }

        // Coordinator 2026-11-23: spawnAhead falls back to route points without doors, so the route's filleted centreline is open floor with
        // LaneClearH of air at every half metre (the straights between the tangent points and the six arcs).
        [Test]
        public void TheFilletedCentrelineIsOpenEverywhere()
        {
            var g = F.Level.Grid; var r = FileRoute(); int R = P.FilletR; var bad = new List<string>(); int n = 0;
            void Probe(double x, double z)
            {
                int cx = (int)Math.Floor(x), cz = (int)Math.Floor(z); n++;
                bool ok = g.Get(cx, 0, cz) != 0; for (int y = 1; y <= P.LaneClearH && ok; y++) ok = g.Get(cx, y, cz) == 0;
                if (!ok && bad.Count < 6) bad.Add($"{cx},{cz}");
            }
            for (int i = 0; i + 1 < r.Count; i++)
            {
                int dx = Math.Sign(r[i + 1][0] - r[i][0]), dz = Math.Sign(r[i + 1][1] - r[i][1]), len = Math.Abs(r[i + 1][0] - r[i][0]) + Math.Abs(r[i + 1][1] - r[i][1]);
                int a = i == 0 ? 0 : R, b = i + 2 == r.Count ? len : len - R;
                for (double u = a; u <= b; u += 0.5) Probe(r[i][0] + dx * u + 0.5 * (1 - Math.Abs(dx)) * 0, r[i][1] + dz * u);
                if (i + 2 < r.Count)
                {
                    int ex = Math.Sign(r[i + 2][0] - r[i + 1][0]), ez = Math.Sign(r[i + 2][1] - r[i + 1][1]);
                    double cx = r[i + 1][0] - dx * R + ex * R, cz = r[i + 1][1] - dz * R + ez * R;
                    for (int k = 0; k <= 76; k++)
                    {
                        double t = k * Math.PI / 2 / 76, ux = -ex * Math.Cos(t) + dx * Math.Sin(t), uz = -ez * Math.Cos(t) + dz * Math.Sin(t);
                        Probe(cx + R * ux, cz + R * uz);
                    }
                }
            }
            Assert.Greater(n, 2000);
            Assert.AreEqual(0, bad.Count, "centreline shut at " + string.Join("; ", bad));
        }

        // Coordinator 2026-11-23: the Warden lands at GDD-D116's staged marker 30 m from the terminal (HlWarden.LandFrom, mirrored) and walks
        // inside the clear disc: the disc holds the landing ring and its stomp (HlWarden.LandStompR 16), and no prim of the file (walls, set
        // pieces) stands in it.
        [Test]
        public void TheUplinkDiscHoldsTheWardensLandingRing_AndNoWallStandsInIt()
        {
            const int LandFrom = 30, LandStompR = 16;
            var p = P; int r = p.ExtractR + p.DiscMargin, tx = p.T[0], tz = p.T[1];
            Assert.GreaterOrEqual(r, LandFrom + LandStompR, "the disc holds the staged marker's stomp");
            foreach (var q in spec.Prims)
            {
                if (q.Y + q.H <= 0) continue;   // floor paint
                int nx = Math.Max(q.X, Math.Min(tx, q.X + q.W - 1)), nz = Math.Max(q.Z, Math.Min(tz, q.Z + q.D - 1));
                Assert.Greater(Sq(nx - tx) + Sq(nz - tz), (double)r * r, $"prim {q.Ink} {q.X},{q.Y},{q.Z} in the Uplink disc");
            }
        }

        // ---- R2 to R5 (city-planner ruling 2026-11-23, feedback/synthetic/city-planner/2026-11-23-m4-walled-spur.md)

        bool RailPaint(int x, int z) => F.Level.Grid.Get(x, 0, z) == Ink.Rail;
        static bool SolidBox(VoxelGrid g, Rect2 r, int h) { for (int z = r.Z0; z < r.Z1; z++) for (int x = r.X0; x < r.X1; x++) for (int y = 1; y <= h; y++) if (g.Get(x, y, z) == 0) return false; return true; }

        // R2: the spur ends at (350, 98) in its buffer stop (16 x 2, 2 m tall); no rail paint past it on the old north leg or the old east leg.
        [Test]
        public void R2_TheSpurEndsInItsBufferStop_AndNoPaintRunsPastIt()
        {
            var p = P; var last = p.Rail[p.Rail.Length - 1]; var g = F.Level.Grid;
            CollectionAssert.AreEqual(new[] { 350, 98 }, last, "the spur's end");
            var buf = p.RailBuffers[0];
            Assert.IsTrue(buf.Grow(2).Contains(last[0], last[1]), "the buffer at the spur's end");
            Assert.IsTrue(SolidBox(g, buf, p.RailBufferH), "the spur's buffer stop is solid, 2 m tall");
            for (int z = 101; z < p.D; z++) for (int x = 342; x < 358; x++) Assert.IsFalse(RailPaint(x, z), $"spur paint at {x},{z}");
            for (int z = 152; z < 168; z++) for (int x = 350; x < 508; x++) Assert.IsFalse(RailPaint(x, z), $"east leg paint at {x},{z}");
        }

        // R3: the quay yard track: rail paint along it and a buffer stop at each end.
        [Test]
        public void R3_TheQuayYardTrackHasABufferStopAtEachEnd()
        {
            var p = P; var q = p.QuayTrack; var g = F.Level.Grid; int paint = 0;
            for (int z = q.Z0; z < q.Z1; z++) for (int x = q.X0; x < q.X1; x++) if (RailPaint(x, z)) paint++;
            Assert.Greater(paint, 2 * (q.W - 4), "two rails along the track");
            Assert.IsTrue(q.Contains(p.RailBuffers[1].X0, p.RailBuffers[1].Z0) && p.RailBuffers[1].X0 == q.X0, "the west buffer at x 508");
            Assert.IsTrue(q.Contains(p.RailBuffers[2].X1 - 1, p.RailBuffers[2].Z0) && p.RailBuffers[2].X1 == q.X1, "the east buffer at x 536");
            for (int b = 1; b <= 2; b++) Assert.IsTrue(SolidBox(g, p.RailBuffers[b], p.RailBufferH), $"buffer {b} solid");
        }

        // R4: every rail-paint cell lies in the spur's band or the quay track, and every band end is the edge or a buffer stop (2 m).
        [Test]
        public void R4_EveryRailEndIsABufferOrTheEdge_AndNoPaintStraysOffTheBands()
        {
            var p = P; var g = F.Level.Grid; var bands = FoundryGen.RailBand(p); bands.Add(p.QuayTrack); int stray = 0; string first = null;
            for (int z = 0; z < p.D; z++)
                for (int x = 0; x < p.L; x++)
                    if (RailPaint(x, z) && !bands.Exists(b => b.Contains(x, z))) { stray++; if (first == null) first = $"{x},{z}"; }
            Assert.AreEqual(0, stray, $"rail paint off the bands, first at {first}");
            var ends = new List<int[]> { p.Rail[0], p.Rail[p.Rail.Length - 1], new[] { p.QuayTrack.X0, p.QuayTrack.CZ }, new[] { p.QuayTrack.X1 - 1, p.QuayTrack.CZ } };
            foreach (var e in ends)
            {
                bool edge = e[0] <= 0 || e[1] <= 0 || e[0] >= p.L - 1 || e[1] >= p.D - 1, buffer = false;
                foreach (var b in p.RailBuffers) buffer |= b.Grow(2).Contains(e[0], e[1]);
                Assert.IsTrue(edge || buffer, $"rail end {e[0]},{e[1]} is a buffer or the edge");
            }
        }

        // R5: no wall, post, prop or building stands on rail paint, but the buffer stops (the train and rail cars are the sim's and the view's).
        [Test]
        public void R5_NothingStandsOnRailPaint_ButTheBufferStops()
        {
            var p = P; var g = F.Level.Grid; var bad = new List<string>();
            for (int z = 0; z < p.D; z++)
                for (int x = 0; x < p.L; x++)
                {
                    if (!RailPaint(x, z) || Array.Exists(p.RailBuffers, b => b.Contains(x, z))) continue;
                    for (int y = 1; y < g.H; y++) if (g.Get(x, y, z) != 0) { if (bad.Count < 6) bad.Add($"{x},{y},{z}"); break; }
                }
            Assert.AreEqual(0, bad.Count, "solid over rail paint at " + string.Join("; ", bad));
        }

        // ================= slice M7: mission spots on the walled map (design/plans/2026-11-23-foundry-authored-map.md, M7)

        // MissionTune.PlantR (Sim), mirrored: a mech plants within this of a support's footprint edge.
        const float PlantR = 4f;

        // Each Strike site's supports as their footprints: site 1 the gallery legs, site 2 the stack, site 3 the pump house.
        static List<Rect2> Supports(DistrictProfile p, int site)
        {
            var o = new List<Rect2>();
            if (site == 0) foreach (int lx in p.GalleryLegX) o.Add(new Rect2(lx, p.GalleryLegZ, lx + p.LegSize, p.GalleryLegZ + p.LegSize));
            else if (site == 1) o.Add(p.Stack);
            else o.Add(p.PumpHouse);
            return o;
        }

        // A walked cell (the mech walk from the insertion) whose centre is within PlantR of r's edge, at the street, optionally only on one side.
        static bool PlantableFrom(VoxelGrid g, bool[] seen, Rect2 r, Func<int, int, bool> side)
        {
            for (int z = r.Z0 - 5; z < r.Z1 + 5; z++)
                for (int x = r.X0 - 5; x < r.X1 + 5; x++)
                {
                    if (r.Contains(x, z) || !g.InBounds(x, 1, z) || !seen[g.Index(x, 1, z)] || (side != null && !side(x, z))) continue;
                    double dx = Math.Max(0, Math.Max(r.X0 - (x + 0.5), x + 0.5 - r.X1)), dz = Math.Max(0, Math.Max(r.Z0 - (z + 0.5), z + 0.5 - r.Z1));
                    if (dx * dx + dz * dz <= PlantR * PlantR) return true;
                }
            return false;
        }

        // M7 (1): every Strike support stands where a mech walking from the insertion can plant at it (the lane walls cut site 1's compound).
        [Test, Timeout(900000)]
        public void M7_EveryStrikeSupportIsPlantableFromTheWalk()
        {
            var g = F.Level.Grid; var seen = Walk(F, F.Level.Route[0]); var bad = new List<string>();
            for (int i = 0; i < F.Mission.Strike.Length; i++)
                foreach (var r in Supports(P, i)) if (!PlantableFrom(g, seen, r, null)) bad.Add($"site {i + 1} support {r}");
            Assert.AreEqual(0, bad.Count, "not plantable: " + string.Join("; ", bad));
        }

        // M7 (1): Sabotage site 2's stack is plantable from its south side (the yard floor south of it, not only the east gate's side).
        [Test, Timeout(900000)]
        public void M7_SabotageSite2IsPlantableFromTheSouth()
        {
            var st = P.Stack; var seen = Walk(F, F.Level.Route[0]);
            Assert.IsTrue(PlantableFrom(F.Level.Grid, seen, st, (x, z) => z < st.Z0), $"a walked cell within {PlantR} m south of the stack {st}");
        }

        // M7 (1): every site's posts stand on free floor that the walk reaches, its street entry is reached, its roof way in and its sniper perch
        // (sites 2 and 3) are standable roof cells, and none of them is inside a lane wall.
        [Test, Timeout(900000)]
        public void M7_EverySitesPostsEntriesAndPerchAreClearOfTheWalls()
        {
            var g = F.Level.Grid; var p = P; var seen = Walk(F, F.Level.Route[0]); var bad = new List<string>();
            for (int i = 0; i < F.Mission.Strike.Length; i++)
            {
                var s = F.Mission.Strike[i];
                foreach (var q in s.Posts)
                {
                    if (!FoundryGen.FreeSquare(g, q[0], q[2], p.WalkFoot, p.PostClear)) bad.Add($"site {i + 1} post {q[0]},{q[2]} not free");
                    if (!RaidGen.Reaches(g, seen, q, 4)) bad.Add($"site {i + 1} post {q[0]},{q[2]} not walked to");
                }
                if (!RaidGen.Reaches(g, seen, s.Entry, 4)) bad.Add($"site {i + 1} entry {s.Entry[0]},{s.Entry[2]} not walked to");
                if (s.AltEntry[1] > 0 && !RoofTop(g, s.AltEntry[0], s.AltEntry[1], s.AltEntry[2])) bad.Add($"site {i + 1} roof way in {s.AltEntry[0]},{s.AltEntry[1]},{s.AltEntry[2]} not a roof");
                if (s.Perch != null && !RoofTop(g, s.Perch[0], s.Perch[1], s.Perch[2])) bad.Add($"site {i + 1} perch {s.Perch[0]},{s.Perch[1]},{s.Perch[2]} not a roof");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // A roof cell a mech stands on: a top within 2 m under (x, y, z) (site 1's roof way in is the container stair's top step, 2 m under
        // the gallery deck it climbs to), 4 m of air over it.
        static bool RoofTop(VoxelGrid g, int x, int y, int z)
        {
            for (int top = y; top >= y - 2; top--)
                if (g.Get(x, top, z) != 0 && g.Get(x, top + 1, z) == 0) { for (int k = 1; k <= 4; k++) if (g.Get(x, top + k, z) != 0) return false; return true; }
            return false;
        }

        // M7 (2): the Uplink route (ext "level" route: the insertion, the patrol points, the terminal) runs on open ground round M4's walls:
        // every metre of every segment is a cell the mech walk from the insertion reaches (a 7 m body with 11 m of air), it starts at the
        // insertion and ends at the terminal.
        [Test, Timeout(900000)]
        public void M7_EveryUplinkRouteSegmentIsWalkedAndClear()
        {
            var lv = F.Level; var g = lv.Grid; var r = lv.Route; var seen = Walk(F, r[0]); var bad = new List<string>();
            CollectionAssert.AreEqual(new[] { P.Insert[0], 0, P.Insert[1] }, r[0], "the route starts at the insertion");
            CollectionAssert.AreEqual(lv.Extract, r[r.Length - 1], "the route ends at the terminal");
            for (int i = 0; i + 1 < r.Length; i++)
            {
                int ax = r[i][0], az = r[i][2], bx = r[i + 1][0], bz = r[i + 1][2], n = (int)Math.Ceiling(Math.Sqrt(Sq(bx - ax) + Sq(bz - az)));
                for (int k = 0; k <= n; k++)
                {
                    int x = (int)Math.Round(ax + (bx - ax) * (double)k / n), z = (int)Math.Round(az + (bz - az) * (double)k / n);
                    if (!seen[g.Index(x, 1, z)]) { bad.Add($"segment {i} at {x},{z}"); break; }
                }
            }
            Assert.AreEqual(0, bad.Count, "route off the walk: " + string.Join("; ", bad));
        }

        // M7 (2): the profile's Route is the file's (the dressing and the old generator read the profile).
        [Test]
        public void M7_TheProfilesRouteIsTheFiles()
        {
            var r = F.Level.Route; var a = P.Route;
            Assert.AreEqual(a.Length, r.Length, "route points");
            for (int i = 0; i < a.Length; i++) Assert.AreEqual((a[i][0], a[i][1]), (r[i][0], r[i][2]), "point " + i);
        }

        // M7b, GDD-D197 (kr0 2026-11-23: "Every uplink missions has relays. It's part of the uplink def."; and the relays spread across the
        // whole map to pull the Krew across it): the file places N relays by hand and the build places all of them (every one
        // at every alert, every one needed): each reached (on foot, or one jet from a walked cell for a roof, from the insertion; and RelaySites'
        // AuthoredViolations clean: from the terminal, outside the clear disc, off the edges), off the Convoy lane's street (12 m or more from
        // its centreline), one per zone of the district, at least 90 m apart (the Undercity's six keep 90), and at least one Roof and one Under.
        [Test, Timeout(900000)]
        public void M7b_TheFoundryHasItsNAuthoredRelays_AllReachable_SpreadAcrossZones()
        {
            var lv = F.Level; var g = lv.Grid; var p = P; var seen = Walk(F, lv.Route[0]); var bad = new List<string>();
            var rel = lv.Marks.FindAll(mk => mk.Kind == MarkKind.Relay);
            Assert.AreEqual(spec.Relays.Count, rel.Count, "every relay of the file is placed");
            Assert.AreEqual(3, rel.Count, "3 relays (GDD-D197; kr0 2026-11-23: 3 relays to activate for every Uplink mission)");
            foreach (var mk in rel) Assert.AreEqual(RelaySites.Tier1 | RelaySites.Tier2 | RelaySites.Tier3, mk.Holds[0], "every relay stands at every alert (no tiers: the lock asks for all of them)");
            foreach (var v in RelaySites.AuthoredViolations(lv)) bad.Add(v);
            var zones = new Dictionary<string, int>(); var kinds = new HashSet<RelayKind>(); var lane = FileSamples();
            foreach (var m in rel)
            {
                string at = $"relay {m.X},{m.Y},{m.Z}"; var kind = RelaySites.KindOf(m); kinds.Add(kind);
                bool walked = RaidGen.Reaches(g, seen, new[] { m.X, m.Y, m.Z }, 4);
                if (!walked && !(RelaySites.HasJet(m, out int jx, out int jy, out int jz) && RaidGen.Reaches(g, seen, new[] { jx, jy, jz }, 4))) bad.Add($"{at}: not reached on foot or one jet from the insertion");
                double near = double.MaxValue; foreach (var s in lane) near = Math.Min(near, Math.Max(Math.Abs(s[0] - m.X), Math.Abs(s[1] - m.Z)));
                if (near < 12) bad.Add($"{at}: {near} m from the lane's centreline (in the street)");
                string zone = null; foreach (var z in p.Zones) if (z.Area.Contains(m.X, m.Z)) { zone = z.Name; break; }
                if (zone == null) bad.Add($"{at}: in no zone");
                else if (zones.ContainsKey(zone)) bad.Add($"{at}: a second relay in the {zone}"); else zones[zone] = 1;
                foreach (var o in rel) if ((o.X != m.X || o.Z != m.Z || o.Y != m.Y) && Sq(o.X - m.X) + Sq(o.Z - m.Z) < 90 * 90) { bad.Add($"{at}: under 90 m from {o.X},{o.Z}"); break; }
            }
            if (!kinds.Contains(RelayKind.Roof) || !kinds.Contains(RelayKind.Under)) bad.Add("kinds: " + string.Join(", ", kinds) + " (a Roof and an Under wanted)");
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // Vaults stay none: the GDD ("The Foundry Belt has no vaults").
        [Test]
        public void M7b_TheFoundryHasNoVaults()
        {
            Assert.AreEqual(0, spec.Vaults.Count, "vaults in foundry.json");
            foreach (var mk in F.Level.Marks) Assert.IsFalse(mk.Kind == MarkKind.Vault || mk.Kind == MarkKind.Camera, $"{mk.Kind} mark at {mk.X},{mk.Z}");
        }

        // ================= slice M4b: the Convoy thread's playtest asks (kr0's go, 2026-11-23)

        // M4b (1): one pinch, exactly 10 m wall to wall for x 300 to 340 on the avenue, the truck's 8 m band clear through it, the barricade in
        // it and lane cover at both mouths. The only exception to the 16 m rule (chokes and the 16 m band hold everywhere else).
        [Test]
        public void M4b_ThePinchIs10m_TheTruckBandPassesIt_TheBarricadeStandsInIt_CoverAtBothMouths()
        {
            var g = F.Level.Grid; var o = M4Lane.PinchOpen; var bad = new List<string>();
            Assert.AreEqual(10, o.D, "the pinch is 10 m");
            for (int x = o.X0; x < o.X1; x++)
            {
                int open = 0; for (int z = o.Z0 - 6; z < o.Z1 + 6; z++) { bool c = true; for (int y = 1; y <= P.LaneClearH && c; y++) c = g.Get(x, y, z) == 0; if (c) open++; }
                if (open != 10 || g.Get(x, 1, o.Z0 - 1) == 0 || g.Get(x, 1, o.Z1) == 0) bad.Add($"x {x}: {open} m open");
                for (int z = 116 - P.TruckLaneW / 2; z < 116 + P.TruckLaneW / 2; z++) for (int y = 1; y <= P.LaneClearH; y++) if (g.Get(x, y, z) != 0) bad.Add($"truck band shut at {x},{y},{z}");
            }
            var b = F.Mission.Barricade; Assert.IsTrue(o.Contains(b[0], b[2]), $"the barricade {b[0]},{b[2]} in the pinch");
            bool west = false, east = false;
            foreach (var c in F.Cover) { if (c.Plaza) continue; if (c.Area.X1 <= o.X0 && c.Area.X1 >= o.X0 - 30 && Math.Abs(c.Area.CZ - 116) <= 12) west = true; if (c.Area.X0 >= o.X1 && c.Area.X0 <= o.X1 + 30 && Math.Abs(c.Area.CZ - 116) <= 12) east = true; }
            Assert.IsTrue(west && east, "lane cover within 30 m of both mouths");
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad.GetRange(0, Math.Min(6, bad.Count))));
        }

        // M4b (2): cover every 60 to 80 m along the lane (1b's rule, kr0's desk mark). The old check trusted each block's "skip" flag; this one
        // measures: the blocks (lane and plaza cover) by where they stand along the route polyline, two lane blocks never under 60 m apart, and
        // every gap 80 m or less once the stretches cover cannot stand in are taken out (stop plazas, the fillets, the pinch, the openings).
        [Test]
        public void M4b_CoverEvery60To80mAlongTheLane_MeasuredNotFlagged()
        {
            var r = FileRoute(); var pos = new List<(double m, bool plaza)>(); var bad = new List<string>();
            double Along(int x, int z)
            {
                double best = double.MaxValue, at = 0, cum = 0;
                for (int i = 0; i + 1 < r.Count; i++)
                {
                    int x0 = Math.Min(r[i][0], r[i + 1][0]), x1 = Math.Max(r[i][0], r[i + 1][0]), z0 = Math.Min(r[i][1], r[i + 1][1]), z1 = Math.Max(r[i][1], r[i + 1][1]);
                    int px = Math.Max(x0, Math.Min(x1, x)), pz = Math.Max(z0, Math.Min(z1, z)); double d = Sq(px - x) + Sq(pz - z);
                    if (d < best) { best = d; at = cum + Math.Abs(px - r[i][0]) + Math.Abs(pz - r[i][1]); }
                    cum += Math.Abs(r[i + 1][0] - r[i][0]) + Math.Abs(r[i + 1][1] - r[i][1]);
                }
                return at;
            }
            foreach (var c in F.Cover) pos.Add((Along(c.Area.CX, c.Area.CZ), c.Plaza));
            pos.Sort((a, b) => a.m.CompareTo(b.m));
            // excluded metres of the polyline
            int total = 0; for (int i = 0; i + 1 < r.Count; i++) total += Math.Abs(r[i + 1][0] - r[i][0]) + Math.Abs(r[i + 1][1] - r[i][1]);
            var ex = new bool[total + 1]; int k = 0, cumV = 0;
            for (int i = 0; i + 1 < r.Count; i++)
            {
                int len = Math.Abs(r[i + 1][0] - r[i][0]) + Math.Abs(r[i + 1][1] - r[i][1]), sx = Math.Sign(r[i + 1][0] - r[i][0]), sz = Math.Sign(r[i + 1][1] - r[i][1]);
                for (int u = 0; u < len; u++, k++)
                {
                    int x = r[i][0] + sx * u, z = r[i][1] + sz * u; bool e = false;
                    foreach (var st in F.Mission.Stops) e |= st.Plaza.Contains(x, z);
                    if ((i > 0 && u < P.FilletR) || (i + 2 < r.Count && u > len - P.FilletR)) e = true;
                    if (M4Lane.PinchOpen.Grow(1).Contains(x, z)) e = true;
                    foreach (var o in M4Lane.Openings) { var gp = o.Gap; if (sx != 0 ? x >= gp.X0 && x < gp.X1 && Math.Abs(gp.CZ - z) <= 14 : z >= gp.Z0 && z < gp.Z1 && Math.Abs(gp.CX - x) <= 14) e = true; }
                    ex[k] = e;
                }
                cumV += len;
            }
            int Free(double a, double b) { int n = 0; for (int m = (int)Math.Ceiling(a); m < b && m <= total; m++) if (!ex[m]) n++; return n; }
            for (int i = 1; i < pos.Count; i++)
            {
                if (!pos[i].plaza && !pos[i - 1].plaza && pos[i].m - pos[i - 1].m < P.CoverLo) bad.Add($"lane blocks at {pos[i - 1].m:0} and {pos[i].m:0} under {P.CoverLo} m apart");
                int f = Free(pos[i - 1].m, pos[i].m); if (f > P.CoverHi) bad.Add($"{f} m of open lane between {pos[i - 1].m:0} and {pos[i].m:0}");
            }
            int head = Free(0, pos[0].m), tail = Free(pos[pos.Count - 1].m, total);
            if (head > P.CoverHi) bad.Add($"{head} m of open lane before the first block");
            if (tail > P.CoverHi) bad.Add($"{tail} m of open lane after the last block");
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad) + "\nblocks at " + string.Join(", ", pos.ConvertAll(q => $"{q.m:0}{(q.plaza ? "p" : "")}")));
        }

        // M4b (3): the furnace bay's flank catwalk: every cell of its deck is a standable top (4 m of air), off the lane (wholly outside the
        // 16 m band), never over the truck's 8 m band, and a jet's reach from the walked floor beside it; the toothed bay roof stays unstandable
        // (NothingIsStandableOverTheLaneBand).
        [Test, Timeout(900000)]
        public void M4b_TheFurnaceCatwalkIsStandable_OffTheLane_AJetFromTheFloor()
        {
            var g = F.Level.Grid; var c = M4Lane.Catwalk; int y = 1 + M4Lane.CatwalkY; /* the deck's grid row */ var seen = Walk(F, F.Level.Route[0]);
            Assert.LessOrEqual(c.Z1, 66 - P.ConvoyLaneW / 2, "south of the 16 m band (run centre z 66)");
            for (int z = c.Z0 + 1; z < c.Z1 - 1; z++)
                for (int x = c.X0 + 1; x < c.X1 - 1; x++)
                    Assert.IsTrue(Top(g, x, y, z) && Air(g, x, y, z, 4), $"catwalk cell {x},{z} standable");
            bool jet = false;
            for (int z = c.Z1; z < c.Z1 + 6 && !jet; z++) for (int x = c.X0; x < c.X1 && !jet; x++) jet = seen[g.Index(x, 1, z)];
            Assert.IsTrue(jet, "a walked floor cell within 6 m of the catwalk's edge (the jet climbs 8 m)");
        }

        // ================= GDD-D206 slice B (design/plans/2026-11-25-shootable-hazards.md sections 3 and 5): crew hazards armed in the
        // Foundry Uplink and Sabotage. The rules below read only the records a non-Convoy raid arms; the Convoy's records keep the lane rules above.
        // Sim-side checks (a relay's posted guards at alert 1, the Sabotage roster each kind can hurt, a tripped burst) are HardlightFoundryHazardSpotTests.

        // The missions word that arms a record (Raid.Arms mirrored: comma-separated, a record without missions is the Convoy's).
        static bool ArmsIn(MapHazard h, string want)
        {
            foreach (var w in (h.Missions ?? "convoy").Split(',')) if (w.Trim() == want) return true;
            return false;
        }
        List<MapHazard> CrewHazards() => FoundryMapMissions.Hazards(spec).FindAll(h => ArmsIn(h, "uplink") || ArmsIn(h, "sabotage"));

        // What each record armed outside the Convoy serves (plan section 3, its "Serves" column): a relay's posted guards, a Sabotage site's
        // posted guards (index into ext "sites"), or the waves of the Uplink route. H4's rect lies 9 m south of relay plate-gantry's drone posts,
        // so it serves the plate yard's door and wave 3, not that relay (flagged in the slice B hand-off).
        static readonly Dictionary<string, string> CrewServes = new Dictionary<string, string>
        {
            { "H4u", "wave" }, { "H5", "wave" }, { "H9", "wave" }, { "H13", "wave" }, { "H14", "wave" }, { "H15", "relay:smelter-yard" },
            { "H10", "site:1" }, { "H11", "site:2" }, { "H12", "site:0" }, { "H16", "site:1" },
        };

        // A record's plan area: its rects, or its disc (x, z, r).
        static double AreaGap(MapHazard h, double px, double pz)
        {
            double best = double.MaxValue;
            for (int i = 0; i + 3 < h.Rects.Length; i += 4)
            {
                double dx = Math.Max(0, Math.Max(h.Rects[i] - px, px - h.Rects[i + 2])), dz = Math.Max(0, Math.Max(h.Rects[i + 1] - pz, pz - h.Rects[i + 3]));
                best = Math.Min(best, Math.Sqrt(dx * dx + dz * dz));
            }
            if (h.Disc != null) best = Math.Min(best, Math.Max(0, Math.Sqrt(Sq(px - h.Disc[0]) + Sq(pz - h.Disc[1])) - h.Disc[2]));
            return best;
        }
        static double AreaGap(MapHazard h, Rect2 r)
        {
            double best = double.MaxValue;
            for (int i = 0; i + 3 < h.Rects.Length; i += 4) best = Math.Min(best, Math.Sqrt(new Rect2(h.Rects[i], h.Rects[i + 1], h.Rects[i + 2], h.Rects[i + 3]).GapSq(r)));
            if (h.Disc != null)
            {
                double dx = Math.Max(0, Math.Max(r.X0 - h.Disc[0], h.Disc[0] - r.X1)), dz = Math.Max(0, Math.Max(r.Z0 - h.Disc[1], h.Disc[1] - r.Z1));
                best = Math.Min(best, Math.Max(0, Math.Sqrt(dx * dx + dz * dz) - h.Disc[2]));
            }
            return best;
        }

        [Test]
        public void B1_TheUplinkAndTheSabotageArmTheirRecords_AndTheConvoyKeepsItsNine()
        {
            var hz = FoundryMapMissions.Hazards(spec);
            string Of(string w) => string.Join(",", hz.FindAll(h => ArmsIn(h, w)).ConvertAll(h => h.Id));
            Assert.AreEqual("H1,H2a,H2b,H3,H5,H4,H6,H7,H8", Of("convoy"));
            Assert.AreEqual("H5,H9,H13,H14,H15,H4u", Of("uplink"));
            Assert.AreEqual("H10,H11,H12,H16", Of("sabotage"));
        }

        // Kind matches its targets (GF-1, EX-4): a relay's guards are drones at alert 1 and 2, so a relay hazard is a burst or a drop; every
        // record names what it serves.
        [Test]
        public void B2_EveryCrewRecordNamesWhatItServes_AndARelayHazardIsABurstOrADrop()
        {
            var bad = new List<string>();
            foreach (var h in CrewHazards())
            {
                if (!CrewServes.TryGetValue(h.Id, out var s)) { bad.Add(h.Id + " names nothing it serves"); continue; }
                if (s.StartsWith("relay:"))
                {
                    if (h.Kind != "burst" && h.Kind != "drop") bad.Add($"{h.Id} serves {s} as a {h.Kind}");
                    if (spec.Relays.Find(r => r.Id == s.Substring(6)) == null) bad.Add($"{h.Id}: no relay {s}");
                }
                if (s.StartsWith("site:") && !ArmsIn(h, "sabotage")) bad.Add($"{h.Id} serves {s} but is not armed in the Sabotage");
                if (s == "wave" && !ArmsIn(h, "uplink")) bad.Add($"{h.Id} serves the waves but is not armed in the Uplink");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // A bottle blows up where it stands: a burst's trigger is within 4 m of its disc's centre in plan, and the disc's centre stands on a street
        // cell with 4 m of air (not on its own prop, so the sim's FloorAt under it is the street the targets stand on).
        [Test]
        public void B3_EveryBurstsTriggerIsWithin4mOfItsDisc_WhoseCentreIsOnTheStreet()
        {
            var g = F.Level.Grid; var bad = new List<string>();
            foreach (var h in FoundryMapMissions.Hazards(spec))
            {
                if (h.Kind != "burst") continue;
                double d = Math.Sqrt(Sq(h.Trigger[0] - h.Disc[0]) + Sq(h.Trigger[2] - h.Disc[1]));
                if (d > 4) bad.Add($"{h.Id} trigger {d:0.0} m from its disc");
                for (int dz = -1; dz <= 0; dz++) for (int dx = -1; dx <= 0; dx++)
                    {
                        int x = h.Disc[0] + dx, z = h.Disc[1] + dz;
                        if (g.Get(x, 0, z) == 0) bad.Add($"{h.Id} disc centre cell {x},{z} has no floor");
                        for (int y = 1; y <= 4; y++) if (g.Get(x, y, z) != 0) { bad.Add($"{h.Id} disc centre cell {x},{z} solid at y {y}"); break; }
                    }
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // Area on walkable floor: a record also armed in the Convoy (H5) counts its walkable cells, 85% or more (its rect holds the gate pillar);
        // every other rect is wholly walkable (floor, and 6 m of air over it).
        [Test]
        public void B4_EveryCrewRectIsWalkable_SharedConvoyRecordsAt85Percent()
        {
            var g = F.Level.Grid; var bad = new List<string>(); var sb = new StringBuilder();
            foreach (var h in CrewHazards())
            {
                int n = 0, ok = 0;
                for (int i = 0; i + 3 < h.Rects.Length; i += 4)
                    for (int z = h.Rects[i + 1]; z < h.Rects[i + 3]; z++)
                        for (int x = h.Rects[i]; x < h.Rects[i + 2]; x++)
                        {
                            n++; bool w = g.Get(x, 0, z) != 0;
                            for (int y = 1; y <= 6 && w; y++) w = g.Get(x, y, z) == 0;
                            if (w) ok++;
                        }
                if (n == 0) continue;
                double share = (double)ok / n; sb.Append($"{h.Id} {ok}/{n} ");
                if (share < (ArmsIn(h, "convoy") ? 0.85 : 1.0)) bad.Add($"{h.Id} {share:P0} walkable");
            }
            TestContext.Out.WriteLine(sb.ToString());
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // Where a pilot stands in an Uplink or a Sabotage: every metre of the Uplink route, each site's entry and the straight walk from it to
        // the site's support, and every relay spot on the street.
        List<int[]> CrewStands()
        {
            var a = spec.Ext["level"][0].Arr("route"); var r = new List<int[]>();
            for (int i = 0; i + 2 < a.Length; i += 3) r.Add(new[] { a[i], a[i + 2] });
            var o = Samples(r.ToArray());
            foreach (var s in spec.Ext["sites"])
            {
                var e = s.Arr("entry"); var sp = s.Arr("support");
                if (e[1] == 0) o.AddRange(Samples(new[] { new[] { e[0], e[2] }, new[] { sp[0], sp[2] } }));
            }
            foreach (var rl in spec.Relays) if (rl.Y == 0) o.Add(new[] { rl.X, rl.Z });
            return o;
        }

        // Line of sight (GF-6): a gun-height shot (ShotStands, the sim's muzzle and the 3 m trigger box) reaches the trigger before any voxel
        // from 2 or more stands 20 to 60 m out.
        [Test, Timeout(900000)]
        public void B5_EveryCrewTriggerIsShotFromTwoStands20To60mOut()
        {
            var g = F.Level.Grid; var stands = CrewStands(); var bad = new List<string>(); var sb = new StringBuilder();
            foreach (var h in CrewHazards())
            {
                var near = stands.FindAll(s => { double d = Math.Sqrt(Sq(s[0] - h.Trigger[0]) + Sq(s[1] - h.Trigger[2])); return d >= 14 && d <= 66; });
                var st = ShotStands(g, h.Trigger, near, 60).FindAll(s => Math.Sqrt(Sq(s[0] + 0.5 - h.Trigger[0]) + Sq(s[1] + 0.5 - h.Trigger[2])) >= 20);
                var keys = new HashSet<long>(); foreach (var s in st) keys.Add(s[0] * 1000L + s[1]);
                sb.AppendLine($"{h.Id}: {keys.Count} stands" + (st.Count > 0 ? $", e.g. {st[0][0]},{st[0][1]}" : ""));
                if (keys.Count < 2) bad.Add($"{h.Id} shot from {keys.Count} stands");
            }
            TestContext.Out.WriteLine(sb.ToString());
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        const double MechR = 2.4 * 0.65, RelayReach = 4, ShoveM = 8;   // HlTune.MechRadius, RelayTune.Reach, MissionTune.HazDropShove (Sim), mirrored

        // Hold rings (EX-3): an area keeps relay Reach 4 + mech radius + 2 m off every relay spot, PlantR + 2 m off each support's footprint
        // (Sabotage records) and the same ring off the terminal (Uplink records); a drop or sweep adds its 8 m shove. A burst that serves a relay's
        // drones must reach a post 6 m from the relay, so it keeps only 2 m (it has no shove; the full ring and a post 6 m out cannot both hold).
        [Test]
        public void B6_EveryCrewAreaKeepsTheHoldRings()
        {
            var bad = new List<string>(); var lv = spec.Ext["layout"][0].Arr("terminal");
            foreach (var h in CrewHazards())
            {
                double shove = h.Kind == "drop" || h.Kind == "sweep" ? ShoveM : 0;
                CrewServes.TryGetValue(h.Id, out var serves);
                foreach (var rl in spec.Relays)
                {
                    double need = serves == "relay:" + rl.Id && h.Kind == "burst" ? 2 : RelayReach + MechR + 2 + shove, gap = AreaGap(h, rl.X + 0.5, rl.Z + 0.5);
                    if (gap < need) bad.Add($"{h.Id} {gap:0.0} m from relay {rl.Id} (needs {need:0.0})");
                }
                if (ArmsIn(h, "sabotage"))
                    for (int i = 0; i < 3; i++)
                        foreach (var sr in Supports(P, i))
                        {
                            double gap = AreaGap(h, sr), need = PlantR + 2 + shove;
                            if (gap < need) bad.Add($"{h.Id} {gap:0.0} m from site {i + 1}'s support {sr} (needs {need:0.0})");
                        }
                if (ArmsIn(h, "uplink"))
                {
                    double gap = AreaGap(h, lv[0] + 0.5, lv[2] + 0.5), need = RelayReach + MechR + 2 + shove;
                    if (gap < need) bad.Add($"{h.Id} {gap:0.0} m from the terminal");
                }
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // Drop-ins and bosses (EX-1, EX-2): an area stays 15 m from the insertion (the Foundry's one fixed drop-in for these kinds: waves land on
        // nav nodes, response drones 40 to 70 m round their site, and the sim skips a body still dropping in), and outside the extraction disc
        // grown by 20 m (the Warden's arena). The Foundry has no deck Juggernaut.
        [Test]
        public void B7_EveryCrewAreaKeepsOffTheInsertionAndTheWardensArena()
        {
            var bad = new List<string>(); var ins = F.Level.Route[0]; var ex = spec.Landmarks.Find(l => l.Kind == "extract");
            Assert.IsNotNull(ex, "the extraction landmark");
            foreach (var h in CrewHazards())
            {
                if (AreaGap(h, ins[0] + 0.5, ins[2] + 0.5) < 15) bad.Add($"{h.Id} within 15 m of the insertion");
                if (AreaGap(h, ex.X, ex.Z) < ex.R + 20) bad.Add($"{h.Id} within {ex.R + 20} m of the extraction");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // D164: a Sabotage record keeps off every support's footprint and the gallery's vat spills (a vat falls only with its charge).
        [Test]
        public void B8_EverySabotageAreaKeepsOffTheSupportsAndTheGallerysVats()
        {
            var bad = new List<string>();
            foreach (var h in CrewHazards())
            {
                if (!ArmsIn(h, "sabotage")) continue;
                foreach (var mk in F.Marks)
                {
                    if (mk.Kind != FoundryMarkKind.Vat) continue;
                    int s = P.VatSize / 2 + P.VatSize;
                    if (AreaGap(h, new Rect2(mk.X - s, mk.Z - s, mk.X + s, mk.Z + s)) <= 0) bad.Add($"{h.Id} on the vat spill at {mk.X},{mk.Z}");
                }
                for (int i = 0; i < 3; i++) foreach (var sr in Supports(P, i)) if (AreaGap(h, sr) <= 0) bad.Add($"{h.Id} on site {i + 1}'s support");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }

        // The stand-in props (plan section 3): one Rust or Slate box per new record, holding its trigger's centre within 2 m, off the Convoy's pod
        // pads (H12 and H13 stand on the Convoy's working floors; the lane itself is F2's and F3's).
        static readonly Dictionary<string, int[]> CrewProps = new Dictionary<string, int[]>
        {
            { "H9", new[] { 123, 0, 100, 3, 3, 2 } }, { "H10", new[] { 154, 12, 340, 2, 2, 2 } }, { "H11", new[] { 280, 10, 384, 4, 2, 4 } },
            { "H12", new[] { 180, 7, 55, 3, 3, 3 } }, { "H13", new[] { 390, 0, 320, 4, 3, 8 } }, { "H14", new[] { 134, 14, 186, 4, 3, 4 } },
            { "H15", new[] { 159, 0, 332, 3, 3, 3 } }, { "H16", new[] { 137, 0, 394, 3, 3, 2 } },
        };

        [Test]
        public void B9_EveryNewRecordHasItsPropPrim_AtItsTrigger_OffThePodPads()
        {
            var bad = new List<string>(); var pads = spec.Ext["convoy"][0].Arr("podPads");
            foreach (var kv in CrewProps)
            {
                var b = kv.Value; var h = FoundryMapMissions.Hazards(spec).Find(q => q.Id == kv.Key);
                if (h == null) { bad.Add(kv.Key + " missing"); continue; }
                var pr = spec.Prims.Find(p => p.X == b[0] && p.Y == b[1] && p.Z == b[2] && p.W == b[3] && p.H == b[4] && p.D == b[5]);
                if (pr == null || (pr.Ink != "Rust" && pr.Ink != "Slate")) { bad.Add(kv.Key + " has no Rust or Slate prop prim"); continue; }
                double cx = b[0] + b[3] * 0.5, cy = 1 + b[1] + b[4] * 0.5, cz = b[2] + b[5] * 0.5;   // the grid frame (prims stamp from 1 + y)
                if (Math.Abs(cx - h.Trigger[0]) > 2 || Math.Abs(cz - h.Trigger[2]) > 2 || Math.Abs(cy - h.Trigger[1]) > 2) bad.Add($"{kv.Key} trigger off its prop");
                for (int i = 0; i + 3 < pads.Length; i += 4)
                    if (new Rect2(b[0], b[2], b[0] + b[3], b[2] + b[5]).GapSq(new Rect2(pads[i] - pads[i + 3], pads[i + 2] - pads[i + 3], pads[i] + pads[i + 3], pads[i + 2] + pads[i + 3])) == 0)
                        bad.Add($"{kv.Key} on the pod pad at {pads[i]},{pads[i + 2]}");
            }
            Assert.AreEqual(0, bad.Count, string.Join("; ", bad));
        }
    }
}
