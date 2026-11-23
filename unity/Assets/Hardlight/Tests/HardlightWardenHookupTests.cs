using System;
using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The W1 view hookup (WardenView): the sim's body numbers match the canon rig, and the gait's input is a pure function of the snapshot.
    public class HardlightWardenHookupTests
    {
        [Test]
        public void TheSimsRiderSeats_AreTheRigsRiderSockets()
        {
            var rest = WardenRest.Standard;
            var right = WardenRigData.RiderPlatformR * rest.Mpu; var left = WardenRigData.RiderPlatformL * rest.Mpu;
            Assert.AreEqual(Raid.PlatSideX(0) * HlWarden.SeatX, right.x, 0.02f, "slot 0 is the rig's rider_platform_r");
            Assert.AreEqual(Raid.PlatSideX(1) * HlWarden.SeatX, left.x, 0.02f);
            Assert.AreEqual(HlWarden.SeatY, right.y + rest.HullY, 0.02f); Assert.AreEqual(HlWarden.SeatZ, right.z, 0.02f);
        }

        [Test]
        public void TheSimsFeet_AreTheRigsRestFeet()
        {
            var rest = WardenRest.Standard;
            for (int l = 0; l < WardenRigData.LegCount; l++)
            {
                Assert.AreEqual(Raid.LegSideX(l) * HlWarden.FootX, rest.Home[l].x, 0.15f, "leg " + l);
                Assert.AreEqual(Raid.LegSideZ(l) * HlWarden.FootZ, rest.Home[l].z, 0.15f, "leg " + l);
            }
            Assert.AreEqual(HlWarden.BellyY, rest.HullY, 0.05f);
        }

        [Test]
        public void TheGaitInput_IsTheSnapshot_TravelIsWalkedPlusTurnRadiusTimesTurned()
        {
            var e = new Enemy { Kind = EnemyKind.Boss, Boss = BossKind.Warden, W = new WardenState { Walked = 12f, Turned = 0.5f, TurnRate = 0.3f, Broken = 0b0101, Down = 2 }, Vx = 1f, Vz = 0f, Head = 0f };
            var g = WardenView.Input(e, UnityEngine.Vector3.zero, 0f, 0f);
            Assert.AreEqual(12f + WardenGait.TurnRadius * 0.5f, g.Travel, 1e-4f);
            Assert.AreEqual(0.3f, g.TurnRate); Assert.AreEqual(1f, g.Collapse);
            Assert.AreEqual(new UnityEngine.Vector4(1f, 0f, 1f, 0f), g.Broken);
            Assert.AreEqual(1f, g.Velocity.x, 1e-4f, "body x is its right"); Assert.AreEqual(0f, g.Velocity.y, 1e-4f);
        }

        [Test]
        public void ThePoseWeights_FollowTheTells()
        {
            var s = new WardenState { Act = WardenAct.Claw, ActT = HlWarden.ClawTell * 0.5f };
            Assert.AreEqual(0.5f, s.ClawOpen, 1e-4f); Assert.AreEqual(0f, s.Stomp);
            s.Act = WardenAct.Stomp; s.ActT = 0f; Assert.AreEqual(1f, s.Stomp, 1e-4f); Assert.AreEqual(0f, s.ClawOpen);
            s.Act = WardenAct.None; s.Down = 1; s.DownT = HlWarden.CollapseTime * 0.25f; Assert.AreEqual(0.75f, s.Collapse, 1e-4f);
        }
    }
}
