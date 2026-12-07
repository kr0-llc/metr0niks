using Hardlight.Runtime.Droids;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // GDD-D278: the droids' feel map (DroidFeel). One rule per test.
    public class HardlightDroidFeelTests
    {
        [Test] public void AFix_PlaysTheRisePuff() => Assert.AreEqual(DroidBeat.Rise, DroidFeelMath.BeatFor(HlEv.DroidFixed));

        [Test] public void AUse_PlaysThePodPickup() => Assert.AreEqual(DroidBeat.Pickup, DroidFeelMath.BeatFor(HlEv.DroidUsed));

        [Test] public void ASteal_AndASpend_Fizzle()
        {
            Assert.AreEqual(DroidBeat.Fizzle, DroidFeelMath.BeatFor(HlEv.DroidStolen));
            Assert.AreEqual(DroidBeat.Fizzle, DroidFeelMath.BeatFor(HlEv.DroidSpent));
        }

        [Test] public void ARefusal_IsTheSoftWait() => Assert.AreEqual(DroidBeat.Wait, DroidFeelMath.BeatFor(HlEv.DroidRefused));

        [Test] public void OtherEvents_AreNotTheDroids()
        {
            Assert.AreEqual(DroidBeat.None, DroidFeelMath.BeatFor(HlEv.Repaired));   // the apply's cue is FeelCues', as for a pod
            Assert.AreEqual(DroidBeat.None, DroidFeelMath.BeatFor(HlEv.PodTaken));
        }

        [Test] public void ABrokenDroid_SparksIdle_AndWeldsWhileHeld()
        {
            Assert.AreEqual(SparkMode.Idle, DroidFeelMath.ModeOf(DroidState.Broken, false, 0f, false));
            Assert.AreEqual(SparkMode.Fix, DroidFeelMath.ModeOf(DroidState.Broken, true, 0f, false));
        }

        [Test] public void ABoundDroid_WorksOnlyOnceAtTheMech()
        {
            Assert.AreEqual(SparkMode.None, DroidFeelMath.ModeOf(DroidState.Bound, false, DroidView.FlyShare * 0.5f, false));
            Assert.AreEqual(SparkMode.Weld, DroidFeelMath.ModeOf(DroidState.Bound, false, DroidView.FlyShare, false));
            Assert.AreEqual(SparkMode.Hack, DroidFeelMath.ModeOf(DroidState.Bound, false, 1f, true));
        }

        [Test] public void WorkingAndSpentDroids_SpitNothing()
        {
            Assert.AreEqual(SparkMode.None, DroidFeelMath.ModeOf(DroidState.Working, false, 0f, false));
            Assert.AreEqual(SparkMode.None, DroidFeelMath.ModeOf(DroidState.Spent, false, 0f, false));
        }

        [Test] public void ReducedEffects_HalveTheSparks_NeverBelowOne()
        {
            Assert.AreEqual(DroidFeelMath.FizzleSparks / 2, DroidFeelMath.Count(DroidFeelMath.FizzleSparks, true));
            Assert.AreEqual(DroidFeelMath.FizzleSparks, DroidFeelMath.Count(DroidFeelMath.FizzleSparks, false));
            Assert.AreEqual(1, DroidFeelMath.Count(1, true));
        }

        [Test] public void SpitsAreCapped_AndIdleIsSlowerThanAWeld()
        {
            Assert.That(DroidFeelMath.MaxSpitsPerFrame, Is.InRange(1, 8));
            Assert.Greater(DroidFeelMath.Gap(SparkMode.Idle), DroidFeelMath.Gap(SparkMode.Fix));
        }

        [Test] public void Stagger_IsStableAndInRange()
        {
            for (int i = 0; i < 64; i++) { float s = DroidFeelMath.Stagger(i); Assert.That(s, Is.InRange(0f, 1f)); Assert.AreEqual(s, DroidFeelMath.Stagger(i)); }
        }
    }
}
