using Hardlight.Sim;
using NUnit.Framework;
using Metr0niks.Core;

namespace Hardlight.Tests
{
    // Characterization hashes (TDD-D26): scripted runs recorded before the shared-core move. A refactor that changes
    // a rule or the order of an operation changes the hash. Update a constant only with a gameplay change that says so.
    public class HardlightGoldenHashTests
    {
        const ulong Level1Solo = 2365176554984259573UL, Level3Pair = 4409061988355065450UL;

        static ulong Play(Raid r, int ticks)
        {
            var pilots = new HlAutopilot[r.Mechs.Count];
            for (int i = 0; i < pilots.Length; i++) pilots[i] = new HlAutopilot(i);
            var inp = new PilotInput[pilots.Length];
            for (int t = 0; t < ticks; t++)
            {
                for (int i = 0; i < pilots.Length; i++) inp[i] = pilots[i].Next(r);
                r.Step(inp); r.Events.Clear();
            }
            return r.StateHash();
        }

        static Loadout Fit(params string[] ids)
        {
            var l = Loadout.Starter();
            foreach (var id in ids) l.Fitted[(int)Parts.Get(id).Slot] = id;
            return l;
        }

        [Test]
        public void Level1SoloRunKeepsItsStateHash()
        {
            Assert.AreEqual(Level1Solo, Play(new Raid(77, 1), 1800));
        }

        [Test]
        public void Level3PairWithLoadoutsKeepsItsStateHash()
        {
            var plan = LevelPlan.For(5, 3);
            var r = new Raid(5, 2, true, HlTune.Seed, HlTune.MechSpeed, new[] { Fit("shotgun", "buster"), Fit("treads", "slag") }, 3, plan);
            Assert.AreEqual(Level3Pair, Play(r, 1800));
        }
    }
}
