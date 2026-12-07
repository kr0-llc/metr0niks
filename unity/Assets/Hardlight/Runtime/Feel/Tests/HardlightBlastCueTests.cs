using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Event-coverage audit 2026-12-07: the buster blast, the Juggernaut's block, the grown zone and the trickle step are no longer silent. One rule per test.
    public class HardlightBlastCueTests
    {
        static HlEvent Buster(Grade g) => new HlEvent { Type = HlEv.BusterBlast, G = g, V = 6f };

        [Test] public void APerfectBuster_IsLoudWithHitStopPunchAndFlash()
        {
            var c = FeelCues.For(Buster(Grade.Perfect));
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.AreNotEqual(Burst.None, c.Burst);
            Assert.Greater(c.HitStop, 0f); Assert.Less(c.Punch, 0f); Assert.Greater(c.Flash, 0f); Assert.IsTrue(c.World);
        }

        [Test] public void APerfectBuster_OutweighsAGoodAndAMiss()
        {
            var p = FeelCues.For(Buster(Grade.Perfect)); var g = FeelCues.For(Buster(Grade.Good)); var m = FeelCues.For(Buster(Grade.Miss));
            Assert.Greater(p.Trauma, g.Trauma); Assert.Greater(g.Trauma, m.Trauma);
            Assert.Greater(p.Count, m.Count); Assert.GreaterOrEqual(p.Volume, m.Volume);
        }

        [Test] public void AMissedBuster_StillBangs()
        {
            var m = FeelCues.For(Buster(Grade.Miss));
            Assert.AreNotEqual(Sfx.None, m.Sound); Assert.Greater(m.Volume, 0.5f); Assert.AreNotEqual(Burst.None, m.Burst);
        }

        [Test] public void APartnersBuster_IsStillHeardAtItsWorldPoint()
        {
            var e = Buster(Grade.Perfect); e.A = 1;
            var c = FeelCues.For(e, 0);
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.IsTrue(c.World); Assert.AreEqual(0f, c.Trauma); Assert.AreEqual(0f, c.HitStop);
        }

        [Test] public void ARicochetBlockTell_IsLouderAndLowerThanAPlainOne()
        {
            var plain = FeelCues.For(new HlEvent { Type = HlEv.BossBlockTell, B = 0 }); var rico = FeelCues.For(new HlEvent { Type = HlEv.BossBlockTell, B = 1 });
            Assert.AreNotEqual(Sfx.None, plain.Sound); Assert.Greater(rico.Volume, plain.Volume); Assert.Less(rico.Pitch, plain.Pitch);
            Assert.IsTrue(plain.World && rico.World);
        }

        [Test] public void TheBlockLocking_IsAClangWithALittleShake()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.BossBlockUp, B = 0 });
            Assert.AreEqual(Sfx.Clang, c.Sound); Assert.Greater(c.Trauma, 0f); Assert.Less(c.Trauma, 0.2f); Assert.IsTrue(c.World);
        }

        [Test] public void TheGrownZone_ThumpsWithADustRing()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.ZoneGrown, V = 30f });
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.AreEqual(Burst.DustRing, c.Burst); Assert.Greater(c.Trauma, 0f); Assert.IsTrue(c.World);
        }

        [Test] public void ATrickleStep_IsAQuietRateLimitedTick()
        {
            var c = FeelCues.For(new HlEvent { Type = HlEv.TrickleStep, A = 1, B = 1 });
            Assert.AreNotEqual(Sfx.None, c.Sound); Assert.Less(c.Volume, 0.2f); Assert.Greater(c.Gap, 0f); Assert.AreEqual(0f, c.Trauma);
        }
    
        // the effects play at the event's own point, not at the pilot's feet (Where's default for a pilot's event)
        [Test] public void TheBlastBlockAndZone_PlayAtTheirOwnPoint()
        {
            foreach (var t in new[] { HlEv.BusterBlast, HlEv.BossBlockTell, HlEv.BossBlockUp, HlEv.ZoneGrown })
                Assert.AreEqual(new UnityEngine.Vector3(40f, 2f, 70f), HlFeel.Where(new HlEvent { Type = t, A = 0, X = 40f, Y = 2f, Z = 70f, X2 = 1f, Z2 = 1f }, null), t.ToString());
        }

        [Test] public void TheBusterMuzzle_IsAHeavyWorldReport()
        {
            var c = BlastCues.Muzzle; Assert.AreNotEqual(Sfx.None, c.Sound); Assert.IsTrue(c.World); Assert.Less(c.Pitch, 1f);
        }
}
}
