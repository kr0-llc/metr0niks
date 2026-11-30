using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    /// <summary>GDD-D234 (juicer 2026-11-30): the Alert Level panel's beat (AlertBeat, AlertLevelBeat). One rule per test: the caps and the
    /// timing as pure numbers, then the beat driven on a built panel by a raid's meter (DevCrackdown), never touching a rule.</summary>
    public class HardlightAlertLevelFeelTests
    {
        GameObject go;
        [TearDown] public void Down() { if (go != null) Object.DestroyImmediate(go); }

        AlertLevelPanel Panel()
        {
            go = new GameObject("hud", typeof(RectTransform));
            var scrap = new GameObject("scrap", typeof(RectTransform)); scrap.transform.SetParent(go.transform, false);
            return AlertLevelPanel.Build((RectTransform)scrap.transform, null);
        }
        static Raid Fresh() => new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default);
        const float Frame = 1f / 60f;

        static void Run(AlertLevelPanel p, AlertLevelBeat b, Raid r, float seconds, bool reduced = false)
        {
            for (float t = 0f; t < seconds; t += Frame) { p.Tick(r, Frame); b.Tick(r, Frame, reduced); }
        }

        [Test]
        public void TheWholeBeat_IsOverIn0Point8Seconds()
        {
            Assert.LessOrEqual(AlertBeat.Duration(false), AlertBeat.MaxBeat);
            Assert.LessOrEqual(AlertBeat.Duration(true), AlertBeat.MaxBeat, "the harder level 5+ beat too");
            Assert.AreEqual(0f, AlertBeat.SlideX(AlertBeat.MaxBeat, false));
            Assert.AreEqual(1f, AlertBeat.Punch(AlertBeat.MaxBeat, false, true));
            Assert.AreEqual(0f, AlertBeat.Flash(AlertBeat.MaxBeat, false, true));
        }

        [Test]
        public void TheReel_SlidesOneSlotHome_In0Point35Seconds_WithASmallOvershoot()
        {
            Assert.AreEqual(AlertLevelPanel.SlotW, AlertBeat.SlideX(0f, false), 1e-3f, "starts with the old name under the pointer");
            Assert.AreEqual(0f, AlertBeat.SlideX(AlertBeat.SlideTime, false), "home: the new name under the pointer");
            float least = 0f;
            for (float t = 0f; t < AlertBeat.SlideTime; t += 0.005f) least = Mathf.Min(least, AlertBeat.SlideX(t, false));
            Assert.Less(least, 0f, "a mechanical clunk past the slot");
            Assert.Greater(least, -0.1f * AlertLevelPanel.SlotW, "the overshoot stays under a tenth of a slot");
        }

        [Test]
        public void ThePlateFlash_IsOneFade_NeverAStrobe()
        {
            foreach (bool hard in new[] { false, true })
            {
                float prev = AlertBeat.Flash(0f, false, hard);
                Assert.LessOrEqual(prev, AlertBeat.HardFlashPeak);
                for (float t = 0.01f; t < 1f; t += 0.01f)
                {
                    float a = AlertBeat.Flash(t, false, hard);
                    Assert.LessOrEqual(a, prev + 1e-6f, "never brightens again within one flash (t " + t + ")");
                    prev = a;
                }
            }
        }

        [Test]
        public void ASecondFlash_WaitsHalfASecond_SoAtMostTwoASecond()
        {
            Assert.IsFalse(AlertBeat.CanFlash(0.2f));
            Assert.IsTrue(AlertBeat.CanFlash(AlertBeat.FlashGap));
            Assert.GreaterOrEqual(AlertBeat.FlashGap, 1f / 3f, "under 3 flashes a second");
        }

        [Test]
        public void TheEdgeGlint_SwellsSlowly_AndHoldsStillWithReducedEffects()
        {
            Assert.Less(CrackdownStrip.ShimmerHz, 3f, "slower than a strobe");
            Assert.AreEqual(AlertBeat.EdgeBase, AlertBeat.Edge(0.2f, 0.5f, true));
            Assert.AreEqual(AlertBeat.EdgeBase, AlertBeat.Edge(0.7f, 0.95f, true));
            Assert.AreEqual(0f, AlertBeat.Edge(0.2f, 0f, false), "no glint on an empty bar");
            Assert.LessOrEqual(AlertBeat.Edge(0.2f, 0.95f, false), AlertBeat.EdgeBase + AlertBeat.EdgeSwellNear + 1e-5f);
            Assert.Greater(AlertBeat.EdgeSwellNear, AlertBeat.EdgeSwell, "wider near the next level");
        }

        [Test]
        public void ReducedEffects_KeepTheBeatStill()
        {
            Assert.AreEqual(0f, AlertBeat.SlideX(0f, true), "the reel snaps");
            Assert.AreEqual(1f, AlertBeat.Punch(0f, true, true), "no punch");
            Assert.AreEqual(1f, AlertBeat.LatePop(0f, true), "no x2 pop");
            Assert.AreEqual(Color.white, AlertBeat.Pointer(0f, true));
            Assert.LessOrEqual(AlertBeat.Flash(0f, true, true), AlertBeat.HardFlashPeak * 0.35f + 1e-5f, "the flash at a third");
            Assert.AreEqual(0.7f, AlertBeat.Fill(0.2f, 0.7f, Frame, true), "the fill snaps");
        }

        [Test]
        public void TheX2Tick_PopsOnceFor0Point3Seconds_IntoItsLightRed()
        {
            Assert.AreEqual(1f + AlertBeat.LateScale, AlertBeat.LatePop(0f, false), 1e-5f);
            Assert.AreEqual(1f, AlertBeat.LatePop(AlertBeat.LateTime, false));
            Assert.AreEqual(CrackdownStrip.Hot, AlertBeat.LateColour(AlertBeat.LateTime, false));
            Assert.AreEqual(Sfx.BwTick, AlertBeat.LateTick.Sound);
            Assert.Less(AlertBeat.LateTick.Volume, 0.6f, "a quiet tick; the siren is the level up's");
        }

        [Test]
        public void TheFill_Eases_AndSettlesOnTheShare()
        {
            float f = AlertBeat.Fill(0f, 0.6f, Frame, false);
            Assert.Greater(f, 0f); Assert.Less(f, 0.6f, "eased, not snapped");
            for (int i = 0; i < 120; i++) f = AlertBeat.Fill(f, 0.6f, Frame, false);
            Assert.AreEqual(0.6f, f, "settles exactly, so the beat stops writing");
        }

        [Test]
        public void ALevelUp_SlidesTheReel_PunchesTheNumber_AndFlashesThePlate()
        {
            var p = Panel(); var b = new AlertLevelBeat(p); var r = Fresh();
            Run(p, b, r, 0.1f);
            Assert.AreEqual(0, p.LevelShown); Assert.AreEqual(0f, b.FlashAlpha, "no beat at the drop at level 0");
            r.DevCrackdown(HlTune.CrackTierAt(1));
            p.Tick(r, Frame); b.Tick(r, Frame, false);
            Assert.AreEqual(1, p.LevelShown);
            Assert.Greater(p.Reel.anchoredPosition.x, AlertLevelPanel.SlotW * 0.8f, "the old name still near the pointer");
            Assert.Greater(p.NumberText.rectTransform.localScale.x, 1.2f, "the number punches");
            Assert.Greater(b.FlashAlpha, 0.3f, "the plate flashes");
            Run(p, b, r, AlertBeat.MaxBeat);
            Assert.AreEqual(0f, p.Reel.anchoredPosition.x, "the new name under the pointer");
            Assert.AreEqual(1f, p.NumberText.rectTransform.localScale.x, 1e-5f);
            Assert.AreEqual(0f, b.FlashAlpha, "one flash, over");
            Assert.AreEqual(AlertWords.LevelName(1), p.NameUnderPointer);
        }

        [Test]
        public void ARaidStartingAboveLevel0_GetsTheSilentDropPunch_NoSlideNoFlash()
        {
            var p = Panel(); var b = new AlertLevelBeat(p);
            var r = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = HlTune.CrackTierAt(2)));
            p.Tick(r, Frame); b.Tick(r, Frame, false);
            Assert.AreEqual(2, p.LevelShown);
            Assert.Greater(p.NumberText.rectTransform.localScale.x, 1.2f, "the start level reads (GF-5)");
            Assert.AreEqual(0f, p.Reel.anchoredPosition.x, "no slide");
            Assert.AreEqual(0f, b.FlashAlpha, "no flash");
        }

        [Test]
        public void ALevelUp_GlowsTheTopEdgeOnce_ForAFraction_NoneAtTheDrop_AThirdReduced()
        {
            var p = Panel(); var b = new AlertLevelBeat(p);
            var r = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = HlTune.CrackTierAt(1)));
            Run(p, b, r, 0.1f);
            Assert.IsNotNull(b.TopGlow); Assert.AreEqual(0f, b.TopGlowAlpha, "the raid-start punch is silent: no glow");
            var g = b.TopGlow.rectTransform; Assert.AreEqual(0f, g.anchorMin.x); Assert.AreEqual(1f, g.anchorMax.x, "full width"); Assert.AreEqual(0, g.GetSiblingIndex(), "behind the HUD");
            r.DevCrackdown(HlTune.CrackTierAt(2)); p.Tick(r, Frame); b.Tick(r, Frame, false);
            float last = b.TopGlowAlpha; Assert.Greater(last, 0.4f, "a level up glows the top edge");
            for (float t = 0f; t < 1f; t += Frame) { p.Tick(r, Frame); b.Tick(r, Frame, false); Assert.LessOrEqual(b.TopGlowAlpha, last + 1e-5f, "one fade"); last = b.TopGlowAlpha; }
            Assert.AreEqual(0f, b.TopGlowAlpha, "off between beats"); Assert.IsFalse(b.TopGlow.gameObject.activeSelf);
            r.DevCrackdown(HlTune.CrackTierAt(3)); p.Tick(r, Frame); b.Tick(r, Frame, true);
            Assert.AreEqual(CrackdownStrip.Glow(Frame, true, false), b.TopGlowAlpha, 0.02f, "a third under reduced effects");
            Assert.Less(b.TopGlowAlpha, CrackdownStrip.GlowPeak * 0.4f);
        }

        [Test]
        public void TheBar_EmptiesAtALevelUp_AndRefillsEased()
        {
            var p = Panel(); var b = new AlertLevelBeat(p); var r = Fresh();
            Run(p, b, r, 0.1f);
            r.DevCrackdown(HlTune.CrackTierAt(1) + (HlTune.CrackTierAt(2) - HlTune.CrackTierAt(1)) / 2);
            p.Tick(r, Frame); b.Tick(r, Frame, false);
            Assert.Less(p.FillShown, r.CrackdownTierShare, "spent, then easing up");
            Run(p, b, r, 1.5f);
            Assert.AreEqual(r.CrackdownTierShare, p.FillShown, 1e-3f);
        }

        [Test]
        public void TheX2SwitchingOn_PopsTheTag()
        {
            var p = Panel(); var b = new AlertLevelBeat(p);
            var r = new Raid(RaidSpec.Liberation(1), 77, 1); r.Dev.God = true; r.Dev.Freeze = true;
            p.Tick(r, Frame); b.Tick(r, Frame, false);
            r.DevLibJump(5); p.Tick(r, Frame); b.Tick(r, Frame, false);
            Assert.IsTrue(p.LateTagShown, "self-test");
            Assert.Greater(p.LateText.rectTransform.localScale.x, 1.2f);
            Run(p, b, r, 0.4f);
            Assert.AreEqual(1f, p.LateText.rectTransform.localScale.x, 1e-5f);
            Assert.AreEqual(CrackdownStrip.Hot, p.LateText.color);
        }
    }
}
