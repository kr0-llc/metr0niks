using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0's playthrough, 2026-11-07: "we need some juice for when something is going to collapse the area under it".
    // The collapse warning's pure numbers (CreakFeel) and its cue. View rules only; the sim is untouched. One rule per test.
    public class HardlightCreakFeelTests
    {
        static District district;
        static District D => district ??= new District(HlTune.Seed, null);

        // ---- the creak's clock

        [Test]
        public void ProgressIsZeroAsTheCreakStartsAndOneAsItLetsGo()
        {
            Assert.AreEqual(0f, CreakFeel.Progress(HlTune.CreakTime, ChunkKind.Block), 1e-5f);
            Assert.AreEqual(1f, CreakFeel.Progress(0f, ChunkKind.Block), 1e-5f);
        }

        [Test]
        public void ASpanIsTimedOnItsLongerCreak()
        {
            Assert.AreEqual(Mathf.Max(HlTune.CreakTime, HlTune.SpanCreakTime), CreakFeel.Total(ChunkKind.Span), 1e-5f);
            Assert.AreEqual(0f, CreakFeel.Progress(HlTune.SpanCreakTime, ChunkKind.Span), 1e-5f);
        }

        // ---- the rumble

        [Test]
        public void RumbleOnThePieceBuildsAsTheTimerRunsDown()
        {
            float prev = -1f;
            for (int i = 0; i <= 10; i++) { float r = CreakFeel.Rumble(true, 1f, i / 10f); Assert.Greater(r, prev); prev = r; }
        }

        [Test]
        public void RumbleOnThePieceIsStrongerThanAnyRumbleNearIt()
        {
            Assert.Greater(CreakFeel.Rumble(true, 1f, 0f), CreakFeel.Rumble(false, 1f, 1f));
        }

        [Test]
        public void RumbleNearAPieceFadesToNothingAtNearRange()
        {
            Assert.Greater(CreakFeel.Rumble(false, CreakFeel.Proximity(5f), 0.5f), CreakFeel.Rumble(false, CreakFeel.Proximity(20f), 0.5f));
            Assert.AreEqual(0f, CreakFeel.Rumble(false, CreakFeel.Proximity(CreakFeel.NearRange), 1f), 1e-5f);
        }

        [Test]
        public void TheWarningNeverShakesHarderThanTheLandingItWarnsOf()
        {
            var landed = FeelCues.For(new HlEvent { Type = HlEv.ChunkLanded, V = 20f });
            Assert.Less(CreakFeel.Rumble(true, 1f, 1f), landed.Trauma);
        }

        // ---- the outline

        [Test]
        public void TheOutlineNeverPulsesFasterThanThreeTimesASecond()
        {
            for (int i = 0; i <= 20; i++) Assert.LessOrEqual(CreakFeel.PulseHz(i / 20f, false), 3f);
        }

        [Test]
        public void TheOutlinePulsesFasterAsTheTimerRunsOut()
        {
            Assert.Greater(CreakFeel.PulseHz(1f, false), CreakFeel.PulseHz(0f, false));
        }

        [Test]
        public void ReducedEffectsHoldTheOutlineSteady()
        {
            Assert.AreEqual(0f, CreakFeel.PulseHz(0.7f, true));
            Assert.AreEqual(CreakFeel.WarnAlpha(0f, 0.7f, true), CreakFeel.WarnAlpha(0.5f, 0.7f, true));
        }

        [Test]
        public void ThePulsePhaseAdvancesAtTheRateItIsGiven()
        {
            float a = CreakFeel.Advance(0.2f, 3f, 0.1f);
            Assert.AreEqual(0.5f, a, 1e-4f);
            Assert.That(CreakFeel.Advance(0.9f, 3f, 0.1f), Is.InRange(0f, 1f));
        }

        [Test]
        public void TheOutlineTurnsFromAmberToRed()
        {
            Assert.AreEqual(CreakFeel.WarnAmber, CreakFeel.WarnColour(0f));
            Assert.AreEqual(CreakFeel.WarnRed, CreakFeel.WarnColour(1f));
        }

        // ---- cracks, dust, sound beats

        [Test]
        public void CracksShowAtOnceAndSpreadToFullLengthAtTheDrop()
        {
            Assert.Greater(CreakFeel.CrackReach(0f), 0f);
            Assert.Greater(CreakFeel.CrackReach(0.5f), CreakFeel.CrackReach(0.1f));
            Assert.AreEqual(1f, CreakFeel.CrackReach(1f), 1e-5f);
        }

        [Test]
        public void DustSiftsFasterNearTheDrop()
        {
            Assert.Less(CreakFeel.DustGap(1f), CreakFeel.DustGap(0f));
        }

        [Test]
        public void TheGroanThenTheSnapPlayOnceEachAcrossOneCreak()
        {
            var beats = new List<CreakFeel.Beat>();
            float prev = 0f;
            for (int t = 1; t <= 54; t++) { float p = t / 54f; var b = CreakFeel.Crossed(prev, p); if (b != CreakFeel.Beat.None) beats.Add(b); prev = p; }
            CollectionAssert.AreEqual(new[] { CreakFeel.Beat.Groan, CreakFeel.Beat.Snap }, beats);
        }

        [Test]
        public void OnlyTheNearestCreakingPiecesDrawCracksAndDust()
        {
            var all = new List<(int, float)> { (5, 40f), (6, 3f), (7, 90f), (8, 12f) };
            var into = new List<int>();
            CreakFeel.Nearest(all, 2, into);
            CollectionAssert.AreEqual(new[] { 6, 8 }, into);
        }

        [Test]
        public void ACreakingBuildingCreaksOnceNotOncePerPiece()
        {
            var cue = FeelCues.For(new HlEvent { Type = HlEv.ChunkCreak });
            var gate = new RateGate();
            Assert.IsTrue(gate.Pass((int)cue.Sound, 5f, cue.Gap));
            Assert.IsFalse(gate.Pass((int)cue.Sound, 5f + 1f / 60f, cue.Gap));
        }

        [Test]
        public void CreakShadowsLeaveRoomInThePoolForTheBossSlamRings()
        {
            Assert.LessOrEqual(GroundTells.MaxCreakShades + 2, GroundTells.MaxTells);
        }

        // ---- game-feel round (GF-1..3)

        [Test]
        public void TheWarningLineTellsTheMechOnThePieceToGetOff()
        {
            StringAssert.Contains("get off", CreakFeel.WarningLine(ChunkKind.Span, true));
            StringAssert.Contains("dash clear", CreakFeel.WarningLine(ChunkKind.Block, false));
        }

        [Test]
        public void TheFillStaysFaintWhileTheMechStandsOnThePiece()
        {
            Assert.LessOrEqual(CreakFeel.FillAlpha(1f, 1f, true), CreakFeel.FillOnMax);
            Assert.Greater(CreakFeel.FillAlpha(1f, 1f, false), CreakFeel.FillOnMax);
        }

        [Test]
        public void ABrokenChunkThrowsFewerShardsCloseToTheMech()
        {
            Assert.Less(CreakFeel.BrokenShards(60, 2f), 30);
            Assert.AreEqual(60, CreakFeel.BrokenShards(60, CreakFeel.ShardsFull));
        }

        // ---- where the mech is

        static (Chunk span, int x, int z) TopOfASpan()
        {
            foreach (var c in D.Chunks)
            {
                if (c.Kind != ChunkKind.Span) continue;
                for (int x = c.MinX + 2; x <= c.MaxX - 2; x++)
                    for (int z = c.MinZ + 2; z <= c.MaxZ - 2; z++)
                        if (D.ChunkOf[D.Grid.Index(x, c.MaxY, z)] == c.Id && !D.Solid(x, c.MaxY + 1, z)) return (c, x, z);
            }
            Assert.Fail("the district has a deck span with an open top");
            return default;
        }

        static Mech StandingOn(Chunk c, int x, int z) => new Mech { X = x + 0.5f, Y = c.MaxY + 1, Z = z + 0.5f, Grounded = true };

        [Test]
        public void AMechStandingOnAPieceIsOnIt()
        {
            var (c, x, z) = TopOfASpan();
            Assert.IsTrue(CreakFeel.IsOn(D, StandingOn(c, x, z), c.Id, HlTune.MechRadius));
        }

        [Test]
        public void AMechOnOnePieceIsNotOnAnother()
        {
            var (c, x, z) = TopOfASpan();
            int other = -1;
            foreach (var o in D.Chunks) if (o.Kind == ChunkKind.Span && o.Id != c.Id && (o.MinX > c.MaxX + 8 || o.MaxX < c.MinX - 8 || o.MinZ > c.MaxZ + 8 || o.MaxZ < c.MinZ - 8)) { other = o.Id; break; }
            Assert.Greater(other, 0, "a second span away from the first");
            Assert.IsFalse(CreakFeel.IsOn(D, StandingOn(c, x, z), other, HlTune.MechRadius));
        }

        [Test]
        public void AMechInTheAirIsNotOnThePieceBelow()
        {
            var (c, x, z) = TopOfASpan();
            var m = StandingOn(c, x, z); m.Grounded = false;
            Assert.IsFalse(CreakFeel.IsOn(D, m, c.Id, HlTune.MechRadius));
        }

        [Test]
        public void AMechInsideAPiecesFootprintAndBelowItIsUnderIt()
        {
            var (c, _, _) = TopOfASpan();
            Assert.IsTrue(CreakFeel.IsUnder(c, new Mech { X = c.CentreX, Y = c.MinY - 3f, Z = c.CentreZ }));
            Assert.IsFalse(CreakFeel.IsUnder(c, new Mech { X = c.MaxX + 6f, Y = c.MinY - 3f, Z = c.CentreZ }));
        }

        [Test]
        public void DistanceToAPieceIsZeroInsideItAndToItsNearestFaceOutside()
        {
            var (c, _, _) = TopOfASpan();
            Assert.AreEqual(0f, CreakFeel.BoxDistance(c, new Vector3(c.CentreX, c.CentreY, c.CentreZ)), 1e-5f);
            Assert.AreEqual(5f, CreakFeel.BoxDistance(c, new Vector3(c.MaxX + 1 + 5f, c.CentreY, c.CentreZ)), 1e-4f);
        }
    }
}
