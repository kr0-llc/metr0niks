using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // The Overclock juice and the active-effects row (GDD-D107, kr0 2026-11-13). Views only: these read cues, the HUD and the row, never a rule.
    public class HardlightOverclockFeelTests
    {
        static HlEvent Oc(int mech) => new HlEvent { Type = HlEv.Overclock, A = mech, V = 15f };
        static HlEvent OcEnd(int mech) => new HlEvent { Type = HlEv.OverclockEnd, A = mech };

        static Raid NewRaid() => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { Loadout.Starter() }, 1, null);

        // ---- the cues

        [Test]
        public void ThePickup_IsLoud_ForTheTaker_AndAQuieterSoundAtTheirMech_ForAPartner()
        {
            var mine = FeelCues.For(Oc(0), 0); var theirs = FeelCues.For(Oc(1), 0);
            Assert.AreEqual(Sfx.PowerUp, mine.Sound);
            Assert.AreEqual(Sfx.PowerUp, theirs.Sound, "a partner's pickup is heard, placed at their mech");
            Assert.Less(theirs.Volume, mine.Volume);
            Assert.IsTrue(theirs.World);
            Assert.AreEqual(0f, theirs.Trauma, "no shake on my screen for their pickup");
            Assert.AreEqual(0f, theirs.Punch); Assert.AreEqual(0f, theirs.Flash);
        }

        [Test]
        public void ThePickupCue_IsOnTheTakersScreen_OnlyForTheTaker()
        {
            Assert.IsFalse(FeelCues.Partners(Oc(0), 0), "mine");
            Assert.IsTrue(FeelCues.Partners(Oc(1), 0), "a partner's");
            Assert.IsTrue(OverclockFeel.ScreenPieces(0, 0));
            Assert.IsFalse(OverclockFeel.ScreenPieces(1, 0));
            Assert.Less(OverclockFeel.Scale(1, 0), OverclockFeel.Scale(0, 0), "a smaller burst for a partner");
        }

        [Test]
        public void ThePowerDown_IsASoftBlip_QuieterThanThePickup()
        {
            var end = FeelCues.For(OcEnd(0), 0);
            Assert.AreEqual(Sfx.PowerDown, end.Sound);
            Assert.Less(end.Volume, FeelCues.For(Oc(0), 0).Volume);
            Assert.AreEqual(0f, end.Trauma); Assert.AreEqual(0f, end.Punch);
        }

        [Test]
        public void TheOverclockEvents_AreAPilotsOwn_SoAPartnersNeverPrintOnMyHud()
        {
            Assert.AreEqual(1, PilotScope.MechOf(Oc(1))); Assert.AreEqual(1, PilotScope.MechOf(OcEnd(1)));
        }

        [Test]
        public void TheOverclockSounds_AreBuilt()
        {
            Assert.IsNotNull(HlSynth.Build(Sfx.PowerUp)); Assert.IsNotNull(HlSynth.Build(Sfx.PowerDown));
            Assert.Greater(HlSynth.Build(Sfx.PowerUp).length, HlSynth.Build(Sfx.PowerDown).length * 0.9f);
        }

        [Test]
        public void TheOverclockColour_IsCrewPink_NeverGovernmentRed()
        {
            var c = OverclockFeel.Colour;
            Assert.AreEqual(Hardlight.InkKit.Ink.Pink, c, "the crew's hot pink, the Overclock pod's colour");
            Assert.Greater(c.b, c.g, "pink has blue in it; government red does not");
        }

        // ---- the screen pieces

        [Test]
        public void TheWord_ShowsForAboutEightTenthsOfASecond_AndAPartnerShowsNone()
        {
            var go = new GameObject("oc hud test");
            try
            {
                var hud = HlFeelHud.Create(go.transform);
                hud.Partner = true; hud.Banner(OverclockFeel.Word, OverclockFeel.Colour, OverclockFeel.StampTime); hud.Tint(OverclockFeel.Colour, 0.5f); hud.Partner = false;
                Assert.IsFalse(hud.BannerShowing, "a partner's pickup stamps nothing here"); Assert.AreEqual(0f, hud.TintAlpha);
                hud.Banner(OverclockFeel.Word, OverclockFeel.Colour, OverclockFeel.StampTime);
                Assert.IsTrue(hud.BannerShowing); Assert.AreEqual("OVERCLOCK", hud.BannerText);
                Assert.That(OverclockFeel.StampTime, Is.InRange(0.7f, 0.9f));
                hud.Clear(); Assert.IsFalse(hud.BannerShowing);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheEdgeTint_IsSoftenedUnderReducedEffects()
        {
            var go = new GameObject("oc tint test");
            try
            {
                var hud = HlFeelHud.Create(go.transform);
                FeelSettings.Reduced = false; hud.Tint(OverclockFeel.Colour, OverclockFeel.EdgeAlpha); float full = hud.TintAlpha;
                hud.Clear(); FeelSettings.Reduced = true; hud.Tint(OverclockFeel.Colour, OverclockFeel.EdgeAlpha); float calm = hud.TintAlpha;
                Assert.Less(calm, full);
            }
            finally { FeelSettings.Reduced = false; Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheWordDoesNotSlam_UnderReducedEffects()
        {
            var go = new GameObject("oc slam test");
            try
            {
                var hud = HlFeelHud.Create(go.transform);
                FeelSettings.Reduced = true; hud.Banner(OverclockFeel.Word, OverclockFeel.Colour, OverclockFeel.StampTime); hud.Tick(null, false);
                var rt = (RectTransform)go.transform.Find("HlFeelHud/PowerBanner");
                Assert.AreEqual(Vector3.one, rt.localScale, "no slam scale");
                Assert.AreEqual(Quaternion.identity, rt.localRotation, "no tilt");
            }
            finally { FeelSettings.Reduced = false; Object.DestroyImmediate(go); }
        }

        // ---- the numbers

        [Test]
        public void TheAura_RisesAtOnce_HoldsFull_AndFadesOverTheLastSecondAndAHalf()
        {
            float total = 15f;
            Assert.AreEqual(0f, OverclockFeel.AuraStrength(0f, total));
            Assert.Less(OverclockFeel.AuraStrength(total - 0.05f, total), 0.5f, "rising");
            Assert.AreEqual(1f, OverclockFeel.AuraStrength(8f, total));
            Assert.AreEqual(0.5f, OverclockFeel.AuraStrength(0.75f, total), 1e-4f, "half way through the fade-out");
            Assert.Less(OverclockFeel.AuraStrength(0.1f, total), 0.1f);
        }

        [Test]
        public void ReducedEffects_HoldTheAuraAndTheHeatGlowStill_AndDropTheShimmer()
        {
            Assert.AreEqual(OverclockFeel.Pulse(0f, true), OverclockFeel.Pulse(0.2f, true), "steady");
            Assert.AreNotEqual(OverclockFeel.Pulse(0f, false), OverclockFeel.Pulse(0.2f, false), "breathing");
            Assert.AreEqual(OverclockFeel.HeatGlow(true, 0f, true), OverclockFeel.HeatGlow(true, 0.2f, true));
            Assert.AreEqual(0f, OverclockFeel.HeatGlow(false, 0.2f, false), "no glow when not overclocked");
            Assert.AreEqual(0, OverclockFeel.Shimmer(true)); Assert.Greater(OverclockFeel.Shimmer(false), 0);
        }

        [Test]
        public void ThePunch_IsASmallZoomIn_UnderTheLensCap()
        {
            Assert.Less(OverclockFeel.PunchDeg, 0f); Assert.Greater(OverclockFeel.PunchDeg, -5f);
            Assert.LessOrEqual(OverclockFeel.Trauma, 0.15f, "a small shake");
        }

        // ---- the active-effects row

        [Test]
        public void TheRow_ShowsWhileOverclocked_HidesWhenEmpty_AndTheTimerMatchesLeft()
        {
            var go = new GameObject("oc row test");
            try
            {
                var r = NewRaid(); var m = r.Mechs[0];
                var row = EffectsRow.Create(go.transform);
                row.Tick(r, m, 0f, false);
                Assert.AreEqual(0, row.Shown); Assert.IsFalse(row.ChipActive(0), "hidden when empty");
                m.Overclock = 12.34f;
                row.Tick(r, m, 0f, false);
                Assert.AreEqual(1, row.Shown); Assert.IsTrue(row.ChipActive(0));
                Assert.AreEqual("OVERCLOCK", row.ChipName(0));
                Assert.AreEqual("12.4s", row.ChipTime(0), "the seconds left, to a tenth, rounded up");
                Assert.AreEqual(12.34f / r.Rules.OverclockTime, row.ChipFill(0), 1e-4f, "the bar is Left / Total");
                StringAssert.Contains("+50% FIRE", row.ChipLine(0)); StringAssert.Contains("+25% DMG", row.ChipLine(0)); StringAssert.Contains("NO HEAT", row.ChipLine(0));   // GDD-D189: Overclock builds no heat
                m.Overclock = 3f; row.Tick(r, m, 0f, false);
                Assert.AreEqual("3.0s", row.ChipTime(0)); Assert.AreEqual(3f / r.Rules.OverclockTime, row.ChipFill(0), 1e-4f);
                m.Overclock = 0f; row.Tick(r, m, 0f, false);
                Assert.IsFalse(row.ChipActive(0), "gone when it runs out");
                m.Overclock = 5f; m.Dead = true; row.Tick(r, m, 0f, false);
                Assert.IsFalse(row.ChipActive(0), "a dead mech has no effects");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheChipsWhatItDoesLine_IsAtLeast22px()
        {
            var go = new GameObject("oc row size test");
            try
            {
                EffectsRow.Create(go.transform);
                foreach (var t in go.GetComponentsInChildren<UnityEngine.UI.Text>(true)) Assert.GreaterOrEqual(t.fontSize, 22, t.name + ": release pass, the 22 px floor at 1080");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheRow_AllocatesNothing_PerFrame()
        {
            var go = new GameObject("oc row alloc test");
            try
            {
                var r = NewRaid(); var m = r.Mechs[0];
                var row = EffectsRow.Create(go.transform);
                m.Overclock = 15f;
                for (float t = 15f; t > 0f; t -= 0.1f) { m.Overclock = t; row.Tick(r, m, 0f, false); }     // warm: every tenth's text built once
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                for (float t = 15f; t > 0f; t -= 0.1f) { m.Overclock = t; row.Tick(r, m, 1f, false); }
                long after = System.GC.GetAllocatedBytesForCurrentThread();
                Assert.AreEqual(0, after - before, "no garbage once the texts are seen");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheBar_BlinksInTheLastThreeSeconds_ButHoldsSteadyUnderReducedEffects()
        {
            Assert.AreEqual(1f, EffectChips.Blink(10f, 0.3f, false));
            Assert.AreNotEqual(EffectChips.Blink(2f, 0.0f, false), EffectChips.Blink(2f, 0.11f, false));
            Assert.AreEqual(1f, EffectChips.Blink(2f, 0.11f, true));
        }

        [Test]
        public void AnUnknownEffect_IsNotLabelledOverclock()
        {
            var unknown = (MechEffect)200;
            Assert.AreNotEqual("OVERCLOCK", EffectChips.Label(unknown));
            Assert.AreEqual("", EffectChips.Line(unknown, RulesProfile.Default));
        }

        [Test]
        public void TheRowLine_FollowsTheRulesInForce()
        {
            var p = RulesProfile.Default;
            StringAssert.Contains("+50% FIRE", EffectChips.Line(MechEffect.Overclock, p));
            StringAssert.Contains("+25% DMG", EffectChips.Line(MechEffect.Overclock, p));
            StringAssert.Contains("NO HEAT", EffectChips.Line(MechEffect.Overclock, p));   // GDD-D189
        }

        // ---- the layout (GDD-D272): the chips sit bottom left over the vitals, clear of the bars and the comms card, at 1920x1080 and 1280x720

        [Test]
        public void TheChips_DoNotOverlapTheVitals_OrTheComms_At1080pAnd720p()
        {
            var c = new Vector2(1920f, 1080f);
            var vitals = HlHud.VitalsRect(c);                                                                  // bottom-left origin
            var comms = HlHud.CommsRect(c);
            foreach (var wh in new[] { new Vector2(1920, 1080), new Vector2(1280, 720) })
            {
                float k = wh.y / 1080f;
                for (int slot = 0; slot < EffectChips.Capacity; slot++)
                {
                    var chip = Scaled(EffectChips.RectOf(slot), k);
                    foreach (var other in new[] { vitals, comms }) Assert.IsFalse(chip.Overlaps(Scaled(other, k)), wh + " chip " + slot + " hits " + other);
                    Assert.GreaterOrEqual(chip.yMin, Scaled(vitals, k).yMax - 0.01f, "over the bars' top");
                    Assert.Less(chip.yMax, 450f * k, "low on the left");
                    Assert.Less(chip.xMax, wh.x * 0.5f, "left of the centre");
                }
            }
        }

        static Rect Scaled(Rect r, float k) => new Rect(r.x * k, r.y * k, r.width * k, r.height * k);

        [Test]
        public void TheBuiltHud_PlacesTheVitals_TheChipsAndTheCommsWithoutOverlap()
        {
            var hud = HlHud.Create();
            try
            {
                // each piece in canvas units (bottom-left origin) from its anchor, pivot and size on a 1920 x 1080 canvas
                Rect InCanvas(RectTransform rt)
                {
                    var size = rt.sizeDelta; var at = Vector2.Scale(rt.anchorMin, new Vector2(1920f, 1080f)) + rt.anchoredPosition - Vector2.Scale(rt.pivot, size);
                    return new Rect(at, size);
                }
                var rects = new Dictionary<string, Rect>();
                foreach (var path in new[] { "Combat/P1", "Combat/Effect1", "Combat/Effect2", "Combat/Comms" })
                {
                    var rt = hud.transform.Find(path) as RectTransform;
                    if (rt != null) rects[path] = InCanvas(rt);
                }
                Assert.AreEqual(4, rects.Count, "found the vitals, both chips and the comms: " + string.Join(",", rects.Keys));
                foreach (var a in rects) foreach (var b in rects) if (a.Key != b.Key) Assert.IsFalse(a.Value.Overlaps(b.Value), a.Key + " overlaps " + b.Key);
            }
            finally { Object.DestroyImmediate(hud.gameObject); }
        }
    }
}
