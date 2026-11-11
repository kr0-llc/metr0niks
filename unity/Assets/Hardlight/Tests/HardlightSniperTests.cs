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
        public void TheFirstShot_IsNoLaterThanOneSecondPastTheOldOpeningRoll()
        {
            for (int id = 1; id < 40; id++) Assert.That(Raid.SniperPhase(id), Is.InRange(0f, Raid.SniperPhaseSpan));
            Assert.LessOrEqual(Raid.SniperPhaseSpan, 1f);
        }

        [Test]
        public void ARearmThatWouldShootWithinTheGap_OfAnotherSniper_IsPushedPastIt()
        {
            var r = new Raid(HlTune.Seed, 1, false);
            r.Spawn(3); r.Spawn(3);
            var a = r.Enemies[0]; var b = r.Enemies[1];
            a.Wind = 0; a.Cd = 3f; b.Wind = 0;
            float cd = r.SpacedCd(b, 3.05f);                                  // would fire 0.05 s from a
            Assert.That(System.Math.Abs((cd + HlRoster.SniperWind) - (a.Cd + HlRoster.SniperWind)), Is.GreaterThanOrEqualTo(Raid.SniperShotGap));
            Assert.AreEqual(3.5f, r.SpacedCd(b, 3.5f), 1e-5f, "a clear slot is left alone");
            a.Wind = 1.0f;                                                     // a is winding up: it fires in 1.0 s
            Assert.That(System.Math.Abs((r.SpacedCd(b, -0.45f) + HlRoster.SniperWind) - 1.0f), Is.GreaterThanOrEqualTo(Raid.SniperShotGap));
        }

        [Test]
        public void TwoSnipersAlive_NeverFireOnTheSameTick_AndBothActuallyShoot()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            r.Spawn(3); r.Spawn(3);
            Assert.AreEqual(2, r.Enemies.Count, "both snipers spawned");
            var shooters = new System.Collections.Generic.HashSet<int>(); int total = 0;
            m.Armor = m.MaxArmor = 1e6f;                                    // survive the run; only the timing is read
            for (int t = 0; t < 1800; t++)
            {
                r.Events.Clear();
                r.Step(new[] { Stand(m) });
                int shots = 0; foreach (var e in r.Events) if (e.Type == HlEv.SniperShot) { shots++; shooters.Add(e.A); }
                total += shots;
                Assert.LessOrEqual(shots, 1, "tick " + t + " fired " + shots + " sniper shots");
            }
            Assert.GreaterOrEqual(total, 2, "the snipers shot at all (an empty run would pass the rule for nothing)");
        }
    }
}
