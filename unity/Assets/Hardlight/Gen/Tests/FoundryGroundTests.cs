using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Foundry ground pass (slice F2, design/plans/2026-11-22-foundry-floor-f2.md s6 items 1, 2, 4 and 7): wall trench cuts and loading
    // docks as voxels, on their own stream after the structure. Seeds 1 to 60 and 4242, one rule per test, engine-free. A district is 28 MB:
    // every test generates a seed, checks it and lets it go.
    public class FoundryGroundTests
    {
        static DistrictProfile P { get { var p = DistrictProfile.Foundry; p.Industry = false; p.Works = false; return p; } }   // slice E apart: it places off the ground pass (FoundryIndustryTests)
        static DistrictProfile Off { get { var p = DistrictProfile.Foundry; p.Ground = false; p.Industry = false; p.Works = false; return p; } }
        static IEnumerable<int> Seeds() { for (int s = 1; s <= 60; s++) yield return s; yield return 4242; }
        static FoundryLevel On(int seed) => FoundryGen.Generate(seed, 1, P);
        static FoundryLevel Without(int seed) => FoundryGen.Generate(seed, 1, Off);

        // ---- pins

        // Recorded 2026-11-22 (Editor batch, Mono), cause: slice F2, the ground pass (the first record; re-record only with a cause line).
        // Re-recorded 2026-11-23, cause: the F2 fix pass: docks keep to their wall's 12 m street block (EX-1) and the shed and smelter take
        // wall trenches again (F1b's faces); was 1 c333196b4c7d91a0, 4242 a3a2b633005e7e22.
        [TestCase(1, "62bf7f988f3431a4")]
        [TestCase(4242, "ff57162af3780cda")]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void MatchesTheRecordedGroundHash(int seed, string hash)
        {
            string h = On(seed).Level.Grid.Hash().ToString("x16");
            if (hash == "0000000000000000") Assert.Inconclusive($"record in the Editor: seed {seed} = \"{h}\"");
            Assert.AreEqual(hash, h);
        }

        // ---- 1. determinism and isolation

        [Test]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void TheGroundIsOnInTheFoundryProfile_AndOffLeavesNoCutNoDockAndNoDraw()
        {
            Assert.IsTrue(P.Ground);
            Assert.IsFalse(DistrictProfile.Undercity.Ground, "the Undercity never draws it");
            var off = Without(4);
            Assert.AreEqual(0, off.Trenches.Count + off.Docks.Count + off.GroundDraws);
        }

        [Test]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void TheSameSeedGivesTheSameGround_AndItDrawsOnItsOwnStream()
        {
            var a = On(7); var b = On(7);
            Assert.AreEqual(a.Level.Grid.Hash(), b.Level.Grid.Hash());
            Assert.AreEqual((a.Trenches.Count, a.Docks.Count, a.GroundDraws), (b.Trenches.Count, b.Docks.Count, b.GroundDraws));
            Assert.Greater(a.GroundDraws, 0);
        }

        // Every layout and structure draw, hall, mark and structure piece is as with the pass off (K2): the pass runs last on its own stream.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void K2_EveryDrawHallMarkAndPieceIsAsWithoutTheGround_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed);
                Assert.AreEqual((off.Draws, off.StructureDraws), (on.Draws, on.StructureDraws), $"seed {seed}: draws");
                CollectionAssert.AreEqual(off.Halls, on.Halls, $"seed {seed}: halls");
                Assert.AreEqual(off.Level.Marks.Count, on.Level.Marks.Count, $"seed {seed}: marks");
                for (int i = 0; i < on.Level.Marks.Count; i++)
                    Assert.AreEqual((off.Level.Marks[i].Kind, off.Level.Marks[i].X, off.Level.Marks[i].Y, off.Level.Marks[i].Z), (on.Level.Marks[i].Kind, on.Level.Marks[i].X, on.Level.Marks[i].Y, on.Level.Marks[i].Z), $"seed {seed}: mark {i}");
                Assert.AreEqual((off.Housing.Count, off.Fillers.Count, off.RoofCover.Count, off.Bridge.Built), (on.Housing.Count, on.Fillers.Count, on.RoofCover.Count, on.Bridge.Built), $"seed {seed}: structure");
            }
        }

        // The grid with the pass on differs from off only in the listed cut cells (the y 0 floor voxel gone) and dock boxes (y 1 filled).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void TheGroundWritesOnlyItsCutsAndDocks_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var a = on.Level.Grid; var b = off.Level.Grid;
                int cuts = 0, docks = 0;
                for (int i = 0; i < a.Cells.Length; i++)
                {
                    if (a.Cells[i] == b.Cells[i]) continue;
                    int x = i % a.W, z = (i / a.W) % a.D, y = i / (a.W * a.D);
                    if (y == 0) { Assert.IsTrue(FoundryGround.IsCut(on, x, z) && a.Cells[i] == 0, $"seed {seed}: floor cell {x},{z} changed off every cut"); cuts++; continue; }
                    Assert.AreEqual(1, y, $"seed {seed}: cell {x},{y},{z} above the dock row");
                    Assert.IsTrue(on.Docks.Exists(d => d.Rect.Contains(x, z)), $"seed {seed}: cell {x},1,{z} changed off every dock");
                    docks++;
                }
                int wantCuts = 0; foreach (var t in on.Trenches) foreach (var o in t.Open) wantCuts += 2 * (o[1] - o[0]);
                Assert.AreEqual(wantCuts, cuts, $"seed {seed}: every listed cut cell is cut");
                Assert.AreEqual(on.Docks.Count * P.DockW * P.DockD, docks, $"seed {seed}: every dock box is filled");
            }
        }

        // ---- 2. placement (FG7, FG10 in voxels)

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void EveryCutIsTwoWideOneDeep_ThreeToFourMetresOffItsBuildingFace_InsideTheMargin_AndCutsAndDocksStayOffEveryKeepOutReachDiscAndMarkSquare_Seeds1To60()
        {
            int runs = 0, open = 0; var log = new List<string>();
            foreach (int seed in Seeds())
            {
                var f = On(seed); var g = f.Level.Grid; var p = f.Profile;
                var keep = FoundryStructure.HousingKeep(f); keep.Add(FoundryGen.DiscSquare(p));
                var reach = FoundryGround.Reach(f); var marks = FoundryGround.MarkKeep(f); var rects = FoundryGround.TrenchRects(f); var anchors = FoundryGround.Anchors(p);   // the shed's and smelter's runs may lie in a site anchor
                int seedOpen = 0;
                foreach (var t in f.Trenches)
                {
                    runs++;
                    var hall = rects[t.Hall];
                    int face0 = t.Face == FoundryGround.North ? hall.Z1 : t.Face == FoundryGround.South ? hall.Z0 - 1 : t.Face == FoundryGround.East ? hall.X1 : hall.X0 - 1;
                    int sign = t.Face == FoundryGround.North || t.Face == FoundryGround.East ? 1 : -1;
                    foreach (var o in t.Open)
                    {
                        seedOpen++;
                        for (int a = o[0]; a < o[1]; a++)
                            for (int b = t.Line - 1; b <= t.Line; b++)
                            {
                                int x = t.AlongX ? a : b, z = t.AlongX ? b : a;
                                Assert.AreEqual(0, g.Get(x, 0, z), $"seed {seed}: cut {x},{z} has no floor voxel");
                                Assert.AreEqual(0, g.Get(x, 1, z), $"seed {seed}: cut {x},{z} open above");
                                int off = (b - face0) * sign;
                                Assert.IsTrue(off >= 3 && off <= 4 && off < p.HallMargin, $"seed {seed}: cut {x},{z} is {off} m off its face");
                                foreach (var k in keep) if (t.Hall < f.Halls.Count || !anchors.Contains(k)) Assert.IsFalse(k.Contains(x, z), $"seed {seed}: cut {x},{z} in keep-out {k}");
                                foreach (var st in p.Streets) Assert.IsFalse(st.Area.Contains(x, z));
                                Assert.IsFalse(FoundryGround.Near(reach, x, z, x + 1, z + 1), $"seed {seed}: cut {x},{z} in a gameplay reach disc");
                                foreach (var k in marks) Assert.IsFalse(k.Contains(x, z), $"seed {seed}: cut {x},{z} within {p.MarkClearM} m of a ground mark or mission spot {k}");
                            }
                        for (int b = t.Line - 2; b <= t.Line + 1; b += 3)   // the rims keep their floor
                            for (int a = o[0]; a < o[1]; a++) Assert.AreNotEqual(0, g.Get(t.AlongX ? a : b, 0, t.AlongX ? b : a), $"seed {seed}: rim {a},{b}");
                    }
                }
                foreach (var d in f.Docks)
                    for (int z = d.Rect.Z0; z < d.Rect.Z1; z++)
                        for (int x = d.Rect.X0; x < d.Rect.X1; x++)
                        {
                            foreach (var k in keep) Assert.IsFalse(k.Contains(x, z), $"seed {seed}: dock {x},{z} in keep-out {k}");
                            Assert.IsFalse(FoundryGround.Near(reach, x, z, x + 1, z + 1), $"seed {seed}: dock {x},{z} in a gameplay reach disc");
                            foreach (var k in marks) Assert.IsFalse(k.Contains(x, z), $"seed {seed}: dock {x},{z} within {p.MarkClearM} m of a ground mark or mission spot {k}");
                        }
                open += seedOpen;
                log.Add($"{seed}:{f.Trenches.Count}/{seedOpen}/{f.Docks.Count}");
            }
            Assert.Greater(open, runs / 2, "the runs have open lengths");
            Assert.Pass("seed:runs/open lengths/docks " + string.Join(" ", log));
        }

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void EveryRunKeepsTwoMetresAtBothEnds_OpenLengthsFourToEight_GratesAtMostSeventyPercent_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var g = f.Level.Grid;
                foreach (var t in f.Trenches)
                {
                    Assert.GreaterOrEqual(t.A1 - t.A0, p.TrenchMin, $"seed {seed}");
                    int cut = 0, prev = t.A0 + p.TrenchKeep;
                    foreach (var o in t.Open)
                    {
                        Assert.GreaterOrEqual(o[0], prev + p.GrateLo, $"seed {seed}: a grate before every open length");
                        Assert.IsTrue(o[1] - o[0] >= p.OpenLo && o[1] - o[0] <= p.OpenHi, $"seed {seed}: open length {o[1] - o[0]}");
                        Assert.LessOrEqual(o[1], t.A1 - p.TrenchKeep, $"seed {seed}: the far end keep");
                        cut += o[1] - o[0]; prev = o[1];
                    }
                    for (int k = 0; k < p.TrenchKeep; k++)
                        foreach (int a in new[] { t.A0 + k, t.A1 - 1 - k })
                            for (int b = t.Line - 1; b <= t.Line; b++) Assert.AreNotEqual(0, g.Get(t.AlongX ? a : b, 0, t.AlongX ? b : a), $"seed {seed}: end keep {a}");
                    int mid = t.A1 - t.A0 - 2 * p.TrenchKeep;
                    if (cut > 0) Assert.LessOrEqual((mid - cut) * 100, p.GrateMaxPct * mid, $"seed {seed}: grates at most {p.GrateMaxPct} %");
                }
            }
        }

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void EveryDockIsEightByFourByOne_AgainstAHallFace_WithAFreeApron_OffEveryCut_AndEverySeedHasEnough_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var g = f.Level.Grid; var p = f.Profile;
                Assert.GreaterOrEqual(f.Docks.Count, p.DockMin, $"seed {seed}: docks");
                var perHall = new Dictionary<int, int>();
                foreach (var d in f.Docks)
                {
                    perHall[d.Hall] = perHall.TryGetValue(d.Hall, out int n) ? n + 1 : 1;
                    Assert.AreEqual(p.DockW * p.DockD, d.Rect.W * d.Rect.D, $"seed {seed}: dock {d.Rect}");
                    Assert.AreEqual(d.Face == FoundryGround.North || d.Face == FoundryGround.South ? p.DockW : p.DockD, d.Rect.W);
                    for (int z = d.Rect.Z0; z < d.Rect.Z1; z++)
                        for (int x = d.Rect.X0; x < d.Rect.X1; x++)
                        {
                            Assert.AreNotEqual(0, g.Get(x, 1, z), $"seed {seed}: dock {x},{z} solid at 1");
                            Assert.AreEqual(0, g.Get(x, 2, z), $"seed {seed}: dock {x},{z} 1 m high");
                        }
                    var hall = f.Halls[d.Hall];
                    bool against = d.Face == FoundryGround.North ? d.Rect.Z0 == hall.Z1 : d.Face == FoundryGround.South ? d.Rect.Z1 == hall.Z0 : d.Face == FoundryGround.East ? d.Rect.X0 == hall.X1 : d.Rect.X1 == hall.X0;
                    Assert.IsTrue(against, $"seed {seed}: dock {d.Rect} against hall {hall} face {d.Face}");
                    for (int z = d.Apron.Z0; z < d.Apron.Z1; z++)
                        for (int x = d.Apron.X0; x < d.Apron.X1; x++)
                        {
                            Assert.AreEqual(0, g.Get(x, 1, z), $"seed {seed}: apron {x},{z}");
                            Assert.AreNotEqual(0, g.Get(x, 0, z), $"seed {seed}: apron floor {x},{z}");
                        }
                    Assert.AreEqual(p.DockApron, d.Face == FoundryGround.North || d.Face == FoundryGround.South ? d.Apron.D : d.Apron.W);
                    var near = d.Rect.Grow(p.TrenchGapDock);
                    for (int z = near.Z0; z < near.Z1; z++) for (int x = near.X0; x < near.X1; x++) Assert.IsFalse(FoundryGround.IsCut(f, x, z), $"seed {seed}: cut {x},{z} by dock {d.Rect}");
                }
                foreach (var kv in perHall) Assert.LessOrEqual(kv.Value, p.DockPerHall, $"seed {seed}: hall {kv.Key}");
            }
        }

        // The dock's front sits on two bays of the kit's lattice (KitPlan.Face: corner + bays x 4 m + corner, counted from the face's origin).
        [Test]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void EveryDockFrontIsTwoBaysOfTheFaceLattice()
        {
            var f = On(4242); var p = f.Profile;
            Assert.Greater(f.Docks.Count, 0);
            foreach (var d in f.Docks)
            {
                FoundryGround.FaceOrigin(f.Halls[d.Hall], d.Face, out int ox, out int oz, out int len);
                FoundryGround.Face(p, len, out int c0, out int bays);
                Assert.IsTrue(d.Bay >= 1 && d.Bay + 1 <= bays - 2, $"bay {d.Bay} of {bays}");
                int u0 = c0 + d.Bay * p.GroundBay;
                FoundryGround.Cell(ox, oz, d.Face, u0, 0, out int x, out int z);
                Assert.IsTrue(d.Rect.Contains(x, z), $"the dock's first front cell {x},{z} in {d.Rect}");
                FoundryGround.Cell(ox, oz, d.Face, u0 + p.DockW - 1, 0, out x, out z);
                Assert.IsTrue(d.Rect.Contains(x, z), $"the dock's last front cell {x},{z} in {d.Rect}");
            }
        }

        // EX-1: a dock never crosses a 12 m street-chunk line out from its wall: every dock cell shares District's street chunk cell
        // (x / DockBlock, z / DockBlock) with the wall cell behind it, so it breaks with its hall's wall, never as a chunk of its own.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void EveryDockCellSharesItsWallCellsStreetBlock_Seeds1To60()
        {
            int n = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                foreach (var d in f.Docks)
                {
                    int ox = FoundryGround.OutX[d.Face], oz = FoundryGround.OutZ[d.Face];
                    for (int z = d.Rect.Z0; z < d.Rect.Z1; z++)
                        for (int x = d.Rect.X0; x < d.Rect.X1; x++)
                        {
                            int wx = ox > 0 ? d.Rect.X0 - 1 : ox < 0 ? d.Rect.X1 : x, wz = oz > 0 ? d.Rect.Z0 - 1 : oz < 0 ? d.Rect.Z1 : z;
                            Assert.AreEqual((wx / p.DockBlock, wz / p.DockBlock), (x / p.DockBlock, z / p.DockBlock), $"seed {seed}: dock {d.Rect} cell {x},{z} off its wall cell {wx},{wz}'s street block");
                            Assert.AreNotEqual(0, f.Level.Grid.Get(wx, 1, wz), $"seed {seed}: the wall behind {x},{z}");
                        }
                    n++;
                }
            }
            Assert.Greater(n, 60, "docks checked");
        }

        // The shed and the smelter take wall trenches as F1b drew them (TrenchRects after the halls), on some seeds.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void TheShedAndTheSmelterTakeWallTrenches_AsF1bDrewThem()
        {
            int shed = 0, smelter = 0;
            foreach (int seed in Seeds())
            {
                var f = On(seed); var rects = FoundryGround.TrenchRects(f);
                Assert.AreEqual(f.Halls.Count + (f.Shed.W > 0 ? 1 : 0) + (f.Profile.Smelter.W > 0 ? 1 : 0), rects.Count, $"seed {seed}");
                foreach (var t in f.Trenches)
                {
                    if (t.Hall < f.Halls.Count) continue;
                    if (rects[t.Hall].Equals(f.Shed)) shed++; else if (rects[t.Hall].Equals(f.Profile.Smelter)) smelter++;
                }
            }
            Assert.Greater(shed, 0, "shed runs"); Assert.Greater(smelter, 0, "smelter runs");
            Assert.Pass($"shed runs {shed}, smelter runs {smelter} over seeds 1-60 and 4242");
        }

        // ---- 4. the truck route

        // Every column within TruckLaneW / 2 + 4 of both Convoy branches is the same with the pass on and off.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void EveryColumnNearTheConvoyRouteIsAsWithoutTheGround_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile; var a = on.Level.Grid; var b = off.Level.Grid;
                int h = p.TruckLaneW / 2 + 4;
                foreach (var q in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
                    for (int k = 0; k + 1 < q.Length; k++)
                    {
                        var r = new Rect2(Math.Min(q[k][0], q[k + 1][0]) - h, Math.Min(q[k][1], q[k + 1][1]) - h, Math.Max(q[k][0], q[k + 1][0]) + h + 1, Math.Max(q[k][1], q[k + 1][1]) + h + 1);
                        for (int z = Math.Max(0, r.Z0); z < Math.Min(a.D, r.Z1); z++)
                            for (int x = Math.Max(0, r.X0); x < Math.Min(a.W, r.X1); x++)
                                for (int y = 0; y < 3; y++)
                                    if (a.Get(x, y, z) != b.Get(x, y, z)) Assert.Fail($"seed {seed}: {x},{y},{z} by the Convoy route");
                    }
            }
        }

        // ---- 7. reachability: the walk crosses a trench where a body can

        // The mech walk (a 7 m footprint) from the insertion reaches every street, plaza and pad cell it reached without the pass, and the
        // middle of every open length (it walks over the cut, never into it).
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's ground pass (seed pins, sweeps, toggles); op 2 is the one file, whose trench cuts and docks FoundryMapLintTests lints; moves to archive/ with FoundryGround")]
        public void TheWalkReachesWhatItReachedWithoutTheGround_AndCrossesEveryOpenLength_Seeds1To60()
        {
            bool[] bufOn = null, bufOff = null; int besideAll = 0;
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile; var g = on.Level.Grid;
                bufOn = FoundryGen.Walk(g, on.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOn);
                bufOff = FoundryGen.Walk(off.Level.Grid, off.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOff);
                int beside = 0;
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                    {
                        int i = g.Index(x, 1, z);
                        if (!bufOff[i] || bufOn[i] || on.Docks.Exists(d => d.Rect.Contains(x, z))) continue;   // under a dock the walk stands a metre up
                        if (!on.Docks.Exists(d => d.Rect.Grow(p.WalkFoot + 1).Contains(x, z))) Assert.Fail($"seed {seed}: {x},{z} reached without the ground, not with it");
                        beside++; besideAll++;   // beside a dock, not under it: a dock that closed a passage would show here
                    }
                Assert.LessOrEqual(beside, BesideDockMax, $"seed {seed}: {beside} cells beside docks the walk lost");
                foreach (var t in on.Trenches)
                    foreach (var o in t.Open)
                    {
                        int a = (o[0] + o[1]) / 2, x = t.AlongX ? a : t.Line, z = t.AlongX ? t.Line : a;
                        if (bufOff[g.Index(x, 1, z)]) Assert.IsTrue(bufOn[g.Index(x, 1, z)], $"seed {seed}: the walk crosses the open length at {x},{z}");
                    }
            }
            Assert.Pass($"cells beside a dock (not under it) the walk lost, seeds 1-60 and 4242: {besideAll}");
        }
        // The walk's 1 m step-up skips the dock's first row, so only the dock's own cells should move up; a few beside it are forgiven.
        const int BesideDockMax = 8;

        // The Undercity and the Arena have every floor voxel (nothing for Nav's ground-cut rule to find).
        [Test]
        public void TheUndercityAndTheArenaHaveEveryFloorVoxel()
        {
            foreach (var g in new[] { RaidGen.Generate(4).Grid, ArenaGen.Generate(4).Level.Grid })
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                        if (g.Get(x, 0, z) == 0) Assert.Fail($"a hole at {x},{z}");
        }
    }
}
