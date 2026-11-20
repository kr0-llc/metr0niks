using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Garage;
using Hardlight.Runtime.Ui;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Garage finish slice b (BOARD.md "Garage finish: plan"): the garage's feel layer and the animated bay. One rule per test.
    public class GarageFxTests
    {
        bool reducedBefore;
        [SetUp] public void Before() { reducedBefore = FeelSettings.Reduced; FeelSettings.Reduced = false; }
        [TearDown] public void After() { FeelSettings.Reduced = reducedBefore; }

        [Test]
        public void EachHook_FiresExactlyOneBeat()
        {
            var go = new GameObject("garage fx");
            try
            {
                var fx = go.AddComponent<GarageFx>();
                fx.OnFit(Slot.ArmR, "rail"); Assert.AreEqual(1, fx.Fired); Assert.AreEqual(GarageHook.Fit, fx.Last);
                fx.OnSelect(Slot.ArmR, "rail"); Assert.AreEqual(2, fx.Fired); Assert.AreEqual(GarageHook.Select, fx.Last);
                fx.OnShown(Slot.ArmR, true); Assert.AreEqual(3, fx.Fired); Assert.AreEqual(GarageHook.Preview, fx.Last);
                fx.OnTab(GarageScreen.Tab.Powers); Assert.AreEqual(4, fx.Fired); Assert.AreEqual(GarageHook.Tab, fx.Last);
                fx.OnShown(Slot.ArmR, false); Assert.AreEqual(4, fx.Fired, "the fitted set coming back is the fit's beat, not a second one");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ABuyRingsTheRegisterAndCountsTheScrap_AFitClampsWithSparks()
        {
            var buy = GarageCues.For(GarageHook.Buy); var fit = GarageCues.For(GarageHook.Fit);
            Assert.AreEqual(GarageSound.Register, buy.Sound); Assert.IsTrue(buy.CountDown); Assert.IsTrue(buy.Drawer); Assert.AreEqual(GarageSound.Clamp, buy.Then);
            Assert.AreEqual(GarageSound.Clamp, fit.Sound); Assert.AreEqual(GarageSound.Ratchet, fit.Then); Assert.Greater(fit.Sparks, 0); Assert.Greater(fit.Jolt, 0f);
            Assert.AreEqual(GarageSound.PreviewHum, GarageCues.For(GarageHook.Preview).Sound);
            Assert.AreEqual(GarageSound.None, GarageCues.For(GarageHook.Select).Sound, "the card's button already clicks");
        }

        [Test]
        public void TheBeatLandsInsideATenthOfASecond()
        {
            foreach (var h in new[] { GarageHook.Buy, GarageHook.Fit })
            {
                var b = GarageCues.For(h);
                Assert.AreNotEqual(GarageSound.None, b.Sound, h + ": a sound on the hook's own frame");
                Assert.Greater(b.Jolt, 0f, h + ": and the mech moves");
                Assert.Less(GarageMotion.JoltDown, 0.1f, "the mech drops inside 0.1 s");
                Assert.Less(GarageMotion.Jolt(0.03f, false), 0f, "it is already moving 30 ms in");
            }
        }

        [Test]
        public void OnFitAfterTheBankDropped_IsABuy()
        {
            Assert.AreEqual(GarageHook.Buy, GarageCues.FitKind(450, 258));
            Assert.AreEqual(GarageHook.Fit, GarageCues.FitKind(258, 258));
        }

        [Test]
        public void TheCountDownLandsExactlyOnTheNewBank()
        {
            int last = 450;
            for (float t = 0f; t < GarageCues.CountTime; t += 0.02f) { int v = GarageCues.CountShown(450, 258, t); Assert.LessOrEqual(v, last); last = v; }
            Assert.AreEqual(258, GarageCues.CountShown(450, 258, GarageCues.CountTime));
            Assert.AreEqual(258, GarageCues.CountShown(450, 258, 9f));
        }

        [Test]
        public void ReducedEffects_ZeroesEveryMotion()
        {
            for (float t = 0f; t < 20f; t += 0.13f)
            {
                Assert.AreEqual(1f, GarageMotion.Neon(t, 1.3f, true, true));
                Assert.AreEqual(0f, GarageMotion.Sway(1f, t, true));
                Assert.AreEqual(0f, GarageMotion.Jolt(t * 0.05f, true));
                Assert.AreEqual(0f, GarageMotion.Idle(t, true));
                Assert.AreEqual(0f, GarageMotion.IntroK(t * 0.1f, true));
            }
            Assert.AreEqual(0f, GarageMotion.Scroll(true));
            var b = GarageCues.Reduce(GarageCues.For(GarageHook.Buy), true);
            Assert.AreEqual(0, b.Sparks); Assert.AreEqual(0f, b.Jolt); Assert.AreEqual(GarageSound.Register, b.Sound, "the sound stays");
        }

        [Test]
        public void TheIntroEndsExactlyOnFrontPose()
        {
            GarageStage.FrontPose(Vector3.zero, 3f, Vector3.zero, out var pos, out var rot);
            float look = (GarageStage.FrontLook - GarageStage.FrontPos).magnitude;
            GarageMotion.IntroPose(pos, rot, look, GarageMotion.IntroTime, false, out var p, out var r, out float fov);
            Assert.AreEqual(pos, p); Assert.AreEqual(rot, r); Assert.AreEqual(0f, fov);
            GarageMotion.IntroPose(pos, rot, look, 0f, false, out var p0, out _, out float fov0);
            Assert.Greater(Vector3.Distance(p0, pos), GarageMotion.IntroPush * 0.9f, "it starts pulled back");
            Assert.Greater(fov0, 0f, "and wider");
            float prev = 1f;
            for (float t = 0f; t <= GarageMotion.IntroTime; t += 0.05f) { float k = GarageMotion.IntroK(t, false); Assert.LessOrEqual(k, prev); prev = k; }
        }

        [Test]
        public void ANeonStutter_NeverStrobes()
        {
            int dips = 0; bool was = false;
            for (float t = 0f; t < 8f; t += 0.01f)
            {
                float f = GarageMotion.Neon(t, 0f, true, false);
                Assert.GreaterOrEqual(f, 0.35f);
                bool dip = f < 0.5f; if (dip && !was) dips++; was = dip;
            }
            Assert.LessOrEqual(dips, 2, "two dips in the 8 s cycle at most");
        }

        [Test]
        public void AMutedRunPlaysTheGarageAtZero()
        {
            Assert.AreEqual(0f, GarageCues.Level(1f, 1f, true));
            Assert.Greater(GarageCues.Level(1f, 1f, false), 0f);
            Assert.AreEqual(0f, GarageCues.Level(1f, 0f, false), "the effects slider at 0");
        }

        [Test]
        public void EveryGarageSoundBuilds()
        {
            foreach (GarageSound s in System.Enum.GetValues(typeof(GarageSound)))
            {
                if (s == GarageSound.None) continue;
                var c = HlSynth.Garage(s);
                try { Assert.Greater(c.samples, 1000, s.ToString()); }
                finally { Object.DestroyImmediate(c); }
            }
        }

        [Test]
        public void TheWallTags_AreCrewWords_NoFilmLineNoUnloredName()
        {
            foreach (var t in GarageStage.WallTags)
            {
                var u = t.ToUpperInvariant();
                StringAssert.DoesNotContain("PLANET", u); StringAssert.DoesNotContain("NEO", u); StringAssert.DoesNotContain("SCRAPYARD", u);
            }
            CollectionAssert.Contains(GarageStage.WallTags, Brand.WordmarkCaps, "the brand, its 0 pink");
        }

        [Test]
        public void TheNamedCrewStandAtTheirStations_ClearOfTheMech()
        {
            var root = new GameObject("bay");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;   // GarageKit uses Destroy, which complains in edit mode
            try
            {
                var st = GarageStage.Build(root.transform);
                Assert.AreEqual("Spooky J", st.CrewMotion.At(GarageCrew.Work.Weld).Root.name);
                Assert.AreEqual("Dz33", st.CrewMotion.At(GarageCrew.Work.Rig).Root.name);
                Assert.AreEqual("Dao Mandela", st.CrewMotion.At(GarageCrew.Work.Counter).Root.name);
                foreach (var at in new[] { GarageStage.SpookyJAt, GarageStage.Dz33At, GarageStage.DaoAt })
                    Assert.Greater(new Vector2(at.x, at.z).magnitude, 8f, "out of the swaying mech's reach");
                Assert.IsNotNull(st.Ambient);
                Assert.Greater(st.Ambient.Moving, 20, "tubes, holo lines, vents, drips and the trolley all registered");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
