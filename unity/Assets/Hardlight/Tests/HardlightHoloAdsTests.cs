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

        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityLandmark.On = true; }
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
            LookProfile.SetAll(true); LookProfile.Set("adpirate", true); Assert.That(LookProfile.HoloAdStamp, Is.Not.EqualTo(all), "adpirate");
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

        // change 3
        [Test]
        public void ScreenPictures_AreCommerceCuts_ClearOfEveryWordBand()
        {
            foreach (var p in UndercityLandmark.ScreenPics)
            {
                int ci = System.Array.FindIndex(BoardRefs.Cuts, c => c.Id == p.Id);
                Assert.GreaterOrEqual(ci, 0, p.Id + " is a v0 cut"); var cut = BoardRefs.Cuts[ci];
                Assert.AreEqual(Faction.Commerce, cut.Fac, p.Id + ": megacorp only");
                CollectionAssert.DoesNotContain(BoardRefs.Excluded, p.Id);
                foreach (var band in cut.Bands) Assert.IsFalse(p.Pic.Overlaps(band), p.Id + ": no drawn word in the picture");
                Assert.That(p.Pic.xMin >= 0f && p.Pic.yMin >= 0f && p.Pic.xMax <= 1f && p.Pic.yMax <= 1f, p.Id);
            }
        }

        [Test]
        public void ScreenPicsMesh_SamplesTheAtlas_AndKeepsTheFramesWarm()
        {
            var refs = BoardRefs.Load(); Assume.That(refs != null && refs.commerce != null, "the boards' refs asset");
            var plan = UndercityLandmark.PlanScreens(D);
            var m = UndercityLandmark.ScreenPicsMesh(plan, UndercityPlan.Font, refs, null, UndercityLandmark.PlanRims(D));
            var k = new List<Vector4>(); var r0 = new List<Vector4>(); m.GetUVs(1, k); m.GetUVs(2, r0);
            int pics = 0, band = 0;
            for (int i = 0; i < k.Count; i++)
            {
                if (k[i].x > 0.5f && k[i].x < 1.5f)
                {
                    pics++; var r = r0[i];
                    Assert.That(r.z > 0f && r.w > 0f && r.x >= 0f && r.y >= 0f && r.x + r.z <= 1f && r.y + r.w <= 1f, "a rect inside the atlas: " + r);
                    Assert.That(k[i].z, Is.InRange(6f, 10f), "a picture every 6 to 10 s"); Assert.AreEqual(UndercityLandmark.PicsPerScreen, k[i].w);
                }
                else if (k[i].x > 1.5f) band++;
            }
            Assert.AreEqual(plan.Count * 4, pics, "one picture quad a screen");
            Assert.Greater(band, 0, "the scrolling word bands");
            for (int i = 0; i < k.Count; i++) if (k[i].x < 0.5f) { var c = m.colors[i].gamma; Assert.GreaterOrEqual(c.r + 1e-3f, c.b, "warm frames: " + c); }   // change 5 waits: no new colour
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
        public void Face_ScreensCantTowardTheStreet_RouteMastsKeepOffTheRingTheSquareAndThePodium()
        {
            var plan = UndercityLandmark.PlanScreens(D, true); var flat = UndercityLandmark.PlanScreens(D, false);
            int route = 0; foreach (var s in flat) Assert.AreEqual(0f, s.Cant, "adface off: upright");
            Assert.IsTrue(UndercityLandmark.LiberationRing(D.Level, out var lc, out float lr)); UndercityLandmark.TerminalZone(D.Level, out var tc, out float tr);
            foreach (var s in plan)
            {
                UndercityLandmark.Basis(s, out _, out var up, out var n, out var ctr);
                Assert.That(Vector3.Dot(up, n), Is.EqualTo(0f).Within(1e-4f));
                if (!s.Mast) { Assert.Greater(s.Cant, 0f); Assert.LessOrEqual(s.H * Mathf.Sin(s.Cant * Mathf.Deg2Rad), UndercityLandmark.MaxJut + 1e-3f, "the top juts 4 m at most"); }
                else Assert.Less(s.Cant, 0f, "a mast leans back to the high camera");
                if (!s.Route) continue;
                route++;
                var at = new Vector2(s.Pos.x, s.Pos.z);
                Assert.GreaterOrEqual(Vector2.Distance(at, lc), lr + UndercityLandmark.RingMargin, "out of the Liberation ring");
                Assert.GreaterOrEqual(Vector2.Distance(at, tc), tr + UndercityLandmark.ZoneMargin, "off the podium fight floor");
                Assert.GreaterOrEqual(Vector2.Distance(at, UndercityLandmark.MarketAt), UndercityLandmark.MarketRadius + 8f, "the square keeps its own masts");
                Assert.Less(s.MastFoot, 3f, "on the street, not the podium deck");
                Assert.GreaterOrEqual(s.Pos.y - s.H * 0.5f - s.MastFoot, 11f - 1e-3f, "the panel clears 11 m (A2)");
            }
            Assert.That(route, Is.InRange(1, UndercityLandmark.MaxRouteMasts * UndercityLandmark.Routes.Length), "ad masts along the routes");
            for (int i = 0; i < plan.Count; i++) for (int j = i + 1; j < plan.Count; j++)
                if (plan[i].Route && plan[j].Route) Assert.GreaterOrEqual(Vector2.Distance(new Vector2(plan[i].Pos.x, plan[i].Pos.z), new Vector2(plan[j].Pos.x, plan[j].Pos.z)), UndercityLandmark.RouteMastGap - 1e-3f);
        }

        // change 7
        [Test]
        public void Wash_IsALowerSaturationStateRed_AndAdSpillFollowsThePicture()
        {
            Color.RGBToHSV(UndercityLandmark.WashRed, out float h, out float s, out _); Color.RGBToHSV(HlPalette.Hex("e0283c"), out float h0, out float s0, out _);
            Assert.That(h, Is.EqualTo(h0).Within(0.01f)); Assert.Less(s, s0); Assert.IsTrue(UcSafeStreet.IsRed(UndercityLandmark.WashRed), "still State red, not crew pink");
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
