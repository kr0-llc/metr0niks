using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Foundry Belt's structure pass (design/city-planning.md section 13, Foundry kit slice 4a; FoundryStructure): housing H1 to H6,
    // fillers, roof cover and the conveyor bridge as voxels. K2, K6, K7, K8, K9, K11, K12 and K14 on seeds 1 to 60, one rule per test.
    // Engine-free. F1 to F16 run with the structure on in FoundryGenTests (ten seeds) and FoundryGenSweep (60). A district is 28 MB:
    // every test generates a seed, checks it and lets it go.
    public class FoundryStructureTests
    {
        static DistrictProfile P => DistrictProfile.Foundry;
        // Off: the section 12 district (no structure, and no ground pass, slice F2, which would read other keep-outs without the structure).
        // On is the whole district, the ground pass included, so every K check runs with it; NoGround pins the structure hash alone.
        static DistrictProfile Off { get { var p = DistrictProfile.Foundry; p.Structure = false; p.Ground = false; p.Industry = false; p.Works = false; return p; } }
        static DistrictProfile NoGround { get { var p = DistrictProfile.Foundry; p.Ground = false; p.Industry = false; p.Works = false; return p; } }
        static DistrictProfile NoIndustry { get { var p = DistrictProfile.Foundry; p.Industry = false; p.Works = false; return p; } }   // slice E checks its own K rows (FoundryIndustryTests)
        static IEnumerable<int> Seeds() { for (int s = 1; s <= 60; s++) yield return s; }
        static FoundryLevel On(int seed) => FoundryGen.Generate(seed, 1, NoIndustry);
        static FoundryLevel Without(int seed) => FoundryGen.Generate(seed, 1, Off);
        static double Sq(double v) => v * v;

        // ---- pins

        // Recorded 2026-11-20 in the Editor (Unity 6000.6.5f1, interactive, Mono), cause: Foundry kit slice 4a, the structure pass (housing,
        // fillers, roof cover, the conveyor bridge; kr0 on the Review Desk: q-foundry-kit-housing, q-foundry-kit-roofs, no backwards compatibility).
        // The first Foundry structure record; re-record only with a cause line.
        // Re-recorded 2026-11-20 (Editor batch, Mono), cause: Foundry kit slice 4a review round 2 (integer sight lines, housing off the sight lines and sliding to 12 m lots, H6 on the free part of a slot, H2 party walls, H3 to the map edge, tanks and gates 5 m, fillers 6 m off tenements, the spur fence, flues 24 m off perches). Were 9f837f5ab54558f6, 893fab1a38363a6c.
        // Re-recorded 2026-11-20 (Editor batch, Mono), cause: the main merge ab5d6677 (protocol 30) and Foundry kit slice 4a review round 3 (the cooling towers' south-west fence corner left open, K14; H6 roof cover plant only, no tank, s13 H6). Were 2946eb084150141a, d2f6cffc319656fc.
        // Re-recorded 2026-11-21 (Editor, interactive, Mono), seed 4242 only, cause: the K5 housing colour rule (architect budget ruling item 4,
        // s13 029c26fb): mass colour cycles off every same-kind block within 32 m with the same floors, no new draw, only voxel colours move.
        // Seed 1 did not move. Was 6512ffbeff616764.
        // Re-recorded 2026-11-23 (Editor, Mono, implementer), cause: 1b: Foundry Convoy level (GDD-D183), protocol 45 (ConvoyLevel voxels and the moved dock, quay gate plaza and posts). Were 6144810260d931c2, f7c791688756f964.
        [TestCase(1, "ba4c9f324644d4ba")]
        [TestCase(4242, "65b6ab311a4faa2c")]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void MatchesTheRecordedStructureHash(int seed, string hash)
        {
            string h = FoundryGen.Generate(seed, 1, NoGround).Level.Grid.Hash().ToString("x16");   // the structure alone (slice F2's ground pass pins its own)
            if (hash == "0000000000000000") Assert.Inconclusive($"record in the Editor: seed {seed} = \"{h}\"");
            Assert.AreEqual(hash, h);
        }

        [Test]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void TheStructureIsOnInTheFoundryProfile_AndOffLeavesTheSection12Grid()
        {
            Assert.IsTrue(P.Structure);
            Assert.IsFalse(DistrictProfile.Undercity.Structure, "the Undercity never draws it");
            var off = Without(4);
            Assert.AreEqual(0, off.Housing.Count + off.Fillers.Count + off.RoofCover.Count + off.StructureDraws);
            Assert.IsFalse(off.Bridge.Built);
        }

        [Test]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void TheSameSeedGivesTheSameStructure_AndItDrawsOnItsOwnStream()
        {
            var a = On(7); var b = On(7);
            Assert.AreEqual(a.Level.Grid.Hash(), b.Level.Grid.Hash());
            Assert.AreEqual((a.Housing.Count, a.Fillers.Count, a.RoofCover.Count, a.StructureDraws), (b.Housing.Count, b.Fillers.Count, b.RoofCover.Count, b.StructureDraws));
            Assert.Greater(a.StructureDraws, 0);
        }

        // ---- K2: every section 12 rect, mark, mission spot and draw equals the structure-off value

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K2_EverySection12RectMarkMissionSpotAndDrawIsAsWithoutTheStructure_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed);
                Assert.AreEqual(off.Draws, on.Draws, $"seed {seed}: layout draws");
                CollectionAssert.AreEqual(off.Halls, on.Halls, $"seed {seed}: halls");
                Assert.AreEqual((off.Shed, off.ChimneyFall, off.Tunnel), (on.Shed, on.ChimneyFall, on.Tunnel), $"seed {seed}: shed, fall, tunnel");
                CollectionAssert.AreEqual(off.StateRects, on.StateRects, $"seed {seed}: State rects");
                Assert.AreEqual(Digest(off), Digest(on), $"seed {seed}: pits, perches, every mark and the mission layout");
            }
        }

        // The structure writes only inside its own footprints: every cell that differs from the structure-off grid lies in a housing block (or a
        // filler stack a block cleared), a filler, a roof piece or the bridge.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K2_TheStructureWritesOnlyInsideItsOwnPieces_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var a = on.Level.Grid; var b = off.Level.Grid;
                var mine = new List<Rect2>();
                foreach (var h in on.Housing) { mine.Add(h.Rect); foreach (var s in FoundryStructure.FillerStacks(P)) if (s.Overlaps(h.Rect)) mine.Add(s); }
                foreach (var x in on.Fillers) mine.Add(x.Rect);
                foreach (var x in on.RoofCover) mine.Add(x.Rect);
                if (on.Bridge.Built) { mine.Add(on.Bridge.Rect); if (on.Bridge.Lip.W > 0) mine.Add(on.Bridge.Lip); }   // the landing lip is part of the bridge piece
                foreach (var d in on.Docks) mine.Add(d.Rect);   // slice F2's ground pass: the docks (the cuts are checked below)
                for (int i = 0; i < a.Cells.Length; i++)
                {
                    if (a.Cells[i] == b.Cells[i]) continue;
                    int x = i % a.W, z = (i / a.W) % a.D, y = i / (a.W * a.D);
                    if (y == 0 && FoundryGround.IsCut(on, x, z)) continue;
                    Assert.IsTrue(mine.Exists(r => r.Contains(x, z)), $"seed {seed}: cell {x},{y},{z} changed outside every structure piece");
                    Assert.Greater(y, 0, $"seed {seed}: the street row at {x},{z}");
                }
            }
        }

        static ulong Digest(FoundryLevel f)
        {
            ulong h = 14695981039346656037UL;
            void Add(int v) { unchecked { h = (h ^ (uint)v) * 1099511628211UL; } }
            void Pt(int[] a) { if (a == null) { Add(-1); return; } foreach (int v in a) Add(v); }
            foreach (var c in f.Pits) Pt(c); foreach (var c in f.Perches) Pt(c); foreach (var c in f.BranchPerches) Pt(c);
            foreach (var mk in f.Level.Marks) { Add((int)mk.Kind); Add(mk.X); Add(mk.Y); Add(mk.Z); }
            var m = f.Mission; Add(m.Tries);
            foreach (var s in m.Strike) { Add(s.X); Add(s.Z); Add(s.W); Add(s.D); Pt(s.Support); Pt(s.Perch); Pt(s.Entry); Pt(s.AltEntry); foreach (var q in s.Posts) Pt(q); }
            foreach (var st in m.Stops) { Add((int)st.Kind); Add(st.X); Add(st.Z); Add(st.Arc); Add(st.ArcB); foreach (var q in st.Controls) Pt(q); foreach (var q in st.Posts) Pt(q); }
            foreach (var q in m.LiftPockets) Pt(q); foreach (var q in m.Ambush) Pt(q);
            Pt(m.Barricade); Pt(m.Train); Pt(m.CraneHook); Pt(m.Depot); Pt(m.Dock); Pt(m.Pickup);
            return h;
        }

        // ---- K9: housing only inside H1 to H6, off every keep-out

        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K9_EveryHousingBlockIsInsideItsRectOnTheLattice_AndOffEveryKeepOutAndMark_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var keep = FoundryStructure.HousingKeep(f);
                foreach (var h in f.Housing)
                {
                    var r = h.Rect; string at = $"seed {seed}: H{h.H} {r}";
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
        }

        // ---- K5: housing within 32 m is never alike in both floors and mass colour

        // Seeds where no colour of the kind's palette parts a pair (workshops have 2): seed -> pairs left alike (architect budget ruling,
        // 2026-11-21: pinned and listed). Empty: every seed 1-60 reaches 0.
        static readonly Dictionary<int, int> AlikePinned = new Dictionary<int, int>();

        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K5_SameKindHousingWithin32m_IsNeverAlikeInBothFloorsAndMassColour_Seeds1To60()
        {
            int pairs = 0, both = 0, toned = 0, genSame = 0; var left = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var hs = On(seed).Housing; int same = 0;
                for (int i = 0; i < hs.Count; i++)
                    for (int j = i + 1; j < hs.Count; j++)
                    {
                        if (hs[i].Kind != hs[j].Kind || hs[i].Rect.GapSq(hs[j].Rect) > (long)FoundryStructure.AlikeM * FoundryStructure.AlikeM) continue;
                        pairs++;
                        bool fl = hs[i].Floors != hs[j].Floors, ma = hs[i].Mass != hs[j].Mass;
                        if (fl && ma) both++; else if (fl || ma) toned++; else { same++; left.Append($" seed {seed}: {hs[i].Kind} H{hs[i].H} {hs[i].Rect} / H{hs[j].H} {hs[j].Rect};"); }
                    }
                genSame += same;
                Assert.AreEqual(AlikePinned.TryGetValue(seed, out int pin) ? pin : 0, same, $"seed {seed}: housing alike in floors and mass within 32 m:{left}");
                Assert.AreEqual(same, On(seed).HousingAlike.Count, $"seed {seed}: FoundryStructure logs every pair it could not part");
            }
            string note = $"[gen] K5 housing seeds 1-60: {pairs} same-kind pairs within 32 m: {both} differ in floors and mass, {toned} in one of them (toned: the kit's trim tone is the second field), {genSame} alike in both (genSame){(left.Length > 0 ? ":" + left : "")}";
            TestContext.WriteLine(note);
            Assert.Greater(pairs, 60, note);
        }

        // ---- K8: height caps and the skyline

        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K8_HousingKeepsItsCapsAndStaysUnderHalfAStackOrTowerWithin96m_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var g = f.Level.Grid; var tall = FoundryStructure.Tall(f);
                foreach (var h in f.Housing)
                {
                    string at = $"seed {seed}: H{h.H} {h.Rect} {h.Height} m";
                    bool ten = h.Kind == HousingKind.Tenement;
                    Assert.AreEqual(h.H <= 3, ten, $"{at}: tenements in H1 to H3, workshop blocks in H4 to H6");
                    int bas = ten ? p.TenBase : p.ShopBase, top = ten ? p.TenTop : p.ShopTop;
                    if (h.H == 6)
                    {
                        Assert.LessOrEqual(h.Height, H6NeighbourRoof(seed, f, h.Rect) - p.H6Below, $"{at}: over its lower neighbour's roof less {p.H6Below} (s13 K8)");
                        Assert.GreaterOrEqual(h.Floors, p.HousingMinFloors, at);
                        Assert.GreaterOrEqual(h.Height - bas - h.Floors * p.HousingFloor, top, at);
                        Assert.Less(h.Height - bas - h.Floors * p.HousingFloor, top + p.HousingFloor, $"{at}: the top band takes only what a floor cannot");
                    }
                    else
                    {
                        Assert.LessOrEqual(h.Height, ten ? p.TenCap : p.ShopCap, at);
                        Assert.AreEqual(bas + h.Floors * p.HousingFloor + top, h.Height, $"{at}: base, floors of {p.HousingFloor} m, top band");
                        Assert.That(h.Floors, Is.InRange(ten ? p.TenFloorLo : p.ShopFloorLo, ten ? p.TenFloorHi : p.ShopFloorHi), at);
                        if (ten) CollectionAssert.Contains(new[] { 19, 22, 25 }, h.Height, $"{at}: a tenement is 19, 22 or 25 m (city-planner, slice 4a review)");
                        else Assert.LessOrEqual(h.Height, 16, $"{at}: a workshop block is 16 m at most");
                    }
                    Assert.AreEqual(h.Height, FoundryStructure.TopM(g, h.Rect.X0, h.Rect.Z0), $"{at}: the voxels stand that tall");
                    foreach (var t in tall)
                    {
                        double dx = Math.Max(0, Math.Max(h.Rect.X0 - t[0], t[0] - (h.Rect.X1 - 1))), dz = Math.Max(0, Math.Max(h.Rect.Z0 - t[1], t[1] - (h.Rect.Z1 - 1)));
                        if (Sq(dx) + Sq(dz) <= Sq(p.SkylineR)) Assert.LessOrEqual(h.Height * 2, t[2], $"{at}: over half the {t[2]} m stack or tower at {t[0]},{t[1]}");
                    }
                }
                foreach (var c in f.RoofCover)
                    if (c.House >= 0 && f.Housing[c.House].Kind == HousingKind.Tenement) Assert.LessOrEqual(c.Y + c.Height, p.CoverRoofCap, $"seed {seed}: tenement roof cover {c.Kind} over the cap");
            }
        }

        // From five points on the run's centreline (eye 8.5 m up), the stack top, the tower tops and the uplink tower: every (point, target) line
        // clear with the structure off stays clear with it on (section 13 K8, non-regression; city-planner 2026-11-20). The old three-of-five
        // goal needs a section 12 change: it is logged, not asserted.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K8_EveryRunPointThatSeesASkylineTargetWithoutTheStructureStillSeesIt_Seeds1To60()
        {
            var log = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile;
                var tall = FoundryStructure.Tall(on); var g = on.Level.Grid;
                var targets = new List<(string, double[])> { ("stack", new double[] { tall[0][0] + 0.5, tall[0][2] + 1, tall[0][1] + 0.5, p.Stack.W / 2 + 1 }) };
                for (int i = 1; i < tall.Count; i++) targets.Add(($"tower {tall[i][0]},{tall[i][1]}", new double[] { tall[i][0] + 0.5, tall[i][2] + 1, tall[i][1] + 0.5, p.TowerDHi / 2 + 1 }));
                targets.Add(("uplink", new double[] { p.Spire.CX + 0.5, FoundryStructure.TopM(g, p.Spire.CX, p.Spire.CZ) + 1, p.Spire.CZ + 0.5, p.UplinkW / 2 + 2 }));
                int runZ = p.Streets[0].Area.CZ;
                foreach (var (name, t) in targets)
                {
                    int seen = 0;
                    for (int k = 0; k < 5; k++)
                    {
                        double x = 150 + 100 * k + 0.5, y = 8.5, z = runZ + 0.5;
                        bool clearOn = Clear(on.Level.Grid, x, y, z, t);
                        if (Clear(off.Level.Grid, x, y, z, t)) Assert.IsTrue(clearOn, $"seed {seed}: the structure hides the {name} from run point x {x - 0.5}");
                        if (clearOn) seen++;
                    }
                    if (seen < 3) log.AppendLine($"seed {seed}: {name} in sight from {seen} of 5");
                }
            }
            Console.WriteLine("K8 skyline, the old three-of-five (section 12 alone decides these):\n" + log);
        }

        // A ray from (x, y, z) towards the point over the target's top that meets nothing before it reaches the target's rim.
        static bool Clear(VoxelGrid g, double x, double y, double z, double[] t)
        {
            double dx = t[0] - x, dy = t[1] - y, dz = t[2] - z, len = Math.Sqrt(dx * dx + dy * dy + dz * dz), hd = Math.Sqrt(dx * dx + dz * dz);
            return !g.Raycast((float)x, (float)y, (float)z, (float)dx, (float)dy, (float)dz, (float)(len * (1 - t[3] / hd)), out _, out _, out _);
        }

        // ---- K6: built share of a block edge

        // Section 13 Street wall (city-planner 2026-11-20): housing fronts (a face within 10 m of a street) at least 80 percent. Built: a block of
        // the rect on the cell. Allowed: front cells inside a mark's 10 m ring or a Housing keep-out (FoundryStructure.HeldCell: the keep
        // list, a zone, the band, a sight or skyline line under the cap), logged per rect; then one alley of at most 8 m per 48 m of front
        // (or part), spent on the unbuilt runs in order. Every other unbuilt cell is a miss, a run shorter than the smallest lot included.
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K6_HousingFrontsAreBuilt80Percent_Seeds1To60()
        {
            var log = new StringBuilder(); var fail = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var row = new StringBuilder($"seed {seed}:");
                var keep = FoundryStructure.HousingKeep(f); var lines = FoundryStructure.AllLines(f); var tall = FoundryStructure.Tall(f);
                for (int i = 0; i < p.HousingAt.Length; i++)
                {
                    var r = p.HousingAt[i]; int cap0 = p.HousingTenement[i] ? p.TenCap : p.ShopCap;
                    foreach (var (face, street) in Fronts(p, r))
                    {
                        bool alongX = face.W > face.D; int a0 = alongX ? face.X0 : face.Z0, a1 = alongX ? face.X1 : face.Z1, n = a1 - a0;
                        var state = new int[n];                                  // 1 built, 2 held (allowed), 0 unbuilt
                        int held = 0;
                        for (int a = a0; a < a1; a++)
                        {
                            int x = alongX ? a : face.X0, z = alongX ? face.Z0 : a;
                            if (f.Housing.Exists(h => h.H == i + 1 && h.Rect.Contains(x, z))) state[a - a0] = 1;
                            else if (FoundryStructure.HeldCell(f, keep, lines, FoundryStructure.SkyCap(p, tall, new Rect2(x, z, x + 1, z + 1), cap0), x, z)) { state[a - a0] = 2; held++; }
                        }
                        int alleys = (n + 47) / 48, misses = 0;
                        for (int k = 0; k < n;)
                        {
                            if (state[k] != 0) { k++; continue; }
                            int e = k; while (e < n && state[e] == 0) e++;
                            if (e - k <= 8 && alleys > 0) alleys--; else misses += e - k;
                            k = e;
                        }
                        int built = 0; foreach (int st in state) if (st == 1) built++;
                        int pc = (n - misses) * 100 / n; row.Append($" H{i + 1} {street} {pc}% (built {built}, held {held} of {n})");   // built alone, logged (review round 2)
                        if (pc < 80) fail.AppendLine($"seed {seed}: H{i + 1} front on the {street} {pc}%, held {held} of {n}");
                    }
                }
                log.AppendLine(row.ToString());
            }
            Console.WriteLine(log.ToString());
            if (fail.Length > 0) Assert.Fail("K6 housing built share:\n" + fail + "\n" + log);
        }

        // Hall rows at least 70 percent: the avenue (south row), the canyon street (west faces) and the north street, measured within 10 m of
        // the north row's own face line (its faces stand 16-33 m off the street; city-planner 2026-11-20). Allowed: the canyons between
        // buildings (at most CanyonHi) and the front cells within HallMargin of a rail band (a level crossing, the spur along the avenue row; not
        // capped at CanyonHi, each run at most its band plus 2 x HallMargin and logged with its width; s13 K6, round 2); H6 counts as built.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K6_HallRowsAreBuilt70Percent_Avenue_CanyonStreet_NorthStreetAtItsFaceLine_Seeds1To60()
        {
            var log = new StringBuilder(); var fail = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var f = On(seed); var row = new StringBuilder($"seed {seed}:");
                foreach (var (name, samples) in HallFronts(f))
                {
                    int built = 0, n = 0;
                    foreach (var s in samples) { if (s < 0) continue; n++; if (s > 0) built++; }
                    int pc = n == 0 ? 100 : built * 100 / n; row.Append($" {name} {pc}%");
                    if (pc < 70) fail.AppendLine($"seed {seed}: hall row on the {name} {pc}%");
                    // each rail-held run (section 13 K6: within HallMargin of a rail band) is no wider than its band plus 2 x HallMargin
                    var ca = f.Profile.CanyonArea; var rail = FoundryGen.RailBand(f.Profile); int hm = f.Profile.HallMargin;
                    for (int i = 0; i < samples.Length; )
                    {
                        if (samples[i] != -2) { i++; continue; }
                        int j = i; while (j < samples.Length && samples[j] == -2) j++;
                        int x0 = ca.X0 + i, x1 = ca.X0 + j, band = 0;
                        foreach (var rb in rail) if (rb.X0 - hm < x1 && x0 < rb.X1 + hm) band = Math.Max(band, rb.W);
                        row.Append($" [rail-held x {x0}-{x1} {x1 - x0} m, band x extent {band} m]");
                        if (x1 - x0 > band + 2 * hm) fail.AppendLine($"seed {seed}: {name}: rail-held run x {x0}-{x1} ({x1 - x0} m) wider than its {band} m band plus 2 x {hm}");
                        i = j;
                    }
                }
                log.AppendLine(row.ToString());
            }
            Console.WriteLine(log.ToString());
            if (fail.Length > 0) Assert.Fail("K6 hall rows:\n" + fail + "\n" + log);
        }

        // The north street is measured at the north row's face line, so the kit builds nothing in the strip between that line and the street
        // (section 13 Street wall): no housing block, filler, roof piece or bridge overlaps it.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K6_NothingIsBuiltBetweenTheNorthRowsFaceLineAndTheNorthStreet_Seeds1To60()
        {
            int seen = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var ca = p.CanyonArea; int face = int.MinValue, ns = p.Streets[2].Area.Z0;
                Assert.AreEqual("north street", p.Streets[2].Name);
                foreach (var h in f.Halls) if (ca.Contains(h.X0, h.Z0) && h.Z0 != ca.Z0) face = Math.Max(face, h.Z1);
                if (face == int.MinValue || face >= ns) continue;
                seen++;
                var strip = new Rect2(ca.X0, face, ca.X1, ns); string at = $"seed {seed}: strip {strip}";
                foreach (var h in f.Housing) Assert.IsFalse(h.Rect.Overlaps(strip), $"{at}: H{h.H} {h.Rect}");
                foreach (var x in f.Fillers) Assert.IsFalse(x.Rect.Overlaps(strip), $"{at}: {x.Kind} {x.Rect}");
                foreach (var c in f.RoofCover) Assert.IsFalse(c.Rect.Overlaps(strip), $"{at}: {c.Kind} {c.Rect}");
                if (f.Bridge.Built) Assert.IsFalse(f.Bridge.Rect.Overlaps(strip), $"{at}: the bridge {f.Bridge.Rect}");
            }
            Console.WriteLine($"north strip checked on {seen} of 60 seeds");
            Assert.Greater(seen, 0, "no seed of 1 to 60 has a strip between the north row's face line and the north street");
        }

        // The faces of a housing rect that lie within 10 m of a street, as one-cell strips just inside the rect.
        static IEnumerable<(Rect2, string)> Fronts(DistrictProfile p, Rect2 r)
        {
            foreach (var st in p.Streets)
            {
                var a = st.Area;
                if (a.Z0 < r.Z1 && r.Z0 < a.Z1)
                {
                    if (a.X0 >= r.X1 && a.X0 - r.X1 <= 10) yield return (new Rect2(r.X1 - 1, r.Z0, r.X1, r.Z1), st.Name);
                    if (a.X1 <= r.X0 && r.X0 - a.X1 <= 10) yield return (new Rect2(r.X0, r.Z0, r.X0 + 1, r.Z1), st.Name);
                }
                if (a.X0 < r.X1 && r.X0 < a.X1)
                {
                    if (a.Z0 >= r.Z1 && a.Z0 - r.Z1 <= 10) yield return (new Rect2(r.X0, r.Z1 - 1, r.X1, r.Z1), st.Name);
                    if (a.Z1 <= r.Z0 && r.Z0 - a.Z1 <= 10) yield return (new Rect2(r.X0, r.Z0, r.X1, r.Z0 + 1), st.Name);
                }
            }
        }

        // The hall rows' fronts, one sample a metre: 1 built, 0 a miss, -1 allowed (a canyon of at most CanyonHi between two counted buildings),
        // -2 allowed and rail-held (within HallMargin of a rail band). A building counts when its face lies within 10 m of the line: the avenue's edge, the canyon street's edge, the
        // north row's face line (its northernmost face).
        static IEnumerable<(string, int[])> HallFronts(FoundryLevel f)
        {
            var p = f.Profile; var ca = p.CanyonArea; var rail = FoundryGen.RailBand(p);
            var south = new List<Rect2>(); var north = new List<Rect2>(); var all = new List<Rect2>();
            foreach (var h in f.Halls) if (ca.Contains(h.X0, h.Z0)) { (h.Z0 == ca.Z0 ? south : north).Add(h); all.Add(h); }
            foreach (var h in f.Housing) if (h.H == 6) { all.Add(h.Rect); (h.Rect.Z0 < (ca.Z0 + ca.Z1) / 2 ? south : north).Add(h.Rect); }
            int ave = p.Streets[1].Area.Z1, cs = p.Streets[7].Area.X1, face = int.MinValue;
            foreach (var h in f.Halls) if (ca.Contains(h.X0, h.Z0) && h.Z0 != ca.Z0) face = Math.Max(face, h.Z1);
            yield return ("avenue", AlongX(p, rail, south, ca, b => b.Z0 - ave <= 10, ca.Z0));
            if (face != int.MinValue) yield return ("north street (face line)", AlongX(p, rail, north, ca, b => face - b.Z1 <= 10, face - p.HallDLo));
            var c = new int[ca.D];
            for (int z = ca.Z0; z < ca.Z1; z++)
            {
                int k = z - ca.Z0;
                if (all.Exists(b => b.Z0 <= z && z < b.Z1 && b.X0 - cs <= 10)) { c[k] = 1; continue; }
                int s = int.MinValue, n = int.MaxValue;
                foreach (var b in all) { if (b.X0 - cs > 10) continue; if (b.Z1 <= z) s = Math.Max(s, b.Z1); if (b.Z0 > z) n = Math.Min(n, b.Z0); }
                c[k] = s != int.MinValue && n != int.MaxValue && n - s <= p.CanyonHi ? -1 : 0;
            }
            yield return ("canyon street", c);
        }

        static int[] AlongX(DistrictProfile p, List<Rect2> rail, List<Rect2> row, Rect2 ca, Predicate<Rect2> counts, int z0)
        {
            var a = new int[ca.W];
            for (int x = ca.X0; x < ca.X1; x++)
            {
                int k = x - ca.X0;
                if (row.Exists(b => b.X0 <= x && x < b.X1 && counts(b))) { a[k] = 1; continue; }
                if (rail.Exists(rb => rb.Grow(p.HallMargin).Overlaps(new Rect2(x, z0, x + 1, z0 + p.HallDLo)))) { a[k] = -2; continue; }   // rail-held: a level crossing or the spur, no hall fits
                int w = int.MinValue, e = int.MaxValue;
                foreach (var b in row) { if (!counts(b)) continue; if (b.X1 <= x) w = Math.Max(w, b.X1); if (b.X0 > x) e = Math.Min(e, b.X0); }
                a[k] = w != int.MinValue && e != int.MaxValue && e - w <= p.CanyonHi ? -1 : 0;
            }
            return a;
        }

        // ---- K7: the conveyor bridge

        // Its shape: BridgeW wide, BridgeT deep, a span of at most BridgeSpanMax, the top flush with the lower hall roof and the other end (its
        // sawtooth included) within RoofClimb, the underside BridgeUnder or more; at most one; some seeds have one.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K7_TheBridgeIsFlushWithTheLowerRoof_TheOtherWithinAClimb_Underside14_Span25_Seeds1To60()
        {
            int n = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var b = f.Bridge; var g = f.Level.Grid;
                if (!b.Built) continue;
                n++; string at = $"seed {seed}: bridge {b.Rect}";
                Rect2 s = f.Halls[b.South], nh = f.Halls[b.North];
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
            }
            Console.WriteLine($"bridge on {n} of seeds 1 to 60");
            Assert.Greater(n, 0, "no seed of 1 to 60 has a bridge");
        }

        // Where: from a south-row hall to the facing north-row hall, east of the canyon street (never over x 188-212), the halls overlapping in x by
        // the bridge plus BridgeEdgeIn each side, over no lane or plaza cell.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K7_TheBridgeSpansTheHallRowCanyon_EastOfTheCanyonStreet_OverNoLaneOrPlaza_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var b = f.Bridge;
                if (!b.Built) continue;
                string at = $"seed {seed}: bridge {b.Rect}"; Rect2 s = f.Halls[b.South], n = f.Halls[b.North];
                Assert.AreEqual(p.CanyonArea.Z0, s.Z0, $"{at}: from the south row");
                Assert.Greater(n.Z0, s.Z1, $"{at}: to the north row");
                Assert.IsTrue(b.Rect.Z0 >= s.Z1 && b.Rect.Z1 <= n.Z0, $"{at}: inside the canyon between them");
                Assert.GreaterOrEqual(b.Rect.X0, Math.Max(s.X0, n.X0) + p.BridgeEdgeIn, $"{at}: overlap west");
                Assert.LessOrEqual(b.Rect.X1, Math.Min(s.X1, n.X1) - p.BridgeEdgeIn, $"{at}: overlap east");
                Assert.GreaterOrEqual(Math.Min(s.X1, n.X1) - Math.Max(s.X0, n.X0), p.BridgeW + 2 * p.BridgeEdgeIn, $"{at}: halls overlap");
                var cs = p.Streets[7].Area;
                Assert.GreaterOrEqual(b.Rect.X0, cs.X1, $"{at}: over the canyon street");
                foreach (var l in FoundryStructure.LaneBand(p)) Assert.IsFalse(l.Overlaps(b.Rect), $"{at}: over the lane {l}");
                foreach (var pl in p.StopPlaza) Assert.IsFalse(pl.Overlaps(b.Rect), $"{at}: over the plaza {pl}");
                foreach (var st in p.Streets) Assert.IsFalse(st.Area.Overlaps(b.Rect), $"{at}: over the {st.Name}");
            }
        }

        // Its ends stand BridgeMarkM off every mark, and the bridge hangs from one hall: it touches that one and stops a joint (1 to BridgeJointMax
        // m) short of the other, outside the other hall's 8 m chunk cell.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K7_TheBridgeEndsAreOffEveryMark_AndItHangsFromOneHall_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var b = f.Bridge; var g = f.Level.Grid;
                if (!b.Built) continue;
                string at = $"seed {seed}: bridge {b.Rect}"; Rect2 s = f.Halls[b.South], n = f.Halls[b.North];
                var e0 = new Rect2(b.Rect.X0, s.Z1 - p.BridgeW, b.Rect.X1, s.Z1); var e1 = new Rect2(b.Rect.X0, n.Z0, b.Rect.X1, n.Z0 + p.BridgeW);
                foreach (var mk in f.Level.Marks)
                    Assert.IsFalse(e0.Grow(p.BridgeMarkM).Contains(mk.X, mk.Z) || e1.Grow(p.BridgeMarkM).Contains(mk.X, mk.Z), $"{at}: an end within {p.BridgeMarkM} m of {mk.Kind} {mk.X},{mk.Z}");
                Assert.That(b.Joint, Is.InRange(1, p.BridgeJointMax), at);
                if (b.HeldSouth)
                {
                    Assert.AreEqual(s.Z1, b.Rect.Z0, $"{at}: touches the south hall");
                    Assert.AreEqual(b.Joint, (b.Lip.W > 0 ? b.Lip.Z0 : n.Z0) - b.Rect.Z1, $"{at}: the joint (to the landing lip when there is one)");
                    Assert.Less((b.Rect.Z1 - 1) / p.BridgeChunk, n.Z0 / p.BridgeChunk, $"{at}: the joint end outside the north hall's chunk cell");
                }
                else
                {
                    Assert.AreEqual(n.Z0, b.Rect.Z1, $"{at}: touches the north hall");
                    Assert.AreEqual(b.Joint, b.Rect.Z0 - (b.Lip.W > 0 ? b.Lip.Z1 : s.Z1), $"{at}: the joint (to the landing lip when there is one)");
                    Assert.Greater(b.Rect.Z0 / p.BridgeChunk, (s.Z1 - 1) / p.BridgeChunk, $"{at}: the joint end outside the south hall's chunk cell");
                }
                Assert.AreEqual(b.Rect.X0 / p.BridgeChunk, (b.Rect.X1 - 1) / p.BridgeChunk, $"{at}: one chunk column");
            }
        }

        // ---- K7, fix round W: the landing lip and the bridge on every seed whose halls allow one (design/city-planning.md s13 K7)

        static IEnumerable<(int seed, int alert)> SeedAlerts()
        {
            for (int s = 1; s <= 60; s++) for (int a = 1; a <= 3; a++) yield return (s, a);
            for (int a = 1; a <= 3; a++) yield return (4242, a);   // `strike 4242` plays its own alert
        }

        // The independent pair check (s13 K7, written from the rule, not from FoundryStructure): a south-row and a facing north-row hall, a span of
        // 1-25 m, the lower roof 14 m or more over the street plus the deck, the other roof and its tooth within the climb, an x position on the
        // lattice in one 8 m chunk column with BridgeEdgeIn each side, both ends and the lip 8 m off every mark, the bridge and lip over no lane,
        // plaza or street cell and east of the canyon street. Read on the finished grid (hall roof edges carry no cover); the solid-span gate is
        // the generator's alone (the grid it reads is gone), so a pair that passes here and is refused there must name that gate.
        static bool PairPasses(FoundryLevel f, Rect2 s, Rect2 n)
        {
            var p = f.Profile; var g = f.Level.Grid; int C = p.BridgeChunk, span = n.Z0 - s.Z1;
            if (span < 1 || span > p.BridgeSpanMax) return false;
            int hs = FoundryStructure.TopM(g, s.X0 + 1, s.Z1 - 1), hn = FoundryStructure.TopM(g, n.X0 + 1, n.Z0 + p.ToothD), top = Math.Min(hs, hn);
            if (hs - top > p.RoofClimb || hn + p.ToothH - top > p.RoofClimb || top - p.BridgeT < p.BridgeUnder) return false;
            int jS = n.Z0 % C == 0 ? 1 : n.Z0 % C, jN = s.Z1 % C == 0 ? 1 : C - s.Z1 % C;   // the free end at the far hall's cell edge
            bool held = jS <= jN; int j = held ? jS : jN, joint = j > p.BridgeJointMax ? p.BridgeLipJoint : j;
            int z0 = held ? s.Z1 : s.Z1 + j, z1 = held ? n.Z0 - j : n.Z0;
            var lanes = FoundryStructure.LaneBand(p);
            for (int bx = Math.Max(s.X0, n.X0) + p.BridgeEdgeIn; bx + p.BridgeW + p.BridgeEdgeIn <= Math.Min(s.X1, n.X1); bx++)
            {
                if (bx % p.Lattice != 0 || bx / C != (bx + p.BridgeW - 1) / C) continue;
                var r = new Rect2(bx, z0, bx + p.BridgeW, z1);
                var lip = j > p.BridgeJointMax ? (held ? new Rect2(bx, z1 + joint, bx + p.BridgeW, n.Z0) : new Rect2(bx, s.Z1, bx + p.BridgeW, z0 - joint)) : new Rect2(bx, z0, bx + p.BridgeW, z0);
                var e0 = new Rect2(bx, s.Z1 - p.BridgeW, bx + p.BridgeW, s.Z1); var e1 = new Rect2(bx, n.Z0, bx + p.BridgeW, n.Z0 + p.BridgeW);
                bool bad = false;
                foreach (var mk in f.Level.Marks) if (e0.Grow(p.BridgeMarkM).Contains(mk.X, mk.Z) || e1.Grow(p.BridgeMarkM).Contains(mk.X, mk.Z) || (lip.D > 0 && lip.Grow(p.BridgeMarkM).Contains(mk.X, mk.Z))) bad = true;
                var no = new List<Rect2>(lanes); no.AddRange(p.StopPlaza); foreach (var st in p.Streets) no.Add(st.Area);
                foreach (var q in no) if (q.Overlaps(r) || (lip.D > 0 && q.Overlaps(lip))) bad = true;
                if (r.X0 < p.Streets[7].Area.X1) bad = true;
                if (!bad) return true;
            }
            return false;
        }

        // The diagnostic table (fix round W, item a): for seeds 1-60 x alerts 1-3 and 4242, every hall pair and the first gate it fails. A raw
        // joint over 3 m is never a gate now (the lip closes it); a seed is bare only when no pair passes the other gates, and each bare seed x
        // alert is listed with its gates. Before the lip, a seed built only when a pair passed with a 1-3 m raw joint (counted as "before").
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K7_BridgeDiagnostic_EverySeedWhosePairsPassBuilds_BareSeedsListed_Seeds1To60_Alerts1To3_And4242()
        {
            var lines = new List<string>(); var log = new StringBuilder(); int total = 0, before = 0, after = 0, lipped = 0;
            FoundryStructure.BridgeTrace = lines.Add;
            try
            {
                foreach (var (seed, alert) in SeedAlerts())
                {
                    lines.Clear();
                    var f = FoundryGen.Generate(seed, 1, DistrictProfile.Foundry, alert); var b = f.Bridge; total++;
                    bool plain = lines.Exists(l => l.EndsWith(": passes")), any = plain || lines.Exists(l => l.EndsWith("passes with a landing lip"));
                    if (plain) before++;
                    if (b.Built) after++;
                    if (b.Built && b.Lip.W > 0) lipped++;
                    string at = $"seed {seed} alert {alert}";
                    Assert.AreEqual(any, b.Built, $"{at}: built exactly when a pair passes:\n  " + string.Join("\n  ", lines));
                    if (b.Built) Assert.AreEqual(!plain, b.Lip.W > 0, $"{at}: a lip only when no pair passes with a 1-3 m raw joint");
                    if (!b.Built) log.AppendLine($"{at}: bare\n  " + string.Join("\n  ", lines));
                    // the independent check agrees with the generator's gates (but for the solid span it alone can see)
                    var ca = f.Profile.CanyonArea;
                    foreach (var l in lines)
                    {
                        int si = int.Parse(l.Substring(1, l.IndexOf(' ') - 1)), ni = int.Parse(l.Substring(l.IndexOf(" N") + 2, l.IndexOf(' ', l.IndexOf(" N") + 2) - l.IndexOf(" N") - 2));
                        bool gen = l.Contains("passes"), mine = PairPasses(f, f.Halls[si], f.Halls[ni]);
                        if (mine && !gen) StringAssert.Contains("a solid cell", l, $"{at}: the independent check passes {l}");
                        if (gen) Assert.IsTrue(mine, $"{at}: the generator passes a pair the independent check refuses: {l}");
                    }
                }
            }
            finally { FoundryStructure.BridgeTrace = null; }
            Console.WriteLine($"conveyor bridge on {after} of {total} seed x alerts (before the landing lip: {before}; with a lip: {lipped})\n" + log);
            Assert.GreaterOrEqual(after, before);
        }

        // The lip (s13 K7): in the far hall's own 8 m cell only, against its wall, the bridge's x, top flush with the deck and solid down to the
        // bridge's underside, 1-3 m from the bridge end (the joint), 8 m off every mark, over no lane, plaza or street cell. Seeds 1-60.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K7_TheLandingLip_LiesInTheFarHallsCell_FlushWithTheDeck_OneToThreeMetresFromTheBridge_Seeds1To60()
        {
            int lips = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var b = f.Bridge; var g = f.Level.Grid; var lp = b.Lip;
                if (!b.Built || lp.W == 0) continue;
                lips++; string at = $"seed {seed}: lip {lp} bridge {b.Rect}"; Rect2 s = f.Halls[b.South], n = f.Halls[b.North]; int C = p.BridgeChunk;
                Assert.AreEqual((b.Rect.X0, b.Rect.X1), (lp.X0, lp.X1), $"{at}: the bridge's x");
                if (b.HeldSouth)
                {
                    Assert.AreEqual(n.Z0, lp.Z1, $"{at}: against the north hall's wall");
                    Assert.AreEqual(n.Z0 / C, lp.Z0 / C, $"{at}: in the north hall's 8 m cell");
                    Assert.AreEqual(b.Joint, lp.Z0 - b.Rect.Z1, $"{at}: the joint");
                }
                else
                {
                    Assert.AreEqual(s.Z1, lp.Z0, $"{at}: against the south hall's wall");
                    Assert.AreEqual((s.Z1 - 1) / C, (lp.Z1 - 1) / C, $"{at}: in the south hall's 8 m cell");
                    Assert.AreEqual(b.Joint, b.Rect.Z0 - lp.Z1, $"{at}: the joint");
                }
                Assert.That(b.Joint, Is.InRange(1, p.BridgeJointMax), at);
                for (int z = lp.Z0; z < lp.Z1; z++)
                    for (int x = lp.X0; x < lp.X1; x++)
                    {
                        Assert.AreEqual(b.Top, FoundryStructure.TopM(g, x, z), $"{at}: flush at {x},{z}");
                        for (int y = b.Bottom + 1; y <= b.Top; y++) Assert.AreNotEqual(0, g.Get(x, y, z), $"{at}: solid at {x},{y},{z}");
                        for (int y = 1; y <= b.Bottom; y++) Assert.AreEqual(0, g.Get(x, y, z), $"{at}: open under it at {x},{y},{z}");
                    }
                foreach (var mk in f.Level.Marks) Assert.IsFalse(lp.Grow(p.BridgeMarkM).Contains(mk.X, mk.Z), $"{at}: within {p.BridgeMarkM} m of {mk.Kind}");
                foreach (var l in FoundryStructure.LaneBand(p)) Assert.IsFalse(l.Overlaps(lp), $"{at}: over the lane");
                foreach (var pl in p.StopPlaza) Assert.IsFalse(pl.Overlaps(lp), $"{at}: over a plaza");
                foreach (var st in p.Streets) Assert.IsFalse(st.Area.Overlaps(lp), $"{at}: over the {st.Name}");
            }
            Console.WriteLine($"landing lips on {lips} of seeds 1 to 60");
        }

        // ---- K11: honest cover

        // Rule 2: every cover piece the structure adds (over 1.5 m tall and 1 m wide) is voxels, solid through its whole box.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K11_EveryCoverPieceIsVoxels_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var g = f.Level.Grid;
                foreach (var c in f.RoofCover) Solid(g, c.Rect, c.Y, c.Height, $"seed {seed}: roof {c.Kind} {c.Rect}");
                foreach (var x in f.Fillers) Solid(g, x.Rect, 0, x.Height, $"seed {seed}: {x.Kind} {x.Rect}");
                foreach (var h in f.Housing) Solid(g, h.Rect, 0, h.Height, $"seed {seed}: H{h.H} {h.Rect}");
            }
        }

        static void Solid(VoxelGrid g, Rect2 r, int y0, int h, string at)
        {
            for (int z = r.Z0; z < r.Z1; z++)
                for (int x = r.X0; x < r.X1; x++)
                    for (int y = y0 + 1; y <= y0 + h; y++)
                        if (g.Get(x, y, z) == 0) Assert.Fail($"{at}: empty at {x},{y},{z}");
        }

        // Rule 3 for S cover: no roof piece stands on a line from a Perch, SniperSpot or Turret mark to the lane (both branches, within
        // SightLaneR) or the disc, or on a skyline line (integer sampling, as the generator).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K11_NoRoofCoverCrossesASniperPerchOrTurretLineToTheLaneOrTheDisc_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var lines = FoundryStructure.AllLines(f);
                Assert.Greater(lines.Count, 0);
                foreach (var c in f.RoofCover)
                    foreach (var s in lines)
                        Assert.IsFalse(FoundryStructure.Crosses(s, c.Rect, c.Y, c.Y + c.Height), $"seed {seed}: {c.Kind} {c.Rect} on the line from {s[0] / 16},{s[1] / 16},{s[2] / 16}");
            }
        }

        // Housing (section 13 Housing, H1 "off their sight lines"): no block crosses a Perch, SniperSpot or Turret line to the lane or the
        // disc, or a skyline line, anywhere from the street to its roof.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K11_NoHousingBlockCrossesASniperPerchOrTurretLine_Seeds1To60()
        {
            int lanes = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var lines = FoundryStructure.AllLines(f);
                foreach (var h in f.Housing)
                    foreach (var s in lines)
                        Assert.IsFalse(FoundryStructure.Crosses(s, h.Rect, 0, h.Height + 1), $"seed {seed}: H{h.H} {h.Rect} on the line from {s[0] / 16},{s[1] / 16},{s[2] / 16}");
                lanes += FoundryStructure.SightLines(f).Count;
            }
            Assert.Greater(lanes, 60 * 10, "the lane lines are there");
        }

        // K11 by the voxels, apart from the generator's sampler (review round 2): from each Perch, SniperSpot and Turret mark (eye 3.5 m over
        // it), a float voxel raycast (VoxelGrid.Raycast) to the terminal, to the disc's edge towards the mark and to the lanes (both Convoy
        // branches walked here every 6 m, within SightLaneR), each ending 2.5 m up: every ray clear with the structure off stays clear with it on.
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K11_EveryPerchSniperAndTurretRayClearWithoutTheStructureStaysClear_VoxelRaycast_Seeds1To60()
        {
            int rays = 0, clear = 0;
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile;
                double tx = p.T[0] + 0.5, tz = p.T[1] + 0.5, R = p.SightLaneR;
                var lane = new List<double[]>();
                foreach (var q in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
                    for (int k = 0; k + 1 < q.Length; k++)
                    {
                        double dx = q[k + 1][0] - q[k][0], dz = q[k + 1][1] - q[k][1]; int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dz * dz) / 6));
                        for (int i = 0; i <= n; i++) lane.Add(new[] { q[k][0] + dx * i / n + 0.5, q[k][1] + dz * i / n + 0.5 });
                    }
                foreach (var m in on.Level.Marks)
                {
                    if (m.Kind != MarkKind.SniperSpot && m.Kind != MarkKind.Perch && m.Kind != MarkKind.Turret) continue;
                    double ex = m.X + 0.5, ey = m.Y + 3.5, ez = m.Z + 0.5;
                    var ends = new List<double[]> { new[] { tx, tz } };
                    double hx = ex - tx, hz = ez - tz, hd = Math.Sqrt(hx * hx + hz * hz);
                    if (hd > 1) ends.Add(new[] { tx + hx * p.SightDiscOut / hd, tz + hz * p.SightDiscOut / hd });
                    foreach (var l in lane) if (Sq(l[0] - ex) + Sq(l[1] - ez) <= R * R) ends.Add(l);
                    foreach (var e in ends)
                    {
                        rays++;
                        if (!Ray(off.Level.Grid, ex, ey, ez, e[0], 2.5, e[1])) continue;
                        clear++;
                        Assert.IsTrue(Ray(on.Level.Grid, ex, ey, ez, e[0], 2.5, e[1]), $"seed {seed}: {m.Kind} {m.X},{m.Y},{m.Z} to {e[0]:0.#},{e[1]:0.#} clear without the structure, blocked with it");
                    }
                }
            }
            Console.WriteLine($"K11 voxel rays: {rays}, {clear} clear without the structure");
            Assert.Greater(clear, 60 * 10, "the rays are there");
        }

        // A ray from (x, y, z) to (x1, y1, z1) that meets no voxel before it.
        static bool Ray(VoxelGrid g, double x, double y, double z, double x1, double y1, double z1)
        {
            double dx = x1 - x, dy = y1 - y, dz = z1 - z, len = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            return !g.Raycast((float)x, (float)y, (float)z, (float)dx, (float)dy, (float)dz, (float)len, out _, out _, out _);
        }

        // The fixed-point sampler: a line through a box crosses it, one beside or over it does not, at either end of a long line.
        [Test]
        public void Crosses_IsIntegerAndFindsABoxOnTheLine()
        {
            long F = FoundryStructure.Fx;
            var s = new[] { 0 * F, 20 * F, 0 * F, 100 * F, 0 * F, 100 * F };
            Assert.IsTrue(FoundryStructure.Crosses(s, new Rect2(49, 49, 51, 51), 9, 11));
            Assert.IsFalse(FoundryStructure.Crosses(s, new Rect2(60, 40, 62, 42), 0, 20));
            Assert.IsFalse(FoundryStructure.Crosses(s, new Rect2(49, 49, 51, 51), 12, 20));
            Assert.AreEqual(1000, FoundryStructure.ISqrt(1000000)); Assert.AreEqual(999, FoundryStructure.ISqrt(999999));
        }

        // ---- K12: roofs

        // Every roof piece stands CoverEdgeIn inside its roof, CoverMarkM off every mark and the bridge, on a level roof; nothing on the shed,
        // whose roof stays flat; flues only on halls, tanks, shacks and plant only on housing, shacks only on tenements.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K12_RoofCoverKeepsThe4mRingAndThe8mMarkRing_TheShedStaysFlat_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var g = f.Level.Grid;
                foreach (var c in f.RoofCover)
                {
                    string at = $"seed {seed}: {c.Kind} {c.Rect}";
                    var roof = c.Hall >= 0 ? f.Halls[c.Hall] : f.Housing[c.House].Rect;
                    Assert.AreEqual(c.Kind == RoofPieceKind.FlueStack, c.Hall >= 0, $"{at}: flues on halls only");
                    if (c.Kind == RoofPieceKind.Shack) Assert.AreEqual(HousingKind.Tenement, f.Housing[c.House].Kind, $"{at}: shacks on tenements only");
                    var inner = roof.Grow(-p.CoverEdgeIn);
                    Assert.IsTrue(inner.Contains(c.Rect.X0, c.Rect.Z0) && inner.Contains(c.Rect.X1 - 1, c.Rect.Z1 - 1), $"{at}: inside the {p.CoverEdgeIn} m ring of {roof}");
                    Assert.IsFalse(c.Rect.Overlaps(f.Shed), $"{at} on the shed");
                    foreach (var mk in f.Level.Marks) Assert.IsFalse(c.Rect.Grow(p.CoverMarkM).Contains(mk.X, mk.Z), $"{at}: within {p.CoverMarkM} m of {mk.Kind} {mk.X},{mk.Z}");
                    if (f.Bridge.Built) Assert.IsFalse(c.Rect.Grow(p.CoverMarkM).Overlaps(f.Bridge.Rect) || (f.Bridge.Lip.W > 0 && c.Rect.Grow(p.CoverMarkM).Overlaps(f.Bridge.Lip)), $"{at}: by the bridge end or its lip");
                    foreach (var mk in f.Level.Marks) if (mk.Kind == MarkKind.Perch || mk.Kind == MarkKind.SniperSpot) Assert.IsFalse(c.Rect.Grow(p.CoverPerchM).Contains(mk.X, mk.Z), $"{at}: a launch pad {p.CoverPerchM} m from {mk.Kind} {mk.X},{mk.Z}");
                    Assert.AreEqual(c.Y + c.Height, FoundryStructure.TopM(g, c.Rect.X0, c.Rect.Z0), $"{at}: stands on its roof");
                    Assert.AreNotEqual(0, g.Get(c.Rect.X0, c.Y, c.Rect.Z0), $"{at}: a roof under it");
                }
                int sh = FoundryStructure.TopM(g, f.Shed.X0, f.Shed.Z0);
                for (int z = f.Shed.Z0; z < f.Shed.Z1; z++) for (int x = f.Shed.X0; x < f.Shed.X1; x++) Assert.AreEqual(sh, FoundryStructure.TopM(g, x, z), $"seed {seed}: the shed's roof at {x},{z}");
                foreach (var h in f.Halls) Assert.LessOrEqual(f.RoofCover.FindAll(c => c.Hall >= 0 && f.Halls[c.Hall].Equals(h)).Count, p.FluesHi, $"seed {seed}: flues on {h}");
            }
        }

        // H6's roof (s13 H6, K12; city-planner round 2): `flat-roof-plant` only, no tank or shack, its top under the lower neighbour hall's roof,
        // CoverPerchM off every Perch and SniperSpot like all roof cover.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K12_H6RoofCoverIsPlantOnly_UnderTheLowerNeighboursRoof_Seeds1To60()
        {
            int n = 0, h6 = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                h6 += f.Housing.FindAll(h => h.H == 6).Count;
                foreach (var c in f.RoofCover)
                {
                    if (c.House < 0 || f.Housing[c.House].H != 6) continue;
                    n++; string at = $"seed {seed}: H6 {c.Kind} {c.Rect}";
                    Assert.AreEqual(RoofPieceKind.Plant, c.Kind, $"{at}: plant only");
                    Assert.Less(c.Y + c.Height, H6NeighbourRoof(seed, f, f.Housing[c.House].Rect), $"{at}: its top under the lower neighbour's roof");
                    foreach (var mk in f.Level.Marks) if (mk.Kind == MarkKind.Perch || mk.Kind == MarkKind.SniperSpot) Assert.IsFalse(c.Rect.Grow(p.CoverPerchM).Contains(mk.X, mk.Z), $"{at}: {p.CoverPerchM} m from {mk.Kind} {mk.X},{mk.Z}");
                }
            }
            Console.WriteLine($"H6 blocks {h6}, H6 roof pieces {n} on seeds 1 to 60");
            Assert.Greater(h6, 0, "no H6 on seeds 1 to 60");
        }

        // The lower flat roof of the halls either side of an H6 lot in its row (each hall's flat cell by its north edge, read on the
        // structure-off grid so no bridge or roof piece stands in it): the roof the generator capped H6 under.
        static int H6NeighbourRoof(int seed, FoundryLevel f, Rect2 r)
        {
            var ca = f.Profile.CanyonArea; var g = Without(seed).Level.Grid; int roof = int.MaxValue; Rect2 w = default, e = default;
            foreach (var h in f.Halls)
            {
                if (!ca.Contains(h.X0, h.Z0) || h.Z1 <= r.Z0 || r.Z1 <= h.Z0) continue;
                if (h.X1 <= r.X0 && (w.W == 0 || h.X1 > w.X1)) w = h;
                if (h.X0 >= r.X1 && (e.W == 0 || h.X0 < e.X0)) e = h;
            }
            if (w.W > 0) roof = Math.Min(roof, FoundryStructure.TopM(g, w.X0 + 1, w.Z1 - 1));
            if (e.W > 0) roof = Math.Min(roof, FoundryStructure.TopM(g, e.X0 + 1, e.Z1 - 1));
            Assert.AreNotEqual(int.MaxValue, roof, $"H6 {r}: no hall either side");
            return roof;
        }

        // ---- K14: fillers and housing keep the street reach

        // With the structure on, the mech walk from the insertion reaches the same street, plaza and pad cells as without it; every ground lift
        // pocket, ambush pocket, the depot, the dock, Pickup and the terminal stay reachable; and every Sabotage spot (each site's street way in,
        // support, roof way in and interior; site 3's tunnel), every lift pocket on a roof and the tunnel the walk reached without the structure
        // it still reaches (exploit audit EX-6). F11 (Pickup after the three collapses) runs with the structure on in FoundryGenSweep.
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K14_TheStreetReachIsAsWithoutTheStructure_AndEveryPocketAndSabotageSpotStaysReachable_Seeds1To60()
        {
            bool[] bufOn = null, bufOff = null;
            foreach (int seed in Seeds())
            {
                var on = On(seed); var p = on.Profile; var g = on.Level.Grid;
                bufOn = FoundryGen.Walk(g, on.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOn);
                var off = Without(seed); var go = off.Level.Grid;
                bufOff = FoundryGen.Walk(go, off.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOff);
                var open = new List<Rect2>(); foreach (var st in p.Streets) open.Add(st.Area);
                open.AddRange(p.StopPlaza); open.Add(p.InsertPad); open.Add(p.Depot); open.Add(p.Dock); open.Add(p.Pickup); open.Add(p.YardApron);
                foreach (var r in open)
                    for (int z = r.Z0; z < r.Z1; z++)
                        for (int x = r.X0; x < r.X1; x++)
                        {
                            int i = g.Index(x, 1, z);
                            if (bufOn[i] != bufOff[i]) Assert.Fail($"seed {seed}: street cell {x},{z} reached {bufOn[i]} with the structure, {bufOff[i]} without");
                        }
                var m = on.Mission;
                foreach (var q in m.LiftPockets) if (q[1] == 0) Assert.IsTrue(RaidGen.Reaches(g, bufOn, q, 4), $"seed {seed}: lift pocket {q[0]},{q[2]}");
                foreach (var a in m.Ambush) Assert.IsTrue(RaidGen.Reaches(g, bufOn, new[] { a[2], 0, a[4] }, 4), $"seed {seed}: ambush pocket {a[2]},{a[4]} (leg {a[0]})");
                foreach (var spot in new[] { m.Depot, m.Dock, m.Pickup, on.Level.Extract }) Assert.IsTrue(RaidGen.Reaches(g, bufOn, spot, 4), $"seed {seed}: {spot[0]},{spot[2]}");
                var spots = new List<(string, int[])>();
                for (int k = 0; k < m.Strike.Length; k++)
                {
                    var st = m.Strike[k];
                    spots.Add(($"site {k + 1} street way in", st.Entry)); spots.Add(($"site {k + 1} support", st.Support)); spots.Add(($"site {k + 1} roof way in", st.AltEntry));
                }
                foreach (var q in m.LiftPockets) spots.Add(($"lift pocket {q[0]},{q[1]},{q[2]}", q));
                foreach (var (name, q) in spots)
                    if (q != null && RaidGen.Reaches(go, bufOff, q, 4)) Assert.IsTrue(RaidGen.Reaches(g, bufOn, q, 4), $"seed {seed}: {name} at {q[0]},{q[1]},{q[2]} reached without the structure, not with it");
                for (int k = 0; k < m.Strike.Length; k++)
                {
                    var inside = k == 2 ? p.SiteAnchors[2].Grow(-p.WallT) : m.Strike[k].Area;
                    if (ReachesRect(go, bufOff, inside)) Assert.IsTrue(ReachesRect(g, bufOn, inside), $"seed {seed}: site {k + 1}'s inside");
                }
                if (ReachesRect(go, bufOff, on.Tunnel)) Assert.IsTrue(ReachesRect(g, bufOn, on.Tunnel), $"seed {seed}: site 3's tunnel");
            }
        }

        static bool ReachesRect(VoxelGrid g, bool[] seen, Rect2 r)
        {
            for (int z = r.Z0; z < r.Z1; z++)
                for (int x = r.X0; x < r.X1; x++)
                    if (g.InBounds(x, 1, z) && seen[g.Index(x, 1, z)]) return true;
            return false;
        }

        // A roof lift pocket's surroundings (CoverMarkM around it) stand exactly as without the structure: no roof piece, block or bridge
        // changes how it is reached by lift, climb or jet (section 13 K14; the walk cannot jet, so this is the roof pockets' check).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K14_EveryRoofLiftPocketStandsAsWithoutTheStructure_Seeds1To60()
        {
            int n = 0;
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile;
                foreach (var q in on.Mission.LiftPockets)
                {
                    if (q[1] == 0) continue;
                    n++;
                    for (int z = q[2] - p.CoverMarkM; z <= q[2] + p.CoverMarkM; z++)
                        for (int x = q[0] - p.CoverMarkM; x <= q[0] + p.CoverMarkM; x++)
                            Assert.AreEqual(FoundryStructure.TopM(off.Level.Grid, x, z), FoundryStructure.TopM(on.Level.Grid, x, z), $"seed {seed}: roof pocket {q[0]},{q[1]},{q[2]}: {x},{z}");
                }
            }
            Assert.Greater(n, 0, "no roof lift pocket on seeds 1 to 60");
        }

        // No walled pocket (exploit audit EX-2): no ground cell a mech can stand on (a 3 m footprint) near the structure is more than WalkerNear m
        // from every cell a walker (a 5 m footprint) reaches from the insertion, unless it was so without the structure. Strict: one new cell fails
        // (the cooling towers' south-west fence corner, a one-cell sliver on every seed in round 2, is left open in Gen since round 3).
        const int WalkerNear = 4;
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K14_TheStructureMakesNoGroundPocketAMechFitsAndAWalkerCannotReach_Seeds1To60()
        {
            bool[] buf = null; var fail = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile;
                var near = new List<Rect2>();
                foreach (var h in on.Housing) near.Add(h.Rect.Grow(8));
                foreach (var x in on.Fillers) near.Add(x.Rect.Grow(8));
                buf = FoundryGen.Walk(off.Level.Grid, off.Level.Route[0], p.WalkClear, 2, p.MaxDrop, buf);
                var pocketOff = Pockets(off.Level.Grid, buf, near, p.WalkClear);
                buf = FoundryGen.Walk(on.Level.Grid, on.Level.Route[0], p.WalkClear, 2, p.MaxDrop, buf);
                var pocketOn = Pockets(on.Level.Grid, buf, near, p.WalkClear);
                int count = 0; var tiles = new SortedDictionary<int, int>(); int W = on.Level.Grid.W;
                foreach (var c in pocketOn) if (!pocketOff.Contains(c)) { count++; int t = (c / W / 16) * 1000 + (c % W) / 16; tiles[t] = tiles.TryGetValue(t, out int k) ? k + 1 : 1; }
                var at = new StringBuilder();
                foreach (var kv in tiles) at.Append($" [{kv.Key % 1000 * 16},{kv.Key / 1000 * 16}]x{kv.Value}");
                if (count > 0) fail.AppendLine($"seed {seed}: {count} new pocket cells in 16 m tiles (x, z):{at}");
            }
            if (fail.Length > 0) Assert.Fail("walker-proof ground pockets the structure made:\n" + fail);
        }

        // Ground cells (x + z W) inside the given rects where a mech stands (a 3 x 3 m footprint clear for WalkClear) and no walker-reached
        // ground cell lies within WalkerNear (box).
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

        // Fillers run only where section 13 puts them (the cooling towers' zone edges, the spur's south side, housing backs), FillerRun at most
        // between FillerOpen openings, never on a keep-out, never within YardBackM of a tenement (EX-4); the spur's fence builds on every seed,
        // never across H4's front (EX-7).
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void K14_FillersStandOnlyOnTheirLinesWithTheirOpenings_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var keep = FoundryStructure.HousingKeep(f);
                Assert.Greater(f.Fillers.FindAll(x => x.Kind == FillerKind.Fence).Count, 0, $"seed {seed}: fences");
                var ct = p.Zones[4].Area; var leg = FoundryGen.RailBand(p)[0]; int fz1 = leg.Z0 - p.WalkFoot - 1; var h4 = p.HousingAt[3];
                int spur = 0;
                foreach (var x in f.Fillers)
                {
                    var r = x.Rect; string at = $"seed {seed}: {x.Kind} {r}";
                    foreach (var k in keep) Assert.IsFalse(k.Grow(p.WalkFoot + 1).Overlaps(r), $"{at} within a mech's footing of {k}");
                    foreach (var h in f.Housing)
                    {
                        Assert.IsFalse(h.Rect.Overlaps(r), $"{at} in a housing block");
                        if (h.Kind == HousingKind.Tenement) Assert.IsFalse(h.Rect.Grow(p.YardBackM).Overlaps(r), $"{at}: within {p.YardBackM} m of the tenement {h.Rect}");
                    }
                    Assert.AreEqual(x.Kind == FillerKind.YardGate ? p.GateH : p.FillerH, x.Height, at);
                    bool onZone = r.X0 == ct.X0 || r.X1 == ct.X1 || r.Z0 == ct.Z0 || r.Z1 == ct.Z1;
                    bool onSpur = r.Z1 == fz1;
                    if (onSpur) { spur++; Assert.IsFalse(r.X1 > h4.X0 - p.Lattice && r.X0 < h4.X1 + p.Lattice, $"{at}: across H4's front"); }
                    bool onBack = false;
                    for (int i = 0; i < p.HousingAt.Length; i++) onBack |= p.HousingAt[i].Grow(p.YardBackM + p.FillerT).Overlaps(r);
                    Assert.IsTrue(x.Kind == FillerKind.Fence ? onZone || onSpur : onBack, $"{at}: off its line");
                }
                Assert.Greater(spur, 0, $"seed {seed}: the spur's south fence");
                int run = 0, longest = 0;
                for (int xx = Math.Max(0, leg.X0); xx < leg.X1; xx++)
                {
                    bool c = f.Fillers.Exists(fl => fl.Rect.Contains(xx, fz1 - 1));
                    run = c ? run + 1 : 0; longest = Math.Max(longest, run);
                }
                Assert.LessOrEqual(longest, p.FillerRun, $"seed {seed}: a fence run along the spur");
            }
        }

        // ---- H6

        // H6 on the free part of an empty canyon slot (section 13 Housing, city-planner 2026-11-20): a workshop block at least H6WMin square,
        // inside the canyon area, off every grown keep-out, as tall as the lower neighbour hall's roof minus H6Below (or the skyline cap), never
        // a hall. Seeds where it builds are logged; it builds on some seed of 1 to 60.
        [Test, Timeout(900000)]
        [Ignore("retired by M3: tests the generator's structure pass (seed pins, sweeps, with and without toggles); op 2 is the one file, whose housing, cover and bridge FoundryMapLintTests lints (K5, K7, K8, K9, K11, K12, K14); moves to archive/ with FoundryStructure")]
        public void PlaceH6_BuildsAWorkshopOnTheFreePartOfAnEmptyCanyonSlot_Seeds1To60()
        {
            var log = new StringBuilder(); int n = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var keep = FoundryStructure.HousingKeep(f);
                foreach (var h in f.Housing)
                {
                    if (h.H != 6) continue;
                    n++; var r = h.Rect; string at = $"seed {seed}: H6 {r} {h.Height} m";
                    log.AppendLine(at);
                    Assert.AreEqual(HousingKind.Workshop, h.Kind, at);
                    Assert.IsTrue(p.CanyonArea.Contains(r.X0, r.Z0) && p.CanyonArea.Contains(r.X1 - 1, r.Z1 - 1), $"{at}: in the canyon area");
                    Assert.GreaterOrEqual(Math.Min(r.W, r.D), p.H6WMin, at);
                    Assert.GreaterOrEqual(h.Height, p.H6MinH, $"{at}: under H6MinH, one jet from the street (s13 K8)");
                    foreach (var k in keep) Assert.IsFalse(k.Grow(p.WalkFoot + 1).Overlaps(r), $"{at}: on the grown keep-out {k}");
                    bool south = r.Z0 < p.CanyonArea.CZ; Rect2 w = default, e = default;   // its row's nearest halls west and east
                    foreach (var hall in f.Halls)
                    {
                        if (!p.CanyonArea.Contains(hall.X0, hall.Z0) || (hall.Z0 == p.CanyonArea.Z0) != south) continue;
                        if (hall.X1 <= r.X0 && (w.W == 0 || hall.X1 > w.X1)) w = hall;
                        if (hall.X0 >= r.X1 && (e.W == 0 || hall.X0 < e.X0)) e = hall;
                    }
                    int lower = int.MaxValue;
                    foreach (var nb in new[] { w, e }) if (nb.W > 0) lower = Math.Min(lower, FoundryStructure.TopM(f.Level.Grid, nb.X0 + 1, nb.Z1 - 1));
                    if (lower != int.MaxValue) Assert.LessOrEqual(h.Height, lower - p.H6Below, $"{at}: under its neighbour's roof less {p.H6Below}");
                    CollectionAssert.DoesNotContain(f.Halls, r, $"{at} counted as a hall");
                }
            }
            Console.WriteLine($"H6 on {n} of 60 seeds:\n" + log);
            Assert.Greater(n, 0, "H6 builds on no seed of 1 to 60");
        }
    }
}
