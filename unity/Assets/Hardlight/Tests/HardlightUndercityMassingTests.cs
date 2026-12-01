using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Undercity pass B (BOARD "Undercity pass B: plan", 2026-11-23): the Undercity's massing (UndercityGen) on its own stream. One rule per test
    // (M1 to M12) over a quick seed set; Massing_AllChecks_300Seeds runs the generator rules over seeds 1 to 300 by name.
    public class HardlightUndercityMassingTests
    {
        // 2026-11-23 (GDD-D196): the default Tune builds pass C's kit buildings; these rules are pass B's (tenements, walled block, mound), so they run
        // the pass B builder (UndercityGen.Tune.Kit = false) explicitly instead of whatever RaidGen.Generate(seed) falls into.
        // For the tests that build a District or a Raid (they take the authored map by default): no "undercity" map source and the pass B tune, restored after.
        static System.IDisposable PassB() => new PassBScope();
        sealed class PassBScope : System.IDisposable
        {
            readonly System.Func<string, string> src = Hardlight.Gen.Maps.AuthoredMap.Source; readonly bool kit = UndercityGen.Default.Kit;
            public PassBScope() { Hardlight.Gen.Maps.AuthoredMap.Source = n => n == "undercity" ? null : src(n); UndercityGen.Default.Kit = false; }
            public void Dispose() { Hardlight.Gen.Maps.AuthoredMap.Source = src; UndercityGen.Default.Kit = kit; }
        }
        static RaidLevel Pb(int seed) => RaidGen.Generate(seed, 1, null, new UndercityGen.Tune { Kit = false });
        static readonly int[] Quick = { 1, 2, 3, 4, 5, 7, 42, 99, 151, 218 };
        const int Clear = 12;

        static bool Empty(VoxelGrid g, int x, int z, int y0, int y1)   // metres y0..y1-1 above the street top are air
        {
            for (int y = y0; y < y1; y++) if (g.Get(x, 1 + y, z) != 0) return false;
            return true;
        }

        // ---- M1: no voxel below 12 m over a band-1 street, yard or gate cell
        static string M1(RaidLevel lv)
        {
            var g = lv.Grid; var u = lv.Under;
            foreach (int s in lv.Streets)
                for (int z = s; z < s + RaidGen.St; z++)
                    for (int x = 0; x < u.Kerb; x++) if (!Empty(g, x, z, 0, Clear)) return $"street z {s}: x {x} z {z}";
            foreach (var y in u.Yards)
                for (int z = y[1]; z < y[1] + y[3]; z++)
                    for (int x = y[0]; x < y[0] + y[2]; x++) if (!Empty(g, x, z, 0, Clear)) return $"yard {y[0]},{y[1]}: x {x} z {z}";
            var w = u.Walled;
            for (int z = w.Z; z < w.Z + w.D; z++)
                for (int x = w.GateX; x < w.GateX + w.GateW; x++) if (!Empty(g, x, z, 0, Math.Min(14, w.MassY0))) return $"gate x {x} z {z}";
            return null;
        }
        [Test] public void M1_NoVoxelBelow12mOverAStreetYardOrGateCell() { foreach (int s in Quick) Assert.IsNull(M1(Pb(s)), $"seed {s}"); }

        // ---- M2: the walk from the insertion reaches the podium, and two mechs pass abreast (16 m clear) over 75% or more of the band's streets
        static string M2(RaidLevel lv, bool walk = true)
        {
            var g = lv.Grid; var u = lv.Under;
            if (walk)
            {
                var seen = RaidGen.Walkable(g, lv.Route[0]);
                if (!RaidGen.Reaches(g, seen, lv.Route[lv.Route.Length - 1])) return "the walk misses the terminal";
            }
            int ok = 0, n = 0;
            foreach (int s in lv.Streets)
                for (int x = 0; x < u.Kerb; x++, n++) if (MaxFree(g, true, x, s, s + RaidGen.St) >= 16) ok++;
            var w = u.Walled;
            for (int z = w.Z; z < w.Z + w.D; z++, n++) if (MaxFree(g, false, z, w.GateX, w.GateX + w.GateW) >= 16) ok++;
            return ok * 4 >= n * 3 ? null : $"two abreast on {ok} of {n}";
        }
        static int MaxFree(VoxelGrid g, bool alongZ, int at, int lo, int hi)
        {
            int best = 0, run = 0;
            for (int u = lo; u < hi; u++)
            {
                bool free = true;
                for (int k = 1; k <= RaidGen.Clear && free; k++) if ((alongZ ? g.Get(at, k, u) : g.Get(u, k, at)) != 0) free = false;
                run = free ? run + 1 : 0; best = Math.Max(best, run);
            }
            return best;
        }
        [Test] public void M2_TheWalkPasses_AndTwoAbreastHoldsOn75Percent() { foreach (int s in Quick) Assert.IsNull(M2(Pb(s)), $"seed {s}"); }

        // ---- M3: every lot has a base, a middle and a top; heights 12 to 36 m (24 beside the mound, 20 on the kerb); the gradient
        static string M3(RaidLevel lv)
        {
            var g = lv.Grid; var u = lv.Under;
            var west = new List<int>(); var kerb = new List<int>();
            foreach (var l in u.Lots)
            {
                if (l.Kind == UcLotKind.WalledHalf) continue;
                if (l.X >= u.Kerb) continue;   // 2026-11-23 (pass C): the civic strip's kit megablocks (RaidGen StampKit) join Under.Lots with no base or floors; the rule is about the Undercity band
                if (l.Base < 6 || l.Base > 8) return $"lot {l.X},{l.Z}: base {l.Base}";
                bool k = l.Kind == UcLotKind.Kerb;
                if (k != (l.BaseInk == Ink.Slate || l.BaseInk == Ink.Stone)) return $"lot {l.X},{l.Z}: base ink {l.BaseInk} (kerb {k})";
                if (k && l.Base != 8) return $"kerb lot {l.X},{l.Z}: base {l.Base}";
                if (g.Get(l.X + l.W / 2, l.Base, l.Z) != l.BaseInk && g.Get(l.X + l.W / 2, l.Base, l.Z + l.D - 1) != l.BaseInk) return $"lot {l.X},{l.Z}: no base voxels";
                if (l.Kind == UcLotKind.Tower)
                {
                    if (l.ShaftTop < 28 || l.ShaftTop > 34) return $"tower top {l.ShaftTop}";
                    if (g.Get(l.ShaftX + 1, l.ShaftTop - 1, l.ShaftZ + 1) != l.RoofInk) return $"tower {l.X},{l.Z}: no shaft roof";
                    continue;
                }
                if (g.Get(l.X + 1, l.Roof, l.Z + 1) != l.RoofInk) return $"{l.Kind} {l.X},{l.Z}: no roof slab";
                bool ring = g.Get(l.X, l.Roof + 1, l.Z + l.D / 2) != 0 || g.Get(l.X + l.W - 1, l.Roof + 1, l.Z + l.D / 2) != 0 || g.Get(l.X + l.W / 2, l.Roof + 1, l.Z) != 0 || g.Get(l.X + l.W / 2, l.Roof + 1, l.Z + l.D - 1) != 0;
                if (!ring || g.Get(l.X + 2, l.Roof + 1, l.Z + l.D / 2) != 0) return $"{l.Kind} {l.X},{l.Z}: parapet";   // the ring, trimmed where a taller wall stands
                if (l.Floors < 1) return $"lot {l.X},{l.Z}: no middle";
                if (l.Top < 12 || l.Top > 36) return $"lot {l.X},{l.Z}: height {l.Top}";
                if (l.NearMound && l.Top > 24) return $"lot {l.X},{l.Z} beside the mound: {l.Top}";
                if (k && l.Top > 20) return $"kerb lot {l.X},{l.Z}: {l.Top}";
                int xc = l.X + l.W / 2;
                if (l.NearMound) continue;   // capped at 24 so the hill reads: the mound is the west's height there
                if (xc < u.Kerb / 3) west.Add(l.Top); else if (xc >= 2 * u.Kerb / 3) kerb.Add(l.Top);
            }
            west.Sort(); kerb.Sort();
            if (west.Count == 0 || kerb.Count == 0) return null;
            int mw = west[west.Count / 2], mk = kerb[kerb.Count / 2];
            return mw >= mk + 8 ? null : $"median roof west {mw}, kerb third {mk}";
        }
        [Test] public void M3_EveryLotHasBaseMiddleTop_AndTheHeightsFallTowardTheAvenue() { foreach (int s in Quick) Assert.IsNull(M3(Pb(s)), $"seed {s}"); }

        // ---- M4: one walled block, its gate and the fused mass
        static string M4(RaidLevel lv)
        {
            var g = lv.Grid; var u = lv.Under; var w = u.Walled;
            int n = 0; foreach (var l in u.Lots) if (l.Kind == UcLotKind.WalledHalf) n++;
            if (w == null || n != 2) return $"walled halves {n}";
            if (w.X + w.W > u.Kerb - 20) return $"block ends at {w.X + w.W}, kerb {u.Kerb}";
            if (w.W < 56 || w.W > 72) return $"block length {w.W}";
            if (w.West.W < 16 || w.East.W < 16 || w.GateW != 20) return $"halves {w.West.W} {w.East.W} gate {w.GateW}";
            if (w.West.VaultFace || w.East.VaultFace) return "on the vault-face lot";
            if (w.Top < 40 || w.Top > 52) return $"block height {w.Top}";
            bool lo = false, hi = false;
            foreach (int s in lv.Streets) { if (s + RaidGen.St == w.Z) lo = true; if (s == w.Z + w.D) hi = true; }
            if (!lo || !hi) return "the gate does not join two streets";
            if (w.MassY0 < 14 || w.MassD < 12 || w.MassD > 16) return $"mass underside {w.MassY0} depth {w.MassD}";
            for (int y = w.MassY0; y < w.MassY1; y++) if (g.Get(w.GateX + w.GateW / 2, 1 + y, w.MassZ + w.MassD / 2) == 0) return $"mass hole at y {y}";
            int spans = 0; foreach (var d in lv.Decks) spans += d.SpanN;
            if (spans != lv.Spans.Count) return $"spans {lv.Spans.Count}, deck spans {spans}";
            return null;
        }
        [Test] public void M4_OneWalledBlock_ItsGateStreet_AndTheMassOverIt() { foreach (int s in Quick) Assert.IsNull(M4(Pb(s)), $"seed {s}"); }

        // The mass is voxels in the halves' chunks: shoot both halves out under it and it creaks (falls as chunks). No Span.
        [Test]
        public void M4_TheGateMassFallsWhenBothEndsLoseSupport()
        {
            using var pb = PassB();
            var d = new District(4, new List<HlEvent>()); var w = d.Level.Under.Walled; var g = d.Grid;
            var mass = d.ChunkAtCell(w.GateX + w.GateW / 2, 1 + w.MassY0 + 1, w.MassZ + w.MassD / 2);
            Assert.IsNotNull(mass); Assert.AreEqual(ChunkKind.Block, mass.Kind);
            var cut = new HashSet<int>();
            foreach (var half in new[] { w.West, w.East })
                for (int z = w.Z; z < w.Z + w.D; z++)
                    for (int x = half.X; x < half.X + half.W; x++)
                        for (int y = 1; y <= 1 + w.MassY0; y++) { var c = d.ChunkAtCell(x, y, z); if (c != null && c.Kind == ChunkKind.Block) cut.Add(c.Id); }
            var list = new List<Chunk>(); foreach (int id in cut) list.Add(d.Chunks[id]);
            d.Collapse(list, -1);   // both halves under the mass go at once (one settle)
            Assert.AreNotEqual(ChunkState.Standing, mass.State, "the mass still stands with both halves gone under it");
        }

        // ---- M5: the terrace mound
        static string M5(RaidLevel lv, bool walk = true)
        {
            var g = lv.Grid; var t = lv.Under.Terrace;
            if (t == null) return "no mound";
            if (t.X != 0 || t.W < 40 || t.W > 48) return $"mound at {t.X} width {t.W}";
            if (t.Steps < 4 || t.Steps > 5 || t.Rise < 4 || t.Rise > 6 || t.TopY < 20 || t.TopY > 24) return $"terraces {t.Steps} x {t.Rise}";
            foreach (var r in t.Ramps) if (r.W != 8 || r.L != 2 * (r.Y1 - r.Y0)) return $"ramp {r.X} w {r.W} l {r.L}";
            int ix = 0, iz = 0; foreach (var m in lv.Marks) if (m.Kind == MarkKind.Insert) { ix = m.X; iz = m.Z; }
            var foot = t.Ramps[0];
            int fz = t.Front > 0 ? t.Z + t.D : t.Z - 1;
            if ((foot.X + 4 - ix) * (foot.X + 4 - ix) + (fz - iz) * (fz - iz) < 16 * 16) return "ramp foot within 16 m of the insertion";
            foreach (var tr in t.Treads)
            {
                for (int z = tr.SZ; z < tr.SZ + tr.SD; z++)
                    for (int x = tr.SX; x < tr.SX + tr.SW; x++)
                    {
                        if (g.Get(x, tr.Y, z) == 0) return $"strip hole x {x} z {z}";
                        if (!Empty(g, x, z, tr.Y, tr.Y + RaidGen.Clear)) return $"strip x {x} z {z} at {tr.Y} not clear";
                    }
                if (tr.SW < 8) return "strip under 8 m";
            }
            if (walk)
            {
                var seen = RaidGen.Walkable(g, lv.Route[0]);
                foreach (var tr in t.Treads)
                    if (!RaidGen.Reaches(g, seen, new[] { tr.SX + tr.SW / 2, tr.Y, tr.SZ + tr.SD / 2 })) return $"tread at {tr.Y} not walkable from the street";
            }
            // the top sees the insertion street: a clear line from the plateau's front edge (eye 4 m up) to the street's middle 40 m out
            int sz = lv.InsertSt + RaidGen.St / 2, ez = t.Front > 0 ? t.Z + t.D - 1 : t.Z;
            if (!Line(g, t.PlateauW / 2f, t.TopY + 4f, ez + 0.5f, t.W + 40f, 3f, sz)) return "the top does not see the insertion street";
            return null;
        }
        static bool Line(VoxelGrid g, float ax, float ay, float az, float bx, float by, float bz)
        {
            float dx = bx - ax, dy = by - ay, dz = bz - az, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            for (float s = 1f; s < l - 0.5f; s += 0.25f)
            {
                float k = s / l; int x = (int)Math.Floor(ax + dx * k), y = (int)Math.Floor(ay + dy * k) + 1, z = (int)Math.Floor(az + dz * k);
                if (g.InBounds(x, y, z) && g.Get(x, y, z) != 0) return false;
            }
            return true;
        }
        [Test] public void M5_TheMound_EveryTreadWalkable_StripsClear_TopSeesTheStreet() { foreach (int s in Quick) Assert.IsNull(M5(Pb(s)), $"seed {s}"); }

        // The nav path from the street at the ramp foot to the top is 90 m or less (walkers keep to the ramps).
        [Test, Ignore("Retired 2026-12-01 before the release: tests the retired pass B Undercity generator, not the hand-made map that ships")]
        public void M5_TheRampPathFromTheStreetToTheTopIs90mOrLess()
        {
            foreach (int s in new[] { 1, 4, 42 })
            {
                var lv = Pb(s); var t = lv.Under.Terrace; var nav = new Nav(lv.Grid);
                int fz = t.Front > 0 ? t.Z + t.D + 3 : t.Z - 4;
                int foot = nav.NodeAt(t.Ramps[0].X + 4, 1, fz);
                var top = t.Treads[t.Treads.Count - 1];
                int goal = nav.NodeAt(top.SX + 4, 1 + top.Y, top.SZ + top.SD / 2);
                Assert.GreaterOrEqual(foot, 0); Assert.GreaterOrEqual(goal, 0);
                Assert.AreEqual(1 + top.Y, nav.NY[goal], $"seed {s}: the top node's floor");
                var f = new Nav.Field(); nav.Flow(f, new List<int> { goal });
                float m = nav.PathMetres(f, foot);
                Assert.LessOrEqual(m, 90f, $"seed {s}: ramp path {m} m");
            }
        }

        // EX-1: a 2-walker pack reaches ram range of a mech standing on the top terrace within 20 s (the lurk skips a walkable height).
        [Test, Ignore("Retired 2026-12-01 before the release: tests the retired pass B Undercity generator, not the hand-made map that ships")]
        public void M5_ATwoWalkerPackReachesAMechOnTheTopWithin20s()
        {
            using var pb = PassB();
            var r = new Raid(4, 1, false, 4, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            r.Dev.God = true; r.WavesOn = false;
            var t = r.Level.Under.Terrace; var top = t.Treads[t.Treads.Count - 1]; var m = r.Mechs[0];
            m.X = top.SX + 4.5f; m.Z = top.SZ + 4.5f; m.Y = 1 + top.Y; m.Vx = m.Vy = m.Vz = 0; m.Grounded = true;
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
            var lane3 = t.Ramps[2];   // two walkers one terrace down, on lane 3's tread
            var tr3 = t.Treads[2];
            var ws = new List<Enemy>();
            foreach (int dz in new[] { 2, 8 })
            {
                var w = r.SpawnAt(EnemyKind.Walker, false, tr3.SX + 4.5f, tr3.SZ + tr3.SD - dz);
                w.Dropping = false; w.Vy = 0; w.Y = 1 + tr3.Y; w.Hp = w.MaxHp = 9999; w.Cd = 99; w.SprintCd = 99; w.StompCd = 99;
                ws.Add(w);
            }
            bool reached = false;
            for (int i = 0; i < (int)(20 * FixedClock.Hz) && !reached; i++)
            {
                m.CampN = 0; m.CampT = 0;
                r.Step(new[] { PilotInput.Make(0, 0, m.X - 40, m.Y + HlTune.EyeHeight, m.Z, 0) });
                r.Events.Clear();
                foreach (var w in ws)
                    if (Math.Abs(w.Y - m.Y) < 2f && (w.X - m.X) * (w.X - m.X) + (w.Z - m.Z) * (w.Z - m.Z) <= HlTune.WalkerEngage * HlTune.WalkerEngage) reached = true;
            }
            Assert.IsTrue(reached, $"no walker reached the mech on the top terrace in 20 s (lane {lane3.X})");
        }

        // ---- M6: wave 1 lands on the street floor under open sky, never on the mound, under the gate mass or within 8 m of the gate
        [Test]
        public void M6_WaveOneLandsOnTheStreetFloorUnderOpenSky()
        {
            foreach (int s in new[] { 1, 4, 42 })
            {
                var r = new Raid(s, 1, false, s, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
                r.Wave = 1; var u = r.Level.Under; var g = r.Level.Grid;
                for (int k = 0; k < 40; k++)
                {
                    int n = r.pickSpawn(1, true);
                    int x = r.Nav.NX[n], y = r.Nav.NY[n], z = r.Nav.NZ[n];
                    Assert.AreEqual(1, y, $"seed {s}: node {x},{z} not on the street floor");
                    for (int k2 = y; k2 < g.H; k2++) Assert.AreEqual(0, g.Get(x, k2, z), $"seed {s}: node {x},{z} under a roof");
                    Assert.IsFalse(u.InMound(x, z), $"seed {s}: on the mound");
                    Assert.IsFalse(u.NearGate(x, z, 8), $"seed {s}: by the gate");
                    Assert.IsTrue(r.InBand(1, n), $"seed {s}: wave 1 out of band 1");
                }
            }
        }

        // InBand is untouched: band 1 is x < AvA at any height (2026-11-23, GDD-D196: x < SlumMid, the slum holds bands 1 and 2, once the map has one).
        [Test]
        public void M6_InBandIsUnchanged()
        {
            var r = new Raid(4, 1, false, 4, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            for (int n = 0; n < r.Nav.Count; n += 37) Assert.AreEqual(r.Nav.NX[n] < (r.Level.SlumMid > 0 ? r.Level.SlumMid : r.Level.AvA), r.InBand(1, n));
        }

        // ---- M7: the insertion: standable, and the insertion street 16 m round it clear to 12 m
        static string M7(RaidLevel lv)
        {
            var g = lv.Grid; int ix = 0, iz = 0; foreach (var m in lv.Marks) if (m.Kind == MarkKind.Insert) { ix = m.X; iz = m.Z; }
            for (int z = iz - 16; z <= iz + 16; z++)
                for (int x = Math.Max(0, ix - 16); x <= ix + 16; x++)
                    if (z >= lv.InsertSt && z < lv.InsertSt + RaidGen.St && !Empty(g, x, z, 0, Clear)) return $"x {x} z {z}";
            return g.Get(ix, 0, iz) != 0 && Empty(g, ix, iz, 0, Clear) ? null : "insertion cell";
        }
        [Test] public void M7_TheInsertionIsClear() { foreach (int s in Quick) Assert.IsNull(M7(Pb(s)), $"seed {s}"); }

        // ---- M10: generation stays fast (the Undercity's part a small share of RaidGen's budget)
        [Test]
        public void M10_GenerationStaysInsideItsBudget()
        {
            Pb(1);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int s = 1; s <= 10; s++) Pb(s);
            double all = sw.Elapsed.TotalMilliseconds / 10;
            var rows = new List<int[]> { new[] { 0, 51 }, new[] { 71, 122 }, new[] { 142, 193 }, new[] { 213, 264 }, new[] { 284, 336 } };
            sw.Restart();
            for (int s = 1; s <= 10; s++) UndercityGen.Build(new VoxelGrid(RaidGen.L, RaidGen.H + 1, RaidGen.D, 1), 1, s, rows, new[] { 51, 122, 193, 264 }, 51, 88, null);
            double uc = sw.Elapsed.TotalMilliseconds / 10;
            Assert.Less(all, 3000, "a raid build");
            Assert.Less(uc, 60, "the Undercity's part (2 x the 30 ms of a whole old Undercity pass)");
            Assert.Pass($"RaidGen {all:0} ms, UndercityGen {uc:0.0} ms (grid allocation included)");
        }

        // ---- M11: the Foundry is untouched (its own pins in FoundryGenTests and the FoundryConvoyPair golden); it has no Undercity layout
        [Test] public void M11_TheFoundryHasNoUndercityLayout() => Assert.IsNull(FoundryGen.Generate(4).Level.Under);

        // ---- M12: an Undercity tunable moves only the Undercity: every cell at x >= AvA and every mark east of it stays byte-equal
        [Test]
        public void M12_AnUndercityTunableLeavesEastOfTheAvenueByteEqual()
        {
            foreach (int s in new[] { 1, 4, 42 })
            {
                var a = Pb(s);
                var b = RaidGen.Generate(s, 1, null, new UndercityGen.Tune { Kit = false, EmptyPct = 0, YardPct = 60, LitPct = 80, HWest = 30 });
                Assert.AreEqual(a.AvA, b.AvA);
                var ga = a.Grid; var gb = b.Grid; int diffUc = 0;
                for (int y = 0; y < ga.H; y++)
                    for (int z = 0; z < ga.D; z++)
                        for (int x = 0; x < ga.W; x++)
                        {
                            if (ga.Get(x, y, z) == gb.Get(x, y, z)) continue;
                            if (x >= a.AvA) Assert.Fail($"seed {s}: cell {x},{y},{z} east of the avenue moved");
                            diffUc++;
                        }
                Assert.Greater(diffUc, 0, $"seed {s}: the tune moved nothing");
                for (int i = 0; i < a.Route.Length; i++) CollectionAssert.AreEqual(a.Route[i], b.Route[i]);
            }
        }

        // ---- every generator rule over seeds 1 to 300 (minutes): run by name
        [Test, Explicit("300 seeds, minutes: run by name"), Timeout(3600000)]
        public void Massing_AllChecks_300Seeds()
        {
            var bad = new List<string>();
            for (int s = 1; s <= 300; s++)
            {
                var lv = Pb(s);
                foreach (var f in new Func<RaidLevel, string>[] { M1, x => M2(x), M3, M4, x => M5(x), M7 })
                {
                    string e = f(lv); if (e != null) bad.Add($"seed {s}: {e}");
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
