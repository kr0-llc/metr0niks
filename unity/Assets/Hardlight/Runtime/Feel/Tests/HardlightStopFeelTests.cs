using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Unknown stops, feel layer (GDD-D153; juicer 2026-11-20, game-feel audit GF-1 to GF-3): the "?" reveal, the stamp, the malfunction's shake and
    // flash, the route's "?", the Crackdown strip's WIPED and FLAGGED tags and the weak-point diamond (GDD-D153 (8) reworked). View rules only: the tests hand the views sim state and
    // events and step their clocks; no sound plays (AudioGate mutes automated runs; no music is touched). One rule per test.
    public class HardlightStopFeelTests
    {
        GameObject go;
        [TearDown] public void TearDown() { if (go != null) Object.DestroyImmediate(go); go = null; }

        // ---- GF-3: the route's "?" and the reveal

        [Test]
        public void AnUnknownStep_ReadsAsAQuestionMark_OnTheRoute_AndMissionsKeepTheirNames()
        {
            Assert.AreEqual("?", StopFeel.RouteName(StepKind.Unknown));
            Assert.AreEqual(OpFlow.Name(StepKind.Convoy), StopFeel.RouteName(StepKind.Convoy));
            Assert.AreEqual(OpFlow.Name(StepKind.Uplink), StopFeel.RouteName(StepKind.Uplink));
        }

        [Test]
        public void TheRoutesQuestionMarkChip_IsLarger_AndBreathes_SteadyUnderReducedEffects()
        {
            StringAssert.Contains($"<size={StopFeel.ChipMarkSize}><b>?</b></size>", StopFeel.ChipText(1, StepKind.Unknown));
            Assert.AreEqual("1  " + OpFlow.Name(StepKind.Convoy), StopFeel.ChipText(0, StepKind.Convoy));
            Assert.AreEqual(0f, StopFeel.ChipBreath(0f, 0, false), 1e-4f); Assert.AreEqual(1f, StopFeel.ChipBreath(0.5f / StopFeel.ChipHz, 0, false), 1e-4f);
            Assert.AreNotEqual(StopFeel.ChipBreath(0.2f, 1, false), StopFeel.ChipBreath(0.2f, 3, false), "two chips are a little apart");
            Assert.AreEqual(0f, StopFeel.ChipBreath(0.3f, 1, true), "reduced: steady");
            Assert.AreEqual(1f, StopFeel.ChipPulseScale(0f)); Assert.AreEqual(1f + StopFeel.ChipScale, StopFeel.ChipPulseScale(1f), 1e-5f);
            var amber = new Color(1f, 0.7f, 0.25f); Assert.AreEqual(amber, StopFeel.ChipColour(amber, 0f)); Assert.Greater(StopFeel.ChipColour(amber, 1f).b, amber.b);
        }

        [Test]
        public void TheReveal_HoldsTheQuestionMark_ThenLiftsOffTheStop_InUnderASecond()
        {
            Assert.AreEqual(1f, StopFeel.RevealCover(0f, false)); Assert.AreEqual(1f, StopFeel.RevealCover(StopFeel.RevealHold * 0.5f, false), "the \"?\" holds a beat");
            Assert.AreEqual(0f, StopFeel.RevealCover(StopFeel.RevealTime, false), 1e-4f);
            Assert.LessOrEqual(StopFeel.RevealTime, 1f, "a beat, not a wait");
            float last = 1f;
            for (float t = 0f; t <= StopFeel.RevealTime; t += 0.01f) { float c = StopFeel.RevealCover(t, false); Assert.LessOrEqual(c, last + 1e-5f, "it only lifts"); last = c; }
            Assert.IsTrue(StopFeel.Revealed(StopFeel.RevealTime, false)); Assert.IsFalse(StopFeel.Revealed(StopFeel.RevealTime - 0.01f, false));
        }

        [Test]
        public void TheIntro_ThePictureRisesOver3s_ThePanelWaitsTill32_ThenFadesIn()
        {
            Assert.AreEqual(1f, StopFeel.SceneVeil(0f, false)); Assert.AreEqual(0f, StopFeel.SceneVeil(StopFeel.SceneFade, false), 1e-4f);
            Assert.AreEqual(0.5f, StopFeel.SceneVeil(StopFeel.SceneFade * 0.5f, false), 1e-4f, "smooth, half way at half time");
            float last = 1f; for (float t = 0f; t <= StopFeel.SceneFade; t += 0.05f) { float v = StopFeel.SceneVeil(t, false); Assert.LessOrEqual(v, last + 1e-5f); last = v; }
            Assert.AreEqual(0f, StopFeel.PanelAlpha(StopFeel.PanelAt - 0.01f, false), "the panel waits for the picture");
            Assert.GreaterOrEqual(StopFeel.PanelAt, StopFeel.SceneFade);
            Assert.AreEqual(1f, StopFeel.PanelAlpha(StopFeel.PanelAt + StopFeel.PanelFade, false));
            Assert.AreEqual(StopFeel.PanelAt + StopFeel.PanelFade, StopFeel.IntroEnd(false), 1e-5f);
            Assert.LessOrEqual(StopFeel.IntroEnd(true), 0.6f, "reduced effects: never a wait"); Assert.AreEqual(0f, StopFeel.SceneVeil(StopFeel.ReducedSceneFade, true), 1e-4f);
        }

        [Test]
        public void ReducedEffects_TheRevealIsAShortFade_WithNoSwell()
        {
            Assert.AreEqual(0.5f, StopFeel.RevealCover(StopFeel.ReducedReveal * 0.5f, true), 1e-4f);
            Assert.AreEqual(0f, StopFeel.RevealCover(StopFeel.ReducedReveal, true));
            for (float t = 0f; t < 1f; t += 0.05f) Assert.AreEqual(1f, StopFeel.MarkScale(t, true));
            Assert.LessOrEqual(StopFeel.MarkScale(StopFeel.RevealTime, false), UiMotion.MaxScale);
        }

        [Test]
        public void EveryStopType_OpensOnItsOwnSound()
        {
            var chapel = StopFeel.RevealCue(StopType.Chapel); var bazaar = StopFeel.RevealCue(StopType.Bazaar); var defector = StopFeel.RevealCue(StopType.Defector);
            foreach (var c in new[] { chapel, bazaar, defector }) { Assert.AreNotEqual(Sfx.None, c.Sound); Assert.LessOrEqual(c.Volume, 0.7f, "a cue, not a blast"); }
            Assert.AreNotEqual(chapel.Sound, bazaar.Sound); Assert.AreNotEqual(bazaar.Sound, defector.Sound); Assert.AreNotEqual(chapel.Sound, defector.Sound);
        }

        // ---- GF-2: the stamp, the malfunction

        [Test]
        public void TheStamp_IsCrewPinkForABuy_AndStateRedForAMalfunction()
        {
            Assert.AreEqual(Brand.Pink, StopFeel.StampColour(false));
            Assert.AreEqual(HlPalette.GovRed, StopFeel.StampColour(true));
        }

        [Test]
        public void TheStamp_SlamsHoldsAndGoes_AndOnlyFadesUnderReducedEffects()
        {
            Assert.Greater(StopFeel.StampScale(0f, false), 1f, "it slams in from big");
            Assert.AreEqual(1f, StopFeel.StampScale(UiMotion.StampSlam, false), 1e-4f);
            Assert.AreEqual(1f, StopFeel.StampScale(0f, true));
            Assert.AreEqual(1f, StopFeel.StampAlpha(StopFeel.StampHold * 0.5f, false));
            Assert.AreEqual(0f, StopFeel.StampAlpha(StopFeel.StampHold + StopFeel.StampFade, false));
            Assert.Less(StopFeel.StampAlpha(0.01f, true), 1f, "reduced: a fade in");
        }

        [Test]
        public void TheMalfunctionShake_IsCapped_EndsInAThirdOfASecond_AndIsOffUnderReducedEffects()
        {
            for (float t = 0f; t < 1f; t += 0.005f) Assert.LessOrEqual(StopFeel.Shake(t, false).magnitude, StopFeel.ShakePx + 1e-3f);
            Assert.AreEqual(Vector2.zero, StopFeel.Shake(StopFeel.ShakeTime, false));
            Assert.AreEqual(Vector2.zero, StopFeel.Shake(0.05f, true));
            Assert.LessOrEqual(StopFeel.ShakeTime, 0.4f);
        }

        [Test]
        public void TheMalfunctionFlash_IsOneFlash_NeverAStrobe()
        {
            float last = StopFeel.Flash(0f, false); Assert.AreEqual(StopFeel.FlashPeak, last, 1e-4f); Assert.LessOrEqual(StopFeel.FlashPeak, 0.4f);
            for (float t = 0f; t < 1f; t += 0.005f) { float a = StopFeel.Flash(t, false); Assert.LessOrEqual(a, last + 1e-5f, "it never comes back"); last = a; }
            Assert.Less(StopFeel.Flash(0f, true), StopFeel.Flash(0f, false), "reduced: a third");
        }

        // ---- GF-1: the WIPED tag and the weak-point tick

        [Test]
        public void TheWipedTag_ShowsOnlyWhileTheCrackdownClockIsSlowed_InCrewPink()
        {
            Assert.IsFalse(CrackdownStrip.Wiped(null)); Assert.IsFalse(CrackdownStrip.Wiped(RulesProfile.Default));
            Assert.IsTrue(CrackdownStrip.Wiped(RulesProfile.Default.With(q => q.CrackTimeEvery = 2)));
            Assert.AreEqual(Brand.Pink, CrackdownStrip.TagColour); Assert.AreEqual("WIPED", CrackdownStrip.WipedText);
        }

        [Test]
        public void TheCrackdownStrip_ShowsTheWipedTag_InAWipedRaid_AndNotInAPlainOne()
        {
            go = new GameObject("hud", typeof(RectTransform));
            var scrap = new GameObject("scrap", typeof(RectTransform)); scrap.transform.SetParent(go.transform, false);
            var meter = CrackdownMeter.Build((RectTransform)scrap.transform, 40f, null);
            meter.Tick(new Raid(HlTune.Seed, 1, waves: false), 0.1f, false);
            Assert.IsTrue(meter.Visible); Assert.IsFalse(meter.WipedShown, "a plain raid");
            meter.Tick(new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackTimeEvery = 2)), 0.1f, false);
            Assert.IsTrue(meter.WipedShown, "Wipe the file");
        }

        [Test]
        public void TheFlaggedTag_ShowsOnlyWhileTheRaidStartedUnderTheHeat()
        {
            Assert.IsFalse(CrackdownStrip.Flagged(null)); Assert.IsFalse(CrackdownStrip.Flagged(RulesProfile.Default));
            Assert.IsTrue(CrackdownStrip.Flagged(RulesProfile.Default.With(q => q.CrackStart = Stops.PlansHeat)));
            Assert.AreEqual("FLAGGED", CrackdownStrip.FlaggedText); Assert.AreEqual(CrackdownStrip.Red, CrackdownStrip.FlagColour, "State red; the WIPED tag stays crew pink");
        }

        [Test]
        public void TheCrackdownStrip_ShowsTheFlaggedTag_UnderThePlansHeat_AndNotInAPlainRaid_NorOverTheWipedOne()
        {
            go = new GameObject("hud", typeof(RectTransform));
            var scrap = new GameObject("scrap", typeof(RectTransform)); scrap.transform.SetParent(go.transform, false);
            var meter = CrackdownMeter.Build((RectTransform)scrap.transform, 40f, null);
            meter.Tick(new Raid(HlTune.Seed, 1, waves: false), 0.1f, false);
            Assert.IsFalse(meter.FlaggedShown, "a plain raid");
            meter.Tick(new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => { q.CrackStart = Stops.PlansHeat; q.CrackTimeEvery = 2; })), 0.1f, false);
            Assert.IsTrue(meter.FlaggedShown, "the Plans' Heat"); Assert.IsTrue(meter.WipedShown, "both can show");
            Assert.AreNotEqual(meter.FlaggedTag.rectTransform.anchoredPosition.y, ((RectTransform)meter.Root.Find("Wiped")).anchoredPosition.y, "stacked, never over each other");
        }

        // ---- the weak-point diamond (GDD-D153 (8) reworked): one persistent, pulsing, yellow diamond per marked mob

        [Test]
        public void OnlyAMarkedMob_ShowsADiamond_NeverABoss()
        {
            Assert.IsTrue(MobFeel.Marked(new Enemy { Kind = EnemyKind.Walker, Exposed = true }));
            Assert.IsFalse(MobFeel.Marked(new Enemy { Kind = EnemyKind.Walker, Exposed = false }), "an unmarked walker of an exposed type");
            Assert.IsFalse(MobFeel.Marked(new Enemy { Kind = EnemyKind.Boss, Exposed = true }), "a boss keeps its core and its WEAK POINT! banner");
            Assert.IsFalse(MobFeel.Marked(null));
        }

        [Test]
        public void TheDiamondSize_IsHalfTheRadius_AFloorForATick_ACapForTheWarden()
        {
            Assert.AreEqual(MobFeel.WeakHalfMin, MobFeel.WeakTickBase(1.0f), "a Tick (R 1.0): 0.9 m, not 0.5"); Assert.AreEqual(0.9f, MobFeel.WeakHalfMin);
            Assert.AreEqual(1.35f, MobFeel.WeakTickBase(2.7f), 1e-4f, "a walker: half its radius");
            Assert.AreEqual(MobFeel.WeakHalfMax, MobFeel.WeakTickBase(40f)); Assert.AreEqual(2.4f, MobFeel.WeakHalfMax);
        }

        [Test]
        public void TheDiamond_IsNeverUnder12PixelsAt1080p_ScaledByTheScreenHeight()
        {
            float fov = 60f, tan = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            foreach (float d in new[] { 10f, 40f, 80f, 140f })
            {
                float half = MobFeel.WeakHalf(1.0f, d, fov, 1080f);
                float px = half * 1080f / (2f * d * tan);
                Assert.GreaterOrEqual(px, 12f - 1e-3f, $"a Tick at {d} m");
                Assert.GreaterOrEqual(half, MobFeel.WeakTickBase(1.0f), "never smaller than its world size");
            }
            Assert.AreEqual(MobFeel.WeakTickBase(2.7f), MobFeel.WeakHalf(2.7f, 10f, fov, 1080f), "close up the world size rules");
            float p4k = MobFeel.WeakHalf(1.0f, 140f, fov, 2160f) * 2160f / (2f * 140f * tan);
            Assert.GreaterOrEqual(p4k, 24f - 1e-3f, "at 2160 p the floor is 24 px: scaled by the screen height");
        }

        [Test]
        public void TheDiamond_BreathesAt1Hz_BetweenHalfAndFullAlpha_AndEightPercentOfSize()
        {
            float lo = 9f, hi = -9f;
            for (float t = 0f; t <= 1f; t += 0.01f) { float a = MobFeel.WeakAlpha(1f, t, false); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); }
            Assert.AreEqual(0.55f, lo, 0.01f); Assert.AreEqual(1f, hi, 0.01f);
            Assert.AreEqual(MobFeel.WeakAlpha(1f, 0.3f, false), MobFeel.WeakAlpha(1f, 1.3f, false), 1e-4f, "one cycle a second");
            Assert.AreEqual(1f - MobFeel.WeakSizePulse, MobFeel.WeakSize(1f, 0f, false), 1e-4f); Assert.AreEqual(1f + MobFeel.WeakSizePulse, MobFeel.WeakSize(1f, 0.5f, false), 1e-4f);
        }

        [Test]
        public void TheDiamond_IsDrawnInFrontOfTheMobsBody_TowardTheCamera()
        {
            var body = new Vector3(0f, 5f, 0f); var cam = new Vector3(0f, 45f, -30f); float r = 3f;
            var at = MobFeel.WeakAnchor(body, cam, r);
            Assert.AreEqual(r + MobFeel.WeakPull, Vector3.Distance(body, at), 1e-3f, "past the hull by WeakPull");
            Assert.Less(Vector3.Distance(at, cam), Vector3.Distance(body, cam), "nearer the camera than the body");
            Assert.AreEqual(1f, Vector3.Dot((at - body).normalized, (cam - body).normalized), 1e-4f, "on the line of sight: the screen spot stays");
            Assert.AreEqual(body, MobFeel.WeakAnchor(body, body, r), "a camera at the point leaves it");
        }

        [Test]
        public void TheDiamond_FadesInOver04Seconds_AfterTheMobLands()
        {
            Assert.AreEqual(0f, MobFeel.WeakAlpha(0f, 0.5f, false)); Assert.AreEqual(0.5f * MobFeel.WeakAlpha(0.4f, 0.5f, false), MobFeel.WeakAlpha(0.2f, 0.5f, false), 1e-4f);
            Assert.AreEqual(MobFeel.WeakAlpha(0.4f, 0.5f, false), MobFeel.WeakAlpha(5f, 0.5f, false));
        }

        [Test]
        public void AHit_BrightensTheDiamondFor012Seconds_ByAThirdTowardWhite_AndTheDeathShrinksItOutIn015()
        {
            Assert.AreEqual(1f, MobFeel.WeakHit(0f, false)); Assert.AreEqual(0f, MobFeel.WeakHit(MobFeel.WeakHitTime, false)); Assert.AreEqual(0f, MobFeel.WeakHit(-1f, false));
            var plain = MobFeel.WeakColour(0f, 1f); var lit = MobFeel.WeakColour(1f, 1f);
            Assert.Greater(lit.b, plain.b, "toward white"); Assert.AreEqual(plain.r, MobFeel.WeakTickColour.r, 1e-4f);
            Assert.AreEqual(1f, MobFeel.WeakOut(0f)); Assert.AreEqual(0f, MobFeel.WeakOut(MobFeel.WeakFadeOut)); Assert.AreEqual(0.15f, MobFeel.WeakFadeOut);
        }

        [Test]
        public void ReducedEffects_TheDiamondIsSteady_NoPulse_NoBrighten_AndQuieter()
        {
            for (float t = 0f; t < 2f; t += 0.1f) { Assert.AreEqual(MobFeel.WeakSteadyAlpha, MobFeel.WeakAlpha(1f, t, true)); Assert.AreEqual(1f, MobFeel.WeakSize(1f, t, true)); }
            Assert.AreEqual(0f, MobFeel.WeakHit(0f, true));
            Assert.Less(MobCues.WeakHit(true).Volume, MobCues.WeakHit(false).Volume); Assert.AreEqual(0.15f, MobCues.WeakHit(true).Volume); Assert.AreEqual(0.25f, MobCues.WeakHit(false).Volume);
        }

        [Test]
        public void TheDiamondColour_IsTheBossWeakPointYellow_NotCrewPink()
        {
            var c = MobFeel.WeakTickColour;
            Assert.AreNotEqual(Brand.Pink, c);
            Assert.Greater(c.r, c.b, "yellow-white, warm"); Assert.Greater(c.g, c.b * 0.9f);
            Assert.AreEqual(Color.Lerp(HlHud.Hazard, Color.white, 0.35f), c, "derived from the HUD's WEAK POINT! colour so the two never drift");
        }

        static HlEvent Hit(Enemy e, int by) => new HlEvent { Type = HlEv.EnemyHit, A = e.Id, B = by, X = e.X, Y = e.Y, Z = e.Z, V = 5f };

        static Enemy Marked(int id, EnemyKind kind, float r, float h, float x) => new Enemy { Id = id, Kind = kind, Alive = true, Exposed = true, R = r, H = h, X = x, Z = 10f };

        [Test]
        public void AMarkedMob_HasOneDiamond_ThatStaysAcrossFrames_AndAHitCreatesNoObject()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.WeakPoints = 1 << (int)Stops.Unit.Walker));
            var walker = Marked(950, EnemyKind.Walker, 2.7f, 7f, 10f); var plain = new Enemy { Id = 951, Kind = EnemyKind.Walker, Alive = true, R = 2.7f, H = 7f, X = 20f, Z = 10f };
            raid.Enemies.Add(walker); raid.Enemies.Add(plain);
            var mobs = tells.Mobs;
            mobs.Tick(0.016f, raid); Assert.AreEqual(1, mobs.ActiveWeakMarks, "the marked walker has one, the unmarked none");
            int kids = mobs.transform.childCount;
            for (int i = 0; i < 20; i++) { mobs.Tick(0.016f, raid); tells.OnSim(Hit(walker, 0), raid); tells.OnSim(Hit(plain, 0), raid); }
            Assert.AreEqual(1, mobs.ActiveWeakMarks); Assert.AreEqual(kids, mobs.transform.childCount, "no object per hit");
            Assert.AreEqual(20, mobs.WeakHits, "the hits on the marked mob only");
        }

        [Test]
        public void TheDiamonds_NeverPassSix_ThePoolIsTheSimsCap()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            for (int i = 0; i < 9; i++) raid.Enemies.Add(Marked(960 + i, EnemyKind.Walker, 2.7f, 7f, 10f + i * 4f));   // more than the sim ever marks
            var mobs = tells.Mobs;
            for (int f = 0; f < 5; f++) mobs.Tick(0.016f, raid);
            Assert.AreEqual(Stops.PlansCap, MobFeel.MaxWeakMarks); Assert.LessOrEqual(mobs.ActiveWeakMarks, MobFeel.MaxWeakMarks);
        }

        [Test]
        public void ATickAndAWalker_GetTheirOwnSizes_AndTheDiamondHangsAtTheMob_FollowsItAndFadesIn()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            var tick = Marked(970, EnemyKind.Tick, 1.0f, 1.6f, 10f); var walker = Marked(971, EnemyKind.Walker, 2.7f, 7f, 30f);
            raid.Enemies.Add(tick); raid.Enemies.Add(walker);
            var mobs = tells.Mobs;
            mobs.Tick(0.016f, raid);
            Assert.GreaterOrEqual(mobs.WeakHalfOf(970), MobFeel.WeakHalfMin); Assert.Greater(mobs.WeakHalfOf(971), mobs.WeakHalfOf(970) - 1e-4f);
            Assert.Less(mobs.WeakAlphaOf(970), 0.2f, "it fades in once landed");
            for (int f = 0; f < 40; f++) mobs.Tick(0.016f, raid);
            Assert.Greater(mobs.WeakAlphaOf(970), 0.5f, "0.4 s on, it is there");
        }

        [Test]
        public void ADroppingMob_ShowsNothingUntilItLands()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            var walker = Marked(980, EnemyKind.Walker, 2.7f, 7f, 10f); walker.Dropping = true; raid.Enemies.Add(walker);
            var mobs = tells.Mobs;
            mobs.Tick(0.016f, raid); Assert.AreEqual(0, mobs.ActiveWeakMarks, "in the air: nothing");
            walker.Dropping = false; mobs.Tick(0.016f, raid); Assert.AreEqual(1, mobs.ActiveWeakMarks);
        }

        [Test]
        public void AHit_BrightensTheSameDiamond_AndItsDeathShrinksItOutAndFreesTheSlot()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            var walker = Marked(990, EnemyKind.Walker, 2.7f, 7f, 10f); raid.Enemies.Add(walker);
            var mobs = tells.Mobs;
            for (int f = 0; f < 10; f++) mobs.Tick(0.016f, raid);
            tells.OnSim(Hit(walker, 0), raid); Assert.AreEqual(0f, mobs.WeakHitOf(990), "lit now");
            mobs.Tick(0.05f, raid); Assert.Less(mobs.WeakHitOf(990), MobFeel.WeakHitTime); mobs.Tick(0.1f, raid); Assert.GreaterOrEqual(mobs.WeakHitOf(990), MobFeel.WeakHitTime, "back to plain after 0.12 s");
            walker.Alive = false; mobs.Tick(0.05f, raid); Assert.AreEqual(1, mobs.ActiveWeakMarks, "shrinking out");
            mobs.Tick(0.2f, raid); Assert.AreEqual(0, mobs.ActiveWeakMarks, "gone in 0.15 s"); Assert.AreEqual(0f, mobs.WeakHalfOf(990));
        }

        [Test]
        public void ThePilotsHits_VoiceTheMarkAtMostEveryQuarterSecond_AndOncePerMobPerSixTenths()
        {
            Assert.IsFalse(MobFeel.WeakMayVoice(0.59f)); Assert.IsTrue(MobFeel.WeakMayVoice(0.6f)); Assert.AreEqual(0.5f, MobFeel.WeakGlobalGap); Assert.AreEqual(0.6f, MobFeel.WeakMobGap);
            Assert.AreEqual(Sfx.Mark, MobCues.WeakHit(false).Sound); Assert.AreEqual(0.5f, MobCues.WeakHit(false).Gap, "the RateGate's global gap");
        }

        [Test]
        public void ARaidWithNoPlans_NeverShowsADiamond()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            var walker = new Enemy { Id = 960, Kind = EnemyKind.Walker, Alive = true, R = 2.7f, H = 7f, X = 10f, Z = 10f }; raid.Enemies.Add(walker);
            tells.OnSim(Hit(walker, 0), raid); tells.Mobs.Tick(0.016f, raid);
            Assert.AreEqual(0, tells.Mobs.WeakHits); Assert.AreEqual(0, tells.Mobs.ActiveWeakMarks);
        }
    }
}
