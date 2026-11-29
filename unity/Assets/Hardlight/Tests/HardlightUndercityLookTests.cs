using System.Collections.Generic;
using System.IO;
using System.Text;
using Hardlight.Gen;
using Hardlight.Kitbash;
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
        static readonly string WordFile = "Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json", WordList = "../content/text/_proposed/2026-11-22-undercity-sign-words.json";

        sealed class Sweep
        {
            public readonly Dictionary<string, List<string>> Fails = new Dictionary<string, List<string>>();
            public int Signs, ShopBays, Pieces, Frames, Clusters, Lines, Mouths, Overhead, Stacked, Piles;
            public void Fail(string rule, int seed, string what)
            {
                if (!Fails.TryGetValue(rule, out var l)) Fails[rule] = l = new List<string>();
                if (l.Count < 6) l.Add("seed " + seed + ": " + what);
                else if (l.Count == 6) l.Add("...");
            }
            public void Pass(string rule) { if (Fails.TryGetValue(rule, out var l) && l.Count > 0) { Assert.Fail(rule + "\n" + string.Join("\n", l)); } }
        }

        static Sweep sweep;
        static UcSignFont fileFont;
        static UcSignFont FileFont => fileFont ??= UcSignFont.Parse(File.ReadAllText(WordFile));

        static Sweep Run()
        {
            if (sweep != null) return sweep;
            var s = new Sweep();
            var list = new List<UcPiece>();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var lv = RaidGen.Generate(seed, 1);
                list.Clear();
                s.ShopBays += UndercityPlan.PlaceInto(lv, null, seed, FileFont, list);
                s.Pieces += list.Count;
                Check(s, seed, lv, list);
            }
            return sweep = s;
        }

        // S7 overhead layer: 9.5 m or more over the floor (a tarp's cloth included), both ends in a wall voxel, nothing solid along the sag.
        static void CheckOverhead(Sweep s, int seed, VoxelGrid g, in UcPiece p)
        {
            float lowest = float.MaxValue;
            for (int k = 0; k <= 20; k++)
            {
                var q = UndercityDressing.LineAt(p, k / 20f);
                lowest = Mathf.Min(lowest, q.y - p.Size.y * 1.1f);
                if ((p.End - p.Pos).magnitude * Mathf.Min(k, 20 - k) / 20f > 1.2f && g.Get(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), Mathf.FloorToInt(q.z)) != 0) s.Fail("overhead", seed, "line through a solid at " + q);
            }
            float floorMin = UndercityPlan.MarketNear(Mathf.FloorToInt((p.Pos.x + p.End.x) * 0.5f), Mathf.FloorToInt((p.Pos.z + p.End.z) * 0.5f)) ? UndercityPlan.MarketLow : UndercityPlan.HangLow;   // round 8: the market streets' strings hang from 9.2 m
            if (lowest < floorMin - 1e-3f) s.Fail("overhead", seed, "overhead piece down to " + lowest + " m");
            foreach (var e in new[] { p.Pos, p.End })
            {
                bool tied = false;
                int ex = Mathf.FloorToInt(e.x), ey = Mathf.FloorToInt(e.y), ez = Mathf.FloorToInt(e.z);
                for (int dx = -1; dx <= 1 && !tied; dx++) for (int dy = -1; dy <= 1 && !tied; dy++) for (int dz = -1; dz <= 1 && !tied; dz++)
                {
                    if (g.Get(ex + dx, ey + dy, ez + dz) == 0) continue;
                    float ox = Mathf.Max(ex + dx - e.x, 0f, e.x - (ex + dx + 1)), oy = Mathf.Max(ey + dy - e.y, 0f, e.y - (ey + dy + 1)), oz = Mathf.Max(ez + dz - e.z, 0f, e.z - (ez + dz + 1));
                    if (ox * ox + oy * oy + oz * oz <= 0.35f * 0.35f) tied = true;
                }
                if (!tied) s.Fail("overhead", seed, "end at " + e + " is not tied to a wall voxel (0.35 m)");
            }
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
                if ((p.Band == UcBand.Stall || p.Band == UcBand.Blade) && !(p.Band == UcBand.Blade && p.Big)) s.Signs++;   // S7: a corner stack's blades (Big) are counted by their own rule
                if (p.Band == UcBand.RoofClutter) { s.Clusters++; perRoof[p.Group] = perRoof.TryGetValue(p.Group, out var n) ? n + 1 : 1; }
                if (p.Band == UcBand.Line) s.Lines++;
                if (UndercityPlan.IsOverhead(p)) { s.Overhead++; CheckOverhead(s, seed, g, p); }
                if (p.Band == UcBand.Blade && p.Big) { s.Stacked++; if (p.Bottom - p.Floor < UndercityPlan.BladeLo - 1e-3f) s.Fail("stack", seed, "stack blade from " + (p.Bottom - p.Floor) + " m"); }

                // each sign inside its height band
                float lo = p.Bottom - p.Floor, hi = p.Top - p.Floor;
                if (p.Band == UcBand.Stall && (lo < UndercityPlan.StallLo - 1e-3f || hi > UndercityPlan.StallHi + 1e-3f)) s.Fail("heights", seed, p.Shape + " stall " + lo + ".." + hi);
                if (p.Band == UcBand.Blade && !p.Big && (lo < UndercityPlan.BladeLo - 1e-3f || hi > UndercityPlan.BladeHi + 1e-3f)) s.Fail("heights", seed, p.Shape + " blade " + lo + ".." + hi);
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

                // ASSET-101 r2: signs say words from the list only, of their shop's kinds; State notices none
                if (p.Shape == UcShape.StateNotice) { if (p.Words != null) s.Fail("words", seed, "a State notice with shop words"); }
                else if (p.IsSign) CheckWords(s, seed, p);

                // mouths: a ground floor facing a street, never a vault door face or a camera's wall
                if (p.Shape == UcShape.MouthGlow)
                {
                    s.Mouths++;
                    int nx = p.Cx + DX[p.Dir], nz = p.Cz + DZ[p.Dir];
                    for (int k = 0; k < p.Cy; k++) if (g.Get(nx, k, nz) == 0) { s.Fail("mouths", seed, "mouth over a deck at y " + p.Cy); break; }
                    if (HlDressing.FreeRun(g, p.Cx, p.Cy, p.Cz, p.Dir) < UndercityPlan.LaneWidth && !UndercityPlan.InLaneZone(p.Cx, p.Cz)) s.Fail("mouths", seed, "mouth on an alley");
                    foreach (var v in vaults) if (D2(v, p.Pos.x, p.Pos.z) < UndercityPlan.VaultKeep - 2f) s.Fail("mouths", seed, "mouth by a vault door");
                    foreach (var c in cams) if (D2(c, p.Pos.x, p.Pos.z) < UndercityPlan.CameraKeep - 2f) s.Fail("mouths", seed, "mouth under a camera");
                }

                // roof clusters: inside their roof, 2 m back from its edge
                if (p.Band == UcBand.RoofClutter || p.Band == UcBand.Roof)
                {
                    float hx = p.Band == UcBand.Roof && p.Dir >= 2 ? p.Size.x * 0.5f : p.Band == UcBand.Roof ? p.Size.z * 0.5f : p.Size.x * 0.5f;
                    float hz = p.Band == UcBand.Roof && p.Dir >= 2 ? p.Size.z * 0.5f : p.Band == UcBand.Roof ? p.Size.x * 0.5f : p.Size.z * 0.5f;
                    float sb = p.Group >= UndercityPlan.KitGroup ? UndercityPlan.KitSetBack : UndercityPlan.SetBack;   // S7: a slum kit roof's flat is 3 to 5 m across, its pieces keep half a metre back
                    int x0 = Mathf.FloorToInt(p.Pos.x - hx - sb + 1e-3f), x1 = Mathf.CeilToInt(p.Pos.x + hx + sb - 1e-3f);
                    int z0 = Mathf.FloorToInt(p.Pos.z - hz - sb + 1e-3f), z1 = Mathf.CeilToInt(p.Pos.z + hz + sb - 1e-3f);
                    bool inside = true;
                    for (int z = z0; z < z1 && inside; z++)
                        for (int x = x0; x < x1 && inside; x++)
                            if (g.Get(x, p.Cy, z) == 0 || g.Get(x, p.Cy + 1, z) != 0) inside = false;
                    if (!inside) s.Fail("roofs", seed, p.Shape + " at " + p.Pos + " not " + sb + " m inside its roof");
                }

                // nothing over a street below 12 m but wall signs: lines keep 12 m over everything under their sag
                if (p.Band == UcBand.Line && !UndercityPlan.IsOverhead(p) && !UndercityPlan.IsMarketStall(p) && !UndercityPlan.IsGroundMark(p) && !UndercityPlan.IsLaneWall(p))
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
            foreach (var kv in perRoof) if (kv.Value < (kv.Key >= UndercityPlan.KitGroup ? 1 : UndercityPlan.MinClusters) || kv.Value > UndercityPlan.MaxClusters) s.Fail("roofcount", seed, "roof " + kv.Key + " has " + kv.Value + " clusters");
        }

        static void CheckWords(Sweep s, int seed, in UcPiece p)
        {
            var f = FileFont;
            if (p.Words == null || p.Words.Length != (p.Shape == UcShape.SignBladeStack ? 3 : 1)) { s.Fail("words", seed, p.Shape + " with " + (p.Words == null ? 0 : p.Words.Length) + " words"); return; }
            bool vertical = p.Shape == UcShape.SignBlade || p.Shape == UcShape.SignBladeStack;
            foreach (int id in p.Words)
            {
                if (id < 0 || id >= f.Count) { s.Fail("words", seed, p.Shape + " word " + id); continue; }
                var w = f.Words[id];
                UcWordKind a = UndercityPlan.WordKind(p.Shop, UcColour.Repair, 0), b = UndercityPlan.WordKind(p.Shop, UcColour.Repair, 99), c = UndercityPlan.WordKind(p.Shop, UcColour.Salvage, 99);
                if (w.Kind != a && w.Kind != b && w.Kind != c) s.Fail("words", seed, p.Shop + " shop says " + w.Kind + " word " + w.En);
                if (UndercityPlan.Common(p.Shape) && w.Flagged) s.Fail("words", seed, p.Shape + " (a common sign) says flagged " + w.En);
                if (w.Kr0 && (p.Shape != UcShape.SignGrille || p.Script != UcScript.En)) s.Fail("words", seed, "kr0 on a " + p.Shape + " in " + p.Script);
                if ((vertical || p.Shape == UcShape.SignRound) && (p.Script != UcScript.Zh || w.ZhLatin)) s.Fail("words", seed, p.Shape + " sets " + w.En + " in " + p.Script);
                if (p.Script == UcScript.En && w.En.Length > UndercityPlan.MaxEn(p.Shape)) s.Fail("words", seed, w.En + " too long for a " + p.Shape);
                if (p.Script == UcScript.Both && !(p.Shape == UcShape.RoofFrame && p.Big)) s.Fail("words", seed, "both lines on a " + p.Shape);
                if (KitbashNames.Banned(w.En) != null) s.Fail("words", seed, "a BMS word: " + w.En);
            }
        }

        // ---- placement rules (seeds 1 to 300)

        [Test] public void Signs_AllThreeHeightBandsOnEverySeed() => Run().Pass("threebands");

        // The map that ships (Resources/Maps/undercity.json, the one the game loads): the authored level goes through the same UndercityPlan.Place as a
        // seed does, so the three bands, the roof-frame rules (2 m inside the roof, 12 m over the street) and the height bands hold on it at full strength.
        [Test]
        public void Signs_OnTheAuthoredUndercity_AllThreeBandsAndEveryRoofFrameInsideItsRoof()
        {
            var lv = Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, Hardlight.Gen.Maps.AuthoredMap.MapSeed);
            var s = new Sweep(); var list = new List<UcPiece>();
            UndercityPlan.PlaceInto(lv, null, Hardlight.Gen.Maps.AuthoredMap.MapSeed, FileFont, list);
            Check(s, Hardlight.Gen.Maps.AuthoredMap.MapSeed, lv, list);
            Assert.Greater(s.Frames, 0, "the shipped map carries roof-band signs");
            s.Pass("threebands"); s.Pass("roofs"); s.Pass("heights");
        }
        [Test] public void Signs_EachInsideItsHeightBand() => Run().Pass("heights");
        [Test] public void Signs_NoneInsideTheLaneAndBladesAtMost1_2mProud() => Run().Pass("lane");
        [Test] public void Signs_ColourRolesKeepRedOffCommerceAndPinkInsideTheAllowance() => Run().Pass("colour");
        [Test] public void Signs_WordsOnlyFromTheListByShopKind() => Run().Pass("words");
        [Test] public void Mouths_OnlyOnStreetFacingGroundFloorsNeverVaultOrCamera() { var s = Run(); s.Pass("mouths"); Assert.Greater(s.Mouths, Seeds * 20, "lit mouths line the streets"); }
        [Test] public void Roofs_ClustersAndFramesInsideTheirRoofTwoMetresBack() { var s = Run(); s.Pass("roofs"); Assert.Greater(s.Clusters, Seeds * 20); }
        [Test] public void Roofs_TwoToFourClustersARoof() => Run().Pass("roofcount");
        [Test] public void Lines_NothingOverAStreetBelow12mButWallSigns() { var s = Run(); s.Pass("over"); Assert.Greater(s.Lines, 0, "some roofs are strung"); }
        [Test] public void Band_OnlyTheUndercityIsDressed() => Run().Pass("band");
        [Test] public void Overhead_CablesLaundryTarpsAndLightsHangAbove95mTiedToWallsThroughNoSolid() { var s = Run(); s.Pass("overhead"); Assert.Greater(s.Overhead, Seeds * 80, "the slum streets are strung"); }
        [Test] public void Stacks_TwoToFourBladesHighOnTheCornersFromFourMetresUp() { var s = Run(); s.Pass("stack"); Assert.Greater(s.Stacked, Seeds * 20); }

        [Test]
        public void Signs_TwoToThreePer8mOfShopFrontage()
        {
            var s = Run();
            float per8 = s.Signs * 2f / Mathf.Max(1, s.ShopBays);
            Assert.That(per8, Is.InRange(2f, 3f), s.Signs + " signs on " + s.ShopBays + " shop bays");
        }

        [Test]
        public void Words_ATwoWordFileStillBuilds()
        {
            var two = UcSignFont.Parse("{\"words\":[{\"kind\":\"food\",\"en\":\"TEA\",\"zh\":\"茶\",\"flagged\":false},{\"kind\":\"crew\",\"en\":\"kr0\",\"zh\":\"kr0\",\"flagged\":true}],\"glyphs\":[]}");
            Assert.AreEqual(2, two.Count); Assert.AreEqual(1, two.Of(UcWordKind.Food).Count); Assert.IsTrue(two.Words[1].Kr0 && two.Words[1].ZhLatin);
            var list = UndercityPlan.Place(RaidGen.Generate(5, 1), null, 5, two);
            int food = 0, kr0 = 0;
            foreach (var p in list)
            {
                if (!p.IsSign || p.Words == null) continue;
                foreach (int id in p.Words) Assert.That(id, Is.InRange(0, 1));
                if (p.Words[0] == 0) food++; else { kr0++; Assert.AreEqual(UcShape.SignGrille, p.Shape, "kr0 only on a grille"); }
            }
            Assert.Greater(food, 20);
        }

        [Test]
        public void Words_ShippedFileIsTheWordListWithEveryGlyph()
        {
            // the lore-writer's list, entry by entry in its order (kinds food .. crew): en, zh and whether it is flagged
            var src = File.ReadAllText(WordList);
            var ms = System.Text.RegularExpressions.Regex.Matches(src, "\\{\\s*\"en\":\\s*\"([^\"]*)\",\\s*\"zh\":\\s*\"([^\"]*)\"(?:[^}]*?(\"flag\"))?[^}]*\\}");
            Assert.AreEqual(ms.Count, FileFont.Count, "every word of the list, nothing else");
            for (int i = 0; i < ms.Count; i++)
            {
                var w = FileFont.Words[i];
                Assert.AreEqual(ms[i].Groups[1].Value, w.En); Assert.AreEqual(ms[i].Groups[2].Value, w.Zh);
                Assert.AreEqual(ms[i].Groups[3].Success, w.Flagged, w.En + " flag");
                Assert.IsTrue(FileFont.Covers(w.En) && FileFont.Covers(w.Zh), w.En + ": every character has a glyph");
                Assert.LessOrEqual(w.En.Length, 10); Assert.LessOrEqual(w.Zh.Length, 4);
                Assert.IsNull(KitbashNames.Banned(w.En), "no BigMediumSmall sign word: " + w.En);
            }
            foreach (UcWordKind k in System.Enum.GetValues(typeof(UcWordKind)))
            {
                Assert.GreaterOrEqual(FileFont.Of(k).Count, 6, k + " has words");
                int plain = 0; foreach (int i in FileFont.Of(k)) if (!FileFont.Words[i].Flagged && !FileFont.Words[i].ZhLatin) plain++;
                Assert.GreaterOrEqual(plain, 3, k + ": unflagged words for the common signs");
            }
            Assert.AreEqual(FileFont.Count, UndercityPlan.Font.Count, "Resources load");
            Assert.IsTrue(FileFont.TryGlyph('麵', out var g) && g.Ink && g.T.Length % 3 == 0, "a glyph is triangles");
            foreach (int t in g.T) Assert.That(t, Is.InRange(0, g.V.Length - 1));
            Assert.That(g.Adv, Is.EqualTo(1f).Within(1e-3f), "a CJK character is 1 em wide");
            StringAssert.Contains("Noto Sans CJK HK", FileFont.FontName);
            Assert.IsTrue(File.Exists("Assets/Hardlight/Runtime/Resources/Undercity/OFL-NotoSansCJK.txt"), "the font's licence ships beside it");
        }

        [Test]
        public void Words_KindsByShop()
        {
            Assert.AreEqual(UcWordKind.Food, UndercityPlan.WordKind(UcShop.Food, UcColour.Food, 0)); Assert.AreEqual(UcWordKind.Market, UndercityPlan.WordKind(UcShop.Food, UcColour.Food, 99));
            Assert.AreEqual(UcWordKind.Clinic, UndercityPlan.WordKind(UcShop.Repair, UcColour.Repair, 99)); Assert.AreEqual(UcWordKind.Pawn, UndercityPlan.WordKind(UcShop.Repair, UcColour.Salvage, 99));
            Assert.AreEqual(UcWordKind.Hotel, UndercityPlan.WordKind(UcShop.Bar, UcColour.Bar, 99)); Assert.AreEqual(UcWordKind.Crew, UndercityPlan.WordKind(UcShop.Crew, UcColour.Crew, 5));
            Assert.AreEqual(0, UndercityPlan.MaxEn(UcShape.SignBlade)); Assert.AreEqual(0, UndercityPlan.MaxEn(UcShape.SignRound));
        }

        [Test]
        public void Place_SameSeedSameList()
        {
            var lv = RaidGen.Generate(7, 1);
            var a = UndercityPlan.Place(lv, null, 7, FileFont);
            var b = UndercityPlan.Place(RaidGen.Generate(7, 1), null, 7, FileFont);
            Assert.AreEqual(Fingerprint(a), Fingerprint(b));
            Assert.AreNotEqual(Fingerprint(a), Fingerprint(UndercityPlan.Place(lv, null, 8, FileFont)), "the seed moves it");
        }

        [Test]
        public void Place_TheFoundryAndTheArenaPlaceNone()
        {
            Assert.AreEqual(0, UndercityPlan.Place(FoundryGen.Generate(3, 1, DistrictProfile.Foundry, 2).Level, null, 3, FileFont).Count);
            Assert.AreEqual(0, UndercityPlan.Place(ArenaGen.Generate(3).Level, null, 3, FileFont).Count);
        }

        [Test]
        public void Place_PiecesRideTheirDistrictChunk()
        {
            var d = new District(4, new List<HlEvent>());
            var list = UndercityPlan.Place(d, 4, FileFont);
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
        const string DressingPin = "701923:be431e43"   /* re-pinned 2026-11-24 (final pin pass, main 474c14b5): the look rounds after the map (S1, S7, S9); no dressing rule changed; was 679626:3a73ff63 */   /* re-pinned 2026-11-24 (final pin pass): S6's map rework c9be609d; no dressing rule changed; was 492364:06619a0c */   /* re-pinned 2026-11-23 (GDD-D196, the authored 768 x 512 map under HlDressing; no dressing rule changed); was 184240:5d9d25dc; before: */   /* re-recorded 2026-11-23 (Undercity pass B): the new massing under HlDressing; was 202472:55109295 */, RoofsPin = "2037:3818adbb"   /* re-pinned 2026-11-24 (final pin pass): the look rounds after the map (S7 roofs); no roof rule changed; was 2284:ce9779f4 */;   // re-recorded 2026-11-23 (Undercity pass B): the new roofs; was 1936:6c5f4a1f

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
                if (p.Words != null) { sb.Append(':').Append((int)p.Script); foreach (int g in p.Words) sb.Append('.').Append(g); }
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
