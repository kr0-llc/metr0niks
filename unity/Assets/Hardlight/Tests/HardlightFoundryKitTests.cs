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
    // The Foundry Belt building kit, slice 1 (design/plans/2026-11-20-foundry-city-kit.md; design/city-planning.md section 13, checks K1, K3,
    // K4, K10 and K15 for halls and the flank shed; TDD-D52 proposed): the plan is pure and seeded, the kit is view only and off by default,
    // its meshes hold the budget's triangle and material counts, and a fallen chunk drops its skins.
    public sealed class HardlightFoundryKitTests
    {
        const int Seeds = 60, ViewSeed = 4242;

        // One pass per seed, kept small (the 28 MB level is not held): the plan, a second plan from a second generate, and the grid's hash
        // before and after the plan was built.
        sealed class Rec { public int Seed; public KitPlanResult Plan; public ulong Hash, HashAgain, GridBefore, GridAfter; public int Halls; public bool Shed; }
        static readonly Dictionary<int, Rec> cache = new Dictionary<int, Rec>();

        static Rec Of(int seed)
        {
            if (cache.TryGetValue(seed, out var r)) return r;
            var f = FoundryGen.Generate(seed);
            r = new Rec { Seed = seed, Halls = f.Halls.Count, Shed = f.Shed.W > 0 && f.Shed.D > 0, GridBefore = f.Level.Grid.Hash() };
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
                    bool corner = (i.U == 0 && i.W == c0) || (i.U == len - c1 && i.W == c1);
                    bool bay = i.U >= c0 && i.U + i.W <= len - c1 && (i.U - c0) % KitCatalog.Bay == 0 && (i.W == KitCatalog.Bay || i.W == 2 * KitCatalog.Bay);
                    Assert.IsTrue(corner || bay, at + ": on the bay lattice");
                    Assert.AreEqual(ox + KitPlan.AlongX[i.Face] * i.U, i.X, at); Assert.AreEqual(oz + KitPlan.AlongZ[i.Face] * i.U, i.Z, at);
                    int topY = KitCatalog.HallBase + b.Mid * KitCatalog.Floor;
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

        [Test]
        public void K4_EveryHallAndTheShedHasABaseAMiddleAndATop_FromItsRecipe_Seeds1To60()
        {
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var r = Of(seed); var plan = r.Plan;
                Assert.AreEqual(r.Halls + (r.Shed ? 1 : 0), plan.Buildings.Count, $"seed {seed}: one kit building per hall and the shed");
                var zones = new int[plan.Buildings.Count, 4]; var bands = new int[plan.Buildings.Count]; var teeth = new int[plan.Buildings.Count];
                foreach (var i in plan.Instances)
                {
                    var b = plan.Buildings[i.Building]; string at = $"seed {seed} building {i.Building} {Piece(i).Id}";
                    zones[i.Building, (int)i.Zone]++;
                    Assert.AreEqual(b.Kind, i.Kind, at);
                    if (i.Piece == KitCatalog.BayFurnaceBand)
                    {
                        bands[i.Building]++;
                        Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": furnace bands only on halls");
                        Assert.AreEqual(KitZone.Middle, i.Zone, at); Assert.AreEqual(KitCatalog.HallBase + (b.Mid - 1) * KitCatalog.Floor, i.Y, at + ": the top floor of the middle");
                        KitPlan.FaceOrigin(b.Rect, i.Face, out _, out _, out int len);
                        Assert.AreEqual(Math.Max(b.Rect.W, b.Rect.D), len, at + ": on a long face");
                    }
                    if (i.Piece == KitCatalog.SawtoothRoofSegment) { teeth[i.Building]++; Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": sawtooth only on halls"); Assert.AreEqual(KitZone.Roof, i.Zone, at); Assert.AreEqual(b.Height, i.Y, at); }
                    if (i.Piece == KitCatalog.Cornice) Assert.AreEqual(KitBuilding.Hall, i.Kind, at + ": a hall's top line is a cornice");
                    if (i.Piece == KitCatalog.Parapet || i.Piece == KitCatalog.BayPlated) Assert.AreEqual(KitBuilding.Shed, i.Kind, at + ": the shed's parapet and plated bays");
                    if (i.Piece == KitCatalog.BayLoadingDoor) { Assert.AreEqual(KitZone.Base, i.Zone, at); Assert.AreEqual(0, i.Y, at); Assert.AreEqual(KitCatalog.HallBase, i.Hgt, at); if (i.Kind == KitBuilding.Shed) Assert.AreEqual(KitPlan.East, i.Face, at + ": the shed's door faces the canyon street"); }
                    // palette roles: hall = Slate mass, Rust trim; shed = Rust mass, Ochre trim
                    Assert.AreEqual(i.Kind == KitBuilding.Hall ? Ink.Slate : Ink.Rust, i.Mass, at); Assert.AreEqual(i.Kind == KitBuilding.Hall ? Ink.Rust : Ink.Ochre, i.Trim, at);
                    Assert.That((int)i.Tone, Is.InRange(0, 2), at);
                }
                for (int b = 0; b < plan.Buildings.Count; b++)
                {
                    var info = plan.Buildings[b]; string at = $"seed {seed} building {b} ({info.Kind}, {info.Rect.W} x {info.Rect.D} x {info.Height})";
                    Assert.GreaterOrEqual(info.Height, 24, at + ": a hall or shed is 24 m or more");
                    Assert.Greater(zones[b, (int)KitZone.Base], 0, at + ": base"); Assert.Greater(zones[b, (int)KitZone.Middle], 0, at + ": middle"); Assert.Greater(zones[b, (int)KitZone.Top], 0, at + ": top");
                    if (info.Kind == KitBuilding.Hall) { Assert.Greater(bands[b], 0, at + ": a furnace band"); Assert.Greater(teeth[b], 0, at + ": tooth caps"); }
                    else { Assert.AreEqual(0, bands[b], at + ": the shed has no furnace band"); Assert.AreEqual(0, teeth[b], at + ": the shed's roof stays flat"); }
                    Assert.IsTrue(info.BandPct == 60 || info.BandPct == 80 || info.BandPct == 100, at + ": band share " + info.BandPct);
                }
            }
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
            foreach (int i in new[] { KitCatalog.BayBlank, KitCatalog.BayWindow, KitCatalog.BayFurnaceBand, KitCatalog.BayLoadingDoor, KitCatalog.BayPlated, KitCatalog.CornerPier, KitCatalog.Parapet, KitCatalog.Cornice, KitCatalog.SawtoothRoofSegment })
            {
                Assert.IsTrue(KitCatalog.TryGet(i, out var p)); Assert.IsTrue(p.Built, p.Id + " is built in slice 1");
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
                    Assert.AreEqual(KitSet.F, i.Set, p.Id + ": halls and the shed are the Foundry set (no State piece outside StateRects)");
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
            bool door = piece == KitCatalog.BayLoadingDoor, cap = piece == KitCatalog.SawtoothRoofSegment, run = KitCatalog.Pieces[piece].Shape == KitShape.Run;
            return new KitInstance { Piece = piece, Set = KitSet.F, Face = cap ? KitPlan.Roof : KitPlan.North, W = door ? 8 : 4, Hgt = door ? 8 : cap ? 3 : run ? 1 : 4, Depth = cap ? 4 : 0, Wrap = wrap, X = 100, Z = 100, Y = cap ? 24 : 0 };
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
                    Assert.Greater(t0, 0, p.Id); Assert.Greater(t1, 0, p.Id);
                    Assert.LessOrEqual(t0, p.Tri0, $"{p.Id} LOD0 (wrap {wrap})"); Assert.LessOrEqual(t1, p.Tri1, $"{p.Id} LOD1 (wrap {wrap})");
                    Assert.LessOrEqual(t1, t0, p.Id + ": LOD1 is the lighter one");
                }
            }
            Assert.AreEqual(9, built, "slice 1 builds nine pieces");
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
                            Assert.Greater(Vector3.Dot(buf.N[v], o), -0.01f, $"{p.Id} face {f} lod {lod}: no face looks into the wall");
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
                var perChunk = new Dictionary<int, int>(); long tris0 = 0, tris1 = 0;
                foreach (var i in plan.Instances)
                {
                    int key = KitPlan.ChunkKey(i); perChunk.TryGetValue(key, out int n); perChunk[key] = n + 1;
                    tris0 += KitMeshes.Triangles(i, 0); tris1 += KitMeshes.Triangles(i, 1);
                }
                string at = $"seed {seed}: {plan.Instances.Count} instances, {perChunk.Count} chunks, {tris0} / {tris1} triangles";
                // the rings with no frustum cull are never more than every chunk at LOD0
                Assert.LessOrEqual(tris0, KitCatalog.RingTrisWeb, at); Assert.LessOrEqual(tris0, KitCatalog.RingTrisDesktop, at);
                Assert.Less(tris1, tris0, at + ": LOD1 is lighter");
                Assert.LessOrEqual(plan.Instances.Count, KitCatalog.WallInstances, at);
                foreach (var kv in perChunk) Assert.LessOrEqual(kv.Value, KitCatalog.InstancesPerChunk, at + $": chunk {kv.Key % 1024},{kv.Key / 1024}");
                // one renderer a chunk (its LOD0 or its LOD1), two materials at most, three passes
                Assert.LessOrEqual(perChunk.Count, KitCatalog.RenderersWeb, at);
                Assert.LessOrEqual(perChunk.Count * 2 * KitCatalog.Passes, KitCatalog.DrawCallsDesktop, at);
                // merged mesh memory with every chunk at both LODs (a vertex is 36 bytes, a quad 4 vertices and 6 indices: KitCatalog.MeshBytes)
                Assert.LessOrEqual(KitCatalog.MeshBytes(tris0 + tris1), KitCatalog.MeshBytesMax, at);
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
                buf.Clear(); KitMeshes.Append(buf, Win(true), lod, white, white); Assert.AreEqual(6, buf.Glow.Count, $"lit window lod {lod}: one pane quad");
            }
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
                    foreach (var m in mr.sharedMaterials) if (m != null && !live.Contains(m)) { live.Add(m); var t = m.GetTexture("_BaseMap"); if (t != null && !live.Contains(t)) live.Add(t); }
                Assert.Greater(live.Count, meshes, "materials and the atlas are tracked too");
                dv.ReleaseFoundryKit();
                foreach (var o in live) Assert.IsTrue(o == null, "still alive: " + o);
                Assert.IsFalse(dv.FoundryKitMounted); Assert.AreEqual(0, dv.FoundryKitMaterials); Assert.IsNull(dv.transform.Find("foundry kit"));
                dv.ReleaseFoundryKit();   // a second call is harmless
            }
            finally { UnityEngine.Object.DestroyImmediate(dv.gameObject); }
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
