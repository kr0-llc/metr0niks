using System;
using System.Collections.Generic;
using System.Text;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Foundry's real trenches and loading docks in the sim (slice F2, design/plans/2026-11-22-foundry-floor-f2.md s6 items 3, 5 and 6):
    // a 2 m wide, 1 m deep cut and a 1 m dock trap nobody. Solo raids, scripted frames, one rule per test. The view's alignment is in
    // HardlightFoundryGroundTests; the voxel placement in FoundryGroundTests.
    public class HardlightFoundryTrenchTests
    {
        const int Seed = 4242;
        static readonly int[] WalkSeeds = { 4242, 1, 2, 3, 5, 8 };
        static readonly HlMoveTune Move = new HlMoveTune();
        const int Hz = FixedClock.Hz;

        static Raid Solo(int seed) { var r = new Raid(RaidSpec.Convoy(), 77, 1, false, seed); r.Step(null); return r; }
        static FoundryLevel F(Raid r) => r.District.Level.Foundry;

        // A run's out direction (away from its hall) and along direction, world x and z.
        static void Dirs(GroundTrenchRun t, out int ox, out int oz, out int ax, out int az)
        {
            ox = t.Face == FoundryGround.East ? 1 : t.Face == FoundryGround.West ? -1 : 0; oz = t.Face == FoundryGround.North ? 1 : t.Face == FoundryGround.South ? -1 : 0;
            ax = t.AlongX ? 1 : 0; az = t.AlongX ? 0 : 1;
        }
        static void Mid(GroundTrenchRun t, int[] o, out float x, out float z)
        {
            float a = (o[0] + o[1]) * 0.5f;
            x = t.AlongX ? a : t.Line; z = t.AlongX ? t.Line : a;
        }

        static void Place(Raid r, Mech m, float x, float z, float fromY)
        {
            m.X = x; m.Z = z; m.Y = r.FloorAt(x, z, Move.MechRadius, fromY); m.Vx = m.Vz = m.Vy = 0; m.Grounded = true;
            for (int k = 0; k < m.HistX.Length; k++) { m.HistX[k] = m.X; m.HistZ[k] = m.Z; }
        }

        // Held input for up to secs: returns the lowest feet seen; stops early when done says so.
        static float Hold(Raid r, Mech m, float dx, float dz, float secs, Func<bool> done = null)
        {
            float low = m.Y;
            for (int t = 0; t < secs * Hz; t++)
            {
                r.Step(new[] { new PilotInput { MoveX = (short)(dx * 256), MoveZ = (short)(dz * 256) } });
                r.Events.Clear();
                low = Math.Min(low, m.Y);
                if (done != null && done()) break;
            }
            return low;
        }

        // ---- 3. nobody gets stuck

        // Every cut cell: FloorAt puts the mech, walker, sniper, Bulwark and boss on the street (y 1), never in the cut, seeds 1 to 60 and 4242.
        [Test, Timeout(3600000)]
        public void EveryBodyButTheTickStandsOnTheStreetOverEveryCut_Seeds1To60()
        {
            var radii = new[] { ("mech", Move.MechRadius), ("walker", HlTune.WalkerRadius), ("sniper", HlRoster.SniperRadius), ("bulwark", HlRoster.BulwarkRadius), ("boss", HlRoster.BossRadius) };
            int cells = 0;
            var seeds = new List<int>(); for (int s = 1; s <= 60; s++) seeds.Add(s); seeds.Add(Seed);
            foreach (int seed in seeds)
            {
                var r = new Raid(RaidSpec.Convoy(), 77, 1, false, seed);
                foreach (var t in F(r).Trenches)
                    foreach (var o in t.Open)
                        for (int a = o[0]; a < o[1]; a++)
                            for (int b = t.Line - 1; b <= t.Line; b++)
                            {
                                float x = (t.AlongX ? a : b) + 0.5f, z = (t.AlongX ? b : a) + 0.5f; cells++;
                                foreach (var (name, rad) in radii)
                                    Assert.GreaterOrEqual(r.FloorAt(x, z, rad, 1f), 1f, $"seed {seed}: the {name} over the cut at {x},{z} drops in");
                                Assert.AreEqual(0f, r.FloorAt(x, z, HlRoster.TickRadius, 1f), $"seed {seed}: a tick fits the cut at {x},{z}");
                            }
            }
            Assert.Greater(cells, 1000, "the sweep met cuts");
        }

        // The mech, put in the middle of every open length, walks out across it and along it (either way: a run may end at a wall) under held
        // input in 2 s, its feet never below 1.
        [Test, Timeout(3600000)]
        public void TheMechInTheMiddleOfEveryOpenLength_WalksOutAcrossAndAlong_FeetNeverBelowTheStreet()
        {
            int n = 0;
            foreach (int seed in WalkSeeds)
            {
                var r = Solo(seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
                foreach (var t in F(r).Trenches)
                    foreach (var o in t.Open)
                    {
                        Dirs(t, out int ox, out int oz, out int ax, out int az); Mid(t, o, out float x, out float z);
                        Place(r, m, x, z, 1f);
                        Assert.AreEqual(1f, m.Y, 1e-4f, $"seed {seed}: on the street over the cut at {x},{z}");
                        float low = Hold(r, m, ox, oz, 2f, () => Math.Abs((m.X - x) * ox + (m.Z - z) * oz) > 4f);
                        Assert.GreaterOrEqual(low, 1f - 1e-4f, $"seed {seed}: the feet in the cut at {x},{z}");
                        Assert.Greater(Math.Abs((m.X - x) * ox + (m.Z - z) * oz), 4f, $"seed {seed}: walked out across the cut at {x},{z} (now {m.X},{m.Z})");
                        Place(r, m, x, z, 1f);
                        low = Hold(r, m, ax, az, 2f, () => Math.Abs((m.X - x) * ax + (m.Z - z) * az) > 4f);
                        if (Math.Abs((m.X - x) * ax + (m.Z - z) * az) <= 4f)   // a run may end at a wall (a smelter yard wall): walk the other way
                        {
                            Assert.GreaterOrEqual(low, 1f - 1e-4f, $"seed {seed}: the feet in the cut walking along at {x},{z}");
                            Place(r, m, x, z, 1f);
                            low = Hold(r, m, -ax, -az, 2f, () => Math.Abs((m.X - x) * ax + (m.Z - z) * az) > 4f);
                        }
                        Assert.GreaterOrEqual(low, 1f - 1e-4f, $"seed {seed}: the feet in the cut walking along at {x},{z}");
                        Assert.Greater(Math.Abs((m.X - x) * ax + (m.Z - z) * az), 4f, $"seed {seed}: walked along the cut at {x},{z}");
                        n++;
                    }
            }
            Assert.Greater(n, 10, "open lengths walked");
        }

        // The mech walks onto every dock from the front and from both sides, and off its front, each in 2 s, never blocked.
        [Test, Timeout(3600000)]
        public void TheMechStepsOntoEveryDockFromTheFrontAndBothSides_AndOffItsFront()
        {
            int n = 0;
            foreach (int seed in WalkSeeds)
            {
                var r = Solo(seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
                foreach (var d in F(r).Docks)
                {
                    int ox = d.Face == FoundryGround.East ? 1 : d.Face == FoundryGround.West ? -1 : 0, oz = d.Face == FoundryGround.North ? 1 : d.Face == FoundryGround.South ? -1 : 0;
                    float cx = (d.Rect.X0 + d.Rect.X1) * 0.5f, cz = (d.Rect.Z0 + d.Rect.Z1) * 0.5f;
                    bool On() => d.Rect.Contains((int)Math.Floor(m.X), (int)Math.Floor(m.Z)) && m.Y >= 2f - 1e-3f;
                    // from the front: 4 m out of the dock's face, walking in
                    float depth = d.Face == FoundryGround.North || d.Face == FoundryGround.South ? d.Rect.D : d.Rect.W;
                    Place(r, m, cx + ox * (depth * 0.5f + 4f), cz + oz * (depth * 0.5f + 4f), 1f);
                    Hold(r, m, -ox, -oz, 2f, On);
                    Assert.IsTrue(On(), $"seed {seed}: onto dock {d.Rect} from the front (at {m.X},{m.Y},{m.Z})");
                    Hold(r, m, ox, oz, 2f, () => m.Y < 1.5f && !d.Rect.Contains((int)Math.Floor(m.X), (int)Math.Floor(m.Z)));
                    Assert.AreEqual(1f, m.Y, 1e-3f, $"seed {seed}: off dock {d.Rect} by the front");
                    // from both sides: 6 m past each end along the face, walking along it
                    int ax = ox == 0 ? 1 : 0, az = ox == 0 ? 0 : 1;
                    float half = d.Face == FoundryGround.North || d.Face == FoundryGround.South ? d.Rect.W * 0.5f : d.Rect.D * 0.5f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        Place(r, m, cx + ax * s * (half + 6f), cz + az * s * (half + 6f), 1f);
                        Hold(r, m, 0, 0, 0.5f); Place(r, m, cx + ax * s * (half + 6f), cz + az * s * (half + 6f), 1f);   // settle what the last walk left, then start still
                        Hold(r, m, -ax * s, -az * s, 2f, On);
                        Assert.IsTrue(On(), $"seed {seed}: onto dock {d.Rect} from side {s} (at {m.X},{m.Y},{m.Z})");
                    }
                    n++;
                }
            }
            Assert.Greater(n, 10, "docks walked");
        }

        // A tick dropped into an open length climbs out (y 1) within 1 s of landing in it.
        [Test, Timeout(1800000)]
        public void ATickInAnOpenLength_IsOutWithinASecond()
        {
            var r = Solo(Seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f; r.Dev.God = true;
            int n = 0;
            foreach (var t in F(r).Trenches)
                foreach (var o in t.Open)
                {
                    Dirs(t, out int ox, out int oz, out _, out _); Mid(t, o, out float x, out float z);
                    r.ClearEnemies();
                    Place(r, m, x + ox * 9f, z + oz * 9f, 1f);
                    var e = r.SpawnAt(EnemyKind.Tick, false, x, z);
                    Assert.AreEqual(0f, r.FloorAt(x, z, HlRoster.TickRadius, 2f), "the tick's floor is the cut's bottom");
                    int landed = -1, out1 = -1;
                    for (int k = 0; k < 6 * Hz; k++)
                    {
                        r.Step(new[] { new PilotInput() }); r.Events.Clear();
                        if (!e.Alive) break;
                        if (landed < 0 && !e.Dropping && e.Y < 0.5f) landed = k;
                        if (landed >= 0 && e.Y >= 1f - 1e-3f) { out1 = k; break; }
                    }
                    if (landed < 0) continue;   // it landed on a rim (the drop scatters) or died: nothing to climb out of
                    Assert.GreaterOrEqual(e.Y, 1f - 1e-3f, $"the tick climbed out of the cut at {x},{z}");
                    Assert.LessOrEqual(out1 - landed, Hz, $"the tick at {x},{z} climbed out {out1 - landed} ticks after landing (the plan's 1 s is {Hz})");
                    n++;
                }
            Assert.Greater(n, 0, "a tick landed in a cut");
        }

        // Scrap dropped over an open length settles in the cut and a mech on the rim picks it up.
        [Test]
        public void ScrapInAnOpenLength_IsPickedUpFromTheRim()
        {
            var r = Solo(Seed); var m = r.Mechs[0]; m.Armor = m.MaxArmor = 1e6f;
            var t = F(r).Trenches.Find(q => q.Open.Count > 0); var o = t.Open[0];
            Dirs(t, out int ox, out int oz, out _, out _); Mid(t, o, out float x, out float z);
            Place(r, m, x + ox * 3f, z + oz * 3f, 1f);
            int before = m.Scrap;
            r.Scraps.Add(new ScrapCube { X = x, Y = 3f, Z = z, Worth = 1, Source = RaidStats.SrcKill });
            for (int k = 0; k < 4 * Hz && m.Scrap == before; k++) { r.Step(new[] { new PilotInput() }); r.Events.Clear(); }
            Assert.AreEqual(before + 1, m.Scrap, "picked up from the rim");
        }

        // ---- EX-1: a dock is part of its hall's wall chunk, never a breakable chunk of its own

        [Test]
        public void TheDockBlockIsTheStreetChunk()
        {
            Assert.AreEqual(HlTune.StreetChunk, DistrictProfile.Foundry.DockBlock);
        }

        // Every dock cell is carved into the same District chunk as the wall cell behind it (seeds 1 to 60 and 4242).
        [Test, Timeout(3600000)]
        public void EveryDockCellIsInItsWallsChunk_Seeds1To60()
        {
            int n = 0;
            var seeds = new List<int>(); for (int s = 1; s <= 60; s++) seeds.Add(s); seeds.Add(Seed);
            foreach (int seed in seeds)
            {
                var d = new District(seed, new List<HlEvent>(), ProfileId.FoundryBelt); var g = d.Grid;
                foreach (var k in d.Level.Foundry.Docks)
                {
                    int ox = FoundryGround.OutX[k.Face], oz = FoundryGround.OutZ[k.Face];
                    for (int z = k.Rect.Z0; z < k.Rect.Z1; z++)
                        for (int x = k.Rect.X0; x < k.Rect.X1; x++)
                        {
                            int wx = ox > 0 ? k.Rect.X0 - 1 : ox < 0 ? k.Rect.X1 : x, wz = oz > 0 ? k.Rect.Z0 - 1 : oz < 0 ? k.Rect.Z1 : z;
                            int dock = d.ChunkOf[g.Index(x, 1, z)], wall = d.ChunkOf[g.Index(wx, 1, wz)];
                            Assert.AreNotEqual(0, dock, $"seed {seed}: dock cell {x},{z} in a chunk");
                            Assert.AreEqual(wall, dock, $"seed {seed}: dock {k.Rect} cell {x},{z} in chunk {dock}, its wall {wx},{wz} in {wall}");
                        }
                    n++;
                }
            }
            Assert.Greater(n, 60, "docks checked");
        }

        // A dock stands while its voxels do; breaking its (the wall's) chunk takes it, and the view's DockStands says so (no floating edge).
        [Test]
        public void BreakingADocksChunk_TakesTheDock_AndItsPieceNoLongerStands()
        {
            var d = new District(Seed, new List<HlEvent>(), ProfileId.FoundryBelt); var f = d.Level.Foundry;
            var g = GroundPlan.Build(f, Seed, KitPlan.Build(f, Seed));
            var pc = g.Pieces.Find(q => q.Kind == GroundPieceKind.Dock);
            Assert.AreEqual(GroundPieceKind.Dock, pc.Kind);
            Assert.IsTrue(Hardlight.Runtime.DistrictView.DockStands(d, pc), "the dock stands at the start");
            GroundPlan.Footprint(pc, out float x0, out float z0, out _, out _);
            int x = (int)Math.Round(x0), z = (int)Math.Round(z0);
            var c = d.Chunks[d.ChunkOf[d.Grid.Index(x, 1, z)]];
            d.Break(c);
            Assert.AreEqual(0, d.Grid.Get(x, 1, z), "the dock's cell went with its chunk");
            Assert.IsFalse(Hardlight.Runtime.DistrictView.DockStands(d, pc), "a broken dock does not stand: its plate and hazard edge go");
        }

        // How many docks land in a 64 m kit chunk with no set F (their plate and hazard edge cannot draw there: the review's item 5), seeds
        // 1 to 60 and 4242. A measure for the verifier: capture one if any.
        [Test, Timeout(3600000)]
        public void DocksWithNoSetFChunk_Measure()
        {
            int docks = 0, bare = 0; var where = new List<string>();
            var seeds = new List<int>(); for (int s = 1; s <= 60; s++) seeds.Add(s); seeds.Add(Seed);
            foreach (int seed in seeds)
            {
                var f = FoundryGen.Generate(seed); var kit = KitPlan.Build(f, seed); var g = GroundPlan.Build(f, seed, kit);
                var hasF = new HashSet<int>();
                foreach (var it in kit.Instances) if (it.Set != KitSet.H) hasF.Add(KitPlan.ChunkKey(it));
                foreach (var pc in g.Pieces)
                {
                    if (pc.Kind != GroundPieceKind.Dock) continue;
                    docks++;
                    if (!hasF.Contains(KitPlan.ChunkKey((int)pc.X, (int)pc.Z))) { bare++; where.Add($"{seed}@{pc.X},{pc.Z}"); }
                }
            }
            Assert.Greater(docks, 0);
            Assert.Pass($"docks {docks}, in a kit chunk with no set F {bare}" + (where.Count > 0 ? ": " + string.Join(" ", where) : ""));
        }

        // A dock door's bay number reads from the dock's main approach (GroundPlan.ReadFrom: the nearest street's side), else its front.
        [Test]
        public void ADockDoorsNumberReadsFromItsMainApproach()
        {
            int docks = 0, along = 0;
            foreach (int seed in ViewSeeds)
            {
                var f = FoundryGen.Generate(seed); var kit = KitPlan.Build(f, seed); var g = GroundPlan.Build(f, seed, kit);
                foreach (var d in GroundPlan.DoorsOf(kit))
                {
                    if (GroundPlan.DockOf(f, d) < 0) continue;
                    GroundPlan.ReadFrom(f, d, out int rx, out int rz);
                    Assert.IsFalse(rx == -d.Ox && rz == -d.Oz, "never from behind the wall");
                    foreach (var n in g.Numerals)
                    {
                        bool before = d.Ox != 0 ? Math.Abs(n.Cz - d.Cz) < 0.01f : Math.Abs(n.Cx - d.Cx) < 0.01f;
                        float off = d.Ox != 0 ? (n.Cx - d.Cx) * d.Ox : (n.Cz - d.Cz) * d.Oz;
                        if (!before || off < 0f || off > 16f) continue;
                        docks++;
                        int want = GroundPlan.RotFacing(rx > 0 ? GroundPlan.East : rx < 0 ? GroundPlan.West : rz > 0 ? GroundPlan.North : GroundPlan.South);
                        int front = GroundPlan.RotFacing(d.Ox > 0 ? GroundPlan.East : d.Ox < 0 ? GroundPlan.West : d.Oz > 0 ? GroundPlan.North : GroundPlan.South);
                        Assert.IsTrue(n.Rot == want || n.Rot == front, $"seed {seed}: bay {n.Num} reads from {n.Rot}, the approach is {want}");
                        if (n.Rot == want && want != front) along++;
                    }
                }
            }
            Assert.Greater(docks, 0, "dock numbers");
            Assert.Pass($"dock numbers {docks}, read from along the wall {along}");
        }

        // ---- the walker's nav over a cut (Sim/Nav.cs's ground-cut rule)

        // Every nav column whose sample cell sits on a cut keeps the street node it had without the ground pass, linked to its neighbours
        // across the trench, and a flow field from beyond a trench reaches the hall-face side no later than without it.
        [Test, Timeout(1800000)]
        public void NavStandsOverEveryCut_AndTheFlowCrossesTheTrench_AsWithoutTheGround()
        {
            var on = FoundryGen.Generate(Seed); var offP = DistrictProfile.Foundry; offP.Ground = false; var off = FoundryGen.Generate(Seed, 1, offP);
            var nOn = new Nav(on.Level.Grid); var nOff = new Nav(off.Level.Grid);
            int S = Nav.S, over = 0, crossed = 0;
            int Node(Nav nav, int x, int z) { var col = nav.Cols[(z / S) * nav.NW + x / S]; foreach (int id in col) if (nav.NY[id] == 1) return id; return -1; }
            foreach (var t in on.Trenches)
                foreach (var o in t.Open)
                    for (int a = o[0]; a < o[1]; a++)
                        for (int b = t.Line - 1; b <= t.Line; b++)
                        {
                            int x = t.AlongX ? a : b, z = t.AlongX ? b : a;
                            if (x % S != 1 || z % S != 1) continue;   // a column's sample cell
                            over++;
                            if (Node(nOff, x, z) >= 0) Assert.GreaterOrEqual(Node(nOn, x, z), 0, $"the nav node over the cut at {x},{z}");
                        }
            Assert.Greater(over, 0, "sample cells over cuts");
            var fOn = new Nav.Field(); var fOff = new Nav.Field();
            foreach (var t in on.Trenches)
            {
                if (t.Open.Count == 0) continue;
                Dirs(t, out int ox, out int oz, out _, out _);
                var o = t.Open[0]; int a = ((o[0] + o[1]) / 2 / S) * S + 1;
                int far = t.Line + 8 * (ox + oz), near = t.Line - 3 * (ox + oz);   // beyond the trench; the hall-face side
                int gx = t.AlongX ? a : far, gz = t.AlongX ? far : a, sx = t.AlongX ? a : near, sz = t.AlongX ? near : a;
                int gOn = nOn.NodeAt(gx, 1, gz), gOff = nOff.NodeAt(gx, 1, gz), sOn = nOn.NodeAt(sx, 1, sz), sOff = nOff.NodeAt(sx, 1, sz);
                if (gOn < 0 || gOff < 0 || sOn < 0 || sOff < 0) continue;
                nOn.Flow(fOn, new[] { gOn }); nOff.Flow(fOff, new[] { gOff });
                if (fOff.Dist[sOff] == int.MaxValue) continue;
                Assert.LessOrEqual(fOn.Dist[sOn], fOff.Dist[sOff], $"the flow from {gx},{gz} reaches {sx},{sz} over the trench at {t.Line}");
                crossed++;
            }
            Assert.Greater(crossed, 0, "flows measured across trenches");
        }

        // The Undercity's nav bakes exactly as before: no floor voxel is missing there, so the ground-cut rule never stands a node.
        [Test]
        public void TheUndercityNavHasNoNodeOverACut()
        {
            var g = RaidGen.Generate(4).Grid; var nav = new Nav(g);
            for (int i = 0; i < nav.Count; i++) if (nav.Alive[i]) Assert.AreNotEqual(0, g.Get(nav.NX[i], nav.NY[i] - 1, nav.NZ[i]), $"node {i} over a hole");
        }

        // ---- 5. sight lines: a measure for the exploit-hunter

        // From a mech's eye on the street, the distance from the near rim beyond which a tick's centre in an open length (1 m in) is hidden
        // behind the rim; its top (TickHeight over the cut's bottom) stands over the rim at any range.
        [Test]
        public void TickInACut_HideDistance_Measure()
        {
            float eye = 1f + Move.EyeHeight, c = HlRoster.TickHeight * 0.5f, w = 1f;
            float d = w * ((eye - c) / (1f - c) - 1f);
            Assert.Greater(d, 0f);
            Assert.Pass($"a tick's centre {w} m into a cut hides behind the near rim from a mech's eye ({eye:0.00} m) past {d:0.0} m; its top ({HlRoster.TickHeight:0.0} m over the bottom, {HlRoster.TickHeight - 1f:0.0} m over the rim) never hides");
        }
        // ---- 8. the view draws over voxel truth (GroundPlan reads Gen's lists; KitPlan's door hook)

        static readonly int[] ViewSeeds = { 4242, 1, 2, 3 };

        [Test]
        public void GroundPlanTrenchesAreGensRuns_TheStripRunsOverTheOpenLengths_AndEveryOpenCellIsUnderATrenchOpenPiece()
        {
            foreach (int seed in ViewSeeds)
            {
                var f = FoundryGen.Generate(seed); var g = GroundPlan.Build(f, seed, KitPlan.Build(f, seed));
                Assert.AreEqual(f.Trenches.Count, g.Trenches.Count, $"seed {seed}");
                for (int i = 0; i < f.Trenches.Count; i++)
                    Assert.AreEqual((f.Trenches[i].AlongX, (float)f.Trenches[i].Line, (float)f.Trenches[i].A0, (float)f.Trenches[i].A1), (g.Trenches[i].AlongX, g.Trenches[i].Line, g.Trenches[i].A0, g.Trenches[i].A1), $"seed {seed}: run {i}");
                var under = new HashSet<long>();
                foreach (var pc in g.Pieces)
                {
                    if (pc.Kind != GroundPieceKind.TrenchOpen) continue;
                    GroundPlan.Footprint(pc, out float x0, out float z0, out float x1, out float z1);
                    for (int z = (int)Math.Round(z0); z < (int)Math.Round(z1); z++) for (int x = (int)Math.Round(x0); x < (int)Math.Round(x1); x++) under.Add((long)z * 10000 + x);
                }
                int cut = 0;
                foreach (var t in f.Trenches)
                    foreach (var o in t.Open)
                        for (int a = o[0]; a < o[1]; a++)
                        {
                            for (int b = t.Line - 1; b <= t.Line; b++) { int x = t.AlongX ? a : b, z = t.AlongX ? b : a; cut++; Assert.IsTrue(under.Contains((long)z * 10000 + x), $"seed {seed}: open cell {x},{z} under a trench-open piece"); }
                            int cx = (t.AlongX ? a : t.Line) / GroundPlan.Cell, cz = (t.AlongX ? t.Line : a) / GroundPlan.Cell;
                            var c = g.At(cx, cz);
                            bool lip = false;   // F1b's strip runs on over the cut: its lip and edge ink land on the floor either side (the pit is the cut)
                            foreach (var st in new[] { c.S0, c.S1 })
                                if (st.Trench && st.Line == t.Line && (st.Kind == GroundStripKind.AlongX) == t.AlongX && a + 0.5f >= st.Lo && a + 0.5f < st.Hi) lip = true;
                            Assert.IsTrue(lip, $"seed {seed}: the trench strip runs over the open metre {a} of the run at {t.Line}");
                            for (int b = t.Line - 1; b <= t.Line; b++) Assert.AreEqual(0, f.Level.Grid.Get(t.AlongX ? a : b, 0, t.AlongX ? b : a), $"seed {seed}: the strip's pit there is the real cut");
                        }
                Assert.AreEqual(cut, under.Count, $"seed {seed}: trench-open pieces only over cuts");
            }
        }

        [Test]
        public void EveryDockHasItsPieceInItsBox_AndARollerDoorOnItsBays()
        {
            int n = 0;
            foreach (int seed in ViewSeeds)
            {
                var f = FoundryGen.Generate(seed); var kit = KitPlan.Build(f, seed); var g = GroundPlan.Build(f, seed, kit);
                foreach (var d in f.Docks)
                {
                    n++;
                    var pc = g.Pieces.Find(q => { if (q.Kind != GroundPieceKind.Dock) return false; GroundPlan.Footprint(q, out float a0, out float b0, out _, out _); return Math.Abs(a0 - d.Rect.X0) < 0.01f && Math.Abs(b0 - d.Rect.Z0) < 0.01f; });
                    Assert.AreEqual(GroundPieceKind.Dock, pc.Kind, $"seed {seed}: dock {d.Rect} has a piece");
                    GroundPlan.Footprint(pc, out float x0, out float z0, out float x1, out float z1);
                    Assert.AreEqual((d.Rect.X0, d.Rect.Z0, d.Rect.X1, d.Rect.Z1), ((int)Math.Round(x0), (int)Math.Round(z0), (int)Math.Round(x1), (int)Math.Round(z1)), $"seed {seed}: the dock's skin fills its voxel box");
                    KitPlan.FaceOrigin(f.Halls[d.Hall], d.Face, out _, out _, out int len); KitPlan.Face(len, out int c0, out _, out _);
                    bool door = kit.Instances.Exists(i => i.Piece == KitCatalog.BayLoadingDoor && i.Kind == KitBuilding.Hall && i.Building == d.Hall && i.Face == d.Face && i.U == c0 + d.Bay * KitCatalog.Bay && i.W == 2 * KitCatalog.Bay && i.Y == 0);
                    Assert.IsTrue(door, $"seed {seed}: hall {d.Hall} face {d.Face} bay {d.Bay}: a roller door on the dock");
                }
            }
            Assert.Greater(n, 0);
        }

        // ---- the view over voxel truth (finishing pass): cut bottoms in every chunk, dock edges, dock bay numbers

        // Every cut cell gets a bottom in its column chunk (street ink, so the street submesh draws it: no void under a cut, kit chunk or not),
        // and no other cell does; the Undercity, whose floor layer is whole, gets none.
        [Test]
        public void EveryCutCellGetsABottomInItsColumn_AndNoOtherCell()
        {
            foreach (int seed in ViewSeeds)
            {
                var f = FoundryGen.Generate(seed); var g = f.Level.Grid; var o = new MeshBuffers();
                int cut = 0, quads = 0;
                foreach (var t in f.Trenches) foreach (var sp in t.Open) cut += 2 * (sp[1] - sp[0]);
                for (int cz = 0; cz < g.ChunksZ; cz++)
                    for (int cx = 0; cx < g.ChunksX; cx++)
                    {
                        o.Clear(); int n = Hardlight.Runtime.DistrictView.AppendCutFloors(g, cx, cz, o); quads += n;
                        Assert.AreEqual(n, o.Quads);
                        for (int i = 0; i < o.Vertices; i++)
                        {
                            Assert.AreEqual(0f, o.Pos[i * 3 + 1], "the bottom lies at y 0"); Assert.AreEqual(1f, o.Nrm[i * 3 + 1], "facing up");
                            Assert.AreEqual((Hardlight.Gen.Ink.Rgb[Hardlight.Gen.Ink.Street] << 8) | 0xffu, o.Col[i], "street ink: the street submesh draws it");
                        }
                    }
                Assert.AreEqual(cut, quads, $"seed {seed}: one bottom a cut cell");
            }
            var u = RaidGen.Generate(4).Grid; var ub = new MeshBuffers(); int un = 0;
            for (int cz = 0; cz < u.ChunksZ; cz++) for (int cx = 0; cx < u.ChunksX; cx++) un += Hardlight.Runtime.DistrictView.AppendCutFloors(u, cx, cz, ub);
            Assert.AreEqual(0, un, "the Undercity has no cut");
        }

        // A dock's hazard edge: bands on its front and both open sides and a nosing plate along the front of its top, all on its box's faces
        // (a hair off them), never on the hall side.
        [Test]
        public void EveryDockGetsAHazardEdge_OnItsFrontSidesAndNosing_InsideItsBox()
        {
            int docks = 0;
            foreach (int seed in ViewSeeds)
            {
                var f = FoundryGen.Generate(seed); var g = GroundPlan.Build(f, seed, KitPlan.Build(f, seed));
                foreach (var pc in g.Pieces)
                {
                    if (pc.Kind != GroundPieceKind.Dock) continue;
                    docks++;
                    var buf = new KitBuffer();
                    int q = Hardlight.Runtime.DistrictView.AppendDockEdge(buf, pc, new UnityEngine.Color32(214, 167, 92, 255), new UnityEngine.Color32(20, 20, 37, 255));
                    int s = (int)Math.Round(1f / Hardlight.Runtime.DistrictView.DockStripe);
                    Assert.AreEqual(8 * s + 2 * 4 * s + 8 * s, q, $"seed {seed}: front, two sides and the nosing in {Hardlight.Runtime.DistrictView.DockStripe} m bands");
                    Assert.AreEqual(q * 6, buf.Sub[KitBuffer.SetF].Count, "all on set F");
                    GroundPlan.Footprint(pc, out float x0, out float z0, out float x1, out float z1);
                    float e = Hardlight.Runtime.DistrictView.DockSkinOff + 1e-4f;
                    int fo = pc.Quarter, ox = KitPlan.OutX[fo], oz = KitPlan.OutZ[fo];
                    foreach (var v in buf.V)
                    {
                        Assert.IsTrue(v.x >= x0 - e && v.x <= x1 + e && v.z >= z0 - e && v.z <= z1 + e && v.y >= 1f - e && v.y <= 2f + e, $"seed {seed}: {v} on the dock {x0},{z0}-{x1},{z1}");
                        float back = ox > 0 ? x0 - v.x : ox < 0 ? v.x - x1 : oz > 0 ? z0 - v.z : v.z - z1;   // beyond the hall-side face
                        Assert.Less(back, 1e-4f, "nothing on the hall side");
                    }
                }
            }
            Assert.Greater(docks, 0);
        }

        // A dock's top behind the nosing is a chequer plate: 1 m squares in two steel tones covering the rest of the top (not a bare slab).
        [Test]
        public void EveryDocksTopIsAChequerPlateBehindTheNosing()
        {
            var f = FoundryGen.Generate(Seed); var g = GroundPlan.Build(f, Seed, KitPlan.Build(f, Seed)); int docks = 0;
            var plate = new UnityEngine.Color32(150, 156, 164, 255); var hazard = new UnityEngine.Color32(214, 167, 92, 255); var ink = new UnityEngine.Color32(20, 20, 37, 255);
            foreach (var pc in g.Pieces)
            {
                if (pc.Kind != GroundPieceKind.Dock) continue;
                docks++;
                var a = new KitBuffer(); var b = new KitBuffer();
                int qa = Hardlight.Runtime.DistrictView.AppendDockEdge(a, pc, hazard, ink), qb = Hardlight.Runtime.DistrictView.AppendDockEdge(b, pc, hazard, ink, plate);
                GroundPlan.Footprint(pc, out float x0, out float z0, out float x1, out float z1);
                float area = 0f; var tones = new HashSet<int>();
                for (int v = a.V.Count; v < b.V.Count; v += 4)
                {
                    var p0 = b.V[v]; var p2 = b.V[v + 2];
                    Assert.AreEqual(2f + Hardlight.Runtime.DistrictView.DockSkinOff, p0.y, 1e-4f, "on the top");
                    Assert.IsTrue(Math.Min(p0.x, p2.x) >= x0 - 1e-4f && Math.Max(p0.x, p2.x) <= x1 + 1e-4f && Math.Min(p0.z, p2.z) >= z0 - 1e-4f && Math.Max(p0.z, p2.z) <= z1 + 1e-4f, "inside the box");
                    area += Math.Abs(p2.x - p0.x) * Math.Abs(p2.z - p0.z); tones.Add(b.C[v].r);
                }
                Assert.AreEqual((x1 - x0) * (z1 - z0) - 8f * Hardlight.Runtime.DistrictView.DockNosing, area, 1e-3f, "the plate covers the top but the nosing");
                Assert.AreEqual(2, tones.Count, "two steel tones: a chequer");
                Assert.Greater(qb, qa);
            }
            Assert.Greater(docks, 0);
        }

        // A dock door's bay number stands on the dock's apron (the dock is a 1 m step, so the panel cannot lie at the door), and some do.
        [Test]
        public void ADockDoorsBayNumberStandsOnTheDocksApron()
        {
            int onDock = 0;
            foreach (int seed in ViewSeeds)
            {
                var f = FoundryGen.Generate(seed); var kit = KitPlan.Build(f, seed); var g = GroundPlan.Build(f, seed, kit);
                foreach (var d in GroundPlan.DoorsOf(kit))
                {
                    int k = GroundPlan.DockOf(f, d); if (k < 0) continue;
                    Assert.AreEqual(new[] { GroundPlan.NumeralDock }, GroundPlan.NumeralInsets(f, d));
                    foreach (var n in g.Numerals)
                    {
                        float near = d.Ox > 0 ? n.X0 - d.Cx : d.Ox < 0 ? d.Cx - n.X1 : d.Oz > 0 ? n.Z0 - d.Cz : d.Cz - n.Z1;
                        bool before = d.Ox != 0 ? Math.Abs((n.Z0 + n.Z1) * 0.5f - d.Cz) < 0.01f : Math.Abs((n.X0 + n.X1) * 0.5f - d.Cx) < 0.01f;
                        if (!before || near < 0f || near > 12f) continue;
                        Assert.AreEqual(GroundPlan.NumeralDock, near, 0.01f, $"seed {seed}: dock {f.Docks[k].Rect}'s number");
                        Assert.IsFalse(f.Docks[k].Rect.Overlaps(new Rect2((int)Math.Floor(n.X0), (int)Math.Floor(n.Z0), (int)Math.Ceiling(n.X1), (int)Math.Ceiling(n.Z1))), "never on the step");
                        onDock++;
                    }
                }
            }
            Assert.Greater(onDock, 0, "dock doors get numbers");
        }

        // Gen's face lattice is the kit's (FoundryGround.Face and the profile's GroundBay and GroundCorner against KitPlan.Face and KitCatalog).
        [Test]
        public void GensFaceLatticeIsTheKits()
        {
            var p = DistrictProfile.Foundry;
            Assert.AreEqual((KitCatalog.Bay, KitCatalog.CornerMin), (p.GroundBay, p.GroundCorner));
            for (int len = 0; len < 80; len++)
            {
                KitPlan.Face(len, out int c0, out int bays, out _); FoundryGround.Face(p, len, out int g0, out int gb);
                Assert.AreEqual((c0, bays), (g0, gb), $"len {len}");
            }
        }
    }
}
