using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using Hardlight.Sim;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // Dao pays for propaganda (GDD-D135): the event-to-cue map, the chip numbers and the report's row. Views only; the rules are HardlightPropagandaTests.
    public class HardlightPropagandaFeelTests
    {
        static HlEvent Down(float v = 1f, int a = 0) => new HlEvent { Type = HlEv.PropagandaDown, A = a, B = 0, V = v };

        [Test]
        public void TheTargetCache_IsKeyedOnTheDistrictItself_NotJustSeedAndChunkCount()
        {
            var a = new District(HlTune.Seed, new System.Collections.Generic.List<HlEvent>());
            var b = new District(HlTune.Seed, new System.Collections.Generic.List<HlEvent>());
            Assert.AreEqual(a.Chunks.Count, b.Chunks.Count, "the same seed and chunk count");
            Hardlight.Runtime.Dressing.PropagandaTargets.For(a, HlTune.Seed);
            Assert.IsTrue(Hardlight.Runtime.Dressing.PropagandaTargets.Cached(a, HlTune.Seed));
            Assert.IsFalse(Hardlight.Runtime.Dressing.PropagandaTargets.Cached(b, HlTune.Seed), "QA-2: another district object builds its own list");
        }

        [Test] public void ATornBoardRipsQuietlyAndRateLimited()
        {
            var c = FeelCues.For(Down());
            Assert.AreEqual(Sfx.PropRip, c.Sound); Assert.IsTrue(c.World); Assert.Greater(c.Gap, 0f); Assert.Less(c.Volume, 0.7f); Assert.Less(c.Trauma, 0.05f); Assert.AreEqual(0f, c.HitStop);
        }
        [Test] public void TheCueCarriesNoBurstBecauseThePropagandaFxPlaysIt() { Assert.AreEqual(Burst.None, FeelCues.For(Down()).Burst); }
        [Test] public void ThePayChipSaysPlusOneAndAPastTheCapBoardShowsNone() { Assert.AreEqual("+1", PropagandaFeel.PayText(1f)); Assert.IsNull(PropagandaFeel.PayText(0f)); }
        [Test] public void ThePaidOutChipComesAtTheCap() { Assert.IsFalse(PropagandaFeel.AtCap(HlTune.PropCap - 1)); Assert.IsTrue(PropagandaFeel.AtCap(HlTune.PropCap)); }
        [Test] public void ChipsStayUnderTheCapAndReducedEffectsHalveTheBurst()
        {
            Assert.LessOrEqual(PropagandaFeel.MaxChips, 8);
            Assert.AreEqual(PropagandaFeel.ChipPaper / 2, PropagandaFeel.Count(PropagandaFeel.ChipPaper, true)); Assert.AreEqual(PropagandaFeel.ChipPaper, PropagandaFeel.Count(PropagandaFeel.ChipPaper, false));
        }
        [Test] public void AChipFadesToNothingAndNeverFlashes()
        {
            Assert.AreEqual(1f, PropagandaFeel.Alpha(0f)); Assert.AreEqual(0f, PropagandaFeel.Alpha(PropagandaFeel.ChipLife));
            float prev = 1f; for (float t = 0f; t <= PropagandaFeel.ChipLife; t += 0.05f) { float a = PropagandaFeel.Alpha(t); Assert.LessOrEqual(a, prev + 1e-5f); prev = a; }
        }
        [Test] public void ReducedEffectsRiseLessThanFull() { Assert.Less(PropagandaFeel.Rise(PropagandaFeel.ChipLife, true), PropagandaFeel.Rise(PropagandaFeel.ChipLife, false)); }

        [Test] public void TheReceiptGainsOneDaoRowThatAddsUp()
        {
            var snap = new ReportScreen.Snap { Total = new WaveStats { KillsDrone = 3, ScrapKills = 30, Propaganda = 14, ScrapPropaganda = 14 } };
            var r = ReportScreen.Receipt(snap, 44, 0, 0);
            var dao = r.Lines.Find(l => l.Label == "DAO PAYS · 14 boards");
            Assert.AreEqual("+14", dao.Value); Assert.IsFalse(r.NotBanked); Assert.AreEqual(44, ReportScreen.Sum(r));
        }
        [Test] public void NoBoardsNoDaoRowAndNoTornLine()
        {
            var r = ReportScreen.Receipt(new ReportScreen.Snap { Total = new WaveStats { KillsDrone = 1, ScrapKills = 10 } }, 10, 0, 0);
            Assert.IsFalse(r.Lines.Exists(l => l.Label.StartsWith("DAO PAYS"))); Assert.IsNull(ReportScreen.TornLine(0, 99));
        }
        [Test] public void PastTheCapTheRowCountsEveryBoardButPaysTwenty()
        {
            var r = ReportScreen.Receipt(new ReportScreen.Snap { Total = new WaveStats { Propaganda = 25, ScrapPropaganda = 20 } }, 20, 0, 0);
            var dao = r.Lines.Find(l => l.Label.StartsWith("DAO PAYS")); Assert.AreEqual("DAO PAYS · 25 boards", dao.Label); Assert.AreEqual("+20", dao.Value);
        }
        [Test] public void TheTornLineIsTheLifetimeTally() { Assert.AreEqual("Torn, all time: 314", ReportScreen.TornLine(3, 314)); Assert.AreEqual("DAO PAYS · 1 board", ReportScreen.DaoLine(1)); }
    }
}
