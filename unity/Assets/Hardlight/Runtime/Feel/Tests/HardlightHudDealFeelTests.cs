using Hardlight.Runtime.Feel;
using Hardlight.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // GDD-D272 (HUD layout A) juice: the pure timing curves of the deal-in and deal-out (HudDealFeel), the box's beats (ObjectivesBoxFeel) and
    // the comms card's entrance (CommsSlideFeel). One rule per test.
    public class HardlightHudDealFeelTests
    {
        const float E = 1e-4f;

        [Test]
        public void Deal_EasesFromZeroToOne()
        {
            Assert.AreEqual(0f, HudMotion.Deal(0f, 0f, 0.25f), E);
            float mid = HudMotion.Deal(0.125f, 0f, 0.25f);
            Assert.Greater(mid, 0.5f, "ease-out: past half way at half time");
            Assert.Less(mid, 1f);
            Assert.AreEqual(1f, HudMotion.Deal(0.25f, 0f, 0.25f), E);
            Assert.AreEqual(0f, HudMotion.Deal(-1f, 0f, 0.25f), E);
            Assert.AreEqual(1f, HudMotion.Deal(9f, 0f, 0.25f), E);
        }

        [Test]
        public void AlertPanel_SlidesInFrom440_Over025s()
        {
            Assert.AreEqual(440f, HudMotion.AlertInX(0f, false), E);
            float mid = HudMotion.AlertInX(0.125f, false);
            Assert.Greater(mid, 0f); Assert.Less(mid, 220f);
            Assert.AreEqual(0f, HudMotion.AlertInX(0.25f, false), E);
        }

        [Test]
        public void Rows_WriteIn008sApart_AfterTheHeadUnrolls()
        {
            Assert.AreEqual(0f, HudMotion.BoxUnrollY(HudMotion.DealUnrollAt, false), E);
            Assert.AreEqual(1f, HudMotion.BoxUnrollY(HudMotion.DealUnrollAt + 0.15f, false), E);
            Assert.AreEqual(HudMotion.DealUnrollAt + HudMotion.DealUnroll, HudMotion.RowAt(0), E);
            Assert.AreEqual(0.08f, HudMotion.RowAt(1) - HudMotion.RowAt(0), E);
            Assert.AreEqual(24f, HudMotion.RowInX(1, HudMotion.RowAt(1), false), E);
            Assert.AreEqual(0f, HudMotion.RowInAlpha(1, HudMotion.RowAt(1)), E);
            Assert.AreEqual(0f, HudMotion.RowInX(1, HudMotion.RowAt(1) + HudMotion.RowWrite, false), E);
            Assert.AreEqual(1f, HudMotion.RowInAlpha(1, HudMotion.RowAt(1) + HudMotion.RowWrite), E);
        }

        [Test]
        public void ScrapPlate_Pops06To108To1()
        {
            Assert.AreEqual(0.6f, HudMotion.ScrapInScale(HudMotion.DealScrapAt, false), E);
            Assert.AreEqual(1.08f, HudMotion.ScrapInScale(HudMotion.DealScrapAt + HudMotion.DealScrapTime * HudMotion.ScrapPeakAt, false), E);
            Assert.AreEqual(1f, HudMotion.ScrapInScale(HudMotion.DealScrapAt + HudMotion.DealScrapTime, false), E);
            for (float t = 0f; t < 1f; t += 0.01f) Assert.LessOrEqual(HudMotion.ScrapInScale(t, false), 1.08f + E);
        }

        [Test]
        public void VitalsRise_AndTilesDealLeftToRight()
        {
            Assert.AreEqual(-60f, HudMotion.VitalsInY(HudMotion.DealVitalsAt, false), E);
            Assert.AreEqual(0f, HudMotion.VitalsInY(HudMotion.DealVitalsAt + 0.2f, false), E);
            Assert.AreEqual(0.05f, HudMotion.TileAt(1) - HudMotion.TileAt(0), E);
            float t = HudMotion.TileAt(1);
            Assert.Greater(HudMotion.TileInAlpha(0, t), HudMotion.TileInAlpha(1, t), "the left tile is ahead");
        }

        [Test]
        public void DealIn_EndsWithEveryPieceHome()
        {
            float t = HudMotion.DealInTotal;
            Assert.AreEqual(0f, HudMotion.AlertInX(t, false), E);
            Assert.AreEqual(1f, HudMotion.BoxUnrollY(t, false), E);
            Assert.AreEqual(1f, HudMotion.ScrapInScale(t, false), E);
            Assert.AreEqual(0f, HudMotion.VitalsInY(t, false), E);
            for (int i = 0; i < HudMotion.DealTileMax; i++) { Assert.AreEqual(0f, HudMotion.TileInY(i, t, false), E); Assert.AreEqual(1f, HudMotion.TileInAlpha(i, t), E); }
            for (int i = 0; i < HudMotion.DealRowMax; i++) { Assert.AreEqual(0f, HudMotion.RowInX(i, t, false), E); Assert.AreEqual(1f, HudMotion.RowInAlpha(i, t), E); }
            Assert.LessOrEqual(HudMotion.DealInTotal, 0.8f + E);
        }

        [Test]
        public void DealOut_IsDoneInside02s()
        {
            Assert.LessOrEqual(HudMotion.DealOutEnd, HudMotion.DealOutTotal + E);
            Assert.LessOrEqual(HudMotion.DealOutTotal, 0.2f + E);
            float t = HudMotion.DealOutTotal;
            Assert.AreEqual(0f, HudMotion.ScrapOutAlpha(t), E);
            Assert.AreEqual(0f, HudMotion.VitalsOutAlpha(t), E);
            Assert.AreEqual(0f, HudMotion.BoxOutAlpha(t), E);
            for (int i = 0; i < HudMotion.DealTileMax; i++) Assert.AreEqual(0f, HudMotion.TileOutAlpha(i, HudMotion.DealTileMax, t), E);
            Assert.AreEqual(440f, HudMotion.AlertOutX(t, false), E);
        }

        [Test]
        public void DealOut_RightmostTileLeavesFirst()
        {
            Assert.AreEqual(0f, HudMotion.TileOutAt(4, 5), E);
            Assert.Greater(HudMotion.TileOutAt(0, 5), HudMotion.TileOutAt(3, 5));
        }

        [Test]
        public void ReducedEffects_DealHasNoOffsetNoScale_SameTimings()
        {
            for (float t = 0f; t <= 1f; t += 0.02f)
            {
                Assert.AreEqual(0f, HudMotion.AlertInX(t, true)); Assert.AreEqual(0f, HudMotion.AlertOutX(t, true));
                Assert.AreEqual(1f, HudMotion.BoxUnrollY(t, true)); Assert.AreEqual(1f, HudMotion.BoxOutY(t, true));
                Assert.AreEqual(1f, HudMotion.ScrapInScale(t, true)); Assert.AreEqual(1f, HudMotion.ScrapOutScale(t, true));
                Assert.AreEqual(0f, HudMotion.VitalsInY(t, true)); Assert.AreEqual(0f, HudMotion.VitalsOutY(t, true));
                for (int i = 0; i < HudMotion.DealTileMax; i++) { Assert.AreEqual(0f, HudMotion.TileInY(i, t, true)); Assert.AreEqual(0f, HudMotion.TileOutY(i, HudMotion.DealTileMax, t, true)); }
                for (int i = 0; i < HudMotion.DealRowMax; i++) Assert.AreEqual(0f, HudMotion.RowInX(i, t, true));
            }
            Assert.AreEqual(0f, HudMotion.AlertInAlpha(0f, true), E, "reduced: a fade in place of the slide");
            Assert.AreEqual(1f, HudMotion.AlertInAlpha(HudMotion.DealAlertTime, true), E);
        }

        [Test]
        public void MiniStamp_Lands22To1In018s()
        {
            Assert.AreEqual(2.2f, HudMotion.StampScale(0f, false), E);
            Assert.AreEqual(1f, HudMotion.StampScale(0.18f, false), E);
            Assert.AreEqual(1f, HudMotion.StampAlpha(0.18f), E);
            Assert.AreEqual(1f, HudMotion.StampScale(0f, true), "reduced: no slam");
        }

        [Test]
        public void MiniStamp_Shakes2px_OnlyAfterLanding()
        {
            Assert.AreEqual(0f, HudMotion.StampShakeX(0.1f, false));
            Assert.AreEqual(2f, Mathf.Abs(HudMotion.StampShakeX(HudMotion.StampLand, false)), E);
            for (float t = 0f; t < 1f; t += 0.005f) Assert.LessOrEqual(Mathf.Abs(HudMotion.StampShakeX(t, false)), 2f + E);
            Assert.AreEqual(0f, HudMotion.StampShakeX(HudMotion.StampLand + HudMotion.StampShakeTime + 0.01f, false));
            Assert.AreEqual(0f, HudMotion.StampShakeX(HudMotion.StampLand, true));
        }

        [Test]
        public void DoneRow_LiftsTo6pxBy035s_AndGreys()
        {
            Assert.AreEqual(0f, HudMotion.DoneLiftAt(0f, false), E);
            Assert.AreEqual(6f, HudMotion.DoneLiftAt(0.35f, false), E);
            Assert.AreEqual(0f, HudMotion.DoneLiftAt(HudMotion.StepBeat, false), E);
            Assert.AreEqual(1f, HudMotion.DoneAlpha(0f, ObjectivesBox.DoneAlpha), E);
            Assert.AreEqual(ObjectivesBox.DoneAlpha, HudMotion.DoneAlpha(0.35f, ObjectivesBox.DoneAlpha), E);
            Assert.AreEqual(0f, HudMotion.DoneLiftAt(0.35f, true), "reduced: the grey fade only");
        }

        [Test]
        public void StepDone_WholeBeatIsAtMost06s()
        {
            Assert.LessOrEqual(HudMotion.StepBeatEnd, 0.6f + E);
            Assert.AreEqual(1f, HudMotion.CheckScale(HudMotion.CheckDraw, false), E);
            Assert.AreEqual(0f, HudMotion.CheckScale(0f, false), E);
            Assert.AreEqual(-4f, HudMotion.NextInY(HudMotion.NextAt, false), E, "the next row rises 4 px");
            Assert.AreEqual(0f, HudMotion.NextInY(HudMotion.NextAt + HudMotion.RowWrite, false), E);
            Assert.AreEqual(1f, HudMotion.NextInAlpha(HudMotion.NextAt + HudMotion.RowWrite), E);
        }

        [Test]
        public void AlertEdge_RunsDown03s_Holds02s_Fades03s()
        {
            Assert.AreEqual(0f, HudMotion.EdgeFill(0f, false), E);
            Assert.AreEqual(1f, HudMotion.EdgeFill(0.3f, false), E);
            Assert.AreEqual(HudMotion.EdgePeak, HudMotion.EdgeAlpha(0.1f, false), E);
            Assert.AreEqual(HudMotion.EdgePeak, HudMotion.EdgeAlpha(0.45f, false), E, "the hold");
            Assert.AreEqual(HudMotion.EdgePeak * 0.5f, HudMotion.EdgeAlpha(0.65f, false), E);
            Assert.AreEqual(0f, HudMotion.EdgeAlpha(0.8f, false), E);
            Assert.AreEqual(1f, HudMotion.EdgeFill(0f, true), "reduced: no run, a fade");
            Assert.AreEqual(0f, HudMotion.EdgeAlpha(0f, true), E);
        }

        [Test]
        public void Fold_SquashesThenPops_StateRowSlamsFrom40()
        {
            Assert.AreEqual(HudMotion.FoldFrom, HudMotion.FoldScale(0f, false).y, E);
            Assert.AreEqual(1f, HudMotion.FoldScale(0f, false).x, E);
            Assert.AreEqual(1.15f, HudMotion.FoldScale(HudMotion.FoldSquash, false).y, E);
            Assert.AreEqual(1f, HudMotion.FoldScale(HudMotion.FoldSquash + HudMotion.FoldPop, false).y, E);
            Assert.AreEqual(40f, HudMotion.SlamInX(HudMotion.FoldSquash, false), E);
            Assert.AreEqual(0f, HudMotion.SlamInX(HudMotion.FoldSquash + 0.15f, false), E);
            Assert.LessOrEqual(HudMotion.FoldTotal, 0.35f + E);
            Assert.AreEqual(Vector2.one, HudMotion.FoldScale(0.1f, true));
        }

        [Test]
        public void ExtractPulse_104Peak_08sPeriod_NoneReduced()
        {
            Assert.AreEqual(1f, HudMotion.ExtractPulse(0f, false), E);
            Assert.AreEqual(1.04f, HudMotion.ExtractPulse(0.4f, false), E);
            Assert.AreEqual(1f, HudMotion.ExtractPulse(0.8f, false), E);
            Assert.AreEqual(1f, HudMotion.ExtractPulse(0.4f, true));
        }

        [Test]
        public void Comms_SlidesFromMinus680ToItsPlaceIn028s()
        {
            Assert.AreEqual(-680f, HudMotion.CommsX(0f, false), E);
            Assert.AreEqual(CommsCard.At.x, HudMotion.CommsX(0.28f, false), E);
            Assert.AreEqual(40f, CommsCard.At.x, E, "the card's place (GDD-D272)");
            Assert.AreEqual(CommsCard.At.x, HudMotion.CommsX(0f, true), E, "reduced: in place, faded");
            Assert.AreEqual(0f, HudMotion.CommsAlpha(0f, true), E);
        }

        [Test]
        public void Comms_PortraitGlitchesOnce_PlusMinus4px()
        {
            Assert.AreEqual(0f, HudMotion.GlitchOffset(0.1f, false));
            Assert.AreEqual(4f, HudMotion.GlitchOffset(HudMotion.GlitchAt, false), E);
            Assert.AreEqual(-4f, HudMotion.GlitchOffset(HudMotion.GlitchAt + 0.07f, false), E);
            Assert.AreEqual(0f, HudMotion.GlitchOffset(HudMotion.GlitchAt + HudMotion.GlitchTime + 0.01f, false));
            Assert.AreEqual(0f, HudMotion.GlitchOffset(HudMotion.GlitchAt, true));
        }

        [Test]
        public void TheNudge_ReadsFloatDriftAsItsOwnWrite_AndARealMoveAsTheHud()   // capture 2026-12-07: a panel stuck mid-deal
        {
            Assert.IsFalse(HudMotion.NudgeMoved(new Vector2(-40.0001f, -30.0002f), new Vector2(-40f, -30f)), "float rounding is our own write");
            Assert.IsTrue(HudMotion.NudgeMoved(new Vector2(-40f, -31f), new Vector2(-40f, -30f)), "a pixel is the HUD's relayout");
            Assert.IsFalse(HudMotion.NudgeScaled(new Vector3(1.00001f, 1f, 1f), Vector3.one)); Assert.IsTrue(HudMotion.NudgeScaled(new Vector3(1.1f, 1f, 1f), Vector3.one));
            Assert.IsFalse(HudMotion.NudgeFaded(0.50001f, 0.5f)); Assert.IsTrue(HudMotion.NudgeFaded(0.6f, 0.5f));
        }
    }
}
