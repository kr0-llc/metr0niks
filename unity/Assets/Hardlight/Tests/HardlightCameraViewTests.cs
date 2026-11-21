using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The camera views (kr0, 2026-11-02): one rule per test. The views only move the lens; the aim ray is cast from the camera (HlInput.Aim),
    // so the sim input never depends on which view is on.
    public class HardlightCameraViewTests
    {
        const float D = 21f, Min = 10f, H = 9.5f, S = 4.2f, F = 58f;
        static ViewParams V(CameraView v) => CameraViews.For(v, D, Min, H, S, F);

        [Test]
        public void Chase_IsTodaysCamera()
        {
            var p = V(CameraView.Chase);
            Assert.AreEqual(D, p.Distance); Assert.AreEqual(H, p.Height); Assert.AreEqual(S, p.Shoulder); Assert.AreEqual(F, p.Fov); Assert.AreEqual(Min, p.MinDistance);
        }

        [Test]
        public void FarChase_IsThirtyPercentFartherAndFourMetresHigher()
        {
            var p = V(CameraView.FarChase);
            Assert.AreEqual(D * 1.3f, p.Distance, 1e-4f); Assert.AreEqual(H + 4f, p.Height, 1e-4f); Assert.AreEqual(S, p.Shoulder);
        }

        [Test]
        public void Shoulder_IsCloserAndOffsetFurtherRight()
        {
            var p = V(CameraView.Shoulder);
            Assert.Less(p.Distance, D); Assert.Greater(p.Shoulder, S); Assert.Less(p.MinDistance, Min);
        }

        [Test]
        public void TopDown_LooksDownAndSitsOnTheMech()
        {
            var p = V(CameraView.TopDown);
            Assert.GreaterOrEqual(p.PitchMin, 40f); Assert.AreEqual(0f, p.Shoulder); Assert.Greater(p.Distance, D);
            Assert.AreEqual(CameraViews.PitchLo, V(CameraView.Chase).PitchMin, "the other views keep the free pitch range");
        }

        [Test]
        public void TheSetting_IsSavedAsHlCamera_AndClamped()
        {
            Assert.AreEqual("hl.camera", CameraViews.Key);
            var was = PlayerPrefs.GetInt(CameraViews.Key, -1);
            try
            {
                CameraViews.Save(2); Assert.AreEqual(2, CameraViews.Load());
                CameraViews.Save(99); Assert.AreEqual(CameraViews.Names.Length - 1, CameraViews.Load());
                CameraViews.Save(-5); Assert.AreEqual(0, CameraViews.Load());
            }
            finally { if (was < 0) PlayerPrefs.DeleteKey(CameraViews.Key); else PlayerPrefs.SetInt(CameraViews.Key, was); }
        }

        [Test]
        public void TheHandCard_ShowsKeyNameCostAndReady()
        {
            var ready = HlHud.HandText(2, Power.Trace, true); var short_ = HlHud.HandText(2, Power.Trace, false);
            StringAssert.Contains("2", ready); StringAssert.Contains("TRACE", ready); StringAssert.Contains("20", ready); StringAssert.Contains("READY", ready);
            StringAssert.DoesNotContain("READY", short_);
        }
    
        // ---- aim at the floor and upward (kr0, 2026-11-07: "can't aim at floor nor up, like when under the overpass")

        [Test]
        public void UnderADeck_ThePitchReachesTheFloorAndTheUnderside()
        {
            Assert.AreEqual(30f, CameraViews.DeckPitch(55f, 1f), 1e-4f, "down to 30 degrees under the deck (was a level 4)");
            Assert.AreEqual(-35f, CameraViews.DeckPitch(-50f, 1f), 1e-4f);
            Assert.AreEqual(20f, CameraViews.DeckPitch(20f, 1f), 1e-4f, "a pitch inside the range is kept");
            Assert.AreEqual(55f, CameraViews.DeckPitch(55f, 0f), 1e-4f, "open sky keeps the view's own range");
            Assert.AreEqual(-35f, CameraViews.PitchLo, "open-sky upward look is -35 (was -25)");
        }

        // A clear street cell under the transit deck on the default seed: inside the deck band, a z with no pillar for 30 m ahead.
        static Vector3 UnderDeck(Raid r)
        {
            var lv = r.Level; int low = 0, roofs = 0;
            for (int dx = lv.DeckW / 2; dx < lv.DeckW - 2; dx++)
            {
                float x = lv.DeckX + dx + 0.5f;
                for (int z = 20; z < r.District.Grid.D - 50; z++)
                {
                    float f = r.FloorAt(x, z + 0.5f, 1f, 3f);
                    if (f > 3f) continue; low++;
                    if (!r.District.Ray(x, f + 10.5f, z + 0.5f, 0, 1, 0, 12f, out _, out _, out _, out _)) continue; roofs++;
                    bool clear = true;
                    for (int k = 0; k <= 30 && clear; k += 2) if (r.Blocked(x, z + 0.5f + k, f, 1f, 8f)) clear = false;
                    if (clear) return new Vector3(x, f, z + 0.5f);
                }
            }
            Assert.Fail($"no clear street under the deck on this seed (street cells {low}, under a roof {roofs}, DeckX {lv.DeckX})");
            return default;
        }

        static Vector3 AimFrom(Raid r, Vector3 feet, float pitch, out Vector3 camPos)
        {
            var go = new GameObject("aim test"); var camGo = new GameObject("aim test cam");
            try
            {
                var cam = camGo.AddComponent<Camera>(); var cc = go.AddComponent<ChaseCamera>(); cc.Cam = cam;
                cc.Distance = 19f; cc.Height = 7.5f; cc.Shoulder = 7f; cc.MinDistance = 13f; cc.Fov = 60f;   // the runner's look-3 numbers
                cc.Yaw = 0f; cc.Pitch = pitch;
                for (int i = 0; i < 4; i++) cc.Follow(feet, r.District, 1f);   // settle the deck blend and the pull-in
                camPos = cam.transform.position;
                return HlAim.Point(cam.transform.position, cam.transform.forward, cc.Pivot, feet, r, out _);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test]
        public void UnderTheDeck_PitchedDown_TheAimHitsTheFloorInFrontOfTheMech()
        {
            var r = new Raid(HlTune.Seed, 1, false); var feet = UnderDeck(r);
            var p = AimFrom(r, feet, 55f, out _);
            Assert.AreEqual(feet.y, p.y, 1.01f, $"on the floor, not the deck or a wall ({p})");
            Assert.Greater(p.z - feet.z, 0f, "in front of the mech");
            Assert.Less(new Vector2(p.x - feet.x, p.z - feet.z).magnitude, 30f, $"within 30 m ({p} from {feet})");
        }

        [Test]
        public void UnderTheDeck_PitchedUp_TheAimRisesAboveEyeHeightOrMeetsTheUnderside()
        {
            var r = new Raid(HlTune.Seed, 1, false); var feet = UnderDeck(r);
            var p = AimFrom(r, feet, -35f, out var cam);
            Assert.Greater(p.y, feet.y + r.Move.EyeHeight, $"above eye height or on the deck's underside ({p})");
            Assert.Greater(cam.y, r.FloorAt(cam.x, cam.z, 0f, cam.y) + 0.5f, $"the lens stays above the street ({cam})");
        }

        [Test]
        public void InTheOpen_PitchedDown_TheAimHitsTheFloorAhead()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            var feet = new Vector3(m.X, m.Y, m.Z);
            Assert.IsFalse(r.District.Ray(feet.x, feet.y + 10.5f, feet.z, 0, 1, 0, 40f, out _, out _, out _, out _), "the insertion point is under open sky");
            var p = AimFrom(r, feet, 55f, out var cam);
            Assert.Less(p.y, feet.y + 1.5f, $"on the floor ({p})");
            Assert.Greater(p.z - cam.z, 0f, "ahead of the camera");
        }
    
        [Test]
        public void InTheOpen_PitchedUp_TheLensStaysAboveTheFloor_AndTheAimRises()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            var feet = new Vector3(m.X, m.Y, m.Z);
            var p = AimFrom(r, feet, -35f, out var cam);
            Assert.Greater(cam.y, r.FloorAt(cam.x, cam.z, 0f, cam.y) + 0.5f, $"the lens is not under the street ({cam})");
            Assert.Greater(p.y, feet.y + r.Move.EyeHeight, $"the aim rises ({p})");
        }

        [Test]
        public void WalkingUnderADeck_WritesTheDeckClampIntoThePitch_SoTheMouseHasNoDeadZone()
        {
            var r = new Raid(HlTune.Seed, 1, false); var feet = UnderDeck(r);
            var go = new GameObject("pitch test"); var camGo = new GameObject("pitch test cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Pitch = 55f;
                cc.Follow(feet, r.District, 1f);                    // a whole second under the deck: the blend is at 1
                Assert.AreEqual(CameraViews.DeckPitchHi, cc.Pitch, 1e-3f, "the stored pitch is the one on screen");
                float before = cc.Pitch; cc.Look(new Vector2(0, 10f));   // the mouse moves up a little
                Assert.Less(cc.Pitch, before, "the first mouse move turns the view at once");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test] public void AJumpOfMoreThanFifteenMetres_SnapsTheLens_ItDoesNotEaseOutOfABodyForASecond()
        {
            Assert.IsFalse(ChaseCamera.IsJump(Vector3.zero, new Vector3(10f, 0, 0)));
            Assert.IsTrue(ChaseCamera.IsJump(Vector3.zero, new Vector3(0, 0, 16f)));
            var go = new GameObject("snap test"); var camGo = new GameObject("snap test cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                var far = new Vector3(200f, 0, 200f);
                cc.Follow(Vector3.zero, null, 1f);                                   // settled at the old place
                cc.Blockers.Add(new CamBlocker { Base = far, R = 3f, H = 7f });      // a Bulwark where the mech lands, pivot inside it
                cc.Follow(far, null, 1f / 60f);
                float jumped = cc.ShownDistance;
                var cc2 = go.AddComponent<ChaseCamera>(); cc2.Cam = camGo.GetComponent<Camera>();
                cc2.Blockers.Add(new CamBlocker { Base = far, R = 3f, H = 7f });
                cc2.Follow(far, null, 1f / 60f);                                     // first ever frame there: the reference
                Assert.AreEqual(cc2.ShownDistance, jumped, 0.5f, "the jump frame looks as a fresh camera does, not as the eased old state");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }
            // Op 2 playthrough bug 1 (2026-11-21): against a wall the lens pulled in to LensMin, inside the mech's drawn body, and the screen was
        // the mech's shoulder. The followed mech draws shadows only while the lens is within HidePad of its body; ShowPad clear brings it back.
        [Test] public void TheLensInsideTheMechsBody_HidesTheMech_WithHysteresis()
        {
            var body = new Bounds(new Vector3(0, 3.4f, 0), new Vector3(5f, 6.8f, 5f));      // a 6.8 m mech with its guns, as measured in op 2
            Assert.IsTrue(MechLensHide.Want(new Vector3(0, 6f, 1f), body, false), "inside the body: hidden");
            Assert.IsTrue(MechLensHide.Want(new Vector3(0, 6.8f + MechLensHide.HidePad - 0.1f, 0), body, false), "within HidePad over the head: hidden");
            Assert.IsFalse(MechLensHide.Want(new Vector3(0, 6.8f + MechLensHide.HidePad + 0.1f, 0), body, false), "a normal close chase 2 m and more over the head keeps the mech");
            Assert.IsTrue(MechLensHide.Want(new Vector3(0, 6.8f + MechLensHide.ShowPad - 0.1f, 0), body, true), "once hidden it stays hidden until ShowPad clear (no flicker)");
            Assert.IsFalse(MechLensHide.Want(new Vector3(0, 6.8f + MechLensHide.ShowPad + 0.1f, 0), body, true));
            Assert.Less(MechLensHide.HidePad, MechLensHide.ShowPad);
        }

        [Test] public void AChaseLensPulledInByABodyBehindTheMech_HidesTheMech_AndTheOpenChaseShowsIt()
        {
            var go = new GameObject("lens hide test"); var camGo = new GameObject("lens hide cam"); var mech = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var hide = new MechLensHide();
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 4f; cc.Shoulder = 0f; cc.Yaw = 0f; cc.Pitch = 0f;   // the pivot inside the body, as in the op 2 build (feet + 4 m)
                var feet = Vector3.zero;
                mech.transform.position = feet + Vector3.up * 3.4f; mech.transform.localScale = new Vector3(5f, 6.8f, 5f);
                var mr = mech.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                cc.Follow(feet, null, 1f);
                hide.Tick(mech.transform, cc.Cam.transform.position, true);
                Assert.IsFalse(hide.Hidden, "the open chase, 19 m back: the mech draws");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, mr.shadowCastingMode);
                cc.Blockers.Add(new CamBlocker { Base = feet + new Vector3(0, 0, -4f), R = 1.5f, H = 10f });   // a body right behind: the lens pulls in to LensMin
                cc.SnapLens(); cc.Follow(feet, null, 1f);
                Assert.Less(cc.ShownDistance, 3f, "the lens is pulled in close to the pivot");
                hide.Tick(mech.transform, cc.Cam.transform.position, true);
                Assert.IsTrue(hide.Hidden, "the lens inside the mech: the mech hides");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, mr.shadowCastingMode, "its shadow stays");
                hide.Tick(mech.transform, cc.Cam.transform.position, false);
                Assert.IsFalse(hide.Hidden, "not allowed (photo mode, Netsight, free camera): drawn again");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, mr.shadowCastingMode, "the old shadow mode comes back");
            }
            finally { hide.Restore(); Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(mech); }
        }

        // Op 2 perf pass (2026-11-21): the district remesh stops once a frame spent its budget, but always does at least one chunk.
        [Test] public void TheRemeshBudget_StopsAfterTheBudget_ButNeverStarves()
        {
            Assert.IsTrue(DistrictView.RemeshMore(0, 6, 99.0, 2.5f), "the first chunk always remeshes");
            Assert.IsTrue(DistrictView.RemeshMore(1, 6, 1.0, 2.5f));
            Assert.IsFalse(DistrictView.RemeshMore(1, 6, 2.6, 2.5f), "past the budget: the rest wait a frame");
            Assert.IsFalse(DistrictView.RemeshMore(6, 6, 0.0, 2.5f), "never more than RemeshPerFrame");
            Assert.IsTrue(DistrictView.RemeshMore(5, 6, 99.0, 0f), "budget 0: the old count-only rule");
        }
    }
}
