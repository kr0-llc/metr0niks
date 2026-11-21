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
    // flash, the route's "?", the Crackdown strip's WIPED tag and the weak-point tick. View rules only: the tests hand the views sim state and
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
        public void TheWeakPointTest_MatchesThePlansExposedTypes()
        {
            var walkerOnly = RulesProfile.Default.With(q => q.WeakPoints = 1 << (int)Stops.Unit.Walker);
            Assert.IsTrue(MobFeel.Exposed(walkerOnly, new Enemy { Kind = EnemyKind.Walker }));
            Assert.IsFalse(MobFeel.Exposed(walkerOnly, new Enemy { Kind = EnemyKind.Walker, Elite = true }), "the Riot Captain is its own type");
            Assert.IsFalse(MobFeel.Exposed(walkerOnly, new Enemy { Kind = EnemyKind.Drone }));
            Assert.IsFalse(MobFeel.Exposed(RulesProfile.Default, new Enemy { Kind = EnemyKind.Walker }), "no Plans, no tick");
            Assert.IsFalse(MobFeel.Exposed(null, new Enemy { Kind = EnemyKind.Walker }));
        }

        [Test]
        public void TheWeakPointTick_IsShort_AndDoesNotGrowUnderReducedEffects()
        {
            Assert.AreEqual(0f, MobFeel.WeakTickAlpha(MobFeel.WeakTickTime, false)); Assert.AreEqual(1f, MobFeel.WeakTickAlpha(0f, false));
            Assert.LessOrEqual(MobFeel.WeakTickAlpha(0f, true), 0.6f);
            Assert.AreEqual(1.5f, MobFeel.WeakTickSize(1.5f, 0.2f, true));
            Assert.Greater(MobFeel.WeakTickSize(1.5f, 0.2f, false), 1.5f);
            Assert.AreEqual(MobFeel.WeakTickMin, MobFeel.WeakTickBase(0.2f)); Assert.AreEqual(MobFeel.WeakTickMax, MobFeel.WeakTickBase(40f));
        }

        [Test]
        public void TheWeakPointTick_IsTheBossWeakPointYellow_NotCrewPink()
        {
            var c = MobFeel.WeakTickColour;
            Assert.AreNotEqual(Brand.Pink, c);
            Assert.Greater(c.r, c.b, "yellow-white, warm"); Assert.Greater(c.g, c.b * 0.9f);
            Assert.AreEqual(Color.Lerp(HlHud.Hazard, Color.white, 0.35f), c, "derived from the HUD's WEAK POINT! colour so the two never drift");
        }

        static HlEvent Hit(Enemy e, int by) => new HlEvent { Type = HlEv.EnemyHit, A = e.Id, B = by, X = e.X, Y = e.Y, Z = e.Z, V = 5f };

        [Test]
        public void AHitOnAnExposedType_TicksOnce_AnUnexposedOneOrAStrayHitDoesNot_AndThePoolIsCapped()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false, rules: RulesProfile.Default.With(q => q.WeakPoints = 1 << (int)Stops.Unit.Walker));
            var walker = new Enemy { Id = 950, Kind = EnemyKind.Walker, Alive = true, R = 2.7f, H = 7f, X = 10f, Z = 10f };
            var drone = new Enemy { Id = 951, Kind = EnemyKind.Drone, Alive = true, R = 1f, H = 2f, X = 12f, Z = 10f };
            raid.Enemies.Add(walker); raid.Enemies.Add(drone);
            var mobs = tells.Mobs;
            tells.OnSim(Hit(walker, 0), raid); Assert.AreEqual(1, mobs.WeakTicks); Assert.AreEqual(1, mobs.ActiveWeakTicks);
            tells.OnSim(Hit(drone, 0), raid); tells.OnSim(Hit(walker, -1), raid);
            Assert.AreEqual(1, mobs.WeakTicks, "a drone is not exposed; a hit by no mech is not the pilot's");
            for (int i = 0; i < 12; i++) tells.OnSim(Hit(walker, 0), raid);
            Assert.LessOrEqual(mobs.ActiveWeakTicks, MobFeel.MaxWeakTicks);
            mobs.Tick(MobFeel.WeakTickTime + 0.01f, raid); Assert.AreEqual(0, mobs.ActiveWeakTicks, "every tick is gone in a third of a second");
        }

        [Test]
        public void ARaidWithNoPlans_NeverTicks()
        {
            go = new GameObject("tells"); var tells = go.AddComponent<GroundTells>(); tells.Init(null);
            var raid = new Raid(HlTune.Seed, 1, waves: false);
            var walker = new Enemy { Id = 960, Kind = EnemyKind.Walker, Alive = true, R = 2.7f, H = 7f, X = 10f, Z = 10f }; raid.Enemies.Add(walker);
            tells.OnSim(Hit(walker, 0), raid);
            Assert.AreEqual(0, tells.Mobs.WeakTicks);
        }
    }
}
