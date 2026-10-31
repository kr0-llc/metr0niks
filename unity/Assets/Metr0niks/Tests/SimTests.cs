using Metr0niks.Sim;
using NUnit.Framework;

namespace Metr0niks.Tests
{
    // One rule per test, in the spirit of tests/reference-sim/rules-check.js.
    public class SimTests
    {
        static void Run(Match m, int ticks, MechInput inp) { for (int i = 0; i < ticks; i++) { m.SetInput(0, inp); m.Step(); m.Events.Clear(); } }

        [Test]
        public void SameSeedAndInputsGiveTheSameMatch()
        {
            var a = new Match(7); var b = new Match(7);
            var inp = new MechInput { Keys = MechInput.W, L = true, Ax = 10, Ay = 10, Az = .6f };
            Run(a, 600, inp); Run(b, 600, inp);
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void HoldingTheTriggerOverheatsAndLocksTheGuns()
        {
            var m = new Match(3);
            // 11 shots/s x 3.2 heat against a 20/s drain: about 6.6 s of fire to reach 100
            Run(m, 500, new MechInput { L = true, Ax = 0, Ay = 0, Az = .6f });
            Assert.Greater(m.Players[0].Over, 0, "guns locked after sustained fire");
        }

        [Test]
        public void TimingRingGrades()
        {
            var m = new Match(1);
            Assert.AreEqual(Grade.Perfect, m.GradeRing(1f));
            Assert.AreEqual(Grade.Good, m.GradeRing(.8f));
            Assert.AreEqual(Grade.Miss, m.GradeRing(.3f));
        }

        [Test]
        public void PileBunkerNeedsAFullAtbBar()
        {
            var m = new Match(1);
            var p = m.Players[0];
            Run(m, 30, new MechInput { R = true, Ax = p.X + 3, Ay = p.Y, Az = .6f });
            Assert.Less(p.Ring, 0, "no ring before the bar fills");
            Run(m, 6 * 60, new MechInput { Ax = p.X + 3, Ay = p.Y, Az = .6f });
            Run(m, 2, new MechInput { R = true, Ax = p.X + 3, Ay = p.Y, Az = .6f });
            Assert.GreaterOrEqual(p.Ring, 0, "ring opens once the bar is full");
        }

        [Test]
        public void WavesStartAfterTheDropIn()
        {
            var m = new Match(5);
            Run(m, (int)(m.T.Intro * 60) + 120, new MechInput());
            Assert.AreEqual(MatchState.Play, m.State);
            Assert.AreEqual(1, m.Run.Wave);
            Assert.Greater(m.Bots.Count, 0);
        }

        [Test]
        public void BreakingAPillarDropsItsSpan()
        {
            var m = new Match(2);
            var w = m.World;
            int px = MapGen.PillarsX[2];
            int before = 0; for (int x = 0; x < w.W; x++) if (w.Get(x, MapGen.DeckY0 + 2, MapGen.DeckZ) != 0) before++;
            // knock out the pillar's whole lower chunk
            var mi = typeof(Match).GetMethod("HitVoxel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (int z = 0; z < 4; z++) for (int y = 23; y < 25; y++) for (int x = px; x < px + 2; x++) mi.Invoke(m, new object[] { x + .5f, y + .5f, z + .5f, 1000f });
            Run(m, 5, new MechInput());
            Assert.Greater(w.Clusters.Count + CountRubble(w), 0, "a loose span starts to fall");
            Run(m, 240, new MechInput());
            int after = 0; for (int x = 0; x < w.W; x++) if (w.Get(x, MapGen.DeckY0 + 2, MapGen.DeckZ) != 0) after++;
            Assert.Less(after, before, "the deck over the broken pillar came down");
        }

        static int CountRubble(World w) { int n = 0; foreach (var v in w.Vox) if (v == (byte)Mat.Rubble) n++; return n; }
    }
}
