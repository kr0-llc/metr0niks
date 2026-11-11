using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Workstream A (fix pass): two snipers never fire on one tick (a double shot the player cannot read).
    public class HardlightSniperTests
    {
        static PilotInput Stand(Mech m)
        {
            Raid.Forward(m.Aim, out float fx, out float fz);
            return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, 0);
        }

        [Test]
        public void TheOpeningPhase_DiffersForNeighbouringIds_AndStaysInsideOneCycle()
        {
            for (int id = 1; id < 40; id++)
            {
                float a = Raid.SniperPhase(id), b = Raid.SniperPhase(id + 1);
                Assert.That(a, Is.InRange(0f, HlRoster.SniperEvery));
                Assert.That(System.Math.Abs(a - b), Is.GreaterThan(0.2f), "ids " + id + " and " + (id + 1));
            }
        }

        [Test]
        public void TwoWaveSnipers_GetDifferentOpeningCooldowns()
        {
            var r = new Raid(HlTune.Seed, 1, false);
            r.Spawn(3); r.Spawn(3);
            Assert.AreEqual(2, r.Enemies.Count);
            Assert.That(System.Math.Abs(r.Enemies[0].Cd - r.Enemies[1].Cd), Is.GreaterThan(0.2f));
        }

        [Test]
        public void TwoSnipersAlive_NeverFireOnTheSameTick_Over600Ticks()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            r.Spawn(3); r.Spawn(3);
            Assert.AreEqual(2, r.Enemies.Count, "both snipers spawned");
            m.Armor = m.MaxArmor = 1e6f;                                    // survive the run; only the timing is read
            for (int t = 0; t < 600; t++)
            {
                r.Events.Clear();
                r.Step(new[] { Stand(m) });
                int shots = 0; foreach (var e in r.Events) if (e.Type == HlEv.SniperShot) shots++;
                Assert.LessOrEqual(shots, 1, "tick " + t + " fired " + shots + " sniper shots");
            }
        }
    }
}
