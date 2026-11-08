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
    }
}
