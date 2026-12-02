using NUnit.Framework;
using R = SailOut.SoJuggernautRules;

namespace SailOut.Tests
{
    // U-1: the Juggernaut's rules in SailOut (design/gdd.md, The Juggernaut, the Uplink boss; tuning 1, solo). One rule per test.
    public class SoJuggernautRulesTests
    {
        [Test] public void HealthIs450AtTuning1() => Assert.AreEqual(450f, R.Health);

        [Test] public void PhasesChangeAtTwoThirdsAndOneThird()
        {
            Assert.AreEqual(0, R.Phase(450f, 450f));
            Assert.AreEqual(0, R.Phase(301f, 450f));
            Assert.AreEqual(1, R.Phase(300f, 450f));
            Assert.AreEqual(1, R.Phase(151f, 450f));
            Assert.AreEqual(2, R.Phase(150f, 450f));
        }

        [Test] public void ArmourTakes60PercentOutsideTheWindows() => Assert.AreEqual(60f, R.Damage(100f, false, false, false, false), 1e-4f);

        [Test] public void LightGunsDoHalfAgainstTheArmour() => Assert.AreEqual(30f, R.Damage(100f, true, false, false, false), 1e-4f);

        [Test] public void OpenCoreDoublesAndIgnoresArmour()
        {
            Assert.AreEqual(200f, R.Damage(100f, false, true, true, false), 1e-4f);
            Assert.AreEqual(200f, R.Damage(100f, true, true, true, false), 1e-4f);
            Assert.AreEqual(60f, R.Damage(100f, false, true, false, false), 1e-4f);   // a shut core is armour
        }

        [Test] public void ShieldStopsHitsIntoItsFront120Degrees()
        {
            Assert.IsTrue(R.InShield(0f)); Assert.IsTrue(R.InShield(59f)); Assert.IsTrue(R.InShield(-60f));
            Assert.IsFalse(R.InShield(61f)); Assert.IsFalse(R.InShield(180f));
            Assert.AreEqual(0f, R.Damage(100f, false, true, true, true));
        }

        [Test] public void EverySecondBlockIsARicochetBlock()
        {
            Assert.IsFalse(R.Ricochet(1)); Assert.IsTrue(R.Ricochet(2)); Assert.IsFalse(R.Ricochet(3)); Assert.IsTrue(R.Ricochet(4));
        }

        [Test] public void RicochetSpraysThreeBoltsSharingHalfTheShotUnderTheCap()
        {
            Assert.AreEqual(3, R.Bolts(0)); Assert.AreEqual(2, R.Bolts(22)); Assert.AreEqual(0, R.Bolts(24));
            Assert.AreEqual(6f * 0.5f, R.BoltDamage(6f) * R.RicochetSpray, 1e-4f);
        }

        [Test] public void SpeedWalksGallopsAndIsCapped()
        {
            Assert.AreEqual(6f, R.Speed(false, 10f, 20f), 1e-4f);
            Assert.AreEqual(8.1f, R.Speed(false, 31f, 20f), 1e-4f);
            Assert.AreEqual(7.5f, R.Speed(true, 10f, 20f), 1e-4f);
            Assert.AreEqual(8.4f, R.Speed(true, 31f, 20f), 1e-4f);
            Assert.AreEqual(5f, R.Speed(false, 31f, 5f), 1e-4f);   // never faster than the mech's own top speed
        }

        [Test] public void ShoulderCountClimbsNearDrainsTwiceAsFastAndHoldsWhileCoreOpen()
        {
            Assert.AreEqual(1.5f, R.Closeness(1f, 0.5f, true, false), 1e-4f);
            Assert.AreEqual(0f, R.Closeness(1f, 0.5f, false, false), 1e-4f);
            Assert.AreEqual(1f, R.Closeness(1f, 0.5f, false, true), 1e-4f);
        }

        [Test] public void ThrowAndHurlBurst26Within3And14Within7()
        {
            Assert.AreEqual(26f, R.Lob(2.9f)); Assert.AreEqual(14f, R.Lob(6.9f)); Assert.AreEqual(0f, R.Lob(7.1f));
        }

        [Test] public void GroundSmash24Within5AndAWaveOf12ToGroundedMechsTo14()
        {
            Assert.AreEqual(24f, R.Smash(4f, false)); Assert.AreEqual(12f, R.Smash(10f, true)); Assert.AreEqual(0f, R.Smash(10f, false)); Assert.AreEqual(0f, R.Smash(15f, true));
        }

        [Test] public void EnragedClocksRunFaster()
        {
            Assert.AreEqual(12f, R.BlockGap(false)); Assert.AreEqual(9f, R.BlockGap(true));
            Assert.AreEqual(7f, R.HurlGap(false)); Assert.AreEqual(5f, R.HurlGap(true));
            Assert.AreEqual(16f, R.CallGap(false)); Assert.AreEqual(11f, R.CallGap(true));
            Assert.AreEqual(6f, R.ShoulderGap(false)); Assert.AreEqual(4f, R.ShoulderGap(true));
            Assert.AreEqual(10f, R.SmashGap(0)); Assert.AreEqual(8f, R.SmashGap(1));
        }
    }
}
