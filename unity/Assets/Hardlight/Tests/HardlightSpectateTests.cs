using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Workstream G views: the spectate camera, the revived mech's view and the revive lines (GDD Co-op "Partner down and revive").
    // God and freeze are on so nothing the waves do moves the numbers; the partner is put down by hand. One rule per test.
    public class HardlightSpectateTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static Raid Pair(RulesProfile rules = null)
        {
            var r = new Raid(HlTune.Seed, 2, true, HlTune.Seed, null, null, 1, null, rules ?? RaidFixtures.ReviveOn);   // GDD-D152: the revive rule path, on
            r.Dev.God = true; r.Dev.Freeze = true;
            return r;
        }

        static void Down(Mech m) { m.Dead = true; m.Armor = 0; m.Ring = -1; }

        static List<HlEvent> Step(Raid r)
        {
            var f = new PilotInput[r.Mechs.Count];
            for (int i = 0; i < f.Length; i++)
            {
                var m = r.Mechs[i]; Raid.Forward(m.Aim, out float fx, out float fz);
                f[i] = PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0);
            }
            r.Step(f);
            var got = new List<HlEvent>(r.Events); r.Events.Clear();
            return got;
        }

        [Test]
        public void TheCameraFollowsMe_WhileMyMechStands()
        {
            Assert.AreEqual(1, Spectate.Target(Pair(), 1));
        }

        [Test]
        public void TheCameraFollowsMyPartner_WhileMyMechIsDown()
        {
            var r = Pair(); Down(r.Mechs[1]);
            Assert.AreEqual(0, Spectate.Target(r, 1));
        }

        [Test]
        public void TheCameraComesBackToMe_AfterRevived()
        {
            var r = Pair(); r.DevJumpWave(1); r.Queue.Clear(); r.ClearEnemies(); r.Events.Clear();
            Down(r.Mechs[1]); r.Mechs[0].Scrap = 100;
            Assert.AreEqual(0, Spectate.Target(r, 1), "watching while down");
            var evs = Step(r);
            Assert.IsTrue(evs.Exists(e => e.Type == HlEv.Revived), "revived at the clear");
            Assert.AreEqual(1, Spectate.Target(r, 1));
        }

        [Test]
        public void ASoloWreck_KeepsTheCameraOnItself()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1); Down(r.Mechs[0]);
            Assert.AreEqual(0, Spectate.Target(r, 0));
        }

        [Test]
        public void TheRevivedMechView_IsUprightAndAnimating()
        {
            var go = new GameObject("actors"); var bgo = new GameObject("breaker");
            try
            {
                var views = go.AddComponent<ActorViews>();
                var b = bgo.AddComponent<Hardlight.InkKit.Breaker>();
                views.Mechs.Add(new ActorViews.MechView { Breaker = b });
                views.OnEvent(new HlEvent { Type = HlEv.MechDead, A = 0 });
                b.enabled = false;                                           // what Render does every frame while the mech is dead
                Assert.AreEqual(70f, b.transform.eulerAngles.z, 0.01f, "knocked over");
                views.OnEvent(new HlEvent { Type = HlEv.Revived, A = 0, B = 1, X = 12, Y = 3, Z = -4, V = 40 });
                Assert.AreEqual(0f, Mathf.DeltaAngle(0f, b.transform.eulerAngles.z), 0.01f, "upright");
                Assert.IsTrue(b.enabled, "the Breaker animates again");
            }
            finally { Object.DestroyImmediate(bgo); Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheRevivedMechView_DoesNotSlideFromTheWreck()
        {
            var go = new GameObject("actors"); var bgo = new GameObject("breaker");
            try
            {
                var views = go.AddComponent<ActorViews>();
                var b = bgo.AddComponent<Hardlight.InkKit.Breaker>();
                views.Mechs.Add(new ActorViews.MechView { Breaker = b, Prev = new Vector3(90, 0, 90), Cur = new Vector3(12, 3, -4) });
                views.OnEvent(new HlEvent { Type = HlEv.Revived, A = 0, B = 1, X = 12, Y = 3, Z = -4, V = 40 });
                Assert.AreEqual(new Vector3(12, 3, -4), views.Mechs[0].Prev); Assert.AreEqual(new Vector3(12, 3, -4), views.Mechs[0].Cur);
            }
            finally { Object.DestroyImmediate(bgo); Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheShortLine_ForTheDownPilot_SaysWhenAndHowFar()
        {
            var e = new HlEvent { Type = HlEv.ReviveShort, A = 1, B = 0, X = 31, V = 44 };
            Assert.AreEqual("NOT ENOUGH SCRAP · REVIVE AT WAVE END: 44 SCRAP (HAS 31)", ReviveText.Short(e, 1, "Pilot 2", ReviveWhen.WaveEnd));
        }

        [Test]
        public void TheShortLine_ForTheRichestPilot_SaysWhatTheyHold()
        {
            var e = new HlEvent { Type = HlEv.ReviveShort, A = 1, B = 0, X = 31, V = 44 };
            Assert.AreEqual("dz STAYS DOWN · REVIVE NEEDS 44 SCRAP (YOU HAVE 31)", ReviveText.Short(e, 0, "dz", ReviveWhen.WaveEnd));
        }

        [Test]
        public void TheDownBanner_NamesWhomIWatchAndThePrice()
        {
            Assert.AreEqual("DOWN · WATCHING kr0 · REVIVE AT WAVE END: 44 SCRAP (HAS 31)", ReviveText.Banner("kr0", ReviveWhen.WaveEnd, 44, 31));
        }

        [Test]
        public void TheRevivedLine_TellsBothPilots()
        {
            var e = new HlEvent { Type = HlEv.Revived, A = 1, B = 0, V = 40 };
            Assert.AreEqual("BACK UP · kr0 PAID 40 SCRAP", ReviveText.Revived(e, 1, "dz", "kr0"));
            Assert.AreEqual("dz IS BACK UP · YOU PAID 40 SCRAP", ReviveText.Revived(e, 0, "dz", "kr0"));
        }

        // GDD-D152: no revive with the default rules: the banner and the card say only what is true.
        [Test]
        public void DefaultRules_NoRevive_TheBannerAndCardSaySo()
        {
            var r = Pair(RulesProfile.Default); r.DevJumpWave(1);
            Assert.AreEqual(ReviveWhen.Never, ReviveText.When(r), "never, even in wave 1");
            Assert.AreEqual(ReviveWhen.Splice, ReviveText.When(Pair()), "the rule path, on: an Uplink raid revives at its next splice (GDD-D228: no wave end)");
            Assert.AreEqual("DOWN · WATCHING kr0 · IF YOUR TEAM EXTRACTS, YOU GO WITH IT", ReviveText.Banner("kr0", ReviveWhen.Never, 40, 31));
            Assert.AreEqual("DOWN", ReviveText.Card(ReviveWhen.Never, 40, 31));
        }

        [TestCase(1, ExtractPhase.Waves, ReviveWhen.WaveEnd)]
        [TestCase(4, ExtractPhase.Waves, ReviveWhen.WaveEnd)]
        [TestCase(4, ExtractPhase.Approach, ReviveWhen.Never)]
        [TestCase(5, ExtractPhase.Charge, ReviveWhen.Never)]
        [TestCase(5, ExtractPhase.Choose, ReviveWhen.Never)]
        public void TheNextCheck_FollowsTheRaid(int wave, ExtractPhase phase, ReviveWhen want)
        {
            Assert.AreEqual(want, ReviveText.When(wave, 5, phase));
        }
    }
}
