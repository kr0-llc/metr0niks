using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Workstream D, juicer part (GDD-D101): the extraction point's sounds. The beacon lighting, the hold, the activation thud into the
    // boss sting, the charge drone rising with the percent, its stutter while nobody holds the zone, the 100% chord. One rule per test.
    public class HardlightExtractFeelTests
    {
        // GDD-D265: these tests pin the charge and the Extract prompt; the quiet Uplink ending has its own class (HardlightUplinkEndTests).
        [SetUp] public void OldUplinkEnd() => Raid.QuietUplinkEnd = false;
        [TearDown] public void QuietUplinkEndBack() => Raid.QuietUplinkEnd = true;

        static HlEvent Ev(HlEv t, int a = 0, int b = 0, float v = 0) => new HlEvent { Type = t, A = a, B = b, V = v };

        [Test]
        public void ThePointLighting_PlaysTheBeaconCall()
        {
            Assert.AreEqual(Sfx.BeaconUp, FeelCues.For(Ev(HlEv.ExtractOpen)).Sound);
        }

        [Test]
        public void TheActivation_IsAThudWithShakeAndPunch()
        {
            var c = FeelCues.For(Ev(HlEv.Activated));
            Assert.AreEqual(Sfx.ActivateThud, c.Sound);
            Assert.Greater(c.Trauma, 0.3f); Assert.Less(c.Punch, 0f);
        }

        [Test]
        public void TheActivation_IsQuieterOnTheCameraThanADeadMech()
        {
            Assert.Less(FeelCues.For(Ev(HlEv.Activated)).Trauma, FeelCues.For(Ev(HlEv.MechDead)).Trauma);
        }

        [Test]
        public void TheChargeStarting_PlaysTheChargeUp()
        {
            Assert.AreEqual(Sfx.ChargeUp, FeelCues.For(Ev(HlEv.ChargeStart)).Sound);
        }

        [Test]
        public void TheFullCharge_PlaysTheChord()
        {
            var c = FeelCues.For(Ev(HlEv.ChargeDone));
            Assert.AreEqual(Sfx.ChargeChord, c.Sound); Assert.Greater(c.Flash, 0f);
        }

        [Test]
        public void TheChargeTick_HasNoOneShot_TheDroneCarriesIt()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.ChargeTick, 1, 1, 40f)).Sound);
        }

        [Test]
        public void StandingStill_HasNoSound()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.Still, 0, 1)).Sound);
        }

        [Test]
        public void AHoldTick_IsQuiet_AndClimbsWithTheHold()
        {
            var a = FeelCues.For(Ev(HlEv.ActivateHold, 0, 1, 0.1f)); var b = FeelCues.For(Ev(HlEv.ActivateHold, 0, 1, 0.9f));
            Assert.AreEqual(Sfx.HoldTick, a.Sound); Assert.Less(a.Volume, 0.5f);
            Assert.Greater(b.Pitch, a.Pitch);
        }

        [Test]
        public void ALetGo_PlaysTheLostNote()
        {
            Assert.AreEqual(Sfx.HoldLost, FeelCues.For(Ev(HlEv.ActivateHold, 0, 0, 0.6f)).Sound);
        }

        [Test]
        public void APartnersHold_IsSilentOnMyMachine()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(Ev(HlEv.ActivateHold, 1, 1, 0.5f), 0).Sound);
            Assert.AreEqual(Sfx.HoldTick, FeelCues.For(Ev(HlEv.ActivateHold, 0, 1, 0.5f), 0).Sound);
        }

        [Test]
        public void TheDronePitch_RisesWithThePercent()
        {
            float last = 0f;
            for (int p = 0; p <= 100; p += 10) { float k = ExtractFeel.DronePitch(p); Assert.Greater(k, last); last = k; }
            Assert.AreEqual(ExtractFeel.DroneLo, ExtractFeel.DronePitch(0f), 1e-5f);
            Assert.AreEqual(ExtractFeel.DroneHi, ExtractFeel.DronePitch(100f), 1e-5f);
        }

        [Test]
        public void TheDrone_RunsFull_WhileSomeoneHoldsTheZone()
        {
            for (float t = 0; t < 1f; t += 0.01f) Assert.AreEqual(1f, ExtractFeel.DroneGain(t, false));
        }

        [Test]
        public void TheDrone_Stutters_WhilePaused()
        {
            float lo = 9, hi = 0;
            for (float t = 0; t < 1f; t += 0.005f) { float g = ExtractFeel.DroneGain(t, true); lo = System.Math.Min(lo, g); hi = System.Math.Max(hi, g); }
            Assert.AreEqual(ExtractFeel.StutterLow, lo, 1e-5f); Assert.Greater(hi, lo + 0.3f); Assert.Less(hi, 1f);
        }

        [Test]
        public void TheStutterOnset_PlaysOncePerPause()
        {
            var v = new ChargeVoice();
            Assert.IsFalse(v.Note(Ev(HlEv.ChargeStart)));
            Assert.IsFalse(v.Note(Ev(HlEv.ChargeTick, 2, 2, 10f)));
            Assert.IsTrue(v.Note(Ev(HlEv.ChargeTick, 2, 0, 12f)), "the zone emptied");
            Assert.IsFalse(v.Note(Ev(HlEv.ChargeTick, 2, 0, 12f)), "still the same pause");
            Assert.IsFalse(v.Note(Ev(HlEv.ChargeTick, 2, 1, 12f)));
            Assert.IsTrue(v.Note(Ev(HlEv.ChargeTick, 2, 0, 20f)), "a new pause");
        }

        [Test]
        public void TheDroneLoop_IsTwoSecondsAndStartsWhereItEnds()
        {
            var clip = HlSynth.Build(Sfx.ChargeDrone);
            Assert.AreEqual(2f, clip.length, 0.01f);
            var d = new float[clip.samples]; clip.GetData(d, 0);
            Assert.Less(System.Math.Abs(d[0] - d[d.Length - 1]), 0.05f, "no click at the loop point");
            UnityEngine.Object.DestroyImmediate(clip);
        }

        [Test]
        public void TheNewSounds_AreAppendedAfterTheTipChime()
        {
            Assert.Greater((int)Sfx.BeaconUp, (int)Sfx.TipChime);
            Assert.AreEqual((int)Sfx.TipChime + 8, (int)Sfx.ChargeChord);
        }
    }
}
