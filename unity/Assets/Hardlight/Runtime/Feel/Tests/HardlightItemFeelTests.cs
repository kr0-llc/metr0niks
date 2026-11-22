using System;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Pack A's views (plan A2, item 3): the cue map, the synth, the parts on the rig, the garage text. One rule per test.
    public class HardlightItemFeelTests
    {
        static HlEvent Shot(float v, int b = 1) => new HlEvent { Type = HlEv.Shot, V = v, B = b };

        [Test]
        public void TheRailAndThePlasmaHaveTheirOwnShotSounds_TheMinigunAndShotgunKeepTheirs()
        {
            Assert.AreEqual(Sfx.RailShot, FeelCues.For(Shot(3f)).Sound);
            Assert.AreEqual(Sfx.PlasmaBeam, FeelCues.For(Shot(2f)).Sound);
            Assert.AreEqual(Sfx.Minigun, FeelCues.For(Shot(0f)).Sound);
            Assert.AreEqual(Sfx.Minigun, FeelCues.For(Shot(1f)).Sound);
        }

        [Test]
        public void TheRailIsTheLoudShot_ThePlasmaIsAQuietBuzz()
        {
            var rail = FeelCues.For(Shot(3f)); var plasma = FeelCues.For(Shot(2f));
            Assert.Greater(rail.Trauma, plasma.Trauma * 5f); Assert.Greater(rail.Volume, plasma.Volume * 2f);
            Assert.Greater(plasma.Gap, 0f, "14 shots a second must not stack voices");
        }

        [Test]
        public void EveryPackAEventMakesASound_AndTheBigOnesShakeTheCamera()
        {
            foreach (var t in new[] { HlEv.MortarLaunch, HlEv.MortarImpact, HlEv.VentDump, HlEv.WinchHook, HlEv.NaniteRepair, HlEv.CrateDropped, HlEv.CratePicked, HlEv.CrateOpened, HlEv.CrateLost, HlEv.AbilityReady, HlEv.AbilityDenied })
                Assert.AreNotEqual(Sfx.None, FeelCues.For(new HlEvent { Type = t, B = 1, V = 5 }).Sound, t.ToString());
            Assert.Greater(FeelCues.For(new HlEvent { Type = HlEv.MortarImpact }).Trauma, FeelCues.For(new HlEvent { Type = HlEv.MortarLaunch }).Trauma);
            Assert.Greater(FeelCues.For(new HlEvent { Type = HlEv.WinchHook, B = 4 }).HitStop, 0f, "tearing a pillar out holds the frame");
            Assert.AreEqual(0f, FeelCues.For(new HlEvent { Type = HlEv.WinchHook, B = 1 }).HitStop);
        }

        [Test]
        public void TheCrateChime_IsHigherForANetsightItemThanForAPart()
        {
            var part = FeelCues.For(new HlEvent { Type = HlEv.CrateOpened, B = 3 });
            Assert.Greater(FeelCues.For(new HlEvent { Type = HlEv.CrateOpened, B = SalvageRules.SupplyItem }).Pitch, part.Pitch);
            Assert.AreEqual(FeelCues.For(new HlEvent { Type = HlEv.CrateOpened, B = SalvageRules.SupplyItem }).Pitch, FeelCues.For(new HlEvent { Type = HlEv.CrateOpened, B = SalvageRules.Slot3Item }).Pitch);
        }

        [Test]
        public void TheCrateKinds_AreToldApart()
        {
            Assert.AreEqual(ItemCues.CrateKind.Part, ItemCues.CrateClass(1));
            Assert.AreEqual(ItemCues.CrateKind.Supply, ItemCues.CrateClass(SalvageRules.SupplyItem));
            Assert.AreEqual(ItemCues.CrateKind.Slot, ItemCues.CrateClass(SalvageRules.Slot3Item));
        }

        [Test]
        public void ALostCrate_IsQuietAndNeverShakesOrFlashes()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.CrateLost });
            Assert.Less(c.Volume, 0.4f); Assert.AreEqual(0f, c.Trauma); Assert.AreEqual(0f, c.Flash); Assert.AreEqual(0f, c.HitStop);
        }

        [Test]
        public void TheGrabIsQuieterThanTheReveal()
        {
            Assert.Less(FeelCues.For(new HlEvent { Type = HlEv.CratePicked }).Volume, FeelCues.For(new HlEvent { Type = HlEv.CrateOpened, B = 1 }).Volume);
        }

        [Test]
        public void EveryNewSoundBuildsANonSilentClip()
        {
            foreach (var s in new[] { Sfx.RailShot, Sfx.PlasmaBeam, Sfx.MortarLaunch, Sfx.MortarBoom, Sfx.VentBlast, Sfx.WinchFire, Sfx.WinchTear, Sfx.NaniteTick, Sfx.CratePick })
            {
                var clip = HlSynth.Build(s); var d = new float[clip.samples]; clip.GetData(d, 0);
                float peak = 0; foreach (var v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
                Assert.Greater(peak, 0.5f, s.ToString());
            }
        }

        [Test]
        public void EveryPackAPartAddsToTheRig_AndTheNewGunsReplaceTheMinigunBarrels()
        {
            foreach (var id in new[] { "rail", "plasma", "winch", "mortar", "vent", "nanite", "mk2", "uplink" })
            {
                var root = new GameObject("rig"); var b = Breaker.Build(root.transform);
                int before = b.GetComponentsInChildren<Renderer>(true).Length;
                var l = Loadout.Starter(); l.Fitted[(int)Parts.Get(id).Slot] = id;
                ItemViews.Mount(b, l);
                Assert.Greater(b.GetComponentsInChildren<Renderer>(true).Length, before, id);
                if (id == "rail") Assert.IsFalse(b.Barrels.GetChild(0).gameObject.activeSelf, id + " hides the rotary barrels");
                if (id == "plasma" || id == "winch") Assert.IsFalse(b.Lance.GetChild(0).gameObject.activeSelf, id + " replaces the pile-bunker's lance");
                if (id == "plasma") Assert.IsTrue(b.Barrels.GetChild(0).gameObject.activeSelf, "the Arm-R minigun keeps its barrels");
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // garage rework, commit 1: every part that is not a starter shows on the mech, in the garage and in the raid
        [Test]
        public void EveryNonStarterPartAddsRenderersToTheBreaker()
        {
            foreach (var p in Parts.All)
            {
                if (Parts.IsStarter(p.Id)) continue;
                var root = new GameObject("rig"); var b = Breaker.Build(root.transform);
                int before = b.GetComponentsInChildren<Renderer>(true).Length;
                var l = Loadout.Starter(); l.Fitted[(int)p.Slot] = p.Id;
                ItemViews.Mount(b, l);
                Assert.Greater(b.GetComponentsInChildren<Renderer>(true).Length, before, p.Id);
                if (p.Id == "shotgun") Assert.IsFalse(b.Barrels.GetChild(0).gameObject.activeSelf, "the shotgun replaces the rotary barrels");
                if (p.Id == "buster") Assert.IsFalse(b.Lance.GetChild(0).gameObject.activeSelf, "the buster replaces the lance");
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TheStarterLoadoutLeavesTheRigAlone()
        {
            var root = new GameObject("rig"); var b = Breaker.Build(root.transform);
            int before = b.GetComponentsInChildren<Renderer>(true).Length;
            ItemViews.Mount(b, Loadout.Starter());
            Assert.AreEqual(before, b.GetComponentsInChildren<Renderer>(true).Length);
            UnityEngine.Object.DestroyImmediate(root);
        }

        [Test]
        public void TheGarageShowsVerbLaneAndCost_AndNoPartIsLocked()
        {
            var c = new Campaign(CampaignSave.NewCampaign(7));
            var rail = Parts.Get("rail"); var text = ItemInfo.Describe(rail, c);
            StringAssert.Contains(rail.Verb, text); StringAssert.Contains("Timing / Swarm", text);
            StringAssert.Contains(Parts.Price(rail, c.Rules).ToString(), text);
            foreach (var p in Parts.All) { StringAssert.DoesNotContain("LOCKED", ItemInfo.Describe(p, c), p.Id); StringAssert.DoesNotContain("Blueprint", ItemInfo.Describe(p, c), p.Id); }
        }

        [Test]
        public void TheSoundCountStaysUnderTheRateGateKeys()
        {
            Assert.LessOrEqual(Enum.GetValues(typeof(Sfx)).Length, 128);   // RateGate has 128 slots
        }
    
        // ---- the mag-winch reel (GDD-D168, D170; game-feel plan GF-5, GF-7, GF-9, GF-10)

        static HlEvent Reel(int b, int left) => new HlEvent { Type = HlEv.WinchReel, B = b, V = left, X2 = 8f, Y2 = 8f / 30f };
        static HlEvent Release(int b) => new HlEvent { Type = HlEv.WinchRelease, B = b };

        [Test]
        public void AReelPulse_NeverShakesOrHoldsTheFrame()
        {
            for (int b = 1; b <= 3; b++)
                for (int left = 0; left <= 2; left++)
                {
                    var c = FeelCues.For(Reel(b, left));
                    Assert.AreEqual(0f, c.Trauma, $"B {b} V {left}: no shake on the pulse (an enemy's arrival shakes, later)");
                    Assert.AreEqual(0f, c.HitStop, $"B {b} V {left}");
                }
        }

        [Test]
        public void TheWinchSounds_AreSynthVoices_NotRateGateSlots()
        {
            for (int b = 1; b <= 3; b++) Assert.AreEqual(Sfx.None, FeelCues.For(Reel(b, 1)).Sound);
            for (int b = 0; b <= 5; b++) Assert.AreEqual(Sfx.None, FeelCues.For(Release(b)).Sound);
        }

        [Test]
        public void AMechPullWidensTheLens_AnEnemyPullDoesNot()
        {
            Assert.Greater(FeelCues.For(Reel(2, 1)).Punch, 0f, "pulled to a wall: a widen");
            Assert.Greater(FeelCues.For(Reel(3, 1)).Punch, 0f, "pulled to a walker: a widen");
            Assert.AreEqual(0f, FeelCues.For(Reel(1, 1)).Punch, "a drone pulled to me: the lens stays");
        }

        [Test]
        public void APartnersMechPull_DoesNotMoveMyLens()
        {
            Assert.AreEqual(0f, FeelCues.For(new HlEvent { Type = HlEv.WinchReel, A = 1, B = 2, V = 0 }, 0).Punch);
        }

        [Test]
        public void TheWinchEvents_BelongToTheWinchPilot()
        {
            Assert.AreEqual(1, PilotScope.MechOf(new HlEvent { Type = HlEv.WinchReel, A = 1 }));
            Assert.AreEqual(1, PilotScope.MechOf(new HlEvent { Type = HlEv.WinchRelease, A = 1 }));
        }

        [Test]
        public void ThePulseNumber_ComesFromThePulsesLeft_AndTheLastIsAlwaysTheThird()
        {
            Assert.AreEqual(1, WinchCues.PulseNo(2)); Assert.AreEqual(2, WinchCues.PulseNo(1)); Assert.AreEqual(3, WinchCues.PulseNo(0));
            Assert.IsTrue(WinchCues.Final(0)); Assert.IsFalse(WinchCues.Final(1));
        }

        [Test]
        public void TheClankClimbsAPulse_AndTheLastIsTheBiggest()
        {
            Assert.Less(WinchCues.ReelPitch(1), WinchCues.ReelPitch(2)); Assert.Less(WinchCues.ReelPitch(2), WinchCues.ReelPitch(3));
            Assert.Less(WinchCues.ReelVolume(2), WinchCues.ReelVolume(3));
            Assert.AreEqual(WinchCues.Voice.ReelFinal, WinchCues.ReelVoice(0)); Assert.AreEqual(WinchCues.Voice.Reel, WinchCues.ReelVoice(1));
            Assert.Greater(FeelCues.For(Reel(2, 0)).Punch, FeelCues.For(Reel(2, 1)).Punch, "the last mech pull widens most");
            Assert.Greater(WinchCues.PullPush(3, true), WinchCues.PullPush(2, false));
        }

        [Test]
        public void AnEnemysArrival_IsTheOnlyWinchShake_AndItIsCapped()
        {
            for (int n = 1; n <= 3; n++) { Assert.Greater(WinchCues.ArriveTrauma(n, n == 3), 0f); Assert.LessOrEqual(WinchCues.ArriveTrauma(n, n == 3), WinchCues.ArriveMax); }
            Assert.Greater(WinchCues.ArriveTrauma(3, true), WinchCues.ArriveTrauma(2, false), "the third lands hardest");
            Assert.Less(WinchCues.ArriveMax, FeelCues.For(new HlEvent { Type = HlEv.Heavy, G = Grade.Perfect }).Trauma, "under a Perfect's shake");
        }

        [Test]
        public void EveryReleaseReason_HasItsOwnVoice_AndHomeIsTheDrumLock()
        {
            var seen = new System.Collections.Generic.HashSet<WinchCues.Voice>();
            for (int b = 0; b <= 5; b++) { var v = WinchCues.ReleaseVoice(b); Assert.AreNotEqual(WinchCues.Voice.None, v, "B " + b); Assert.IsTrue(seen.Add(v), "B " + b + " repeats a voice"); }
            Assert.AreEqual(WinchCues.Voice.DrumLock, WinchCues.ReleaseVoice(WinchCues.Home));
        }

        [Test]
        public void TheCableLettingGo_NeverMovesTheCamera()
        {
            for (int b = 0; b <= 5; b++) { var c = FeelCues.For(Release(b)); Assert.AreEqual(0f, c.Trauma + c.Punch + c.HitStop + c.Flash, "B " + b); }
        }

        [Test]
        public void TheCableLetsGoVisiblyForEveryReason_ButADeadPilotsJustGoes()
        {
            foreach (var b in new[] { 0, 1, 2, 3, 5 }) Assert.Greater(PolishFx.LetGoLife(b), 0f, "B " + b);
            Assert.AreEqual(0f, PolishFx.LetGoLife(WinchCues.Off));
            Assert.Less(PolishFx.LetGoLife(WinchCues.Spent), PolishFx.LetGoLife(WinchCues.Timeout), "a wind-in is quicker than a slack drop");
        }

        [Test]
        public void EveryWinchVoice_BuildsANonSilentClip()
        {
            foreach (WinchCues.Voice v in Enum.GetValues(typeof(WinchCues.Voice)))
            {
                if (v == WinchCues.Voice.None) continue;
                var clip = HlSynth.Winch(v); var d = new float[clip.samples]; clip.GetData(d, 0);
                float peak = 0; foreach (var x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
                Assert.Greater(peak, 0.5f, v.ToString());
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void TheHeldCable_SnapsTautFast_AndGoesSlackSlowly()
        {
            float dt = 1f / 60f;
            Assert.AreEqual(WinchCues.TautSag, WinchCues.SagStep(WinchCues.IdleSag, WinchCues.TautSag, dt), 1e-4f, "taut in one frame");
            Assert.Less(WinchCues.SagStep(WinchCues.TautSag, WinchCues.IdleSag, dt), WinchCues.IdleSag * 0.2f, "slack again over many frames");
            Assert.Less(WinchCues.SagTarget(true, false), WinchCues.SagTarget(false, false), "the clutch pulls it nearly straight");
            Assert.Less(WinchCues.SagTarget(false, true), WinchCues.SagTarget(true, false), "a yank is tautest");
        }

        [Test]
        public void TheCableThrow_ReachesTheAnchorInUnderATenthOfASecond()
        {
            Assert.AreEqual(0f, WinchCues.ThrowReach(0f)); Assert.AreEqual(1f, WinchCues.ThrowReach(0.1f));
            Assert.Less(WinchCues.ThrowTime, 0.1f);
        }

        [Test]
        public void TheDrum_TurnsANotchAPulse_AndThreeOnTheLast()
        {
            Assert.AreEqual(WinchCues.Notch, WinchCues.DrumTurn(false)); Assert.AreEqual(WinchCues.Notch * 3f, WinchCues.DrumTurn(true));
        }

        [Test]
        public void TheWinchMount_HasATurningDrum_AndTheStarterHasNone()
        {
            var root = new GameObject("rig");
            try
            {
                var b = Breaker.Build(root.transform);
                Assert.IsNull(ItemMounts.WinchDrum(b), "the pile-bunker has no drum");
                var l = Loadout.Starter(); l.Fitted[(int)Parts.Get("winch").Slot] = "winch";
                ItemViews.Mount(b, l);
                var drum = ItemMounts.WinchDrum(b); Assert.NotNull(drum);
                Assert.Greater(drum.GetComponentsInChildren<Renderer>().Length, 2, "the drum, its band and its bolts turn together");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void TheLatchArc_DrainsWithTheThreeSecondLatch()
        {
            Assert.AreEqual(1f, WinchCues.ArcFill(HlTune.WinchLatch)); Assert.AreEqual(0.5f, WinchCues.ArcFill(HlTune.WinchLatch * 0.5f), 1e-4f); Assert.AreEqual(0f, WinchCues.ArcFill(0f));
        }

        [Test]
        public void ThePips_AreThreeForALatch_AndOneAfterAMiss()
        {
            Assert.AreEqual(3, WinchCues.PipsTotal(3, 0)); Assert.AreEqual(3, WinchCues.PipsTotal(1, 2)); Assert.AreEqual(1, WinchCues.PipsTotal(HlTune.WinchMissPulses, 0));
        }

        [Test]
        public void TheReelHint_ShowsOnlyOnTheFirstLatch_UntilItsFirstPulse()
        {
            Assert.IsTrue(WinchCues.HintUp(false, 1, 0)); Assert.IsFalse(WinchCues.HintUp(true, 1, 0), "once a session");
            Assert.IsFalse(WinchCues.HintUp(false, 1, 1), "gone after the first pulse"); Assert.IsFalse(WinchCues.HintUp(false, 0, 0), "only while latched");
            StringAssert.Contains("RMB", WinchCues.Hint);
        }

        [Test]
        public void AMissLatch_KeepsTheRetractViewUntilTheRelease()
        {
            Assert.IsTrue(WinchCues.Retracting(0f, 1, HlTune.WinchMissPulses), "the sim's retract ran out, the Miss latch still holds");
            Assert.IsFalse(WinchCues.Retracting(0f, 1, HlTune.WinchPulses), "a Good or Perfect latch is not retracting");
            Assert.IsTrue(WinchCues.Retracting(0.3f, 0, 0), "after the release the sim's retract still shows");
        }

        [Test]
        public void TheHud_ShowsTheArcAndPipsOnlyWhileLatched_AndNotTheTimingRing()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            var hud = HlHud.Create(); var cam = new GameObject("hud test cam").AddComponent<Camera>();
            try
            {
                HlHud.WinchHintReset_ForTest();
                var m = r.Mechs[0];
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsFalse(hud.WinchArcShown); Assert.AreEqual(0, hud.WinchPipsShown);
                m.WinchOn = 1; m.WinchT = HlTune.WinchLatch * 0.5f; m.WinchLeft = 2; m.WinchNo = 1;
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsTrue(hud.WinchArcShown); Assert.AreEqual(3, hud.WinchPipsShown);
                Assert.AreEqual(WinchCues.ArcSpan * 0.5f / 360f, hud.WinchArcFill, 0.01f, "half the latch left: half the arc");
                Assert.IsNull(hud.WinchHintText, "a pulse already fired: no hint");
                m.WinchOn = 0; hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsFalse(hud.WinchArcShown); Assert.AreEqual(0, hud.WinchPipsShown);
            }
            finally { UnityEngine.Object.DestroyImmediate(hud.gameObject); UnityEngine.Object.DestroyImmediate(cam.gameObject); HlHud.WinchHintReset_ForTest(); }
        }

        [Test]
        public void TheHud_ShowsTheReelHintOnTheFirstLatch_AndNeverAgain()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            var hud = HlHud.Create(); var cam = new GameObject("hud test cam").AddComponent<Camera>();
            try
            {
                HlHud.WinchHintReset_ForTest();
                var m = r.Mechs[0];
                m.WinchOn = 2; m.WinchT = HlTune.WinchLatch; m.WinchLeft = 3; m.WinchNo = 0;
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.AreEqual(WinchCues.Hint, hud.WinchHintText);
                m.WinchOn = 0; hud.Tick(r, 0, cam, Vector3.zero, false);
                m.WinchOn = 2; hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsNull(hud.WinchHintText, "the second latch has no hint");
            }
            finally { UnityEngine.Object.DestroyImmediate(hud.gameObject); UnityEngine.Object.DestroyImmediate(cam.gameObject); HlHud.WinchHintReset_ForTest(); }
        }
    
        // ---- the mag-winch build review (feedback/synthetic/game-feel/2026-11-21-mag-winch-reel-build.md)

        [Test]
        public void TheHeldCable_IsAtLeastTwoAndAHalfPixelsWide_AtAnyDistance()
        {
            Assert.AreEqual(WinchCues.CableBase, WinchCues.CableWidth(5f, 58f, 1080f), 1e-4f, "up close it keeps its base width");
            float far = 120f, w = WinchCues.CableWidth(far, 58f, 1080f);
            float px = w / (2f * far * Mathf.Tan(29f * Mathf.Deg2Rad)) * 1080f;
            Assert.GreaterOrEqual(px, WinchCues.CableMinPx - 1e-3f);
        }

        [Test]
        public void ASniperCarriedOffItsLedge_GetsNoArrivalThump_WhileItFalls()
        {
            Assert.IsFalse(WinchCues.ArriveNow(true, 16f), "still falling: SniperFell lands it");
            Assert.IsTrue(WinchCues.ArriveNow(true, 0f)); Assert.IsFalse(WinchCues.ArriveNow(false, 0f));
        }

        [Test]
        public void OnlyAPullIntoAHeavyEnemy_DrawsTheFootRing()
        {
            Assert.IsTrue(WinchCues.FootRing(3)); Assert.IsFalse(WinchCues.FootRing(2)); Assert.IsFalse(WinchCues.FootRing(1));
        }

        [Test]
        public void TheStunMark_ShowsOnlyWhileAWinchStunRunsOnALatchedEnemy()
        {
            Assert.IsTrue(WinchCues.StunMarkUp(1, true, 1f)); Assert.IsTrue(WinchCues.StunMarkUp(3, true, 1f));
            Assert.IsFalse(WinchCues.StunMarkUp(2, true, 1f), "a wall is never stunned"); Assert.IsFalse(WinchCues.StunMarkUp(1, false, 1f), "not a winch stun");
            Assert.IsFalse(WinchCues.StunMarkUp(1, true, 0f), "the stun is over");
        }

        [Test]
        public void TheStunMark_IsClampedInsideTheFrameEdge_AndHiddenNearTheMiddle()
        {
            Assert.IsFalse(WinchCues.EdgeMark(new Vector3(0.5f, 0.5f, 30f), WinchCues.EdgeInset, out _), "on screen the halo shows itself");
            Assert.IsTrue(WinchCues.EdgeMark(new Vector3(0.97f, 0.5f, 30f), WinchCues.EdgeInset, out var near), "near the edge");
            Assert.AreEqual(1f - WinchCues.EdgeInset, near.x, 1e-4f);
            Assert.IsTrue(WinchCues.EdgeMark(new Vector3(-0.6f, 0.5f, 30f), WinchCues.EdgeInset, out var off));
            Assert.AreEqual(WinchCues.EdgeInset, off.x, 1e-4f, "off the left edge: on the left inset");
            Assert.IsTrue(WinchCues.EdgeMark(new Vector3(0.7f, 0.5f, -10f), WinchCues.EdgeInset, out var behind), "behind the camera");
            Assert.AreEqual(WinchCues.EdgeInset, behind.x, 1e-4f, "mirrored to the edge it is really toward");
        }

        [Test]
        public void TheHud_SaysOneReelPrompt_OnTheHintAndTheHeavyLine()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            var hud = HlHud.Create(); var cam = new GameObject("hud test cam").AddComponent<Camera>();
            try
            {
                HlHud.WinchHintReset_ForTest();
                var m = r.Mechs[0]; m.WinchOn = 2; m.WinchT = HlTune.WinchLatch; m.WinchLeft = 3; m.WinchNo = 0;
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.AreEqual(hud.WinchHintText, hud.HeavyWord);
            }
            finally { UnityEngine.Object.DestroyImmediate(hud.gameObject); UnityEngine.Object.DestroyImmediate(cam.gameObject); HlHud.WinchHintReset_ForTest(); }
        }

        [Test]
        public void TheHud_ShowsTheStunMarkForAStunnedTargetOffScreen_NotForOneInView()
        {
            var r = new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1);
            var hud = HlHud.Create(); var cam = new GameObject("hud test cam").AddComponent<Camera>();
            try
            {
                var m = r.Mechs[0];
                cam.transform.position = new Vector3(m.X, m.Y + 12f, m.Z - 20f); cam.transform.LookAt(new Vector3(m.X, m.Y, m.Z));
                var e = new Enemy { Id = ++r.EnemyIds, Kind = EnemyKind.Drone, X = m.X, Y = m.Y + 2f, Z = m.Z, Hp = 100, MaxHp = 100, R = HlTune.DroneRadius, H = 2, Stag = 1f, WinchStun = true };
                r.Enemies.Add(e);
                m.WinchOn = 1; m.WinchId = e.Id; m.WinchT = HlTune.WinchLatch; m.WinchLeft = 3; m.WinchAx = e.X; m.WinchAy = e.CentreY; m.WinchAz = e.Z;
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsFalse(hud.WinchStunMarkShown, "in the middle of the frame the halo is enough");
                m.WinchAx = m.X - 400f;
                hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsTrue(hud.WinchStunMarkShown, "off the left edge: the mark shows");
                Assert.Less(hud.WinchStunMarkAt.x, 0f, "on the left side");
                e.Stag = 0f; hud.Tick(r, 0, cam, Vector3.zero, false);
                Assert.IsFalse(hud.WinchStunMarkShown, "gone with the stun");
            }
            finally { UnityEngine.Object.DestroyImmediate(hud.gameObject); UnityEngine.Object.DestroyImmediate(cam.gameObject); }
        }
    
        // R-7 (D170 (7) review): a mech reeled home runs up to about 1 s; the lock clack lands at the yank's end, or on an early release
        [Test]
        public void TheLastPulsesLockClack_LandsWhenItsYankEnds_OrOnAnEarlyRelease()
        {
            Assert.AreEqual(1.0f, WinchCues.ClackAt(1.0f), 1e-4f, "a 1 s reel home clacks at 1 s, not at 0.3 s");
            Assert.AreEqual(8f / 30f, WinchCues.ClackAt(8f / 30f), 1e-4f);
            Assert.IsTrue(WinchCues.ClackOnRelease(WinchCues.Spent)); Assert.IsTrue(WinchCues.ClackOnRelease(WinchCues.Home));
            Assert.IsFalse(WinchCues.ClackOnRelease(WinchCues.Timeout)); Assert.IsFalse(WinchCues.ClackOnRelease(WinchCues.Off));
        }
    
        // GDD-D170 (8), kr0 2026-11-22: ticks thrown off a partner by a winch latch (TickShaken V 3)
        static HlEvent Thrown() => new HlEvent { Type = HlEv.TickShaken, A = 7, B = 1, V = 3 };

        [Test]
        public void ATickThrownByTheWinch_IsNotAPointBlankShot()
        {
            Assert.IsTrue(WinchCues.TickPointBlank(2)); Assert.IsFalse(WinchCues.TickPointBlank(3), "no muzzle flash or red flare");
            Assert.IsTrue(WinchCues.TickThrown(3)); Assert.IsFalse(WinchCues.TickThrown(2)); Assert.IsFalse(WinchCues.TickThrown(0));
        }

        [Test]
        public void ATickThrownByTheWinch_IsALightKnockOff_NotTheSmash()
        {
            var thrown = FeelCues.For(Thrown()); var smashed = FeelCues.For(new HlEvent { Type = HlEv.TickShaken, B = 1, V = 1 });
            Assert.AreEqual(Sfx.TickShake, thrown.Sound);
            Assert.AreNotEqual(smashed.Pitch, thrown.Pitch, "not the smash's pitch");
            Assert.Less(thrown.Volume, smashed.Volume);
            Assert.AreEqual(0f, thrown.Trauma + thrown.HitStop + thrown.Flash + thrown.Punch);
        }

        [Test]
        public void ATickThrownByTheWinch_IsNotTheRidersOwnShakeOff()
        {
            Assert.AreEqual(-1, PilotScope.MechOfB(Thrown()), "the rider does not own it");
            Assert.AreEqual(1, PilotScope.MechOfB(new HlEvent { Type = HlEv.TickShaken, B = 1, V = 0 }), "a dash shake-off stays the rider's");
            Assert.AreEqual(1, PilotScope.MechOfB(new HlEvent { Type = HlEv.TickLatched, B = 1, V = 3 }), "the latch is untouched");
        }
    }
}
