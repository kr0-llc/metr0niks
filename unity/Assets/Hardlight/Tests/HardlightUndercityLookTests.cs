using System.Collections.Generic;
using System.IO;
using System.Text;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Undercity visible pass, sub-slice A (BOARD.md "Undercity visible pass: plan", 2026-11-22): UndercityPlan's pure placement over the
    // Undercity seeds 1 to 300, one rule per test, and the `look undercity` switch. View rules only: nothing here reads or writes the sim.
    // The sweep runs once (about 75 s) and keeps each rule's first failures; the tests read it.
    public class HardlightUndercityLookTests
    {
        const int Seeds = 300;
        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };
        static readonly string GlyphFile = "Assets/Hardlight/Runtime/Resources/Undercity/sign-glyphs.json";

        sealed class Sweep
        {
            public readonly Dictionary<string, List<string>> Fails = new Dictionary<string, List<string>>();
            public int Signs, ShopBays, Pieces, Frames, Clusters, Lines, Mouths;
            public void Fail(string rule, int seed, string what)
            {
                if (!Fails.TryGetValue(rule, out var l)) Fails[rule] = l = new List<string>();
                if (l.Count < 6) l.Add("seed " + seed + ": " + what);
                else if (l.Count == 6) l.Add("...");
            }
            public void Pass(string rule) { if (Fails.TryGetValue(rule, out var l) && l.Count > 0) Assert.Fail(rule + "\n" + string.Join("\n", l)); }
        }

        static Sweep sweep;
        static UndercityPlan.UcGlyphSet fileGlyphs;
        static UndercityPlan.UcGlyphSet FileGlyphs => fileGlyphs ??= UndercityPlan.UcGlyphSet.Parse(File.ReadAllText(GlyphFile));

        static Sweep Run()
        {
            if (sweep != null) return sweep;
            var s = new Sweep();
            var list = new List<UcPiece>();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed, 1);
                list.Clear();
                s.ShopBays += UndercityPlan.PlaceInto(lv, null, seed, FileGlyphs, list);
                s.Pieces += list.Count;
                Check(s, seed, lv, list);
            }
            return sweep = s;
        }

        static float D2(Vector2 a, float x, float z) => Mathf.Sqrt((a.x - x) * (a.x - x) + (a.y - z) * (a.y - z));

        static void Check(Sweep s, int seed, RaidLevel lv, List<UcPiece> list)
        {
            var g = lv.Grid;
            bool stall = false, blade = false, roof = false;
            var vaults = new List<Vector2>(); var cams = new List<Vector2>();
            foreach (var m in lv.Marks)
            {
                if (m.Kind == MarkKind.Vault) vaults.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
                if (m.Kind == MarkKind.Camera) cams.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
            }
            var perRoof = new Dictionary<int, int>();
            foreach (var p in list)
            {
                // the Undercity band only
                if (p.Cx >= lv.AvA) s.Fail("band", seed, p.Shape + " at x " + p.Cx + " past AvA " + lv.AvA);
                if (p.Band == UcBand.Stall) stall = true;
                if (p.Band == UcBand.Blade) blade = true;
                if (p.Band == UcBand.Roof) { roof = true; s.Frames++; }
                if (p.Band == UcBand.Stall || p.Band == UcBand.Blade) s.Signs++;
                if (p.Band == UcBand.RoofClutter) { s.Clusters++; perRoof[p.Group] = perRoof.TryGetValue(p.Group, out var n) ? n + 1 : 1; }
                if (p.Band == UcBand.Line) s.Lines++;

                // each sign inside its height band
                float lo = p.Bottom - p.Floor, hi = p.Top - p.Floor;
                if (p.Band == UcBand.Stall && (lo < UndercityPlan.StallLo - 1e-3f || hi > UndercityPlan.StallHi + 1e-3f)) s.Fail("heights", seed, p.Shape + " stall " + lo + ".." + hi);
                if (p.Band == UcBand.Blade && (lo < UndercityPlan.BladeLo - 1e-3f || hi > UndercityPlan.BladeHi + 1e-3f)) s.Fail("heights", seed, p.Shape + " blade " + lo + ".." + hi);
                if (p.Band == UcBand.Roof && lo < UndercityPlan.RoofLo - 1e-3f) s.Fail("heights", seed, "roof frame " + lo + " over the street");

                // proud caps and the 16 m lane: a wall piece's tip stays in the kerb outside the lane
                if (p.Band == UcBand.Stall && p.Proud > UndercityPlan.StallProud + 1e-4f) s.Fail("lane", seed, "stall " + p.Proud + " proud");
                if (p.Band == UcBand.Blade && p.Proud > UndercityPlan.BladeProud + 1e-4f) s.Fail("lane", seed, "blade " + p.Proud + " proud");
                if (p.Band == UcBand.Stall || p.Band == UcBand.Blade || p.Band == UcBand.Mouth)
                {
                    int free = HlDressing.FreeRun(g, p.Cx, p.Cy, p.Cz, p.Dir);
                    if (p.Proud > UndercityPlan.Kerb(free) + 1e-4f) s.Fail("lane", seed, p.Shape + " " + p.Proud + " m out on a " + free + " m street");
                    // the tip measured from the piece itself: centre plus half its depth, from the wall face
                    var face = new Vector3(p.Cx + 0.5f, 0, p.Cz + 0.5f) + p.Normal * 0.5f;
                    float tip = Vector3.Dot(new Vector3(p.Pos.x, 0, p.Pos.z) - face, p.Normal) + p.Size.z * 0.5f;
                    if (Mathf.Abs(tip - p.Proud) > 1e-3f) s.Fail("lane", seed, p.Shape + " tip " + tip + " but Proud " + p.Proud);
                }

                // colour roles: red never on commerce, State never pink or cyan, pink and cyan inside the shop-neon allowance
                if (p.IsSign)
                {
                    if (p.Shape == UcShape.StateNotice && (p.Colour != UcColour.StateRed || p.Lit)) s.Fail("colour", seed, "State notice " + p.Colour + " lit " + p.Lit);
                    if (p.Shape != UcShape.StateNotice && !UndercityPlan.Commerce(p.Colour)) s.Fail("colour", seed, p.Shape + " in " + p.Colour);
                    if (p.Band != UcBand.Roof && (p.Colour == UcColour.Crew || p.Colour == UcColour.Repair))
                    {
                        int wall = 0; while (g.Get(p.Cx, p.Cy + wall, p.Cz) != 0) wall++;
                        var bk = BuildingKinds.Of(Band.Undercity, BuildingKinds.WallByte(g, p.Cx, p.Cy, p.Cz, wall));
                        if (!BuildingKinds.NeonAllowed(BuildingKinds.BandOf(lv, p.Cx), bk)) s.Fail("colour", seed, p.Colour + " on a " + bk + " wall");
                    }
                }

                // glyph ids only from the JSON
                if (p.Glyphs != null) foreach (int id in p.Glyphs) if (id < 0 || id >= FileGlyphs.Count) s.Fail("glyphs", seed, p.Shape + " glyph " + id);
                if (p.IsSign && (p.Glyphs == null || p.Glyphs.Length == 0)) s.Fail("glyphs", seed, p.Shape + " with no glyphs");

                // mouths: a ground floor facing a street, never a vault door face or a camera's wall
                if (p.Shape == UcShape.MouthGlow)
                {
                    s.Mouths++;
                    int nx = p.Cx + DX[p.Dir], nz = p.Cz + DZ[p.Dir];
                    for (int k = 0; k < p.Cy; k++) if (g.Get(nx, k, nz) == 0) { s.Fail("mouths", seed, "mouth over a deck at y " + p.Cy); break; }
                    if (HlDressing.FreeRun(g, p.Cx, p.Cy, p.Cz, p.Dir) < UndercityPlan.LaneWidth) s.Fail("mouths", seed, "mouth on an alley");
                    foreach (var v in vaults) if (D2(v, p.Pos.x, p.Pos.z) < UndercityPlan.VaultKeep - 2f) s.Fail("mouths", seed, "mouth by a vault door");
                    foreach (var c in cams) if (D2(c, p.Pos.x, p.Pos.z) < UndercityPlan.CameraKeep - 2f) s.Fail("mouths", seed, "mouth under a camera");
                }

                // roof clusters: inside their roof, 2 m back from its edge
                if (p.Band == UcBand.RoofClutter || p.Band == UcBand.Roof)
                {
                    float hx = p.Band == UcBand.Roof && p.Dir >= 2 ? p.Size.x * 0.5f : p.Band == UcBand.Roof ? p.Size.z * 0.5f : p.Size.x * 0.5f;
                    float hz = p.Band == UcBand.Roof && p.Dir >= 2 ? p.Size.z * 0.5f : p.Band == UcBand.Roof ? p.Size.x * 0.5f : p.Size.z * 0.5f;
                    int x0 = Mathf.FloorToInt(p.Pos.x - hx - UndercityPlan.SetBack + 1e-3f), x1 = Mathf.CeilToInt(p.Pos.x + hx + UndercityPlan.SetBack - 1e-3f);
                    int z0 = Mathf.FloorToInt(p.Pos.z - hz - UndercityPlan.SetBack + 1e-3f), z1 = Mathf.CeilToInt(p.Pos.z + hz + UndercityPlan.SetBack - 1e-3f);
                    bool inside = true;
                    for (int z = z0; z < z1 && inside; z++)
                        for (int x = x0; x < x1 && inside; x++)
                            if (g.Get(x, p.Cy, z) == 0 || g.Get(x, p.Cy + 1, z) != 0) inside = false;
                    if (!inside) s.Fail("roofs", seed, p.Shape + " at " + p.Pos + " not 2 m inside its roof");
                }

                // nothing over a street below 12 m but wall signs: lines keep 12 m over everything under their sag
                if (p.Band == UcBand.Line)
                {
                    float low = Mathf.Min(p.Pos.y, p.End.y) - p.Sag;
                    if (p.Size.x < UndercityPlan.LineGauge - 1e-4f) s.Fail("over", seed, "line gauge " + p.Size.x);
                    int steps = Mathf.CeilToInt((p.End - p.Pos).magnitude);
                    for (int k = 1; k < steps; k++)
                    {
                        var q = Vector3.Lerp(p.Pos, p.End, k / (float)steps);
                        int x = Mathf.FloorToInt(q.x), z = Mathf.FloorToInt(q.z);
                        int y = Mathf.FloorToInt(low); while (y > 0 && g.Get(x, y, z) == 0) y--;
                        if (g.Get(x, y, z) == 0) continue;
                        bool onRoof = y >= Mathf.Min(p.Pos.y, p.End.y) - 3f;   // the line's own roof under its anchor
                        if (!onRoof && low - (y + 1) < UndercityPlan.LineClear - 1e-3f) { s.Fail("over", seed, "line " + (low - (y + 1)) + " m over a floor"); break; }
                    }
                }
            }
            if (!stall || !blade || !roof) s.Fail("threebands", seed, "stall " + stall + " blade " + blade + " roof " + roof);
            foreach (var kv in perRoof) if (kv.Value < UndercityPlan.MinClusters || kv.Value > UndercityPlan.MaxClusters) s.Fail("roofcount", seed, "roof " + kv.Key + " has " + kv.Value + " clusters");
        }

        // ---- placement rules (seeds 1 to 300)

        [Test] public void Signs_AllThreeHeightBandsOnEverySeed() => Run().Pass("threebands");
        [Test] public void Signs_EachInsideItsHeightBand() => Run().Pass("heights");
        [Test] public void Signs_NoneInsideTheLaneAndBladesAtMost1_2mProud() => Run().Pass("lane");
        [Test] public void Signs_ColourRolesKeepRedOffCommerceAndPinkInsideTheAllowance() => Run().Pass("colour");
        [Test] public void Signs_GlyphIdsOnlyFromTheJson() => Run().Pass("glyphs");
        [Test] public void Mouths_OnlyOnStreetFacingGroundFloorsNeverVaultOrCamera() { var s = Run(); s.Pass("mouths"); Assert.Greater(s.Mouths, Seeds * 20, "lit mouths line the streets"); }
        [Test] public void Roofs_ClustersAndFramesInsideTheirRoofTwoMetresBack() { var s = Run(); s.Pass("roofs"); Assert.Greater(s.Clusters, Seeds * 20); }
        [Test] public void Roofs_TwoToFourClustersARoof() => Run().Pass("roofcount");
        [Test] public void Lines_NothingOverAStreetBelow12mButWallSigns() { var s = Run(); s.Pass("over"); Assert.Greater(s.Lines, 0, "some roofs are strung"); }
        [Test] public void Band_OnlyTheUndercityIsDressed() => Run().Pass("band");

        [Test]
        public void Signs_TwoToThreePer8mOfShopFrontage()
        {
            var s = Run();
            float per8 = s.Signs * 2f / Mathf.Max(1, s.ShopBays);
            Assert.That(per8, Is.InRange(2f, 3f), s.Signs + " signs on " + s.ShopBays + " shop bays");
        }

        [Test]
        public void Glyphs_TwoGlyphJsonStillBuilds()
        {
            var two = UndercityPlan.UcGlyphSet.Parse("[[[[0,0],[2,2]]],[[[0,2],[2,0]],[[1,0],[1,2]]]]");
            Assert.AreEqual(2, two.Count); Assert.AreEqual(2, two.Strokes(1).Length);
            var lv = RaidGen.Generate(5, 1);
            var list = UndercityPlan.Place(lv, null, 5, two);
            int signs = 0;
            foreach (var p in list) if (p.IsSign) { signs++; foreach (int id in p.Glyphs) Assert.That(id, Is.InRange(0, 1)); }
            Assert.Greater(signs, 50);
        }

        [Test]
        public void Glyphs_ShippedJsonIsTheAsset101Script()
        {
            Assert.AreEqual(24, FileGlyphs.Count, "ASSET-101 r1: 24 glyphs");
            Assert.AreEqual(File.ReadAllText(GlyphFile).Trim(), File.ReadAllText("../art/drafts/ASSET-101/r1/candidates.json").Trim(), "a copy of candidates.json");
            Assert.AreEqual(24, UndercityPlan.Glyphs.Count, "Resources load");
            for (int i = 0; i < FileGlyphs.Count; i++)
                foreach (var st in FileGlyphs.Strokes(i)) { Assert.AreEqual(0, st.Length % 2); foreach (int v in st) Assert.That(v, Is.InRange(0, 2)); }
        }

        [Test]
        public void Place_SameSeedSameList()
        {
            var lv = RaidGen.Generate(7, 1);
            var a = UndercityPlan.Place(lv, null, 7, FileGlyphs);
            var b = UndercityPlan.Place(RaidGen.Generate(7, 1), null, 7, FileGlyphs);
            Assert.AreEqual(Fingerprint(a), Fingerprint(b));
            Assert.AreNotEqual(Fingerprint(a), Fingerprint(UndercityPlan.Place(lv, null, 8, FileGlyphs)), "the seed moves it");
        }

        [Test]
        public void Place_TheFoundryAndTheArenaPlaceNone()
        {
            Assert.AreEqual(0, UndercityPlan.Place(FoundryGen.Generate(3, 1, DistrictProfile.Foundry, 2).Level, null, 3, FileGlyphs).Count);
            Assert.AreEqual(0, UndercityPlan.Place(ArenaGen.Generate(3).Level, null, 3, FileGlyphs).Count);
        }

        [Test]
        public void Place_PiecesRideTheirDistrictChunk()
        {
            var d = new District(4, new List<HlEvent>());
            var list = UndercityPlan.Place(d, 4, FileGlyphs);
            int bare = 0;
            foreach (var p in list) if (p.Band != UcBand.Ground && p.Chunk == 0) bare++;
            Assert.Less(bare, list.Count / 50 + 1, "every wall and roof piece hangs off a chunk");
        }

        // ---- the switch

        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() => LookProfile.SetAll(true);

        [Test]
        public void Look_UndercityOnByDefaultOutOfNamesAndOldTurnsItOff()
        {
            Assert.IsTrue(LookProfile.Undercity);
            CollectionAssert.DoesNotContain(LookProfile.Names, "undercity");
            StringAssert.Contains("undercity on", LookProfile.Describe());
            LookProfile.Set("undercity", false); Assert.IsFalse(LookProfile.Get("undercity")); StringAssert.Contains("undercity off", LookProfile.Describe());
            LookProfile.SetAll(true); Assert.IsTrue(LookProfile.Undercity);
            LookProfile.SetAll(false); Assert.IsFalse(LookProfile.Undercity);
        }

        // `look undercity off` is today's district exactly: HlDressing's items and roofs on seed 4, pinned before the pass (a85f5c09).
        const string DressingPin = "202472:55109295", RoofsPin = "1936:6c5f4a1f";

        [Test]
        public void Look_UndercityOffLeavesHlDressingByteEqualToToday()
        {
            var d = new District(4, new List<HlEvent>());
            LookProfile.Set("undercity", false);
            var items = HlDressing.Place(d, 4); var roofs = new List<HlDressing.Roof>(); HlDressing.PlaceRoofs(d, 4, roofs);
            string fi = Fingerprint(items), fr = Fingerprint(roofs);
            Assert.AreEqual(DressingPin, fi, "HlDressing.Place, seed 4");
            Assert.AreEqual(RoofsPin, fr, "HlDressing.PlaceRoofs, seed 4");
        }

        // ---- fingerprints (mm-rounded, so the same floats give the same text)

        static int Mm(float v) => Mathf.RoundToInt(v * 1000f);
        static string Hash(StringBuilder sb) { uint h = 2166136261u; foreach (char ch in sb.ToString()) { h ^= ch; h *= 16777619u; } return sb.Length + ":" + h.ToString("x8"); }

        static string Fingerprint(List<UcPiece> l)
        {
            var sb = new StringBuilder();
            foreach (var p in l)
            {
                sb.Append((int)p.Shape).Append(',').Append(Mm(p.Pos.x)).Append(',').Append(Mm(p.Pos.y)).Append(',').Append(Mm(p.Pos.z)).Append(',').Append(Mm(p.Size.x)).Append(',').Append(Mm(p.Size.y)).Append(',').Append(Mm(p.Size.z))
                  .Append(',').Append(p.Dir).Append(',').Append((int)p.Colour).Append(',').Append((int)p.Flicker).Append(',').Append(p.Chunk);
                if (p.Glyphs != null) foreach (int g in p.Glyphs) sb.Append('.').Append(g);
                sb.Append(';');
            }
            return Hash(sb);
        }

        static string Fingerprint(List<HlDressing.Item> l)
        {
            var sb = new StringBuilder();
            foreach (var it in l)
                sb.Append((int)it.Kind).Append(',').Append(Mm(it.Pos.x)).Append(',').Append(Mm(it.Pos.y)).Append(',').Append(Mm(it.Pos.z)).Append(',').Append(Mm(it.Size.x)).Append(',').Append(Mm(it.Size.y)).Append(',').Append(Mm(it.Size.z))
                  .Append(',').Append(it.Dir).Append(',').Append(it.Chunk).Append(',').Append(it.Chunk2).Append(',').Append(it.Glyph).Append(',').Append(it.Word).Append(',').Append(ColorUtility.ToHtmlStringRGBA(it.Colour)).Append(';');
            return Hash(sb);
        }

        static string Fingerprint(List<HlDressing.Roof> l)
        {
            var sb = new StringBuilder();
            foreach (var r in l)
                sb.Append((int)r.Kind).Append(',').Append((int)r.Prop).Append(',').Append(Mm(r.Pos.x)).Append(',').Append(Mm(r.Pos.y)).Append(',').Append(Mm(r.Pos.z)).Append(',').Append(Mm(r.Yaw)).Append(',').Append(r.Chunk).Append(',').Append(r.Second ? 1 : 0).Append(';');
            return Hash(sb);
        }
    }
}
