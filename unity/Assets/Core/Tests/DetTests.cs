using Metr0niks.Core;
using NUnit.Framework;

namespace Metr0niks.Core.Tests
{
    // The determinism kit: one rule per test.
    public class DetTests
    {
        [Test]
        public void SplitMix_SameSeedGivesTheSameStream()
        {
            var a = new SplitMix(42); var b = new SplitMix(42);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.Next(), b.Next());
            Assert.AreNotEqual(new SplitMix(42).Next(), new SplitMix(43).Next());
        }

        [Test]
        public void SplitMix_FloatStaysInUnitRangeAndRangeStaysInBounds()
        {
            var r = new SplitMix(7);
            for (int i = 0; i < 1000; i++)
            {
                float f = r.Float(); Assert.That(f, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
                int n = r.Range(3, 9); Assert.That(n, Is.GreaterThanOrEqualTo(3).And.LessThan(9));
            }
            Assert.AreEqual(5, r.Range(5, 5), "an empty range returns its low end");
        }

        [Test]
        public void ParkMiller_MatchesTheSimJsStream()
        {
            // sim.js: seed = seed * 16807 % 2147483647; value = (seed - 1) / 2147483646. First value from seed 1: 16807.
            var r = new ParkMiller(1);
            Assert.AreEqual((16807 - 1) / 2147483646f, r.Next());
            Assert.AreEqual(16807L, r.State);
        }

        [Test]
        public void StateHasher_ChangesWithEveryFieldAndKeepsItsOrder()
        {
            var a = StateHasher.Start(); a.U(1); a.F(2f); a.B(true);
            var b = StateHasher.Start(); b.U(1); b.F(2f); b.B(true);
            var c = StateHasher.Start(); c.U(1); c.F(2.5f); c.B(true);
            var d = StateHasher.Start(); d.F(2f); d.U(1); d.B(true);
            Assert.AreEqual(a.Value, b.Value);
            Assert.AreNotEqual(a.Value, c.Value);
            Assert.AreNotEqual(a.Value, d.Value);
        }

        [Test]
        public void InputTape_RecordsOneEntryPerPlayerPerTick()
        {
            var t = new InputTape<int>(9, 2);
            t.Record(new[] { 5, 6 }); t.Record(new[] { 7 }); t.Record(null);
            Assert.AreEqual(3, t.Ticks);
            CollectionAssert.AreEqual(new[] { 5, 6, 7, 0, 0, 0 }, t.Inputs, "a missing pilot is idle (default)");
        }
    }
}
