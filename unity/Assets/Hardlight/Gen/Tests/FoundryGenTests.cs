using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Foundry Belt generator (op 2): design/city-planning.md section 12, checks F1 to F14, and the mission sites (TDD-D39). One
    // property per test. FoundryGenTests runs them on RaidGenTests' ten seeds, each generated once for the fixture's read-only tests;
    // FoundryGenSweep (Explicit, category FoundrySweep) runs seeds 1 to 60, section 12's sweep, once per generator change. Run on
    // .NET 8 (NUnit 3) in the cloud thread, all green; the Editor run is the verifier's. A district is 28 M cells: 28 MB a generate.
    [Ignore("retired by M3: tests the generator (hash pins, seed sweeps, the generator itself); op 2 is the one file, whose rules FoundryMapLintTests runs; moves to archive/ with FoundryGen")]
    public class FoundryGenTests : FoundryChecks
    {
        protected override int[] Seeds => new[] { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };
        protected override bool Cache => true;
    }

    [Ignore("retired by M3: tests the generator (hash pins, seed sweeps, the generator itself); op 2 is the one file, whose rules FoundryMapLintTests runs; moves to archive/ with FoundryGen")]
    [Explicit("60 seeds, minutes: run by name or --category FoundrySweep"), Category("FoundrySweep")]
    public class FoundryGenSweep : FoundryChecks
    {
        protected override int[] Seeds { get { var a = new int[60]; for (int i = 0; i < a.Length; i++) a[i] = i + 1; return a; } }
    }

    public abstract class FoundryChecks
    {
        protected abstract int[] Seeds { get; }
        protected virtual bool Cache => false;
        static DistrictProfile P => DistrictProfile.Foundry;
        List<FoundryLevel> cache;
        bool[] walkBuf;

        [OneTimeSetUp]
        public void BuildCache()
        {
            if (!Cache) return;
            cache = new List<FoundryLevel>();
            foreach (int seed in Seeds) cache.Add(FoundryGen.Generate(seed));
        }

        [OneTimeTearDown]
        public void DropCache() { cache = null; walkBuf = null; }

        // Read-only tests: the fixture's cached districts (or a fresh one per seed in the sweep). A test that changes the grid uses Fresh.
        protected IEnumerable<FoundryLevel> All()
        {
            if (cache != null) { foreach (var f in cache) yield return f; yield break; }
            foreach (int seed in Seeds) yield return FoundryGen.Generate(seed);
        }

        protected IEnumerable<FoundryLevel> Fresh() { foreach (int seed in Seeds) yield return FoundryGen.Generate(seed); }

        bool[] Walk(FoundryLevel f, int[] from) =>
            walkBuf = FoundryGen.Walk(f.Level.Grid, from, f.Profile.WalkClear, f.Profile.WalkFoot, f.Profile.MaxDrop, walkBuf);

        // The floor a mech must reach to be in site i: site 3's inside its compound walls; site 2's compound lies inside the yard walls.
        static Rect2 Interior(DistrictProfile p, MissionLayout m, int i) => i == 2 ? p.SiteAnchors[2].Grow(-p.WallT) : m.Strike[i].Area;

        // ---- pins and determinism

        // Recorded 2026-11-16 on .NET 8 in the cloud thread (no Unity there; RaidGenTests' four pins reproduce under the same build, so
        // the integer generator hashes alike). The verifier confirms them in the Editor; re-record only with a cause line.
        // Re-recorded 2026-11-16 (review round 1): the new optional halls (HallExtraPct) move voxels; marks, the Pit kind among them, never touch the grid.
        // Re-recorded 2026-11-16 (GDD-D132 route, proposed): the long Convoy route's new streets (canyon street, quay apron street, dock
        // road), the stop plazas, the scale house and plate store gantry, the pod pads and cache paint, the flank shed, branch B's sniper
        // gantries and the moved east halls change the voxels and the layout stream (shed and gantry draws); the mission digest now
        // covers the stops, arcs, barricade, train, crane, lift and ambush pockets.
        // Re-recorded 2026-11-16 (convoy route review round 1): B's pod pad moved off the truck lane (paint moves voxels; draws unchanged);
        // ambush pockets 20 m out, preferring cover, with a cover flag in the digest.
        // Re-recorded 2026-11-20 in the Editor (interactive, Mono), cause: Foundry kit slice 4a, the structure pass (housing, fillers, roof cover,
        // the conveyor bridge; FoundryStructureTests) writes voxels after the mission layout; draws and the mission digest below did not move.
        // Were 84b7f6b280ca0578, f473ce7dda46be75.
        // Re-recorded 2026-11-20 (Editor batch, Mono), cause: Foundry kit slice 4a review round 2 (integer sight lines, housing off the sight lines and sliding to 12 m lots, H6 on the free part of a slot, H2 party walls, H3 to the map edge, tanks and gates 5 m, fillers 6 m off tenements, the spur fence, flues 24 m off perches); draws and the mission digest did not move. Were a92ba8cb08127818, 0af8fe67d652ace1.
        // Re-recorded 2026-11-20 (Editor batch, Mono), cause: the main merge ab5d6677 (protocol 30) and Foundry kit slice 4a review round 3 (the cooling towers' south-west fence corner left open, K14; H6 roof cover plant only, no tank, s13 H6); draws and the mission digest did not move. Were 31832920f1afe7a0, 10995985952f2275.
        // Re-recorded 2026-11-21 (Editor batch, Mono), seed 4 only, cause: fix round W, the conveyor bridge landing lip (s13 K7): seed 4's far
        // hall wall sat 4-7 m into its 8 m cell, so it now builds a bridge and a lip; seed 42 stays bare (the tooth box) and did not move. Was 404bdee9c0dfcb08.
        // Re-recorded 2026-11-23 (Editor, Mono, implementer), cause: 1b: Foundry Convoy level (GDD-D183), protocol 45: ConvoyLevel's furnace bay, walled dock, crane deck and route cover, the moved dock and quay gate plaza and console, no fork (A's lane and legs only); layout draws unchanged (100). Were 636314426bee6ec4, 53b41c2facaa377d; digests 20e6efbe989deb5c, c11181d7d8e560c3.
        [TestCase(4, "f68b004146ac539c")]
        // Re-recorded 2026-11-21 (Editor, interactive, Mono), seed 42 only, cause: the K5 housing colour rule (architect budget ruling item 4,
        // s13 029c26fb; mass colour only, no new draw); seed 4 and the draws did not move. Was 69cb28d6db3db67d.
        [TestCase(42, "7376e17c609b56b5")]
        public void MatchesTheRecordedHash(int seed, string hash)
        {
            var p = DistrictProfile.Foundry; p.Ground = false; p.Industry = false; p.Works = false;   // the layout and structure; slice F2's ground pass and slice E's industry pass pin their own (FoundryGroundTests, FoundryIndustryTests)
            Assert.AreEqual(hash, FoundryGen.Generate(seed, 1, p).Level.Grid.Hash().ToString("x16"));
        }

        // The layout stream's draw count and a digest of the mission layout (site rects, guard posts, the Convoy's stops and pockets), so a
        // change to either stream shows here even when the voxels come out alike. Recorded with the grid pins above.
        [TestCase(4, 100, "8b5f5276f2e1651c")]   // 1b (GDD-D183), see the cause line above
        [TestCase(42, 100, "16841531e55bfff6")]
        public void MatchesTheRecordedDrawsAndSites(int seed, int draws, string sites)
        {
            var f = FoundryGen.Generate(seed);
            Assert.AreEqual(draws, f.Draws, "layout draws");
            Assert.AreEqual(sites, MissionDigest(f.Mission).ToString("x16"), "mission layout digest");
        }

        static ulong MissionDigest(MissionLayout m)
        {
            ulong h = 14695981039346656037UL;
            void Add(int v) { unchecked { h = (h ^ (uint)v) * 1099511628211UL; } }
            void Pt(int[] a) { if (a == null) { Add(-1); return; } foreach (int v in a) Add(v); }
            Add(m.Tries);
            foreach (var s in m.Strike) { Add(s.X); Add(s.Z); Add(s.W); Add(s.D); Pt(s.Support); Pt(s.Perch); Pt(s.Entry); Pt(s.AltEntry); foreach (var q in s.Posts) Pt(q); }
            foreach (var st in m.Stops) { Add((int)st.Kind); Add(st.X); Add(st.Z); Add(st.Arc); Add(st.ArcB); foreach (var q in st.Controls) Pt(q); foreach (var q in st.Posts) Pt(q); }
            Add(m.ConvoyLen); Add(m.ConvoyLenB); Pt(m.Barricade); Pt(m.Train); Pt(m.CraneHook);
            foreach (var q in m.LiftPockets) Pt(q); foreach (var q in m.Ambush) Pt(q);
            Pt(m.Depot); Pt(m.Dock); Pt(m.Pickup);
            return h;
        }

        [Test]
        public void SameSeedGivesTheSameDistrictAndSites()
        {
            var a = FoundryGen.Generate(9); var b = FoundryGen.Generate(9);
            Assert.AreEqual(a.Level.Grid.Hash(), b.Level.Grid.Hash());
            for (int i = 0; i < a.Mission.Strike.Length; i++) Assert.AreEqual(a.Mission.Strike[i].Area, b.Mission.Strike[i].Area);
        }

        [Test]
        public void DifferentSeedsGiveDifferentDistricts() =>
            Assert.AreNotEqual(FoundryGen.Generate(1).Level.Grid.Hash(), FoundryGen.Generate(2).Level.Grid.Hash());

        // TDD-D39: the sites draw on their own stream after the layout and edit no voxel, so placing them again changes nothing.
        [Test]
        public void MissionSitesEditNoVoxelAndRepeat()
        {
            var f = FoundryGen.Generate(4); ulong before = f.Level.Grid.Hash();
            var again = MissionSites.Place(f.Level, P, 4);
            Assert.AreEqual(before, f.Level.Grid.Hash());
            for (int i = 0; i < again.Strike.Length; i++) Assert.AreEqual(f.Mission.Strike[i].Area, again.Strike[i].Area);
            Assert.AreEqual(f.Mission.Tries, again.Tries);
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
        public void TheDistrictIs600By480By96()
        {
            var g = FoundryGen.Generate(4).Level.Grid;
            Assert.AreEqual((600, 97, 480), (g.W, g.H, g.D));
        }

        // ---- F1 zones

        [Test]
        public void F1_ZonesInsideTheMapAndApart()
        {
            var p = P;
            Assert.AreEqual(8, p.Zones.Length);
            for (int i = 0; i < p.Zones.Length; i++)
            {
                Assert.IsTrue(p.Zones[i].Area.Inside(p.L, p.D), p.Zones[i].Name);
                for (int j = i + 1; j < p.Zones.Length; j++) Assert.IsFalse(p.Zones[i].Area.Overlaps(p.Zones[j].Area), $"{p.Zones[i].Name} / {p.Zones[j].Name}");
            }
            // the one stated overlap: site 1 shares the furnace gate's plaza
            Assert.AreEqual(StopKind.CraneGate, p.StopKinds[p.SharedGate]);
            Assert.IsTrue(p.SiteAnchors[p.SharedGateSite].Overlaps(FoundryGen.Plaza(p, p.SharedGate)));
        }

        // ---- F2 streets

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
            var m = FoundryGen.Generate(4).Mission;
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
            var p = P; var A = p.ConvoyRoute; var B = FoundryGen.BranchB(p); var m = FoundryGen.Generate(4).Mission;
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
            var p = P; var m = FoundryGen.Generate(4).Mission; var band = FoundryGen.RailBand(p);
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
            var lv = FoundryGen.Generate(4).Level;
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

        // The canyons change between raids: the second east hall comes and goes.
        [Test]
        public void TheHallCountVariesBetweenSeeds()
        {
            int lo = int.MaxValue, hi = 0;
            foreach (var f in All()) { lo = Math.Min(lo, f.Halls.Count); hi = Math.Max(hi, f.Halls.Count); }
            Assert.Greater(hi, lo, $"halls {lo} to {hi}");
        }

        // D129: four sites at alert 4 and 5. Section 12 draws three compounds; the fourth has no anchor yet (open for kr0), so Place
        // reports SitesWanted 4 and places three. When the anchor lands, this test turns into a count of four.
        [Test]
        public void AtAlertFourTheLayoutAsksForAFourthSite()
        {
            var f = FoundryGen.Generate(4);
            var m = MissionSites.Place(f.Level, P, 4, 4);
            Assert.AreEqual(P.StrikeSitesHigh, m.SitesWanted);
            Assert.AreEqual(P.SiteAnchors.Length, m.Strike.Length);
        }

        // ---- the hookup: RaidLevel.Mission, Profile and the Foundry marks on Level.Marks (2026-11-17)

        [Test]
        public void TheLevelCarriesTheMissionProfileAndEveryFoundryMark()
        {
            var f = FoundryGen.Generate(4); var lv = f.Level;
            Assert.AreEqual(ProfileId.FoundryBelt, lv.Profile);
            Assert.AreSame(f.Mission, lv.Mission);
            Assert.AreEqual(ProfileId.Undercity, RaidGen.Generate(4).Profile);
            Assert.IsNull(RaidGen.Generate(4).Mission);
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
            int after = 2;   // kinds appended after the Foundry ones: Relay (GDD-D167), Liberation (GDD-D208)
            Assert.AreEqual((int)MarkKind.Relay, n + Enum.GetValues(typeof(FoundryMarkKind)).Length, "Relay is appended right after the Foundry kinds");
            Assert.AreEqual(n + Enum.GetValues(typeof(FoundryMarkKind)).Length + after, Enum.GetValues(typeof(MarkKind)).Length, "MarkKind count (review L4)");
        }
    }
}
