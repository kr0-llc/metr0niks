using Hardlight.Runtime.Droids;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // GDD-D278: the field repair droids' plain view (Runtime/Droids). The tag's words per state, the pod colours, the plain orb without the baked
    // kit and the kit when it is baked (Hardlight > Build > Bake Droid Kit, needs `npm run packs:link`; Ignore where it was never baked).
    public class HardlightDroidViewTests
    {
        static Raid New(int players = 1) { var r = Quiet(players); r.Step(null); return r; }
        static Droid Spawn(Raid r, PodType t, bool broken) { var m = r.Mechs[0]; return r.DevSpawnDroid(t, broken, m.X + 3f, m.Z, m.Y); }
        static PilotInput[] In(Raid r, bool use) { var a = new PilotInput[r.Mechs.Count]; for (int i = 0; i < a.Length; i++) a[i] = Idle(r.Mechs[i]); if (use) a[0] = a[0].WithUse(true); return a; }

        [SetUp] public void FreshKit() => DroidKit.Reset();
        [TearDown] public void ForgetTheKit() => DroidKit.Reset();

        [Test]
        public void TheTagSaysWhatItGives_InThePodsWords()
        {
            var rules = RulesProfile.Default;
            Assert.AreEqual("FIELD REPAIR +40%", DroidTag.Kind(PodType.Repair, rules));
            Assert.AreEqual("OVERCLOCK 15 S", DroidTag.Kind(PodType.Overclock, rules));
        }

        [Test]
        public void RepairIsGreen_OverclockIsOrange_AsThePods()
        {
            Assert.AreEqual(HlPodFx.RepairGreen, DroidTag.Colour(PodType.Repair));
            Assert.AreEqual(HlPodFx.ClockOrange, DroidTag.Colour(PodType.Overclock));
        }

        [Test]
        public void TheStateLine_FollowsTheDroid()
        {
            var r = New(); var m = r.Mechs[0]; var d = Spawn(r, PodType.Repair, true);
            Assert.AreEqual(DroidTag.Broken, DroidTag.State(r, d, m));
            Assert.AreEqual(DroidTag.FixPrompt, DroidTag.Prompt(r, d, m), "in reach: the key prompt");
            r.Step(In(r, true));
            Assert.AreEqual(DroidTag.Fixing, DroidTag.State(r, d, m), "held");
            r.Step(In(r, false));
            StringAssert.StartsWith(DroidTag.Broken + " · ", DroidTag.State(r, d, m), "let go: the kept progress");
            r.DevFixDroids();
            for (int t = 0; t < 70; t++) r.Step(In(r, false));
            Assert.AreEqual(DroidTag.ArmourFull, DroidTag.State(r, d, m), "a repair droid at full armour");
            Assert.IsNull(DroidTag.Prompt(r, d, m), "no prompt: it waits");
            m.Armor = m.MaxArmor - 30f; r.Step(In(r, false));   // the sim's pick is taken once a tick
            Assert.AreEqual(DroidTag.Ready, DroidTag.State(r, d, m));
            Assert.AreEqual(DroidTag.UsePrompt, DroidTag.Prompt(r, d, m));
            for (int t = 0; t < 15; t++) r.Step(In(r, true));
            Assert.AreEqual(DroidTag.Working, DroidTag.State(r, d, m));
            for (int t = 0; t < 61; t++) r.Step(In(r, false));
            Assert.IsNull(DroidTag.State(r, d, m), "spent: no tag");
        }

        [Test]
        public void ThePrompt_CarriesThePilotsOwnUseKey()
        {
            Assert.AreEqual("HOLD E · FIX DROID", DroidTag.Keyed(DroidTag.FixPrompt, "E"));
            Assert.AreEqual("HOLD F · FIX DROID", DroidTag.Keyed(DroidTag.FixPrompt, "F"));
            Assert.AreEqual("F · USE DROID", DroidTag.Keyed(DroidTag.UsePrompt, "F"));
            Assert.IsNull(DroidTag.Keyed(null, "F"));
        }

        [Test]
        public void TheHoldRing_ShowsOnABrokenDroid_WhilePickedOrHeld()
        {
            var r = New(); var m = r.Mechs[0]; var d = Spawn(r, PodType.Repair, true);
            Assert.IsTrue(DroidTag.RingShown(d, DroidTag.Prompt(r, d, m) != null), "the pilot's pick");
            Assert.IsFalse(DroidTag.RingShown(d, false), "neither picked nor held");
            r.Step(In(r, true));
            Assert.IsTrue(DroidTag.RingShown(d, false), "held");
            r.DevFixDroids();
            Assert.IsFalse(DroidTag.RingShown(d, true), "fixed: no ring");
        }

        [Test]
        public void TheTag_ReadsFrom60m_AndItsStateFrom20m()
        {
            Assert.AreEqual(1f, DroidTag.Fade(20f), 1e-4f); Assert.AreEqual(0f, DroidTag.Fade(60f), 1e-4f);
            Assert.IsTrue(DroidTag.ShowsState(20f)); Assert.IsFalse(DroidTag.ShowsState(21f));
        }

        [Test]
        public void WithoutTheBakedKit_TheDroidIsAPlainOrb_AndTheMissingKitIsLoggedOnce()
        {
            if (DroidKit.Baked) Assert.Ignore("the droid kit is baked here (the plain fallback is for machines without the pack)");
            var root = new GameObject("droid test");
            try
            {
                LogAssert.Expect(LogType.Warning, DroidKit.MissingLine);
                var a = DroidKit.Make(PodType.Repair, root.transform, out bool plainA);
                var b = DroidKit.Make(PodType.Overclock, root.transform, out bool plainB);
                Assert.IsTrue(plainA && plainB);
                Assert.IsNotNull(a.transform.Find("lens ring")); Assert.IsNotNull(b.transform.Find("lens"));
                Assert.IsTrue(DroidKit.Logged);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void WhenBaked_TheKitLoads_WithItsClips()
        {
            if (!DroidKit.Baked) Assert.Ignore("the droid kit is not baked here: npm run packs:link, then Hardlight > Build > Bake Droid Kit");
            var root = new GameObject("droid test");
            try
            {
                var go = DroidKit.Make(PodType.Repair, root.transform, out bool plain);
                Assert.IsFalse(plain);
                var anim = go.GetComponentInChildren<Animator>();
                Assert.IsNotNull(anim, "an Animator"); Assert.IsNotNull(anim.runtimeAnimatorController, "its controller");
                foreach (var c in DroidKit.Clips) Assert.IsTrue(anim.HasState(0, Animator.StringToHash(c)), "state " + c);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TheView_MakesOneBodyADroid_AndPlacesThem()
        {
            var r = New(); var d = Spawn(r, PodType.Overclock, true);
            var go = new GameObject("droid view");
            try
            {
                if (!DroidKit.Baked) LogAssert.Expect(LogType.Warning, DroidKit.MissingLine);
                var v = go.AddComponent<DroidView>();
                v.Tick(r, null, 0, 0f);
                Assert.AreEqual(r.Droids.Count, v.Count);
                Assert.Less(v.BodyAt(d.Index).y, d.Floor + 1.5f, "broken: on the floor");
                r.DevFixDroids(); for (int t = 0; t < 70; t++) r.Step(In(r, false));
                v.Tick(r, null, 0, 0f);
                Assert.Greater(v.BodyAt(d.Index).y, d.Floor + DroidTune.Hover - DroidView.Wander - 0.1f, "working: it hovers");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
