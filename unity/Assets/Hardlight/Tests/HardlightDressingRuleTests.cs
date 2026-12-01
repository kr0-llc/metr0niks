using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // The dressing rules of the District ambience slice (BOARD.md): quiet ground decals, signs only where a building has a door or a
    // corner, five building kinds with one trim tone and one roof prop each. View rules only; the sim and the generator are untouched.
    // One rule per test. Districts and placements are cached per seed (a District takes about a second to build).
    public class HardlightDressingRuleTests
    {
        // PIN42 re-recorded 2026-11-14 (GDD-D109): the 94 m pad reserve moves seed 42's towers (seed 4's did not move). Was 2528 and 4598304.9.
        const int PIN4C = 8131, PIN42C = 8289; const double PIN4S = 16824686.3, PIN42S = 16956078.1;   // re-pinned 2026-12-01 (K2, Undercity clutter cuts, kr0: fewer, better pieces): the Undercity's old cornice, trim band, AC, pipe and crate shares are thinned (HlDressing.Uc*); no other rule changed; were 12278, 12452, 25232299.6, 25421279.2.   // re-pinned 2026-11-24 (final pin pass, main 474c14b5): the look rounds after the map (S1 AC-unit seating and trims, S7 round 5, S9 signs) changed what is placed; no rule changed; were 11883, 12047, 24916767.3, 25100311.5.   // re-pinned 2026-11-24 (final pin pass): S6's map rework c9be609d (more kit walls on the frozen map) moved the count; no dressing rule changed; were 8638, 8753, 18773791.9, 18955003.5.   // re-pinned 2026-11-23 (Undercity pass C, GDD-D196): the hand-made 768 x 512 map has far more walls; no dressing rule changed; were 3245, 3889, 5216946.8, 5988899.9.   // re-pinned 2026-11-23 (Undercity pass B): the Undercity's new massing (no dressing rule changed); were 3569, 2866, 5735739.8, 4532540.2.   // re-pinned 2026-11-18 (buildings pass): seed 42's megacorp ad face is megacorp cyan/magenta under sign words, never crew pink (colour only; count and positions unchanged). Was 4532541.6   // re-recorded 2026-11-16 (plaza merge): the 480 m district (GDD-D121) has more buildings; no dressing rule changed
        static readonly int[] Seeds8 = { 1, 2, 3, 4, 5, 6, 7, 8 };
        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static readonly Dictionary<int, List<HlDressing.Item>> items = new Dictionary<int, List<HlDressing.Item>>();
        static readonly Dictionary<int, List<HlDressing.Decal>> decals = new Dictionary<int, List<HlDressing.Decal>>();
        static readonly Dictionary<int, int> oldPatchPuddle = new Dictionary<int, int>();

        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        static District D(int seed)
        {
            if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(seed, new List<HlEvent>());
            return d;
        }
        static List<HlDressing.Item> Items(int seed)
        {
            LookProfile.SetAll(true);
            if (!items.TryGetValue(seed, out var l)) items[seed] = l = HlDressing.Place(D(seed), seed);
            return l;
        }
        static List<HlDressing.Decal> Decals(int seed)
        {
            LookProfile.SetAll(true);
            if (!decals.TryGetValue(seed, out var l)) { l = new List<HlDressing.Decal>(); HlDressing.PlaceGround(D(seed), seed, l, new List<HlDressing.Pile>()); decals[seed] = l; }
            return l;
        }
        static float ValueOf(Color c) { Color.RGBToHSV(c, out _, out _, out float v); return v; }
        static float StreetValue() => ValueOf(BoardPalette.District(RInk.Street, Color.magenta, Band.Avenue));
        static bool IsLit(in HlDressing.Item it) => !it.Ad && (it.Kind == HlDressing.Kind.BladeSign || it.Kind == HlDressing.Kind.FasciaSign || it.Kind == HlDressing.Kind.VerticalSign);

        // ---- ground decals

        [Test]
        public void Decals_PatchesAndPuddlesStayWithinSixValueStepsOfTheStreet()
        {
            float street = StreetValue(); int n = 0;
            foreach (var seed in new[] { 1, 2, 3, 4 })
                foreach (var dc in Decals(seed))
                {
                    if (dc.Kind != HlDressing.DecalKind.Patch && dc.Kind != HlDressing.DecalKind.Puddle) continue;
                    n++; Assert.LessOrEqual(Mathf.Abs(ValueOf(dc.Colour) - street), 0.0601f, $"seed {seed} {dc.Kind} at {dc.Pos}");
                }
            Assert.Greater(n, 0, "the new rule still draws some");
        }

        [Test]
        public void Decals_PatchesAndPuddlesAreLaneAligned()
        {
            foreach (var seed in new[] { 1, 2, 3, 4 })
                foreach (var dc in Decals(seed))
                    if (dc.Kind == HlDressing.DecalKind.Patch || dc.Kind == HlDressing.DecalKind.Puddle)
                        Assert.IsTrue(dc.Yaw == 0f || dc.Yaw == 90f, $"seed {seed} yaw {dc.Yaw}");
        }

        [Test]
        public void Decals_AtMostOneLitterGroupPer12mCellOfOneToThreePieces()
        {
            int pieces = 0;
            foreach (var seed in new[] { 1, 2, 3, 4 })
            {
                var perCell = new Dictionary<long, int>();
                foreach (var dc in Decals(seed))
                {
                    if (dc.Kind != HlDressing.DecalKind.Litter) continue;
                    pieces++;
                    long key = ((long)Mathf.FloorToInt(dc.Pos.x / 12f) * 1000 + Mathf.FloorToInt(dc.Pos.z / 12f)) * 100 + Mathf.FloorToInt(dc.Pos.y);
                    perCell[key] = perCell.TryGetValue(key, out int c) ? c + 1 : 1;
                }
                foreach (var kv in perCell) Assert.LessOrEqual(kv.Value, 3, $"seed {seed} cell {kv.Key}");
            }
            Assert.Greater(pieces, 0);
        }

        [Test]
        public void Decals_LitterHasTheSurfacesHueAndWithinSixValueSteps()
        {
            var g = D(4).Grid;
            foreach (var dc in Decals(4))
            {
                if (dc.Kind != HlDressing.DecalKind.Litter) continue;
                byte b = g.Get(Mathf.FloorToInt(dc.Pos.x), Mathf.FloorToInt(dc.Pos.y) - 1, Mathf.FloorToInt(dc.Pos.z));
                var surf = BoardPalette.District(b, Color.magenta, Band.Avenue);
                Color.RGBToHSV(surf, out float sh, out _, out float sv); Color.RGBToHSV(dc.Colour, out float dh, out _, out float dv);
                Assert.LessOrEqual(Mathf.Abs(dh - sh), 0.01f, "hue " + dc.Pos); Assert.LessOrEqual(Mathf.Abs(dv - sv), 0.0601f, "value " + dc.Pos);
            }
        }

        [Test]
        public void Decals_PatchesAndPuddlesAreUnderAThirdOfToday()
        {
            int nu = 0, old = 0;
            foreach (var seed in new[] { 1, 2, 3, 4 })
            {
                foreach (var dc in Decals(seed)) if (dc.Kind == HlDressing.DecalKind.Patch || dc.Kind == HlDressing.DecalKind.Puddle) nu++;
                LookProfile.Decals = false;
                var l = new List<HlDressing.Decal>(); HlDressing.PlaceGround(D(seed), seed, l, new List<HlDressing.Pile>());
                foreach (var dc in l) if (dc.Kind == HlDressing.DecalKind.Patch || dc.Kind == HlDressing.DecalKind.Puddle) old++;
                LookProfile.Decals = true;
            }
            Assert.Greater(old, 0); Assert.Less(nu * 3, old, $"new {nu} against old {old}");
        }

        [Test]
        public void Decals_PuddlesLieWithin1p5mOfAWallFoot()
        {
            int n = 0;
            foreach (var seed in new[] { 1, 2, 3, 4 })
            {
                var g = D(seed).Grid;
                foreach (var dc in Decals(seed))
                {
                    if (dc.Kind != HlDressing.DecalKind.Puddle) continue;
                    n++; int fy = Mathf.FloorToInt(dc.Pos.y) - 1 + 1; float best = 99f;
                    for (int dz = -3; dz <= 3; dz++)
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            int cx = Mathf.FloorToInt(dc.Pos.x) + dx, cz = Mathf.FloorToInt(dc.Pos.z) + dz;
                            if (g.Get(cx, fy, cz) == 0 && g.Get(cx, fy + 1, cz) == 0) continue;
                            float ex = Mathf.Max(cx - dc.Pos.x, 0f, dc.Pos.x - (cx + 1)), ez = Mathf.Max(cz - dc.Pos.z, 0f, dc.Pos.z - (cz + 1));
                            best = Mathf.Min(best, Mathf.Sqrt(ex * ex + ez * ez));
                        }
                    Assert.LessOrEqual(best, 1.5f, $"seed {seed} puddle at {dc.Pos}");
                }
            }
            Assert.Greater(n, 0);
        }

        [Test]
        public void Decals_CracksAndLanePaintAreUnchangedByTheRule()
        {
            foreach (var seed in new[] { 1, 2 })
            {
                var a = new List<HlDressing.Decal>(); var b = new List<HlDressing.Decal>();
                LookProfile.Decals = true; HlDressing.PlaceGround(D(seed), seed, a, new List<HlDressing.Pile>());
                LookProfile.Decals = false; HlDressing.PlaceGround(D(seed), seed, b, new List<HlDressing.Pile>());
                int Count(List<HlDressing.Decal> l, HlDressing.DecalKind k) { int n = 0; foreach (var dc in l) if (dc.Kind == k) n++; return n; }
                Assert.AreEqual(Count(b, HlDressing.DecalKind.Crack), Count(a, HlDressing.DecalKind.Crack));
                Assert.AreEqual(Count(b, HlDressing.DecalKind.Paint), Count(a, HlDressing.DecalKind.Paint));
                Assert.AreEqual(Count(b, HlDressing.DecalKind.Kerb), Count(a, HlDressing.DecalKind.Kerb));
            }
        }

        // ---- signs

        static (int dir, int plane, float along) RunOf(in HlDressing.Item it) => (it.Dir, it.Dir < 2 ? it.Cx : it.Cz, it.Dir < 2 ? it.Cz + 0.5f : it.Cx + 0.5f);

        [Test]
        public void Signs_EveryFasciaHangsOverAShutterWithin2m()
        {
            int n = 0;
            foreach (var seed in Seeds8)
            {
                var all = Items(seed);
                foreach (var f in all)
                {
                    if (f.Kind != HlDressing.Kind.FasciaSign || f.Ad) continue;
                    n++; bool found = false; var rf = RunOf(f);
                    foreach (var s in all)
                    {
                        if (s.Kind != HlDressing.Kind.Shutter || s.Dir != f.Dir || s.Cy != f.Cy) continue;
                        var rs = RunOf(s);
                        if (rs.plane == rf.plane && Mathf.Abs(rs.along - rf.along) <= 2f) { found = true; break; }
                    }
                    Assert.IsTrue(found, $"seed {seed} fascia at {f.Pos}");
                    Assert.GreaterOrEqual(f.Pos.y - f.Cy, 5.5f); Assert.LessOrEqual(f.Pos.y - f.Cy, 7f);
                }
            }
            Assert.Greater(n, 0);
        }

        [Test]
        public void Signs_EveryBladeAndVerticalIsWithin1p5mOfABuildingCorner()
        {
            int n = 0;
            foreach (var seed in Seeds8)
            {
                var g = D(seed).Grid;
                foreach (var it in Items(seed))
                {
                    if (!IsLit(it) || it.Kind == HlDressing.Kind.FasciaSign) continue;
                    n++; Assert.LessOrEqual(HlDressing.CornerSteps(g, it.Cx, it.Cy, it.Cz, it.Dir), 2, $"seed {seed} {it.Kind} at {it.Pos}");
                }
            }
            Assert.Greater(n, 0);
        }

        [Test]
        public void Signs_BladesAndVerticalsAre14mApartOnAWall()
        {
            foreach (var seed in Seeds8)
            {
                var runs = new Dictionary<(int, int, int), List<float>>();
                foreach (var it in Items(seed))
                {
                    if (!IsLit(it) || it.Kind == HlDressing.Kind.FasciaSign) continue;
                    var r = RunOf(it); var key = (r.dir, r.plane, it.Cy);
                    if (!runs.TryGetValue(key, out var l)) runs[key] = l = new List<float>();
                    foreach (var a in l) Assert.GreaterOrEqual(Mathf.Abs(a - r.along), 14f, $"seed {seed} wall {key}");
                    l.Add(r.along);
                }
            }
        }

        [Test]
        public void Signs_NoTwoLitSignsOverlapInPlanOnAWall()
        {
            foreach (var seed in Seeds8)
            {
                var runs = new Dictionary<(int, int, int), List<(float along, float half)>>();
                foreach (var it in Items(seed))
                {
                    if (!IsLit(it) || it.Ad) continue;
                    var r = RunOf(it); var key = (r.dir, r.plane, it.Cy); float half = it.Size.x * 0.5f;
                    if (!runs.TryGetValue(key, out var l)) runs[key] = l = new List<(float, float)>();
                    foreach (var a in l) Assert.GreaterOrEqual(Mathf.Abs(a.along - r.along), a.half + half - 0.01f, $"seed {seed} wall {key} {it.Kind} width {it.Size.x}");
                    l.Add((r.along, half));
                }
            }
        }

        [Test]
        public void Signs_OneNeonColourPerBuilding()
        {
            foreach (var seed in Seeds8)
            {
                var colour = new Dictionary<long, Color>();
                foreach (var it in Items(seed))
                {
                    if (!IsLit(it)) continue;
                    if (colour.TryGetValue(it.Bkey, out var c)) Assert.AreEqual(c, it.Colour, $"seed {seed} building {it.Bkey}");
                    else colour[it.Bkey] = it.Colour;
                }
            }
        }

        [Test]
        public void Signs_NoNeonOnCivicPodiumVaultOrPillarWalls()
        {
            foreach (var seed in Seeds8)
            {
                var d = D(seed); var g = d.Grid;
                foreach (var it in Items(seed))
                {
                    if (!IsLit(it)) continue;
                    Assert.AreEqual(Band.Undercity, BuildingKinds.BandOf(d.Level, it.Cx), $"seed {seed} {it.Kind} at {it.Pos}");
                    int wall = 0; while (it.Cy + wall < g.H && g.Get(it.Cx, it.Cy + wall, it.Cz) != 0) wall++;
                    Assert.AreNotEqual(RInk.Pillar, BuildingKinds.WallByte(g, it.Cx, it.Cy, it.Cz, wall));
                }
            }
        }

        [Test]
        public void Signs_AtMostTwoMegacorpAdFacesAMapAndTheyAreHighOnTowers()
        {
            foreach (var seed in Seeds8)
            {
                int ads = 0;
                foreach (var it in Items(seed))
                {
                    if (!it.Ad) continue;
                    ads++; Assert.AreEqual(BuildingKind.Megacorp, it.Bld); Assert.AreEqual(1, it.Dir, "faces the avenue (west)"); Assert.Greater(it.Pos.y, 20f);
                }
                Assert.LessOrEqual(ads, 2, "seed " + seed);
            }
        }

        // A density cap at the original rate: 60 lit signs over the old 480 x 336 m district (0.372 per 1,000 m2), scaled by the district's own footprint
        // (about 146 on the 768 x 512 Undercity). Was a flat 60 a map; kr0 away, lead's ruling 2026-11-23.
        [Test]
        public void Signs_LitSignsAMapStayUnderTheOriginalDensity()
        {
            {
                var l = new List<HlDressing.Item>(); foreach (var it in Items(1)) if (IsLit(it)) l.Add(it);
                l.Sort((a, b) => (a.Size.x * a.Size.y).CompareTo(b.Size.x * b.Size.y));
                for (int i = 0; i < 14 && i < l.Count; i++) Debug.Log($"HLTRIM {l[i].Kind} area {l[i].Size.x * l[i].Size.y:0.0} at {l[i].Pos} bld {l[i].Bld} dir {l[i].Dir}");
            }
            foreach (var seed in Seeds8)
            {
                int lit = 0; foreach (var it in Items(seed)) if (IsLit(it)) lit++;
                var g = D(seed).Grid; double cap = 60.0 / (480 * 336) * (g.W * g.D);
                Assert.Less(lit, cap, $"seed {seed}: {lit} lit signs on {g.W} x {g.D} m (cap {cap:0})");
            }
        }

        [Test]
        public void Signs_RuleOffKeepsTheOldPlacement()
        {
            LookProfile.SignRule = false;
            var old = HlDressing.Place(D(4), 4);
            int lit = 0, civic = 0; foreach (var it in old) if (it.Kind == HlDressing.Kind.BladeSign || it.Kind == HlDressing.Kind.FasciaSign || it.Kind == HlDressing.Kind.VerticalSign) { lit++; if (BuildingKinds.BandOf(D(4).Level, it.Cx) != Band.Undercity) civic++; }
            int nu = 0; foreach (var it in Items(4)) if (IsLit(it)) nu++;
            Assert.Greater(lit, nu * 2, "the old look has many more lit signs");
            Assert.Greater(civic, 0, "and puts some on civic and podium walls");
        }

        // pinned on a platform float: the count and the sum of positions and colour channels of the placement for seeds 4 and 42 (re-record only on a deliberate dressing change)
        static (int count, double sum) Signature(int seed)
        {
            LookProfile.SetAll(true);
            var list = HlDressing.Place(D(seed), seed); double sum = 0;
            foreach (var it in list) sum += it.Pos.x + 3.0 * it.Pos.y + 7.0 * it.Pos.z + 11.0 * (it.Colour.r + it.Colour.g + it.Colour.b);
            return (list.Count, System.Math.Round(sum, 1));
        }
        [Test] public void Place_Seed4MatchesThePinnedCountAndSum() { var s = Signature(4); Assert.AreEqual(PIN4C, s.count); Assert.AreEqual(PIN4S, s.sum, 0.5); }
        [Test] public void Place_Seed42MatchesThePinnedCountAndSum() { var s = Signature(42); Assert.AreEqual(PIN42C, s.count); Assert.AreEqual(PIN42S, s.sum, 0.5); }
        [Test] public void LogPlacementSignatures() { Debug.Log("HLSIG 4 " + Signature(4) + " 42 " + Signature(42)); }

        [Test]
        public void Place_IsDeterministicSameSeedSameList()
        {
            var d = D(3);
            var a = HlDressing.Place(d, 3); var b = HlDressing.Place(d, 3);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Kind, b[i].Kind); Assert.AreEqual(a[i].Pos, b[i].Pos); Assert.AreEqual(a[i].Colour, b[i].Colour); Assert.AreEqual(a[i].Bkey, b[i].Bkey); }
        }

        [Test]
        public void LogDressingStats()
        {
            foreach (var seed in Seeds8)
            {
                int lit = 0, ads = 0, shutters = 0, plates = 0, stripes = 0, trims = 0; var roofs = new List<HlDressing.Roof>(); HlDressing.PlaceRoofs(D(seed), seed, roofs);
                foreach (var it in Items(seed))
                {
                    if (IsLit(it)) lit++; if (it.Ad) ads++; if (it.Kind == HlDressing.Kind.Shutter) shutters++; if (it.Kind == HlDressing.Kind.Trim) { trims++; if (it.State) plates++; if (it.Colour == BuildingKinds.StateRed && it.Size.y < 0.6f) stripes++; }
                }
                var kinds = new Dictionary<BuildingKind, int>(); foreach (var r in roofs) kinds[r.Kind] = kinds.TryGetValue(r.Kind, out int c) ? c + 1 : 1;
                var sk = ""; foreach (var kv in kinds) sk += kv.Key + "=" + kv.Value + " ";
                int pp = 0, lit2 = 0; foreach (var dc in Decals(seed)) if (dc.Kind == HlDressing.DecalKind.Patch || dc.Kind == HlDressing.DecalKind.Puddle) pp++; else if (dc.Kind == HlDressing.DecalKind.Litter) lit2++;
                LookProfile.SignRule = false; int oldLit = 0; foreach (var it in HlDressing.Place(D(seed), seed)) if (IsLit(it)) oldLit++; LookProfile.SignRule = true;
                Debug.Log($"HLDRESS seed {seed}: lit {lit} (old {oldLit}) ads {ads} shutters {shutters} trims {trims} state {plates} stripes {stripes} roofs [{sk}] patch+puddle {pp} litter {lit2}");
            }
        }

        // ---- building kinds

        [Test]
        public void Kinds_OfCoversEveryBandAndByteAndOnlyCivicIndigoIsState()
        {
            for (int band = 0; band < 4; band++)
                for (int b = 0; b < RInk.Rgb.Length; b++)
                {
                    var k = BuildingKinds.Of((Band)band, (byte)b);
                    if (k == BuildingKind.StateAnnex) { Assert.AreEqual(Band.Civic, (Band)band); Assert.AreEqual(RInk.Indigo, (byte)b); }
                    if (k == BuildingKind.Megacorp) Assert.AreEqual(Band.Podium, (Band)band);
                    if ((Band)band == Band.Avenue) Assert.AreEqual(BuildingKind.None, k, "the avenue is pillars, deck and ramp");
                }
            Assert.AreEqual(BuildingKind.StateAnnex, BuildingKinds.Of(Band.Civic, RInk.Indigo));
            Assert.AreEqual(BuildingKind.Noodle, BuildingKinds.Of(Band.Undercity, RInk.Rust));
            Assert.AreEqual(BuildingKind.Noodle, BuildingKinds.Of(Band.Undercity, RInk.Ochre));
            Assert.AreEqual(BuildingKind.Clinic, BuildingKinds.Of(Band.Undercity, RInk.Cream));
            Assert.AreEqual(BuildingKind.Transit, BuildingKinds.Of(Band.Undercity, RInk.Slate));
            Assert.AreEqual(BuildingKind.Megacorp, BuildingKinds.Of(Band.Podium, RInk.Glass));
            Assert.AreEqual(BuildingKind.None, BuildingKinds.Of(Band.Undercity, RInk.Indigo), "no State annex in the undercity");
        }

        [Test]
        public void Kinds_NoKindsTrimToneIsGovernmentRedAndTheyAllDiffer()
        {
            var seen = new HashSet<Color>();
            foreach (BuildingKind k in System.Enum.GetValues(typeof(BuildingKind)))
            {
                if (k == BuildingKind.None) continue;
                Assert.IsFalse(HlPalette.IsGovernmentRed(BuildingKinds.TrimOf(k)), k.ToString());
                Assert.IsTrue(seen.Add(BuildingKinds.TrimOf(k)), k + " has its own tone");
            }
            Assert.IsTrue(HlPalette.IsGovernmentRed(BuildingKinds.StateRed));
        }

        [Test]
        public void Kinds_EveryTrimIsItsBuildingsOneToneAndRedOnlyOnTheStateAnnexOrStateDressing()
        {
            foreach (var seed in Seeds8)
                foreach (var it in Items(seed))
                {
                    if (it.Kind != HlDressing.Kind.Trim) continue;
                    if (it.State) { Assert.AreNotEqual(Band.Undercity, BuildingKinds.BandOf(D(seed).Level, it.Cx), "State dressing is on civic, podium, vault and pillar walls"); continue; }
                    Assert.IsFalse(HlPalette.IsGovernmentRed(it.Colour), $"seed {seed} {it.Bld} trim at {it.Pos}");
                    var t = BuildingKinds.TrimOf(it.Bld);
                    bool same = Approx(it.Colour, t) || Approx(it.Colour, new Color(t.r * 0.8f, t.g * 0.8f, t.b * 0.8f, t.a * 0.8f));
                    Assert.IsTrue(same, $"seed {seed} {it.Bld} trim {it.Colour} at {it.Pos}");
                }
        }
        static bool Approx(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

        [Test]
        public void Kinds_TheStateAnnexAloneCarriesTheRedStripe()
        {
            int stripes = 0;
            foreach (var seed in Seeds8)
                foreach (var it in Items(seed))
                    if (it.Kind == HlDressing.Kind.Trim && it.Colour == BuildingKinds.StateRed && it.Size.y < 0.6f)
                    {
                        stripes++; Assert.AreEqual(BuildingKind.StateAnnex, it.Bld);
                        Assert.AreEqual(Band.Civic, BuildingKinds.BandOf(D(seed).Level, it.Cx));
                    }
            Assert.Greater(stripes, 0, "some annex has its stripe");
        }

        [Test]
        public void Kinds_EachRoofPropMatchesItsKindAndStandsOnARoof()
        {
            var kinds = new HashSet<BuildingKind>();
            foreach (var seed in Seeds8)
            {
                var d = D(seed); var g = d.Grid; var roofs = new List<HlDressing.Roof>();
                HlDressing.PlaceRoofs(d, seed, roofs);
                foreach (var r in roofs)
                {
                    kinds.Add(r.Kind);
                    // buildings pass (LookProfile.Roofs): the main prop is one of the kind's set, a second one of its second set
                    Assert.Contains(r.Prop, r.Second ? BuildingKinds.SecondSet(r.Kind) : BuildingKinds.RoofSet(r.Kind));
                    int x = Mathf.FloorToInt(r.Pos.x), y = Mathf.RoundToInt(r.Pos.y) - 1, z = Mathf.FloorToInt(r.Pos.z);
                    Assert.AreNotEqual(0, g.Get(x, y, z), "solid roof under it"); Assert.AreEqual(0, g.Get(x, y + 1, z), "nothing of Gen's above it");
                }
            }
            Assert.GreaterOrEqual(kinds.Count, 3, "roofs of at least three kinds over eight districts");
        }

        [Test]
        public void Kinds_OffPlacesNoRoofPropsNoStripeAndTheOldTrim()
        {
            LookProfile.Kinds = false;
            var roofs = new List<HlDressing.Roof>(); HlDressing.PlaceRoofs(D(4), 4, roofs);
            Assert.AreEqual(0, roofs.Count);
            foreach (var it in HlDressing.Place(D(4), 4)) Assert.IsFalse(it.Kind == HlDressing.Kind.Trim && it.Colour == BuildingKinds.StateRed && it.Size.y < 0.6f);
        }

        // ---- one colour-space rule

        static bool Same(Color a, Color b, float tol = 1e-3f) => Mathf.Abs(a.r - b.r) < tol && Mathf.Abs(a.g - b.g) < tol && Mathf.Abs(a.b - b.b) < tol;
        static List<Color> ColoursOf(Transform root, string meshContains)
        {
            var list = new List<Color>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.name.Contains(meshContains)) list.AddRange(mf.sharedMesh.colors);
            return list;
        }
        static bool AllIn(List<Color> got, ICollection<Color> allowed, float tol = 1e-3f)
        {
            foreach (var c in got) { bool ok = false; foreach (var a in allowed) if (Same(c, a, tol)) { ok = true; break; } if (!ok) return false; }
            return true;
        }

        static void CheckBuiltColours(HlDressing dr, string label)
        {
            var decal = new HashSet<Color>(); foreach (var dc in dr.Decals) decal.Add(dc.Colour.linear);
            var got = ColoursOf(dr.transform, " decals");
            Assert.Greater(got.Count, 0, label + " decals built"); Assert.IsTrue(AllIn(got, decal), label + ": decal vertex colours are the palette colour .linear");
            var shut = new HashSet<Color>(); foreach (var it in dr.Items) if (it.Kind == HlDressing.Kind.Shutter) shut.Add(it.Colour.linear);
            Assert.IsTrue(AllIn(ColoursOf(dr.transform, " shutters"), shut), label + ": shutter colours are .linear");
            // State red and cream trims, crates and cables
            var stripes = 0; foreach (var it in dr.Items) if (it.State && it.Colour == BuildingKinds.StateRed) stripes++;
            if (stripes > 0) Assert.IsTrue(ColoursOf(dr.transform, " lit").Exists(c => Same(c, BuildingKinds.StateRed.linear)), label + ": State red is emitted .linear");
            var crate = new HashSet<Color>(); foreach (var it in dr.Items) if (it.Kind == HlDressing.Kind.Crate) crate.Add(it.Colour.linear);
            foreach (var mf in dr.transform.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.name == "hl crate") Assert.IsTrue(AllIn(new List<Color>(mf.sharedMesh.colors), crate), label + ": crate colours are .linear");
            var cable = new HashSet<Color>(); foreach (var it in dr.Items) if (it.Kind == HlDressing.Kind.Cable) cable.Add(it.Colour.linear);
            foreach (var lr in dr.transform.GetComponentsInChildren<LineRenderer>(true)) Assert.IsTrue(AllIn(new List<Color> { lr.startColor }, cable, 0.005f), label + ": cable colours are .linear");
        }

        [Test]
        public void Colours_EveryDressingMeshIsEmittedLinearWhateverTheSwitchesAre()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                var combos = new (string label, System.Action set)[]
                {
                    ("all on", () => LookProfile.SetAll(true)), ("all off", () => LookProfile.SetAll(false)),
                    ("decals off", () => { LookProfile.SetAll(true); LookProfile.Set("decals", false); }),
                    ("kinds off", () => { LookProfile.SetAll(true); LookProfile.Set("kinds", false); }),
                    ("signrule off", () => { LookProfile.SetAll(true); LookProfile.Set("signrule", false); }),
                };
                foreach (var (label, set) in combos) { set(); dr.Build(D(4), 4); CheckBuiltColours(dr, label); }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Colours_ADecalOnTheRoadReadsWithinSixStepsAfterTheConversion()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(4), 4);
                float street = ValueOf(BoardPalette.District(RInk.Street, Color.magenta, Band.Avenue).linear.gamma);   // what the road shows on screen
                int n = 0;
                foreach (var mf in dr.transform.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.name.Contains(" decals")) continue;
                    foreach (var dc in dr.Decals)
                    {
                        if (dc.Kind != HlDressing.DecalKind.Patch) continue;
                        n++; Assert.LessOrEqual(Mathf.Abs(ValueOf(dc.Colour.linear.gamma) - street), 0.0601f);
                    }
                    break;
                }
                Assert.Greater(n, 0);
                // and the emitted colours are not the raw palette colours (a revert of the conversion fails here)
                foreach (var dc in dr.Decals) if (dc.Kind == HlDressing.DecalKind.Patch) { Assert.IsFalse(ColoursOf(dr.transform, " decals").Exists(c => Same(c, dc.Colour)), "unconverted patch colour found"); break; }
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- the look flip

        [Test]
        public void Look_SetRaisesChangedOnlyOnAChange()
        {
            int n = 0; System.Action h = () => n++;
            LookProfile.Changed += h;
            try
            {
                LookProfile.Set("decals", true); Assert.AreEqual(0, n, "already on");
                LookProfile.Set("decals", false); Assert.AreEqual(1, n);
                LookProfile.Set("decals", false); Assert.AreEqual(1, n, "repeated");
                LookProfile.SetAll(false); Assert.AreEqual(2, n);
                LookProfile.SetAll(false); Assert.AreEqual(2, n, "nothing changed");
            }
            finally { LookProfile.Changed -= h; }
        }

        [Test]
        public void Rebuild_KeepsFallenChunksBare()
        {
            var d = new District(4, new List<HlEvent>());
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(d, 4);
                int chunk = 0; foreach (var it in dr.Items) if (it.Chunk > District.GroundId && it.Kind == HlDressing.Kind.Shutter) { chunk = it.Chunk; break; }
                Assert.Greater(chunk, 0);
                dr.OnChunkGone(chunk);
                dr.Rebuild();
                Assert.IsTrue(dr.IsGone(chunk), "still gone after a rebuild");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
