using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using static Hardlight.Tests.RaidFixtures;

namespace Hardlight.Tests
{
    // GDD-D190: Bulwarks are off in every mission; the code, the dev spawn and the Lab keep it.
    public class HardlightBulwarkOffTests
    {
        [Test]
        public void TheSwitchShipsOff()
        {
            Assert.IsFalse(HlRoster.BulwarksOn);
        }

        [Test]
        public void NoUplinkWaveQueuesABulwark_OverSeeds()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var r = new Raid(HlTune.Seed + seed, 1, true, HlTune.Seed + seed, null, null, 5);
                r.Dev.God = true;
                for (int w = 1; w <= r.Rules.Waves.Length; w++)
                {
                    r.DevJumpWave(w);
                    Assert.IsFalse(r.Queue.Contains(5) || r.Held.Contains(5), $"seed {seed} wave {w}: queue code 5 is the Bulwark");
                    Assert.IsFalse(r.Enemies.Exists(e => e.Kind == EnemyKind.Bulwark), $"seed {seed} wave {w}");
                }
            }
        }

        [Test]
        public void TheBestiary_CountsSix_UntilOneIsFiled()
        {
            Assert.AreEqual(6, Collection.MonsterTotal(0));
            Assert.AreEqual(7, Collection.MonsterTotal(1 << Collection.Bulwark), "a filed Bulwark is kept");
            Assert.IsFalse(Collection.MonsterShown(Collection.Bulwark, 0));
            Assert.IsTrue(Collection.MonsterShown(Collection.Bulwark, 1 << Collection.Bulwark));
        }
    }
}
