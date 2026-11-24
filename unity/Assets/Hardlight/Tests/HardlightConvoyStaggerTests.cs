using System.Collections.Generic;
using System.Linq;
using Hardlight.Sim;
using NUnit.Framework;
using static Hardlight.Tests.ConvoyFixtures;

namespace Hardlight.Tests
{
    // GDD-D195 (11), Proposed (measurement only, MissionTune.SoloAct3Stagger, default off): from checkpoint 2 on, a solo pilot's leg set pieces land at
    // least the stagger apart (the hands-on playtest 2026-11-24: an ambush, the heavy ambush and a door drop landed within 20 s). One rule per test.
    public class HardlightConvoyStaggerTests
    {
        static List<float> PieceTimes(int players, float stagger)
        {
            var r = new Raid(RaidSpec.Convoy(2).With(s => s.Tune = MissionTune.Default.With(t => t.SoloAct3Stagger = stagger)), 4, players, true, 4);
            foreach (var m in r.Mechs) m.Armor = m.MaxArmor = 1e6f;
            r.DevConvoyTo(4); r.DevConvoyLeave(); r.Act = 3;   // act 3 starts at checkpoint 2's clear in play; DevConvoyLeave skips the clear, so set it as play would
            r.Enemies.Clear(); r.Garrisons.Clear(); r.Calm = 0f;
            var times = new List<float>(); float last = -1f;
            for (int t = 0; t < 60 * 150 && r.State == RaidState.Playing && r.CurStop < 0; t++)
            {
                foreach (var m in r.Mechs) { m.X = r.Truck.X - 8f * r.Truck.Dx; m.Z = r.Truck.Z - 8f * r.Truck.Dz; m.Y = r.FloorAt(m.X, m.Z, 3f, r.Truck.Y + 4f); }
                r.Truck.Armor = 1e6f; int before = r.Enemies.Count;
                r.Step(r.Mechs.Select(m => RaidFixtures.Idle(m)).ToArray());
                bool piece = r.Events.Any(e => e.Type == HlEv.AmbushDrop) || r.Enemies.Count >= before + 2;   // a set ambush, the heavy ambush or a drop (two or more bodies in one tick)
                if (piece && r.Clock - last > 1f) { times.Add(r.Clock); last = r.Clock; }
                r.Events.Clear(); r.Enemies.Clear();
            }
            return times;
        }

        [Test]
        public void WithTheStagger_ASoloPilotsAct3PiecesLandThirtySecondsApart()
        {
            var t = PieceTimes(1, 30f);
            Assert.GreaterOrEqual(t.Count, 2, "pieces land on the leg: " + string.Join(", ", t));
            for (int i = 1; i < t.Count; i++) Assert.GreaterOrEqual(t[i] - t[i - 1], 29.9f, "pieces at " + string.Join(", ", t.Select(x => x.ToString("0.0"))));
        }

        [Test]
        public void TheStaggerIsThirtySecondsByDefault() { Assert.AreEqual(30f, MissionTune.Default.SoloAct3Stagger); }   // GDD-D195 (11), Accepted

        [Test]
        public void ATeam_KeepsTheOpening_NoStagger()   // two pilots: pieces may land together (today's opening)
        {
            var t = PieceTimes(2, 30f);
            bool close = false; for (int i = 1; i < t.Count; i++) if (t[i] - t[i - 1] < 29f) close = true;
            Assert.IsTrue(close, "a team's pieces are not spread: " + string.Join(", ", t.Select(x => x.ToString("0.0"))));
        }
    }
}
