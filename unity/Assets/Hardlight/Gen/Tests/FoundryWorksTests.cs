using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Foundry's war works (slice G, design/plans/2026-11-23-foundry-war-works-g.md s7): parts yards, the first east hall's open front,
    // the test yard, the siding, the section gantry and the power rows as voxels (S), view records (D) and one cut, on their own stream after
    // the industry pass. Seeds 1 to 60 and 4242, one rule per test, engine-free. The canon shapes against the pieces jsons are checked by
    // npm test (tests/hardlight/works-shapes-check.mjs).
    public class FoundryWorksTests
    {
        static DistrictProfile P => DistrictProfile.Foundry;
        static DistrictProfile Off { get { var p = DistrictProfile.Foundry; p.Works = false; return p; } }
        static IEnumerable<int> Seeds() { for (int s = 1; s <= 60; s++) yield return s; yield return 4242; }
        static FoundryLevel On(int seed, int alert = 2) => FoundryGen.Generate(seed, 1, P, alert);
        static FoundryLevel Without(int seed, int alert = 2) => FoundryGen.Generate(seed, 1, Off, alert);

        static readonly WorksKind[] DKinds =
        {
            WorksKind.AlcoveSpine, WorksKind.LineTrack, WorksKind.StandBraces, WorksKind.Fence, WorksKind.SidingTrack, WorksKind.Turnout,
            WorksKind.Runway, WorksKind.RunwayLoad, WorksKind.Beacon, WorksKind.GateLamp,
        };

        // The drops the plan allows (s3, s2 W6): the gantry hangs from the second east hall, built on a share of raids; the alcove's spine is
        // left out where the cut opens a perch's line to the lane.
        static bool Allowed(string d) => d.StartsWith("W6: no second east hall") || d.StartsWith("W3 spine:");

        // ---- pins

        // Recorded 2026-11-23 (Unity 6000.6.5f1's bundled Mono, command line, implementer; it reproduces the Editor's FoundryGen and
        // FoundryStructure pins bit for bit), cause: slice G, the war works pass (the first record; re-record only with a cause line).
        [TestCase(1, "ff88c812a9f5ab90")]
        [TestCase(4242, "6bb7637551e31fae")]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void MatchesTheRecordedWorksHash(int seed, string hash)
        {
            string h = On(seed).Level.Grid.Hash().ToString("x16");
            if (hash == "0000000000000000") Assert.Inconclusive($"record: seed {seed} = \"{h}\"");
            Assert.AreEqual(hash, h);
        }

        // ---- 1. determinism and isolation

        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void TheWorksAreOnInTheFoundryProfile_AndOffLeavesNoPieceAndNoDraw()
        {
            Assert.IsTrue(P.Works);
            Assert.IsFalse(DistrictProfile.Undercity.Works, "the Undercity never draws them");
            var off = Without(4);
            Assert.AreEqual(0, off.Works.Count + off.WorksDraws + off.WorksDropped.Count);
        }

        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void TheSameSeedGivesTheSameWorks_AndTheyDrawOnTheirOwnStream()
        {
            var a = On(7); var b = On(7);
            Assert.AreEqual(a.Level.Grid.Hash(), b.Level.Grid.Hash());
            Assert.AreEqual((a.Works.Count, a.WorksDraws), (b.Works.Count, b.WorksDraws));
            Assert.Greater(a.WorksDraws, 0);
        }

        // Every layout, structure, ground and industry draw, hall, mark and piece is as with the pass off (K2).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void K2_EveryDrawMarkAndPieceBeforeIsAsWithoutTheWorks_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed);
                Assert.AreEqual((off.Draws, off.StructureDraws, off.GroundDraws, off.IndustryDraws), (on.Draws, on.StructureDraws, on.GroundDraws, on.IndustryDraws), $"seed {seed}: draws");
                CollectionAssert.AreEqual(off.Halls, on.Halls, $"seed {seed}: halls");
                Assert.AreEqual(off.Level.Marks.Count, on.Level.Marks.Count, $"seed {seed}: marks");
                for (int i = 0; i < on.Level.Marks.Count; i++)
                    Assert.AreEqual((off.Level.Marks[i].Kind, off.Level.Marks[i].X, off.Level.Marks[i].Z), (on.Level.Marks[i].Kind, on.Level.Marks[i].X, on.Level.Marks[i].Z), $"seed {seed}: mark {i}");
                Assert.AreEqual((off.Housing.Count, off.Fillers.Count, off.Trenches.Count, off.Docks.Count, off.Industry.Count), (on.Housing.Count, on.Fillers.Count, on.Trenches.Count, on.Docks.Count, on.Industry.Count), $"seed {seed}: pieces before G");
            }
        }

        // The grid with the pass on differs from off only inside the S boxes (now solid, air before) and the cut (now air).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void TheWorksWriteOnlyTheirSolidBoxesAndTheirCut_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var a = on.Level.Grid; var b = off.Level.Grid;
                var inside = new HashSet<int>();
                foreach (var pc in on.Works)
                {
                    if (!pc.Solid && !pc.Cut) continue;
                    foreach (var bx in pc.Boxes)
                        for (int y = bx[1]; y < bx[4]; y++) for (int z = bx[2]; z < bx[5]; z++) for (int x = bx[0]; x < bx[3]; x++)
                        {
                            if (pc.Solid) Assert.AreNotEqual(0, a.Get(x, 1 + y, z), $"seed {seed}: {pc.Group} {pc.Kind} cell {x},{y},{z} is solid");
                            if (pc.Solid && !InCut(on, x, y, z)) Assert.AreEqual(0, b.Get(x, 1 + y, z), $"seed {seed}: {pc.Group} {pc.Kind} cell {x},{y},{z} was air before G");
                            inside.Add(a.Index(x, 1 + y, z));
                        }
                }
                for (int i = 0; i < a.Cells.Length; i++)
                    if (a.Cells[i] != b.Cells[i] && !inside.Contains(i)) Assert.Fail($"seed {seed}: cell {i % a.W},{i / (a.W * a.D)},{(i / a.W) % a.D} changed off every S box and the cut");
                foreach (var pc in on.Works)
                    if (pc.Cut) foreach (var bx in pc.Boxes) for (int y = bx[1]; y < bx[4]; y++) for (int z = bx[2]; z < bx[5]; z++) for (int x = bx[0]; x < bx[3]; x++)
                                    if (!InSolid(on, x, y, z)) Assert.AreEqual(0, a.Get(x, 1 + y, z), $"seed {seed}: cut cell {x},{y},{z} is air");
            }
        }

        static bool InCut(FoundryLevel f, int x, int y, int z) => f.Works.Exists(q => q.Cut && q.Boxes.Exists(b => In(b, x, y, z)));
        static bool InSolid(FoundryLevel f, int x, int y, int z) => f.Works.Exists(q => q.Solid && q.Boxes.Exists(b => In(b, x, y, z)));
        static bool In(int[] b, int x, int y, int z) => x >= b[0] && x < b[3] && y >= b[1] && y < b[4] && z >= b[2] && z < b[5];

        // ---- 2. the truth rule: S never over a street, plaza, lane, rail or pad and never over IndSolidMax there; D the view-only kinds,
        // never under IndOverMin over open ground (flush tracks apart)

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void TheSolidRule_NoSolidOverOpenGround_DPartsAreTheViewKinds_AndHangHighOverOpenGround_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var open = FoundryIndustry.Open(p);
                foreach (var pc in f.Works)
                {
                    if (pc.Cut) continue;
                    bool d = Array.IndexOf(DKinds, pc.Kind) >= 0;
                    Assert.AreEqual(!d, pc.Solid, $"seed {seed}: {pc.Group} {pc.Kind} is {(d ? "D" : "S")}");
                    foreach (var b in pc.Boxes)
                    {
                        var r = new Rect2(b[0], b[2], b[3], b[5]);
                        foreach (var o in open)
                        {
                            if (!o.Overlaps(r)) continue;
                            Assert.IsFalse(pc.Solid, $"seed {seed}: {pc.Group} {pc.Kind} S box {r} over open ground {o}");
                            if (!FoundryWorks.Flush(pc.Kind)) Assert.GreaterOrEqual(b[1], p.IndOverMin, $"seed {seed}: {pc.Group} {pc.Kind} hangs under {p.IndOverMin} m over {o} (K10)");
                        }
                    }
                }
            }
        }

        // ---- 3. Convoy untouched: every lane column within TruckLaneW / 2 + LaneMargin of the route is identical on and off at every height,
        // every ConvoyLevel box and cover block, the deck spot and the gates are the same, and no S piece is in a Convoy keep-out

        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void TheConvoyIsUntouched_LaneColumnsAndEveryConvoyLevelBoxAreAsWithoutTheWorks_Seeds1To60_Alerts1To3()
        {
            foreach (int alert in new[] { 1, 2, 3 })
                foreach (int seed in Seeds())
                {
                    if (alert != 2 && seed > 20 && seed != 4242) continue;   // alerts 1 and 3 move only mission marks: seeds 1 to 20 and 4242
                    var on = On(seed, alert); var off = Without(seed, alert); var p = on.Profile; var a = on.Level.Grid; var b = off.Level.Grid;
                    int h = p.TruckLaneW / 2 + p.LaneMargin, cols = 0;
                    var q = p.ConvoyRoute;
                    for (int k = 0; k + 1 < q.Length; k++)
                    {
                        int x0 = Math.Min(q[k][0], q[k + 1][0]) - h, x1 = Math.Max(q[k][0], q[k + 1][0]) + h, z0 = Math.Min(q[k][1], q[k + 1][1]) - h, z1 = Math.Max(q[k][1], q[k + 1][1]) + h;
                        for (int z = z0; z <= z1; z++)
                            for (int x = x0; x <= x1; x++)
                            {
                                cols++;
                                for (int y = 0; y < a.H; y++)
                                    if (a.Get(x, y, z) != b.Get(x, y, z)) Assert.Fail($"seed {seed} alert {alert}: lane column {x},{z} differs at y {y}");
                            }
                    }
                    Assert.Greater(cols, 10000);
                    Assert.AreEqual(off.ConvoyBoxes.Count, on.ConvoyBoxes.Count, $"seed {seed}: ConvoyLevel boxes");
                    for (int i = 0; i < on.ConvoyBoxes.Count; i++)
                    {
                        CollectionAssert.AreEqual(off.ConvoyBoxes[i], on.ConvoyBoxes[i], $"seed {seed}: ConvoyLevel box {i}");
                        var cb = on.ConvoyBoxes[i];
                        for (int z = cb[2]; z < cb[2] + cb[5]; z++) for (int x = cb[0]; x < cb[0] + cb[3]; x++) for (int y = 0; y < a.H; y++)
                                    if (a.Get(x, y, z) != b.Get(x, y, z)) Assert.Fail($"seed {seed}: ConvoyLevel column {x},{z} differs at y {y}");
                    }
                    Assert.AreEqual(off.Cover.Count, on.Cover.Count, $"seed {seed}: cover blocks");
                    CollectionAssert.AreEqual(off.DeckSpot, on.DeckSpot);
                    CollectionAssert.AreEqual(off.DockGates, on.DockGates);
                    foreach (var pc in on.Works)
                        foreach (var r in FoundryStructure.LaneBand(p))
                            if (pc.Solid) Assert.IsFalse(r.Grow(p.IndLaneM - 1).Overlaps(pc.Rect), $"seed {seed}: {pc.Group} {pc.Kind} within {p.IndLaneM} m of the lane band");
                }
        }

        // ---- 4. placement: every S piece off every keep-out (E's list and Convoy 1b's), the band, the marks and the perches (K12)

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void EverySolidPieceIsOffEveryKeepOutMarkAndPerch_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var keep = FoundryWorks.Keep(f); var pts = FoundryIndustry.Points(f);
                foreach (var pc in f.Works)
                {
                    if (!pc.Solid) continue;
                    var r = pc.Rect; string at = $"seed {seed}: {pc.Group} {pc.Kind} {r}";
                    foreach (var k in keep) Assert.IsFalse(k.Overlaps(r), $"{at} in keep-out {k}");
                    Assert.IsFalse(FoundryStructure.InBand(p, r), $"{at} in the 63-90 m band");
                    foreach (var q in pts) Assert.IsFalse(r.Grow(q[2] - 1).Contains(q[0], q[1]), $"{at} within {q[2]} m of {q[0]},{q[1]}");
                    foreach (var m in f.Level.Marks)
                        if (m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot) Assert.IsFalse(r.Grow(p.IndPerchM - 1).Contains(m.X, m.Z), $"{at}: an S top within {p.IndPerchM} m of {m.Kind} {m.X},{m.Z} (K12)");
                }
            }
        }

        // Convoy 1b's keep-outs by name: the walled dock + 8 and its gates' approach, the crane deck + 4, the quay gate plaza and console + 8,
        // checkpoint 2's ring, the furnace bay + 8, every cover block + 4. Only W6's runway and load (D) pass over the dock.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void NoSolidPieceInConvoy1bsKeepOuts_AndOnlyTheRunwayCrossesTheDock_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                foreach (var pc in f.Works)
                {
                    if (pc.Cut) continue;
                    string at = $"seed {seed}: {pc.Group} {pc.Kind} {pc.Rect}";
                    if (pc.Rect.Overlaps(p.Dock)) { Assert.AreEqual(WorksKind.Runway, pc.Kind, $"{at} over the dock"); Assert.GreaterOrEqual(pc.Bottom, p.RunwayY); }
                    if (!pc.Solid) continue;
                    Assert.IsFalse(pc.Rect.Overlaps(p.Dock.Grow(8)), $"{at}: the dock + 8");
                    Assert.IsFalse(pc.Rect.Overlaps(p.StopPlaza[8].Grow(8)), $"{at}: the quay gate plaza + 8");
                    if (f.DeckSpot != null) Assert.IsFalse(pc.Rect.Overlaps(new Rect2(f.DeckSpot[0] - p.DeckHalfX - 4, f.DeckSpot[2] - p.DeckHalfZ - 4, f.DeckSpot[0] + p.DeckHalfX + 4, f.DeckSpot[2] + p.DeckHalfZ + 4)), $"{at}: the crane deck + 4");
                    Assert.IsFalse(pc.Rect.Grow(8).Contains(447, 174), $"{at}: the quay gate console + 8");
                    Assert.IsFalse(pc.Rect.Grow(16).Contains(200, 150), $"{at}: checkpoint 2's ring");
                    foreach (var c in f.Cover) Assert.IsFalse(pc.Rect.Overlaps(c.Area.Grow(4)), $"{at}: a cover block + 4");
                    foreach (var b in f.ConvoyBoxes) if (b[6] == ConvoyLevel.Bay) Assert.IsFalse(pc.Rect.Overlaps(new Rect2(b[0], b[2], b[0] + b[3], b[2] + b[5]).Grow(8)), $"{at}: the furnace bay + 8");
                }
            }
        }

        // Rule 3 and K8: no piece, S or D (flush tracks apart), crosses a sight line a sniper can reach or a skyline line.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void NoPieceCrossesASniperSightLineOrASkylineLine_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var lines = FoundryIndustry.HeldLines(f);
                foreach (var pc in f.Works)
                {
                    if (pc.Cut || FoundryWorks.Flush(pc.Kind)) continue;
                    foreach (var b in pc.Boxes)
                        foreach (var ln in lines)
                            Assert.IsFalse(FoundryStructure.Crosses(ln, new Rect2(b[0], b[2], b[3], b[5]), b[1], b[4]), $"seed {seed}: {pc.Group} {pc.Kind} crosses a line");
                }
            }
        }

        // Every group is built on every seed but the drops the plan allows; the gantry on every seed whose second east hall stands.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void EveryGroupIsBuiltOnEverySeed_TheGantryWhereverTheSecondHallStands_Seeds1To60()
        {
            var log = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                foreach (var g in new[] { "W1", "W2", "W3", "W4", "W5", "W9" })
                    if (!f.Works.Exists(pc => pc.Group == g)) log.AppendLine($"seed {seed}: no {g}");
                bool hall2 = f.Halls.Exists(h => h.Equals(p.EastHalls[1]));
                if (hall2 != f.Works.Exists(pc => pc.Kind == WorksKind.Runway)) log.AppendLine($"seed {seed}: second hall {hall2}, runway {!hall2}");
                if (!f.Works.Exists(pc => pc.Kind == WorksKind.AlcoveFrame)) log.AppendLine($"seed {seed}: no stage-1 frame");
                foreach (var d in f.WorksDropped) if (!Allowed(d)) log.AppendLine($"seed {seed}: dropped {d}");
            }
            if (log.Length > 0) Assert.Fail(log.ToString());
        }

        // Every D part that hangs from S voxels names holder cells that are solid in the grid (the view hides it when one falls).
        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void EveryHangingDPartNamesSolidHolderCells()
        {
            int n = 0, runways = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var g = f.Level.Grid;
                foreach (var pc in f.Works)
                    foreach (var h in pc.Holders) { Assert.AreNotEqual(0, g.Get(h[0], 1 + h[1], h[2]), $"seed {seed}: {pc.Group} {pc.Kind}: holder {h[0]},{h[1]},{h[2]}"); n++; }
                foreach (var k in new[] { WorksKind.Runway, WorksKind.RunwayLoad, WorksKind.StandBraces, WorksKind.AlcoveSpine })
                    foreach (var pc in f.Works) if (pc.Kind == k) Assert.Greater(pc.Holders.Count, 0, $"seed {seed}: {k} has holders");
                if (f.Works.Exists(pc => pc.Kind == WorksKind.Runway)) runways++;
            }
            Assert.Greater(n, 100); Assert.Greater(runways, 0);
        }

        // ---- the yards: rows of limbs and racks, at most WorksYardBMax east yards, each at most WorksYardChunkMax chunk cells (Bandwidth)

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void EveryYardStaysUnderItsChunkCap_AndTheEastQuarterHasAtMostThreeYards_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var yards = new Dictionary<string, List<WorksPiece>>();
                foreach (var pc in f.Works)
                {
                    if (pc.Yard < 0) continue;
                    string key = pc.Group + "/" + pc.Yard;
                    if (!yards.TryGetValue(key, out var l)) yards[key] = l = new List<WorksPiece>();
                    l.Add(pc);
                }
                int east = 0;
                foreach (var kv in yards)
                {
                    Assert.LessOrEqual(FoundryWorks.Chunks(p, kv.Value).Count, p.WorksYardChunkMax, $"seed {seed}: yard {kv.Key}");
                    if (kv.Key.StartsWith("W2")) east++;
                }
                Assert.LessOrEqual(east, p.WorksYardBMax, $"seed {seed}: east yards");
                foreach (var pc in f.Works)
                {
                    if (pc.Yard < 0) continue;
                    Assert.IsTrue(pc.Kind == WorksKind.ThighCradle || pc.Kind == WorksKind.ShinCradle || pc.Kind == WorksKind.ForearmCradle || pc.Kind == WorksKind.PlateRack);
                    Assert.LessOrEqual(pc.Top, 7, "a cradle top is 7 m at most (a mech hides behind it and steps up onto it)");
                }
            }
        }

        // ---- W3: the open front: the alcove's mouth is open its whole width and height, the frame stands AlcoveFrameIn back from it, out of
        // the quay gate plaza's keep-out, its top at 14 or less

        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void W3_TheAlcoveMouthIsOpenItsWholeWidth_AndTheFrameStandsBackFromThePlaza()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var g = f.Level.Grid;
                var cut = f.Works.Find(pc => pc.Cut); Assert.IsNotNull(cut, $"seed {seed}: the alcove");
                Assert.AreEqual((p.AlcoveW, p.AlcoveD), (cut.Rect.W, cut.Rect.D));
                for (int x = cut.Rect.X0; x < cut.Rect.X1; x++) for (int y = 1; y <= p.AlcoveH; y++) Assert.AreEqual(0, g.Get(x, y, cut.Rect.Z0), $"seed {seed}: mouth cell {x},{y}");
                for (int x = cut.Rect.X0; x < cut.Rect.X1; x++) Assert.AreNotEqual(0, g.Get(x, 1 + p.AlcoveH, cut.Rect.Z0 + 1), $"seed {seed}: the alcove keeps its ceiling");
                var fr = f.Works.Find(pc => pc.Kind == WorksKind.AlcoveFrame);
                Assert.GreaterOrEqual(fr.Rect.Z0, p.StopPlaza[8].Z1 + 8, $"seed {seed}: the frame 8 m back from the quay gate plaza");
                Assert.LessOrEqual(fr.Top, p.IndSolidMax);
                Assert.IsTrue(cut.Rect.Contains(fr.Rect.X0, fr.Rect.Z0) && cut.Rect.Contains(fr.Rect.X1 - 1, fr.Rect.Z1 - 1), "the frame stands in the alcove");
            }
        }

        // ---- W4: the stand's decks at 8 and 16 are S, nothing S above 16 (braces D), wrecks 6 m at most, 3 to 5 of them

        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void W4_TheStandHasDecksAt8And16Only_BracesAbove_WrecksAtMost6m()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                var st = f.Works.Find(pc => pc.Kind == WorksKind.TestStand);
                Assert.AreEqual(16, st.Top);
                var tops = new HashSet<int>(); foreach (var b in st.Boxes) if (b[3] - b[0] > 2) tops.Add(b[4]);
                CollectionAssert.AreEquivalent(new[] { 8, 16 }, tops, "two decks");
                var br = f.Works.Find(pc => pc.Kind == WorksKind.StandBraces);
                Assert.IsFalse(br.Solid); Assert.GreaterOrEqual(br.Bottom, 16);
                var wr = f.Works.FindAll(pc => pc.Kind == WorksKind.WreckTarget);
                Assert.IsTrue(wr.Count >= p.WreckLo && wr.Count <= p.WreckHi, $"seed {seed}: {wr.Count} wrecks");
                foreach (var w in wr) Assert.LessOrEqual(w.Top, 6);
                foreach (var pc in f.Works) if (pc.Group == "W4" && pc.Solid) Assert.IsTrue(p.TestYard.Contains(pc.Rect.X0, pc.Rect.Z0) && p.TestYard.Contains(pc.Rect.X1 - 1, pc.Rect.Z1 - 1), $"{pc.Kind} in the test yard");
            }
        }

        // ---- W5: 2 tank cars and 2 flatcars (a thigh, a tarped torso) between two buffer stops, the turnout reaching the spur's rail band

        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void W5_TheSidingIsTwoTankCarsAndTwoFlatcarsBetweenBufferStops_JoinedToTheSpur()
        {
            var f = On(4242); var p = f.Profile; var w5 = f.Works.FindAll(pc => pc.Group == "W5" && pc.Solid);
            var kinds = new List<WorksKind>(); foreach (var pc in w5) kinds.Add(pc.Kind);
            CollectionAssert.AreEqual(new[] { WorksKind.BufferStop, WorksKind.TankCar, WorksKind.TankCar, WorksKind.FlatcarThigh, WorksKind.TorsoCar, WorksKind.BufferStop }, kinds);
            for (int i = 1; i < w5.Count; i++) Assert.Greater(w5[i].Rect.X0, w5[i - 1].Rect.X1 - 1, "in order along the track");
            var to = f.Works.Find(pc => pc.Kind == WorksKind.Turnout);
            bool joins = false; foreach (var rb in FoundryGen.RailBand(p)) if (rb.Overlaps(to.Rect.Grow(1))) joins = true;
            Assert.IsTrue(joins, "the turnout reaches the spur");
            foreach (var pc in w5) Assert.LessOrEqual(pc.Top, p.IndSolidMax);
        }

        // ---- W6: the runway at RunwayY or more over the dock, hung from the second hall's wall and the south legs; the load's underside at
        // RunwayLoadY or more and never over the dock or the lane band

        [Test]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void W6_TheRunwayCrossesTheDockAt30_TheLoadHangsAt16OrMoreOffTheDockAndLane()
        {
            int n = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                var rw = f.Works.Find(pc => pc.Kind == WorksKind.Runway); if (rw == null) continue;
                n++;
                Assert.IsTrue(rw.Rect.Z0 < p.Dock.Z0 && rw.Rect.Z1 >= p.Dock.Z1, "the runway spans the dock");
                Assert.GreaterOrEqual(rw.Bottom, p.RunwayY);
                Assert.AreEqual(4, rw.Holders.Count, "two legs and the hall wall");
                var ld = f.Works.Find(pc => pc.Kind == WorksKind.RunwayLoad);
                Assert.GreaterOrEqual(ld.Bottom, p.RunwayLoadY);
                Assert.IsFalse(ld.Rect.Overlaps(p.Dock));
                foreach (var r in FoundryStructure.LaneBand(p)) Assert.IsFalse(ld.Rect.Overlaps(r), "the load never hangs over the lane");
            }
            Assert.Greater(n, 10, "seeds with the gantry");
        }

        // ---- 5. Strike and Uplink untouched: each compound's cells, the chimney fall, the tunnel and its approach, the disc

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void StrikeCompoundsChimneyFallTunnelAndDiscAreAsWithoutTheWorks_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile; var a = on.Level.Grid; var b = off.Level.Grid;
                var areas = new List<Rect2>(FoundryGround.Anchors(p)) { on.ChimneyFall, on.Tunnel, FoundryStructure.TunnelApproach(on), FoundryGen.DiscSquare(p) };
                foreach (var r in areas)
                    for (int z = Math.Max(0, r.Z0); z < Math.Min(p.D, r.Z1); z++)
                        for (int x = Math.Max(0, r.X0); x < Math.Min(p.L, r.X1); x++)
                            for (int y = 0; y < a.H; y++)
                                if (a.Get(x, y, z) != b.Get(x, y, z)) Assert.Fail($"seed {seed}: {r} column {x},{z} differs at y {y}");
            }
        }

        // ---- 7. nothing enclosed (K14): the mech walk reaches every open cell and every spot it reached without G (the alcove's cut may add reach); no new walker-proof
        // pocket a mech fits near G's pieces (the alcove included)

        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void K14_TheReachIsAsWithoutTheWorks_AndEveryPocketAndSpotStaysReachable_Seeds1To60()
        {
            bool[] bufOn = null, bufOff = null;
            foreach (int seed in Seeds())
            {
                var on = On(seed); var p = on.Profile; var g = on.Level.Grid;
                bufOn = FoundryGen.Walk(g, on.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOn);
                var off = Without(seed); var go = off.Level.Grid;
                bufOff = FoundryGen.Walk(go, off.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOff);
                foreach (var r in FoundryIndustry.Open(p))
                    for (int z = Math.Max(0, r.Z0); z < Math.Min(p.D, r.Z1); z++)
                        for (int x = Math.Max(0, r.X0); x < Math.Min(p.L, r.X1); x++)
                        {
                            int i = g.Index(x, 1, z);   // the alcove may open new reach; none may be lost
                            if (bufOff[i] && !bufOn[i]) Assert.Fail($"seed {seed}: open cell {x},{z} reached without G, not with it");
                        }
                var m = on.Mission; var spots = new List<int[]>();
                spots.AddRange(m.LiftPockets); foreach (var a in m.Ambush) spots.Add(new[] { a[2], a[3], a[4] });
                spots.Add(m.Depot); spots.Add(m.Dock); spots.Add(m.Pickup); spots.Add(on.Level.Extract);
                foreach (var st in m.Strike) { spots.Add(st.Entry); spots.Add(st.Support); spots.Add(st.AltEntry); }
                foreach (var q in spots)
                    if (q != null && RaidGen.Reaches(go, bufOff, q, 4)) Assert.IsTrue(RaidGen.Reaches(g, bufOn, q, 4), $"seed {seed}: {q[0]},{q[1]},{q[2]} reached without G, not with it");
            }
        }

        const int WalkerNear = 4;
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's war works pass (seed pins, sweeps, toggles); op 2 is the one file, whose works pieces FoundryMapLintTests lints (W3 to W6, yards, solid rule, holders); moves to archive/ with FoundryWorks")]
        public void K14_TheWorksMakeNoGroundPocketAMechFitsAndAWalkerCannotReach_Seeds1To60()
        {
            bool[] buf = null; var fail = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile;
                var near = new List<Rect2>(); foreach (var pc in on.Works) if (pc.Solid || pc.Cut) near.Add(pc.Rect.Grow(8));
                buf = FoundryGen.Walk(off.Level.Grid, off.Level.Route[0], p.WalkClear, 2, p.MaxDrop, buf);
                var before = Pockets(off.Level.Grid, buf, near, p.WalkClear);
                buf = FoundryGen.Walk(on.Level.Grid, on.Level.Route[0], p.WalkClear, 2, p.MaxDrop, buf);
                var after = Pockets(on.Level.Grid, buf, near, p.WalkClear);
                int count = 0, ex = -1, ez = -1; int W = on.Level.Grid.W;
                foreach (var c in after) if (!before.Contains(c)) { count++; ex = c % W; ez = c / W; }
                if (count > 0) fail.AppendLine($"seed {seed}: {count} new pocket cells (one at {ex},{ez})");
            }
            if (fail.Length > 0) Assert.Fail("walker-proof ground pockets slice G made:\n" + fail);
        }

        // FoundryIndustryTests.Pockets' twin: ground cells in the rects where a mech stands (3 x 3 clear for clear m) with no walker-reached
        // cell within WalkerNear.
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

        // ---- shapes: every shape's boxes sit inside its footprint at every turn; the placeholders are the r2 asks (plan s5)

        [Test]
        public void EveryShapeStaysInsideItsTurnedFootprint_AndThePlaceholdersAreTheR2Asks()
        {
            var ph = new List<string>();
            foreach (var kv in WorksShapes.All)
            {
                for (int yaw = 0; yaw < 4; yaw++)
                    foreach (var b in kv.Value.Boxes)
                    {
                        var w = IndustryShapes.Turn(b, kv.Value.W, kv.Value.D, yaw, 0, 0);
                        int fw = (yaw & 1) == 1 ? kv.Value.D : kv.Value.W, fd = (yaw & 1) == 1 ? kv.Value.W : kv.Value.D;
                        Assert.IsTrue(w[0] >= 0 && w[2] >= 0 && w[3] <= fw && w[5] <= fd && w[0] < w[3] && w[2] < w[5], $"{kv.Value.Id} yaw {yaw}");
                    }
                if (kv.Value.Placeholder && kv.Value.Solid) ph.Add(kv.Value.Id);
            }
            CollectionAssert.AreEquivalent(new[] { "war-machine-stage-1-play", "test-stand-r2", "blast-wall", "wreck-target", "flatcar", "flatcar-thigh", "flatcar-torso-tarp", "buffer-stop", "section-runway-leg" }, ph);
        }
    }
}
