using NUnit.Framework;
using Hardlight.Runtime.Dressing;
using UnityEngine;

namespace Hardlight.Tests
{
    // E3: the moat's block mass stays out of the playable rect (8 m margin), the avenue/x440 corridors and the west street mouths' first 16 m.
    public class HardlightUndercityMoatTests
    {
        [TestCase(768f, 512f), TestCase(640f, 480f), TestCase(900f, 600f)]
        public void MoatStaysOutOfPlayRectAndCorridors(float L, float D)
        {
            var plan = UndercityRing.MoatPlan(L, D, "undercity");
            Assert.Greater(plan.Count, 100);
            float tris = 0f;
            foreach (var b in plan)
            {
                tris += b.Tris;
                Assert.That(b.X1 <= 0f - UndercityRing.MoatNear + 0.001f || b.X0 >= L + UndercityRing.MoatNear - 0.001f || b.Z1 <= -UndercityRing.MoatNear + 0.001f || b.Z0 >= D + UndercityRing.MoatNear - 0.001f, "outside the rect by 8 m");
                Assert.That(b.X0 >= -UndercityRing.MoatFar - 0.01f && b.X1 <= L + UndercityRing.MoatFar + 0.01f && b.Z0 >= -UndercityRing.MoatFar - 0.01f && b.Z1 <= D + UndercityRing.MoatFar + 0.01f, "within 50 m");
                if (b.Side < 2) Assert.That(b.X1 <= UndercityRing.CorridorLo + 0.001f || b.X0 >= UndercityRing.CorridorHi - 0.001f, "corridor");
                if (b.Side == 2 && b.Row == 0)
                    foreach (float m in UndercityRing.WestMouths("undercity"))
                        if (b.Z0 < m + 14f && b.Z1 > m - 14f) Assert.LessOrEqual(b.X1, -UndercityRing.MoatMouthNear + 0.001f, "mouth z" + m);
                if (b.Side == 3) { Assert.AreEqual(-1f, b.BaseY, 0.01f); Assert.Less(b.Top, 20f, "east mass sits under the podium rim"); Assert.Greater(b.Top, 3f, "and shows above the skyline floor"); }
                Assert.IsFalse(b.Side == 2 && b.Row == 0, "no west row 0: it is inside the wall");
            }
            Assert.LessOrEqual(tris, UndercityRing.MoatMaxTris);
            var again = UndercityRing.MoatPlan(L, D, "undercity");
            Assert.AreEqual(plan.Count, again.Count);
            for (int i = 0; i < plan.Count; i++) Assert.AreEqual(plan[i].H, again[i].H);
        }

        [TestCase(true), TestCase(false)]
        public void RoadRunsOnBehindEveryGantryAndFenceMouth(bool south)
        {
            var mouths = UndercityRing.NsMouths(south, "undercity");
            Assert.GreaterOrEqual(mouths.Count, 3, "the side has its streets");
            foreach (var b in UndercityRing.MoatPlan(768f, 512f, "undercity"))
            {
                if (b.Side != (south ? 0 : 1) || b.Row > 1) continue;
                foreach (var m in mouths) Assert.That(b.X1 <= m.x - m.y * 0.5f + 0.001f || b.X0 >= m.x + m.y * 0.5f - 0.001f, "row " + b.Row + " block " + b.X0 + ".." + b.X1 + " in the road at x" + m.x);
            }
        }
    }
}
