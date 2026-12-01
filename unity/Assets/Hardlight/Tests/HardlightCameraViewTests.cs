using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The camera views (kr0, 2026-11-02): one rule per test. The views only move the lens; the aim ray is cast from the camera (HlInput.Aim),
    // except in the top-down view, whose ray starts at the pivot (HlAim.TopDownRay).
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

        // kr0 playtest 2026-11-22 (20261122073236-c73bb887, "the reticle is stuck on the character"): in the top-down view the screen-centre
        // ray came down 2 to 5 m past the feet whatever the mouse did. Its aim ray now starts at the pivot and the pitch sets the reach.
        static Vector3 FloorHit(Vector3 o, Vector3 d) => o + d * (o.y / -d.y);

        [Test]
        public void TopDown_TheCameraCentreRay_LandsOnTheMech()
        {
            var p = V(CameraView.TopDown); var pivot = new Vector3(0, p.Height, 0);
            foreach (float pitch in new[] { p.PitchMin, p.PitchMax })
            {
                var d = Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward;   // the lens sits on the pivot's line (no shoulder): the ray passes the pivot
                Assert.Less(FloorHit(pivot, d).magnitude, 6f, "the old ray: the reticle never leaves the mech (the bug)");
            }
        }

        [Test]
        public void TopDown_TheAimRay_ReachesOutAlongTheHeading_AndThePitchSetsHowFar()
        {
            var p = V(CameraView.TopDown); var feet = Vector3.zero; var pivot = feet + Vector3.up * p.Height;
            HlAim.TopDownRay(pivot, feet, 0f, p.PitchMin, p.PitchMin, p.PitchMax, out var o, out var far);
            Assert.AreEqual(pivot, o, "from the pivot, so walls behind the mech never take the shot");
            var hitFar = FloorHit(o, far);
            Assert.AreEqual(HlAim.TopFar, hitFar.z, 0.01f, "the flattest pitch aims TopFar ahead"); Assert.AreEqual(0f, hitFar.x, 0.01f);
            HlAim.TopDownRay(pivot, feet, 0f, p.PitchMax, p.PitchMin, p.PitchMax, out _, out var near);
            Assert.AreEqual(HlAim.TopNear, FloorHit(o, near).z, 0.01f, "the steepest pitch aims TopNear ahead");
            HlAim.TopDownRay(pivot, feet, 90f, p.PitchMin, p.PitchMin, p.PitchMax, out _, out var east);
            Assert.AreEqual(HlAim.TopFar, FloorHit(o, east).x, 0.01f, "the heading follows the camera's yaw");
            HlAim.TopDownRay(pivot, feet, 0f, p.PitchMin - 20f, p.PitchMin, p.PitchMax, out _, out var deck);
            Assert.AreEqual(HlAim.TopFar, FloorHit(o, deck).z, 0.01f, "a pitch under the range (a deck's clamp) keeps the far reach");
        }

        // kr0 2026-11-30 ("we should be able to move the mouse around and shoot things it shouldn't be stuck to the character"): in Top-down the
        // mouse moves a free cursor on the screen (kept on it, scaled by the mouse setting), and the aim is the lens ray through it.
        [Test]
        public void TopDown_TheMouseMovesAFreeCursor_KeptOnScreen_AndScaledByTheMouseSetting()
        {
            var screen = new Vector2(1920, 1080);
            var px = HlInput.MoveTopCursor(new Vector2(960, 540), new Vector2(100, -50), ChaseCamera.DefaultSensitivity, screen);
            Assert.AreEqual(new Vector2(1060, 490), px, "1:1 at the default mouse setting");
            px = HlInput.MoveTopCursor(new Vector2(960, 540), new Vector2(100, 0), ChaseCamera.DefaultSensitivity * 2f, screen);
            Assert.AreEqual(1160f, px.x, 0.01f, "the mouse setting scales it");
            px = HlInput.MoveTopCursor(new Vector2(1900, 10), new Vector2(300, -300), ChaseCamera.DefaultSensitivity, screen);
            Assert.AreEqual(new Vector2(1920, 0), px, "kept on the screen");
            px = HlInput.MoveTopCursor(new Vector2(960, 540), new Vector2(float.NaN, 5), ChaseCamera.DefaultSensitivity, screen);
            Assert.AreEqual(new Vector2(960, 540), px, "a bad pointer frame is dropped");
        }

        [Test]
        public void TopDown_TheAimIsTheLensRayThroughTheCursor_AndTheCrosshairLeavesTheCentre()
        {
            var go = new GameObject("top cursor test"); var camGo = new GameObject("top cursor cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>(); cc.View = CameraView.TopDown; cc.Pitch = 54f;
                cc.Follow(Vector3.zero, null, 1f);
                var input = new HlInput { Chase = cc };
                Assert.IsTrue(input.AimOffCentre && input.TopDownCursor);
                input.ResetTopCursor();
                var px = input.TopCursor;
                Assert.Greater(px.y, Screen.height * 0.5f, "the cursor starts over the screen centre, ahead of the mech");
                var raid = new Raid(HlTune.Seed, 1);
                var m = raid.Mechs[0]; cc.Follow(new Vector3(m.X, m.Y, m.Z), raid.District, 1f);
                var aim = input.FrameAim(raid, 0);
                var back = cc.Cam.WorldToScreenPoint(aim);
                Assert.Greater(back.z, 0f);
                Assert.AreEqual(px.x, back.x, 1f, "the aim is drawn under the cursor"); Assert.AreEqual(px.y, back.y, 1f);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        // kr0 2026-12-01 (8b22bd88): Shoulder is the default, once for every saved choice; T steps through the views.
        [Test]
        public void TheDefault_IsShoulder_AndTStepsThroughEveryView()
        {
            int was = PlayerPrefs.GetInt(CameraViews.Key, -1), ver = PlayerPrefs.GetInt(CameraViews.VersionKey, -1);
            try
            {
                PlayerPrefs.SetInt(CameraViews.Key, (int)CameraView.TopDown); PlayerPrefs.DeleteKey(CameraViews.VersionKey);
                Assert.AreEqual((int)CameraView.Shoulder, CameraViews.Load(), "an old Top-down choice moves to Shoulder once");
                CameraViews.Save((int)CameraView.TopDown); Assert.AreEqual((int)CameraView.TopDown, CameraViews.Load(), "then the player's pick sticks");
                Assert.AreEqual(1, CameraViews.Next(0)); Assert.AreEqual(0, CameraViews.Next(CameraViews.Names.Length - 1));
            }
            finally
            {
                if (was < 0) PlayerPrefs.DeleteKey(CameraViews.Key); else PlayerPrefs.SetInt(CameraViews.Key, was);
                if (ver < 0) PlayerPrefs.DeleteKey(CameraViews.VersionKey); else PlayerPrefs.SetInt(CameraViews.VersionKey, ver);
            }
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

        // kr0 2026-11-30 ("i can't move the cross hair. its stuck to the character"): the P3 lift tipped the lens down over a big body and the aim
        // rode the camera's centre ray onto the mech. The aim now comes from the unlifted lens, and the HUD draws the crosshair on that aim point.
        [Test] public void ALiftedLens_AimsFromTheUnliftedLens_SoTheMousePitchStillMovesTheAim()
        {
            var go = new GameObject("lift aim test"); var camGo = new GameObject("lift aim cam");
            bool lift = Hardlight.Runtime.Dressing.LookProfile.BossLift; Hardlight.Runtime.Dressing.LookProfile.BossLift = true;
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 4f; cc.Shoulder = 0f; cc.Yaw = 0f; cc.Pitch = 0f;
                var feet = Vector3.zero;
                cc.Blockers.Add(new CamBlocker { Base = feet + new Vector3(0, 0, -4f), R = 1.5f, H = 10f });   // a big body right behind the mech
                cc.SnapLens(); cc.Follow(feet, null, 1f);
                Assert.IsTrue(cc.Lifted, "the body behind lifts the lens");
                Assert.Greater(Vector3.Angle(cc.Cam.transform.forward, Vector3.forward), 20f, "the lifted lens looks down");
                Assert.Less(Vector3.Angle(cc.AimRot * Vector3.forward, Vector3.forward), 1f, "the aim keeps the mouse's level look");
                var input = new HlInput { Chase = cc };
                Assert.IsTrue(input.AimOffCentre, "the crosshair leaves the screen centre while lifted");
                cc.Pitch = 20f; cc.Follow(feet, null, 1f);
                Assert.Less(Vector3.Angle(cc.AimRot * Vector3.forward, Quaternion.Euler(20f, 0f, 0f) * Vector3.forward), 1f, "the mouse pitch still moves the aim");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Hardlight.Runtime.Dressing.LookProfile.BossLift = lift; }
        }

        [Test] public void AChaseLensPulledInByABodyBehindTheMech_HidesTheMech_AndTheOpenChaseShowsIt()
        {
            var go = new GameObject("lens hide test"); var camGo = new GameObject("lens hide cam"); var mech = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var hide = new MechLensHide();
            bool lift = Hardlight.Runtime.Dressing.LookProfile.BossLift; Hardlight.Runtime.Dressing.LookProfile.BossLift = false;   // the pull-in rule itself (`look bosslift` lifts over the body instead: HardlightLensFadeTests)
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
            finally { hide.Restore(); Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(mech); Hardlight.Runtime.Dressing.LookProfile.BossLift = lift; }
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

        [Test] public void ChaseCameraLook_DropsWarpSpikesAndBoundsTurns()
        {
            Assert.AreEqual(new Vector2(25f, -15f), ChaseCamera.FilterDelta(new Vector2(25f, -15f), ChaseCamera.DefaultSensitivity), "normal mouse delta passes unchanged");
            Assert.AreEqual(Vector2.zero, ChaseCamera.FilterDelta(new Vector2(ChaseCamera.MaxLookPx + 50f, 0f), ChaseCamera.DefaultSensitivity), "horizontal pointer-lock warp spike is dropped");
            Assert.AreEqual(Vector2.zero, ChaseCamera.FilterDelta(new Vector2(0f, -(ChaseCamera.MaxLookPx + 50f)), ChaseCamera.DefaultSensitivity), "vertical pointer-lock warp spike is dropped");
            Assert.AreEqual(Vector2.zero, ChaseCamera.FilterDelta(new Vector2(float.NaN, 10f), ChaseCamera.DefaultSensitivity), "non-finite delta is dropped");
            var capped = ChaseCamera.FilterDelta(new Vector2(300f, -300f), 1f);
            Assert.AreEqual(ChaseCamera.MaxLookDeg, capped.x, 1e-4f);
            Assert.AreEqual(-ChaseCamera.MaxLookDeg, capped.y, 1e-4f);

            var go = new GameObject("look filter test"); var camGo = new GameObject("look filter cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Yaw = 90f; cc.Pitch = 12f; cc.Sensitivity = ChaseCamera.DefaultSensitivity;
                cc.Look(new Vector2(2000f, -1500f));
                Assert.AreEqual(90f, cc.Yaw, 1e-4f, "warp spike leaves yaw untouched");
                Assert.AreEqual(12f, cc.Pitch, 1e-4f, "warp spike leaves pitch untouched");
                cc.Look(new Vector2(20f, 10f));
                Assert.AreEqual(90f + 20f * ChaseCamera.DefaultSensitivity, cc.Yaw, 1e-4f);
                Assert.AreEqual(12f - 10f * ChaseCamera.DefaultSensitivity, cc.Pitch, 1e-4f);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }

        [Test] public void ActorViewsLerpAimDeg_CrossesSouthSeamWithoutSpinningThroughNorth()
        {
            float deg = ActorViews.LerpAimDeg(3.10f, -3.10f, 0.5f);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(deg, 180f)), Is.LessThan(0.5f), $"crossing +pi..-pi must stay near South (180), got {deg}");
        }
    }
}
