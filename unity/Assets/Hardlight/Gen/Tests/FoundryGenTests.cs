using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Foundry Belt generator (op 2): design/city-planning.md section 12, checks F1 to F14, and the mission sites (TDD-D39). One
    // property per test. FoundryGenTests runs them on RaidGenTests' ten seeds, each generated once for the fixture's read-only tests;
    // FoundryGenSweep (Explicit, category FoundrySweep) runs seeds 1 to 60, section 12's sweep, once per generator change. Run on
    // .NET 8 (NUnit 3) in the cloud thread, all green; the Editor run is the verifier's. A district is 28 M cells: 28 MB a generate.
    public class FoundryGenTests : FoundryChecks
    {
        protected override int[] Seeds => new[] { 1, 2, 3, 4, 5, 6, 7, 8, 42, 1234 };
        protected override bool Cache => true;
    }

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
        [TestCase(4, "7fe35bdcdd19bf7e")]
        [TestCase(42, "07540da84978f8bd")]
        public void MatchesTheRecordedHash(int seed, string hash) =>
            Assert.AreEqual(hash, FoundryGen.Generate(seed).Level.Grid.Hash().ToString("x16"));

        // The layout stream's draw count and a digest of the mission layout (site rects, guard posts, gate plazas and posts), so a
        // change to either stream shows here even when the voxels come out alike. Recorded with the grid pins above.
        [TestCase(4, 103, "2870309115b7be72")]
        [TestCase(42, 101, "0c851623f57c28c1")]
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
            foreach (var g in m.Gates) { Add(g.X); Add(g.Z); Add(g.Seg); Pt(g.Control); foreach (var q in g.Posts) Pt(q); }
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
            Assert.AreEqual((400, 500, 4, 16), (p.ConvoyLenLo, p.ConvoyLenHi, p.ConvoyGates, p.ConvoyLaneW));
            Assert.AreEqual(8, p.MissionTries);
            Assert.AreEqual((55, 63), (p.ExtractR, p.ExtractR + p.DiscMargin));
            Assert.AreEqual((14, 60, 12), (p.DeckY, p.ChimneyH, p.Headroom));
            foreach (var a in p.SiteAnchors) Assert.AreEqual((p.SiteSize, p.SiteSize), (a.W, a.D));
            Assert.AreEqual(p.ConvoyGates, p.GateAt.Length);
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
            Assert.AreEqual(7, p.Zones.Length);
            for (int i = 0; i < p.Zones.Length; i++)
            {
                Assert.IsTrue(p.Zones[i].Area.Inside(p.L, p.D), p.Zones[i].Name);
                for (int j = i + 1; j < p.Zones.Length; j++) Assert.IsFalse(p.Zones[i].Area.Overlaps(p.Zones[j].Area), $"{p.Zones[i].Name} / {p.Zones[j].Name}");
            }
            // the one stated overlap: site 1 shares G2's plaza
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
                            for (int y = 1; y <= p.Headroom; y++)
                                if (g.Get(x, y, z) != 0) Assert.Fail($"seed {f.Level.Seed}: {s.Name} blocked at {x},{y},{z}");
                        }
                }
            }
        }

        // ---- F3 the Convoy route

        [Test]
        public void F3_TheConvoyRouteIsOnePolylineOfTheRightLengthWithItsGatesInOrder()
        {
            var p = P; var r = p.ConvoyRoute;
            for (int i = 1; i < r.Length; i++) Assert.IsFalse(r[i][0] == r[i - 1][0] && r[i][1] == r[i - 1][1], $"vertex {i} repeats");
            for (int i = 1; i < p.GateAt.Length; i++) Assert.Greater(p.GateAt[i], p.GateAt[i - 1], "gates in order");
            Assert.AreEqual(p.ConvoyGates, p.GateAt.Length);
            double len = FilletedLength(p, out string fillet);
            Assert.IsNull(fillet, fillet ?? "");
            Assert.That(len, Is.InRange((double)p.ConvoyLenLo, p.ConvoyLenHi), "filleted length");
            Assert.IsTrue(p.Zones[0].Area.Contains(p.Depot.CX, p.Depot.CZ), "the depot is in the scrap yard");
            Assert.IsTrue(p.Zones[5].Area.Contains(p.Dock.CX, p.Dock.CZ), "the dock is on the quay");
            Assert.IsTrue(p.Depot.Grow(1).Contains(r[0][0], r[0][1]) && p.Dock.Contains(r[r.Length - 1][0], r[r.Length - 1][1]), "depot to dock");
            var m = FoundryGen.Generate(4).Mission;
            Assert.AreEqual(p.ConvoyGates, m.Gates.Length);
            for (int i = 0; i < m.Gates.Length; i++)
            {
                Assert.IsTrue(m.Gates[i].Plaza.Contains(m.Gates[i].X, m.Gates[i].Z), $"gate {i} at its plaza");
                Assert.AreEqual(i == p.TrainGate, m.Gates[i].Train, $"gate {i} train");
            }
        }

        // The polyline's length less what the fillets cut off; each corner's tangent run (R tan(turn / 2)) must fit its two legs.
        static double FilletedLength(DistrictProfile p, out string bad)
        {
            var r = p.ConvoyRoute; bad = null; double len = 0; int n = r.Length;
            var seg = new double[n - 1]; var tan = new double[n]; var turn = new double[n];
            for (int i = 0; i + 1 < n; i++) seg[i] = Math.Sqrt(Sq(r[i + 1][0] - r[i][0]) + Sq(r[i + 1][1] - r[i][1]));
            for (int i = 1; i + 1 < n; i++)
            {
                double a0 = Math.Atan2(r[i][1] - r[i - 1][1], r[i][0] - r[i - 1][0]), a1 = Math.Atan2(r[i + 1][1] - r[i][1], r[i + 1][0] - r[i][0]);
                double t = Math.Abs(a1 - a0); if (t > Math.PI) t = 2 * Math.PI - t;
                turn[i] = t; tan[i] = p.FilletR * Math.Tan(t / 2);
            }
            for (int i = 0; i + 1 < n; i++)
            {
                len += seg[i];
                if (tan[i] + tan[i + 1] > seg[i] + 1e-6) bad = $"segment {i} ({seg[i]:0.0} m) cannot hold its fillets of R {p.FilletR}";
            }
            for (int i = 1; i + 1 < n; i++) len -= 2 * tan[i] - p.FilletR * turn[i];
            return len;
        }

        static double Sq(double v) => v * v;

        // The lane: ConvoyLaneW (truck lane plus two mechs) clear LaneClearH up at every metre of the route, on every seed.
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

        // Every whole metre along the Convoy polyline.
        static List<int[]> LaneSamples(DistrictProfile p)
        {
            var o = new List<int[]>(); var r = p.ConvoyRoute;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                int dx = r[i + 1][0] - r[i][0], dz = r[i + 1][1] - r[i][1], n = Math.Max(Math.Abs(dx), Math.Abs(dz));
                for (int k = 0; k <= n; k++) o.Add(new[] { r[i][0] + (int)Math.Round((double)dx * k / n), r[i][1] + (int)Math.Round((double)dz * k / n) });
            }
            return o;
        }

        // ---- F4 plazas

        [Test, Timeout(900000)]
        public void F4_PlazasAreClearAndApart()
        {
            var p = P; var pl = new Rect2[p.GateAt.Length];
            for (int i = 0; i < pl.Length; i++) pl[i] = FoundryGen.Plaza(p, i);
            for (int i = 0; i < pl.Length; i++)
            {
                Assert.AreEqual((p.PlazaSize[i][0], p.PlazaSize[i][1]), (pl[i].W, pl[i].D), $"plaza {i} size");
                for (int j = i + 1; j < pl.Length; j++) Assert.GreaterOrEqual(pl[i].GapSq(pl[j]), (long)p.PlazaGap * p.PlazaGap, $"plazas {i} and {j}");
                Assert.GreaterOrEqual(pl[i].GapSq(p.Dock), (long)p.PlazaKeyGap * p.PlazaKeyGap, $"plaza {i} and the dock");
                Assert.GreaterOrEqual(pl[i].GapSq(p.Pickup), (long)p.PlazaKeyGap * p.PlazaKeyGap, $"plaza {i} and Pickup");
            }
            Assert.GreaterOrEqual(p.Dock.GapSq(p.Pickup), (long)p.PlazaKeyGap * p.PlazaKeyGap, "dock and Pickup");
            foreach (var f in All())
            {
                var g = f.Level.Grid;
                for (int i = 0; i < pl.Length; i++)
                    for (int z = pl[i].Z0; z < pl[i].Z1; z++)
                        for (int x = pl[i].X0; x < pl[i].X1; x++)
                            for (int y = 1; y <= p.Headroom; y++)
                                if (g.Get(x, y, z) != 0) Assert.Fail($"seed {f.Level.Seed}: plaza {i} blocked at {x},{y},{z}");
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
                    for (int gi = 0; gi < m.Gates.Length; gi++)
                        if (!(i == p.SharedGateSite && gi == p.SharedGate)) Assert.IsFalse(a.Overlaps(m.Gates[gi].Plaza), $"seed {seed} site {i + 1} and gate {gi + 1}");
                    var sup = m.Strike[i].Support;
                    Assert.IsTrue(a.Contains(sup[0], sup[2]), $"seed {seed} site {i + 1} holds its support");
                }
                // the key spots apart from each other
                Assert.IsFalse(p.InsertPad.Overlaps(p.Depot) || p.Depot.Overlaps(p.Dock) || p.InsertPad.Overlaps(p.Dock));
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
                    foreach (var gt in m.Gates) Assert.IsFalse(gt.Plaza.Overlaps(r), $"seed {seed}: a plaza in the reserve {r}");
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
            var meet = new List<Rect2> { p.InsertPad, p.Depot, p.Dock, p.Pickup, p.YardApron };
            for (int i = 0; i < p.GateAt.Length; i++) meet.Add(FoundryGen.Plaza(p, i));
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

        // The lane band (truck lane plus LaneMargin) holds no fall footprint (chimney, pump house, halls, perch gantries) and no spill
        // (a vat's or pit's footprint grown by VatSize). The gallery is exempt: the Convoy draws it with immune legs (section 12).
        [Test]
        public void F13_NoFallOrSpillFootprintInTheLane()
        {
            foreach (var f in All())
            {
                var p = f.Profile; int seed = f.Level.Seed, half = p.TruckLaneW / 2 + p.LaneMargin;
                var foot = new List<(string, Rect2)> { ("chimney", f.ChimneyFall), ("pump house", p.PumpHouse) };
                foreach (var h in f.Halls) foot.Add(("hall", h));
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

        // Seven to nine foundry halls in the canyons, HallMargin off every street, the rail band and every plaza, canyons >= CanyonLo between.
        [Test]
        public void TheCanyonsHoldSevenToNineHallsOffTheStreets()
        {
            foreach (var f in All())
            {
                var p = f.Profile; int seed = f.Level.Seed;
                Assert.That(f.Halls.Count, Is.InRange(p.HallLo, p.HallHi), $"seed {seed}: halls");
                var keep = new List<Rect2>(FoundryGen.RailBand(p));
                foreach (var s in p.Streets) keep.Add(s.Area);
                for (int i = 0; i < p.GateAt.Length; i++) keep.Add(FoundryGen.Plaza(p, i));
                for (int i = 0; i < f.Halls.Count; i++)
                {
                    var h = f.Halls[i];
                    foreach (var k in keep) Assert.IsFalse(h.Grow(p.HallMargin).Overlaps(k), $"seed {seed}: hall {h} within {p.HallMargin} m of {k}");
                    for (int j = i + 1; j < f.Halls.Count; j++)
                        Assert.GreaterOrEqual(h.GapSq(f.Halls[j]), (long)p.CanyonLo * p.CanyonLo, $"seed {seed}: canyon between {h} and {f.Halls[j]}");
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
                Assert.AreEqual((p.ConvoyGates, p.StrikeSites), (gates, sites), $"seed {seed} marks");
                Assert.AreEqual(1, f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Chimney).Count);
                // one owner for Support marks (MissionSites): every gallery leg, the stack, the pump house; pits are Pit, vats only on the deck
                Assert.AreEqual(0, f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Support).Count, $"seed {seed}: FoundryGen adds no Support");
                Assert.AreEqual(p.GalleryLegX.Length + 2, m.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Support).Count, $"seed {seed}: Support marks");
                Assert.AreEqual(f.Pits.Count, f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Pit).Count, $"seed {seed}: Pit marks");
                Assert.IsTrue(f.Marks.FindAll(mk => mk.Kind == FoundryMarkKind.Vat).TrueForAll(mk => mk.Y == p.DeckY), $"seed {seed}: vats stand on the gallery deck");
            }
        }

        // The canyons change between raids: the north row's fourth hall and the second east hall come and go, so the count spans 7 to 9.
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
    }
}
