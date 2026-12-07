using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Event-coverage audit, second pass, 2026-12-07: the surge slam, the spear's throw, the dropped block and the locked segment are no longer silent. One rule per test.
    public class HardlightAuditCueTests
    {
        [Test] public void ASurgeSlamThatLanded_ThumpsWithADustRingAndShake()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.SurgeSlam, B = 2, V = 8f });
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.AreEqual(Burst.DustRing, c.Burst); Assert.Greater(c.Trauma, 0f); Assert.IsTrue(c.World);
        }

        [Test] public void ACancelledSurge_IsSilent()
        {
            Assert.AreEqual(Sfx.None, FeelCues.For(new HlEvent { Type = HlEv.SurgeSlam, B = -1 }).Sound);
        }

        [Test] public void TheSpearThrow_IsAQuietWorldWhoosh()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.SpearThrow });
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.IsTrue(c.World); Assert.AreEqual(0f, c.Trauma);
        }

        [Test] public void ABlockKnockedDownByAPerfect_OutweighsOneThatRanOut()
        {
            var hit = FeelCues.For(new HlEvent { Type = HlEv.BossBlockDrop, B = 0 }); var spent = FeelCues.For(new HlEvent { Type = HlEv.BossBlockDrop, B = -1 });
            Assert.Greater(hit.Volume, spent.Volume); Assert.Greater(hit.Trauma, spent.Trauma); Assert.AreNotEqual(Sfx.None, spent.Sound);
        }

        [Test] public void ALockedSegment_ChimesHigherEachSegmentAndIsRateLimited()
        {
            var a = FeelCues.For(new HlEvent { Type = HlEv.LibSegment, A = 1 }); var b = FeelCues.For(new HlEvent { Type = HlEv.LibSegment, A = 4 });
            Assert.AreNotEqual(Sfx.None, a.Sound); Assert.Greater(b.Pitch, a.Pitch); Assert.Greater(a.Gap, 0f); Assert.AreEqual(0f, a.Trauma);
        }

        [Test] public void TheNewCues_PlayAtTheirOwnPoint()
        {
            foreach (var t in new[] { HlEv.SurgeSlam, HlEv.SpearThrow, HlEv.BossBlockDrop, HlEv.LibSegment })
                Assert.AreEqual(new UnityEngine.Vector3(5f, 1f, 9f), HlFeel.Where(new HlEvent { Type = t, A = 0, X = 5f, Y = 1f, Z = 9f }, null), t.ToString());
        }
    }
}
