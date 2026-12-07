using System.Collections.Generic;
using Hardlight.Gen.Maps;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity ads takeover, slice 2, sub-slice 7a, the Unity side (the rules are HardlightUndercityAdSitesTests in the sim tier): the map's sites as screens
    // (UndercityAdScreens, what 7b hands to the landmark) and the wayfinding plates under the transit deck (UndercityWayfinding), mounted from UndercityStateView.
    public class HardlightUndercityAdScreensTests
    {
        static District district; static List<AdSite> sites;
        static District D => district ??= new District(4, new List<HlEvent>());
        static List<AdSite> All => sites ??= UndercityAdSites.Read(AuthoredMap.LoadCached("undercity"));

        [SetUp] public void Up() { if (!NeonAdKit.Whole(NeonAdKit.TryLoad())) NeonAdKit.MarkLoggedForTests(); }   // no baked kit on this runner: the plan logs its one missing-kit error and uses plain frames
        [TearDown] public void Down() { UndercityStateView.Clear(); }

        [Test] public void EachWallAndMastSiteIsOneScreenAndACornerWrapIsTwo()
        {
            int want = 0; foreach (var s in All) { if (s.Mount == AdMount.Sign) continue; want += UndercityAdSites.Faces(s.Mount); }
            var plan = UndercityAdScreens.Plan(D, All);
            Assert.AreEqual(want, plan.Count);
            foreach (var sc in plan)
            {
                Assert.AreEqual(1f, sc.N.magnitude, 1e-3f); Assert.AreEqual(0f, sc.N.y, 1e-3f);
                if (!sc.Neon) { Assert.Greater(sc.W, 2.9f); Assert.Greater(sc.H, 2.9f); }
            }
        }

        [Test] public void TheScreensStayUnderTheTakeoversCapAndPassTheOldCapOf64()
        {
            var plan = UndercityAdScreens.Plan(D, All);
            Assert.LessOrEqual(plan.Count, KrewTakeover.MaxScreens); Assert.Greater(plan.Count, 64, "the groups of 3b-2 put screens past index 64");
            var looks = new HashSet<int>(); foreach (var s in plan) { if (!s.Back) Assert.IsTrue(looks.Add(s.Look), "unique look " + s.Look); Assert.Less(s.Look, KrewTakeover.MaxScreens); }
        }

        [Test] public void AGroupsBoardsStandAtTheirOwnDepthAndAPoleBoardRidesItsLift()
        {
            var plan = UndercityAdScreens.Plan(D, All); int k = 0, deep = 0, lifted = 0;
            foreach (var s in All)
            {
                if (s.Mount == AdMount.Sign || UndercityAdSites.IsRoof(s.Mount)) continue;
                var sc = plan[k]; k += UndercityAdSites.Faces(s.Mount);
                if (s.Dp > 0) { deep++; Assert.IsTrue(UndercityAdSites.IsWall(s.Mount), s.Id); }
                if (s.Lift > 0) { lifted++; Assert.AreEqual(s.Y + UndercityAdScreens.MastBottom + s.Lift, sc.Pos.y - sc.H * 0.5f, 1e-3f, s.Id); }
            }
            Assert.Greater(deep, 0, "a cluster's boards stand at different depths"); Assert.Greater(lifted, 3, "poles carry boards up the shaft");
        }

        [Test] public void WallScreensHangAtTheirBottomEdgeOnTheWallPlaneAndMastsStandOnTheirFooting()
        {
            var plan = UndercityAdScreens.Plan(D, All); int k = 0;
            foreach (var s in All)
            {
                if (s.Mount == AdMount.Sign) continue;
                var sc = plan[k]; k += UndercityAdSites.Faces(s.Mount);
                if (UndercityAdSites.IsWall(s.Mount)) { Assert.AreEqual(s.Y, sc.Pos.y - sc.H * 0.5f, 1e-3f, s.Id); Assert.IsFalse(sc.Mast, s.Id); }
                else if (UndercityAdSites.IsMast(s.Mount))
                {
                    Assert.IsTrue(sc.Mast, s.Id); Assert.AreEqual(s.Y, sc.MastFoot, 1e-3f); Assert.AreEqual(s.Y + UndercityAdScreens.MastBottom + s.Lift, sc.Pos.y - sc.H * 0.5f, 1e-3f, s.Id);
                    Assert.Less(sc.Cant, 0f, "a mast leans back toward the high camera");
                }
                else { Assert.AreEqual(s.Y, sc.Pos.y - sc.H * 0.5f, 1e-3f, s.Id); }   // a corner wrap's wing A or a blade's first face (the second follows it)
            }
        }

        [Test] public void EveryWayfindingSignDrawsItsWordInThePillarsFacePlaneWithNoPinkOrCyan()
        {
            var signs = UndercityAdSites.Signs(All); var font = UndercityPlan.Font;
            Assert.GreaterOrEqual(font.Way.Count, 5, "the way list is baked");
            var cues = UndercityWayPlan.Cues(Hardlight.Gen.Maps.AuthoredMap.LoadCached("undercity")); Assert.GreaterOrEqual(cues.Count, 3, "the cues are in the mesh the colour check reads");
            UndercityWayfinding.Build(signs, cues, font, null, out var plates, out var words, out int drawn);   // the mesh the game draws: plates, words and the cues' chevrons
            Assert.AreEqual(signs.Count, drawn, "every sign's word is in the font");
            Assert.Greater(words.vertexCount, signs.Count * 20); Assert.Greater(plates.vertexCount, 0);
            var lv = D.Level; var deck = signs.FindAll(x => x.Street == "avenue");
            UndercityWayfinding.Build(deck, font, null, out var deckPlates, out _, out _);
            foreach (var v in deckPlates.vertices) Assert.That(v.x, Is.InRange(lv.DeckX - 1f, lv.DeckX + lv.DeckW + 1f), "a deck plate stays under the deck");
            foreach (var m in new[] { plates, words })
                foreach (var c in m.colors)
                {
                    Color.RGBToHSV(c.gamma, out float h, out float sat, out float val);
                    if (sat > 0.25f) { Assert.That(Mathf.Abs(Mathf.DeltaAngle(h * 360f, 337f)), Is.GreaterThan(25f), "no Krew pink on the State's plate"); Assert.That(h * 360f, Is.Not.InRange(160f, 215f), "no cyan"); }
                }
        }

        [Test] public void AWordTheFontLacksLeavesItsSignOut()
        {
            var one = new List<AdSite> { new AdSite { Id = "t", Mount = AdMount.Sign, X = 323, Y = 6, Z = 26, Dir = 2, Street = "avenue", Fac = "state", Word = "NOTAWORD" } };
            UndercityWayfinding.Build(one, UndercityPlan.Font, null, out var plates, out var words, out int drawn);
            Assert.AreEqual(0, drawn); Assert.AreEqual(0, plates.vertexCount); Assert.AreEqual(0, words.vertexCount);
        }

        [Test] public void TheSignsMountFromTheStateViewWithTwoDrawsEvenWhileTheStateKitIsOff()
        {
            Assert.IsFalse(UndercityState.KitShown, "the State kit is off (kr0 2026-11-29)");
            Assert.IsNull(UndercityStateView.Sync(D));
            var w = UndercityWayfinding.Instance; Assert.IsNotNull(w); Assert.AreEqual(2, w.Draws); Assert.AreEqual(UndercityAdSites.Signs(All).Count, w.SignCount);
            Assert.AreEqual(2, w.GetComponentsInChildren<MeshRenderer>().Length);
            Assert.AreSame(w, UndercityWayfinding.Sync(D), "the same district builds once");
            UndercityStateView.Clear(); Assert.IsNull(UndercityWayfinding.Instance);
        }

        [Test] public void NoPropagandaBoardStandsInTheRoomOfAnAdSite()
        {
            LookProfile.SetAll(true);
            var rooms = UndercityAdSites.Boxes(All);
            foreach (int seed in new[] { 4, 4242 })
                foreach (var b in Billboards.Place(D, seed, HlDressing.Place(D, seed)))
                    foreach (var r in rooms)
                        Assert.IsFalse(b.Lo.x < r[3] && b.Hi.x > r[0] && b.Lo.y < r[4] && b.Hi.y > r[1] && b.Lo.z < r[5] && b.Hi.z > r[2], b.Kind + " at " + b.Pos + " (seed " + seed + ") stands in an ad site's room");
        }

        [Test] public void TheLandmarkMountCarriesTheWayfindingPlates()
        {
            LookProfile.SetAll(true); UndercityLandmark.On = true;
            var parent = new GameObject("mount test").transform;
            try
            {
                var root = UndercityLandmark.Mount(parent, D);
                Assert.IsNotNull(root); var w = UndercityWayfinding.Instance;
                Assert.IsNotNull(w, "the plates mount with the landmark"); Assert.AreEqual(parent, w.transform.parent, "beside the landmark's root, not inside it");
                Assert.AreEqual(UndercityAdSites.Signs(All).Count, w.SignCount);
            }
            finally { UndercityWayfinding.Clear(); Object.DestroyImmediate(parent.gameObject); }
        }

        static ScreenFaces Faces() { ScreenFaces.ForgetForTests(); return ScreenFaces.Load(); }

        [Test] public void StateSitesShowStateFaces_AndCorpSitesMegacorpFaces()
        {
            var f = Faces(); Assert.NotNull(f, "the face atlas loads");
            var plan = UndercityAdScreens.Plan(D, All); int state = 0, corp = 0;
            foreach (var sc in plan)
            {
                if (sc.Neon) { if (sc.State) state++; else corp++; continue; }   // a shopfront neon has no face
                var fs = UndercityLandmark.PlanFaces(f, sc.Look, sc.W / sc.H, UndercityLandmark.FamilyOf(sc)); Assert.NotNull(fs, "look " + sc.Look);
                foreach (int i in fs.Pics) Assert.AreEqual(sc.State ? FaceFamily.State : FaceFamily.Megacorp, f.All[i].Family, "screen " + sc.Look + " at " + sc.Pos);
                if (sc.State) state++; else corp++;
            }
            int wantState = 0; foreach (var s in All) if (s.Fac == "state" && s.Mount != AdMount.Sign) wantState += UndercityAdSites.Faces(s.Mount);
            Assert.AreEqual(wantState, state, "the State sites are the State screens"); Assert.Greater(corp, state);
            // the built mesh gives each screen its own family's pool (FacesOf is set by it)
            UndercityLandmark.ScreenPicsMesh(plan, UndercityPlan.Font, f, null, null);
            foreach (var sc in plan) if (!sc.Neon) foreach (int i in UndercityLandmark.FacesOf(sc.Look).Pics) Assert.AreEqual(sc.State ? FaceFamily.State : FaceFamily.Megacorp, f.All[i].Family);
        }

        [Test] public void AnUltraWideScreenFallsBackToTheWideFaces_AndTheWideRestoredCard()
        {
            var f = Faces(); Assert.NotNull(f);
            Assert.AreEqual(f.Restored, UndercityLandmark.RestoredFor(f, 4f), "no UltraWide restored card: the Wide one, letterboxed");
            Assert.Greater(UndercityLandmark.RestoredFor(f, 4f).z, 0f);
            Assert.AreEqual(f.Restored, UndercityLandmark.RestoredFor(f, 2f)); Assert.AreEqual(f.RestoredV, UndercityLandmark.RestoredFor(f, 0.5f));
            foreach (var fam in new[] { FaceFamily.Megacorp, FaceFamily.State })
            {
                var fs = UndercityLandmark.PlanFaces(f, 3, 3.6f, fam); Assert.NotNull(fs, "a 12 x 3 wall board gets faces: " + fam);
                foreach (int i in fs.Pics) Assert.That(f.All[i].Shape, Is.EqualTo(FaceShape.Wide).Or.EqualTo(FaceShape.UltraWide), "the nearest packed shape");
            }
            bool any = false; foreach (var sc in UndercityAdScreens.Plan(D, All)) if (sc.W / sc.H > 3f) any = true;
            Assert.IsTrue(any, "the map has 12 x 3 boards");
        }

        [Test] public void NoSignWordSaysWave()
        {
            foreach (var s in UndercityAdSites.Signs(All)) StringAssert.DoesNotContain("wave", s.Word.ToLowerInvariant());
            foreach (var w in UndercityPlan.Font.Way) { StringAssert.DoesNotContain("wave", w.En.ToLowerInvariant()); Assert.LessOrEqual(w.En.Length, 10); Assert.LessOrEqual(w.Zh.Length, 4); Assert.IsTrue(UndercityPlan.Font.Covers(w.Zh) && UndercityPlan.Font.Covers(w.En), w.En); }
        }
    }
}
