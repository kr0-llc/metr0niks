using Hardlight.Gen;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // kr0 2026-11-29: enemies behind buildings and pillars are not drawn, cutaway or not; Trace is the one through-wall exception. EnemyCover is pure.
    public class HardlightEnemyCoverTests
    {
        static VoxelGrid Street()
        {
            var g = new VoxelGrid(60, 40, 60, 1f);
            for (int x = 28; x < 32; x++) for (int y = 0; y < 30; y++) for (int z = 20; z < 40; z++) g.Set(x, y, z, 1);   // a building
            return g;
        }
        static readonly Vector3 Cam = new Vector3(30f, 20f, 8f);   // north of the building's face (the cutaway has its stipple holes here)

        [Test] public void AnEnemyBehindABuilding_IsHidden() =>
            Assert.IsTrue(EnemyCover.Hidden(Street(), Cam, 30f, 2f, 50f, 1f, 1f, false));

        [Test] public void AnEnemyInTheOpen_IsDrawn() =>
            Assert.IsFalse(EnemyCover.Hidden(Street(), Cam, 45f, 2f, 15f, 1f, 1f, false));

        [Test] public void AnEnemyOnTheNearSideOfTheBuilding_IsDrawn() =>
            Assert.IsFalse(EnemyCover.Hidden(Street(), Cam, 30f, 2f, 15f, 1f, 1f, false));

        [Test] public void ATracedEnemyBehindABuilding_IsNotForcedOff() =>
            Assert.IsFalse(EnemyCover.Hidden(Street(), Cam, 30f, 2f, 50f, 1f, 1f, true));

        [Test] public void AnEnemyWhoseHeadClearsTheCover_IsDrawn()
        {
            var g = new VoxelGrid(60, 40, 60, 1f);
            for (int x = 28; x < 32; x++) for (int y = 0; y < 4; y++) for (int z = 20; z < 22; z++) g.Set(x, y, z, 1);   // a low pillar base
            // body centre behind the stub, the head line above it
            Assert.IsFalse(EnemyCover.Hidden(g, new Vector3(30f, 8f, 8f), 30f, 1.5f, 34f, 1f, 6f, false));
        }

        [Test] public void AWideBodyWithAShoulderPastAPillar_IsDrawn()
        {
            // kr0 2026-12-01 (cae739d3): an Elite (radius 3) whose centre and top are behind a 2 m pillar still shows a shoulder: drawn
            var g = new VoxelGrid(60, 40, 60, 1f);
            for (int x = 29; x < 31; x++) for (int y = 0; y < 30; y++) for (int z = 20; z < 22; z++) g.Set(x, y, z, 1);
            var cam = new Vector3(30f, 8f, 8f);
            Assert.IsFalse(EnemyCover.Hidden(g, cam, 30f, 3f, 34f, 3f, 3f, false));
            Assert.IsTrue(EnemyCover.Hidden(g, cam, 30f, 3f, 34f, 0.5f, 3f, false), "a small body behind the same pillar stays hidden");
        }

        [Test] public void NoGrid_NeverHides() => Assert.IsFalse(EnemyCover.Hidden(null, Cam, 30f, 2f, 50f, 1f, 1f, false));

        [Test] public void ALensInsideABlock_NeverHides() =>
            Assert.IsFalse(EnemyCover.Hidden(Street(), new Vector3(29.5f, 10f, 25f), 30f, 2f, 50f, 1f, 1f, false));

        // kr0 2026-12-02 (cae739d3 again, "the elite still disappears"): an Elite and a boss are never hidden by cover; the rest still are
        [Test]
        public void AnEliteOrABoss_IsNeverHiddenByCover_TheRestAre()
        {
            Assert.IsFalse(Hardlight.Runtime.EnemyView.CoverMayHide(true, Hardlight.Sim.EnemyKind.Walker), "the Elite");
            Assert.IsFalse(Hardlight.Runtime.EnemyView.CoverMayHide(false, Hardlight.Sim.EnemyKind.Boss), "a boss");
            Assert.IsTrue(Hardlight.Runtime.EnemyView.CoverMayHide(false, Hardlight.Sim.EnemyKind.Walker));
            Assert.IsTrue(Hardlight.Runtime.EnemyView.CoverMayHide(false, Hardlight.Sim.EnemyKind.Drone));
        }
    }
}
