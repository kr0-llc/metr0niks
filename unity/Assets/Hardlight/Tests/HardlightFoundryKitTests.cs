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
    // proposed): the plan is pure and seeded, the kit is view only and on by default, its meshes (the Blender pieces of ASSET-081 where they
    // exist, code-built otherwise) hold the budget's triangle and material counts, and a fallen chunk drops its skins.
    public sealed class HardlightFoundryKitTests
    {
        const int Seeds = 60, ViewSeed = 4242;

        // One pass per seed, kept small (the 28 MB level is not held): the plan, a second plan from a second generate, and the grid's hash
        // before and after the plan was built.
        sealed class Rec { public int Seed; public KitPlanResult Plan; public ulong Hash, HashAgain, GridBefore, GridAfter; public int Halls; public bool Shed; public List<Rect2> StateRects; public List<Mark> Marks; public List<KitPlan.Sight> Sights; public List<Housing> Housing; }
        static readonly Dictionary<int, Rec> cache = new Dictionary<int, Rec>();

        static Rec Of(int seed)
        {
            if (cache.TryGetValue(seed, out var r)) return r;
            var f = FoundryGen.Generate(seed);
            r = new Rec { Seed = seed, Halls = f.Halls.Count, Shed = f.Shed.W > 0 && f.Shed.D > 0, GridBefore = f.Level.Grid.Hash(), StateRects = new List<Rect2>(f.StateRects), Marks = new List<Mark>(f.Level.Marks), Sights = KitPlan.SightLines(f), Housing = new List<Housing>(f.Housing) };
            r.Plan = KitPlan.Build(f, seed);
            r.GridAfter = f.Level.Grid.Hash();
            r.Hash = r.Plan.Hash();
            r.HashAgain = KitPlan.Build(FoundryGen.Generate(seed), seed).Hash();
            cache[seed] = r;
            return r;
        }

        // a record with the frontage switched on (the caller sets KitPlan.FrontageOn); never cached
        static Rec OnRec(int seed)
        {
            var f = FoundryGen.Generate(seed);
            var r = new Rec { Seed = seed, Marks = new List<Mark>(f.Level.Marks), Sights = KitPlan.SightLines(f), Housing = new List<Housing>(f.Housing) };
            r.Plan = KitPlan.Build(f, seed);
            return r;
        }

        // the kit's static state (the read GLB pieces, the strip table, the GLB switch, the plan cache) never leaks past this fixture
        [OneTimeTearDown] public void Forget() { cache.Clear(); KitMeshes.ResetSources(); KitMeshes.SetStrips(null); KitMeshes.UseGlb = true; KitCover.Forget(); KitPlan.FrontageOn = false; KitPlan.FrontageRingM = 10; KitPlan.FrontageFull = false; KitPlan.FrontageOverlay = false; }

        static KitPiece Piece(in KitInstance i) => KitCatalog.Pieces[i.Piece];
        static bool House(in KitInstance i) => KitPlan.IsHousing(i.Kind);
        static bool House(in KitBuildingInfo b) => KitPlan.IsHousing(b.Kind);
        // a pipe's barrel back may face the wall only this far off it: the code-built pipe stands KitMeshes.PipeZ0 (0.2 m) off, the ASSET-081
        // GLB barrel's back reaches 0.18 m; a bracket or flat back on the wall plane fails
        const float PipeBackMin = 0.15f;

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
                    if (i.Face == KitPlan.Roof || KitPlan.IsFrontage(i.Kind)) continue;   // the H1 frontage: TheH1Frontage_IsViewOnly
                    var b = plan.Buildings[i.Building];
                    KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out int len);
                    KitPlan.Face(len, out int c0, out int bays, out int c1);
                    string at = $"seed {seed} building {i.Building} face {i.Face} {Piece(i).Id} u {i.U} y {i.Y}";
                    int fl = House(b) ? KitCatalog.HouseFloor : KitCatalog.Floor;   // housing: 3 m floors over its 4 m base
                    int topY0 = b.Base + b.Mid * fl;
                    if (Piece(i).Clutter && House(i))
                    {
                        // a housing awning on the bay lattice at CanopyY, a fire escape floor on a bay and a floor line
                        int inBayH = ((i.U - c0) % KitCatalog.Bay + KitCatalog.Bay) % KitCatalog.Bay;
                        Assert.AreEqual(KitCatalog.Bay, i.W, at); Assert.AreEqual(0, inBayH, at + ": on the bay lattice");
                        if (i.Piece == KitCatalog.Canopy) { Assert.AreEqual(KitPlan.CanopyY, i.Y, at); Assert.AreEqual(KitCatalog.HouseBase, i.Y + i.Hgt, at + ": the awning ends at the base top"); }
                        else { Assert.AreEqual(KitCatalog.FireEscape, i.Piece, at); Assert.AreEqual(0, (i.Y - b.Base) % fl, at + ": on a floor line"); Assert.Less(i.Y, topY0, at); }
                        Assert.AreEqual(KitPlan.AlongX[i.Face] * i.U + ox, i.X, at); Assert.AreEqual(oz + KitPlan.AlongZ[i.Face] * i.U, i.Z, at);
                        continue;
                    }
                    if (Piece(i).Clutter)
                    {
                        // a downpipe or pipe stack on a bay line, a run across one bay on the floor line over the band, an AC unit inside a bay a
                        // metre over its floor line, a canopy on the bay lattice under the base top, its posts at its ends
                        int inBay = ((i.U - c0) % KitCatalog.Bay + KitCatalog.Bay) % KitCatalog.Bay;
                        if (i.Piece == KitCatalog.WallAc) { Assert.AreEqual(1, i.W, at); Assert.That(inBay, Is.InRange(1, 2), at + ": inside a bay"); Assert.AreEqual(1, (i.Y - b.Base) % KitCatalog.Floor, at + ": a metre over a floor line"); Assert.Greater(i.Y, b.Base + KitCatalog.Floor, at + ": over the band"); }
                        else if (i.Piece == KitCatalog.Canopy) { Assert.AreEqual(KitCatalog.Bay, i.W, at); Assert.AreEqual(0, inBay, at + ": on the bay lattice"); Assert.AreEqual(b.Base - KitPlan.CanopyH, i.Y, at + ": under the base top"); }
                        else if (i.Piece == KitCatalog.CanopyPost) { Assert.AreEqual(1, i.W, at); Assert.IsTrue(inBay == 0 || inBay == KitCatalog.Bay - 1, at + ": at a canopy's end"); Assert.AreEqual(0, i.Y, at); Assert.AreEqual(b.Base - KitPlan.CanopyH, i.Hgt, at); }
                        else if (i.Variant == KitPlan.VDown) { Assert.AreEqual(1, i.W, at); Assert.IsTrue(i.U > c0 - 1 && i.U < len - c1 && inBay == 0, at + ": a downpipe on a bay line"); }
                        else { Assert.AreEqual(KitCatalog.PipeRunH, i.Piece, at); Assert.AreEqual(KitCatalog.Bay, i.W, at); Assert.AreEqual(0, inBay, at + ": a run on the bay lattice"); Assert.AreEqual(b.Base + KitCatalog.Floor, i.Y, at + ": a run on the floor line over the band"); }
                        if (i.Piece != KitCatalog.WallAc && i.Piece != KitCatalog.Canopy) Assert.IsTrue(i.Y == 0 || i.Y == topY0 || (i.Y >= b.Base && (i.Y - b.Base) % KitCatalog.Floor == 0), at + ": from a floor line");
                        Assert.AreEqual(KitPlan.AlongX[i.Face] * i.U + ox, i.X, at); Assert.AreEqual(oz + KitPlan.AlongZ[i.Face] * i.U, i.Z, at);
                        continue;
                    }
                    bool corner = (i.U == 0 && i.W == c0) || (i.U == len - c1 && i.W == c1);
                    bool bay = i.U >= c0 && i.U + i.W <= len - c1 && (i.U - c0) % KitCatalog.Bay == 0 && (i.W == KitCatalog.Bay || i.W == 2 * KitCatalog.Bay);
                    Assert.IsTrue(corner || bay, at + ": on the bay lattice");
                    Assert.AreEqual(ox + KitPlan.AlongX[i.Face] * i.U, i.X, at); Assert.AreEqual(oz + KitPlan.AlongZ[i.Face] * i.U, i.Z, at);
                    int topY = topY0;
                    bool line = i.Y == b.Height - 1 || i.Y == topY || i.Y == 0 || (i.Y >= b.Base && i.Y < topY && (i.Y - b.Base) % fl == 0);
                    int end = i.Y + i.Hgt;
                    bool endLine = end == b.Height || end == b.Height - 1 || end == b.Base || (end > b.Base && end <= topY && (end - b.Base) % fl == 0);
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
        static KitSet SetOf(KitBuilding k) => k == KitBuilding.ScaleHouse || k == KitBuilding.Spire ? KitSet.St : KitPlan.IsHousing(k) || KitPlan.IsFrontage(k) ? KitSet.H : KitSet.F;

        [Test]
        public void K4_EverySection12KindHasABaseAMiddleAndATop_FromItsRecipe_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                // the kinds as FoundryGen lays them out: the halls, the shed, then one smelter, one scale house and the spire (cooling towers,
                // gantries and the spire's top are slice 3's landmarks; the depot is a yard with no mass)
                Assert.AreEqual(r.Halls + (r.Shed ? 1 : 0) + 3 + r.Housing.Count, plan.Buildings.Count, $"seed {seed}: one kit building per hall, the shed, smelter, scale house and spire, then one per housing block (slice 4b); the H1 frontage is off by default");
                var kinds = new int[8]; foreach (var b in plan.Buildings) kinds[(int)b.Kind]++;
                Assert.AreEqual(r.Halls, kinds[(int)KitBuilding.Hall]); Assert.AreEqual(1, kinds[(int)KitBuilding.Smelter]); Assert.AreEqual(1, kinds[(int)KitBuilding.ScaleHouse]); Assert.AreEqual(1, kinds[(int)KitBuilding.Spire]);
                var zones = new int[plan.Buildings.Count, 4]; var bands = new int[plan.Buildings.Count]; var teeth = new int[plan.Buildings.Count]; var slopes = new int[plan.Buildings.Count];
                var caps = new int[plan.Buildings.Count]; var doors = new int[plan.Buildings.Count]; var windows = new int[plan.Buildings.Count];
                foreach (var i in plan.Instances)
                {
                    if (House(i) || KitPlan.IsFrontage(i.Kind)) continue;   // the housing recipes: K4_TenementsAndWorkshopBlocks; the frontage: TheH1Frontage
                    var b = plan.Buildings[i.Building]; string at = $"seed {seed} building {i.Building} ({i.Kind}) {Piece(i).Id}";
                    zones[i.Building, (int)i.Zone]++;
                    Assert.AreEqual(b.Kind, i.Kind, at);
                    if (i.Piece == KitCatalog.BayFurnaceBand)
                    {
                        bands[i.Building]++;
                        Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": furnace bands only on halls");
                        Assert.AreEqual(KitZone.Middle, i.Zone, at); Assert.AreEqual(b.Base, i.Y, at + ": the first middle floor, straight over the base (y 8 to 12, section 13)");
                        Assert.AreEqual(8, i.Y, at); Assert.AreEqual(KitCatalog.Floor, i.Hgt, at);
                        KitPlan.FaceOrigin(b.Rect, i.Face, out _, out _, out int len);
                        Assert.AreEqual(Math.Max(b.Rect.W, b.Rect.D), len, at + ": on a long face");
                    }
                    if (i.Piece == KitCatalog.SawtoothRoofSegment)
                    {
                        Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": sawtooth only on halls"); Assert.AreEqual(KitZone.Roof, i.Zone, at); Assert.AreEqual(b.Height, i.Y, at);
                        if (i.Variant == KitPlan.VSlope) slopes[i.Building]++; else teeth[i.Building]++;
                    }
                    if ((i.Piece == KitCatalog.Cornice || i.Piece == KitCatalog.Parapet) && i.Face != KitPlan.Roof) { caps[i.Building]++; Assert.AreEqual(CapOf(i.Kind), i.Piece, at + ": the recipe's top line"); Assert.AreEqual(b.Height - 1, i.Y, at); }
                    if (i.Piece == KitCatalog.BayPlated) Assert.IsTrue(i.Kind == KitBuilding.Shed || (i.Kind == KitBuilding.Hall && i.Zone == KitZone.Middle), at + ": plated bays on the shed and on hall middles (kr0, 2026-11-20)");
                    // a hall's middle (section 13 as kr0 answered it): the band row, then only bay-blank, bay-plated, bay-window and
                    // bay-window-pair (bay-window-deep is a bay-window), plus corner piers and wall clutter; no storey rail
                    if (i.Kind == KitBuilding.Hall && i.Zone == KitZone.Middle && !Piece(i).Clutter && i.Piece != KitCatalog.CornerPier)
                    {
                        Assert.IsTrue(i.Piece == KitCatalog.BayFurnaceBand || i.Piece == KitCatalog.BayBlank || i.Piece == KitCatalog.BayPlated || i.Piece == KitCatalog.BayWindowPair
                            || (i.Piece == KitCatalog.BayWindow && (i.Variant == KitPlan.VWindow || i.Variant == KitPlan.VDeep)), at + ": a hall middle bay is blank, plated, a window or a window pair");
                        Assert.IsFalse(i.Piece == KitCatalog.BayBlank && i.Variant == KitPlan.VRail, at + ": no storey rail on a hall");
                    }
                    if (i.Piece == KitCatalog.BayWindow || i.Piece == KitCatalog.BayWindowPair) windows[i.Building]++;
                    if (i.Piece == KitCatalog.BayLoadingDoor || i.Piece == KitCatalog.BayLoadingDoor4 || i.Piece == KitCatalog.DoorMetalSide)
                    {
                        doors[i.Building]++;
                        Assert.AreEqual(KitZone.Base, i.Zone, at); Assert.AreEqual(0, i.Y, at); Assert.AreEqual(b.Base, i.Hgt, at);
                        Assert.IsTrue(i.Kind == KitBuilding.Hall || i.Kind == KitBuilding.Shed || i.Kind == KitBuilding.Smelter, at + ": doors on halls, the shed and the smelter");
                        if (i.Kind != KitBuilding.Hall) { Assert.AreEqual(KitCatalog.BayLoadingDoor, i.Piece, at); Assert.AreEqual(KitPlan.East, i.Face, at + ": the shed's and smelter's door faces east"); Assert.AreEqual(2 * KitCatalog.Bay, i.W, at); }
                        else if (i.Piece == KitCatalog.BayLoadingDoor) Assert.AreEqual(2 * KitCatalog.Bay, i.W, at + ": a roller");
                        else { Assert.AreEqual(KitPlan.PersonnelDoor, i.W, at + ": a personnel or side door"); KitPlan.FaceOrigin(b.Rect, i.Face, out _, out _, out int dl); Assert.Less(dl, Math.Max(b.Rect.W, b.Rect.D), at + ": on a short face"); }
                    }
                    if (i.Piece == KitCatalog.BayBlankBase) { Assert.AreEqual(KitZone.Base, i.Zone, at); Assert.IsTrue(i.Kind == KitBuilding.Hall || i.Kind == KitBuilding.Shed, at + ": bay-blank-base on the hall and shed base"); Assert.AreEqual(KitCatalog.HallBase, i.Hgt, at); }
                    if (i.Piece == KitCatalog.Canopy || i.Piece == KitCatalog.CanopyPost) Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": canopies over hall doors");
                    // palette roles per recipe; the scale house's parapet is the GovRed band
                    Assert.AreEqual(MassOf(i.Kind), i.Mass, at);
                    Assert.AreEqual(i.Kind == KitBuilding.ScaleHouse && i.Piece == KitCatalog.Parapet ? Ink.AwnRed : TrimOf(i.Kind), i.Trim, at);
                    Assert.AreEqual(SetOf(i.Kind), i.Set, at);
                    Assert.That((int)i.Tone, Is.InRange(0, 2), at);
                }
                for (int b = 0; b < plan.Buildings.Count; b++)
                {
                    var info = plan.Buildings[b]; string at = $"seed {seed} building {b} ({info.Kind}, {info.Rect.W} x {info.Rect.D} x {info.Height})";
                    if (House(info) || KitPlan.IsFrontage(info.Kind)) continue;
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
                    if (i.Face == KitPlan.Roof || Piece(i).Clutter || i.W != KitCatalog.Bay || i.Zone == KitZone.Top || House(i)) continue;   // housing columns repeat on purpose
                    if (i.Piece != KitCatalog.BayBlank && i.Piece != KitCatalog.BayBlankBase && i.Piece != KitCatalog.BayWindow && i.Piece != KitCatalog.BayWindowPair && i.Piece != KitCatalog.BayPlated && i.Piece != KitCatalog.BayFurnaceBand) continue;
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

        [Test]
        public void K4_EveryWallClutterPieceHasAKitBayBehindIt_NothingFloats_Seeds1To60()
        {
            int clutter = 0; var kinds = new HashSet<int>();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                // the kit's wall pieces per building and face (not clutter, not the roof): the bays, doors, bands, frieze and piers
                var walls = new Dictionary<int, List<KitInstance>>();
                foreach (var i in plan.Instances)
                {
                    if (i.Face == KitPlan.Roof || Piece(i).Clutter) continue;
                    int key = i.Building * 8 + i.Face;
                    if (!walls.TryGetValue(key, out var l)) walls[key] = l = new List<KitInstance>();
                    l.Add(i);
                }
                foreach (var c in plan.Instances)
                {
                    var p = Piece(c); if (!p.WallClutter) continue;
                    clutter++; kinds.Add(c.Piece);
                    bool line = p.Shape == KitShape.Pipe && c.Variant == KitPlan.VDown;   // a downpipe or pipe stack straddles its bay line
                    float along = line ? c.U : c.U + c.W * 0.5f;
                    walls.TryGetValue(c.Building * 8 + c.Face, out var behind);
                    // every metre of its height has a kit wall piece behind it at its centre along the face
                    for (int y = c.Y; y < c.Y + Math.Max(1, c.Hgt); y++)
                    {
                        bool ok = false;
                        if (behind != null)
                            foreach (var w in behind)
                                if (y >= w.Y && y < w.Y + w.Hgt && along >= w.U - 1e-3f && along <= w.U + w.W + 1e-3f && (line || (c.U >= w.U && c.U + c.W <= w.U + w.W))) { ok = true; break; }
                        Assert.IsTrue(ok, $"seed {seed} building {c.Building} ({c.Kind}) face {c.Face} {p.Id} at u {c.U}, y {y}: floats on a bare wall (no kit bay behind it)");
                    }
                }
            }
            Assert.Greater(clutter, Seeds * 20, "wall clutter is placed");
            foreach (int k in new[] { KitCatalog.PipeRun, KitCatalog.PipeRunH, KitCatalog.WallAc, KitCatalog.PipeStack }) Assert.IsTrue(kinds.Contains(k), KitCatalog.Pieces[k].Id + " is placed");
        }

        // ---- K5: neighbours never match, one seed one result

        [Test]
        public void K5_SameKindBuildingsWithin32m_DifferInTwoOrMoreTupleFields_Seeds1To60()
        {
            int compared = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var b = Of(seed).Plan.Buildings;
                Assert.AreEqual(0, Of(seed).Plan.Clash, $"seed {seed}: KitPlan kept a clashing tuple");
                for (int i = 0; i < b.Count; i++)
                {
                    Assert.That(b[i].Tone, Is.InRange(0, 2)); Assert.That(b[i].Rhythm, Is.InRange(0, 2)); Assert.That(b[i].Pipe, Is.InRange(0, 3)); Assert.That(b[i].Door, Is.InRange(0, 3));
                    for (int j = i + 1; j < b.Count; j++)
                    {
                        if (b[i].Kind != b[j].Kind || b[i].Rect.GapSq(b[j].Rect) > 32L * 32 || House(b[i])) continue;   // housing: K5_HousingWithin32m
                        compared++;
                        Assert.GreaterOrEqual(KitPlan.Differ(b[i], b[j]), 2, $"seed {seed}: {b[i].Kind} {i} and {j} ({Math.Sqrt(b[i].Rect.GapSq(b[j].Rect)):0} m apart) differ in fewer than 2 fields");
                    }
                }
            }
            Assert.Greater(compared, Seeds, "neighbouring halls were compared");
        }

        [Test]
        public void K5_DifferCountsOnlySection13FieldsTheKindDraws()
        {
            var a = new KitBuildingInfo { Kind = KitBuilding.Spire, Door = 0, BandPct = 60, Tone = 0, Rhythm = 0, Pipe = 0 };
            var b = a; b.Door = 3; b.BandPct = 100; b.Rhythm = 2; b.Pipe = 3;
            Assert.AreEqual(0, KitPlan.Differ(a, b), "a spire has no door and no band; rhythm and pipe corner are not section 13 fields");
            b.Tone = 2; Assert.AreEqual(1, KitPlan.Differ(a, b), "the tone counts on every kind");
            a.Kind = b.Kind = KitBuilding.Smelter; Assert.AreEqual(2, KitPlan.Differ(a, b), "a smelter shows its door bay, not a band");
            a.Kind = b.Kind = KitBuilding.Hall; Assert.AreEqual(3, KitPlan.Differ(a, b), "a hall shows door bay, band length and tone");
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
            // the canopy (and its posts) stand 2 m out by their section 13 row, over margin cells only; every other piece within 0.5 m
            foreach (var p in KitCatalog.Pieces) if (p.Built) Assert.LessOrEqual(p.Relief, p.Id == "canopy" || p.Id == "canopy-post" ? KitCatalog.CanopyOut : p.Id == "fire-escape" ? KitCatalog.FireEscapeOut : KitCatalog.MaxRelief, p.Id + ": relief");
            var prof = DistrictProfile.Foundry;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                foreach (var s in prof.Streets) { Assert.IsTrue(plan.Guarded(s.Area.CX, s.Area.CZ), $"seed {seed}: {s.Name} is guarded"); }
                Assert.IsTrue(plan.Guarded(prof.YardApron.CX, prof.YardApron.CZ), "the yard apron is guarded");
                foreach (var i in plan.Instances)
                {
                    if (i.Face == KitPlan.Roof)
                    {
                        // a hall roof stands above 12 m; a housing roof (a workshop block may be 10 m) carries only its deck, inside its own footprint
                        if (House(i)) Assert.IsTrue(plan.Buildings[i.Building].Rect.Contains(i.X, i.Z) && plan.Buildings[i.Building].Rect.Contains(i.X + i.W - 1, i.Z + i.Depth - 1) && i.Hgt == 0, $"seed {seed}: a housing roof deck lies on its own roof");
                        else Assert.GreaterOrEqual(i.Y, KitCatalog.ClearUnder, $"seed {seed}: a roof piece stands above 12 m");
                        continue;
                    }
                    if (i.Flat) { Assert.AreEqual(0, i.Wrap, $"seed {seed}: a flat piece turns no corner"); continue; }
                    if (i.Y >= KitCatalog.ClearUnder) continue;
                    var b = plan.Buildings[i.Building];
                    KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out _);
                    int u0 = i.U - ((i.Wrap & 1) != 0 ? 1 : 0), u1 = i.U + i.W + ((i.Wrap & 2) != 0 ? 1 : 0), deep = Mathf.CeilToInt(Piece(i).Relief - 1e-3f);
                    for (int u = u0; u < u1; u++)
                    {
                        KitPlan.Cell(ox, oz, i.Face, u, true, out int x, out int z);
                        // D deeper than 0.5 m (the canopy, 2 m) only over unguarded margin cells: every cell it reaches out over
                        for (int dd = 0; dd < Math.Max(1, deep); dd++)
                        {
                            int cx = x + KitPlan.OutX[i.Face] * dd, cz = z + KitPlan.OutZ[i.Face] * dd;
                            if (House(i) && Piece(i).Relief > KitCatalog.MaxRelief) Assert.IsTrue(b.Own.Contains(cx, cz), $"seed {seed} building {i.Building}: {Piece(i).Id} reaches only over its lot's own pavement (section 13)");
                            else if (i.Piece == KitCatalog.Canopy) Assert.IsTrue(cx >= b.Rect.X0 - prof.HallMargin && cx < b.Rect.X1 + prof.HallMargin && cz >= b.Rect.Z0 - prof.HallMargin && cz < b.Rect.Z1 + prof.HallMargin, $"seed {seed} building {i.Building}: the canopy reaches only over HallMargin cells (section 13 margin), not any unguarded cell");
                            Assert.IsFalse(plan.Guarded(x + KitPlan.OutX[i.Face] * dd, z + KitPlan.OutZ[i.Face] * dd), $"seed {seed} building {i.Building} face {i.Face} {Piece(i).Id} at y {i.Y}: hangs over the guarded cell {x},{z} (+{dd})");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheHallCountFitsTheShadersSixteen_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                int halls = 0; foreach (var b in Of(seed).Plan.Buildings) if (b.Kind == KitBuilding.Hall) halls++;
                Assert.LessOrEqual(halls, Hardlight.Runtime.Feel.HlFacadeHalls.Max, $"seed {seed}: {halls} halls, the shader's _HlHallRects array holds {Hardlight.Runtime.Feel.HlFacadeHalls.Max}");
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
        public void K15_TheCatalogueHoldsSection13s40Ids_Once_ThenThePendingPackMeshes()
        {
            // section 13's 40 ids in its table's order (the four kr0 added are ids, not variants; wall-ac and pipe-stack are the pack clutter
            // rows, city-planner 2026-11-20), then the pack meshes section 13 does not list: canopy-post and door-metal-side wait on kr0,
            // drain and manhole have no ground rule; none of these four is placed
            string[] s13 = { "bay-blank", "bay-window", "bay-window-pair", "bay-furnace-band", "bay-blank-base", "bay-shutter", "bay-loading-door", "bay-loading-door-4", "bay-workshop-front", "bay-plated",
                "corner-pier", "pier-buttress", "canopy", "parapet", "cornice", "sawtooth-roof-segment", "flat-roof-plant", "roof-tank", "roof-ac-cluster", "roof-shack", "roof-antenna", "roof-flue-stack",
                "pipe-run", "pipe-run-h", "wall-ac", "pipe-stack", "cable-bundle", "sign-arm", "fire-escape", "balcony-cage", "ladle-gantry", "smelter-stack", "cooling-tower", "conveyor-bridge", "control-spire", "state-booth",
                "state-barrier", "fence", "yard-gate", "yard-wall" };
            string[] packIds = { "wall-ac", "pipe-stack" };
            string[] pending = { "canopy-post", "door-metal-side", "drain", "manhole" };
            Assert.AreEqual(40, s13.Length); Assert.AreEqual(KitCatalog.Section13, s13.Length);
            Assert.AreEqual(s13.Length + pending.Length, KitCatalog.Pieces.Length);
            for (int k = 0; k < s13.Length; k++) { Assert.AreEqual(s13[k], KitCatalog.Pieces[k].Id); Assert.AreEqual(Array.IndexOf(packIds, s13[k]) >= 0, KitCatalog.Pieces[k].Pack, s13[k] + ": pack, CC0 only for the two clutter rows"); Assert.IsTrue(KitCatalog.InSection13(k)); }
            for (int k = 0; k < pending.Length; k++) { Assert.AreEqual(pending[k], KitCatalog.Pieces[s13.Length + k].Id); Assert.IsTrue(KitCatalog.Pieces[s13.Length + k].Pack, pending[k] + ": pack, CC0"); Assert.IsFalse(KitCatalog.InSection13(s13.Length + k)); }
            var seen = new HashSet<string>();
            foreach (var p in KitCatalog.Pieces) { Assert.IsTrue(seen.Add(p.Id), p.Id + " twice"); Assert.Greater(p.Sets.Length, 0, p.Id); Assert.AreEqual(p, KitCatalog.Pieces[KitCatalog.IndexOf(p.Id)]); }
            foreach (int i in new[] { KitCatalog.BayBlank, KitCatalog.BayWindow, KitCatalog.BayFurnaceBand, KitCatalog.BayLoadingDoor, KitCatalog.BayPlated, KitCatalog.CornerPier, KitCatalog.Parapet, KitCatalog.Cornice, KitCatalog.SawtoothRoofSegment, KitCatalog.PipeRun,
                KitCatalog.BayWindowPair, KitCatalog.BayBlankBase, KitCatalog.BayLoadingDoor4, KitCatalog.PipeRunH, KitCatalog.Canopy, KitCatalog.WallAc, KitCatalog.PipeStack, KitCatalog.CanopyPost, KitCatalog.DoorMetalSide })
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
                    Assert.IsTrue(KitCatalog.InSection13(i.Piece), p.Id + ": one of section 13's 40 ids (no other pack id is placed)");
                    Assert.AreNotEqual(KitCatalog.CanopyPost, i.Piece, "canopy-post waits on kr0"); Assert.AreNotEqual(KitCatalog.DoorMetalSide, i.Piece, "door-metal-side waits on kr0");
                    if (i.Face == KitPlan.Roof && p.Shape == KitShape.Run)
                        Assert.IsTrue((i.Kind == KitBuilding.Hall && i.Piece == KitCatalog.Cornice) || ((i.Kind == KitBuilding.Shed || House(i)) && i.Piece == KitCatalog.Parapet), p.Id + ": a roof deck resolves to its cap id: cornice on a hall, parapet on the shed and housing");
                    Assert.IsTrue(p.Built, p.Id + ": has a mesh");
                    Assert.IsTrue(Enum.IsDefined(typeof(KitSet), i.Set), p.Id + ": a set");
                    Assert.IsTrue(p.In(i.Set), p.Id + " is in set " + i.Set);
                    Assert.AreEqual(SetOf(i.Kind), i.Set, p.Id + ": the Foundry set, the State set on the scale house and the spire, the Housing set on housing");
                    Assert.IsNotNull(i.Cells); if (!i.Free) Assert.Greater(i.Cells.Length, 0, p.Id + ": owned by a voxel");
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
            bool door = piece == KitCatalog.BayLoadingDoor, cap = piece == KitCatalog.SawtoothRoofSegment, run = KitCatalog.Pieces[piece].Shape == KitShape.Run, pipe = piece == KitCatalog.PipeRun || piece == KitCatalog.PipeStack;
            bool tall = piece == KitCatalog.BayBlankBase || piece == KitCatalog.BayLoadingDoor4 || piece == KitCatalog.DoorMetalSide, ac = piece == KitCatalog.WallAc, post = piece == KitCatalog.CanopyPost;
            int w = door ? 8 : pipe || ac || post ? 1 : 4, hgt = door || tall ? 8 : cap ? 3 : run || ac || piece == KitCatalog.PipeRunH ? 1 : piece == KitCatalog.Canopy ? 2 : post ? 6 : 4;
            return new KitInstance { Piece = piece, Set = KitCatalog.Pieces[piece].Sets[0], Face = cap ? KitPlan.Roof : KitPlan.North, W = w, Hgt = hgt, Depth = cap ? 4 : 0, Wrap = wrap, X = 100, Z = 100, Y = cap ? 24 : 0, Zone = tall ? KitZone.Base : KitZone.Middle,
                Variant = piece == KitCatalog.PipeRunH ? KitPlan.VRun : (byte)0, Roll = 40 };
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
            Assert.AreEqual(22, built, "slices 1 to 2b build nineteen pieces (ten, kr0's four ids, the canopy, and four pack pieces); slice 4b adds bay-shutter, bay-workshop-front and fire-escape");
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
                            // a pipe stands off the wall on brackets: only its round barrel's back half may face the wall (unseen behind it), a
                            // slanted normal at least PipeZ0 off the wall; no other piece, and no flat face of the pipe, looks into the wall
                            float into = Vector3.Dot(buf.N[v], o);
                            // the canopy (its struts slant back to the wall) and its posts (1.6 m out) stand free: their backs may face the wall
                            bool free = p.Relief > KitCatalog.MaxRelief;
                            // a pack piece's side faces may lean a degree or two off square after the stretch (the pack meshes are not ours)
                            if (into <= (p.Pack ? -0.1f : -0.01f) && !free)
                                Assert.IsTrue(p.Shape == KitShape.Pipe && into > -0.999f && outM >= PipeBackMin, $"{p.Id} face {f} lod {lod}: no face looks into the wall (normal {into:0.000} at {outM:0.00} m out)");
                            Assert.That(buf.Uv[v].y, Is.InRange(0f, 1f), p.Id + ": v stays in the atlas");
                        }
                        Assert.AreEqual(0, buf.Tri.Count % (p.Pack ? 3 : 6), p.Id); Assert.AreEqual(buf.V.Count, buf.N.Count); Assert.AreEqual(buf.V.Count, buf.C.Count); Assert.AreEqual(buf.V.Count, buf.Uv.Count);
                        if (!(p.Clutter && lod > 0)) Assert.AreEqual(p.Glow || p.Window, buf.Scheduled > 0, p.Id + ": the furnace band and every window pane draw on a glow material (the schedule lights them)");
                    }
            }
        }

        [Test]
        public void TheKitHoldsTheDesktopAndWebCounts_Seeds1To60()
        {
            // Review 4b must-fix 1 and the budget ruling (architect 2026-11-21): the eye on an 8 m lattice (a real eye is at most 5.7 m off a
            // lattice point, under the 64 m chunk's reach), each chunk counted with the LOD hysteresis (LodFor(d, web, 1): LOD1 ring + slack;
            // the memory peak LodFor(d, false, 0): the desktop LOD0 ring + slack, also on the web). Rows: renderers 48 / 32, draw calls 200 / 120
            // (three passes a submesh) with the ruling's targets for slices 1, 2 and 4 (150 / 90), mesh memory 12 MB as the resident peak
            // (every chunk's LOD1, the LOD0 inside the LOD0 ring and slack, the readable GLB sources), by the merge's own vertices and by
            // the plan's quad estimate (KitCatalog.MeshBytes).
            long sources = GlbSourceBytes(), worstBytes = 0, worstPeak = 0, worstEst = 0; int worstPeakSeed = 0, worstEstSeed = 0, worstSeed = 0;
            var worstR = new int[2]; var worstRSeed = new int[2]; var worstDc = new int[2]; var worstDcSeed = new int[2];
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                var perChunk = new Dictionary<int, int>(); long tris0 = 0, tris1 = 0, verts = 0; var byPiece = new Dictionary<string, long>();
                var chunkLod = new Dictionary<int, long[]>();   // per chunk: LOD0 vertices, LOD0 triangles, LOD1 vertices, LOD1 triangles
                var chunkMask = new Dictionary<int, int>();     // per chunk: the material slots it draws (a submesh, a draw call a pass, each)
                foreach (var i in plan.Instances)
                {
                    int key = KitPlan.ChunkKey(i); perChunk.TryGetValue(key, out int n); perChunk[key] = n + 1;
                    KitMeshes.Count(i, 0, out int t0, out int v0); KitMeshes.Count(i, 1, out int t1, out int v1);
                    tris0 += t0; tris1 += t1; verts += v0 + v1;
                    if (!chunkLod.TryGetValue(key, out var cl)) chunkLod[key] = cl = new long[4];
                    cl[0] += v0; cl[1] += t0; cl[2] += v1; cl[3] += t1;
                    chunkMask.TryGetValue(key, out int cm); chunkMask[key] = cm | KitMeshes.SlotMask(i, 0) | KitMeshes.SlotMask(i, 1);
                    string id = Piece(i).Id + (i.Variant > 0 ? "/" + i.Variant : ""); byPiece.TryGetValue(id, out long q); byPiece[id] = q + t0;
                }
                var parts = new List<string>(); foreach (var kv in byPiece) parts.Add(kv.Key + " " + kv.Value);
                string at = $"seed {seed}: {plan.Instances.Count} instances, {perChunk.Count} chunks, {tris0} / {tris1} triangles (LOD0 by piece: {string.Join(", ", parts)})";
                // the rings with no frustum cull are never more than every chunk at LOD0
                Assert.LessOrEqual(tris0, KitCatalog.RingTrisWeb, at); Assert.LessOrEqual(tris0, KitCatalog.RingTrisDesktop, at);
                Assert.Less(tris1, tris0, at + ": LOD1 is lighter");
                Assert.LessOrEqual(plan.Instances.Count, KitCatalog.WallInstances, at);
                foreach (var kv in perChunk) Assert.LessOrEqual(kv.Value, KitCatalog.InstancesPerChunk, at + $": chunk {kv.Key % 1024},{kv.Key / 1024}");
                foreach (var kv in chunkMask) Assert.LessOrEqual(Bits(kv.Value), KitBuffer.Slots, at + ": a chunk draws at most the kit's three materials");
                // every chunk at both LODs at once (reported only: the merge never holds it, KitTick frees LOD0 outside its ring)
                long real = verts * KitCatalog.VertexBytes + sources;
                foreach (var cl in chunkLod.Values) real += cl[1] * 3 * KitCatalog.IndexBytesFor(cl[0]) + cl[3] * 3 * KitCatalog.IndexBytesFor(cl[2]);
                if (real > worstBytes) { worstBytes = real; worstSeed = seed; }
                var keys = new List<int>(chunkLod.Keys); int nk = keys.Count;
                var lod0B = new long[nk]; var lod0T = new long[nk]; var subs = new int[nk]; long all1 = 0, all1T = 0;
                for (int c = 0; c < nk; c++)
                {
                    var cl = chunkLod[keys[c]];
                    lod0B[c] = cl[0] * KitCatalog.VertexBytes + cl[1] * 3 * KitCatalog.IndexBytesFor(cl[0]); lod0T[c] = cl[1];
                    all1 += cl[2] * KitCatalog.VertexBytes + cl[3] * 3 * KitCatalog.IndexBytesFor(cl[2]); all1T += cl[3];
                    subs[c] = Bits(chunkMask[keys[c]]);
                }
                long ring0 = 0, ring0T = 0; var ringR = new int[2]; var ringS = new int[2];
                for (int ez = 0; ez <= plan.D; ez += Lattice)
                    for (int ex = 0; ex <= plan.L; ex += Lattice)
                    {
                        long b0 = 0, t0 = 0; int n1w = 0, s1w = 0, n1d = 0, s1d = 0;
                        for (int c = 0; c < nk; c++)
                        {
                            float d = ChunkDistance(keys[c], ex, ez);
                            if (KitCatalog.LodFor(d, false, 0) == 0) { b0 += lod0B[c]; t0 += lod0T[c]; }
                            if (KitCatalog.LodFor(d, true, 1) != KitCatalog.LodNone) { n1w++; s1w += subs[c]; }
                            if (KitCatalog.LodFor(d, false, 1) != KitCatalog.LodNone) { n1d++; s1d += subs[c]; }
                        }
                        if (b0 > ring0) ring0 = b0;
                        if (t0 > ring0T) ring0T = t0;
                        if (n1w > ringR[1]) ringR[1] = n1w; if (s1w > ringS[1]) ringS[1] = s1w;
                        if (n1d > ringR[0]) ringR[0] = n1d; if (s1d > ringS[0]) ringS[0] = s1d;
                    }
                long peak = all1 + ring0 + sources, est = KitCatalog.MeshBytes(all1T) + KitCatalog.MeshBytes(ring0T) + sources;
                if (peak > worstPeak) { worstPeak = peak; worstPeakSeed = seed; }
                if (est > worstEst) { worstEst = est; worstEstSeed = seed; }
                Assert.LessOrEqual(peak, KitCatalog.MeshBytesMax, at + $": resident peak {peak} bytes (LOD1 {all1}, worst LOD0 ring {ring0}, GLB sources {sources}); every chunk at both LODs {real}");
                Assert.LessOrEqual(est, KitCatalog.MeshBytesMax, at + $": the quad estimate of the same peak {est} bytes (LOD1 {all1T} triangles, LOD0 ring {ring0T})");
                for (int web = 1; web >= 0; web--)
                {
                    string ring = web == 1 ? "web" : "desktop"; int dc = ringS[web] * KitCatalog.Passes;
                    Assert.LessOrEqual(ringR[web], web == 1 ? KitCatalog.RenderersWeb : KitCatalog.RenderersDesktop, at + $": {ringR[web]} kit renderers in the {ring} ring");
                    Assert.LessOrEqual(dc, web == 1 ? KitCatalog.DrawCallsWeb : KitCatalog.DrawCallsDesktop, at + $": {ringS[web]} submeshes ({dc} draw calls) in the {ring} ring: the row");
                    Assert.LessOrEqual(dc, web == 1 ? KitCatalog.DrawCallsWebTarget : KitCatalog.DrawCallsDesktopTarget, at + $": {dc} draw calls in the {ring} ring: the slices 1, 2 and 4 target");
                    if (ringR[web] > worstR[web]) { worstR[web] = ringR[web]; worstRSeed[web] = seed; }
                    if (dc > worstDc[web]) { worstDc[web] = dc; worstDcSeed[web] = seed; }
                }
            }
            string note = $"[kit] 8 m lattice, LOD slack counted. Resident peak worst seed {worstPeakSeed}: {worstPeak} bytes ({worstPeak / (1024.0 * 1024.0):0.00} MB) of {KitCatalog.MeshBytesMax}; quad estimate worst seed {worstEstSeed}: {worstEst} bytes ({worstEst / (1024.0 * 1024.0):0.00} MB); every chunk at both LODs (not resident) worst seed {worstSeed}: {worstBytes / (1024.0 * 1024.0):0.00} MB, GLB sources {sources} bytes. "
                + $"Web ring: renderers {worstR[1]} of {KitCatalog.RenderersWeb} (seed {worstRSeed[1]}), draw calls {worstDc[1]} of {KitCatalog.DrawCallsWebTarget} target / {KitCatalog.DrawCallsWeb} row (seed {worstDcSeed[1]}). "
                + $"Desktop ring: renderers {worstR[0]} of {KitCatalog.RenderersDesktop} (seed {worstRSeed[0]}), draw calls {worstDc[0]} of {KitCatalog.DrawCallsDesktopTarget} target / {KitCatalog.DrawCallsDesktop} row (seed {worstDcSeed[0]}).";
            TestContext.WriteLine(note); Debug.Log(note);
            Assert.Pass(note);
        }

        /// The eye lattice the ring counts sample (review 4b must-fix 1: 8 m, so no eye is more than 5.7 m off a sampled point).
        const int Lattice = 8;

        // Metres on the ground plane from (x, z) to a kit chunk's 64 m box (DistrictView.KitDistance's twin).
        static float ChunkDistance(int key, float x, float z)
        {
            float x0 = (key % 1024) * KitCatalog.ChunkM, z0 = (key / 1024) * KitCatalog.ChunkM;
            float dx = Mathf.Max(Mathf.Max(x0 - x, 0f), x - (x0 + KitCatalog.ChunkM)), dz = Mathf.Max(Mathf.Max(z0 - z, 0f), z - (z0 + KitCatalog.ChunkM));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        [Test]
        public void TheKitAtlasesHoldTheTextureMemoryRow_Desktop24MB_Web6MB()
        {
            // Review 4b must-fix 2: the kit's resident texture memory, the F and H trim atlases, by their importer settings: the desktop size
            // and format (Standalone) and the WebGL override (1024), mipmapped, against plan s2's rows (24 MB desktop, 6 MB web).
            long desk = 0, web = 0; var parts = new List<string>();
            foreach (var name in new[] { KitMeshes.AtlasName, KitMeshes.AtlasNameH })
            {
                string path = "Assets/Hardlight/Art/Meshes/Tex/" + name + ".jpg";
                var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
                Assert.IsNotNull(imp, path + ": the atlas asset");
                Assert.IsTrue(imp.mipmapEnabled, name + ": mipmapped"); Assert.IsFalse(imp.isReadable, name + ": not readable (no CPU copy)");
                var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path); Assert.IsNotNull(tex);
                imp.GetSourceTextureWidthAndHeight(out int sw, out int sh);
                foreach (var plat in new[] { "Standalone", "WebGL" })
                {
                    var ps = imp.GetPlatformTextureSettings(plat);
                    int max = ps.overridden ? ps.maxTextureSize : imp.maxTextureSize;
                    if (plat == "WebGL") { Assert.IsTrue(ps.overridden, name + ": a WebGL override"); Assert.AreEqual(KitAtlasWebSize, ps.maxTextureSize, name + ": WebGL at 1024"); }
                    else Assert.AreEqual(KitAtlasDesktopSize, max, name + ": desktop at 2048");
                    int w = sw, h = sh; while (w > max || h > max) { w = Mathf.Max(1, w / 2); h = Mathf.Max(1, h / 2); }
                    var fmt = imp.GetAutomaticFormat(plat); if (ps.overridden && ps.format != UnityEditor.TextureImporterFormat.Automatic) fmt = ps.format;
                    float bpp = BitsPerPixel(fmt);
                    long bytes = (long)(w * (long)h * bpp / 8f * 4f / 3f);   // a full mip chain adds a third
                    if (plat == "WebGL") web += bytes; else desk += bytes;
                    parts.Add($"{name} {plat} {w}x{h} {fmt} {bpp} bpp {bytes / (1024.0 * 1024.0):0.00} MB");
                }
                parts.Add($"{name} in the Editor now {UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(tex) / (1024.0 * 1024.0):0.00} MB");
            }
            string note = $"[kit] atlas memory: desktop {desk / (1024.0 * 1024.0):0.00} MB of {KitCatalog.TextureBytesDesktop / (1024 * 1024)}, web {web / (1024.0 * 1024.0):0.00} MB of {KitCatalog.TextureBytesWeb / (1024 * 1024)} ({string.Join("; ", parts)})";
            TestContext.WriteLine(note); Debug.Log(note);
            Assert.LessOrEqual(desk, KitCatalog.TextureBytesDesktop, note);
            Assert.LessOrEqual(web, KitCatalog.TextureBytesWeb, note);
        }

        const int KitAtlasDesktopSize = 2048, KitAtlasWebSize = 1024;

        // Bits a texel of a GPU format holds (block formats by their block); anything unlisted counts as RGBA32 (the safe side).
        static float BitsPerPixel(UnityEditor.TextureImporterFormat f)
        {
            switch (f)
            {
                case UnityEditor.TextureImporterFormat.DXT1: case UnityEditor.TextureImporterFormat.DXT1Crunched: case UnityEditor.TextureImporterFormat.BC4:
                case UnityEditor.TextureImporterFormat.ETC_RGB4: case UnityEditor.TextureImporterFormat.ETC2_RGB4: case UnityEditor.TextureImporterFormat.ETC_RGB4Crunched:
                case UnityEditor.TextureImporterFormat.ETC2_RGB4_PUNCHTHROUGH_ALPHA: case UnityEditor.TextureImporterFormat.EAC_R:
                    return 4f;
                case UnityEditor.TextureImporterFormat.DXT5: case UnityEditor.TextureImporterFormat.DXT5Crunched: case UnityEditor.TextureImporterFormat.BC5:
                case UnityEditor.TextureImporterFormat.BC6H: case UnityEditor.TextureImporterFormat.BC7: case UnityEditor.TextureImporterFormat.ETC2_RGBA8:
                case UnityEditor.TextureImporterFormat.ETC2_RGBA8Crunched: case UnityEditor.TextureImporterFormat.ASTC_4x4: case UnityEditor.TextureImporterFormat.EAC_RG:
                    return 8f;
                case UnityEditor.TextureImporterFormat.ASTC_5x5: return 128f / 25f;
                case UnityEditor.TextureImporterFormat.ASTC_6x6: return 128f / 36f;
                case UnityEditor.TextureImporterFormat.ASTC_8x8: return 2f;
                case UnityEditor.TextureImporterFormat.ASTC_10x10: return 128f / 100f;
                case UnityEditor.TextureImporterFormat.ASTC_12x12: return 128f / 144f;
                case UnityEditor.TextureImporterFormat.RGB24: return 24f;
                case UnityEditor.TextureImporterFormat.RGB16: case UnityEditor.TextureImporterFormat.RGBA16: return 16f;
                default: return 32f;
            }
        }

        static int Bits(int m) { int n = 0; while (m != 0) { n += m & 1; m >>= 1; } return n; }

        // The readable GLB pieces the merge reads (HlMeshRefs keeps them in memory beside the merged chunks): their vertex streams and indices.
        static long GlbSourceBytes()
        {
            long b = 0; var refs = HlMeshRefs.Instance;
            if (refs == null || refs.entries == null) return 0;
            foreach (var e in refs.entries)
            {
                if (e == null || e.mesh == null || e.name == null || !(e.name.StartsWith(KitMeshes.Prefix) || e.name.StartsWith(KitMeshes.PrefixH))) continue;
                var m = e.mesh;
                for (int s = 0; s < m.vertexBufferCount; s++) b += (long)m.GetVertexBufferStride(s) * m.vertexCount;
                for (int sm = 0; sm < m.subMeshCount; sm++) b += (long)m.GetIndexCount(sm) * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2);
            }
            return b;
        }

        [Test]
        public void TheLodRings_AreTheBudgets_AndHoldTheirLodOnTheLine()
        {
            Assert.AreEqual(0, KitCatalog.LodFor(0f, false)); Assert.AreEqual(0, KitCatalog.LodFor(64f, false)); Assert.AreEqual(1, KitCatalog.LodFor(64.5f, false));
            Assert.AreEqual(1, KitCatalog.LodFor(160f, false)); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(161f, false));
            Assert.AreEqual(0, KitCatalog.LodFor(48f, true)); Assert.AreEqual(1, KitCatalog.LodFor(49f, true)); Assert.AreEqual(1, KitCatalog.LodFor(96f, true)); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(97f, true), "web LOD1 ring 96 m (the ruling's fallback c)");
            Assert.AreEqual(1, KitCatalog.LodFor(100f, true, 1), "the web slack"); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(101f, true, 1));
            Assert.AreEqual(0, KitCatalog.LodFor(66f, false, 0), "a chunk at LOD0 keeps it just past the ring"); Assert.AreEqual(1, KitCatalog.LodFor(66f, false, 1));
            Assert.AreEqual(1, KitCatalog.LodFor(162f, false, 1)); Assert.AreEqual(KitCatalog.LodNone, KitCatalog.LodFor(165f, false, 1));
        }


        // ---- round 2: lit windows, colour space, release

        static KitInstance Win(int roll) { var it = Sample(KitCatalog.BayWindow, 0); it.Roll = (byte)roll; it.Lit = roll < KitPlan.LitPct; return it; }

        // The glow submesh's vertex alphas of an instance at a LOD.
        static List<byte> GlowAlphas(KitBuffer buf)
        {
            var o = new List<byte>(); var seen = new HashSet<int>();
            foreach (int v in buf.Sub[KitBuffer.GlowF]) if (seen.Add(v)) o.Add(buf.C[v].a);
            return o;
        }

        [Test]
        public void EveryWindowPaneDrawsOnTheGlowMaterial_WithItsRollAsAlpha_AtBothLods()
        {
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255);
            foreach (int roll in new[] { 3, 40, 99 })
                for (int lod = 0; lod < 2; lod++)
                {
                    buf.Clear(); KitMeshes.Append(buf, Win(roll), lod, white, white);
                    Assert.Greater(buf.Glow.Count, 0, $"roll {roll} lod {lod}: the pane is on the glow material, lit or not (the schedule decides)");
                    Assert.AreEqual(0, buf.Glow.Count % 3);
                    foreach (byte a in GlowAlphas(buf)) Assert.AreEqual(Hardlight.Runtime.Feel.HlLook.KitRollAlpha(roll), a, $"roll {roll} lod {lod}: the pane's alpha is its roll");
                }
            // the code-built stand-in: exactly one pane quad
            bool old = KitMeshes.UseGlb; KitMeshes.UseGlb = false;
            try { for (int lod = 0; lod < 2; lod++) { buf.Clear(); KitMeshes.Append(buf, Win(40), lod, white, white); Assert.AreEqual(6, buf.Glow.Count, $"code-built window lod {lod}: one pane quad"); } }
            finally { KitMeshes.UseGlb = old; }
        }

        [Test]
        public void PanesCarryTheirRollAlpha_OnlyTheAlwaysLitFurnaceBandCarries255_NorthLightsLightOnlyAtNight_Seeds1To60()
        {
            // HlInkLit's _KitWin reads vertex alpha 255 as always lit: never every pane at once, so only the furnace band may carry it. A
            // window's alpha is its roll; a north light's roll lies over the day's share and under the night's (dark glass by day, WinWarm at night).
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255); var done = new HashSet<string>();
            int panes = 0, bands = 0, north = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    var p = Piece(i);
                    if (!p.Glow && !p.Window && !p.NorthLight) continue;
                    if (KitMeshes.NeonInk(i) >= 0) continue;   // a neon shopfront: K13_ShopNeon
                    if (p.Window) { Assert.Less(i.Roll, 100, p.Id); Assert.AreEqual(i.Roll < KitPlan.LitPct, i.Lit, p.Id + ": Lit is the day share of the roll"); }
                    if (p.NorthLight) { Assert.That((int)i.Roll, Is.InRange(KitPlan.NorthLo, KitPlan.NorthLo + KitPlan.NorthN - 1), "north light roll"); }
                    for (int lod = 0; lod < 2; lod++)
                    {
                        string key = $"{i.Piece}/{i.Variant}/{i.Roll}/{i.Flat}/{i.Join}/{i.W}/{i.Hgt}/{i.Depth}/{i.Wrap}/{i.Zone}/{i.U % 8}/{lod}";
                        if (!done.Add(key)) continue;
                        buf.Clear(); KitMeshes.Append(buf, i, lod, white, white);
                        var al = GlowAlphas(buf);
                        Assert.Greater(al.Count, 0, $"seed {seed} {p.Id} lod {lod}: draws on the glow material");
                        foreach (byte a in al)
                        {
                            if (p.Glow) { Assert.AreEqual(Hardlight.Runtime.Feel.HlLook.KitAlwaysLit, a, p.Id + ": the furnace band is always lit"); bands++; continue; }
                            Assert.Less(a, Hardlight.Runtime.Feel.HlLook.KitAlwaysLit, $"seed {seed} {p.Id}: a scheduled pane is never 255");
                            Assert.AreEqual(Hardlight.Runtime.Feel.HlLook.KitRollAlpha(i.Roll), a, $"seed {seed} {p.Id}: its roll");
                            if (p.NorthLight)
                            {
                                north++;
                                Assert.AreEqual(0f, Hardlight.Runtime.Feel.HlLook.KitWindowOn(a, 0f), $"seed {seed}: a north light is dark glass by day");
                                Assert.AreEqual(1f, Hardlight.Runtime.Feel.HlLook.KitWindowOn(a, 1f), $"seed {seed}: and WinWarm at night");
                            }
                            else panes++;
                        }
                    }
                }
            Assert.Greater(panes, 0, "window panes"); Assert.Greater(bands, 0, "furnace bands"); Assert.Greater(north, 0, "north lights");
        }

        [Test]
        public void AboutOneWindowBayInSixIsLit_AndTheFurnaceBandsAreNot_Counted_Seeds1To60()
        {
            long windows = 0, lit = 0; int bandsLit = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    if (KitCatalog.Pieces[i.Piece].Window) { windows++; if (i.Lit) lit++; }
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
                int pick = plan.Instances.FindIndex(i => i.Zone == KitZone.Middle && i.Piece == KitCatalog.BayBlank && i.Kind == KitBuilding.Hall);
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
                bool hadAsset = dv.FoundryKitAtlasAsset;
                var asset = hadAsset ? HlMeshRefs.Texture(KitMeshes.AtlasName) : null;
                if (hadAsset) Assert.IsTrue(asset != null, "the kit drew with the atlas asset");
                dv.ReleaseFoundryKit();
                foreach (var o in live) Assert.IsTrue(o == null, "still alive: " + o);
                if (hadAsset) Assert.IsTrue(asset != null, "the atlas asset is not the kit's to destroy: it survives the release");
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
                    // rule 2: D is flat on a face, thin or overhead; nothing D stands free on the ground or a roof. A roof deck is a skin on the
                    // roof (Hgt 0, its relief a skin); the canopy is overhead (4 m up or more) and its posts are thin
                    if (i.Face == KitPlan.Roof) { Assert.AreEqual(KitShape.Run, p.Shape, at + ": only the roof deck is a dressing piece on a roof"); Assert.AreEqual(0, i.Hgt, at + ": the deck is flat"); continue; }
                    if (i.Piece == KitCatalog.Canopy && !House(i)) Assert.GreaterOrEqual(i.Y, 4, at + ": the canopy is overhead");
                    else if (i.Piece == KitCatalog.Canopy) { Assert.LessOrEqual(i.Hgt, 1, at + ": a shop awning is thin"); Assert.AreEqual(KitCatalog.HouseBase, i.Y + i.Hgt, at + ": a shop awning ends at the 4 m base top (s13 canopy: at base top)"); }
                    else if (i.Piece == KitCatalog.FireEscape) Assert.AreEqual(KitCatalog.HouseFloor, i.Hgt, at + ": a fire escape floor is one storey of thin grating");
                    else Assert.LessOrEqual(p.Relief, i.Piece == KitCatalog.CanopyPost ? KitCatalog.CanopyOut : KitCatalog.MaxRelief, at);
                    if (!p.Clutter) continue;
                    pipes++;
                    if (i.Piece == KitCatalog.Canopy) Assert.AreEqual(KitCatalog.Bay, i.W, at);
                    else if (i.Piece == KitCatalog.WallAc) { Assert.AreEqual(1, i.W, at + ": an AC unit is small"); Assert.AreEqual(1, i.Hgt, at); }
                    else if (i.Piece == KitCatalog.FireEscape) Assert.AreEqual(KitCatalog.Bay, i.W, at);
                    else if (i.Variant == KitPlan.VDown || i.Piece == KitCatalog.CanopyPost) Assert.AreEqual(1, i.W, at + ": a downpipe, stack or post is thin");
                    else Assert.AreEqual(1, i.Hgt, at + ": a run is thin");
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
                    if (p.Shape == KitShape.Run)
                    {
                        // the roof deck: flat (Hgt 0, a skin), on the hall and shed roofs only, the shed's whole roof (it stays flat: branch A's roof edge)
                        Assert.IsTrue(i.Kind == KitBuilding.Hall || i.Kind == KitBuilding.Shed || House(i), at + ": decks on hall, shed and housing roofs");
                        if (House(i)) Assert.AreEqual(KitPlan.VDeck, i.Variant, at + ": a housing roof is all deck (no walk ring)");
                        Assert.AreEqual(0, i.Hgt, at + ": a deck is flat"); Assert.AreEqual(b.Height, i.Y, at);
                        Assert.IsTrue(i.Variant == KitPlan.VDeck || i.Variant == KitPlan.VWalk, at);
                        continue;
                    }
                    Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": only hall roofs carry teeth (the shed's roof is branch A's flat roof edge)");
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

        [Test]
        public void K12_HallAndShedRoofsAreTheRustRoofTexture_EveryRoofCellUnderACapSlopeOrDeck_TheWalkRingReadsOverIt_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                for (int bi = 0; bi < plan.Buildings.Count; bi++)
                {
                    var b = plan.Buildings[bi]; if (b.Kind != KitBuilding.Hall && b.Kind != KitBuilding.Shed) continue;
                    if (b.Mid == 0 && b.Top == 0) continue;
                    var cover = new int[b.Rect.W * b.Rect.D]; int decks = 0, rust = 0, walk = 0;
                    foreach (var i in plan.Instances)
                    {
                        if (i.Building != bi || i.Face != KitPlan.Roof) continue;
                        if (Piece(i).Shape == KitShape.Run) { decks++; if (i.Variant == KitPlan.VDeck) rust++; else walk++; }
                        for (int z = i.Z; z < i.Z + i.Depth; z++) for (int x = i.X; x < i.X + i.W; x++) if (b.Rect.Contains(x, z)) cover[(z - b.Rect.Z0) * b.Rect.W + (x - b.Rect.X0)]++;
                    }
                    int bare = 0; foreach (int c in cover) if (c == 0) bare++;
                    string at = $"seed {seed} building {bi} ({b.Kind}, {b.Rect.W} x {b.Rect.D})";
                    // a cell no tooth cap, slope or deck covers is the voxel roof's flat Slate fill: a few may stay bare where the roof was not whole
                    Assert.LessOrEqual(bare, b.Rect.W * b.Rect.D / 20, at + $": {bare} roof cells left as a flat fill");
                    if (b.Kind == KitBuilding.Shed) { Assert.Greater(rust, 0, at + ": the shed's roof is the Rust texture inside its ring"); Assert.Greater(walk, 0, at + ": and the walk ring"); }
                }
            }
            // the mesh: a deck, a tooth cap and a slope draw the roof strip with U running along the roof (a texture, panel to panel, not one fill)
            float[] strips = { 0.10f, 0.20f, 0.30f, 0.40f, 0.50f, 0.60f, 0.70f, 0.80f, 0.05f, 0.09f };
            KitMeshes.SetStrips(strips); bool old = KitMeshes.UseGlb; KitMeshes.UseGlb = false;
            try
            {
                var buf = new KitBuffer(); var rustC = new Color32(150, 60, 40, 255); var walkC = new Color32(60, 70, 90, 255);
                var deck = new KitInstance { Piece = KitCatalog.Parapet, Face = KitPlan.Roof, Zone = KitZone.Roof, W = 8, Depth = 8, Y = 20, X = 100, Z = 100, Variant = KitPlan.VDeck, Tone = 1 };
                var ring = deck; ring.Variant = KitPlan.VWalk;
                var cap = Sample(KitCatalog.SawtoothRoofSegment, 0); var slope = cap; slope.Variant = KitPlan.VSlope;
                foreach (var it in new[] { deck, cap, slope })
                    for (int lod = 0; lod < 2; lod++)
                    {
                        buf.Clear(); KitMeshes.Append(buf, it, lod, rustC, walkC);
                        float uMin = float.MaxValue, uMax = float.MinValue; int onRoof = 0;
                        for (int v = 0; v < buf.V.Count; v++)
                        {
                            if (buf.C[v].r != rustC.r || buf.C[v].g != rustC.g) continue;
                            if (buf.Uv[v].y < 0.05f - 1e-4f || buf.Uv[v].y > 0.09f + 1e-4f) continue;
                            onRoof++; uMin = Mathf.Min(uMin, buf.Uv[v].x); uMax = Mathf.Max(uMax, buf.Uv[v].x);
                        }
                        Assert.Greater(onRoof, 0, $"piece {it.Piece} variant {it.Variant} lod {lod}: Rust faces on the roof strip");
                        Assert.GreaterOrEqual(uMax - uMin, 0.99f, $"piece {it.Piece} variant {it.Variant} lod {lod}: U runs a 4 m tile or more along the roof");
                    }
                buf.Clear(); KitMeshes.Append(buf, ring, 0, rustC, walkC);
                foreach (var c in buf.C) Assert.AreEqual(walkC, c, "the walk ring is the walk colour");
                foreach (var uv in buf.Uv) Assert.That(uv.y, Is.InRange(0.10f, 0.20f), "the walk ring is the clean panel strip");
            }
            finally { KitMeshes.SetStrips(null); KitMeshes.UseGlb = old; }
        }

        // ---- K13: colour roles

        [Test]
        public void K13_GovRedOnlyOnStatePieces_WarmGlowOnlyOnBandsWindowsAndNorthLights_NoNeonOrTag_Seeds1To60()
        {
            // every instance of every seed: what glows depends only on the piece, its variant, size and flags, so each shape is merged once
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255); var glows = new Dictionary<string, bool>(); int checkedN = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    var p = Piece(i); string at = $"seed {seed} {p.Id} ({i.Kind})";
                    if (i.Mass == Ink.AwnRed || i.Trim == Ink.AwnRed) Assert.AreEqual(KitSet.St, i.Set, at + ": GovRed only on State pieces");
                    foreach (byte c in new[] { i.Mass, i.Trim }) Assert.IsFalse(Ink.Glows(c) || c == Ink.NeonPink || c == Ink.NeonCyan || c == Ink.Holo || c == Ink.Magenta, at + ": no glow, neon or crew colour as a mass or trim");
                    for (int lod = 0; lod < 2; lod++)
                    {
                        string key = $"{i.Piece}/{i.Variant}/{i.W}/{i.Hgt}/{i.Depth}/{i.Face == KitPlan.Roof}/{i.Wrap}/{i.Join}/{i.Lit}/{i.Flat}/{i.Zone}/{i.U % 8}/{lod}";
                        string skey = key + "/" + i.Set;
                        if (!glows.TryGetValue(skey, out bool g)) { buf.Clear(); KitMeshes.Append(buf, i, lod, white, white); glows[skey] = g = buf.Scheduled + buf.Neon > 0; }
                        // rule 5 (kr0, 2026-11-20): WinWarm on furnace bands, windows and sawtooth north lights only
                        if (g) Assert.IsTrue(i.Piece == KitCatalog.BayFurnaceBand || p.Window || (i.Piece == KitCatalog.SawtoothRoofSegment && p.NorthLight), at + $": glows at LOD{lod} but is neither a furnace band, a window nor a north light");
                        if (i.Piece == KitCatalog.SawtoothRoofSegment && i.Variant == KitPlan.VCap) Assert.IsTrue(g, at + ": the north light draws on the glow material (its schedule)");
                        checkedN++;
                    }
                }
            Assert.Greater(checkedN, Seeds * 1000, "every instance of every seed at both LODs");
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
            var ms = System.Text.RegularExpressions.Regex.Matches(json, "\"([a-z0-9-]+)\"\\s*:\\s*\\{(.*?)\"bounds0\"\\s*:\\s*\\[\\s*\\[[^\\]]*\\]\\s*,\\s*\\[([^\\]]*)\\]", System.Text.RegularExpressions.RegexOptions.Singleline);
            for (int i = 0; i < ms.Count; i++)
            {
                var m = ms[i];
                // the piece's whole block, up to the next piece (a landmark row writes tri1 and tri2 after bounds0)
                string block = json.Substring(m.Index, (i + 1 < ms.Count ? ms[i + 1].Index : json.Length) - m.Index);
                float F(string key) { var k = System.Text.RegularExpressions.Regex.Match(block, "\"" + key + "\"\\s*:\\s*([0-9.]+)"); return k.Success ? float.Parse(k.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : -1f; }
                var hi = m.Groups[3].Value.Split(',');
                o[m.Groups[1].Value] = new[] { F("tri0"), F("tri1"), F("relief"), float.Parse(hi[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(hi[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(hi[2], System.Globalization.CultureInfo.InvariantCulture), F("tri2"), block.Contains("\"landmark\"") ? 1f : 0f };
            }
            // Slices E, F2 and G keep their rows in the set's own blender/<set>/<set>-pieces.json (pipes, conveyor, cranes, works, ground, props):
            // read their top-level rows too (nested objects in those rows, so by brace depth, not the regex above). No relief there: 0.
            var blender = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PiecesJson), "blender");
            if (System.IO.Directory.Exists(blender))
                foreach (var f in System.IO.Directory.GetFiles(blender, "*-pieces.json", System.IO.SearchOption.AllDirectories))
                    foreach (var (id, block) in TopRows(System.IO.File.ReadAllText(f)))
                    {
                        if (o.ContainsKey(id)) continue;
                        var b0 = System.Text.RegularExpressions.Regex.Match(block, "\"bounds0\"\\s*:\\s*\\[\\s*\\[([^\\]]*)\\]\\s*,\\s*\\[([^\\]]*)\\]");
                        if (!b0.Success) continue;
                        float F(string key) { var k = System.Text.RegularExpressions.Regex.Match(block, "\"" + key + "\"\\s*:\\s*([0-9.]+)"); return k.Success ? float.Parse(k.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : -1f; }
                        float P(string v) => float.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                        var lo = b0.Groups[1].Value.Split(','); var hi = b0.Groups[2].Value.Split(',');
                        // a set piece pivots where its row says (footprint centre, mount, pipe axis), not on a wall's corner: [3..5] its size, [8..10] its low corner (reported, not checked)
                        o[id] = new[] { F("tri0"), F("tri1"), 0f, P(hi[0]) - P(lo[0]), P(hi[1]) - P(lo[1]), P(hi[2]) - P(lo[2]), F("tri2"), 0f, P(lo[0]), P(lo[1]), P(lo[2]) };
                    }
            return o;
        }

        // The top-level "id": { ... } rows of a JSON object, each with its whole block (strings skipped when counting braces).
        static IEnumerable<(string id, string block)> TopRows(string json)
        {
            int depth = 0, start = -1; string id = null; bool str = false;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (str) { if (c == '\\') i++; else if (c == '"') str = false; continue; }
                if (c == '"')
                {
                    if (depth == 1)
                    {
                        int e = json.IndexOf('"', i + 1); int j = e + 1;
                        while (j < json.Length && char.IsWhiteSpace(json[j])) j++;
                        if (j < json.Length && json[j] == ':') { j++; while (j < json.Length && char.IsWhiteSpace(json[j])) j++; if (j < json.Length && json[j] == '{') { id = json.Substring(i + 1, e - i - 1); start = j; i = j; depth = 2; continue; } }
                    }
                    str = true; continue;
                }
                if (c == '{') depth++;
                else if (c == '}') { depth--; if (depth == 1 && start >= 0) { yield return (id, json.Substring(start, i - start + 1)); start = -1; } }
            }
        }

        [Test]
        public void EveryBlenderPieceReachesTheRuntime_Readable_InItsFrame_WithPiecesJsonsTriangles()
        {
            Assert.IsTrue(System.IO.Directory.Exists(KitDir), "the committed Blender pieces in Art/Meshes/FoundryKit");
            KitMeshes.ResetSources();
            var pieces = ReadPieces();
            Assert.Greater(pieces.Count, 0, "art/hardlight/kit/foundry/pieces.json");
            int seen = 0;
            foreach (var path in System.IO.Directory.GetFiles(KitDir, "kit-f-*-lod*.glb", System.IO.SearchOption.AllDirectories))   // the set and Pack/ (round 3)
            {
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                int lod = file[file.Length - 1] - '0'; string name = file.Substring(KitMeshes.Prefix.Length, file.Length - KitMeshes.Prefix.Length - 5);
                Assert.IsTrue(HlMeshRefs.TryGet(file, out var mesh, out _), file + " in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
                Assert.IsTrue(mesh.isReadable, file + " stays readable for the merge");
                Assert.IsTrue(pieces.TryGetValue(name, out var row), name + " in pieces.json");
                Assert.AreEqual((int)row[lod == 2 ? 6 : lod], KitMeshes.GlbTriangles(name, lod), file + ": the triangles pieces.json measured");
                if (row.Length > 8) { }   // a set piece (slices E, F2, G; blender/<set>/<set>-pieces.json): its bounds are in its mount frame (footprint centre, crane mount, pipe axis), not the wall fold's; its frame is the set's own tests'
                else if (lod == 0)
                {
                    // the frame survives the import: +x along, +y up, +z out, from the pivot (bounds0's high corner)
                    var size = KitMeshes.GlbSize(name, 0); var low = KitMeshes.GlbLow(name, 0);
                    Assert.AreEqual(row[3], size.x, 0.02f, file + ": x"); Assert.AreEqual(row[4], size.y, 0.02f, file + ": y"); Assert.AreEqual(row[5], size.z, 0.02f, file + ": z");
                    // the fixed fold (x always, z never) lands every piece on +x (a wrap or a pipe's bracket within its relief) and +z
                    // a landmark (slice 3, kind landmark) pivots at its footprint's lower-left on the ground: nothing below x 0 or z 0; a wall piece may wrap within its relief
                    float lowX = row[7] > 0.5f ? 0f : row[2];
                    Assert.GreaterOrEqual(low.x, -lowX - 0.02f, file + ": low x after the fold"); Assert.GreaterOrEqual(low.z, -0.02f, file + ": low z (nothing behind the wall)");
                }
                seen++;
            }
            Assert.Greater(seen, 20, "the set's GLBs");
            Assert.IsNotNull(HlMeshRefs.Texture(KitMeshes.AtlasName), "the trim atlas in HlMeshRefs");
            var strips = HlMeshRefs.Instance.foundryKitStrips;
            Assert.AreEqual(10, strips.Length, "the strip table from trim_layout.json: panel, trim, glazing, roller and the r3 roof");
            for (int k = 0; k < 5; k++) Assert.That(strips[2 * k], Is.LessThan(strips[2 * k + 1]).And.InRange(0f, 1f));
            Assert.AreEqual(1f - (1920f - 4f) / 2048f, strips[8], 1e-4f, "the roof strip (rows 1664 to 1920)"); Assert.AreEqual(1f - (1664f + 4f) / 2048f, strips[9], 1e-4f);
        }

        [Test]
        public void ThePlanDrawsFromTheBlenderPieces_AndEachHoldsItsCatalogueBudgetAndRelief()
        {
            Assert.IsTrue(System.IO.Directory.Exists(KitDir), "the committed Blender pieces in Art/Meshes/FoundryKit");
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
        public void LookKit_IsASwitch_OnByDefault_LookNewTurnsItOn_LookOldOff()
        {
            bool old = LookProfile.Kit;
            try
            {
                CollectionAssert.Contains(LookProfile.Names, "kit");
                LookProfile.SetAll(true); Assert.IsTrue(LookProfile.Kit, "look new"); Assert.IsTrue(LookProfile.Get("kit"));
                LookProfile.Set("kit", false); Assert.IsFalse(LookProfile.Kit);
                int n = 0; Action h = () => n++; LookProfile.Changed += h;
                try
                {
                    LookProfile.Set("kit", true); Assert.IsTrue(LookProfile.Kit); Assert.AreEqual(1, n, "raises Changed"); StringAssert.Contains("kit on", LookProfile.Describe());
                    LookProfile.Set("kit", true); Assert.AreEqual(1, n, "a repeat rebuilds nothing");
                    LookProfile.SetAll(false); Assert.IsFalse(LookProfile.Kit, "look old turns it off"); Assert.AreEqual(2, n);
                    LookProfile.SetAll(true); Assert.IsTrue(LookProfile.Kit, "look new turns it on");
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
            bool lmOld = DistrictView.LandmarksOn; DistrictView.LandmarksOn = false;   // skin mode only: the landmarks (replace mode) have their own tests
            DistrictView off = null, on = null;
            try { off = View(d, false); on = View(d, true); } finally { DistrictView.LandmarksOn = lmOld; }
            try
            {
                Assert.IsFalse(off.FoundryKitMounted); Assert.AreEqual(0, off.FoundryKitLive); Assert.AreEqual(0, off.FoundryKitRenderers); Assert.AreEqual(0, off.FoundryKitMaterials);
                Assert.IsNull(off.transform.Find("foundry kit"), "no kit object when the switch is off");
                Assert.IsTrue(on.FoundryKitMounted); Assert.IsNotNull(on.transform.Find("foundry kit"));
                Assert.AreEqual(on.FoundryKitPlaced, on.FoundryKitLive, "on a whole district every planned skin stands");
                Assert.AreEqual(off.Triangles, on.Triangles, "skin mode: no column is remeshed");
                Assert.AreEqual(grid, d.Grid.Hash(), "the grid is not written"); Assert.AreEqual(chunks, d.Hash());
                // counts: one renderer a chunk; three materials, by makeup (budget ruling 2026-11-21): one per set built (F on its atlas, H on
                // the H atlas) and one glow (vertex hue, F's atlas); the row's other three stay for St, I and the tag decal
                Assert.AreEqual(KitCatalog.KitMaterials, on.FoundryKitMaterials); Assert.AreEqual(KitBuffer.Slots, on.FoundryKitMaterials);
                Assert.GreaterOrEqual(KitCatalog.MaxMaterials - on.FoundryKitMaterials, 3, "St, I and the tag decal keep a material each");
                AssertKitMaterialMakeup(on);
                Assert.AreEqual(on.FoundryKitChunks, on.FoundryKitRenderers, "LOD1 on every chunk before a camera is known");
                // every chunk at once (no camera, no ring) within the desktop row; the web ring's count is TheKitHoldsTheDesktopAndWebCounts'
                Assert.LessOrEqual(on.FoundryKitRenderers, KitCatalog.RenderersDesktop);
                Assert.Greater(on.FoundryKitTriangles1, 0); Assert.AreEqual(0, on.FoundryKitTriangles0, "no LOD0 until a chunk is in its ring");
                var kitRoot = on.transform.Find("foundry kit");
                foreach (var mr in kitRoot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, mr.shadowCastingMode, "skins cast no shadow");
                    Assert.LessOrEqual(mr.sharedMaterials.Length, KitBuffer.Slots);
                    Assert.IsNull(mr.GetComponent<Collider>(), "a skin has no collider");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(off.gameObject); UnityEngine.Object.DestroyImmediate(on.gameObject); }
        }

        // The kit's materials by makeup: set F and set H (each its own atlas, no glow from the vertex) and one glow (F's atlas, emission from
        // the vertex colour times a grey gain, the night schedule on).
        static void AssertKitMaterialMakeup(DistrictView dv)
        {
            var f = dv.FoundryKitMaterial(KitBuffer.SetF); var g = dv.FoundryKitMaterial(KitBuffer.GlowF); var h = dv.FoundryKitMaterial(KitBuffer.SetH);
            Assert.IsNotNull(f); Assert.IsNotNull(g); Assert.IsNotNull(h);
            Assert.AreNotSame(f, h); Assert.AreNotSame(f, g); Assert.AreNotSame(g, h);
            int glows = 0;
            for (int k = 0; k < dv.FoundryKitMaterials; k++) if (dv.FoundryKitMaterial(k).GetFloat("_EmissionFromVertex") > 0.5f) glows++;
            Assert.AreEqual(1, glows, "exactly one glow material");
            Assert.AreEqual(1f, g.GetFloat("_EmissionFromVertex")); Assert.AreEqual(1f, g.GetFloat("_KitWin")); Assert.AreEqual(1f, g.GetFloat("_UseVertexColor"));
            var e = g.GetVector("_EmissionColor");
            Assert.AreEqual(KitMeshes.GlowGain, e.x, 1e-4f, "the gain, raw"); Assert.AreEqual(e.x, e.y, 1e-5f); Assert.AreEqual(e.x, e.z, 1e-5f);
            var bc = g.GetColor("_BaseColor"); Assert.AreEqual(1f, bc.r, 1e-3f); Assert.AreEqual(1f, bc.g, 1e-3f); Assert.AreEqual(1f, bc.b, 1e-3f);
            Assert.AreSame(f.GetTexture("_BaseMap"), g.GetTexture("_BaseMap"), "the glow binds set F's atlas");
            foreach (var m in new[] { f, h }) { Assert.AreEqual(0f, m.GetFloat("_EmissionFromVertex"), m.name + ": a set material"); Assert.AreEqual(0f, m.GetFloat("_KitWin"), m.name); }
            if (dv.FoundryKitAtlasHAsset) Assert.AreNotSame(f.GetTexture("_BaseMap"), h.GetTexture("_BaseMap"), "set H on its own atlas");
        }

        [Test]
        public void TheGlowMaterialRunsTheNightSchedule_AndTheHallWallsDrawTheFoundryFacade_OnlyWhileTheKitStands()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var off = View(d, false); var on = View(d, true);
            try
            {
                Assert.AreEqual(1f, on.FoundryKitGlowMaterial.GetFloat("_KitWin"), "_KitWin 1 on the glow material (the panes carry their roll in alpha)");
                Assert.AreEqual(0f, on.FoundryKitSetMaterial.GetFloat("_KitWin"), "the set material has no schedule");
                // the bands the halls stand in draw HlFacade kind 6 on their Slate walls with the kit on; with it off, today's kind
                var bands = new HashSet<Band>();
                foreach (var b in on.FoundryKitPlan.Buildings) if (b.Kind == KitBuilding.Hall) for (int x = b.Rect.X0; x < b.Rect.X1; x++) bands.Add(BuildingKinds.BandOf(d.Level, x));
                Assert.Greater(bands.Count, 0);
                foreach (var band in bands)
                {
                    Assert.AreEqual(DistrictView.FacadeKindFoundryHall, on.FacadeKindNow(band, Ink.Slate), band + ": kind 6 on the hall walls");
                    Assert.AreEqual(DistrictView.FacadeKindOf(band, Ink.Slate), off.FacadeKindNow(band, Ink.Slate), band + ": kit off is today's facade");
                    Assert.AreNotEqual(DistrictView.FacadeKindFoundryHall, on.FacadeKindNow(band, Ink.Rust), band + ": only the Slate wall material");
                }
                on.ReleaseFoundryKit();
                foreach (var band in bands) Assert.AreEqual(DistrictView.FacadeKindOf(band, Ink.Slate), on.FacadeKindNow(band, Ink.Slate), band + ": unmounting restores the kind");
            }
            finally { UnityEngine.Object.DestroyImmediate(off.gameObject); UnityEngine.Object.DestroyImmediate(on.gameObject); }
        }

        [Test]
        public void LookLineWeight_WritesHlLooksWorldLineWeight_Clamped_DefaultOne_LookOldAndNewResetIt()
        {
            float old = Hardlight.Runtime.Feel.HlLook.WorldLineWeight;
            try
            {
                LookProfile.SetLineWeight("0.3"); LookProfile.SetAll(true);
                Assert.AreEqual(1f, LookProfile.LineWeight, "look new: the default, 1 (tech-artist slice 2b look review)");
                LookProfile.SetLineWeight("0.3"); LookProfile.SetAll(false);
                Assert.AreEqual(0f, LookProfile.LineWeight, "look old: the even line");
                LookProfile.SetAll(true);
                LookProfile.SetLineWeight("0.6"); Assert.AreEqual(0.6f, Hardlight.Runtime.Feel.HlLook.WorldLineWeight, 1e-5f);
                StringAssert.Contains("lineweight 0.6", LookProfile.Describe());
                LookProfile.SetLineWeight("3"); Assert.AreEqual(1f, Hardlight.Runtime.Feel.HlLook.WorldLineWeight);
                LookProfile.SetLineWeight("-1"); Assert.AreEqual(0f, Hardlight.Runtime.Feel.HlLook.WorldLineWeight);
                Assert.Throws<ArgumentException>(() => LookProfile.SetLineWeight("thick"));
            }
            finally { Hardlight.Runtime.Feel.HlLook.WorldLineWeight = old; }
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
        // ---- round 2: the plan per level, from the undamaged grid (review must-fix 1)

        // A wall chunk the plan's first middle bay sits on.
        static int WallChunk(District d, KitPlanResult plan)
        {
            int pick = plan.Instances.FindIndex(i => i.Zone == KitZone.Middle && i.Kind == KitBuilding.Hall && i.Piece == KitCatalog.BayBlank);
            Assert.GreaterOrEqual(pick, 0);
            int id = d.ChunkOf[plan.Instances[pick].Cells[0]];
            Assert.Greater(id, District.GroundId, "a wall block owns it");
            return id;
        }

        [Test]
        public void ThePlanIsKeyedOnTheLevel_ABreakNeverReachesIt_AndARestartOfTheSameSeedGivesThePristinePlan()
        {
            KitCover.Forget();
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var a = View(d, true); DistrictView b = null, c = null, e = null;
            try
            {
                var plan = a.FoundryKitPlan; ulong pristine = plan.Hash();
                d.Break(d.Chunks[WallChunk(d, plan)]);
                Assert.Greater(d.Broken, 0);
                // the same level mounted again (a view rebuilt mid-raid): the plan it had, not one read off the broken grid
                b = View(d, true);
                Assert.AreSame(plan, b.FoundryKitPlan, "one plan per level"); Assert.AreEqual(pristine, b.FoundryKitPlan.Hash());
                Assert.Less(b.FoundryKitLive, b.FoundryKitPlaced, "the broken chunk's skins stay off");
                // a restart: a new district of the same seed is a new level with a fresh, whole plan
                var d2 = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
                c = View(d2, true);
                Assert.AreNotSame(plan, c.FoundryKitPlan, "a new level gets its own plan");
                Assert.AreEqual(pristine, c.FoundryKitPlan.Hash(), "the restart's plan is the pristine one");
                Assert.AreEqual(c.FoundryKitPlaced, c.FoundryKitLive);
                // a district that lost a chunk before its first mount (`look kit on` after a break) keeps the voxel look
                var d3 = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
                d3.Break(d3.Chunks[WallChunk(d3, c.FoundryKitPlan)]);
                e = View(d3, true);
                Assert.IsFalse(e.FoundryKitMounted, "no plan from a damaged grid");
                Assert.IsNull(KitCover.PlanFor(d3));
            }
            finally
            {
                foreach (var v in new[] { a, b, c, e }) if (v != null) UnityEngine.Object.DestroyImmediate(v.gameObject);
            }
        }

        [Test]
        public void K10_ASameSeedRestartAtAnotherAlert_GuardsThatAlertsStrikeSupports()
        {
            KitCover.Forget();
            var d2 = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt, 2);
            var d5 = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt, 5);
            var v2 = View(d2, true); var v5 = View(d5, true);
            try
            {
                var f5 = d5.Level.Foundry; var plan = v5.FoundryKitPlan;
                var g5 = KitPlan.GuardCells(f5.Profile, f5.Mission);
                // alert 5 wants a fourth Strike site (the profile has three anchors today, so the supports match; the plan still reads its own alert's)
                Assert.Greater(f5.Mission.SitesWanted, d2.Level.Foundry.Mission.SitesWanted, "alert 5 wants more Strike sites than alert 2");
                Assert.AreNotSame(v2.FoundryKitPlan, plan, "each alert's level has its own plan");
                foreach (var site in f5.Mission.Strike)
                    if (site.Support != null && site.Support.Length >= 3) Assert.IsTrue(plan.Guarded(site.Support[0], site.Support[2]), $"the alert-5 support at {site.Support[0]},{site.Support[2]} is guarded");
                CollectionAssert.AreEqual(g5, plan.Guard, "the alert-5 district's plan guards alert 5's cells");
                int under = 0;
                foreach (var i in plan.Instances)
                {
                    if (i.Face == KitPlan.Roof || i.Flat || i.Y >= KitCatalog.ClearUnder) continue;
                    var b = plan.Buildings[i.Building];
                    KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out _);
                    int u0 = i.U - ((i.Wrap & 1) != 0 ? 1 : 0), u1 = i.U + i.W + ((i.Wrap & 2) != 0 ? 1 : 0);
                    for (int u = u0; u < u1; u++)
                    {
                        KitPlan.Cell(ox, oz, i.Face, u, true, out int x, out int z);
                        Assert.IsFalse(x >= 0 && z >= 0 && x < plan.L && z < plan.D && g5[z * plan.L + x], $"{Piece(i).Id} at y {i.Y} hangs over the alert-5 guarded cell {x},{z}");
                    }
                    under++;
                }
                Assert.Greater(under, 0);
            }
            finally { UnityEngine.Object.DestroyImmediate(v2.gameObject); UnityEngine.Object.DestroyImmediate(v5.gameObject); }
        }

        // ---- round 2: neon and the street dressing stay in front of the skins

        [Test]
        public void NoSkinCoversANeonCell()
        {
            var f = FoundryGen.Generate(ViewSeed); var g = f.Level.Grid;
            var plan = KitPlan.Build(f, ViewSeed);
            int pick = plan.Instances.FindIndex(i => i.Zone == KitZone.Middle && i.Kind == KitBuilding.Hall && i.Piece == KitCatalog.BayBlank);
            var it = plan.Instances[pick];
            KitPlan.FaceOrigin(plan.Buildings[it.Building].Rect, it.Face, out int ox, out int oz, out _);
            KitPlan.Cell(ox, oz, it.Face, it.U + 1, false, out int nx, out int nz);
            int ny = 1 + it.Y + 1, neon = g.Index(nx, ny, nz);
            g.Cells[neon] = Ink.NeonPink;
            var again = KitPlan.Build(f, ViewSeed);
            foreach (var i in again.Instances)
            {
                if (i.Face == KitPlan.Roof) continue;
                KitPlan.FaceOrigin(again.Buildings[i.Building].Rect, i.Face, out int fx, out int fz, out _);
                for (int du = 0; du < i.W; du++)
                {
                    KitPlan.Cell(fx, fz, i.Face, i.U + du, false, out int x, out int z);
                    if (x == nx && z == nz) Assert.IsFalse(ny >= 1 + i.Y && ny < 1 + i.Y + i.Hgt, $"{Piece(i).Id} covers the neon cell");
                }
            }
            Assert.Greater(again.Skipped, plan.Skipped, "the neon bay was left bare");
            Assert.IsTrue(KitPlan.Neon(Ink.NeonCyan) && !KitPlan.Neon(Ink.WinWarm) && !KitPlan.Neon(Ink.Slate));
        }

        [Test]
        public void WithTheKitOn_WallDressingStandsInFrontOfTheSkinBehindIt()
        {
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var plan = KitCover.PlanFor(d);
            Assert.IsNotNull(plan);
            var items = HlDressing.Place(d, ViewSeed); var before = new List<HlDressing.Item>(items);
            var push = new float[items.Count]; for (int k = 0; k < items.Count; k++) push[k] = KitCover.PushOf(plan, items[k]);
            int moved = KitCover.Push(plan, items), buried = 0;
            Assert.Greater(moved, 0, "some signs, shutters or trims hang on skinned walls");
            for (int k = 0; k < items.Count; k++)
            {
                var a = before[k]; var b = items[k];
                if (push[k] <= 0f) { Assert.AreEqual(a.Pos, b.Pos, "an item on a bare wall stays"); continue; }
                Assert.AreNotEqual(HlDressing.Kind.Cable, b.Kind, "cables stay");
                var n = new Vector3(b.Dir == 0 ? 1 : b.Dir == 1 ? -1 : 0, 0, b.Dir == 2 ? 1 : b.Dir == 3 ? -1 : 0);
                float plane = b.Dir == 0 ? b.Cx + 1 : b.Dir == 1 ? -b.Cx : b.Dir == 2 ? b.Cz + 1 : -b.Cz;
                float off0 = Vector3.Dot(a.Pos, n) - plane, off1 = Vector3.Dot(b.Pos, n) - plane, relief = push[k] - KitCatalog.Skin;
                if (off0 + a.Size.z * 0.5f < relief) buried++;
                Assert.AreEqual(off0 + push[k], off1, 1e-3f, "pushed out along its face's normal");
                Assert.Greater(off1 + b.Size.z * 0.5f, relief, $"{b.Kind} at {b.Pos}: its front stands in front of the {relief:0.00} m skin");
            }
            TestContext.WriteLine($"[kit] seed {ViewSeed}: {moved} of {items.Count} dressing items pushed past the skins, {buried} were buried before");
        }

        // ---- round 2 should-fix: the kit switch never moves the dressing or the co-op targets

        // Landmarks off here (skin mode): with them mounted the kit also drops the dressing on their columns (fix round W, item b;
        // HardlightFoundryWalkFixTests), which this push-only comparison by index cannot follow.
        static void Positions(District d, bool kit, List<Vector3> items, List<Vector3> boards)
        {
            bool old = LookProfile.Kit, lm = DistrictView.LandmarksOn; LookProfile.Kit = kit; DistrictView.LandmarksOn = false; KitCover.Forget();
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(d, ViewSeed);
                foreach (var it in dr.Items) items.Add(it.Pos);
                foreach (var b in dr.Boards) boards.Add(b.Pos);
            }
            finally { LookProfile.Kit = old; DistrictView.LandmarksOn = lm; KitCover.Forget(); UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void LookKitOff_LeavesEveryDressingItemWhereItWas()
        {
            bool old = LookProfile.Kit;
            try
            {
                var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
                LookProfile.Kit = false;   // the switch off (look old)
                var i0 = new List<Vector3>(); var b0 = new List<Vector3>(); Positions(d, false, i0, b0);
                var onI = new List<Vector3>(); var onB = new List<Vector3>(); Positions(d, true, onI, onB);   // on: some dressing is pushed out
                var i1 = new List<Vector3>(); var b1 = new List<Vector3>(); Positions(d, false, i1, b1);      // then off again
                Assert.Greater(i0.Count, 0);
                Assert.AreEqual(i0.Count, onI.Count, "the kit pushes items, it never adds or drops one");
                Assert.AreEqual(i0, i1, "look kit on then off restores every HlDressing item position");
                Assert.AreEqual(b0, b1, "and every board position");
                bool moved = false; for (int k = 0; k < i0.Count && !moved; k++) moved = i0[k] != onI[k];
                Assert.IsTrue(moved, "control: look kit on does push some item (the test would otherwise prove nothing)");
            }
            finally { LookProfile.Kit = old; }
        }

        [Test]
        public void PropagandaTargets_AreTheSameWithLookKitOnAndOff()
        {
            bool old = LookProfile.Kit; int total = 0;
            try
            {
                // the Foundry Belt (the kit's district) and the default one (which carries State boards, so the list is not empty)
                foreach (var d in new[] { new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt), new District(HlTune.Seed, new List<HlEvent>()) })
                {
                    LookProfile.Kit = false; var off = PropagandaTargets.Build(d, 4);
                    LookProfile.Kit = true; var on = PropagandaTargets.Build(d, 4);
                    Assert.AreEqual(off.Count, on.Count, "same number of targets");
                    for (int k = 0; k < off.Count; k++)
                    {
                        var a = off[k]; var b = on[k];
                        Assert.AreEqual((a.Lx, a.Ly, a.Lz, a.Hx, a.Hy, a.Hz, a.Kind, a.Cut, a.Chunk, a.Place), (b.Lx, b.Ly, b.Lz, b.Hx, b.Hy, b.Hz, b.Kind, b.Cut, b.Chunk, b.Place), $"target {k}: the co-op list does not depend on the look");
                    }
                    total += off.Count;
                }
                Assert.Greater(total, 0, "control: some targets were compared");
            }
            finally { LookProfile.Kit = old; }
        }

        // ---- round 2: LOD1 blank bays keep LOD0's trim bands

        // The trim bands a buffer draws across the whole width of a north-facing bay: front-facing trim triangles grouped by height, merged.
        static List<Vector2> Bands(KitBuffer buf, Color32 trim, float w)
        {
            var rows = new Dictionary<long, List<Vector2>>();
            for (int t = 0; t + 2 < buf.Tri.Count; t += 3)
            {
                int a = buf.Tri[t], b = buf.Tri[t + 1], c = buf.Tri[t + 2];
                if (!buf.C[a].Equals(trim) || (buf.N[a] + buf.N[b] + buf.N[c]).normalized.z < 0.9f) continue;
                float y0 = Mathf.Min(buf.V[a].y, Mathf.Min(buf.V[b].y, buf.V[c].y)), y1 = Mathf.Max(buf.V[a].y, Mathf.Max(buf.V[b].y, buf.V[c].y));
                float x0 = Mathf.Min(buf.V[a].x, Mathf.Min(buf.V[b].x, buf.V[c].x)), x1 = Mathf.Max(buf.V[a].x, Mathf.Max(buf.V[b].x, buf.V[c].x));
                if (y1 - y0 < 0.02f) continue;
                long key = (long)Mathf.Round(y0 * 100f) * 100000L + (long)Mathf.Round(y1 * 100f);
                if (!rows.TryGetValue(key, out var xs)) rows[key] = xs = new List<Vector2>();
                xs.Add(new Vector2(x0, x1));
            }
            var bands = new List<Vector2>();
            foreach (var kv in rows)
            {
                var xs = kv.Value; xs.Sort((m, n) => m.x.CompareTo(n.x));
                float cover = 0f, lo = xs[0].x, hi = xs[0].y;
                for (int i = 1; i < xs.Count; i++) { if (xs[i].x > hi) { cover += hi - lo; lo = xs[i].x; hi = xs[i].y; } else hi = Mathf.Max(hi, xs[i].y); }
                cover += hi - lo;
                if (cover >= 0.9f * w) bands.Add(new Vector2((kv.Key / 100000L) / 100f, (kv.Key % 100000L) / 100f));
            }
            bands.Sort((m, n) => m.x.CompareTo(n.x));
            var merged = new List<Vector2>();
            foreach (var b in bands)
            {
                if (merged.Count > 0 && b.x <= merged[merged.Count - 1].y + 0.05f) merged[merged.Count - 1] = new Vector2(merged[merged.Count - 1].x, Mathf.Max(merged[merged.Count - 1].y, b.y));
                else merged.Add(b);
            }
            return merged;
        }

        [Test]
        public void ALod1BlankBay_KeepsTheTrimBandsOfItsLod0_SoBeltsDoNotBreakIntoDashes()
        {
            var buf = new KitBuffer(); var mass = new Color32(200, 10, 10, 255); var trim = new Color32(10, 200, 10, 255);
            bool old = KitMeshes.UseGlb; int seen = 0, banded = 0;
            try
            {
                foreach (bool glb in new[] { true, false })
                {
                    KitMeshes.UseGlb = glb;
                    foreach (var zone in new[] { KitZone.Base, KitZone.Middle, KitZone.Top })
                        for (byte v = 0; v < 3; v++)
                            for (int u = 0; u < 8; u += 4)
                            {
                                var it = Sample(KitCatalog.BayBlank, 0); it.Zone = zone; it.Variant = v; it.U = u; it.Hgt = zone == KitZone.Base ? 8 : 4; it.Y = zone == KitZone.Base ? 0 : 8;
                                buf.Clear(); KitMeshes.Append(buf, it, 0, mass, trim); var b0 = Bands(buf, trim, it.W);
                                buf.Clear(); KitMeshes.Append(buf, it, 1, mass, trim); var b1 = Bands(buf, trim, it.W);
                                string at = $"{(glb ? "GLB" : "code-built")} {zone} variant {v} u {u}: LOD0 [{string.Join(", ", b0)}] LOD1 [{string.Join(", ", b1)}]";
                                Assert.AreEqual(b0.Count, b1.Count, at);
                                for (int k = 0; k < b0.Count; k++) { Assert.AreEqual(b0[k].x, b1[k].x, 0.15f, at); Assert.AreEqual(b0[k].y, b1[k].y, 0.15f, at); }
                                seen++; if (b0.Count > 0) banded++;
                            }
                }
            }
            finally { KitMeshes.UseGlb = old; }
            Assert.Greater(banded, 0, $"some blank bays carry a band ({banded} of {seen})");
        }

        // ---- slice 2b fix round: window runs, plated courses, north lights from above, amber glow, warm walls

        // The middle bays of every building as rows (building, face, floor), keyed by U: piece and variant, the band left out.
        static Dictionary<long, SortedDictionary<int, KitInstance>> MiddleRows(KitPlanResult plan)
        {
            var rows = new Dictionary<long, SortedDictionary<int, KitInstance>>();
            foreach (var i in plan.Instances)
            {
                if (i.Face == KitPlan.Roof || i.Zone != KitZone.Middle || Piece(i).Clutter || i.W != KitCatalog.Bay || i.Piece == KitCatalog.CornerPier || House(i)) continue;   // the halls' runs (housing: K4_Tenements...)
                long key = ((long)i.Building * 8 + i.Face) * 1024 + i.Y;
                if (!rows.TryGetValue(key, out var row)) rows[key] = row = new SortedDictionary<int, KitInstance>();
                row[i.U] = i;
            }
            return rows;
        }

        // Maximal runs of bays matching `is` in a row: (length, whether a missing slot or a band bay bounds it, i.e. the plan's run may be longer).
        static List<(int len, bool cut)> Runs(SortedDictionary<int, KitInstance> row, Func<KitInstance, bool> pick)
        {
            var o = new List<(int, bool)>(); int n = 0, last = int.MinValue; bool cut = false;
            foreach (var kv in row)
            {
                var i = kv.Value;
                bool gap = last != int.MinValue && kv.Key != last + KitCatalog.Bay;
                if (n > 0 && (gap || !pick(i))) { o.Add((n, cut || gap)); n = 0; cut = false; }
                if (pick(i)) { if (n == 0) cut = gap || (last != int.MinValue && row[last].Piece == KitCatalog.BayFurnaceBand); n++; }
                last = kv.Key;
            }
            if (n > 0) o.Add((n, cut));
            return o;
        }

        [Test]
        public void MidRuns_WindowRunsAre3To5_NeverTouch_AndCoverAboutHalfALongFace()
        {
            long win = 0, all = 0;
            var run = new int[64]; var w = new bool[64];
            for (int seed = 1; seed <= 200; seed++)
                for (int n = 1; n <= 24; n++)
                {
                    KitPlan.MidRuns(seed, seed % 7, seed % 4, n, true, true, run, w);
                    for (int i = 0; i < n; )
                    {
                        int j = i; while (j + 1 < n && run[j + 1] == run[i]) j++;
                        int len = j - i + 1;
                        for (int k = i; k <= j; k++) Assert.AreEqual(w[i], w[k], "a run is one kind");
                        if (w[i]) { Assert.That(len, Is.InRange(KitPlan.WinRunMin, KitPlan.WinRunMax), $"seed {seed} n {n}: a window run"); win += len; }
                        if (w[i] && j + 1 < n) Assert.IsFalse(w[j + 1], $"seed {seed} n {n}: two window runs never touch");
                        all += len; i = j + 1;
                    }
                }
            double share = (double)win / all;
            Assert.That(share, Is.InRange(0.4, 0.62), $"windows are about half a long face ({share:0.00})");
            KitPlan.MidRuns(5, 1, 0, 12, false, true, run, w);
            for (int i = 0; i < 12; i++) Assert.IsFalse(w[i], "no windows without the recipe's Windows (the shed)");
        }

        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void HallStreetFaces_HalfTheMiddleBaysAreWindows_InRunsOfThreeOrMore_NotSingles_Seeds1To60()
        {
            long winBays = 0, midBays = 0; int runs = 0, cut = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan;
                foreach (var kv in MiddleRows(plan))
                {
                    var any = default(KitInstance); foreach (var v in kv.Value.Values) { any = v; break; }
                    if (any.Kind != KitBuilding.Hall) continue;
                    var b = plan.Buildings[any.Building];
                    KitPlan.FaceOrigin(b.Rect, any.Face, out _, out _, out int len);
                    bool longFace = len == Math.Max(b.Rect.W, b.Rect.D);
                    foreach (var i in kv.Value.Values) if (longFace && i.Piece != KitCatalog.BayFurnaceBand) { midBays++; if (Piece(i).Window) winBays++; }
                    foreach (var r in Runs(kv.Value, i => Piece(i).Window))
                    {
                        runs++;
                        if (r.len < KitPlan.WinRunMin) { Assert.IsTrue(r.cut, $"seed {seed} building {any.Building} face {any.Face} y {any.Y}: a window run of {r.len}"); cut++; }
                    }
                }
            }
            double share = (double)winBays / midBays;
            Assert.That(share, Is.InRange(0.38, 0.65), $"{winBays} of {midBays} middle bays on hall long faces are windows ({share:0.00})");
            Assert.Greater(runs, Seeds * 10, "window runs"); Assert.LessOrEqual(cut, runs / 20, $"{cut} of {runs} runs cut short by a skipped bay");
        }

        [Test]
        public void PlatedBays_ComeInCoursesOfThreeOrMoreOnOneFloor_NeverAlone_Seeds1To60()
        {
            int runs = 0, cut = 0, plated = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var kv in MiddleRows(Of(seed).Plan))
                    foreach (var r in Runs(kv.Value, i => i.Piece == KitCatalog.BayPlated))
                    {
                        runs++; plated += r.len;
                        if (r.len < KitPlan.PlateMin) { Assert.IsTrue(r.cut, $"seed {seed} row {kv.Key}: a plated run of {r.len}"); cut++; }
                    }
            Assert.Greater(runs, Seeds, "plated courses"); Assert.LessOrEqual(cut, runs / 20 + 1, $"{cut} of {runs} courses cut short by a skipped bay");
            Assert.Greater(plated, runs * 3 - 1, "three bays a course or more");
        }

        [Test]
        public void NorthLights_ShowFromAboveAtAnyYaw_TheGlazedHeadFacesUp_AtBothLods()
        {
            // why none showed in kit-on-high-night: the only glazing was the tooth's vertical north face, a back face from the south (the
            // s2b high capture looks north) and hidden by the next slope from the north under 37 degrees; the glazed head on the cap's top
            // faces up, so a high camera sees a lit north light at every yaw
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255);
            foreach (bool glb in new[] { true, false })
            {
                bool old = KitMeshes.UseGlb; KitMeshes.UseGlb = glb;
                try
                {
                    for (int lod = 0; lod < 2; lod++)
                    {
                        buf.Clear(); KitMeshes.Append(buf, Sample(KitCatalog.SawtoothRoofSegment, 0), lod, white, white);
                        Assert.Greater(buf.Glow.Count, 0);
                        foreach (int yaw in new[] { 0, 90, 180, 270 })
                        {
                            var toEye = Quaternion.Euler(50f, yaw, 0f) * Vector3.back;   // toward a camera 50 degrees up, looking along yaw
                            float best = -1f; float up = 0f;
                            for (int t = 0; t + 2 < buf.Glow.Count; t += 3)
                            {
                                var n = buf.N[buf.Glow[t]]; best = Mathf.Max(best, Vector3.Dot(n, toEye)); up = Mathf.Max(up, n.y);
                                Assert.AreEqual(Hardlight.Runtime.Feel.HlLook.KitRollAlpha(40), buf.C[buf.Glow[t]].a, "the head carries the tooth's roll");
                            }
                            Assert.Greater(best, 0.5f, $"{(glb ? "GLB" : "code-built")} lod {lod} yaw {yaw}: a glazed face turns to a high camera");
                            Assert.Greater(up, 0.99f, "the glazed head faces straight up");
                        }
                    }
                }
                finally { KitMeshes.UseGlb = old; }
            }
            // and it is lit at night, dark glass by day (rolls 17..43)
            Assert.AreEqual(1f, Hardlight.Runtime.Feel.HlLook.KitWindowOn(Hardlight.Runtime.Feel.HlLook.KitRollAlpha(KitPlan.NorthLo + KitPlan.NorthN - 1), 1f));
            Assert.AreEqual(0f, Hardlight.Runtime.Feel.HlLook.KitWindowOn(Hardlight.Runtime.Feel.HlLook.KitRollAlpha(KitPlan.NorthLo), 0f));
        }

        [Test]
        public void TheKitGlowIsAmber_ffa940_AndTheNightGainBrightensIt()
        {
            Assert.AreEqual("FFB82A", ColorUtility.ToHtmlStringRGB(DistrictView.KitAmber));
            // reviewer round 2 should-fix 1: the glow never reads as a lamp (Sodium #ff9a2e, rule 5), by hue and by the emission it ends on
            Color.RGBToHSV(DistrictView.KitAmber, out float gh, out _, out _); Color.RGBToHSV(BoardPalette.Hex("ff9a2e"), out float sh, out _, out _);
            Assert.GreaterOrEqual(Mathf.Abs(gh - sh) * 360f, 8f, "kit glow hue at least 8 degrees off Sodium");
            Assert.Less(Mathf.Abs(gh * 360f - 38f), 12f, "and it stays amber, not yellow or peach");
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true);
            try
            {
                var glow = dv.FoundryKitGlowMaterial; Assert.IsNotNull(glow);
                // one glow material (budget ruling 2026-11-21): the amber rides in the vertex colour (KitMeshes.AmberGlow), the emission is
                // that times the material's grey gain; the albedo the vertex hue
                Assert.AreEqual(1f, glow.GetFloat("_EmissionFromVertex"));
                var a = KitMeshes.AmberGlow; float gain = glow.GetVector("_EmissionColor").x;
                var e = new Color(a.r / 255f * gain, a.g / 255f * gain, a.b / 255f * gain);
                var lin = DistrictView.KitAmber.linear;
                Assert.AreEqual(lin.r, e.r, 0.014f, "today's amber emission (gain 1, linear), within a byte step"); Assert.AreEqual(lin.g, e.g, 0.014f); Assert.AreEqual(lin.b, e.b, 0.014f);
                Assert.AreEqual(new Color32(75, 36, 2, 255), a, "the tech-artist's hand-off value");
                Assert.Greater(e.r, e.b * 2f, "the emission is amber, not cream");
                Assert.Less(Hardlight.Runtime.Feel.HlLook.KitWinNightGain, 1.35f, "the night gain is modest: the core keeps its hue through tonemap and bloom (s2c issue 1)");
                Assert.Less(e.g / e.r, 0.8f, "the emission core is not washed toward white (G over R stays low at gain 1)");
                Assert.AreEqual(1f, glow.GetFloat("_KitWin"), "the night schedule and its gain (1 to 1.8 with the window schedule) run on it");
                Assert.Greater(Hardlight.Runtime.Feel.HlLook.KitGlowGain(1f), Hardlight.Runtime.Feel.HlLook.KitGlowGain(0f));
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void WarmKitWalls_StayFarFromGovernmentRed_AndUnderTheNeonsSaturation()
        {
            Color.RGBToHSV(BoardPalette.Hex("e0283c"), out float gh, out float gs, out float gv);
            foreach (var c in new[] { DistrictView.KitWarmMass, DistrictView.KitWarmTrim })
            {
                Color.RGBToHSV(c, out float h, out float sat, out float v);
                float dh = Mathf.Abs(h - gh) * 360f; dh = Mathf.Min(dh, 360f - dh);
                Assert.GreaterOrEqual(dh, 25f, ColorUtility.ToHtmlStringRGB(c) + ": hue 25 degrees or more from government red #e0283c");
                Assert.LessOrEqual(sat, 0.55f, ColorUtility.ToHtmlStringRGB(c) + ": under the neon's saturation (BoardPalette's block rule)");
                Assert.GreaterOrEqual(gs - sat, 0.3f, "a muted mass, never the red's saturation"); Assert.GreaterOrEqual(gv - v, 0.25f, "and darker than it");
                Assert.That(h * 360f, Is.InRange(15f, 45f), "a warm rust-brown or greige");
            }
            Color.RGBToHSV(DistrictView.KitWarmMass, out _, out _, out float mv); Color.RGBToHSV(DistrictView.KitWarmTrim, out _, out _, out float tv);
            Assert.Less(tv, mv - 0.1f, "the trim is the darker partner");
        }

        [Test]
        public void LookKitWalls_WarmByDefault_SlateStaysSelectable_WarmRecoloursHallWallsOnly_RoofsStayRust_AndAFlipMergesTheKitAgain()
        {
            bool oldWarm = LookProfile.KitWarm, oldKit = LookProfile.Kit;
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true);
            try
            {
                LookProfile.SetAll(true); Assert.IsTrue(LookProfile.KitWarm, "warm is the default (look new, kr0 2026-11-20)");
                StringAssert.Contains("kitwalls warm", LookProfile.Describe());
                Assert.Throws<ArgumentException>(() => LookProfile.SetKitWalls("red"));
                LookProfile.SetKitWalls("slate"); Assert.IsFalse(LookProfile.KitWarm); StringAssert.Contains("kitwalls slate", LookProfile.Describe());
                LookProfile.Kit = true; dv.FoundryKitLookChanged();
                var plan = dv.FoundryKitPlan;
                var hall = plan.Instances.Find(i => i.Kind == KitBuilding.Hall && i.Zone == KitZone.Middle && i.Piece == KitCatalog.BayBlank);
                var shed = plan.Instances.Find(i => i.Kind != KitBuilding.Hall && i.Face != KitPlan.Roof && i.Piece == KitCatalog.BayBlank);
                var plated = plan.Instances.Find(i => i.Kind == KitBuilding.Hall && i.Piece == KitCatalog.BayPlated);
                Assert.AreEqual(KitCatalog.BayBlank, hall.Piece); Assert.AreEqual(KitCatalog.BayBlank, shed.Piece); Assert.AreEqual(KitCatalog.BayPlated, plated.Piece);
                dv.KitWallColours(hall, out var m0, out var t0); dv.KitWallColours(shed, out var s0, out var st0);
                Assert.AreEqual(dv.KitColourOf(Ink.Slate, hall.X, 1), m0, "slate: the recipe's Slate mass"); Assert.AreEqual(dv.KitColourOf(Ink.Rust, hall.X, hall.Tone), t0, "and Rust trim");
                dv.KitWallColours(plated, out var p0, out _);
                var slate = dv.KitColourOf(Ink.Slate, plated.X, 1);
                Assert.IsTrue(p0.r < slate.r && p0.g < slate.g && p0.b < slate.b, "a plated course is the mass one tone darker");
                Assert.AreEqual(dv.KitColourOf(Ink.Slate, plated.X, 0), p0);
                var meshes = new List<Mesh>(); foreach (var mf in dv.transform.Find("foundry kit").GetComponentsInChildren<MeshFilter>(true)) meshes.Add(mf.sharedMesh);
                int n = 0; Action h = () => n++; LookProfile.Changed += h;
                try
                {
                    LookProfile.SetKitWalls("warm"); Assert.IsTrue(LookProfile.KitWarm); Assert.AreEqual(1, n, "raises Changed");
                    LookProfile.SetKitWalls("warm"); Assert.AreEqual(1, n, "a repeat rebuilds nothing");
                    StringAssert.Contains("kitwalls warm", LookProfile.Describe());
                    LookProfile.Kit = true; dv.FoundryKitLookChanged();   // what OnEnable's Changed subscription does in play
                }
                finally { LookProfile.Changed -= h; }
                foreach (var mf in dv.transform.Find("foundry kit").GetComponentsInChildren<MeshFilter>(true)) Assert.IsFalse(meshes.Contains(mf.sharedMesh), "the flip merged the kit again");
                dv.KitWallColours(hall, out var m1, out var t1); dv.KitWallColours(shed, out var s1, out var st1);
                Assert.AreNotEqual(m0, m1); Assert.AreNotEqual(t0, t1);
                Assert.Greater(m1.r, m1.b, "the hall mass is warm"); Assert.Less(t1.r + t1.g + t1.b, m1.r + m1.g + m1.b, "its trim the darker partner");
                Assert.AreEqual(s0, s1, "the shed keeps its palette"); Assert.AreEqual(st0, st1);
                LookProfile.SetKitWalls("slate"); LookProfile.SetAll(true); Assert.IsTrue(LookProfile.KitWarm, "look new: back to warm"); Assert.IsTrue(LookProfile.Kit); LookProfile.SetAll(false); Assert.IsFalse(LookProfile.Kit, "look old: kit off"); Assert.IsTrue(LookProfile.KitWarm);
            }
            finally { LookProfile.KitWarm = oldWarm; LookProfile.Kit = oldKit; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }
    
        // ================================================================ slice 4b: the housing set (H; ASSET-086, section 13 Recipes and Housing)

        static readonly int[] HouseBase = { KitCatalog.BayWorkshopFront, KitCatalog.BayShutter };

        // A base bay faces a street when a guarded cell lies within KitPlan.StreetReach metres in front of any of its metres (the plan's rule).
        static bool StreetBay(KitPlanResult plan, in KitInstance i)
        {
            var b = plan.Buildings[i.Building]; KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out _);
            for (int du = 0; du < i.W; du++)
            {
                KitPlan.Cell(ox, oz, i.Face, i.U + du, true, out int x, out int z);
                for (int d = 0; d < KitPlan.StreetReach; d++) if (plan.Guarded(x + KitPlan.OutX[i.Face] * d, z + KitPlan.OutZ[i.Face] * d)) return true;
            }
            return false;
        }

        [Test, Ignore("retired: the Foundry plays only the authored foundry.json (kr0 2026-11-23, no generated maps); generator tests on the old profile")]
        public void K4_TenementsAndWorkshopBlocks_HaveABaseFloorsAndATop_FromTheirRecipes_Seeds1To60()
        {
            int tenements = 0, workshops = 0, streetBays = 0, streetShops = 0, canopies = 0, escapes = 0, plated = 0, decks = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                int first = plan.Buildings.Count - r.Housing.Count;   // the H1 frontage is off by default (last when on)
                for (int k = 0; k < r.Housing.Count; k++)
                {
                    var hb = r.Housing[k]; var info = plan.Buildings[first + k]; string at = $"seed {seed} H{hb.H} block {k} ({hb.Kind}, {hb.Rect.W} x {hb.Rect.D} x {hb.Height})";
                    Assert.AreEqual(hb.Kind == HousingKind.Tenement ? KitBuilding.Tenement : KitBuilding.Workshop, info.Kind, at); Assert.AreEqual(KitSet.H, info.Set, at);
                    Assert.AreEqual(hb.Rect.X0, info.Rect.X0, at); Assert.AreEqual(hb.Rect.Z1, info.Rect.Z1, at);
                    Assert.AreEqual(hb.Mass, info.Mass, at + ": the block's own mass colour"); Assert.AreEqual(hb.H, info.House, at);
                    Assert.AreEqual(KitCatalog.HouseBase, info.Base, at + ": a 4 m base");
                    Assert.LessOrEqual(info.Mid, hb.Floors, at); Assert.GreaterOrEqual(info.Top, 2, at + ": the top band keeps 2 m or more");
                    Assert.AreEqual(info.Height, info.Base + info.Mid * KitCatalog.HouseFloor + info.Top, at + ": base + 3 m floors + top band");
                    if (hb.Kind == HousingKind.Tenement) tenements++; else workshops++;
                }
                var zones = new int[plan.Buildings.Count, 4]; var caps = new int[plan.Buildings.Count]; var esc = new Dictionary<long, HashSet<int>>();
                foreach (var i in plan.Instances)
                {
                    if (!House(i)) continue;
                    var b = plan.Buildings[i.Building]; var p = Piece(i); bool ten = i.Kind == KitBuilding.Tenement;
                    string at = $"seed {seed} building {i.Building} ({i.Kind}) {p.Id} face {i.Face} u {i.U} y {i.Y}";
                    zones[i.Building, (int)i.Zone]++;
                    Assert.AreEqual(KitSet.H, i.Set, at); Assert.IsTrue(p.In(KitSet.H), at + ": an H piece");
                    Assert.AreEqual(b.Mass, i.Mass, at + ": the block's mass");
                    byte trim = i.Piece == KitCatalog.BayShutter || i.Piece == KitCatalog.Canopy ? Ink.AwnTeal : ten ? Ink.Slate : b.Mass == Ink.Rust ? Ink.Ochre : Ink.Rust;
                    Assert.AreEqual(trim, i.Trim, at + ": AwnTeal shutters and awnings; a tenement's Slate trim, a workshop's Rust (Ochre on a Rust block)");
                    Assert.AreEqual(b.Tone, i.Tone, at);
                    Assert.AreNotEqual(KitCatalog.BayFurnaceBand, i.Piece, at); Assert.AreNotEqual(KitCatalog.SawtoothRoofSegment, i.Piece, at);
                    Assert.AreNotEqual(KitCatalog.BayLoadingDoor, i.Piece, at); Assert.AreNotEqual(KitCatalog.Cornice, i.Piece, at + ": housing caps with parapet");
                    if (!ten) { Assert.AreNotEqual(KitCatalog.Pieces[KitCatalog.IndexOf("balcony-cage")], p, at + ": cages only on tenements"); Assert.AreNotEqual("roof-shack", p.Id, at + ": shacks only on tenements"); }
                    if (i.Face == KitPlan.Roof) { Assert.AreEqual(KitCatalog.Parapet, i.Piece, at + ": the roof deck is the parapet's"); Assert.AreEqual(KitPlan.VDeck, i.Variant, at); Assert.AreEqual(b.Height, i.Y, at); decks++; continue; }
                    if (i.Piece == KitCatalog.CornerPier) continue;
                    switch (i.Zone)
                    {
                        case KitZone.Base:
                            if (i.Piece == KitCatalog.Canopy) { Assert.IsTrue(ten, at + ": canopies on tenements"); Assert.AreEqual(KitPlan.CanopyY, i.Y, at); canopies++; break; }
                            Assert.AreEqual(0, i.Y, at); Assert.AreEqual(KitCatalog.HouseBase, i.Hgt, at + ": the 4 m base"); Assert.AreEqual(KitCatalog.Bay, i.W, at);
                            bool shop = Array.IndexOf(HouseBase, i.Piece) >= 0;
                            if (!ten) Assert.IsTrue(shop, at + ": a workshop block's base is all shopfronts and shutters");
                            else
                            {
                                Assert.IsTrue(shop || i.Piece == KitCatalog.BayBlank, at + ": a tenement's base: shopfront, shutter or blank");
                                if (StreetBay(plan, i)) { streetBays++; if (shop) streetShops++; }
                            }
                            break;
                        case KitZone.Middle:
                            Assert.AreEqual(0, (i.Y - KitCatalog.HouseBase) % KitCatalog.HouseFloor, at + ": on a 3 m floor line over the base"); Assert.AreEqual(KitCatalog.HouseFloor, i.Hgt, at);
                            Assert.Less(i.Y, b.Base + b.Mid * KitCatalog.HouseFloor, at);
                            if (i.Piece == KitCatalog.FireEscape)
                            {
                                Assert.IsTrue(ten, at + ": fire escapes on tenements"); escapes++;
                                long key = (long)i.Building * 8 + i.Face; if (!esc.TryGetValue(key, out var us)) esc[key] = us = new HashSet<int>(); us.Add(i.U);
                                break;
                            }
                            if (ten) { Assert.IsTrue(i.Piece == KitCatalog.BayWindow || i.Piece == KitCatalog.BayPlated, at + ": a tenement floor is windows, some boarded"); if (i.Piece == KitCatalog.BayPlated) plated++; }
                            else Assert.IsTrue(i.Piece == KitCatalog.BayWindow || i.Piece == KitCatalog.BayBlank, at + ": a workshop floor is a few windows over blank bays");
                            break;
                        default:
                            if (i.Piece == KitCatalog.Parapet) { caps[i.Building]++; Assert.AreEqual(b.Height - 1, i.Y, at + ": the parapet is the top line"); }
                            else { Assert.AreEqual(KitCatalog.BayBlank, i.Piece, at + ": the top band is blank brick"); Assert.AreEqual(b.Base + b.Mid * KitCatalog.HouseFloor, i.Y, at); }
                            break;
                    }
                }
                foreach (var kv in esc) Assert.AreEqual(1, kv.Value.Count, $"seed {seed} building {kv.Key / 8} face {kv.Key % 8}: one fire escape a face");
                for (int k = 0; k < r.Housing.Count; k++)
                {
                    var info = plan.Buildings[first + k]; string at = $"seed {seed} housing block {k} ({info.Kind})";
                    Assert.Greater(zones[first + k, (int)KitZone.Base], 0, at + ": a base"); Assert.Greater(zones[first + k, (int)KitZone.Top], 0, at + ": a top"); Assert.Greater(caps[first + k], 0, at + ": the parapet");
                    if (info.Mid > 0) Assert.Greater(zones[first + k, (int)KitZone.Middle], 0, at + ": floors");
                    Assert.Greater(zones[first + k, (int)KitZone.Roof], 0, at + ": its roof deck");
                }
            }
            string note = $"[kit] housing seeds 1-{Seeds}: {tenements} tenements, {workshops} workshop blocks, {streetShops} of {streetBays} tenement street bays shopfronts or shutters, {canopies} canopies, {escapes} fire escape floors, {plated} boarded bays, {decks} deck patches";
            TestContext.WriteLine(note); Debug.Log(note);
            Assert.Greater(tenements, Seeds, note); Assert.Greater(workshops, Seeds, note);
            Assert.GreaterOrEqual(streetShops * 2, streetBays, note + ": at least half the street bays (section 13 Tenement)");
            Assert.Greater(streetBays, 0, note); Assert.Greater(escapes, 0, note); Assert.Greater(canopies, 0, note); Assert.Greater(plated, 0, note);
        }

        const int HousingTonedCeiling = 170;

        [Test]
        public void K5_HousingWithin32m_DiffersInFloorsAndMass_OrTheKitsToneMakesUpTheSecondField_Seeds1To60()
        {
            int pairs = 0, both = 0, toned = 0, genSame = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var b = Of(seed).Plan.Buildings; int clash = 0;
                for (int i = 0; i < b.Count; i++)
                {
                    if (!House(b[i])) continue;
                    for (int j = i + 1; j < b.Count; j++)
                    {
                        if (b[i].Kind != b[j].Kind || !KitPlan.Neighbours(b[i].Rect, b[j].Rect)) continue;
                        pairs++;
                        bool fl = b[i].Mid != b[j].Mid, ma = b[i].Mass != b[j].Mass;
                        if (fl && ma) both++;
                        else if (fl || ma) { toned++; Assert.AreNotEqual(b[i].Tone, b[j].Tone, $"seed {seed}: housing {i} and {j} share one of floors and mass, so the kit's trim tone must differ"); }
                        else { genSame++; clash++; }
                        Assert.GreaterOrEqual(KitPlan.Differ(b[i], b[j]), fl || ma ? 2 : 1, $"seed {seed}: {b[i].Kind} {i} and {j}");
                    }
                }
                Assert.AreEqual(clash, Of(seed).Plan.HousingClash, $"seed {seed}: the kit counts as a clash only the pairs FoundryStructure drew alike in floors and mass");
            }
            string note = $"[kit] K5 housing: {pairs} neighbour pairs within 32 m: {both} differ in floors and mass, {toned} in one of them plus the kit's tone, {genSame} alike in both (FoundryStructure's draws; the kit cannot change them)";
            TestContext.WriteLine(note); Debug.Log(note);
            Assert.Greater(pairs, Seeds, note);
            // review 4b must-fix 3: the Gen colour rule (architect's ruling item 4, FoundryStructure.PutBlock) is in: no pair alike in both.
            // Measured 2026-11-21 (verifier, after the rule; before it 51 alike, 86 one field plus tone): 829 pairs on seeds 1-60, 659 both,
            // 170 one field plus tone, 0 alike. The rule moves the alike pairs to one field plus tone, so 170 is the new regression ceiling.
            Assert.AreEqual(0, genSame, note + ": the Gen colour rule leaves no pair alike in floors and mass");
            Assert.LessOrEqual(toned, HousingTonedCeiling, note + ": no more pairs carried by the kit's tone than measured");
            Assert.AreEqual(KitPlan.Differ(new KitBuildingInfo { Kind = KitBuilding.Tenement, Mid = 4, Mass = Ink.Rust }, new KitBuildingInfo { Kind = KitBuilding.Tenement, Mid = 5, Mass = Ink.Ochre, Door = 3, BandPct = 100 }), 2, "housing counts floors, mass and tone, not door or band");
        }

        [Test]
        public void K11_HousingCanopiesAndFireEscapes_AreThin_OnAFace_OverTheirOwnPavement_AndCrossNoSightLine_Seeds1To60()
        {
            int n = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                foreach (var i in plan.Instances)
                {
                    if (!House(i) || (i.Piece != KitCatalog.Canopy && i.Piece != KitCatalog.FireEscape)) continue;
                    n++; var p = Piece(i); string at = $"seed {seed} building {i.Building} {p.Id} at {i.X},{i.Y},{i.Z}";
                    Assert.Less(i.Face, KitPlan.Roof, at + ": hung on a wall face"); Assert.IsTrue(p.Clutter, at); Assert.IsFalse(i.Flat, at);
                    Assert.AreEqual(KitCatalog.Bay, i.W, at);
                    Assert.LessOrEqual(i.Hgt, i.Piece == KitCatalog.Canopy ? 1 : KitCatalog.HouseFloor, at + ": thin");
                    Assert.AreEqual(0, KitMeshes.Triangles(i, 1), at + ": clutter ends with the LOD0 ring");
                    KitPlan.Box(i, p.Relief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1);
                    foreach (var s in r.Sights) Assert.IsFalse(KitPlan.Crosses(s, x0, y0, z0, x1, y1, z1), at + $": crosses the line from {s.Ax},{s.Ay},{s.Az}");
                    // every cell it reaches over: its own pavement, unguarded, empty (K10; section 13 Pieces)
                    var b = plan.Buildings[i.Building]; KitPlan.FaceOrigin(b.Rect, i.Face, out int ox, out int oz, out _);
                    for (int du = 0; du < i.W; du++)
                    {
                        KitPlan.Cell(ox, oz, i.Face, i.U + du, true, out int cx, out int cz);
                        for (int d = 0; d < Mathf.CeilToInt(p.Relief); d++)
                        {
                            int x = cx + KitPlan.OutX[i.Face] * d, z = cz + KitPlan.OutZ[i.Face] * d;
                            Assert.IsTrue(b.Own.Contains(x, z), at + $": {x},{z} on its own pavement"); Assert.IsFalse(plan.Guarded(x, z), at + $": {x},{z} unguarded");
                        }
                    }
                }
            }
            Assert.Greater(n, 0, "housing canopies and fire escapes are placed");
        }

        [Test]
        public void K13_ShopNeonOnlyOnHousingBaseShopfronts_NoTagOrNeonAbove8m_WinWarmOnlyOnWindows_Seeds1To60()
        {
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255); int neon = 0, pink = 0, cyan = 0, warm = 0;
            for (int seed = 1; seed <= Seeds; seed++)
                foreach (var i in Of(seed).Plan.Instances)
                {
                    if (!House(i)) continue;
                    var p = Piece(i); string at = $"seed {seed} {p.Id} ({i.Kind}) zone {i.Zone} y {i.Y}";
                    foreach (byte c in new[] { i.Mass, i.Trim }) Assert.IsFalse(Ink.Glows(c) || c == Ink.AwnRed, at + ": no glow, neon or GovRed as a mass or trim");
                    for (int lod = 0; lod < 2; lod++)
                    {
                        buf.Clear(); KitMeshes.Append(buf, i, lod, white, white);
                        var pinkV = KitMeshes.NeonGlow(Ink.NeonPink); var cyanV = KitMeshes.NeonGlow(Ink.NeonCyan); int pv = 0, cv = 0;
                        foreach (int v in buf.Sub[KitBuffer.GlowF])
                        {
                            var c = buf.C[v];
                            if (c.r == pinkV.r && c.g == pinkV.g && c.b == pinkV.b) pv++; else if (c.r == cyanV.r && c.g == cyanV.g && c.b == cyanV.b) cv++;
                            else { Assert.AreEqual(KitMeshes.AmberGlow.r, c.r, at + ": a glow vertex is amber or a neon hue"); Assert.AreEqual(KitMeshes.AmberGlow.g, c.g, at); Assert.AreEqual(KitMeshes.AmberGlow.b, c.b, at); }
                            if (c.r == pinkV.r && c.g == pinkV.g && c.b == pinkV.b || c.r == cyanV.r && c.g == cyanV.g && c.b == cyanV.b) Assert.AreEqual(Hardlight.Runtime.Feel.HlLook.KitAlwaysLit, c.a, at + ": neon is always on");
                            // the glow binds set F's atlas: a housing glow face reads F's glazing or glow row
                            float uv = buf.Uv[v].y;
                            Assert.IsTrue(uv >= KitMeshes.FGlazingV0 - 1e-4f && uv <= KitMeshes.FGlazingV1 + 1e-4f || uv >= KitMeshes.FGlowV0 - 1e-4f && uv <= KitMeshes.FGlowV1 + 1e-4f, at + $": glow v {uv} on F's glazing or glow row");
                        }
                        Assert.AreEqual(buf.Neon > 0, pv + cv > 0, at + ": the neon count is its neon vertices");
                        if (buf.Neon > 0)
                        {
                            Assert.AreEqual(KitCatalog.BayWorkshopFront, i.Piece, at + ": neon is a shopfront's display"); Assert.AreEqual(KitZone.Base, i.Zone, at + ": on the base only");
                            Assert.LessOrEqual(i.Y + i.Hgt, 8, at + ": nothing neon above 8 m");
                            Assert.IsTrue(i.Variant == KitPlan.VNeonPink ? pv > 0 && cv == 0 : cv > 0 && pv == 0, at + ": its variant's hue");
                            if (lod == 0) { neon++; if (i.Variant == KitPlan.VNeonPink) pink++; else cyan++; }
                        }
                        else Assert.AreEqual(-1, KitMeshes.NeonInk(i), at + ": a neon variant draws neon");
                        if (buf.Scheduled > 0) { Assert.IsTrue(p.Window, at + ": WinWarm only on windows and shop displays"); if (lod == 0) warm++; }
                        Assert.AreEqual(0, buf.Sub[KitBuffer.SetF].Count, at + ": a housing piece draws on set H and the glow only");
                    }
                }
            Assert.Greater(neon, 0, "shop neon on housing bases"); Assert.Greater(pink, 0, "pink"); Assert.Greater(cyan, 0, "cyan"); Assert.Greater(warm, 0, "lit housing windows");
            Debug.Log($"[kit] shop neon on seeds 1-{Seeds}: {neon} displays ({pink} pink, {cyan} cyan), {warm} lit housing window or display pieces");
        }

        [Test]
        public void K15_EveryHousingPieceIsAnHSetCatalogueId_AndDrawsFromTheKitHGlbs()
        {
            KitMeshes.ResetSources();
            var names = KitMeshes.GlbNamesOf(KitSet.H);
            foreach (var id in new[] { "bay-blank", "bay-window", "bay-plated", "bay-shutter", "bay-workshop-front", "corner-pier", "parapet", "canopy", "fire-escape" })
                Assert.IsTrue(names.ContainsKey(id) && names[id].Count > 0, id + ": a kit-h GLB in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
            var plan = Of(ViewSeed).Plan; int house = 0, glb = 0; var seenIds = new HashSet<string>();
            foreach (var i in plan.Instances)
            {
                if (!House(i)) { if (!KitPlan.IsFrontage(i.Kind)) Assert.AreNotEqual(KitSet.H, i.Set); continue; }
                house++; var p = Piece(i);
                Assert.IsTrue(KitCatalog.InSection13(i.Piece), p.Id); Assert.IsTrue(p.In(KitSet.H), p.Id + " is in set H"); Assert.IsTrue(p.Built, p.Id);
                if (KitMeshes.FromGlb(i, 0)) { glb++; seenIds.Add(p.Id); }
                Assert.LessOrEqual(KitMeshes.Triangles(i, 0), p.Tri0, p.Id); Assert.LessOrEqual(KitMeshes.Triangles(i, 1), p.Tri1, p.Id);
            }
            Assert.Greater(house, 0, "housing instances on seed " + ViewSeed);
            Assert.Greater(glb, house / 3, $"{glb} of {house} housing instances draw from the kit-h GLBs");
            foreach (var id in new[] { "bay-window", "bay-shutter", "bay-workshop-front", "parapet" }) Assert.IsTrue(seenIds.Contains(id), id + " drawn from its GLB");
        }

        [Test]
        public void EveryHousingBlenderPiece_ReachesTheRuntime_InItsFrame_WithPiecesJsonsTriangles_AndTheHAtlasAndStrips()
        {
            KitMeshes.ResetSources();
            var pieces = ReadPieces(); int seen = 0;
            foreach (var path in System.IO.Directory.GetFiles(System.IO.Path.Combine(KitDir, "H"), "kit-h-*-lod*.glb"))
            {
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                int lod = file[file.Length - 1] - '0'; string name = file.Substring(KitMeshes.PrefixH.Length, file.Length - KitMeshes.PrefixH.Length - 5);
                Assert.IsTrue(HlMeshRefs.TryGet(file, out var mesh, out _), file + " in HlMeshRefs");
                Assert.IsTrue(mesh.isReadable, file + " stays readable for the merge");
                Assert.IsTrue(pieces.TryGetValue("kit-h-" + name, out var row), name + " in pieces.json");
                Assert.AreEqual((int)row[lod], KitMeshes.GlbTriangles(KitSet.H, name, lod), file + ": the triangles pieces.json measured");
                if (lod == 0)
                {
                    var size = KitMeshes.GlbSize(KitSet.H, name, 0); var low = KitMeshes.GlbLow(KitSet.H, name, 0);
                    Assert.AreEqual(row[3], size.x, 0.02f, file + ": x"); Assert.AreEqual(row[4], size.y, 0.02f, file + ": y"); Assert.AreEqual(row[5], size.z, 0.02f, file + ": z");
                    Assert.GreaterOrEqual(low.x, -row[2] - 0.02f, file + ": low x after the fold"); Assert.GreaterOrEqual(low.z, -0.02f, file + ": nothing behind the wall");
                }
                seen++;
            }
            Assert.GreaterOrEqual(seen, 26, "the H set's GLBs");
            Assert.IsNotNull(HlMeshRefs.Texture(KitMeshes.AtlasNameH), "the H trim atlas in HlMeshRefs");
            var st = HlMeshRefs.Instance.foundryKitStripsH;
            Assert.AreEqual(10, st.Length, "the H strip table from trim_layout_h.json");
            Assert.AreEqual(1f - (384f - 4f) / 2048f, st[0], 1e-4f, "panel falls back to the brick mass strip (rows 0 to 384)"); Assert.AreEqual(1f - 4f / 2048f, st[1], 1e-4f);
            Assert.AreEqual(1f - (1408f - 4f) / 2048f, st[8], 1e-4f, "the roof strip (rows 1152 to 1408)"); Assert.AreEqual(1f - (1152f + 4f) / 2048f, st[9], 1e-4f);
        }

        [Test]
        public void EveryHousingPieceHoldsItsBudget_AtBothLods_AndStaysOnItsSideOfTheWall()
        {
            var buf = new KitBuffer(); var white = new Color32(255, 255, 255, 255); int n = 0;
            foreach (int k in new[] { KitCatalog.BayBlank, KitCatalog.BayWindow, KitCatalog.BayPlated, KitCatalog.BayShutter, KitCatalog.BayWorkshopFront, KitCatalog.CornerPier, KitCatalog.Parapet, KitCatalog.Canopy, KitCatalog.FireEscape })
                foreach (var zone in new[] { KitZone.Base, KitZone.Middle })
                    for (byte variant = 0; variant < 6; variant += 4)
                    {
                        var p = KitCatalog.Pieces[k];
                        int hgt = k == KitCatalog.CornerPier ? 19 : k == KitCatalog.Parapet || k == KitCatalog.Canopy ? 1 : zone == KitZone.Base ? 4 : 3;
                        var it = new KitInstance { Piece = k, Set = KitSet.H, Kind = KitBuilding.Tenement, Zone = zone, Face = KitPlan.East, W = k == KitCatalog.CornerPier ? 3 : 4, Hgt = hgt, X = 100, Z = 100, Y = zone == KitZone.Base ? 0 : 4, Variant = k == KitCatalog.BayWorkshopFront ? variant : (byte)0, Roll = 40, Tone = 1 };
                        for (int lod = 0; lod < 2; lod++)
                        {
                            buf.Clear(); KitMeshes.Append(buf, it, lod, white, white); n++;
                            string at = $"{p.Id} {zone} variant {it.Variant} lod {lod}";
                            Assert.LessOrEqual(buf.Triangles, lod == 0 ? p.Tri0 : p.Tri1, at + ": its budget");
                            if (!(p.Clutter && lod > 0)) Assert.Greater(buf.Triangles, 0, at);
                            Assert.AreEqual(0, buf.Sub[KitBuffer.SetF].Count, at + ": on set H (and the glow)");
                            var o = new Vector3(KitPlan.OutX[it.Face], 0, KitPlan.OutZ[it.Face]); var org = new Vector3(it.X, 1 + it.Y, it.Z);
                            foreach (var v in buf.V)
                            {
                                float outM = Vector3.Dot(v - org, o);
                                Assert.GreaterOrEqual(outM, -1e-4f, at + ": nothing behind the wall"); Assert.LessOrEqual(outM, p.Relief + 1e-4f, at + ": inside its relief");
                                Assert.That(v.y - org.y, Is.InRange(-1e-3f, it.Hgt + 1e-3f), at + ": between its floor lines");
                            }
                            foreach (var uv in buf.Uv) Assert.That(uv.y, Is.InRange(0f, 1f), at);
                        }
                    }
            Assert.Greater(n, 0);
        }

        [Test]
        public void TheHousingDrawsOnTheHMaterialAndAtlas_WithTheNightScheduleAndShopNeon_AndTheWarmWallsSwitchLeavesIt()
        {
            bool oldWarm = LookProfile.KitWarm, oldWorks = LookProfile.Works; LookProfile.Works = false;   // the hand-off pink and cyan are the district's own roles; the works palette makes them sodium and warm white
            var d = new District(ViewSeed, new List<HlEvent>(), ProfileId.FoundryBelt);
            var dv = View(d, true);
            try
            {
                var setH = dv.FoundryKitMaterial(KitBuffer.SetH); var glow = dv.FoundryKitGlowMaterial;
                Assert.IsNotNull(setH); Assert.IsNotNull(glow); Assert.AreEqual(KitCatalog.KitMaterials, dv.FoundryKitMaterials, "no H glow copy, no neon materials");
                Assert.AreEqual(1f, glow.GetFloat("_KitWin"), "H windows run the night schedule on the one glow"); Assert.AreEqual(0f, setH.GetFloat("_KitWin"));
                // shop neon is the glow's vertex hue, always lit: pink is pink and cyan is cyan in emission
                var pe = KitMeshes.NeonGlow(Ink.NeonPink); var ce = KitMeshes.NeonGlow(Ink.NeonCyan);
                Assert.AreEqual(new Color32(241, 18, 79, 255), pe, "the hand-off pink"); Assert.AreEqual(new Color32(13, 181, 241, 255), ce, "the hand-off cyan");
                Assert.Greater(pe.r, pe.g, "pink neon"); Assert.Greater(ce.b, ce.r, "cyan neon");
                if (dv.FoundryKitAtlasHAsset)
                {
                    var atlasH = HlMeshRefs.Texture(KitMeshes.AtlasNameH);
                    Assert.AreEqual(KitMeshes.AtlasNameH, setH.GetTexture("_BaseMap").name, "set H on the H atlas"); Assert.AreEqual(KitMeshes.AtlasName, glow.GetTexture("_BaseMap").name, "the glow on F's atlas");
                    Assert.IsTrue(atlasH == setH.GetTexture("_BaseMap"), "the H atlas asset itself");
                    Assert.AreNotEqual(KitMeshes.AtlasNameH, dv.FoundryKitSetMaterial.GetTexture("_BaseMap").name, "set F keeps its own atlas");
                }
                bool onRenderer = false;
                foreach (var mr in dv.transform.Find("foundry kit").GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in mr.sharedMaterials) if (m == setH) onRenderer = true;
                Assert.IsTrue(onRenderer, "a kit chunk draws the housing on the H material");
                var plan = dv.FoundryKitPlan;
                var wall = plan.Instances.Find(i => KitPlan.IsHousing(i.Kind) && i.Piece == KitCatalog.BayWindow);
                Assert.IsTrue(KitPlan.IsHousing(wall.Kind));
                LookProfile.SetKitWalls("slate"); dv.KitWallColours(wall, out var m0, out var t0);
                LookProfile.SetKitWalls("warm"); dv.KitWallColours(wall, out var m1, out var t1);
                Assert.AreEqual(m0, m1, "the warm walls switch does not apply to housing"); Assert.AreEqual(t0, t1);
                Assert.AreEqual(dv.KitColourOf(wall.Mass, wall.X, 1), m0, "the block's own mass colour"); Assert.AreEqual(dv.KitColourOf(wall.Trim, wall.X, wall.Tone), t0);
            }
            finally { LookProfile.KitWarm = oldWarm; LookProfile.Works = oldWorks; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void ShopNeon_StandsOnEveryHousingBase_MixedChunksToo_BothHuesInAChunk_AboutAThirdOfShopfronts_Seeds1To60()
        {
            // Budget ruling item 3: the chessboard and NeonOffMixedChunks are gone; shop neon on every housing base at ShopNeonPct, both hues in any chunk.
            int fronts = 0, neon = 0, mixedNeon = 0, bothHueChunks = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var plan = Of(seed).Plan; var fChunks = new HashSet<int>(); var hues = new Dictionary<int, int>();
                foreach (var i in plan.Instances) if (i.Set != KitSet.H) fChunks.Add(KitPlan.ChunkKey(i));
                foreach (var i in plan.Instances)
                {
                    if (i.Piece != KitCatalog.BayWorkshopFront || i.Zone != KitZone.Base) continue;
                    fronts++;
                    int ink = KitMeshes.NeonInk(i); if (ink < 0) continue;
                    neon++; int key = KitPlan.ChunkKey(i);
                    if (fChunks.Contains(key)) mixedNeon++;
                    hues.TryGetValue(key, out int m); hues[key] = m | (ink == Ink.NeonPink ? 1 : 2);
                }
                foreach (var m in hues.Values) if (m == 3) bothHueChunks++;
            }
            string note = $"[kit] shop neon: {neon} of {fronts} shopfronts ({100.0 * neon / Math.Max(1, fronts):0.0} %), {mixedNeon} in chunks with set F pieces, {bothHueChunks} chunk-seeds with both hues";
            TestContext.WriteLine(note); Debug.Log(note);
            Assert.That(100.0 * neon / fronts, Is.InRange(KitPlan.ShopNeonPct - 10, KitPlan.ShopNeonPct + 10), note);
            Assert.Greater(mixedNeon, 0, note + ": neon stands in mixed chunks");
            Assert.Greater(bothHueChunks, 0, note + ": both hues share a chunk");
        }

        [Test]
        public void TheH1Frontage_IsOffByDefault_NoFrontageKindIsPlanned_Seeds1To60()
        {
            Assert.IsFalse(KitPlan.FrontageOn);
            for (int seed = 1; seed <= Seeds; seed++)
            {
                foreach (var b in Of(seed).Plan.Buildings) Assert.AreNotEqual(KitBuilding.Frontage, b.Kind, $"seed {seed}");
                foreach (var i in Of(seed).Plan.Instances) Assert.IsFalse(KitPlan.IsFrontage(i.Kind), $"seed {seed}");
            }
        }

        [Test]
        public void TheH1Frontage_IsViewOnly_OnEmptyUnbuiltStreetFrontCells_OffEveryK11LineAndMarkRing_Seeds1To60()
        {
            // Coordinator's decision 2026-11-21 (pending kr0): H1's unbuilt street front on the west road side is lined with view-only set H
            // facades: no voxel (no Cells, the grid hash is K3's), no sight line crossed, no mark's housing ring entered, no H1 block overlapped.
            int strips = 0, pieces = 0, seedsWith = 0;
            KitPlan.FrontageOn = true;
            try {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = OnRec(seed); var f = FoundryGen.Generate(seed); var h1 = f.Profile.HousingAt[KitPlan.FrontageH - 1]; int here = 0;
                foreach (var i in r.Plan.Instances)
                {
                    if (!KitPlan.IsFrontage(i.Kind)) { Assert.IsFalse(i.Free, "only the frontage is free standing"); continue; }
                    pieces++; var p = Piece(i); string at = $"seed {seed} {p.Id} at {i.X},{i.Y},{i.Z} face {i.Face}";
                    Assert.IsTrue(i.Free, at); Assert.AreEqual(0, i.Cells.Length, at + ": no voxel behind it"); Assert.AreEqual(KitSet.H, i.Set, at);
                    Assert.IsTrue(p.In(KitSet.H) && KitCatalog.InSection13(i.Piece), at); Assert.IsFalse(p.Clutter, at);
                    Assert.LessOrEqual(i.Y + i.Hgt, KitPlan.FrontageHgt, at);
                    Assert.IsTrue(i.Face == KitPlan.East || i.Face == KitPlan.West, at); Assert.AreEqual(h1.X1, i.X, at + ": on H1's street front line");
                    if (i.Face == KitPlan.East && i.Zone == KitZone.Base) { here++; strips++; }
                    KitPlan.Box(i, p.Relief, out float x0, out float y0, out float z0, out float x1, out float y1, out float z1);
                    foreach (var sl in r.Sights) Assert.IsFalse(KitPlan.Crosses(sl, x0, y0, z0, x1, y1, z1), at + $": crosses the K11 line from {sl.Ax},{sl.Ay},{sl.Az}");
                    int za = Mathf.FloorToInt(Mathf.Min(z0, z1)), zb = Mathf.CeilToInt(Mathf.Max(z0, z1));
                    var strip = new Rect2(h1.X1 - 1, za, h1.X1 + 1, zb);
                    foreach (var m in r.Marks) Assert.IsFalse(strip.Grow(KitPlan.FrontageRingM).Contains(m.X, m.Z), at + $": inside the ring (FrontageRingM) of mark {m.Kind} at {m.X},{m.Z}");
                    foreach (var hb in r.Housing) Assert.IsFalse(hb.Rect.Overlaps(strip), at + ": not over a built block");
                    for (int z = strip.Z0; z < strip.Z1; z++) for (int x = strip.X0; x < strip.X1; x++) for (int y = 0; y < KitPlan.FrontageHgt; y++)
                        Assert.AreEqual(0, f.Level.Grid.Get(x, 1 + y, z), at + $": empty cell {x},{y},{z}");
                }
                if (here > 0) seedsWith++;
            }
            } finally { KitPlan.FrontageOn = false; }
            string note = $"[kit] H1 frontage on seeds 1-{Seeds}: {strips} strips ({pieces} pieces) on {seedsWith} seeds; web {(KitPlan.FrontageWeb ? "on" : "off (desktop only)")}";
            TestContext.WriteLine(note); Debug.Log(note);
            Assert.Greater(strips, 0, note);
        }

        // The mega-factory drafts (ASSET-106, KitCatalog.MegaPieces) are not placed on any map, so none may be resident: the mesh refs hold no
        // unplaced Mega piece, and a placed one (Placed = true, the hall slice) is the only kind they may hold.
        [Test]
        public void TheMeshRefs_HoldNoUnplacedMegaPiece()
        {
            var refs = HlMeshRefs.Instance; Assert.IsNotNull(refs, "HlMeshRefs");
            var names = new HashSet<string>();
            foreach (var e in refs.entries) if (e != null && e.name != null) names.Add(e.name);
            int drafts = 0;
            foreach (var p in KitCatalog.MegaPieces)
            {
                for (int l = 0; l < p.Lods; l++)
                {
                    drafts++;
                    Assert.AreEqual(p.Placed, names.Contains(p.MeshName(l)), p.MeshName(l) + (p.Placed ? ": placed, so in the refs" : ": a draft nobody places, so not in the refs"));
                }
            }
            Assert.AreEqual(108, drafts, "the 108 GLBs of Hall, Megaworks and Ducts");
            Assert.IsFalse(KitCatalog.IsUnplacedMegaMesh("kit-f-bay-window"), "an ordinary kit mesh is never a Mega draft");
        }

        [Test]
        public void TheGlowsAtlasRows_AreTrimLayoutsGlazingAndGlowRows_ForBothSets()
        {
            // KitMeshes.GlowV maps a housing glow face onto set F's rows (the glow binds F's atlas): its constants are the two layout files'.
            string dir = System.IO.Path.Combine(Application.dataPath, "..", "..", "art", "hardlight", "kit", "foundry", "blender");
            float[] Row(string file, string name)
            {
                string json = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, file));
                int at = json.IndexOf("\"name\": \"" + name + "\"", StringComparison.Ordinal); Assert.Greater(at, 0, file + " " + name);
                float Num(string k) { int a = json.IndexOf("\"" + k + "\":", at, StringComparison.Ordinal) + k.Length + 3; int e = json.IndexOfAny(new[] { ',', '}' }, a); return float.Parse(json.Substring(a, e - a).Trim(), System.Globalization.CultureInfo.InvariantCulture); }
                float y = Num("y_px"), h = Num("h_px");
                return new[] { 1f - (y + h) / 2048f, 1f - y / 2048f };
            }
            var fg = Row("trim_layout.json", "glazing"); var fw = Row("trim_layout.json", "glow"); var hg = Row("trim_layout_h.json", "glazing"); var hw = Row("trim_layout_h.json", "glow");
            Assert.AreEqual(fg[0], KitMeshes.FGlazingV0, 1e-5f); Assert.AreEqual(fg[1], KitMeshes.FGlazingV1, 1e-5f);
            Assert.AreEqual(fw[0], KitMeshes.FGlowV0, 1e-5f); Assert.AreEqual(fw[1], KitMeshes.FGlowV1, 1e-5f);
            Assert.AreEqual(hg[0], KitMeshes.HGlazingV0, 1e-5f); Assert.AreEqual(hg[1], KitMeshes.HGlazingV1, 1e-5f);
            Assert.AreEqual(hw[0], KitMeshes.HGlowV0, 1e-5f); Assert.AreEqual(hw[1], KitMeshes.HGlowV1, 1e-5f);
            Assert.AreEqual(hg[1] - hg[0], fg[1] - fg[0], 1e-5f, "the glazing rows are the same height: a shift, no squash");
            Assert.AreEqual(hw[1] - hw[0], fw[1] - fw[0], 1e-5f, "and the glow rows");
            Assert.AreEqual(KitMeshes.FGlazingV0 + 0.01f, KitMeshes.GlowV(KitMeshes.HGlazingV0 + 0.01f), 1e-5f);
            Assert.AreEqual(KitMeshes.FGlowV1 - 0.01f, KitMeshes.GlowV(KitMeshes.HGlowV1 - 0.01f), 1e-5f);
            float other = KitMeshes.GlowV(0.95f); Assert.That(other, Is.InRange(KitMeshes.FGlowV0, KitMeshes.FGlowV1), "any other H row: F's glow row");
        }
    }
}
