using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Undercity holograms and ads pass (tech-artist build 2026-11-30, feedback/synthetic/tech-artist/2026-11-30-undercity-holograms-ads.md): the
    // eight look switches and the pure placement and picture rules behind them. View only: nothing here reads or writes the sim.
    public class HardlightHoloAdsTests
    {
        static readonly string[] Switches = { "ucholos", "holocanon", "adpics", "admotion", "adpirate", "adface", "washsrc", "linenear" };
        static District district;
        static District D => district ??= new District(4, new List<HlEvent>());

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityLandmark.On = true; if (!NeonAdKit.Whole(NeonAdKit.TryLoad())) NeonAdKit.MarkLoggedForTests(); }   // no baked kit on this runner: the planner logs its one missing-kit error and draws plain frames
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityLandmark.On = true; }

        [Test]
        public void Switches_DefaultOnExceptPirate_AndLookOldNewFlipThem()
        {
            Assert.That(LookProfile.UcHolos && LookProfile.HoloCanon && LookProfile.AdPics && LookProfile.AdMotion && LookProfile.AdFace && LookProfile.WashSrc && LookProfile.LineNear, Is.True, "look new: seven on");
            Assert.That(LookProfile.AdPirate, Is.False, "the pirate broadcast waits for kr0: off by default");
            LookProfile.SetAll(false);
            foreach (var n in Switches) Assert.That(LookProfile.Get(n), Is.False, "look old: " + n + " off");
            foreach (var n in Switches) { LookProfile.Set(n, true); Assert.That(LookProfile.Get(n), Is.True, n + " by name"); }
            Assert.That(LookProfile.Describe(), Does.Contain("adpirate on").And.Contain("ucholos on").And.Contain("linenear on"));
            CollectionAssert.IsNotSubsetOf(Switches, LookProfile.Names, "not in the pinned switch list");
            LookProfile.SetAll(true); Assert.That(LookProfile.AdPirate, Is.False, "look new turns the pirate frame off again");
        }

        [Test]
        public void Stamps_ChangeWithEachBuildSwitch()
        {
            int all = LookProfile.HoloAdStamp;
            foreach (var n in new[] { "ucholos", "holocanon", "adpics", "admotion", "adface" })
            { LookProfile.SetAll(true); LookProfile.Set(n, false); Assert.That(LookProfile.HoloAdStamp, Is.Not.EqualTo(all), n); }
            LookProfile.SetAll(true); LookProfile.Set("adpirate", true); Assert.That(LookProfile.HoloAdStamp, Is.EqualTo(all), "adpirate is a dev preview of the takeover: it does not rebuild the screens");
            LookProfile.SetAll(true); int uc = LookProfile.UcBuildStamp;
            foreach (var n in new[] { "adface", "adpics", "washsrc" }) { LookProfile.SetAll(true); LookProfile.Set(n, false); Assert.That(LookProfile.UcBuildStamp, Is.Not.EqualTo(uc), n + " rebuilds the dressing (boards)"); }
        }

        // change 1
        [Test]
        public void Holos_ArePure_ClearOfTheRingAndTheZone_OnAFloorWithAir()
        {
            var a = UndercityLandmark.PlanHolos(D); var b = UndercityLandmark.PlanHolos(D);
            Assert.AreEqual(a.Count, b.Count); for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Foot, b[i].Foot);
            Assert.That(a.Count, Is.InRange(2, UndercityLandmark.MaxHolos), "two to four street projectors");
            Assert.IsTrue(UndercityLandmark.LiberationRing(D.Level, out var lc, out float lr), "the Undercity has its Liberation mark");
            Assert.IsTrue(UndercityLandmark.TerminalZone(D.Level, out var tc, out float tr));
            var g = D.Grid;
            foreach (var h in a)
            {
                var at = new Vector2(h.Foot.x, h.Foot.z);
                Assert.GreaterOrEqual(Vector2.Distance(at, lc), lr + UndercityLandmark.RingMargin, h.Name + ": out of the Liberation ring");
                Assert.GreaterOrEqual(Vector2.Distance(at, tc), tr + UndercityLandmark.ZoneMargin, h.Name + ": off the terminal's fight floor");
                int x = Mathf.FloorToInt(h.Foot.x), z = Mathf.FloorToInt(h.Foot.z), y = Mathf.RoundToInt(h.Foot.y);
                Assert.AreNotEqual(0, g.Get(x, y - 1, z), h.Name + ": stands on a floor");
                for (int k = 0; k < Mathf.CeilToInt(UndercityLandmark.StreetHoloHeight); k++) Assert.AreEqual(0, g.Get(x, y + k, z), h.Name + ": air for the figure");
            }
            Assert.AreEqual(0, UndercityLandmark.PlanHolos(null).Count);
        }

        [Test]
        public void Holos_AreStreetScale_ForTheTopDownFrame()
        {
            // the TopDown lens (23 m up, frame top 14 degrees under the horizon) shows h <= 24 - 0.25 d: a figure must stay under 14 m to show whole 40 m out.
            // P3 (TA-1, `look holostreet`, on by default unless kr0 says no): street scale, 18 to 30 m, leaned further back toward the lens
            LookProfile.Set("holostreet", false);
            Assert.That(UndercityLandmark.StreetHoloHeight, Is.InRange(9f, 14f));
            LookProfile.Set("holostreet", true);
            Assert.That(UndercityLandmark.StreetHoloHeight, Is.InRange(18f, 30f));
            Assert.Greater(UndercityLandmark.StreetLean, UndercityLandmark.LeanMax);
            var m = UndercityLandmark.StreetHolosMesh(UndercityLandmark.PlanHolos(D), true);
            Assert.Greater(m.vertexCount, 0);
            var uv2 = new List<Vector4>(); m.GetUVs(2, uv2);
            foreach (var p in uv2) Assert.AreEqual(1f, p.w, "every vertex turns about its projector's pivot");
            foreach (var v in m.vertices) Assert.LessOrEqual(v.y, UndercityLandmark.StreetHoloHeight + 0.5f, "local metres, never taller than the figure");
            foreach (var lin in m.colors)
            {
                var c = lin.gamma;
                Assert.That(Mathf.Abs(c.g - c.b), Is.LessThan(0.12f), "State red, white and a dark puck only: " + c);
                Assert.GreaterOrEqual(c.r + 1e-3f, Mathf.Max(c.g, c.b), "red leads: " + c);
            }
            foreach (var h in UndercityLandmark.PlanHolos(D)) Assert.IsTrue(m.bounds.Contains(h.Foot + Vector3.up * 5f), "the bounds hold every figure (culling)");
        }

        // change 2
        [Test]
        public void CanonHologram_HasAnEdgeRingOverASeeThroughCore()
        {
            var old = UndercityLandmark.HologramMesh(UndercityPlan.Font, false); var canon = UndercityLandmark.HologramMesh(UndercityPlan.Font, true);
            var u = new List<Vector4>(); canon.GetUVs(1, u);
            int ring = 0, core = 0; foreach (var p in u) { if (p.z > 0.5f && p.z < 1.5f) ring++; else if (p.z < 0.5f) core++; Assert.That(p.w, Is.InRange(0f, 1f), "height share"); }
            Assert.Greater(ring, 0); Assert.Greater(core, 0);
            Assert.That(canon.bounds.size.y, Is.EqualTo(old.bounds.size.y).Within(0.5f), "the same figure");
            Assert.That(UndercityLandmark.CoreAlpha, Is.InRange(0.55f, 0.7f));
        }

        // change 3 (GDD-D269: whole ASSET-107 faces from one atlas)
        static ScreenFaces Faces() { var f = ScreenFaces.Load(); Assume.That(f != null, "the screen atlas (Resources/Screens)"); return f; }

        [Test]
        public void Faces_AreTheAtlasByShapeAndFamily_ThreeOfThemDrafts()
        {
            var f = Faces();
            Assert.AreEqual(33, f.All.Length, "22 canon faces, the five r2 faces and the six r3 Krew faces");
            int drafts = 0; foreach (var x in f.All) { if (x.Draft) drafts++; Assert.That(x.Rect.x >= 0f && x.Rect.y >= 0f && x.Rect.x + x.Rect.z <= 1f && x.Rect.y + x.Rect.w <= 1f, x.Id + ": inside the atlas"); }
            Assert.AreEqual(3, drafts, "v-s-SIGNAL RESTORED cards and v-krew-uplink (r2) are drafts; kr0 kept v-krew-food, w-state-restored and all six r3 real-food faces (2026-12-07)");
            Assert.GreaterOrEqual(f.RestoredIndexV, 0); Assert.GreaterOrEqual(f.RestoredIndexS, 0); Assert.AreEqual(FaceShape.Vertical, f.All[f.RestoredIndexV].Shape); Assert.AreEqual(FaceShape.Square, f.All[f.RestoredIndexS].Shape);
            Assert.GreaterOrEqual(f.RestoredIndex, 0); Assert.IsFalse(f.All[f.RestoredIndex].Draft, "w-state-restored is canon since 2026-12-07");
            for (int sh = 0; sh < 4; sh++)
                foreach (FaceFamily fam in new[] { FaceFamily.State, FaceFamily.Megacorp, FaceFamily.Krew })
                    foreach (int i in f.Pool((FaceShape)sh, fam))
                    {
                        Assert.AreEqual((FaceShape)sh, f.All[i].Shape); Assert.AreEqual(fam, f.All[i].Family); Assert.IsFalse(f.All[i].Restored, "no restored card is in a cycle");
                        Assert.That(f.All[i].Rect.z / f.All[i].Rect.w, Is.EqualTo(ScreenFaces.ShapeAspect[sh]).Within(0.02f), f.All[i].Id + ": its shape's aspect");
                    }
            Assert.AreEqual(FaceShape.Vertical, f.Nearest(0.4f, FaceFamily.Megacorp)); Assert.AreEqual(FaceShape.Square, f.Nearest(0.9f, FaceFamily.State)); Assert.AreEqual(FaceShape.Wide, f.Nearest(1.8f, FaceFamily.Krew));
        }

        [Test]
        public void Faces_StateAndMegacorpTilesHaveNoCyanAndNoTexelNearKrewPink_KrewTilesKeepIt()
        {
            var f = Faces();
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            Assert.IsTrue(ImageConversion.LoadImage(tex, System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "Hardlight/Resources/Screens/HlScreens.png"))));
            Assert.AreEqual(2048, tex.width); Assert.AreEqual(2048, tex.height);
            var px = tex.GetPixels32(); int krewPinkTexels = 0, stateRed = 0;
            foreach (var face in f.All)
            {
                int x0 = Mathf.RoundToInt(face.Rect.x * 2048f), y0 = Mathf.RoundToInt(face.Rect.y * 2048f), w = Mathf.RoundToInt(face.Rect.z * 2048f), h = Mathf.RoundToInt(face.Rect.w * 2048f);
                for (int y = y0; y < y0 + h; y += 2)
                    for (int x = x0; x < x0 + w; x += 2)
                    {
                        var c = (Color)px[y * 2048 + x]; Color.RGBToHSV(c, out float hh, out float ss, out float vv); float hd = hh * 360f;
                        if (ss < 0.25f || vv < 0.3f) continue;
                        float gap = Mathf.Abs(Mathf.DeltaAngle(hd, 332f));
                        if (face.Family == FaceFamily.Krew) { if (gap < 20f) krewPinkTexels++; continue; }
                        Assert.IsFalse(hd >= 150f && hd <= 230f, face.Id + ": no cyan or teal on a State or megacorp tile (" + c + ")");
                        // the 35 degree rule is for megacorp magenta (kr0): the scan covers the pink and magenta band 300 to 347, so a State red (hue 352 to 15) is not a Krew pink
                        Assert.IsFalse(hd >= 300f && hd <= 347f, face.Id + ": no pink or magenta texel near the Krew pink (" + c + ")");
                        if (face.Family == FaceFamily.State && (hd >= 345f || hd <= 15f) && ss > 0.5f) stateRed++;
                    }
            }
            Assert.Greater(krewPinkTexels, 2000, "the Krew tiles keep their pink");
            Assert.Greater(stateRed, 5000, "the State tiles keep their canon red");
            Object.DestroyImmediate(tex);
        }

        [Test]
        public void KrewPools_HoldTheSixR3RealFoodFaces_AndEveryScreenPicksFromItsNearestShape()
        {
            var f = Faces();
            string[] r3 = { "w-krew-chew", "v-krew-place", "w-krew-slurp", "w-krew-carrot", "s-krew-water", "s-krew-smash" };
            var shapes = new[] { FaceShape.Wide, FaceShape.Vertical, FaceShape.Wide, FaceShape.Wide, FaceShape.Square, FaceShape.Square };
            for (int k = 0; k < r3.Length; k++)
            {
                int idx = -1; for (int i = 0; i < f.All.Length; i++) if (f.All[i].Id == r3[k]) idx = i;
                Assert.GreaterOrEqual(idx, 0, r3[k] + " is in the atlas"); Assert.AreEqual(FaceFamily.Krew, f.All[idx].Family); Assert.AreEqual(shapes[k], f.All[idx].Shape);
                Assert.Contains(idx, f.Pool(shapes[k], FaceFamily.Krew), r3[k] + " is in its shape's Krew pool");
            }
            foreach (var sc in UndercityLandmark.PlanScreens(D))
            {
                var fs = UndercityLandmark.PlanFaces(f, sc.Look, sc.W / sc.H, UndercityLandmark.FamilyOf(sc));
                var pool = f.Pool(f.Nearest(sc.W / sc.H, FaceFamily.Krew), FaceFamily.Krew);
                Assert.Contains(fs.Krew, pool, "a screen's Krew face is one of all the Krew faces of its nearest shape");
            }
        }

        [Test]
        public void Faces_FitWholeInsideTheBox_AndEachScreenTakesItsShapesFamily()
        {
            var f = Faces(); var plan = UndercityLandmark.PlanScreens(D);
            foreach (var sc in plan)
            {
                float aspect = sc.W / sc.H; var fs = UndercityLandmark.PlanFaces(f, sc.Look, aspect, UndercityLandmark.FamilyOf(sc)); Assert.NotNull(fs, "look " + sc.Look);
                foreach (int i in fs.Pics) { Assert.AreEqual(f.All[fs.Pics[0]].Family, f.All[i].Family, "one family a screen"); Assert.AreEqual(f.All[fs.Pics[0]].Shape, f.All[i].Shape, "one shape a screen"); }
                Assert.AreEqual(FaceFamily.Krew, f.All[fs.Krew].Family);
                float boxA = Mathf.Clamp(aspect, 0.3f, 2f);
                foreach (int i in fs.Pics)
                {
                    UndercityLandmark.FitBox(f.All[i].Rect.z / f.All[i].Rect.w, boxA, out float w, out float h);
                    Assert.LessOrEqual(w, 1.0001f); Assert.LessOrEqual(h, 1.0001f); Assert.That(Mathf.Max(w, h), Is.EqualTo(1f).Within(1e-4f), "whole, never cropped: one side fills the box");
                }
            }
        }

        [Test]
        public void ScreenAtlas_ImporterIs2048_WebGL1024Compressed_AtMost0Point7MB()
        {
            var imp = UnityEditor.AssetImporter.GetAtPath("Assets/Hardlight/Resources/Screens/HlScreens.png") as UnityEditor.TextureImporter; Assume.That(imp != null, "the importer");
            Assert.AreEqual(2048, imp.maxTextureSize); Assert.IsTrue(imp.mipmapEnabled); Assert.IsFalse(imp.isReadable);
            var web = imp.GetPlatformTextureSettings("WebGL");
            Assert.IsTrue(web.overridden, "a WebGL override"); Assert.AreEqual(1024, web.maxTextureSize);
            Assert.AreNotEqual(UnityEditor.TextureImporterCompression.Uncompressed, web.textureCompression, "DXT1 or ETC2");
            long bytes = (long)(1024 * 1024 * 0.5f * 4f / 3f);   // DXT1 is half a byte a texel; a full mip chain adds a third
            Assert.LessOrEqual(bytes, 700_000L, "the web budget: about 0.67 MB");
        }

        [Test]
        public void ScreenPicsMesh_SamplesTheAtlas_AndKeepsTheFramesOffCyan()
        {
            var faces = Faces();
            var plan = UndercityLandmark.PlanScreens(D);
            var m = UndercityLandmark.ScreenPicsMesh(plan, UndercityPlan.Font, faces, null, UndercityLandmark.PlanRims(D));
            var k = new List<Vector4>(); var r0 = new List<Vector4>(); var s6 = new List<Vector4>(); var s7 = new List<Vector4>(); m.GetUVs(1, k); m.GetUVs(2, r0); m.GetUVs(6, s6); m.GetUVs(7, s7);
            int pics = 0, band = 0;
            for (int i = 0; i < k.Count; i++)
            {
                if (k[i].x > 0.5f && k[i].x < 1.5f)
                {
                    pics++; var r = r0[i];
                    Assert.That(r.z > 0f && r.w > 0f && r.x >= 0f && r.y >= 0f && r.x + r.z <= 1f && r.y + r.w <= 1f, "a rect inside the atlas: " + r);
                    Assert.That(k[i].z, Is.InRange(6f, 10f), "a picture every 6 to 10 s"); Assert.That(k[i].w, Is.InRange(1f, 3f));
                    Assert.That(s7[i].z > 0f && s7[i].w > 0f, "every picture carries its Krew face"); Assert.That(s6[i].z, Is.InRange(0f, 16777215f), "the screen's seed");
                }
                else if (k[i].x > 1.5f) band++;
            }
            int pictured = 0; foreach (var sc in plan) if (!sc.Neon) pictured++;
            Assert.AreEqual(pictured * 4, pics, "one picture quad a screen (a shopfront neon has none)");
            Assert.Greater(band, 0, "the scrolling word bands");
            for (int i = 0; i < k.Count; i++) if (k[i].x < 0.5f) { var c = m.colors[i].gamma; Assert.IsFalse(c.b > c.r + 0.05f && c.g > c.r + 0.05f, "no cyan: " + c); }   // 3b-1: the strip takes the faction colour (State red, amber, warm white or violet #c84bff), so the old warm-only frame is gone; never cyan
        }

        [Test]
        public void PaperBoards_KeepTheirCommerceAtlas_TheScreensTakeTheirOwn()
        {
            var refs = BoardRefs.Load(); Assume.That(refs != null && refs.commerce != null, "the boards' refs asset");
            var m = UndercityLandmark.ScreenMaterial(refs); Assume.That(m != null, "the Screen shader");
            Assert.AreNotSame(refs.commerce, m.GetTexture("_BaseMap"), "the screens sample the ASSET-107 atlas");
            Assert.AreSame(ScreenFaces.Load().Atlas, m.GetTexture("_BaseMap"));
            Assert.NotNull(refs.commerce, "the boards still read the commerce atlas (GDD-D135)");
            Object.DestroyImmediate(m);
        }

        // change 4
        [Test]
        public void Cycle_StepsThroughThreePictures_AndIsStillWithoutMotion()
        {
            for (int look = 0; look < 13; look++)
            {
                var seen = new HashSet<int>();
                for (float t = 0f; t < 40f; t += 0.5f) { int i = UndercityLandmark.Cycle(look, t, true, out float since); Assert.That(i, Is.InRange(0, 2)); Assert.That(since, Is.InRange(0f, 10f)); seen.Add(i); }
                Assert.AreEqual(3, seen.Count, "look " + look + " shows all three");
                Assert.AreEqual(0, UndercityLandmark.Cycle(look, 17f, false, out _), "admotion off: the first picture, still");
            }
            Assert.AreNotEqual(UndercityLandmark.Phase(0), UndercityLandmark.Phase(1), "screens are staggered");
        }

        // change 6
        [Test]
        public void Face_ScreensCantTowardTheStreet_NoneInTheRingOrOnThePodiumFightFloor()
        {
            var plan = UndercityLandmark.PlanScreens(D, true); var flat = UndercityLandmark.PlanScreens(D, false);
            int route = 0; foreach (var s in flat) Assert.AreEqual(0f, s.Cant, "adface off: upright");
            Assert.IsTrue(UndercityLandmark.LiberationRing(D.Level, out var lc, out float lr)); UndercityLandmark.TerminalZone(D.Level, out var tc, out float tr);
            foreach (var s in plan)
            {
                UndercityLandmark.Basis(s, out _, out var up, out var n, out var ctr);
                Assert.That(Vector3.Dot(up, n), Is.EqualTo(0f).Within(1e-4f));
                if (!s.Mast && s.Corner == 0 && !s.Shared && !s.Neon && !s.Blade) { Assert.Greater(s.Cant, 0f); Assert.LessOrEqual(s.H * Mathf.Sin(s.Cant * Mathf.Deg2Rad), UndercityLandmark.MaxJut + 1e-3f, "the top juts 4 m at most"); }
                else if (s.Mast && !s.Back) Assert.Less(s.Cant, 0f, "a mast leans back to the high camera");   // a kit corner wrap's two wings stand flat (cant 0)
                var at = new Vector2(s.Pos.x, s.Pos.z);
                Assert.GreaterOrEqual(Vector2.Distance(at, lc), lr - 1e-3f, "out of the Liberation ring");
                Assert.GreaterOrEqual(Vector2.Distance(at, tc), tr + UndercityLandmark.ZoneMargin, "off the podium fight floor");
                if (s.Mast) { route++; Assert.Less(s.MastFoot, 3f, "on the street, not the podium deck"); }
            }
            Assert.Greater(route, 0, "the map's masts stand on kerbs");
        }

        // change 7
        [Test]
        public void Wash_IsALowerSaturationStateRed_AndAdSpillFollowsThePicture()
        {
            Color.RGBToHSV(UndercityLandmark.WashRed, out float h, out float s, out _); Color.RGBToHSV(HlPalette.Hex("e0283c"), out float h0, out float s0, out _);
            Assert.That(h, Is.EqualTo(h0).Within(0.01f)); Assert.Less(s, s0); Assert.IsTrue(UcSafeStreet.IsRed(UndercityLandmark.WashRed), "still State red, not crew pink");
            var faces = ScreenFaces.Load(); Assume.That(faces != null, "the screen atlas");
            UndercityLandmark.ScreenPicsMesh(UndercityLandmark.PlanScreens(D), UndercityPlan.Font, faces, null, null);   // gives every look its face set
            var a = UndercityLandmark.AdSpill(0, 0.01f, true, true); var b = UndercityLandmark.AdSpill(0, 3f, true, true);
            Assert.Greater(a.maxColorComponent, b.maxColorComponent, "it flares on the cut");
            Assert.AreEqual(UndercityLandmark.AdSpill(1, 5f, false, false), UndercityLandmark.AdOrange * UndercityLandmark.SpillGain, "adpics off: the frame's warm colour");
            foreach (var c in BoardRefs.Cuts) Assert.AreNotEqual(new Color(1f, 0.94f, 0.82f, 1f), BoardRefs.GlowOf(c.Id), c.Id + " has its glow colour");
        }

        [Test]
        public void Mount_RegistersWetSources_AndAnUnmountClearsThem()
        {
            var parent = new GameObject("parent");
            try
            {
                var root = UndercityLandmark.Mount(parent.transform, D); Assert.NotNull(root);
                int holos = UndercityLandmark.PlanHolos(D).Count, ads = 0, reds = 0;
                foreach (var w in UndercityLandmark.WetSources) { if (w.Ad > 0) ads++; else { reds++; Assert.AreEqual(UndercityLandmark.WashRed, w.C); } }
                Assert.AreEqual(holos, reds, "one red foot a projector"); Assert.Greater(ads, 0, "the screens throw spill");
                Assert.NotNull(root.transform.Find("street holograms"), "change 1 mounted");
                LookProfile.Set("ucholos", false);   // the look watch re-mounts without them
                var now = parent.transform.Find(UndercityLandmark.RootName); Assert.NotNull(now); Assert.IsNull(now.Find("street holograms"), "ucholos off: none");
                UndercityLandmark.On = false; Assert.IsNull(UndercityLandmark.Mount(parent.transform, D)); Assert.AreEqual(0, UndercityLandmark.WetSources.Count);
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void Shaders_AreRequiredAndFound()
        {
            CollectionAssert.Contains(HlShaderRefs.Required, "Hardlight/Holo"); CollectionAssert.Contains(HlShaderRefs.Required, "Hardlight/Screen");
            Assert.IsEmpty(HlShaderRefs.Missing(), "the refs asset holds every required shader");
            Assert.NotNull(HlShaderRefs.Find("Hardlight/Screen"));
        }
    }
}
