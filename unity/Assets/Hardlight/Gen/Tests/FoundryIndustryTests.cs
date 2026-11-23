using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // The Foundry's mid-scale industry pass (slice E, design/plans/2026-11-22-foundry-industry-e.md s6 items 1 to 7): pipes, the ore line,
    // cranes and the tank farm as voxels (S) or view records (D), on their own stream after the ground pass. Seeds 1 to 60 and 4242, one
    // rule per test, engine-free. The shapes against the pieces jsons are checked by npm test (tests/hardlight/industry-shapes-check.mjs).
    public class FoundryIndustryTests
    {
        static DistrictProfile P { get { var p = DistrictProfile.Foundry; p.Works = false; return p; } }   // slice G pins and checks its own (FoundryWorksTests)
        static DistrictProfile Off { get { var p = DistrictProfile.Foundry; p.Industry = false; p.Works = false; return p; } }
        static IEnumerable<int> Seeds() { for (int s = 1; s <= 60; s++) yield return s; yield return 4242; }
        static FoundryLevel On(int seed, int alert = 2) => FoundryGen.Generate(seed, 1, P, alert);
        static FoundryLevel Without(int seed, int alert = 2) => FoundryGen.Generate(seed, 1, Off, alert);

        static readonly IndustryKind[] DKinds =
        {
            IndustryKind.BridgeSpan, IndustryKind.HeightGate, IndustryKind.ValveCluster, IndustryKind.Gallery, IndustryKind.SlewingJib,
            IndustryKind.PortalJib, IndustryKind.YardGantryBridge, IndustryKind.BottleRack, IndustryKind.YardMast16, IndustryKind.YardMast20,
        };

        // ---- pins

        // Recorded 2026-11-23 (Editor batch, Mono), cause: slice E, the industry pass (the first record; re-record only with a cause line).
        [TestCase(1, "0000000000000000")]
        [TestCase(4242, "0000000000000000")]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void MatchesTheRecordedIndustryHash(int seed, string hash)
        {
            string h = On(seed).Level.Grid.Hash().ToString("x16");
            if (hash == "0000000000000000") Assert.Inconclusive($"record in the Editor: seed {seed} = \"{h}\"");
            Assert.AreEqual(hash, h);
        }

        // ---- 1. determinism and isolation

        [Test]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void TheIndustryIsOnInTheFoundryProfile_AndOffLeavesNoPieceAndNoDraw()
        {
            Assert.IsTrue(P.Industry);
            Assert.IsFalse(DistrictProfile.Undercity.Industry, "the Undercity never draws it");
            var off = Without(4);
            Assert.AreEqual(0, off.Industry.Count + off.IndustryDraws + off.IndustryDropped.Count);
        }

        [Test]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void TheSameSeedGivesTheSameIndustry_AndItDrawsOnItsOwnStream()
        {
            var a = On(7); var b = On(7);
            Assert.AreEqual(a.Level.Grid.Hash(), b.Level.Grid.Hash());
            Assert.AreEqual((a.Industry.Count, a.IndustryDraws), (b.Industry.Count, b.IndustryDraws));
            Assert.Greater(a.IndustryDraws, 0);
        }

        // Every layout, structure and ground draw, hall, mark, structure piece, trench and dock is as with the pass off (K2).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void K2_EveryDrawMarkPieceTrenchAndDockIsAsWithoutTheIndustry_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed);
                Assert.AreEqual((off.Draws, off.StructureDraws, off.GroundDraws), (on.Draws, on.StructureDraws, on.GroundDraws), $"seed {seed}: draws");
                CollectionAssert.AreEqual(off.Halls, on.Halls, $"seed {seed}: halls");
                Assert.AreEqual(off.Level.Marks.Count, on.Level.Marks.Count, $"seed {seed}: marks");
                for (int i = 0; i < on.Level.Marks.Count; i++)
                    Assert.AreEqual((off.Level.Marks[i].Kind, off.Level.Marks[i].X, off.Level.Marks[i].Z), (on.Level.Marks[i].Kind, on.Level.Marks[i].X, on.Level.Marks[i].Z), $"seed {seed}: mark {i}");
                Assert.AreEqual((off.Housing.Count, off.Fillers.Count, off.RoofCover.Count, off.Bridge.Built), (on.Housing.Count, on.Fillers.Count, on.RoofCover.Count, on.Bridge.Built), $"seed {seed}: structure");
                Assert.AreEqual((off.Trenches.Count, off.Docks.Count), (on.Trenches.Count, on.Docks.Count), $"seed {seed}: ground");
            }
        }

        // The grid with the pass on differs from off only inside the S boxes of the pieces it lists (K1's skin writes none), and every S box is
        // solid with its piece's ink.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void TheIndustryWritesOnlyItsSolidBoxes_AndEveryOneIsSolid_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var a = on.Level.Grid; var b = off.Level.Grid;
                var inside = new HashSet<int>();
                foreach (var pc in on.Industry)
                {
                    if (!pc.Solid || pc.Skin) continue;
                    foreach (var bx in pc.Boxes)
                        for (int y = bx[1]; y < bx[4]; y++) for (int z = bx[2]; z < bx[5]; z++) for (int x = bx[0]; x < bx[3]; x++)
                        {
                            Assert.AreNotEqual(0, a.Get(x, 1 + y, z), $"seed {seed}: {pc.Group} {pc.Kind} cell {x},{y},{z} is solid");
                            Assert.AreEqual(0, b.Get(x, 1 + y, z), $"seed {seed}: {pc.Group} {pc.Kind} cell {x},{y},{z} was air before E");
                            inside.Add(a.Index(x, 1 + y, z));
                        }
                }
                int changed = 0;
                for (int i = 0; i < a.Cells.Length; i++)
                {
                    if (a.Cells[i] == b.Cells[i]) continue;
                    changed++;
                    if (!inside.Contains(i)) Assert.Fail($"seed {seed}: cell {i % a.W},{i / (a.W * a.D)},{(i / a.W) % a.D} changed off every S box");
                }
                Assert.AreEqual(inside.Count, changed, $"seed {seed}: every listed cell is written");
            }
        }

        // ---- 2. the truth rule (S at or under 14 m and every top off the street; D over open ground only high, and only the D kinds)

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void TheSolidRule_NoSolidCellOverOpenGround_DPartsAreTheViewOnlyKinds_AndHangAtLeast12mOverOpenGround_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var open = FoundryIndustry.Open(p);
                foreach (var pc in f.Industry)
                {
                    bool d = Array.IndexOf(DKinds, pc.Kind) >= 0;
                    Assert.AreEqual(!d, pc.Solid, $"seed {seed}: {pc.Group} {pc.Kind} is {(d ? "D" : "S")}");
                    foreach (var b in pc.Boxes)
                    {
                        var r = new Rect2(b[0], b[2], b[3], b[5]);
                        foreach (var o in open)
                        {
                            if (!o.Overlaps(r)) continue;
                            if (pc.Solid) Assert.IsTrue(pc.Skin, $"seed {seed}: {pc.Group} {pc.Kind} S box {r} over open ground {o}");
                            else Assert.GreaterOrEqual(b[1], p.IndOverMin, $"seed {seed}: {pc.Group} {pc.Kind} hangs under {p.IndOverMin} m over {o} (K10)");
                        }
                    }
                }
            }
        }

        // Every S top higher than IndSolidMax lies off every street, plaza, lane, rail and pad (the rule's other half: "every top off the
        // street"), and every D part over the street is the bridge span or a height gate at IndSolidMax or more.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void TheSolidRule_TopsOver14AreOffTheStreet_AndOnlyTheSpanAndTheGatesCrossAStreet_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile;
                foreach (var pc in f.Industry)
                    foreach (var b in pc.Boxes)
                    {
                        var r = new Rect2(b[0], b[2], b[3], b[5]);
                        foreach (var st in p.Streets)
                        {
                            if (!st.Area.Overlaps(r)) continue;
                            if (pc.Skin) continue;
                            Assert.IsFalse(pc.Solid, $"seed {seed}: {pc.Group} {pc.Kind} S over the {st.Name}");
                            if (pc.Kind == IndustryKind.SlewingJib || pc.Kind == IndustryKind.PortalJib) Assert.Fail($"seed {seed}: {pc.Group}'s jib parked over the {st.Name}");
                            Assert.GreaterOrEqual(b[1], p.IndSolidMax, $"seed {seed}: {pc.Group} {pc.Kind} under {p.IndSolidMax} m over the {st.Name}");
                        }
                    }
            }
        }

        // ---- 3. nothing walkable over the Convoy lane: every column within TruckLaneW / 2 + LaneMargin of both routes is identical on and off,
        // at every height, at alerts 1 to 3

        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void NothingWalkableOverTheConvoyLane_EveryLaneColumnIsAsWithoutTheIndustry_Seeds1To60_Alerts1To3()
        {
            foreach (int alert in new[] { 1, 2, 3 })
                foreach (int seed in Seeds())
                {
                    if (alert != 2 && seed > 20 && seed != 4242) continue;   // alerts 1 and 3 move only mission marks: seeds 1 to 20 and 4242
                    var on = On(seed, alert); var off = Without(seed, alert); var p = on.Profile; var a = on.Level.Grid; var b = off.Level.Grid;
                    int h = p.TruckLaneW / 2 + p.LaneMargin, cols = 0;
                    foreach (var q in new[] { p.ConvoyRoute, FoundryGen.BranchB(p) })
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
                    foreach (var pc in on.Industry)
                        foreach (var r in FoundryStructure.LaneBand(p))
                            if (pc.Solid && !pc.Skin) Assert.IsFalse(r.Grow(p.IndLaneM - 1).Overlaps(pc.Rect), $"seed {seed}: {pc.Group} {pc.Kind} within {p.IndLaneM} m of the lane band");
                }
        }

        // ---- 4. placement: off every keep-out (the named exceptions apart), the band, the marks, the perches, F2's cuts and docks

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void EverySolidPieceIsOffEveryKeepOutMarkPerchTrenchAndDock_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var p = f.Profile; var keep = FoundryIndustry.Keep(f); var pts = FoundryIndustry.Points(f);
                var fences = new List<Rect2>(); foreach (var x in f.Fillers) if (x.Kind == FillerKind.Fence) fences.Add(x.Rect.Grow(p.IndFillerM));
                foreach (var pc in f.Industry)
                {
                    if (!pc.Solid || pc.Skin) continue;
                    var r = pc.Rect; string at = $"seed {seed}: {pc.Group} {pc.Kind} {r}";
                    foreach (var k in keep) if (k.Overlaps(r)) Assert.IsTrue(pc.OnFence && fences.Contains(k), $"{at} in keep-out {k}");
                    Assert.IsFalse(FoundryStructure.InBand(p, r), $"{at} in the 63-90 m band");
                    foreach (var q in pts) Assert.IsFalse(r.Grow(q[2] - 1).Contains(q[0], q[1]), $"{at} within {q[2]} m of {q[0]},{q[1]}");
                    foreach (var m in f.Level.Marks)
                        if (m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot) Assert.IsFalse(r.Grow(p.IndPerchM - 1).Contains(m.X, m.Z), $"{at}: an S top within {p.IndPerchM} m of {m.Kind} {m.X},{m.Z} (K12)");
                    foreach (var t in f.Trenches) Assert.IsFalse(FoundryIndustry.TrenchRect(t).Grow(p.IndGroundM).Overlaps(r), $"{at} on a trench run");
                    foreach (var d in f.Docks) Assert.IsFalse(d.Rect.Grow(p.IndGroundM).Overlaps(r) || d.Apron.Grow(p.IndGroundM).Overlaps(r), $"{at} on a dock");
                }
            }
        }

        // Rule 3 and K8: no piece, S or D, crosses a sight line a sniper can reach or a skyline line.
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void NoPieceCrossesASniperSightLineOrASkylineLine_Seeds1To60()
        {
            foreach (int seed in Seeds())
            {
                var f = On(seed); var lines = FoundryIndustry.HeldLines(f);
                foreach (var pc in f.Industry)
                {
                    if (pc.Skin) continue;
                    foreach (var b in pc.Boxes)
                        foreach (var ln in lines)
                            Assert.IsFalse(FoundryStructure.Crosses(ln, new Rect2(b[0], b[2], b[3], b[5]), b[1], b[4]), $"seed {seed}: {pc.Group} {pc.Kind} crosses a line");
                }
            }
        }

        // R1 runs x R1X0..R1X1 on the north edge, an end housing at each end (K19), a cradle under every module, the pipe's walk at 6 m.
        [Test]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void R1_TheGasMainEndsInTwoHousings_ACradleUnderEveryModule_ABellowsEvery64m()
        {
            var f = On(4242); var p = f.Profile; var r1 = f.Industry.FindAll(pc => pc.Group == "R1");
            var hs = r1.FindAll(pc => pc.Kind == IndustryKind.EndHousing); Assert.AreEqual(2, hs.Count);
            Assert.AreEqual(p.R1X0, hs[0].Rect.X0); Assert.AreEqual(p.R1X1, hs[1].Rect.X1);
            var pipes = r1.FindAll(pc => pc.Kind == IndustryKind.GiantPipe || pc.Kind == IndustryKind.Bellows);
            Assert.AreEqual(pipes.Count, r1.FindAll(pc => pc.Kind == IndustryKind.Cradle).Count, "a cradle a module");
            Assert.AreEqual(pipes.Count / p.R1BellowsEvery, r1.FindAll(pc => pc.Kind == IndustryKind.Bellows).Count);
            Assert.AreEqual(hs[1].Rect.X0 - hs[0].Rect.X1, pipes.Count * p.R1Module, "the pipe joins both housings");
            foreach (var pc in pipes) Assert.AreEqual(6, pc.Top, "the pipe's walk is at 6 m");
            Assert.AreEqual(p.D, hs[0].Rect.Z1, "no strip behind the main at the map edge");
        }

        // C1: perpendicular to the north street, its span over the street and pavements at IndSolidMax or more, its towers off the street and
        // the lane band + 4 m, its two gates 16 to 32 m off; built on seeds 1 to 60 and 4242 at alerts 1 to 3 (else listed with the gate).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void C1_ThePipeBridgeIsBuiltOnEverySeed_SpanOver14_TowersOffTheStreet_GatesOff16To32()
        {
            var bare = new StringBuilder();
            foreach (int alert in new[] { 1, 2, 3 })
                foreach (int seed in Seeds())
                {
                    var f = On(seed, alert); var p = f.Profile; var st = p.Streets[2].Area;
                    var towers = f.Industry.FindAll(pc => pc.Kind == IndustryKind.BridgeTower);
                    var span = f.Industry.Find(pc => pc.Kind == IndustryKind.BridgeSpan);
                    if (span == null) { bare.AppendLine($"seed {seed} alert {alert}: {string.Join("; ", f.IndustryDropped)}"); continue; }
                    Assert.AreEqual(2, towers.Count);
                    Assert.IsTrue(span.Rect.Z0 < st.Z0 && span.Rect.Z1 > st.Z1, "the span crosses the street whole");
                    Assert.AreEqual(towers[0].Rect.X0, towers[1].Rect.X0, "perpendicular: both towers on one x");
                    Assert.GreaterOrEqual(span.Bottom, p.IndSolidMax);
                    Assert.AreEqual(2, span.Holders.Count, "the span hangs from both towers");
                    foreach (var t in towers)
                    {
                        Assert.IsFalse(t.Rect.Grow(3).Overlaps(st), $"seed {seed}: tower {t.Rect} 4 m off the street");
                        foreach (var lb in FoundryStructure.LaneBand(p)) Assert.IsFalse(lb.Grow(p.IndLaneM).Overlaps(t.Rect), $"seed {seed}: tower {t.Rect} off the lane band + 4");
                    }
                    int cx = span.Rect.CX;
                    foreach (var g in f.Industry.FindAll(pc => pc.Kind == IndustryKind.HeightGate))
                    {
                        int d = Math.Abs(g.Rect.X0 - cx);
                        Assert.IsTrue(d >= p.C1GateLo && d <= p.C1GateHi, $"seed {seed}: gate {d} m off the bridge");
                        Assert.GreaterOrEqual(g.Bottom, p.IndSolidMax);
                    }
                }
            if (bare.Length > 0) Assert.Fail("seeds with no pipe bridge:\n" + bare);
        }

        // Every group the plan lists is built on seeds 1 to 60 and 4242 (none dropped by a keep-out).
        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void EveryGroupIsBuiltOnEverySeed_NoneDropped_Seeds1To60()
        {
            var log = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var f = On(seed);
                foreach (var g in new[] { "R1", "C1", "G1", "G2", "T1", "T2", "K1", "K2", "K3", "K4", "F1", "P" })
                    if (!f.Industry.Exists(pc => pc.Group == g)) log.AppendLine($"seed {seed}: no {g}");
                foreach (var d in f.IndustryDropped) log.AppendLine($"seed {seed}: dropped {d}");
            }
            if (log.Length > 0) Assert.Fail(log.ToString());
        }

        // Every D part that hangs from S voxels names holder cells that are solid in the grid (the view hides the part when one falls).
        [Test]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void EveryHangingDPartNamesSolidHolderCells()
        {
            var f = On(4242); var g = f.Level.Grid; int n = 0;
            foreach (var pc in f.Industry)
                foreach (var h in pc.Holders) { Assert.AreNotEqual(0, g.Get(h[0], 1 + h[1], h[2]), $"{pc.Group} {pc.Kind}: holder {h[0]},{h[1]},{h[2]}"); n++; }
            foreach (var k in new[] { IndustryKind.BridgeSpan, IndustryKind.Gallery, IndustryKind.SlewingJib, IndustryKind.PortalJib, IndustryKind.YardGantryBridge })
                Assert.IsTrue(f.Industry.Exists(pc => pc.Kind == k && pc.Holders.Count > 0), $"{k} has holders");
            Assert.Greater(n, 8);
        }

        // ---- the Stop 5 deck: K1 is a skin over Gen's own legs and closed 30 x 40 deck (the r2 parked gantry's voxels, no Gen change)

        [Test]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void K1_TheStop5DeckIsClosed_TheSkinsBoxesAreGensOwnVoxels_WithTheIndustryOnAndOff()
        {
            foreach (var f in new[] { On(4242), Without(4242) })
            {
                var p = f.Profile; var g = f.Level.Grid;
                int x0 = int.MaxValue, z0 = int.MaxValue, x1 = 0, z1 = 0;
                foreach (var leg in p.GantryLegs) { x0 = Math.Min(x0, leg[0]); z0 = Math.Min(z0, leg[1]); x1 = Math.Max(x1, leg[0] + p.GantryLeg); z1 = Math.Max(z1, leg[1] + p.GantryLeg); }
                for (int z = z0; z < z1; z++)
                    for (int x = x0; x < x1; x++)
                        for (int y = p.DeckY - p.GantryDeckT; y < p.DeckY; y++)
                            Assert.AreNotEqual(0, g.Get(x, 1 + y, z), $"the deck is closed at {x},{y},{z}");
                var shape = IndustryShapes.Of(IndustryKind.YardGantry);
                Assert.AreEqual((x1 - x0, z1 - z0), (shape.W, shape.D), "the skin is the deck's size");
                foreach (var b in shape.Boxes)
                    for (int y = b[1]; y < b[4]; y++) for (int z = b[2]; z < b[5]; z++) for (int x = b[0]; x < b[3]; x++)
                        Assert.AreNotEqual(0, g.Get(x0 + x, 1 + y, z0 + z), $"the skin's cell {x},{y},{z} is Gen's voxel");
                if (!p.Industry) continue;
                var k1 = f.Industry.Find(pc => pc.Kind == IndustryKind.YardGantry);
                Assert.IsTrue(k1 != null && k1.Skin && k1.Rect.Equals(new Rect2(x0, z0, x1, z1)), "K1 is recorded as a skin over the gantry");
                var br = f.Industry.Find(pc => pc.Kind == IndustryKind.YardGantryBridge);
                Assert.GreaterOrEqual(br.Bottom, p.DeckY, "the parked bridge stands on the rails (hook at 12 m or more)");
            }
        }

        // ---- 5. Strike and Uplink untouched: each compound's cells, the chimney fall, the tunnel and its approach, the disc

        [Test, Timeout(1800000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void StrikeCompoundsChimneyFallTunnelAndDiscAreAsWithoutTheIndustry_Seeds1To60()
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

        // ---- 7. nothing enclosed (K14): the mech walk from the insertion reaches the same street, plaza and pad cells as without E, and every
        // pocket, Sabotage spot and mission spot it reached without E it still reaches; no new walker-proof pocket a mech fits near E's pieces.

        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void K14_TheReachIsAsWithoutTheIndustry_AndEveryPocketAndSpotStaysReachable_Seeds1To60()
        {
            bool[] bufOn = null, bufOff = null;
            foreach (int seed in Seeds())
            {
                var on = On(seed); var p = on.Profile; var g = on.Level.Grid;
                bufOn = FoundryGen.Walk(g, on.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOn);
                var off = Without(seed); var go = off.Level.Grid;
                bufOff = FoundryGen.Walk(go, off.Level.Route[0], p.WalkClear, p.WalkFoot, p.MaxDrop, bufOff);
                var open = FoundryIndustry.Open(p);
                foreach (var r in open)
                    for (int z = Math.Max(0, r.Z0); z < Math.Min(p.D, r.Z1); z++)
                        for (int x = Math.Max(0, r.X0); x < Math.Min(p.L, r.X1); x++)
                        {
                            int i = g.Index(x, 1, z);
                            if (bufOn[i] != bufOff[i]) Assert.Fail($"seed {seed}: open cell {x},{z} reached {bufOn[i]} with E, {bufOff[i]} without");
                        }
                var m = on.Mission; var spots = new List<int[]>();
                spots.AddRange(m.LiftPockets); foreach (var a in m.Ambush) spots.Add(new[] { a[2], a[3], a[4] });
                spots.Add(m.Depot); spots.Add(m.Dock); spots.Add(m.Pickup); spots.Add(on.Level.Extract);
                foreach (var st in m.Strike) { spots.Add(st.Entry); spots.Add(st.Support); spots.Add(st.AltEntry); }
                foreach (var q in spots)
                    if (q != null && RaidGen.Reaches(go, bufOff, q, 4)) Assert.IsTrue(RaidGen.Reaches(g, bufOn, q, 4), $"seed {seed}: {q[0]},{q[1]},{q[2]} reached without E, not with it");
            }
        }

        const int WalkerNear = 4;
        [Test, Timeout(3600000)]
        [Ignore("retired by M3: tests the generator's industry pass (seed pins, sweeps, toggles); op 2 is the one file, whose kit pieces FoundryMapLintTests lints (K14 pockets, solid rule, R1, C1, holders); moves to archive/ with FoundryIndustry")]
        public void K14_TheIndustryMakesNoGroundPocketAMechFitsAndAWalkerCannotReach_Seeds1To60()
        {
            bool[] buf = null; var fail = new StringBuilder();
            foreach (int seed in Seeds())
            {
                var on = On(seed); var off = Without(seed); var p = on.Profile;
                var near = new List<Rect2>(); foreach (var pc in on.Industry) if (pc.Solid && !pc.Skin) near.Add(pc.Rect.Grow(8));
                buf = FoundryGen.Walk(off.Level.Grid, off.Level.Route[0], p.WalkClear, 2, p.MaxDrop, buf);
                var before = Pockets(off.Level.Grid, buf, near, p.WalkClear);
                buf = FoundryGen.Walk(on.Level.Grid, on.Level.Route[0], p.WalkClear, 2, p.MaxDrop, buf);
                var after = Pockets(on.Level.Grid, buf, near, p.WalkClear);
                int count = 0, ex = -1, ez = -1; int W = on.Level.Grid.W;
                foreach (var c in after) if (!before.Contains(c)) { count++; ex = c % W; ez = c / W; }
                if (count > 0) fail.AppendLine($"seed {seed}: {count} new pocket cells (one at {ex},{ez})");
            }
            if (fail.Length > 0) Assert.Fail("walker-proof ground pockets slice E made:\n" + fail);
        }

        // FoundryStructureTests.Pockets' twin: ground cells in the rects where a mech stands (3 x 3 clear for clear m) with no walker-reached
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

        // ---- shapes: the turn keeps a box inside the turned footprint

        [Test]
        public void Turn_KeepsEveryBoxInsideTheTurnedFootprint_AndYaw1TurnsLocalXToWorldMinusZ()
        {
            foreach (var kv in IndustryShapes.All)
                for (int yaw = 0; yaw < 4; yaw++)
                    foreach (var b in kv.Value.Boxes)
                    {
                        var w = IndustryShapes.Turn(b, kv.Value.W, kv.Value.D, yaw, 0, 0);
                        int fw = (yaw & 1) == 1 ? kv.Value.D : kv.Value.W, fd = (yaw & 1) == 1 ? kv.Value.W : kv.Value.D;
                        Assert.IsTrue(w[0] >= 0 && w[2] >= 0 && w[3] <= fw && w[5] <= fd && w[0] < w[3] && w[2] < w[5], $"{kv.Value.Id} yaw {yaw}");
                    }
            var t = IndustryShapes.Turn(new[] { 0, 0, 0, 1, 1, 1 }, 8, 4, 1, 0, 0);   // local x 0 (the start of +x) lands at world z top
            Assert.AreEqual(new[] { 0, 0, 7, 1, 1, 8 }, t);
        }
    }
}
