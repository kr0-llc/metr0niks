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
    // flash, the route's "?", the weak-point diamond (GDD-D153 (8) reworked), and the campaign Crackdown's drop pulse, deal warnings and report line (GDD-D154). View rules only: the tests hand the views sim state and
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

        // ---- GDD-D154: the campaign meter on the HUD strip, the drop pulse (GF-5) and the deal warnings (GF-6). WIPED and FLAGGED are gone.

        CrackdownMeter Strip()
        {
            go = new GameObject("hud", typeof(RectTransform));
            var scrap = new GameObject("scrap", typeof(RectTransform)); scrap.transform.SetParent(go.transform, false);
            return CrackdownMeter.Build((RectTransform)scrap.transform, 40f, null);
        }
        static Raid StartingAt(int pts) => new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.CrackStart = pts));

        [Test]
        public void TheStrip_HasATickPerTier_AndNoWipedOrFlaggedTag()
        {
            var meter = Strip();
            Assert.AreEqual(8, CrackdownStrip.TickCount);   // GDD-D158 has no top tier: the strip keeps 8 ticks until the juicer's pass (implementer compile fix)
            for (int i = 1; i <= 8; i++) Assert.IsNotNull(meter.Root.Find("Tier" + i), "tick " + i);
            Assert.IsNull(meter.Root.Find("Wiped")); Assert.IsNull(meter.Root.Find("Flagged"));
        }

        [Test]
        public void TheDropPulse_ComesOnlyAboveTierZero()
        {
            Assert.IsFalse(CrackdownStrip.DropPulse(0)); Assert.IsFalse(CrackdownStrip.DropPulse(HlTune.CrackFirst - 1));
            Assert.IsTrue(CrackdownStrip.DropPulse(HlTune.CrackFirst)); Assert.IsTrue(CrackdownStrip.DropPulse(2000));
        }

        [Test]
        public void ARaidStartingAtTierTwo_ShowsItAtTheDrop_WithOneSilentPulse_NoGlowNoFlash()
        {
            var meter = Strip();
            meter.Tick(StartingAt(1500), 0.05f, false);
            Assert.AreEqual(2, meter.TierShown, "the start tier reads at once, before the sim's first tick");
            Assert.AreEqual("CRACKDOWN · TIER 2", meter.LabelShown);
            Assert.IsTrue(meter.DropPulsing); Assert.Greater(meter.ScaleShown, 1f, "the pulse");
            Assert.IsFalse(meter.EdgeGlow.gameObject.activeSelf, "silent: no red edge glow");
            Assert.AreEqual(HlTune.CrackTierShare(1500), meter.FillShown, 1e-4f, "the bar is the way to the next tier, not the whole meter");
        }

        [Test]
        public void ARaidStartingAtTierZero_GetsNoDropPulse()
        {
            var meter = Strip();
            meter.Tick(StartingAt(0), 0.05f, false);
            Assert.AreEqual(0, meter.TierShown); Assert.IsFalse(meter.DropPulsing); Assert.AreEqual(1f, meter.ScaleShown, 1e-5f);
        }

        [Test]
        public void TheDropPulse_IsStillUnderReducedEffects()
        {
            var meter = Strip();
            meter.Tick(StartingAt(1500), 0.05f, true);
            Assert.AreEqual(2, meter.TierShown); Assert.AreEqual(1f, meter.ScaleShown, 1e-5f, "no scale under reduced effects");
            Assert.IsFalse(meter.EdgeGlow.gameObject.activeSelf);
        }

        [Test]
        public void TheCampaignLine_NamesTheTier_WithNoTop()
        {
            Assert.AreEqual("CRACKDOWN · TIER 0", CrackdownStrip.CampaignLine(0));
            Assert.AreEqual("CRACKDOWN · TIER 2", CrackdownStrip.CampaignLine(1550));
            Assert.AreEqual("CRACKDOWN · TIER 12", CrackdownStrip.CampaignLine(9050), "GDD-D158: no MAX");
        }

        [Test]
        public void ThePlansWarning_NamesBothTiers_ThePoints_AndThisOp()
        {
            Assert.AreEqual("WARNING: Crackdown TIER 2 -> TIER 4 (+1,250) for this op.", StopText.PlansWarning(1500));
            Assert.AreEqual("WARNING: Crackdown TIER 0 -> TIER 2 (+1,250) for this op.", StopText.PlansWarning(0));
            Assert.AreEqual("WARNING: Crackdown TIER 11 -> TIER 12 (+1,250) for this op.", StopText.PlansWarning(7800));
        }

        [Test]
        public void ThePlansWarning_HasNoTopTier()   // GDD-D158 (2)
        {
            Assert.AreEqual("WARNING: Crackdown TIER 12 -> TIER 14 (+1,250) for this op.", StopText.PlansWarning(9050));
            StringAssert.DoesNotContain("already", StopText.PlansWarning(9050));
        }

        [Test]
        public void TheExpungeLine_MirrorsIt_MovingOrStaying()
        {
            Assert.AreEqual("Crackdown TIER 4 -> TIER 3 (-1,000).", StopText.ExpungeWarning(2900));
            Assert.AreEqual("Crackdown stays TIER 0 (-1,000).", StopText.ExpungeWarning(200));
            Assert.AreEqual("Crackdown TIER 1 -> TIER 0 (-1,000).", StopText.ExpungeWarning(500));
            Assert.AreEqual(StopText.ExpungeNone, StopText.ExpungeWarning(0));
        }

        [Test]
        public void ThePlansCard_EndsOnTheWarning_InStateRed()
        {
            string card = StopText.PlansCard((int)Stops.Unit.Walker, 72, 2000);
            StringAssert.EndsWith(StopText.Red(StopText.PlansWarning(2000)), card);
            StringAssert.Contains("<color=#" + StopText.WarnHex + ">", card);
            Assert.AreEqual(StopText.WarnHex, ColorUtility.ToHtmlStringRGB(HlPalette.GovRed).ToLowerInvariant(), "the warning is the State's red");
        }

        [Test]
        public void TheConfirmLine_RepeatsTheWarning_AfterThePrice()
        {
            string line = StopText.ConfirmLine("STOLEN PLANS Walker", 72, StopText.PlansWarning(2000), true);
            StringAssert.StartsWith("PAY 72 SCRAP", line); StringAssert.Contains(StopText.PlansWarning(2000), line);
        }

        // ---- the report's Crackdown line (GDD-D154)

        [Test]
        public void TheReport_SaysPlusNCrackdown_AndTheTierMoveOnlyWhenItMoved()
        {
            Assert.AreEqual("+640 CRACKDOWN", ReportScreen.CrackGainLine(640)); Assert.AreEqual("+1,250 CRACKDOWN", ReportScreen.CrackGainLine(1250));
            Assert.AreEqual("TIER 5 -> TIER 6", ReportScreen.CrackTierLine(3800, 4440));
            Assert.AreEqual("TIER 4", ReportScreen.CrackTierLine(2600, 3000));
        }

        [Test]
        public void TheReportCount_RisesEvenlyToTheGain_AndIsWholeUnderReducedEffects()
        {
            Assert.AreEqual(0, ReportScreen.CrackShownAt(0f, 1f, 640, false), "waits for BANKED");
            Assert.AreEqual(640, ReportScreen.CrackShownAt(1f + ReportScreen.CrackCount, 1f, 640, false));
            int last = 0;
            for (float t = 0f; t < 3f; t += 0.02f) { int v = ReportScreen.CrackShownAt(t, 1f, 640, false); Assert.GreaterOrEqual(v, last); last = v; }
            Assert.AreEqual(640, ReportScreen.CrackShownAt(0f, 1f, 640, true), "reduced: no count");
        }

        [Test]
        public void TheReport_ShowsNoCrackdownLine_ForADevRaidOrNoGain()
        {
            Assert.IsTrue(ReportScreen.CrackLineShown(true, 1)); Assert.IsFalse(ReportScreen.CrackLineShown(false, 640)); Assert.IsFalse(ReportScreen.CrackLineShown(true, 0));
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
