using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Undercity look swarm S4 (haze and distance): the rules behind the layered fog and the city ring. Look only; nothing here is read by the sim.
    public class HardlightUndercityHazeTests
    {
        static HlFogRules.FogParams Uc(float t = 1f) => HlFogRules.At(t, 1f, true);

        [Test]
        public void Fog_UndercityFightAt60m_KeepsTheNearCap()
        {
            var p = Uc();
            Assert.LessOrEqual(HlFogRules.CoverAt(p, 21f, 1f, 60f), p.NearCap + 1e-4f, "chase camera 21 m up, a mech 60 m ahead");
            Assert.LessOrEqual(HlFogRules.CoverAt(p, 21f, 1f, 95f), p.NearCap + 1e-4f);
        }

        [Test]
        public void Haze_IsHeightFree_AndStartsOutsideFightRange()
        {
            var p = Uc();
            Assert.AreEqual(0f, HlFogRules.HazeAt(p, HlFogRules.UcHazeStart), 1e-6f);
            Assert.AreEqual(0f, HlFogRules.HazeAt(p, 60f), 1e-6f, "no haze at fight range");
            Assert.Greater(HlFogRules.HazeAt(p, 400f), 0.2f);
        }

        [Test]
        public void Haze_RisesWithDistance_SoTheRingRowsStackAsLayers()
        {
            var p = Uc(); float last = 0f;
            // the three rows stand 22, 120 and 270 m past an edge a camera in the city sees from 100 to 700 m
            foreach (float d in new[] { 150f, 300f, 500f, 800f })
            {
                float c = HlFogRules.CoverAt(p, 120f, 20f, d);   // a 120 m camera: the street term is nil, only the haze separates them
                Assert.Greater(c, last + 0.05f, "layer at " + d + " m is a readable step deeper");
                last = c;
            }
            Assert.Less(last, 0.95f, "never a wall");
        }

        [Test]
        public void Haze_OnlyTheUndercityHasIt_DayKeepsLess()
        {
            Assert.AreEqual(0f, HlFogRules.At(1f, 1f).HazeMax, "op 2 has none");
            Assert.AreEqual(0f, HlFogRules.At(1f, 1f, false).HazeMax);
            Assert.Less(Uc(0f).HazeMax, Uc(1f).HazeMax);
        }

        [Test]
        public void Fog_UndercityNight_IsSodiumLow_TealHigh()
        {
            var n = Uc(1f); var d = Uc(0f);
            Assert.Greater(n.ColourLow.r, n.ColourLow.b, "warm low");
            Assert.Greater(n.Colour.b, n.Colour.r, "cool high");
            Assert.Greater(n.Colour.g - n.Colour.r, d.Colour.g - d.Colour.r - 1e-4f, "teal leans in at night, not by day");
        }

        [Test]
        public void Edge_UndercitySpanIsWiderThanTheFoundrys_DayKeepsLess()
        {
            var uc = HlFogRules.EdgeFor(1f, true); var f = HlFogRules.EdgeFor(1f, false);
            Assert.Greater(uc.x, f.x); Assert.Greater(uc.y, f.y - 1e-4f);
            Assert.Less(HlFogRules.EdgeFor(0f, true).y, uc.y);
            Assert.AreEqual(HlFogRules.EdgeSpan, f.x);
        }

        [Test]
        public void Ring_HeightsRiseWithTheRow_EastStandsLower()
        {
            for (float u = 0f; u <= 1f; u += 0.25f)
                for (int r = 1; r < UndercityRing.Rows; r++)
                    Assert.Greater(UndercityRing.RowHeight(r, u, false), UndercityRing.RowHeight(r - 1, u, false), "row " + r);
            Assert.Less(UndercityRing.RowHeight(2, 0.5f, true), UndercityRing.RowHeight(2, 0.5f, false));
            for (int r = 1; r < UndercityRing.Rows; r++) Assert.Greater(UndercityRing.RowIn[r], UndercityRing.RowIn[r - 1] + 50f, "rows are separate depth layers");
            Assert.Less(UndercityRing.RowIn[0], 40f, "the first row stands close, so the chase camera at the edge sees towers, not a bare plane");
        }

        [Test]
        public void Ring_LayoutIsAHash_SameEveryTime_InRange()
        {
            for (int i = 0; i < 200; i++)
            {
                float a = UndercityRing.Hash(i, i * 3, 7), b = UndercityRing.Hash(i, i * 3, 7);
                Assert.AreEqual(a, b); Assert.That(a, Is.InRange(0f, 1f));
            }
            Assert.AreNotEqual(UndercityRing.Hash(1, 2, 3), UndercityRing.Hash(3, 2, 1));
        }

        [Test]
        public void Highways_LeaveWhereTheOverpassDoes_AndKeepTheRingOffThem()
        {
            var hw = UndercityRing.Highways(768f, 512f);
            Assert.AreEqual(3, hw.Length);
            float cx = (UndercityRing.DeckX0 + UndercityRing.DeckX1) * 0.5f;
            Assert.AreEqual(cx, hw[0].From.x); Assert.AreEqual(512f, hw[0].From.y);
            Assert.AreEqual(cx, hw[1].From.x); Assert.AreEqual(0f, hw[1].From.y);
            Assert.AreEqual(UndercityRing.DeckTop, hw[0].Y0); Assert.AreEqual(UndercityRing.DeckTop, hw[1].Y0);
            Assert.Greater(hw[2].Y(0f), hw[0].Y(160f), "the fork stacks over the north deck");
            Assert.IsFalse(UndercityRing.HighwayClear(hw, cx, 512f + 300f, 10f), "on the north deck");
            Assert.IsFalse(UndercityRing.HighwayClear(hw, cx, -300f, 10f), "on the south deck");
            Assert.IsTrue(UndercityRing.HighwayClear(hw, 100f, 512f + 300f, 10f), "a tower far to the west of it");
        }
    }
}
