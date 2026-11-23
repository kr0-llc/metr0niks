using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Tests
{
    // The buildings pass (tech-artist, kr0 2026-11-18 "improve the buildings"; feedback/synthetic/tech-artist/2026-11-18-buildings-build.md):
    // the kind-aware facade (DistrictView.FacadeKindOf, HlFacade.hlsl), the Chinglish sign words (SignWords, SignAtlas, HlDressing) and the
    // roof variety (BuildingKinds.RoofSet, HlDressing.PlaceRoofs). View rules only: nothing here reads or writes the sim.
    public class HardlightBuildingsLookTests
    {
        static readonly int[] Seeds = { 1, 2, 3, 4 };
        static readonly Dictionary<int, District> districts = new Dictionary<int, District>();
        static District D(int seed)
        {
            if (!districts.TryGetValue(seed, out var d)) districts[seed] = d = new District(seed, new List<HlEvent>());
            return d;
        }

        [SetUp] public void On() => LookProfile.SetAll(true);
        [TearDown] public void Off() { LookProfile.SetAll(true); LookProfile.FacadeFade = LookProfile.DefaultFacadeFade; LookProfile.Sodium = LookProfile.DefaultSodium; LookProfile.RoofVariety = LookProfile.DefaultRoofVariety; LookProfile.Grime = LookProfile.DefaultGrime; }

        static bool IsShopSign(in HlDressing.Item it) => !it.Ad && (it.Kind == HlDressing.Kind.BladeSign || it.Kind == HlDressing.Kind.FasciaSign || it.Kind == HlDressing.Kind.VerticalSign);

        // ---- the switches

        [Test]
        public void LookProfile_BuildingSwitchesDefaultOnAndLookOldTurnsThemOff()
        {
            Assert.IsTrue(LookProfile.Facade && LookProfile.SignWords && LookProfile.Roofs, "on for the release");
            CollectionAssert.IsSubsetOf(new[] { "facade", "signwords", "roofs" }, LookProfile.Names);
            LookProfile.SetAll(false);
            Assert.IsFalse(LookProfile.Facade || LookProfile.SignWords || LookProfile.Roofs);
            LookProfile.SetAll(true);
            LookProfile.Set("signwords", false); Assert.IsFalse(LookProfile.Get("signwords")); StringAssert.Contains("signwords off", LookProfile.Describe());
            StringAssert.Contains("facadefade 140", LookProfile.Describe());
        }

        [Test]
        public void LookProfile_BuildingTunablesClamp()
        {
            Assert.AreEqual(60f, LookProfile.FacadeValue("facadefade", 5f));
            Assert.AreEqual(220f, LookProfile.FacadeValue("facadefade", 999f));
            Assert.AreEqual(0f, LookProfile.FacadeValue("sodium", -1f));
            Assert.AreEqual(1.5f, LookProfile.FacadeValue("sodium", 9f));
            Assert.AreEqual(1f, LookProfile.FacadeValue("roofvariety", 2f));
            Assert.AreEqual(2f, LookProfile.FacadeValue("grime", 3f));
            LookProfile.SetFacadeValue("facadefade", "100"); Assert.AreEqual(100f, LookProfile.FacadeFade);
            Assert.Throws<System.ArgumentException>(() => LookProfile.SetFacadeValue("facadefade", "far"));
            Assert.Throws<System.ArgumentException>(() => LookProfile.FacadeValue("nope", 1f));
        }

        // ---- the facade kind per material

        [Test]
        public void Facade_KindPerMaterialIsTheBuildingKindAndZeroWhenOff()
        {
            for (int band = 0; band < 4; band++)
                for (int b = 1; b < RInk.Rgb.Length; b++)
                {
                    int k = DistrictView.FacadeKindOf((Band)band, (byte)b);
                    Assert.AreEqual((int)BuildingKinds.Of((Band)band, (byte)b), k);
                    Assert.That(k, Is.InRange(0, 5));
                }
            Assert.AreEqual((int)BuildingKind.StateAnnex, DistrictView.FacadeKindOf(Band.Civic, RInk.Indigo));
            Assert.AreEqual((int)BuildingKind.Noodle, DistrictView.FacadeKindOf(Band.Undercity, RInk.Rust));
            LookProfile.Set("facade", false);
            Assert.AreEqual(0, DistrictView.FacadeKindOf(Band.Civic, RInk.Indigo), "off: the old facade cell");
        }

        [Test]
        public void Facade_ShaderReadsTheKindAndKeepsTheWindowGrid()
        {
            var lit = File.ReadAllText("Assets/Hardlight/Shaders/HlInkLit.shader");
            var fac = File.ReadAllText("Assets/Hardlight/Shaders/HlFacade.hlsl");
            StringAssert.Contains("#include \"HlFacade.hlsl\"", lit);
            StringAssert.Contains("float _FacadeKind; float4 _FacadeParams;", lit, "in UnityPerMaterial: SRP batcher safe");
            StringAssert.Contains("float fkind = _FacadeKind, hallStrip = 1.0;", lit, "the kind, or the band's own kind off the Foundry halls (kind 6)");
            StringAssert.Contains("if (fkind > 0.5)", lit);
            StringAssert.Contains("fo.win * step(0.5, _SeeThrough) * HlWindow((uint)_HlWinSeed, (int)cellId.y, (int)cellId.x, distC, _HlNeon.x, stateWin)", lit, "lit rooms on the same 4.2 x 3.6 grid");
            StringAssert.Contains("HlSodiumPool(su, ws.y) * _FacadeParams.y * saturate(_HlNeon.x)", lit, "sodium only as night comes in");
            Assert.That(fac, Does.Not.Contain("_Time"), "hash only: both co-op machines draw the same facades");
        }

        // ---- sign words: the table

        [Test]
        public void SignWords_EveryLineHasEnglishAndChineseAndStateLinesAreShort()
        {
            var ids = new HashSet<string>();
            foreach (var w in SignWords.All)
            {
                Assert.IsTrue(ids.Add(w.Id), "unique id " + w.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(w.En), w.Id); Assert.IsFalse(string.IsNullOrWhiteSpace(w.Zh), w.Id);
                bool cjk = false; foreach (var c in w.Zh) if (c >= 0x4E00 && c <= 0x9FFF) cjk = true;
                Assert.IsTrue(cjk, "Chinglish: a Chinese line on " + w.Id);
                if (w.Faction == SignFaction.State && w.Kind == BuildingKind.None) Assert.LessOrEqual(w.En.Split(' ').Length, 8, "a slogan is a bark, at most 8 words: " + w.Id);
            }
            int state = 0, mega = 0; foreach (var w in SignWords.All) { if (w.Faction == SignFaction.State) state++; if (w.Faction == SignFaction.Megacorp) mega++; }
            Assert.GreaterOrEqual(state, 8); Assert.GreaterOrEqual(mega, 1);
        }

        [Test]
        public void SignWords_PicksKeepTheirFactionAndKind()
        {
            bool kr0Seen = false;
            for (uint key = 0; key < 4000; key += 7)
            {
                foreach (var k in new[] { BuildingKind.Noodle, BuildingKind.Clinic, BuildingKind.Transit, BuildingKind.None })
                {
                    var w = SignWords.All[SignWords.Shop(k, key)];
                    Assert.AreEqual(SignFaction.Shop, w.Faction);
                    if (w.PinkZero) { Assert.AreEqual(BuildingKind.Noodle, k, "kr0 Noodle only on a noodle shack"); kr0Seen = true; }
                    else if (k != BuildingKind.None) Assert.AreEqual(k, w.Kind, "a shop name of its own kind");
                }
                var s = SignWords.All[SignWords.State(BuildingKind.Clinic, key)];
                Assert.AreEqual(SignFaction.State, s.Faction); Assert.AreNotEqual(BuildingKind.StateAnnex, s.Kind, "the annex plate only on the annex");
                Assert.AreEqual(SignFaction.State, SignWords.All[SignWords.State(BuildingKind.StateAnnex, key)].Faction);
                Assert.AreEqual(SignFaction.Megacorp, SignWords.All[SignWords.Megacorp(key)].Faction);
            }
            Assert.IsTrue(kr0Seen, "the easter egg shows up");
            // pinned picks: a reorder of the table or a change of the hash shows here (the word is part of what a district looks like)
            Assert.AreEqual("cyber-cafe", SignWords.All[SignWords.Shop(BuildingKind.Noodle, 12345)].Id);
            Assert.AreEqual("lucky-noodle", SignWords.All[SignWords.Shop(BuildingKind.Noodle, 777)].Id);
            Assert.AreEqual("queue-calm", SignWords.All[SignWords.State(BuildingKind.Clinic, 12345)].Id);
            Assert.AreEqual("many-faces", SignWords.All[SignWords.State(BuildingKind.Clinic, 4242)].Id);
            var egg = System.Array.Find(SignWords.All, w => w.PinkZero);
            StringAssert.Contains("kr0", egg.En, "written kr0, with a zero");
            Assert.AreEqual(SignWords.Kr0Pink, BoardPalette.Hex("ff4f9a"));
        }

        // ---- sign words: placement

        [Test]
        public void SignWords_PlacementPutsEachLineOnItsOwnFaction()
        {
            int shops = 0, plates = 0, ads = 0, kr0 = 0, shutters = 0;
            foreach (var seed in Seeds)
            {
                var names = new Dictionary<(long, BuildingKind), int>();
                foreach (var it in HlDressing.Place(D(seed), seed))
                {
                    if (it.Word == 0) { Assert.IsFalse(IsShopSign(it) || it.Ad, "every neon sign carries words: " + it.Kind); continue; }
                    var w = SignWords.Of(it.Word).Value;
                    if (it.Kind == HlDressing.Kind.Trim) { Assert.IsTrue(it.State); Assert.AreEqual(SignFaction.State, w.Faction, "State plates say State slogans"); plates++; }
                    else if (it.Ad)
                    {
                        Assert.AreEqual(SignFaction.Megacorp, w.Faction); ads++;
                        Assert.IsTrue(it.Colour == SignWords.MegaCyan || it.Colour == SignWords.MegaMagenta, "megacorp cyan or magenta, never crew pink");
                    }
                    else
                    {
                        Assert.IsTrue(IsShopSign(it) || it.Kind == HlDressing.Kind.Graffiti); Assert.AreEqual(SignFaction.Shop, w.Faction, "shop names on shops"); shops++;
                        if (it.Kind == HlDressing.Kind.Graffiti) { shutters++; Assert.IsTrue(BuildingKinds.NeonAllowed(BuildingKinds.BandOf(D(seed).Level, it.Cx), it.Bld), "shutter words only on undercity shops"); }
                        if (w.PinkZero) { kr0++; Assert.AreEqual(SignWords.Kr0Pink, it.Colour, "kr0's 0 is pink"); Assert.AreEqual(BuildingKind.Noodle, it.Bld); }
                        if (it.Bkey != 0)
                        {
                            if (names.TryGetValue((it.Bkey, it.Bld), out int first)) Assert.AreEqual(first, it.Word, "one building, one shop name");
                            else names[(it.Bkey, it.Bld)] = it.Word;
                        }
                    }
                }
            }
            Assert.Greater(shops, 0); Assert.Greater(plates, 0); Assert.Greater(shutters, 0, "the shutter signs carry words");
            Debug.Log($"HLWORDS shops {shops} plates {plates} ads {ads} kr0 {kr0}");
        }

        [Test]
        public void SignWords_TwoPlaceCallsMatch()
        {
            var a = HlDressing.Place(D(42), 42); var b = HlDressing.Place(D(42), 42);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].Word, b[i].Word); Assert.AreEqual(a[i].Colour, b[i].Colour); Assert.AreEqual(a[i].Pos, b[i].Pos); }
        }

        [Test]
        public void Facade_InkLitCompilesWithoutErrors()
        {
            var sh = Shader.Find("Hardlight/InkLit");
            Assert.IsNotNull(sh);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(sh), "HlInkLit with HlFacade.hlsl compiles on this graphics API (Metal and DX11 still need a player build)");
            var m = new Material(sh); try { m.SetFloat("_FacadeKind", 4f); Assert.AreEqual(4f, m.GetFloat("_FacadeKind")); } finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void SignWords_OffPlacesNoWords()
        {
            LookProfile.Set("signwords", false);
            foreach (var it in HlDressing.Place(D(2), 2)) Assert.AreEqual(0, it.Word);
        }

        [Test]
        public void SignWords_PanelKeepsTheEntryAspectInsideTheFace()
        {
            foreach (var a in new[] { 0.2f, 1f, 3.5f, 9f })
                foreach (var face in new[] { new Vector2(1.4f, 8f), new Vector2(8f, 1.6f), new Vector2(6f, 11f) })
                {
                    var p = HlDressing.FitPanel(a, face.x, face.y);
                    Assert.That(p.x / p.y, Is.EqualTo(a).Within(1e-3f), "no stretch");
                    Assert.LessOrEqual(p.x, face.x + 1e-4f); Assert.LessOrEqual(p.y, face.y + 1e-4f);
                    Assert.IsTrue(Mathf.Abs(p.x - face.x) < 1e-3f || Mathf.Abs(p.y - face.y) < 1e-3f, "as large as fits");
                }
        }

        // The atlas needs an OS font (Editor and players have one); with no CJK font it must still set the English lines.
        [Test]
        public void SignAtlas_SetsEveryLineAndShopsGetAColumn()
        {
            var at = SignAtlas.Build(null, 512, true);
            Assert.IsNotNull(at, "an OS or built-in font sets the words");
            try
            {
                Debug.Log("HLWORDS atlas font " + at.FontName + " zh " + at.HasZh);
                var px = at.Tex.GetPixels32();
                for (int i = 0; i < SignWords.All.Length; i++)
                {
                    var r = at.HRect[i];
                    Assert.Greater(r.width, 0f, "H entry for " + SignWords.All[i].Id);
                    Assert.That(r.xMin, Is.InRange(0f, 1f)); Assert.That(r.yMax, Is.InRange(0f, 1f));
                    if (SignWords.All[i].Faction == SignFaction.Shop) Assert.Greater(at.VRect[i].width, 0f, "a vertical column for " + SignWords.All[i].Id);
                    // ink inside the entry, upright: its top half and its bottom half both carry strokes
                    int x0 = (int)(r.xMin * SignAtlas.W), x1 = (int)(r.xMax * SignAtlas.W), y0 = (int)(r.yMin * SignAtlas.H), y1 = (int)(r.yMax * SignAtlas.H);
                    long ink = 0; for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) ink += px[y * SignAtlas.W + x].r;
                    Assert.Greater(ink, 0, "strokes in " + SignWords.All[i].Id);
                }
                // the flip marker is gone
                long corner = 0; for (int y = 0; y < 100; y++) for (int x = SignAtlas.W - 100; x < SignAtlas.W; x++) corner += px[y * SignAtlas.W + x].r;
                Assert.AreEqual(0, corner);
            }
            finally { Object.DestroyImmediate(at.Tex); }
        }

        // The first line of an H entry is the big Chinese line (or the English when there is no CJK font): more ink in the top half of the
        // entry than in the bottom, so a read back upside down would fail here.
        [Test]
        public void SignAtlas_EntriesAreUpright()
        {
            var at = SignAtlas.Build(null, 512, true);
            Assume.That(at != null && at.HasZh, "needs a CJK font");
            try
            {
                var px = at.Tex.GetPixels32(); int upright = 0, n = 0;
                for (int i = 0; i < SignWords.All.Length; i++)
                {
                    var r = at.HRect[i]; if (r.width <= 0f) continue;
                    int x0 = (int)(r.xMin * SignAtlas.W), x1 = (int)(r.xMax * SignAtlas.W), y0 = (int)(r.yMin * SignAtlas.H), y1 = (int)(r.yMax * SignAtlas.H), ym = (y0 + y1) / 2;
                    long top = 0, bottom = 0;
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { int v = px[y * SignAtlas.W + x].r; if (y >= ym) top += v; else bottom += v; }
                    n++; if (top > bottom) upright++;
                }
                Assert.GreaterOrEqual(upright, n * 3 / 4, "the big line on top (a long English slogan can outweigh a short Chinese line)");
            }
            finally { Object.DestroyImmediate(at.Tex); }
        }

        [Test]
        public void SignWords_DressingBuildDrawsTickersUnderStatePlates()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(3), 3);
                Assume.That(dr.Words != null, "needs an OS font");
                int tickers = 0;
                foreach (var it in dr.Items)
                {
                    if (it.Kind != HlDressing.Kind.Trim || !it.State || it.Word == 0) continue;
                    if (!dr.StateTicker(it, out var pos, out var size, out _)) continue;
                    tickers++;
                    Assert.LessOrEqual(size.x, HlDressing.TickerMaxW + 1e-3f); Assert.LessOrEqual(size.y, HlDressing.TickerMaxH + 1e-3f);
                    Assert.Less(pos.y + size.y * 0.5f, it.Pos.y - it.Size.y * 0.5f, "under the plate, not over it");
                }
                Assert.Greater(tickers, 0);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---- roofs

        [Test]
        public void Roofs_VarietyKeepsEachKindsSetAndSecondPropsClearOfTheFirst()
        {
            int seconds = 0, crowns = 0; var props = new HashSet<RoofKind>();
            foreach (var seed in Seeds)
            {
                var roofs = new List<HlDressing.Roof>(); HlDressing.PlaceRoofs(D(seed), seed, roofs);
                HlDressing.Roof first = default;
                foreach (var r in roofs)
                {
                    props.Add(r.Prop);
                    if (!r.Second) { first = r; CollectionAssert.Contains(BuildingKinds.RoofSet(r.Kind), r.Prop); if (r.Rect) crowns++; continue; }
                    seconds++;
                    Assert.AreEqual(first.Group, r.Group, "a second prop follows its roof's first");
                    CollectionAssert.Contains(BuildingKinds.SecondSet(r.Kind), r.Prop);
                    var a = HlDressing.RoofHalf(first.Prop); if (first.Yaw != 0f) a = new Vector2(a.y, a.x);
                    var b = HlDressing.RoofHalf(r.Prop);
                    bool apart = Mathf.Abs(r.Pos.x - first.Pos.x) >= a.x + b.x + 1f - 1e-3f || Mathf.Abs(r.Pos.z - first.Pos.z) >= a.y + b.y + 1f - 1e-3f;
                    Assert.IsTrue(apart, "two props never overlap");
                }
            }
            Assert.Greater(seconds, 0); Assert.GreaterOrEqual(props.Count, 6, "more than the old five props");
            Debug.Log($"HLROOFS seconds {seconds} rect roofs {crowns} props {props.Count}");
        }

        [Test]
        public void Roofs_OffIsTheOldOnePropPerKind()
        {
            LookProfile.Set("roofs", false);
            var roofs = new List<HlDressing.Roof>(); HlDressing.PlaceRoofs(D(4), 4, roofs);
            Assert.Greater(roofs.Count, 0);
            foreach (var r in roofs) { Assert.IsFalse(r.Second); Assert.AreEqual(BuildingKinds.RoofOf(r.Kind), r.Prop); }
        }

        [Test]
        public void Roofs_EachRoofIsStillOneObject()
        {
            var go = new GameObject("dressing"); var dr = go.AddComponent<HlDressing>();
            try
            {
                dr.Build(D(4), 4);
                // 2026-11-23 (Undercity look round 3): the Undercity band's roof props are placed but not drawn (the Undercity view draws its own roofs), so only the other bands' roofs count.
                var groups = new HashSet<int>(); foreach (var r in dr.Roofs) if (Hardlight.Runtime.Dressing.BuildingKinds.BandOf(D(4).Level, Mathf.FloorToInt(r.Pos.x)) != Hardlight.Runtime.Dressing.Band.Undercity) groups.Add(r.Group);
                int objs = 0; for (int i = 0; i < dr.PropCount; i++) if (dr.PropObject(i) != null && dr.PropObject(i).name.StartsWith("roof ")) objs++;
                Assert.AreEqual(groups.Count, objs, "one draw per roof: props and crown merge");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
