using Hardlight.Gen;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The nav's walk rules are derived from the bodies they route (TDD-D28 part 2, 2026-11-06). One rule per test.
    public class HardlightNavRulesTests
    {
        [Test] public void Footprint_IsTheCellsEitherSideOfTheCentre()
        {
            Assert.AreEqual(1, NavRules.HalfFoot(HlTune.MechRadius), "the 6.5 m mech is 3 x 3");
            Assert.AreEqual(2, NavRules.HalfFoot(HlTune.WalkerRadius), "the walker is 5 x 5");
            Assert.AreEqual(2, NavRules.HalfFoot(HlRoster.BulwarkRadius), "the Bulwark is 5 x 5");
            Assert.AreEqual(3, NavRules.HalfFoot(HlTune.WalkerRadius * HlTune.EliteSize), "an Elite walker is 7 x 7");
            Assert.AreEqual(0, NavRules.HalfFoot(0.3f));
        }

        [Test] public void Height_IsTheCellsFromTheFeetUp()
        {
            Assert.AreEqual(7, NavRules.Cells(HlTune.MechHeight));
            Assert.AreEqual(7, NavRules.Cells(HlTune.WalkerHeight));
            Assert.AreEqual(8, NavRules.Cells(HlRoster.BulwarkHeight));
            Assert.AreEqual(10, NavRules.Cells(HlTune.WalkerHeight * HlTune.EliteSize));
        }

        [Test] public void NavFoot_IsTheWalkerAndBulwarkHalfFootprint()
        {
            Assert.AreEqual(NavRules.HalfFoot(HlTune.WalkerRadius), HlTune.NavFoot);
            Assert.AreEqual(NavRules.HalfFoot(HlRoster.BulwarkRadius), HlTune.NavFoot);
        }

        [Test] public void NavClear_HoldsTheTallestRoutedBody()
        {
            int need = System.Math.Max(NavRules.Cells(HlTune.WalkerHeight), NavRules.Cells(HlRoster.BulwarkHeight));
            Assert.AreEqual(8, need);
            Assert.GreaterOrEqual(HlTune.NavClear, need, "a node needs at least the Bulwark's 8 cells of air");
        }

        // Kept at 11 on purpose: baking at 8 adds about 0.13 % nodes on seeds 4 to 8 (tuning-runs/2026-11-06-nav-sizing.md), too little to move enemy routes
        // for the cost of re-recording every golden hash. The generator's Clear is a generation input (glass at PodY + Clear) and must equal it.
        [Test] public void NavClear_StaysEleven_AndMatchesTheGeneratorsClear()
        {
            Assert.AreEqual(11, HlTune.NavClear);
            Assert.AreEqual(RaidGen.Clear, HlTune.NavClear);
        }

        [Test] public void NavMaxUp_IsOneStepUpPerNodeStep()
        {
            Assert.AreEqual(NavRules.MaxUp(HlTune.NavStep, HlTune.StepUp), HlTune.NavMaxUp);
        }

        [Test] public void TheMech_FitsWhereverANavNodeStands_AtEveryScaleToOne()
        {
            foreach (float s in new[] { 0.4f, 0.65f, 0.8f, 1.0f })
            {
                var m = HlMoveTune.Default.With(t => t.MechScale = s);
                Assert.LessOrEqual(NavRules.HalfFoot(m.MechRadius), HlTune.NavFoot, $"scale {s} footprint");
                Assert.LessOrEqual(NavRules.Cells(m.MechHeight), HlTune.NavClear, $"scale {s} height");
            }
        }
    }
}
