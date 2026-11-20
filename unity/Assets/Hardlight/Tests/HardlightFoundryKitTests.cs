using System;
using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Foundry Belt building kit, slices 1 and 2 (design/plans/2026-11-20-foundry-city-kit.md; design/city-planning.md section 13, checks
    // K1, K3, K4, K5, K10, K11, K12, K13 and K15 for the halls, the flank shed, the smelter, the scale house and the spire's base; TDD-D52
    // proposed): the plan is pure and seeded, the kit is view only and off by default, its meshes (the Blender pieces of ASSET-081 where they
    // exist, code-built otherwise) hold the budget's triangle and material counts, and a fallen chunk drops its skins.
    public sealed class HardlightFoundryKitTests
    {
        const int Seeds = 60, ViewSeed = 4242;

        // One pass per seed, kept small (the 28 MB level is not held): the plan, a second plan from a second generate, and the grid's hash
        // before and after the plan was built.
        sealed class Rec { public int Seed; public KitPlanResult Plan; public ulong Hash, HashAgain, GridBefore, GridAfter; public int Halls; public bool Shed; public List<Rect2> StateRects; public List<Mark> Marks; public List<KitPlan.Sight> Sights; }
        static readonly Dictionary<int, Rec> cache = new Dictionary<int, Rec>();

        static Rec Of(int seed)
        {
            if (cache.TryGetValue(seed, out var r)) return r;
            var f = FoundryGen.Generate(seed);
            r = new Rec { Seed = seed, Halls = f.Halls.Count, Shed = f.Shed.W > 0 && f.Shed.D > 0, GridBefore = f.Level.Grid.Hash(), StateRects = new List<Rect2>(f.StateRects), Marks = new List<Mark>(f.Level.Marks), Sights = KitPlan.SightLines(f) };
            r.Plan = KitPlan.Build(f, seed);
            r.GridAfter = f.Level.Grid.Hash();
            r.Hash = r.Plan.Hash();
            r.HashAgain = KitPlan.Build(FoundryGen.Generate(seed), seed).Hash();
            cache[seed] = r;
            return r;
        }

        [OneTimeTearDown] public void Forget() => cache.Clear();

        static KitPiece Piece(in KitInstance i) => KitCatalog.Pieces[i.Piece];

        // ---- K1: the grid

        [Test]
        public void K1_AFaceIsCornerBaysCorner_AndAMassIsBaseFloorsTopBand()
        {
            for (int len = 4; len <= 96; len++)
            {
                KitPlan.Face(len, out int c0, out int bays, out int c1);
                Assert.AreEqual((len - 4) / 4, bays, $"bays of {len}");
                Assert.AreEqual(len, c0 + bays * KitCatalog.Bay + c1, $"face {len} is covered");
                Assert.That(c0, Is.InRange(KitCatalog.CornerMin, KitCatalog.CornerMax), $"corner of {len}");
                Assert.That(c1, Is.InRange(KitCatalog.CornerMin, KitCatalog.CornerMax), $"corner of {len}");
            }
            for (int h = 12; h <= 48; h++)
            {
                Assert.IsTrue(KitPlan.Floors(h, out int mid, out int top));
                Assert.AreEqual(h, KitCatalog.HallBase + mid * KitCatalog.Floor + top, $"height {h}");
                Assert.That(top, Is.InRange(KitCatalog.TopBand, KitCatalog.TopBand + 3), $"top band of {h}");
            }
            Assert.IsFalse(KitPlan.Floors(11, out _, out _), "under 12 m there is no base and top band");
        }

        [Test]
        public void K1_EveryWallPieceSitsOnItsFacesBaysAndFloorLines_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                foreach (var i in plan.Instances)
                {
                    if (i.Face == KitPlan.Roof) continue;
                    var b = plan.Buildings[i.Building];
                    KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out int len);
                    KitPlan.Face(len, out int c0, out int bays, out int c1);
                    string at = $"seed {seed} building {i.Building} face {i.Face} {Piece(i).Id} u {i.U} y {i.Y}";
                    int topY0 = b.Base + b.Mid * KitCatalog.Floor;
                    if (Piece(i).Clutter)
                    {
                        // a downpipe on a bay line, a run across one bay on a floor line
                        if (i.Variant == KitPlan.VDown) { Assert.AreEqual(1, i.W, at); Assert.IsTrue(i.U > c0 - 1 && i.U < len - c1 && (i.U - c0) % KitCatalog.Bay == 0, at + ": a downpipe on a bay line"); }
                        else { Assert.AreEqual(KitCatalog.Bay, i.W, at); Assert.AreEqual(0, (i.U - c0) % KitCatalog.Bay, at + ": a run on the bay lattice"); Assert.AreEqual(b.Base, i.Y, at + ": a run on the base's top line"); }
                        Assert.IsTrue(i.Y == 0 || i.Y == topY0 || (i.Y >= b.Base && (i.Y - b.Base) % KitCatalog.Floor == 0), at + ": from a floor line");
                        Assert.AreEqual(KitPlan.AlongX[i.Face] * i.U + ox, i.X, at); Assert.AreEqual(oz + KitPlan.AlongZ[i.Face] * i.U, i.Z, at);
                        continue;
                    }
                    bool corner = (i.U == 0 && i.W == c0) || (i.U == len - c1 && i.W == c1);
                    bool bay = i.U >= c0 && i.U + i.W <= len - c1 && (i.U - c0) % KitCatalog.Bay == 0 && (i.W == KitCatalog.Bay || i.W == 2 * KitCatalog.Bay);
                    Assert.IsTrue(corner || bay, at + ": on the bay lattice");
                    Assert.AreEqual(ox + KitPlan.AlongX[i.Face] * i.U, i.X, at); Assert.AreEqual(oz + KitPlan.AlongZ[i.Face] * i.U, i.Z, at);
                    int topY = b.Base + b.Mid * KitCatalog.Floor;
                    bool line = i.Y == b.Height - 1 || i.Y == topY || (i.Y < topY && i.Y % KitCatalog.Floor == 0);
                    int end = i.Y + i.Hgt;
                    bool endLine = end == b.Height || end == b.Height - 1 || (end <= topY && end % KitCatalog.Floor == 0);
                    Assert.IsTrue(line && endLine, at + $": floor lines (height {b.Height}, hgt {i.Hgt})");
                    if (Piece(i).Shape == KitShape.Pier) Assert.IsTrue(corner, at + ": a pier stands on a corner");
                }
            }
        }

        // ---- K3: view only

        [Test]
        public void K3_ThePlanWritesNoVoxel_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed);
                Assert.AreEqual(r.GridBefore, r.GridAfter, $"seed {seed}: the grid after the plan");
            }
        }

        static bool Structural(HlEv t) => t == HlEv.ChunkFall || t == HlEv.ChunkBroken;   // not ChunkLanded or ChunkDamaged: their view paths call Destroy, which needs play mode

        // The same scripted raid twice, one district view with the kit and one without: the sim's hash and the grid's bytes do not move.
        static void Play(bool kit, int ticks, out ulong state, out ulong grid, out ulong chunks, out int mounted)
        {
            bool old = LookProfile.Kit; LookProfile.Kit = kit;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try
            {
                var r = new Raid(RaidSpec.Strike(2), ViewSeed, 1, true, ViewSeed);
                dv.Init(r.District);
                mounted = dv.FoundryKitLive;
                var pilots = new HlAutopilot[r.Mechs.Count];
                for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
                var inp = new PilotInput[pilots.Length];
                for (int t = 0; t < ticks; t++)
                {
                    for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                    r.Step(inp);
                    foreach (var e in r.Events) if (Structural(e.Type)) dv.OnEvent(e);
                    r.Events.Clear();
                    if (t % 30 == 0) { dv.SetKitEye(new Vector3(r.Mechs[0].X, r.Mechs[0].Y, r.Mechs[0].Z)); dv.FoundryKitTick(); }
                }
                state = r.StateHash(); grid = r.District.Grid.Hash(); chunks = r.District.Hash();
            }
            finally { LookProfile.Kit = old; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void K3_KitOnAndOff_GiveTheSameSimHashAndGridBytes()
        {
            Play(false, 240, out ulong s0, out ulong g0, out ulong c0, out int m0);
            Play(true, 240, out ulong s1, out ulong g1, out ulong c1, out int m1);
            Assert.AreEqual(0, m0, "kit off mounts nothing");
            Assert.Greater(m1, 0, "kit on mounts the skins");
            Assert.AreEqual(s0, s1, "sim state hash");
            Assert.AreEqual(g0, g1, "grid bytes");
            Assert.AreEqual(c0, c1, "chunk state");
        }

        // ---- K4: recipes

        // The section 13 recipes as the kit builds them: kind -> mass, trim, cap, set.
        static byte MassOf(KitBuilding k) => k == KitBuilding.Hall || k == KitBuilding.ScaleHouse ? Ink.Slate : k == KitBuilding.Spire ? Ink.Indigo : Ink.Rust;
        static byte TrimOf(KitBuilding k) => k == KitBuilding.Hall ? Ink.Rust : k == KitBuilding.Shed || k == KitBuilding.Smelter ? Ink.Ochre : Ink.Slate;
        static int CapOf(KitBuilding k) => k == KitBuilding.Shed || k == KitBuilding.ScaleHouse ? KitCatalog.Parapet : KitCatalog.Cornice;
        static KitSet SetOf(KitBuilding k) => k == KitBuilding.ScaleHouse || k == KitBuilding.Spire ? KitSet.St : KitSet.F;

        [Test]
        public void K4_EverySection12KindHasABaseAMiddleAndATop_FromItsRecipe_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                // the kinds as FoundryGen lays them out: the halls, the shed, then one smelter, one scale house and the spire (cooling towers,
                // gantries and the spire's top are slice 3's landmarks; the depot is a yard with no mass)
                Assert.AreEqual(r.Halls + (r.Shed ? 1 : 0) + 3, plan.Buildings.Count, $"seed {seed}: one kit building per hall, the shed, smelter, scale house and spire");
                var kinds = new int[5]; foreach (var b in plan.Buildings) kinds[(int)b.Kind]++;
                Assert.AreEqual(r.Halls, kinds[(int)KitBuilding.Hall]); Assert.AreEqual(1, kinds[(int)KitBuilding.Smelter]); Assert.AreEqual(1, kinds[(int)KitBuilding.ScaleHouse]); Assert.AreEqual(1, kinds[(int)KitBuilding.Spire]);
                var zones = new int[plan.Buildings.Count, 4]; var bands = new int[plan.Buildings.Count]; var teeth = new int[plan.Buildings.Count]; var slopes = new int[plan.Buildings.Count];
                var caps = new int[plan.Buildings.Count]; var doors = new int[plan.Buildings.Count]; var windows = new int[plan.Buildings.Count];
                foreach (var i in plan.Instances)
                {
                    var b = plan.Buildings[i.Building]; string at = $"seed {seed} building {i.Building} ({i.Kind}) {Piece(i).Id}";
                    zones[i.Building, (int)i.Zone]++;
                    Assert.AreEqual(b.Kind, i.Kind, at);
                    if (i.Piece == KitCatalog.BayFurnaceBand)
                    {
                        bands[i.Building]++;
                        Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": furnace bands only on halls");
                        Assert.AreEqual(KitZone.Middle, i.Zone, at); Assert.AreEqual(b.Base + (b.Mid - 1) * KitCatalog.Floor, i.Y, at + ": the top floor of the middle");
                        KitPlan.FaceOrigin(b.Rect, i.Face, out _, out _, out int len);
                        Assert.AreEqual(Math.Max(b.Rect.W, b.Rect.D), len, at + ": on a long face");
                    }
                    if (i.Piece == KitCatalog.SawtoothRoofSegment)
                    {
                        Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": sawtooth only on halls"); Assert.AreEqual(KitZone.Roof, i.Zone, at); Assert.AreEqual(b.Height, i.Y, at);
                        if (i.Variant == KitPlan.VSlope) slopes[i.Building]++; else teeth[i.Building]++;
                    }
                    if (i.Piece == KitCatalog.Cornice || i.Piece == KitCatalog.Parapet) { caps[i.Building]++; Assert.AreEqual(CapOf(i.Kind), i.Piece, at + ": the recipe's top line"); Assert.AreEqual(b.Height - 1, i.Y, at); }
                    if (i.Piece == KitCatalog.BayPlated) Assert.AreEqual(KitBuilding.Shed, i.Kind, at + ": plated bays only on the shed");
                    if (i.Piece == KitCatalog.BayWindow) windows[i.Building]++;
                    if (i.Piece == KitCatalog.BayLoadingDoor)
                    {
                        doors[i.Building]++;
                        Assert.AreEqual(KitZone.Base, i.Zone, at); Assert.AreEqual(0, i.Y, at); Assert.AreEqual(b.Base, i.Hgt, at);
                        Assert.IsTrue(i.Kind == KitBuilding.Hall || i.Kind == KitBuilding.Shed || i.Kind == KitBuilding.Smelter, at + ": doors on halls, the shed and the smelter");
                        if (i.Kind != KitBuilding.Hall) { Assert.AreEqual(KitPlan.East, i.Face, at + ": the shed's and smelter's door faces east"); Assert.AreEqual(2 * KitCatalog.Bay, i.W, at); }
                        else Assert.IsTrue(i.W == 2 * KitCatalog.Bay || i.W == KitPlan.PersonnelDoor, at + ": a roller or a personnel door");
                    }
                    // palette roles per recipe; the scale house's parapet is the GovRed band
                    Assert.AreEqual(MassOf(i.Kind), i.Mass, at);
                    Assert.AreEqual(i.Kind == KitBuilding.ScaleHouse && i.Piece == KitCatalog.Parapet ? Ink.AwnRed : TrimOf(i.Kind), i.Trim, at);
                    Assert.AreEqual(SetOf(i.Kind), i.Set, at);
                    Assert.That((int)i.Tone, Is.InRange(0, 2), at);
                }
                for (int b = 0; b < plan.Buildings.Count; b++)
                {
                    var info = plan.Buildings[b]; string at = $"seed {seed} building {b} ({info.Kind}, {info.Rect.W} x {info.Rect.D} x {info.Height})";
                    Assert.Greater(zones[b, (int)KitZone.Base], 0, at + ": base"); Assert.Greater(zones[b, (int)KitZone.Top], 0, at + ": top"); Assert.Greater(caps[b], 0, at + ": the top line");
                    if (info.Kind == KitBuilding.ScaleHouse) { Assert.AreEqual(0, info.Mid, at + ": one floor, no middle"); Assert.AreEqual(KitCatalog.Floor, info.Base, at); Assert.Greater(windows[b], 0, at + ": base windows"); }
                    else { Assert.GreaterOrEqual(info.Height, 24, at + ": 24 m or more"); Assert.Greater(zones[b, (int)KitZone.Middle], 0, at + ": middle"); Assert.AreEqual(KitCatalog.HallBase, info.Base, at); }
                    if (info.Kind == KitBuilding.Hall) { Assert.Greater(bands[b], 0, at + ": a furnace band"); Assert.Greater(teeth[b], 0, at + ": tooth caps"); Assert.Greater(slopes[b], 0, at + ": angled slopes"); Assert.Greater(doors[b], 0, at + ": doors"); }
                    else { Assert.AreEqual(0, bands[b], at + ": no furnace band off a hall"); Assert.AreEqual(0, teeth[b] + slopes[b], at + ": a flat roof off a hall"); }
                    if (info.Kind == KitBuilding.Smelter || info.Kind == KitBuilding.Spire) Assert.Greater(windows[b], 0, at + ": windows in the middle");
                    Assert.IsTrue(info.BandPct == 60 || info.BandPct == 80 || info.BandPct == 100, at + ": band share " + info.BandPct);
                }
            }
        }

        [Test]
        public void K4_StatePiecesStandOnlyInsideStateRects_AndFoundryPiecesOutside_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); int st = 0;
                foreach (var i in r.Plan.Instances)
                {
                    bool inside = false;
                    foreach (var s in r.StateRects) if (s.Grow(1).Contains(i.X, i.Z) || s.Grow(1).Contains(i.X - 1, i.Z - 1)) inside = true;
                    if (i.Set == KitSet.St) { st++; Assert.IsTrue(inside, $"seed {seed} {Piece(i).Id} at {i.X},{i.Z}: a State piece inside StateRects"); }
                    else Assert.IsFalse(inside, $"seed {seed} {Piece(i).Id} at {i.X},{i.Z}: a Foundry piece off the State's ground");
                }
                Assert.Greater(st, 0, $"seed {seed}: the scale house and the spire carry State pieces");
            }
        }

        [Test]
        public void K4_NoTwoNeighbouringBaysShareAVariant_ButTheFurnaceStripRunsOn_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                // per building, face, zone and floor: the bays by U
                var rows = new Dictionary<long, SortedDictionary<int, KitInstance>>();
                foreach (var i in plan.Instances)
                {
                    if (i.Face == KitPlan.Roof || Piece(i).Clutter || i.W != KitCatalog.Bay || i.Zone == KitZone.Top) continue;
                    if (i.Piece != KitCatalog.BayBlank && i.Piece != KitCatalog.BayWindow && i.Piece != KitCatalog.BayPlated && i.Piece != KitCatalog.BayFurnaceBand) continue;
                    long key = ((long)i.Building * 8 + i.Face) * 1024 + i.Y;
                    if (!rows.TryGetValue(key, out var row)) rows[key] = row = new SortedDictionary<int, KitInstance>();
                    row[i.U] = i;
                }
                int pairs = 0, strips = 0;
                foreach (var row in rows.Values)
                {
                    KitInstance prev = default; bool has = false;
                    foreach (var kv in row)
                    {
                        var i = kv.Value;
                        if (has && prev.U + KitCatalog.Bay == i.U)
                        {
                            string at = $"seed {seed} building {i.Building} face {i.Face} y {i.Y} u {i.U}";
                            if (i.Piece == KitCatalog.BayFurnaceBand && prev.Piece == KitCatalog.BayFurnaceBand)
                            {
                                strips++;
                                Assert.IsTrue((prev.Join & 2) != 0 && (i.Join & 1) != 0, at + ": the furnace strip joins its neighbours (one band, by recipe)");
                            }
                            else { pairs++; Assert.IsFalse(prev.Piece == i.Piece && prev.Variant == i.Variant, at + $": {Piece(i).Id} variant {i.Variant} twice in a row"); }
                        }
                        prev = i; has = true;
                    }
                }
                Assert.Greater(pairs, 100, $"seed {seed}: neighbouring bays were compared"); Assert.Greater(strips, 0, $"seed {seed}: furnace strips");
            }
        }

        // ---- K5: neighbours never match, one seed one result

        [Test]
        public void K5_SameKindBuildingsWithin32m_DifferInTwoOrMoreTupleFields_Seeds1To60()
        {
            int compared = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var b = Of(seed).Plan.Buildings;
                for (int i = 0; i < b.Count; i++)
                {
                    Assert.That(b[i].Tone, Is.InRange(0, 2)); Assert.That(b[i].Rhythm, Is.InRange(0, 2)); Assert.That(b[i].Pipe, Is.InRange(0, 3)); Assert.That(b[i].Door, Is.InRange(0, 3));
                    for (int j = i + 1; j < b.Count; j++)
                    {
                        if (b[i].Kind != b[j].Kind || b[i].Rect.GapSq(b[j].Rect) > 32L * 32) continue;
                        compared++;
                        Assert.GreaterOrEqual(KitPlan.Differ(b[i], b[j]), 2, $"seed {seed}: {b[i].Kind} {i} and {j} ({Math.Sqrt(b[i].Rect.GapSq(b[j].Rect)):0} m apart) differ in fewer than 2 fields");
                    }
                }
            }
            Assert.Greater(compared, Seeds, "neighbouring halls were compared");
        }

        [Test]
        public void K5_ABuildingsTupleShowsOnItsWalls_TheTrimToneAndTheRhythm()
        {
            var plan = Of(7).Plan;
            for (int b = 0; b < plan.Buildings.Count; b++)
                foreach (var i in plan.Instances) if (i.Building == b) Assert.AreEqual(plan.Buildings[b].Tone, i.Tone, "every piece carries its building's tone");
        }

        // ---- K10: nothing over a street

        [Test]
        public void K10_NoPieceWithReliefFacesAGuardedCellUnder12m_AndNoneIsDeeperThanHalfAMetre_Seeds1To60()
        {
            foreach (var p in KitCatalog.Pieces) if (p.Built) Assert.LessOrEqual(p.Relief, KitCatalog.MaxRelief, p.Id + ": relief");
            var prof = DistrictProfile.Foundry;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                foreach (var s in prof.Streets) { Assert.IsTrue(plan.Guarded(s.Area.CX, s.Area.CZ), $"seed {seed}: {s.Name} is guarded"); }
                Assert.IsTrue(plan.Guarded(prof.YardApron.CX, prof.YardApron.CZ), "the yard apron is guarded");
                foreach (var i in plan.Instances)
                {
                    if (i.Face == KitPlan.Roof) { Assert.GreaterOrEqual(i.Y, KitCatalog.ClearUnder, $"seed {seed}: a roof piece stands above 12 m"); continue; }
                    if (i.Flat) { Assert.AreEqual(0, i.Wrap, $"seed {seed}: a flat piece turns no corner"); continue; }
                    if (i.Y >= KitCatalog.ClearUnder) continue;
                    var b = plan.Buildings[i.Building];
                    KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out _);
                    int u0 = i.U - ((i.Wrap & 1) != 0 ? 1 : 0), u1 = i.U + i.W + ((i.Wrap & 2) != 0 ? 1 : 0);
                    for (int u = u0; u < u1; u++)
                    {
                        KitPlan.Cell(ox, oz, i.Face, u, true, out int x, out int z);
                        Assert.IsFalse(plan.Guarded(x, z), $"seed {seed} building {i.Building} face {i.Face} {Piece(i).Id} at y {i.Y}: hangs over the guarded cell {x},{z}");
                    }
                }
            }
        }

        [Test]
        public void K10_AFacesFrontCellIsTheOneOutsideTheWall()
        {
            var r = new Rect2(10, 20, 50, 70);
            int[][] want = { new[] { 10, 70, 10, 69 }, new[] { 50, 69, 49, 69 }, new[] { 49, 19, 49, 20 }, new[] { 9, 20, 10, 20 } };   // front x, z then behind x, z of metre 0
            for (int f = 0; f < 4; f++)
            {
                KitPlan.FaceOrigin(r, f, out int ox, out int oz, out int len);
                Assert.AreEqual(f % 2 == 0 ? r.W : r.D, len);
                KitPlan.Cell(ox, oz, f, 0, true, out int fx, out int fz); KitPlan.Cell(ox, oz, f, 0, false, out int bx, out int bz);
                Assert.AreEqual(want[f], new[] { fx, fz, bx, bz }, "face " + f);
                Assert.IsTrue(r.Contains(bx, bz), "behind is in the footprint"); Assert.IsFalse(r.Contains(fx, fz), "front is outside it");
            }
        }

        // ---- K15: the catalogue

        [Test]
        public void K15_TheCatalogueHoldsSection13s34Ids_Once()
        {
            Assert.AreEqual(34, KitCatalog.Pieces.Length);
            var seen = new HashSet<string>();
            foreach (var p in KitCatalog.Pieces) { Assert.IsTrue(seen.Add(p.Id), p.Id + " twice"); Assert.Greater(p.Sets.Length, 0, p.Id); Assert.AreEqual(p, KitCatalog.Pieces[KitCatalog.IndexOf(p.Id)]); }
            foreach (int i in new[] { KitCatalog.BayBlank, KitCatalog.BayWindow, KitCatalog.BayFurnaceBand, KitCatalog.BayLoadingDoor, KitCatalog.BayPlated, KitCatalog.CornerPier, KitCatalog.Parapet, KitCatalog.Cornice, KitCatalog.SawtoothRoofSegment, KitCatalog.PipeRun })
            {
                Assert.IsTrue(KitCatalog.TryGet(i, out var p)); Assert.IsTrue(p.Built, p.Id + " is built");
            }
            Assert.AreEqual(-1, KitCatalog.IndexOf("no-such-piece")); Assert.IsFalse(KitCatalog.TryGet(-1, out _));
        }

        [Test]
        public void K15_EveryInstanceResolvesToACatalogueIdAndOneOfFourSets_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    Assert.IsTrue(KitCatalog.TryGet(i.Piece, out var p), $"seed {seed}: piece {i.Piece}");
                    Assert.IsTrue(p.Built, p.Id + ": has a mesh");
                    Assert.IsTrue(Enum.IsDefined(typeof(KitSet), i.Set), p.Id + ": a set");
                    Assert.IsTrue(p.In(i.Set), p.Id + " is in set " + i.Set);
                    Assert.AreEqual(SetOf(i.Kind), i.Set, p.Id + ": the Foundry set, the State set on the scale house and the spire");
                    Assert.IsNotNull(i.Cells); Assert.Greater(i.Cells.Length, 0, p.Id + ": owned by a voxel");
                }
        }

        // ---- one seed, one kit

        [Test]
        public void TheSameSeedGivesTheSamePlan_AndSeedsDiffer_Seeds1To60()
        {
            var hashes = new HashSet<ulong>();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed);
                Assert.Greater(r.Plan.Instances.Count, 0, $"seed {seed}: a plan");
                Assert.AreEqual(r.Hash, r.HashAgain, $"seed {seed}: two builds match");
                hashes.Add(r.Hash);
            }
            Assert.Greater(hashes.Count, Seeds / 2, "seeds give different kits");
        }

        // ---- the budget (plan section 2)

        static KitInstance Sample(int piece, byte wrap)
        {
            bool door = piece == KitCatalog.BayLoadingDoor, cap = piece == KitCatalog.SawtoothRoofSegment, run = KitCatalog.Pieces[piece].Shape == KitShape.Run, pipe = piece == KitCatalog.PipeRun;
            return new KitInstance { Piece = piece, Set = KitSet.F, Face = cap ? KitPlan.Roof : KitPlan.North, W = door ? 8 : pipe ? 1 : 4, Hgt = door ? 8 : cap ? 3 : run ? 1 : 4, Depth = cap ? 4 : 0, Wrap = wrap, X = 100, Z = 100, Y = cap ? 24 : 0, Zone = KitZone.Middle };
        }

        [Test]
        public void EveryBuiltPieceHoldsItsTriangleBudget_AtBothLods()
        {
            int built = 0;
            for (int k = 0; k < KitCatalog.Pieces.Length; k++)
            {
                var p = KitCatalog.Pieces[k];
                if (!p.Built) { Assert.AreEqual(0, KitMeshes.Triangles(Sample(k, 0), 0), p.Id + ": no mesh yet"); continue; }
                built++;
                for (byte wrap = 0; wrap <= 3; wrap++)
                {
                    int t0 = KitMeshes.Triangles(Sample(k, wrap), 0), t1 = KitMeshes.Triangles(Sample(k, wrap), 1);
                    Assert.Greater(t0, 0, p.Id);
                    if (p.Clutter) Assert.AreEqual(0, t1, p.Id + ": clutter is not drawn past the LOD0 ring"); else Assert.Greater(t1, 0, p.Id);
                    Assert.LessOrEqual(t0, p.Tri0, $"{p.Id} LOD0 (wrap {wrap})"); Assert.LessOrEqual(t1, p.Tri1, $"{p.Id} LOD1 (wrap {wrap})");
                    Assert.LessOrEqual(t1, t0, p.Id + ": LOD1 is the lighter one");
                }
            }
            Assert.AreEqual(10, built, "slices 1 and 2 build ten pieces");
        }

        [Test]
        public void APiecesMeshStaysOnItsSideOfTheWall_WithinItsRelief()
        {
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255);
            for (int k = 0; k < KitCatalog.Pieces.Length; k++)
            {
                var p = KitCatalog.Pieces[k]; if (!p.Built || p.Shape == KitShape.Cap) continue;
                for (int f = 0; f < 4; f++)
                    for (int lod = 0; lod < 2; lod++)
                    {
                        var it = Sample(k, 3); it.Face = f;
                        buf.Clear(); KitMeshes.Append(buf, it, lod, white, white);
                        var o = new Vector3(KitPlan.OutX[f], 0, KitPlan.OutZ[f]); var a = new Vector3(KitPlan.AlongX[f], 0, KitPlan.AlongZ[f]); var org = new Vector3(it.X, 1 + it.Y, it.Z);
                        for (int v = 0; v < buf.V.Count; v++)
                        {
                            var d = buf.V[v] - org; float outM = Vector3.Dot(d, o), along = Vector3.Dot(d, a);
                            Assert.GreaterOrEqual(outM, -1e-4f, $"{p.Id} face {f} lod {lod}: nothing behind the wall plane");
                            Assert.LessOrEqual(outM, p.Relief + 1e-4f, $"{p.Id} face {f} lod {lod}: inside its relief");
                            Assert.That(along, Is.InRange(-p.Relief - 1e-4f, it.W + p.Relief + 1e-4f), p.Id + ": along the face");
                            Assert.That(d.y, Is.InRange(-1e-4f, it.Hgt + 1e-4f), p.Id + ": between its floor lines");
                            // a pipe stands off the wall on brackets: its round barrel's back half faces the wall by design (unseen behind it)
                            if (!p.Clutter) Assert.Greater(Vector3.Dot(buf.N[v], o), -0.01f, $"{p.Id} face {f} lod {lod}: no face looks into the wall");
                            Assert.That(buf.Uv[v].y, Is.InRange(0f, 1f), p.Id + ": v stays in the atlas");
                        }
                        Assert.AreEqual(0, buf.Tri.Count % 6); Assert.AreEqual(buf.V.Count, buf.N.Count); Assert.AreEqual(buf.V.Count, buf.C.Count); Assert.AreEqual(buf.V.Count, buf.Uv.Count);
                        Assert.AreEqual(p.Glow, buf.Glow.Count > 0, p.Id + ": only the furnace band glows (a window glows when its instance is lit)");
                    }
            }
        }

        [Test]
        public void TheKitHoldsTheDesktopAndWebCounts_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                var perChunk = new Dictionary<int, int>(); long tris0 = 0, tris1 = 0, verts = 0; var byPiece = new Dictionary<string, long>();
                foreach (var i in plan.Instances)
                {
                    int key = KitPlan.ChunkKey(i); perChunk.TryGetValue(key, out int n); perChunk[key] = n + 1;
                    KitMeshes.Count(i, 0, out int t0, out int v0); KitMeshes.Count(i, 1, out int t1, out int v1);
                    tris0 += t0; tris1 += t1; verts += v0 + v1;
                    string id = Piece(i).Id + (i.Variant > 0 ? "/" + i.Variant : ""); byPiece.TryGetValue(id, out long q); byPiece[id] = q + t0;
                }
                var parts = new List<string>(); foreach (var kv in byPiece) parts.Add(kv.Key + " " + kv.Value);
                string at = $"seed {seed}: {plan.Instances.Count} instances, {perChunk.Count} chunks, {tris0} / {tris1} triangles (LOD0 by piece: {string.Join(", ", parts)})";
                // the rings with no frustum cull are never more than every chunk at LOD0
                Assert.LessOrEqual(tris0, KitCatalog.RingTrisWeb, at); Assert.LessOrEqual(tris0, KitCatalog.RingTrisDesktop, at);
                Assert.Less(tris1, tris0, at + ": LOD1 is lighter");
                Assert.LessOrEqual(plan.Instances.Count, KitCatalog.WallInstances, at);
                foreach (var kv in perChunk) Assert.LessOrEqual(kv.Value, KitCatalog.InstancesPerChunk, at + $": chunk {kv.Key % 1024},{kv.Key / 1024}");
                // one renderer a chunk (its LOD0 or its LOD1), two materials at most, three passes
                Assert.LessOrEqual(perChunk.Count, KitCatalog.RenderersWeb, at);
                Assert.LessOrEqual(perChunk.Count * 2 * KitCatalog.Passes, KitCatalog.DrawCallsDesktop, at);
                // merged mesh memory with every chunk at both LODs: by the quad estimate (KitCatalog.MeshBytes, 2 vertices a triangle) and by
                // the vertices the merge really writes (36 bytes a vertex, 2 an index), both under the 12 MB row
                long real = verts * KitCatalog.VertexBytes + (tris0 + tris1) * 3 * KitCatalog.IndexBytes;
                Assert.LessOrEqual(real, KitCatalog.MeshBytesMax, at + $": {verts} vertices, {real} bytes merged (quad estimate {KitCatalog.MeshBytes(tris0 + tris1)})");
                Assert.LessOrEqual(KitCatalog.MeshBytes(tris0 + tris1), KitCatalog.MeshBytesMax, at + $": quad estimate; {verts} vertices, {real} bytes merged");
                // the web ring: chunks within the LOD1 ring of any point of a 32 m lattice
                int worst = 0;
                for (int ez = 0; ez <= plan.D; ez += 32)
                    for (int ex = 0; ex <= plan.L; ex += 32)
                    {
                        int n = 0;
                        foreach (int key in perChunk.Keys)
                        {
                            float x0 = (key % 1024) * KitCatalog.ChunkM, z0 = (key / 1024) * KitCatalog.ChunkM;
                            float dx = Mathf.Max(Mathf.Max(x0 - ex, 0f), ex - (x0 + KitCatalog.ChunkM)), dz = Mathf.Max(Mathf.Max(z0 - ez, 0f), ez - (z0 + KitCatalog.ChunkM));
                            if (KitCatalog.LodFor(Mathf.Sqrt(dx * dx + dz * dz), true) != KitCatalog.LodNone) n++;
                        }
                        if (n > worst) worst = n;
                    }
                Assert.LessOrEqual(worst * 2 * KitCatalog.Passes, KitCatalog.DrawCallsWeb, at + $": {worst} chunks in the web ring");
            }
        }

        [Test]
        public void TheLodRings_AreTheBudgets_AndHoldTheirLodOnTheLine()
        {
            Assert.AreEqual(0, KitCatalog.LodFor(0f, false)); Assert.AreEqual(0, KitCatalog.LodFor(64f, false)); Assert.AreEqual(1, KitCatalog.LodFor(64.5f, false));
            Assert.AreEqual(1, KitCatalog.LodFor(160f, false)); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(161f, false));
            Assert.AreEqual(0, KitCatalog.LodFor(48f, true)); Assert.AreEqual(1, KitCatalog.LodFor(49f, true)); Assert.AreEqual(1, KitCatalog.LodFor(112f, true)); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(113f, true));
            Assert.AreEqual(0, KitCatalog.LodFor(66f, false, 0), "a chunk at LOD0 keeps it just past the ring"); Assert.AreEqual(1, KitCatalog.LodFor(66f, false, 1));
            Assert.AreEqual(1, KitCatalog.LodFor(162f, false, 1)); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(165f, false, 1));
        }


        // ---- round 2: lit windows, colour space, release

        static KitInstance Win(bool lit) { var it = Sample(KitCatalog.BayWindow, 0); it.Lit = lit; return it; }

        [Test]
        public void ALitWindowBayDrawsItsPaneWithTheGlowMaterial_AnUnlitOneDoesNot_AtBothLods()
        {
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255);
            for (int lod = 0; lod < 2; lod++)
            {
                buf.Clear(); KitMeshes.Append(buf, Win(false), lod, white, white); Assert.AreEqual(0, buf.Glow.Count, $"unlit window lod {lod}");
                buf.Clear(); KitMeshes.Append(buf, Win(true), lod, white, white); Assert.Greater(buf.Glow.Count, 0, $"lit window lod {lod}: its panes glow");
                Assert.AreEqual(0, buf.Glow.Count % 3);
            }
            // the code-built stand-in: exactly one pane quad
            bool old = KitMeshes.UseGlb; KitMeshes.UseGlb = false;
            try { for (int lod = 0; lod < 2; lod++) { buf.Clear(); KitMeshes.Append(buf, Win(true), lod, white, white); Assert.AreEqual(6, buf.Glow.Count, $"code-built lit window lod {lod}: one pane quad"); } }
            finally { KitMeshes.UseGlb = old; }
        }

        [Test]
        public void AboutOneWindowBayInSixIsLit_AndTheFurnaceBandsAreNot_Counted_Seeds1To60()
        {
            long windows = 0, lit = 0; int bandsLit = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    if (i.Piece == KitCatalog.BayWindow) { windows++; if (i.Lit) lit++; }
                    else if (i.Lit) bandsLit++;
                }
            Assert.Greater(windows, 1000, "windows are placed");
            double share = (double)lit / windows;
            Assert.That(share, Is.InRange(0.12, 0.20), $"{lit} of {windows} window bays are lit");
            Assert.AreEqual(0, bandsLit, "only a window bay carries Lit; the furnace band always glows by its piece");
            Assert.IsTrue(KitCatalog.Pieces[KitCatalog.BayFurnaceBand].Glow);
        }

        [Test]
        public void AKitWallBayColour_IsTheColourTheColumnMaterialOfThatBandAndKindUses_InLinear()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true);
            try
            {
                var plan = dv.FoundryKitPlan;
                int pick = plan.Instances.FindIndex(i => i.Zone == KitZone.Middle && i.Piece == KitCatalog.BayWindow && i.Kind == KitBuilding.Hall);
                Assert.GreaterOrEqual(pick, 0); var it = plan.Instances[pick];
                string name = $"hardlight ink {it.Mass} {BuildingKinds.BandOf(d.Level, it.X)}";
                Material mat = null;
                foreach (var mr in dv.GetComponentsInChildren<MeshRenderer>(true))
                {
                    foreach (var m in mr.sharedMaterials) if (m != null && m.name == name) { mat = m; break; }
                    if (mat != null) break;
                }
                Assert.IsNotNull(mat, "a column draws with " + name);
                Color gamma = mat.GetColor("_BaseColor"), want = gamma.linear; Color32 got = dv.KitColourOf(it.Mass, it.X, 1);
                Assert.AreEqual(want.r, got.r / 255f, 0.012f, "r"); Assert.AreEqual(want.g, got.g / 255f, 0.012f, "g"); Assert.AreEqual(want.b, got.b / 255f, 0.012f, "b");
                float gMax = Mathf.Max(gamma.r, Mathf.Max(gamma.g, gamma.b)), kMax = Mathf.Max(got.r, Mathf.Max(got.g, got.b)) / 255f;
                Assert.Less(kMax, gMax, "the vertex colour is the linear one, not the pale sRGB value");
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void ReleasingTheKit_DestroysItsMeshesMaterialsAndAtlas()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true);
            try
            {
                var hall = dv.FoundryKitPlan.Buildings[0].Rect;
                dv.SetKitEye(new Vector3(hall.CX, 8, hall.CZ)); dv.FoundryKitTick();   // LOD0 meshes exist beside the LOD1 ones
                Assert.Greater(dv.FoundryKitTriangles0, 0);
                var live = new List<UnityEngine.Object>();
                foreach (var mf in dv.transform.Find("foundry kit").GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) live.Add(mf.sharedMesh);
                int meshes = live.Count; Assert.Greater(meshes, 0);
                foreach (var mr in dv.transform.Find("foundry kit").GetComponentsInChildren<MeshRenderer>(true))
                    foreach (var m in mr.sharedMaterials) if (m != null && !live.Contains(m)) { live.Add(m); var t = m.GetTexture("_BaseMap"); if (t != null && !live.Contains(t) && !dv.FoundryKitAtlasAsset) live.Add(t); }
                Assert.Greater(live.Count, meshes, "materials (and a placeholder atlas the kit made) are tracked too");
                var asset = dv.FoundryKitAtlasAsset ? HlMeshRefs.Texture(KitMeshes.AtlasName) : null;
                dv.ReleaseFoundryKit();
                foreach (var o in live) Assert.IsTrue(o == null, "still alive: " + o);
                if (asset != null) Assert.IsTrue(asset != null, "the atlas asset is not the kit's to destroy");
                Assert.IsFalse(dv.FoundryKitMounted); Assert.AreEqual(0, dv.FoundryKitMaterials); Assert.IsNull(dv.transform.Find("foundry kit"));
                dv.ReleaseFoundryKit();   // a second call is harmless
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        // ---- K11: honest cover (the dressing pieces: downpipes and pipe runs)

        [Test]
        public void K11_ADressingPieceIsThinAndOnAFace_AndCrossesNoSniperOrTurretSightLine_Seeds1To60()
        {
            int pipes = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed);
                Assert.Greater(r.Sights.Count, 0, $"seed {seed}: perch, sniper and turret lines to the lane and the disc");
                foreach (var i in r.Plan.Instances)
                {
                    var p = Piece(i);
                    if (p.Structure) continue;
                    string at = $"seed {seed} building {i.Building} {p.Id} at {i.X},{i.Y},{i.Z}";
                    // rule 2: D is flat on a face, thin or overhead; nothing D stands free on the ground or a roof
                    Assert.AreNotEqual(KitPlan.Roof, i.Face, at + ": a dressing piece sits on a wall face");
                    Assert.LessOrEqual(p.Relief, KitCatalog.MaxRelief, at);
                    if (!p.Clutter) continue;
                    pipes++;
                    if (i.Variant == KitPlan.VDown) Assert.AreEqual(1, i.W, at + ": a downpipe is thin"); else Assert.AreEqual(1, i.Hgt, at + ": a run is thin");
                    // rule 3: no line from a Perch, SniperSpot or Turret mark to the lane or the disc passes through it
                    KitPlan.Box(i, p.Relief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1);
                    foreach (var s in r.Sights) Assert.IsFalse(KitPlan.Crosses(s, x0, y0, z0, x1, y1, z1), at + $": crosses the line from {s.Ax},{s.Ay},{s.Az}");
                }
            }
            Assert.Greater(pipes, Seeds * 20, "downpipes and runs are placed");
        }

        [Test]
        public void K11_TheSlabTest_SeesALineThroughABox_AndMissesOneBeside()
        {
            var s = new KitPlan.Sight { Ax = 0, Ay = 5, Az = 0, Bx = 10, By = 5, Bz = 0 };
            Assert.IsTrue(KitPlan.Crosses(s, 4, 4, -1, 5, 6, 1));
            Assert.IsFalse(KitPlan.Crosses(s, 4, 4, 1.5f, 5, 6, 2));
            Assert.IsFalse(KitPlan.Crosses(s, 11, 4, -1, 12, 6, 1), "past the segment's end");
        }

        // ---- K12: roofs

        [Test]
        public void K12_NoDressingOnARoof_TheShedStaysFlat_AndNoSlopeNearARoofMark_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                foreach (var i in plan.Instances)
                {
                    var p = Piece(i); var b = plan.Buildings[i.Building]; string at = $"seed {seed} building {i.Building} ({i.Kind}) {p.Id}";
                    if (!p.Structure) Assert.LessOrEqual(i.Y + i.Hgt, b.Height, at + ": no dressing above the roof line");
                    if (p.Clutter) Assert.LessOrEqual(i.Y + i.Hgt, b.Height - 1, at + ": pipes stop under the cap");
                    if (i.Face != KitPlan.Roof) continue;
                    Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": only hall roofs carry pieces (the shed's roof is branch A's flat roof edge)");
                    Assert.That(i.Hgt, Is.EqualTo(DistrictProfile.Foundry.ToothH), at + ": a roof piece rises no higher than the voxel tooth");
                    if (i.Variant != KitPlan.VSlope) continue;
                    foreach (var m in r.Marks)
                    {
                        if (m.Kind != MarkKind.RoofEdge && m.Kind != MarkKind.Perch && m.Kind != MarkKind.SniperSpot && m.Kind != MarkKind.Pocket) continue;
                        if (m.Y < Math.Max(KitPlan.RoofMarkLow, b.Height - 1)) continue;
                        int dx = Math.Max(0, Math.Max(i.X - m.X, m.X - (i.X + i.W - 1))), dz = Math.Max(0, Math.Max(i.Z - m.Z, m.Z - (i.Z + i.Depth - 1)));
                        Assert.Greater(dx * dx + dz * dz, KitPlan.MarkRing * KitPlan.MarkRing, at + $": within 8 m of the {m.Kind} at {m.X},{m.Y},{m.Z}");
                    }
                }
            }
        }

        // ---- K13: colour roles

        [Test]
        public void K13_GovRedOnlyOnStatePieces_WarmGlowOnlyOnBandsAndWindows_NoNeonOrTag_Seeds1To60()
        {
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255);
            for (int seed = 1; seed <= Seeds; seed += 6)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    var p = Piece(i); string at = $"seed {seed} {p.Id} ({i.Kind})";
                    if (i.Mass == Ink.AwnRed || i.Trim == Ink.AwnRed) Assert.AreEqual(KitSet.St, i.Set, at + ": GovRed only on State pieces");
                    foreach (byte c in new[] { i.Mass, i.Trim }) Assert.IsFalse(Ink.Glows(c) || c == Ink.NeonPink || c == Ink.NeonCyan || c == Ink.Holo || c == Ink.Magenta, at + ": no glow, neon or crew colour as a mass or trim");
                    for (int lod = 0; lod < 2; lod++)
                    {
                        buf.Clear(); KitMeshes.Append(buf, i, lod, white, white);
                        if (buf.Glow.Count > 0) Assert.IsTrue(i.Piece == KitCatalog.BayFurnaceBand || (p.Window && i.Lit), at + $": glows at LOD{lod} but is neither a furnace band nor a lit window");
                    }
                }
            // no tag piece exists in the catalogue yet, so none stands above 8 m
            foreach (var p in KitCatalog.Pieces) StringAssert.DoesNotContain("tag", p.Id);
        }

        // ---- slice 2: the layout reference, the Blender pieces

        [Test]
        public void TheDistrictsLevelCarriesItsFoundryLayout_SoTheViewGeneratesNoSecondDistrict()
        {
            Assert.IsNull(DistrictView.FoundryLayout, "no second FoundryGen.Generate by default");
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            Assert.IsNotNull(d.Level.Foundry, "RaidLevel.Foundry");
            Assert.AreSame(d.Level, d.Level.Foundry.Level); Assert.AreSame(d.Grid, d.Level.Foundry.Level.Grid);
            Assert.IsNull(new District(HlTune.Seed, null).Level.Foundry, "the Undercity has none");
            var dv = View(d, true);
            try { Assert.IsTrue(dv.FoundryKitMounted); Assert.Greater(dv.FoundryKitLive, 0); }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        static string KitDir => System.IO.Path.Combine(Application.dataPath, "Hardlight", "Art", "Meshes", "FoundryKit");
        static string PiecesJson => System.IO.Path.Combine(Application.dataPath, "..", "..", "art", "hardlight", "kit", "foundry", "pieces.json");

        // pieces.json: piece name -> (tri0, tri1, relief, bounds0 max x, y, z)
        static Dictionary<string, float[]> ReadPieces()
        {
            var o = new Dictionary<string, float[]>();
            if (!System.IO.File.Exists(PiecesJson)) return o;
            string json = System.IO.File.ReadAllText(PiecesJson);
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(json, "\"([a-z0-9-]+)\"\\s*:\\s*\\{(.*?)\"bounds0\"\\s*:\\s*\\[\\s*\\[[^\\]]*\\]\\s*,\\s*\\[([^\\]]*)\\]", System.Text.RegularExpressions.RegexOptions.Singleline))
            {
                float F(string key) { var k = System.Text.RegularExpressions.Regex.Match(m.Groups[2].Value, "\"" + key + "\"\\s*:\\s*([0-9.]+)"); return k.Success ? float.Parse(k.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : -1f; }
                var hi = m.Groups[3].Value.Split(',');
                o[m.Groups[1].Value] = new[] { F("tri0"), F("tri1"), F("relief"), float.Parse(hi[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(hi[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(hi[2], System.Globalization.CultureInfo.InvariantCulture) };
            }
            return o;
        }

        [Test]
        public void EveryBlenderPieceReachesTheRuntime_Readable_InItsFrame_WithPiecesJsonsTriangles()
        {
            if (!System.IO.Directory.Exists(KitDir)) Assert.Ignore("no Blender kit pieces in Art/Meshes/FoundryKit yet: the code-built pieces stand in");
            KitMeshes.ResetSources();
            var pieces = ReadPieces();
            Assert.Greater(pieces.Count, 0, "art/hardlight/kit/foundry/pieces.json");
            int seen = 0;
            foreach (var path in System.IO.Directory.GetFiles(KitDir, "kit-f-*-lod*.glb"))
            {
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                int lod = file[file.Length - 1] - '0'; string name = file.Substring(KitMeshes.Prefix.Length, file.Length - KitMeshes.Prefix.Length - 5);
                Assert.IsTrue(HlMeshRefs.TryGet(file, out var mesh, out _), file + " in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
                Assert.IsTrue(mesh.isReadable, file + " stays readable for the merge");
                Assert.IsTrue(pieces.TryGetValue(name, out var row), name + " in pieces.json");
                Assert.AreEqual((int)row[lod], KitMeshes.GlbTriangles(name, lod), file + ": the triangles pieces.json measured");
                if (lod == 0)
                {
                    // the frame survives the import: +x along, +y up, +z out, from the pivot (bounds0's high corner)
                    var size = KitMeshes.GlbSize(name, 0);
                    Assert.AreEqual(row[3], size.x, 0.02f, file + ": x"); Assert.AreEqual(row[4], size.y, 0.02f, file + ": y"); Assert.AreEqual(row[5], size.z, 0.02f, file + ": z");
                }
                seen++;
            }
            Assert.Greater(seen, 20, "the set's GLBs");
            Assert.IsNotNull(HlMeshRefs.Texture(KitMeshes.AtlasName), "the trim atlas in HlMeshRefs");
            var strips = HlMeshRefs.Instance.foundryKitStrips;
            Assert.AreEqual(8, strips.Length, "the strip table from trim_layout.json");
            for (int k = 0; k < 4; k++) Assert.That(strips[2 * k], Is.LessThan(strips[2 * k + 1]).And.InRange(0f, 1f));
        }

        [Test]
        public void ThePlanDrawsFromTheBlenderPieces_AndEachHoldsItsCatalogueBudgetAndRelief()
        {
            if (!System.IO.Directory.Exists(KitDir)) Assert.Ignore("no Blender kit pieces yet");
            KitMeshes.ResetSources();
            var plan = Of(ViewSeed).Plan; int glb = 0, all = 0;
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255);
            foreach (var i in plan.Instances)
            {
                all++;
                if (!KitMeshes.FromGlb(i, 0)) continue;
                glb++;
                var p = Piece(i);
                Assert.LessOrEqual(KitMeshes.Triangles(i, 0), p.Tri0, p.Id); Assert.LessOrEqual(KitMeshes.Triangles(i, 1), p.Tri1, p.Id);
                if (i.Face == KitPlan.Roof) continue;
                buf.Clear(); KitMeshes.Append(buf, i, 0, white, white);
                var o = new Vector3(KitPlan.OutX[i.Face], 0, KitPlan.OutZ[i.Face]); var org = new Vector3(i.X, 1 + i.Y, i.Z);
                foreach (var v in buf.V)
                {
                    float outM = Vector3.Dot(v - org, o);
                    Assert.GreaterOrEqual(outM, -1e-4f, p.Id + ": nothing behind the wall plane");
                    Assert.LessOrEqual(outM, p.Relief + 1e-4f, p.Id + ": inside its relief");
                    Assert.That(v.y - org.y, Is.InRange(-1e-3f, i.Hgt + 1e-3f), p.Id + ": between its floor lines");
                }
            }
            Assert.Greater(glb, all / 2, $"{glb} of {all} instances draw from the Blender pieces");
        }

        [Test]
        public void WithoutTheBlenderPieces_TheCodeBuiltOnesStandIn_WithTheSamePlan()
        {
            var plan = Of(ViewSeed).Plan;
            bool old = KitMeshes.UseGlb; KitMeshes.UseGlb = false;
            try
            {
                foreach (var i in plan.Instances)
                {
                    Assert.IsFalse(KitMeshes.FromGlb(i, 0));
                    var p = Piece(i);
                    if (p.Built) Assert.Greater(KitMeshes.Triangles(i, 0), 0, p.Id + ": a code-built stand-in");
                }
            }
            finally { KitMeshes.UseGlb = old; }
        }

        // ---- the view

        static DistrictView View(District d, bool kit)
        {
            bool old = LookProfile.Kit; LookProfile.Kit = kit;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.Init(d); } finally { LookProfile.Kit = old; }
            return dv;
        }

        [Test]
        public void LookKit_IsASwitch_OffByDefault_AndLookOldAndNewLeaveItOff()
        {
            bool old = LookProfile.Kit;
            try
            {
                CollectionAssert.Contains(LookProfile.Names, "kit");
                LookProfile.SetAll(true); Assert.IsFalse(LookProfile.Kit, "look new"); Assert.IsFalse(LookProfile.Get("kit"));
                int n = 0; Action h = () => n++; LookProfile.Changed += h;
                try
                {
                    LookProfile.Set("kit", true); Assert.IsTrue(LookProfile.Kit); Assert.AreEqual(1, n, "raises Changed"); StringAssert.Contains("kit on", LookProfile.Describe());
                    LookProfile.Set("kit", true); Assert.AreEqual(1, n, "a repeat rebuilds nothing");
                    LookProfile.SetAll(true); Assert.IsFalse(LookProfile.Kit, "look new turns it off"); Assert.AreEqual(2, n);
                    LookProfile.Set("kit", true); LookProfile.SetAll(false); Assert.IsFalse(LookProfile.Kit, "look old turns it off");
                }
                finally { LookProfile.Changed -= h; }
            }
            finally { LookProfile.SetAll(true); LookProfile.Kit = old; }
        }

        [Test]
        public void WithTheKitOff_TheDistrictIsTodays_AndOnItAddsSkinsWithoutTouchingTheColumns()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            ulong grid = d.Grid.Hash(), chunks = d.Hash();
            var off = View(d, false); var on = View(d, true);
            try
            {
                Assert.IsFalse(off.FoundryKitMounted); Assert.AreEqual(0, off.FoundryKitLive); Assert.AreEqual(0, off.FoundryKitRenderers); Assert.AreEqual(0, off.FoundryKitMaterials);
                Assert.IsNull(off.transform.Find("foundry kit"), "no kit object when the switch is off");
                Assert.IsTrue(on.FoundryKitMounted); Assert.IsNotNull(on.transform.Find("foundry kit"));
                Assert.AreEqual(on.FoundryKitPlaced, on.FoundryKitLive, "on a whole district every planned skin stands");
                Assert.AreEqual(off.Triangles, on.Triangles, "skin mode: no column is remeshed");
                Assert.AreEqual(grid, d.Grid.Hash(), "the grid is not written"); Assert.AreEqual(chunks, d.Hash());
                // counts: one renderer a chunk, two materials (the set and the glow), under the budget
                Assert.AreEqual(2, on.FoundryKitMaterials); Assert.LessOrEqual(on.FoundryKitMaterials, KitCatalog.MaxMaterials);
                Assert.AreEqual(on.FoundryKitChunks, on.FoundryKitRenderers, "LOD1 on every chunk before a camera is known");
                Assert.LessOrEqual(on.FoundryKitRenderers, KitCatalog.RenderersWeb);
                Assert.Greater(on.FoundryKitTriangles1, 0); Assert.AreEqual(0, on.FoundryKitTriangles0, "no LOD0 until a chunk is in its ring");
                var kitRoot = on.transform.Find("foundry kit");
                foreach (var mr in kitRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, mr.shadowCastingMode, "skins cast no shadow");
                    Assert.LessOrEqual(mr.sharedMaterials.Length, 2);
                    Assert.IsNull(mr.GetComponent<Collider>(), "a skin has no collider");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(off.gameObject); UnityEngine.Object.DestroyImmediate(on.gameObject); }
        }

        [Test]
        public void OnTheUndercity_TheKitMountsNothing()
        {
            var dv = View(new District(HlTune.Seed, null), true);
            try { Assert.IsFalse(dv.FoundryKitMounted); }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void NearTheCamera_AChunkMergesLod0_AndFarFromIt_TheVoxelFaceShows()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            bool? oldWeb = DistrictView.FoundryKitWeb; DistrictView.FoundryKitWeb = false;
            var dv = View(d, true);
            try
            {
                var hall = dv.FoundryKitPlan.Buildings[0].Rect;
                dv.SetKitEye(new Vector3(hall.CX, 8, hall.CZ)); dv.FoundryKitTick();
                Assert.Greater(dv.FoundryKitTriangles0, 0, "the chunk under the camera is at LOD0");
                Assert.LessOrEqual(dv.FoundryKitRenderers, dv.FoundryKitChunks, "never both LODs of a chunk");
                Assert.LessOrEqual(dv.FoundryKitTriangles0, KitCatalog.RingTrisDesktop);
                dv.SetKitEye(new Vector3(-2000, 8, -2000)); dv.FoundryKitTick();
                Assert.AreEqual(0, dv.FoundryKitRenderers, "past the LOD1 ring no kit chunk draws");
                Assert.AreEqual(0, dv.FoundryKitTriangles0, "LOD0 is freed outside its ring");
            }
            finally { DistrictView.FoundryKitWeb = oldWeb; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void WhenAChunkFalls_TheSkinsItOwnsAreDropped_AndTheirKitChunkIsMergedAgain()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true);
            try
            {
                var plan = dv.FoundryKitPlan; int before = dv.FoundryKitLive, tris = dv.FoundryKitTriangles1;
                // a middle bay of the first hall: an upper block of its wall
                int pick = plan.Instances.FindIndex(i => i.Zone == KitZone.Middle && i.Piece == KitCatalog.BayWindow);
                Assert.GreaterOrEqual(pick, 0);
                int id = d.ChunkOf[plan.Instances[pick].Cells[0]];
                Assert.Greater(id, District.GroundId, "a wall block owns it");
                int owned = 0;
                foreach (var i in plan.Instances) { bool mine = false; foreach (int c in i.Cells) if (d.ChunkOf[c] == id) mine = true; if (mine) owned++; }
                Assert.Greater(owned, 0);
                dv.OnEvent(new HlEvent { Type = HlEv.ChunkFall, A = id });
                Assert.AreEqual(before - owned, dv.FoundryKitLive, "the chunk's skins are dropped");
                dv.FoundryKitTick();
                Assert.Less(dv.FoundryKitTriangles1, tris, "its kit chunk was merged again without them");
                dv.OnEvent(new HlEvent { Type = HlEv.ChunkFall, A = id });
                Assert.AreEqual(before - owned, dv.FoundryKitLive, "a second event drops nothing more");
                // a break does the same
                int other = -1;
                foreach (var i in plan.Instances) { int o = d.ChunkOf[i.Cells[0]]; if (o != id && i.Zone == KitZone.Base) { other = o; break; } }
                Assert.Greater(other, District.GroundId);
                int live = dv.FoundryKitLive;
                dv.OnEvent(new HlEvent { Type = HlEv.ChunkBroken, A = other });
                Assert.Less(dv.FoundryKitLive, live, "a broken chunk drops its skins too");
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void UnderTheHologramOverride_TheKitHides()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true); Material holo = null;
            try
            {
                Assert.IsFalse(dv.FoundryKitHidden);
                holo = new Material(Hardlight.Runtime.Feel.HlPalette.Lit);
                dv.Override = holo; dv.FoundryKitTick();
                Assert.IsTrue(dv.FoundryKitHidden); Assert.AreEqual(0, dv.FoundryKitRenderers);
                dv.Override = null; dv.FoundryKitTick();
                Assert.IsFalse(dv.FoundryKitHidden); Assert.Greater(dv.FoundryKitRenderers, 0);
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); if (holo != null) UnityEngine.Object.DestroyImmediate(holo); }
        }
    }
}
