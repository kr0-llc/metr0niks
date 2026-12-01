using Hardlight.Runtime;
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
        [TearDown] public void Down() { if (go != null) Object.DestroyImmediate(go); Loc.Set(Lang.En); }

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
            Assert.LessOrEqual(AlertBeat.CatchUpTime, AlertBeat.MaxBeat, "the strip's catch-up after a level up too");
            Assert.AreEqual(1f, AlertBeat.Punch(AlertBeat.MaxBeat, false, true));
            Assert.AreEqual(0f, AlertBeat.Flash(AlertBeat.MaxBeat, false, true));
        }

        // ---- the Alert Level strip decision (kr0 2026-12-01, "follow risk of rain example. as it scrolls you can read it")

        static int Mid(int level, float share) => HlTune.CrackTierAt(level) + Mathf.RoundToInt(share * (HlTune.CrackTierAt(level + 1) - HlTune.CrackTierAt(level)));

        [Test]
        public void TheStrip_SitsAtTheShare_TowardTheNextName()
        {
            Assert.AreEqual(0f, AlertStrip.Offset(0f, 150f, 170f), "an empty bar: the current name under the pointer");
            Assert.AreEqual(-85f, AlertStrip.Offset(0.5f, 150f, 170f), 1e-4f, "half full: halfway to the next name");
            Assert.AreEqual(-170f, AlertStrip.Offset(1f, 150f, 170f), "full: the next name under the pointer");
            Assert.AreEqual(75f, AlertStrip.Offset(-0.5f, 150f, 170f), 1e-4f, "behind a level up: back toward the name before");
            var p = Panel(); var b = new AlertLevelBeat(p); var r = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = Mid(2, 0.5f)));
            Run(p, b, r, 0.1f);
            Assert.AreEqual(r.CrackdownTierShare, p.StripShown, 1e-4f, "the panel's strip is the bar's share");
            Assert.AreEqual(-r.CrackdownTierShare * p.NextDistance, p.Reel.anchoredPosition.x, 0.01f);
        }

        [Test]
        public void TheStrip_ScrollsWithThePoints_NotOneJumpPerLevel()
        {
            var p = Panel(); var b = new AlertLevelBeat(p); var r = Fresh();
            Run(p, b, r, 0.1f);
            float x0 = p.Reel.anchoredPosition.x;
            r.DevCrackdown(Mid(0, 0.3f)); Run(p, b, r, 1f);
            Assert.AreEqual(0, p.LevelShown, "still level 0");
            Assert.Less(p.Reel.anchoredPosition.x, x0 - 0.25f * p.NextDistance, "the strip moved within the level");
            r.DevCrackdown(Mid(0, 0.6f)); p.Tick(r, Frame); b.Tick(r, Frame, false);
            Assert.Greater(p.StripShown, 0.3f); Assert.Less(p.StripShown, 0.6f, "eased toward the new share, not snapped");
            Run(p, b, r, 1f);
            Assert.AreEqual(0.6f, p.StripShown, 0.01f, "settled on the share");
        }

        [Test]
        public void ALevelUp_DoesNotDoubleMoveTheReel_TheSlideIsTheScrollCatchingUp()
        {
            var p = Panel(); var b = new AlertLevelBeat(p); var r = Fresh();
            Run(p, b, r, 0.1f);
            r.DevCrackdown(Mid(0, 0.7f)); Run(p, b, r, 1f);
            string next = p.NextName;
            float nextAt = (p.NameLeft(AlertLevelPanel.NextSlot) + p.NameRight(AlertLevelPanel.NextSlot)) * 0.5f;   // window units, 0 at the pointer
            r.DevCrackdown(HlTune.CrackTierAt(1)); p.Tick(r, Frame); b.Tick(r, 0f, false);   // the level-up frame, no time passed
            Assert.AreEqual(1, p.LevelShown); Assert.AreEqual(next, p.NameUnderPointer);
            float curAt = (p.NameLeft(AlertLevelPanel.CurSlot) + p.NameRight(AlertLevelPanel.CurSlot)) * 0.5f;
            Assert.AreEqual(nextAt, curAt, 0.5f, "the new name is where the scroll had it: no jump back a slot, no jump ahead");
            Assert.Greater(curAt, 0f, "still right of the pointer, catching up");
            Run(p, b, r, AlertBeat.MaxBeat);
            Assert.AreEqual(0f, p.Reel.anchoredPosition.x, 0.5f, "caught up inside the beat: the new name under the pointer");
        }

        [Test]
        public void TheStrip_IsNeverMoreThanOneNameBehind()
        {
            Assert.AreEqual(3f, AlertBeat.Strip(0.4f, 4f, 4, 0f, false), 1e-5f, "a jump of several levels starts one name back");
            Assert.AreEqual(4.2f, AlertBeat.Strip(4.5f, 4.2f, 4, Frame, false), "never ahead of the points");
        }

        [Test]
        public void ReducedEffects_SnapTheStrip_NoSmoothing()
        {
            Assert.AreEqual(2.6f, AlertBeat.Strip(1.3f, 2.6f, 2, Frame, true));
            var p = Panel(); var b = new AlertLevelBeat(p); var r = Fresh();
            Run(p, b, r, 0.1f, true);
            r.DevCrackdown(Mid(0, 0.4f)); p.Tick(r, Frame); b.Tick(r, Frame, true);
            Assert.AreEqual(r.CrackdownTierShare, p.StripShown, 1e-5f, "on the share the same frame");
            r.DevCrackdown(HlTune.CrackTierAt(1)); p.Tick(r, Frame); b.Tick(r, Frame, true);
            Assert.AreEqual(0f, p.Reel.anchoredPosition.x, 1e-4f, "a level up lands at once");
        }

        [Test]
        public void ANameFadesWhole_AtTheWindowEdges_NeverCut()
        {
            float half = AlertLevelPanel.WindowW * 0.5f, fw = AlertLevelPanel.FadeW;
            Assert.AreEqual(1f, AlertStrip.Alpha(-50f, 50f, half, fw));
            Assert.AreEqual(0f, AlertStrip.Alpha(-50f, half + 1f, half, fw), "a letter past the edge: gone");
            Assert.AreEqual(0f, AlertStrip.Alpha(-half, 50f, half, fw), "touching the edge: gone");
            Assert.AreEqual(0.5f, AlertStrip.Alpha(-50f, half - fw * 0.5f, half, fw), 1e-5f, "fading in the band");
            foreach (var lang in new[] { Lang.En, Lang.Es })
            {
                Loc.Set(lang);
                for (int lvl = 0; lvl <= 8; lvl++)
                {
                    var p = Panel(); p.Tick(new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = HlTune.CrackTierAt(lvl))), Frame);
                    for (float f = -1f; f <= 1f; f += 0.02f)
                    {
                        p.SetStrip(f);
                        for (int i = 0; i < AlertLevelPanel.Slots; i++)
                        {
                            if (p.NameAlpha(i) <= 0f) continue;
                            string at = lang + " level " + lvl + " f " + f + " " + p.NameText(i).text;
                            Assert.Greater(p.NameLeft(i), -half, "cut on the left: " + at);
                            Assert.Less(p.NameRight(i), half, "cut on the right: " + at);
                        }
                    }
                    Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void EveryName_FitsItsSlot_AtItsSize_EnAndEs()
        {
            foreach (var lang in new[] { Lang.En, Lang.Es })
            {
                Loc.Set(lang);
                for (int lvl = 0; lvl < AlertWords.NameCount; lvl++)
                {
                    var p = Panel(); p.Tick(new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = HlTune.CrackTierAt(lvl))), Frame);
                    var t = p.NameText(AlertLevelPanel.CurSlot);
                    string at = lang + " level " + lvl + " " + t.text + " (" + p.NameWidth(AlertLevelPanel.CurSlot) + ")";
                    Assert.AreEqual(AlertWords.LevelName(lvl), t.text);
                    Assert.AreEqual(AlertLevelPanel.NameSize, t.fontSize, at); Assert.IsFalse(t.resizeTextForBestFit, "never shrunk: " + at);
                    Assert.Greater(p.NameWidth(AlertLevelPanel.CurSlot), 20f, "measured with the font: " + at);
                    Assert.GreaterOrEqual(p.NameBoxWidth(AlertLevelPanel.CurSlot), t.preferredWidth, "its box holds it on one line: " + at);
                    Assert.LessOrEqual(p.NameWidth(AlertLevelPanel.CurSlot), AlertLevelPanel.MaxNameW, "whole and opaque under the pointer: " + at);
                    Assert.AreEqual(1f, p.NameAlpha(AlertLevelPanel.CurSlot), "read at an empty bar: " + at);
                    Object.DestroyImmediate(go);
                }
            }
            Loc.Set(Lang.En);
            Assert.AreEqual("UNITS DISPATCHED", AlertWords.LevelName(3)); Assert.AreEqual("CURFEW IN FORCE", AlertWords.LevelName(4));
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
            Assert.AreEqual(1f, AlertBeat.Strip(0.2f, 1f, 1, Frame, true), "the strip snaps");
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
        public void ALevelUp_PunchesTheNumber_FlashesThePlate_AndTheStripCatchesUp()
        {
            var p = Panel(); var b = new AlertLevelBeat(p); var r = Fresh();
            Run(p, b, r, 0.1f);
            Assert.AreEqual(0, p.LevelShown); Assert.AreEqual(0f, b.FlashAlpha, "no beat at the drop at level 0");
            r.DevCrackdown(HlTune.CrackTierAt(1));
            p.Tick(r, Frame); b.Tick(r, Frame, false);
            Assert.AreEqual(1, p.LevelShown);
            Assert.Greater(p.Reel.anchoredPosition.x, 0.8f * p.PrevDistance, "the old name still near the pointer: the strip catches up");
            Assert.Greater(p.NumberText.rectTransform.localScale.x, 1.2f, "the number punches");
            Assert.Greater(b.FlashAlpha, 0.3f, "the plate flashes");
            Run(p, b, r, AlertBeat.MaxBeat);
            Assert.AreEqual(0f, p.Reel.anchoredPosition.x, 0.5f, "the new name under the pointer");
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
