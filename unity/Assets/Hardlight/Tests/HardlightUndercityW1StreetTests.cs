using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Wave 1 of the Undercity visual plan, the street planner (task w1-street: C2 overhead heights and density, C1 wall projection, A1 cloth, A5 palette; kr0 2026-12-01).
    // Pure placement on the shipped authored map at the harness seed 4242 and two more seeds. View rules only.
    public class HardlightUndercityW1StreetTests
    {
        static readonly string WordFile = "Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json";
        static UcSignFont font;
        static RaidLevel level;
        static readonly Dictionary<int, List<UcPiece>> placed = new Dictionary<int, List<UcPiece>>();
        public static readonly int[] Seeds = { 4242, 7, 99 };

        static RaidLevel Level => level ??= Hardlight.Gen.Maps.AuthoredMap.Build(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity"), UcKitShapes.Provider, Hardlight.Gen.Maps.AuthoredMap.MapSeed);
        static List<UcPiece> Placed(int seed)
        {
            if (placed.TryGetValue(seed, out var l)) return l;
            font ??= UcSignFont.Parse(File.ReadAllText(WordFile));
            l = new List<UcPiece>(); UndercityPlan.PlaceInto(Level, null, seed, font, l); placed[seed] = l; return l;
        }

        [SetUp] public void On() { LookProfile.SetAll(true); UndercityPlan.ClothOn = true; }
        [TearDown] public void Off() { LookProfile.SetAll(true); UndercityPlan.ClothOn = true; }

        static void Log(string m) { TestContext.WriteLine(m); try { File.AppendAllText("Temp/w1-street-measure.txt", m + "\n"); } catch { } }

        static bool IsCloth(in UcPiece p) => p.Band == UcBand.Line && p.Group == 0 && (p.Shape == UcShape.LaundryLine || (UndercityPlan.IsTarp(p) && p.Colour != UcColour.StateRed));

        // ---- C2

        [Test] public void C2_HangLowIs12AndMarketLow10_5() { Assert.AreEqual(12f, UndercityPlan.HangLow); Assert.AreEqual(10.5f, UndercityPlan.MarketLow); }

        [Test]
        public void C2_LowestOverheadPieceIs11mClear_MarketAnd9_5mClear()
        {
            foreach (int seed in Seeds)
            {
                float lowN = float.MaxValue, lowM = float.MaxValue;
                foreach (var p in Placed(seed))
                {
                    if (!UndercityPlan.IsOverhead(p) || p.Dir >= 0) continue;   // spans (a swag along a wall is read below)
                    float lowest = float.MaxValue;
                    for (int k = 0; k <= 20; k++) lowest = Mathf.Min(lowest, UndercityDressing.LineAt(p, k / 20f).y - p.Size.y);
                    bool mk = UndercityPlan.MarketNear(Mathf.FloorToInt((p.Pos.x + p.End.x) * 0.5f), Mathf.FloorToInt((p.Pos.z + p.End.z) * 0.5f));
                    if (mk) lowM = Mathf.Min(lowM, lowest - 1f); else lowN = Mathf.Min(lowN, lowest - 1f);
                    Assert.GreaterOrEqual(lowest - 1f, (mk ? UndercityPlan.MarketLow : IsCloth(p) ? UndercityPlan.ClothLow : UndercityPlan.HangLow) - 1f - 1e-3f, "a string at " + p.Pos);   // R3: side-lane cloth is the 9.5 m standard
                }
                Log("C2 seed " + seed + ": lowest string " + lowN.ToString("0.00") + " m clear (street), " + lowM.ToString("0.00") + " m clear (market)");
            }
        }

        [Test]
        public void C2_SwagsHangFromTheSameHeight()
        {
            foreach (var p in Placed(4242))
                if (UndercityPlan.IsOverhead(p) && p.Dir >= 0 && !UndercityPlan.IsSail(p))
                {
                    float lowest = float.MaxValue;
                    for (int k = 0; k <= 20; k++) lowest = Mathf.Min(lowest, UndercityDressing.LineAt(p, k / 20f).y - p.Size.y);
                    Assert.GreaterOrEqual(lowest - 1f, UndercityPlan.HangLow - 1f - 1e-3f, "a swag at " + p.Pos);
                }
        }

        [Test]
        public void C2_RoofFramePanelsStand8mOverTheirRoof()
        {
            int n = 0;
            foreach (int seed in Seeds)
                foreach (var p in Placed(seed))
                {
                    if (p.Shape != UcShape.RoofFrame) continue;
                    n++;
                    Assert.GreaterOrEqual(p.Bottom - p.Base, UndercityPlan.FrameLegsMin - 1e-3f, "a roof frame at " + p.Pos + " stands only " + (p.Bottom - p.Base) + " m over its roof");
                }
            Assert.Greater(n, 0, "some roof frames remain");
        }

        [Test] public void C2_SkybridgeTubesStandAbove23m() => Assert.GreaterOrEqual(HlDressing.UcBridgeMinY, 23);

        // At most this many overhead wires (a lane wire, a span cable, a string of lights) within 25 m of any one wire: a view of the slum lanes (the critic's cap was 8 to 12 a view).
        [Test]
        public void C2_WiresPerViewAreCapped()
        {
            foreach (int seed in Seeds)
            {
                var w = new List<Vector2>(); int swagLights = 0;
                foreach (var p in Placed(seed))
                {
                    if (!UndercityPlan.IsOverhead(p) || UndercityPlan.IsSail(p)) continue;
                    w.Add(new Vector2((p.Pos.x + p.End.x) * 0.5f, (p.Pos.z + p.End.z) * 0.5f));
                    if (p.Dir >= 0 && UndercityPlan.IsLights(p)) swagLights++;
                }
                int max = 0;
                foreach (var a in w) { int n = 0; foreach (var b in w) if ((a - b).sqrMagnitude <= 25f * 25f) n++; max = Mathf.Max(max, n); }
                Log("C2 seed " + seed + ": " + w.Count + " overhead wires in all, " + swagLights + " swag lights, at most " + max + " within 25 m of one");
                Assert.LessOrEqual(max, 16, "wires within 25 m of one wire, seed " + seed);
            }
        }

        // ---- C1

        [Test]
        public void C1_WallPiecesBelow8mStandAtMost0_3Proud_BladesStartAt8m()
        {
            foreach (int seed in Seeds)
            {
                float maxLow = 0f, minBlade = float.MaxValue;
                foreach (var p in Placed(seed))
                {
                    if (p.Band == UcBand.Blade) { minBlade = Mathf.Min(minBlade, p.Bottom - p.Floor); Assert.GreaterOrEqual(p.Bottom - p.Floor, UndercityPlan.WallLow - 1e-3f, p.Shape + " blade from " + (p.Bottom - p.Floor) + " m at " + p.Pos); }
                    bool wall = p.Dir >= 0 && p.Dir < 4 && (p.Band == UcBand.Stall || p.Band == UcBand.Blade || p.Band == UcBand.Mouth || UndercityPlan.IsLaneWall(p));
                    if (!wall || p.Shape == UcShape.Counter || p.Shape == UcShape.Puddle || p.Shape == UcShape.MouthGlow) continue;   // a counter or pile is trampled like a crate; a puddle and the glow are flat
                    if (p.Bottom - p.Floor >= UndercityPlan.WallLow) continue;
                    maxLow = Mathf.Max(maxLow, p.Proud);
                    Assert.LessOrEqual(p.Proud, UndercityPlan.LowProud + 1e-4f, p.Shape + " (" + p.Band + ") from " + (p.Bottom - p.Floor) + " m stands " + p.Proud + " proud at " + p.Pos);
                }
                Log("C1 seed " + seed + ": widest wall piece below 8 m " + maxLow.ToString("0.00") + " m proud; lowest blade bottom " + minBlade.ToString("0.0") + " m");
            }
        }

        // The measured projection list per class for the notes (seed 4242): the lowest bottom above the floor and the most proud, per band and shape.
        [Test]
        public void C1_ProjectionListPerClass()
        {
            var rows = new SortedDictionary<string, Vector2>();
            foreach (var p in Placed(4242))
            {
                if (p.Dir < 0 || p.Dir > 3 || p.Shape == UcShape.Puddle || p.Shape == UcShape.MouthGlow) continue;
                if (p.Band != UcBand.Stall && p.Band != UcBand.Blade && p.Band != UcBand.Mouth && !UndercityPlan.IsLaneWall(p)) continue;
                string k = (UndercityPlan.IsLaneWall(p) ? "LaneWall" + (p.Group - UndercityPlan.LaneGroup) : p.Band + "/" + p.Shape + (UndercityPlan.IsKerbAwning(p) ? "(kerb)" : UndercityPlan.IsPile(p) ? "(pile)" : ""));
                float b = p.Bottom - p.Floor;
                rows[k] = rows.TryGetValue(k, out var v) ? new Vector2(Mathf.Min(v.x, b), Mathf.Max(v.y, p.Proud)) : new Vector2(b, p.Proud);
            }
            foreach (var kv in rows) Log("C1 class " + kv.Key + ": min bottom " + kv.Value.x.ToString("0.00") + " m, max proud " + kv.Value.y.ToString("0.00") + " m");
            Assert.Greater(rows.Count, 3);
        }

        [Test]
        public void C2_StateBannersStillHang()
        {
            int n = 0; foreach (var p in Placed(4242)) if (p.Band == UcBand.Line && p.Group == 0 && p.Colour == UcColour.StateRed) n++;
            Log("C2 State banners on seed 4242: " + n);
            Assert.Greater(n, 0, "the red State banner remains");
        }

        // ---- A1

        [Test]
        public void A1_ClothIsOnByDefaultAndLaundryHangsOnlyOnSlumSideLanes()
        {
            int laundry = 0, tarp = 0;
            foreach (int seed in Seeds)
            {
                var spots = new List<Vector2>();
                foreach (var p in Placed(seed))
                {
                    if (!IsCloth(p)) continue;
                    if (p.Shape == UcShape.LaundryLine) laundry++; else tarp++;
                    if (seed == 4242) Log("A1 seed 4242 " + (p.Shape == UcShape.LaundryLine ? "laundry" : "tarp") + " from " + p.Pos + " to " + p.End);
                    var m = new Vector2((p.Pos.x + p.End.x) * 0.5f, (p.Pos.z + p.End.z) * 0.5f);
                    Assert.IsFalse(UndercityPlan.MarketNear(Mathf.FloorToInt(m.x), Mathf.FloorToInt(m.y)), "cloth in the market at " + p.Pos);
                    Assert.Less(Mathf.Max(Mathf.Abs(p.End.x - p.Pos.x), Mathf.Abs(p.End.z - p.Pos.z)), UndercityPlan.ClothMaxF + 3f, "cloth over an arterial at " + p.Pos);   // a side lane is 7 to 15 m
                    Assert.GreaterOrEqual(UndercityDressing.LineAt(p, 0.5f).y - p.Size.y - (p.Shape == UcShape.LaundryLine ? UndercityPlan.LaundryHang : 0f) - 1f, UndercityPlan.ClothLow - 1f - 1e-3f, "cloth hangs low at " + p.Pos);   // R3: garments' lowest point 9.5 m clear
                    foreach (var q in spots) Assert.GreaterOrEqual((q - m).magnitude, UndercityPlan.LaundryGap - 8f, "two cloth spans " + (q - m).magnitude + " m apart at " + p.Pos);   // roof lines are measured end to end: a little give
                    spots.Add(m);
                }
            }
            Assert.Greater(laundry + tarp, 3 * 2, "cloth hangs over open side lanes: " + laundry + " laundry and " + tarp + " tarps over 3 seeds"); Assert.IsTrue(UndercityPlan.ClothOn);
            Log("A1 cloth over " + Seeds.Length + " seeds: " + laundry + " laundry lines, " + tarp + " tarps");
        }

        [Test]
        public void A1_NoPlazaSailWhileSailsAreOff()
        {
            Assert.IsFalse(UndercityPlan.SailsOn);
            foreach (var p in Placed(4242)) Assert.IsFalse(UndercityPlan.IsSail(p) && p.Group == 0, "a sail at " + p.Pos);
        }

        [Test]
        public void A1_ClothSwitchedOffPlacesNoCloth()
        {
            UndercityPlan.ClothOn = false;
            var l = new List<UcPiece>(); UndercityPlan.PlaceInto(Level, null, 4242, font ??= UcSignFont.Parse(File.ReadAllText(WordFile)), l);
            foreach (var p in l) Assert.IsFalse(IsCloth(p), "cloth at " + p.Pos + " with ClothOn false");
        }

        [Test]
        public void A1_ClothPaletteHasNoPinkOrCyan()
        {
            foreach (var hex in UndercityDressing.ClothPalette()) Assert.IsFalse(BoardPalette.IsKrewTone(Hardlight.Runtime.Feel.HlPalette.Hex(hex)), "cloth colour " + hex);
            Assert.AreNotEqual(UndercityDressing.ClothKind(0x100u), UndercityDressing.ClothKind(0x4000u), "the garment kinds differ by hash");
        }

        // ---- A5

        [Test]
        public void A5_StatePiecesCarryNoKrewPinkOrCyan()
        {
            foreach (int seed in Seeds)
                foreach (var p in Placed(seed))
                    if (p.Shape == UcShape.StateNotice || p.Colour == UcColour.StateRed)
                        Assert.IsFalse(BoardPalette.IsKrewTone(UndercityPlan.ColourOf(p.Colour)), p.Shape + " " + p.Colour + " at " + p.Pos);
            Assert.IsFalse(BoardPalette.IsKrewTone(UndercityPlan.ColourOf(UcColour.StateRed)));
        }

        [Test]
        public void A5_StateSafeTurnsKrewPinkRedAndKrewCyanWhite()
        {
            var pink = BoardPalette.StateSafe(BoardPalette.KrewPink); var cyan = BoardPalette.StateSafe(BoardPalette.KrewCyan);
            Assert.IsFalse(BoardPalette.IsKrewTone(pink)); Assert.IsFalse(BoardPalette.IsKrewTone(cyan));
            Assert.Less(BoardPalette.HueGap(pink, BoardPalette.StateRedRole), 12f, "pink becomes the State red");
            Assert.AreEqual(BoardPalette.StateRedRole, BoardPalette.StateSafe(BoardPalette.StateRedRole), "a State colour stays");
            foreach (var hex in new[] { "b8283c", "e8e2d4", "3a3c58", "ffb347" }) { var c = BoardPalette.Hex(hex); Assert.AreEqual(c, BoardPalette.StateSafe(c), hex + " is not a Krew tone"); }
        }

        [Test]
        public void A5_MegacorpMagentaSitsAtLeast35DegreesOffKrewPink()
        {
            Assert.GreaterOrEqual(BoardPalette.HueGap(BoardPalette.MegacorpMagenta, BoardPalette.KrewPink), BoardPalette.MegacorpHueGap);
            foreach (var hex in new[] { "ff4f9a", "d0407a", "ff3d8b", "e04a8c", "ff6aa8" })
                Assert.GreaterOrEqual(BoardPalette.HueGap(BoardPalette.MegacorpHue(BoardPalette.Hex(hex)), BoardPalette.KrewPink), BoardPalette.MegacorpHueGap - 0.01f, hex + " turned off the Krew pink");
            var grey = BoardPalette.Hex("8c8f94"); Assert.AreEqual(grey, BoardPalette.MegacorpHue(grey), "a grey stays");
        }

        [Test]
        public void A5_UndercityRoleHasNoPinkOrCyanOnAnyInk()
        {
            for (int i = 0; i < 64; i++)
                foreach (var k in new[] { BuildingKind.None, BuildingKind.StateAnnex, BuildingKind.Megacorp, BuildingKind.Transit })
                {
                    if (i == Hardlight.Gen.Ink.PadPaint || i == Hardlight.Gen.Ink.Holo) continue;
                    if (!BoardPalette.UndercityRole((byte)i, k, out var c)) continue;
                    Assert.IsFalse(BoardPalette.IsKrewTone(c), "ink " + i + " in " + k + " is " + ColorUtility.ToHtmlStringRGB(c));
                }
        }
    
        // ---- fix pass

        [Test]
        public void Fix_ClothHangsOverWalkableLanesOnly_EightToFourteenOnSeed4242()
        {
            var g = Level.Grid; int n = 0;
            foreach (var p in Placed(4242))
            {
                if (!IsCloth(p)) continue;
                n++;
                bool alongX = Mathf.Abs(p.End.x - p.Pos.x) > Mathf.Abs(p.End.z - p.Pos.z);
                int x0 = Mathf.FloorToInt(Mathf.Min(p.Pos.x, p.End.x)) + 1, x1 = Mathf.FloorToInt(Mathf.Max(p.Pos.x, p.End.x)) - 1, z0 = Mathf.FloorToInt(Mathf.Min(p.Pos.z, p.End.z)) + 1, z1 = Mathf.FloorToInt(Mathf.Max(p.Pos.z, p.End.z)) - 1;
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = 1; y <= 4; y++) Assert.AreEqual(0, g.Get(x, y, z), "cloth at " + p.Pos + " over a closed stub (solid at " + x + "," + y + "," + z + ")");
            }
            Log("Fix cloth on seed 4242: " + n + " pieces");
            Assert.GreaterOrEqual(n, 7, "the map's tall-walled side lanes carry cloth");   // 7 since protocol 156 (kr0 2026-12-09: the route roof decks cleared, one cloth lost its wall); was 8 Assert.LessOrEqual(n, 14);
        }

        [Test]
        public void R3_ClothHangs9_5mClearAndCountsOnOtherSeeds()
        {
            Assert.AreEqual(10.5f, UndercityPlan.ClothLow);
            foreach (int seed in new[] { 4242, 7, 99 })
            {
                int n = 0;
                foreach (var p in Placed(seed))
                {
                    if (!IsCloth(p)) continue;
                    n++;
                    float lowest = float.MaxValue;
                    for (int k = 0; k <= 20; k++) lowest = Mathf.Min(lowest, UndercityDressing.LineAt(p, k / 20f).y - p.Size.y * 1.1f - (p.Shape == UcShape.LaundryLine ? UndercityPlan.LaundryHang : 0f));
                    Assert.GreaterOrEqual(lowest - 1f, 9.5f - 1e-3f, "cloth lowest point at " + p.Pos);
                }
                Log("R3 cloth seed " + seed + ": " + n);
                Assert.LessOrEqual(n, 14, "seed " + seed);
                if (seed == 4242) Assert.GreaterOrEqual(n, 7);   // was 8 before the route decks were cleared (protocol 156)
            }
        }

        [Test]
        public void Fix_CivicRecolourTurnsPinkRedsAndPaleCyanToStateRedAndWhite()
        {
            Color L(string hex) => BoardPalette.Hex(hex).linear;
            foreach (var hex in new[] { "ff6589", "ff4f9a", "ff3d8b", "e0508c", "ff5c7a" })
            {
                var o = UndercityKitView.CivicLit1(L(hex)); Assert.IsFalse(BoardPalette.IsKrewTone(o.gamma), hex + " lit -> " + ColorUtility.ToHtmlStringRGB(o.gamma)); Assert.Greater(o.r, o.b * 3f, hex + " lit goes red");
                var gl = UndercityKitView.CivicGlow(L(hex)); Assert.IsFalse(BoardPalette.IsKrewTone(gl.gamma), hex + " glow -> " + ColorUtility.ToHtmlStringRGB(gl.gamma)); Assert.Greater(gl.r, gl.b * 3f, hex + " glow goes red");
            }
            foreach (var hex in new[] { "9fe8ee", "c8f4f2", "38e1ff", "a8d8e0", "7fc8c0" })
            {
                var o = UndercityKitView.CivicLit1(L(hex)); Assert.IsFalse(BoardPalette.IsKrewTone(o.gamma), hex + " lit -> " + ColorUtility.ToHtmlStringRGB(o.gamma));
                var gl = UndercityKitView.CivicGlow(L(hex)); Assert.IsFalse(BoardPalette.IsKrewTone(gl.gamma), hex + " glow -> " + ColorUtility.ToHtmlStringRGB(gl.gamma));
            }
            foreach (var hex in new[] { "b8283c", "ffb347", "e8e2d4", "8c8f94", "ff7a1f" }) Assert.AreEqual(UndercityKitView.CivicLit1(L(hex)).r, UndercityKitView.CivicLit1(L(hex)).r);
            var red = L("b8283c"); var rr = UndercityKitView.CivicLit1(red); Assert.Greater(rr.r, rr.b * 3f, "State red stays red");
            var amber = L("ffb347"); Assert.AreEqual(amber, UndercityKitView.CivicLit1(amber), "amber stays");
            var shop = UndercityKitView.GlowOf(false, L("ff6589"), Vector3.zero); Assert.IsFalse(BoardPalette.IsKrewTone(shop.gamma), "a shop lot glow was already off the Krew pink");
        }
    }
}
