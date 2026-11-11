using Hardlight.Sim;
using Metr0niks.Core;
using NUnit.Framework;

namespace Hardlight.Tests
{
    // The Uplink antenna in the sim (GDD Parts list, Netsight): gain x1.5 before the cap, costs -20% after upgrades. One rule per test.
    public class HardlightUplinkTests
    {
        static Loadout Antenna(int blackout = 1) { var l = Loadout.Starter(); l.Fitted[(int)Slot.Shoulder] = "uplink"; l.NetMk[1] = (byte)blackout; return l; }
        static Raid Solo(Loadout a) => new Raid(HlTune.Seed, 1, false, HlTune.Seed, HlTune.MechSpeed, new[] { a });
        static Raid Pair(Loadout a, Loadout b) => new Raid(HlTune.Seed, 2, false, HlTune.Seed, HlTune.MechSpeed, new[] { a, b });
        static PilotInput Idle(Mech m, byte b = 0) { Raid.Forward(m.Aim, out float fx, out float fz); return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + HlTune.EyeHeight, m.Z + fz * 40, b); }

        [Test]
        public void TheGain_IsOnePointFiveOnEverySource_TwoFiveAndTen()
        {
            var m = Solo(Antenna()).Mechs[0];
            Assert.AreEqual(4.5f, m.Bw.Add(HlTune.BwDrone), 1e-4f);
            Assert.AreEqual(12f, m.Bw.Add(HlTune.BwWalker), 1e-4f);
            Assert.AreEqual(22.5f, m.Bw.Add(HlTune.BwPerfect), 1e-4f);
            Assert.AreEqual(4.5f, m.Bw.Add(HlTune.BwChunk), 1e-4f);
        }

        [Test]
        public void TheGain_WithoutTheAntenna_IsOne()
        {
            var m = Solo(Loadout.Starter()).Mechs[0];
            Assert.AreEqual(15f, m.Bw.Add(HlTune.BwPerfect), 1e-4f); Assert.AreEqual(1f, m.Bw.Gain);
        }

        [Test]
        public void TheCap_StillAppliesAfterTheGain_AndTheExcessIsWasted()
        {
            var m = Solo(Antenna()).Mechs[0]; m.Bw.Value = 95f;
            Assert.AreEqual(5f, m.Bw.Add(HlTune.BwPerfect), 1e-4f); Assert.AreEqual(HlTune.BandwidthMax, m.Bw.Value, 1e-4f);
            Assert.AreEqual(22.5f, m.Bw.Offered, 1e-4f, "Offered counts the boosted amount");
        }

        [Test]
        public void ACast_WithTheAntenna_SpendsTheDiscountedCost_AndThePowerCastEventShowsIt()
        {
            var r = Solo(Antenna(blackout: 2)); var m = r.Mechs[0]; m.Bw.Value = 100; r.Events.Clear();
            r.Step(new[] { Idle(m, PilotInput.Netsight).WithSlot(1, m.X + 10, m.Y, m.Z) });
            float v = -1; foreach (var e in r.Events) if (e.Type == HlEv.PowerCast) v = e.V;
            Assert.AreEqual(27f, v, 1e-4f); Assert.AreEqual(100f - 27f, m.Bw.Value, 1e-4f);
        }

        [Test]
        public void ThePingCost_WithTheAntenna_IsSixteen()
        {
            var r = Solo(Antenna()); var m = r.Mechs[0]; m.Bw.Value = 100;
            r.Step(new[] { Idle(m).WithSlot(HlTune.PingSlot, 0, 0, 0) }); r.Step(new[] { Idle(m) });
            Assert.AreEqual(100f - 16f, m.Bw.Value, 1e-4f);
        }

        [Test]
        public void BandwidthCost_IsOneFunction_ForTheHudAndTheSim()
        {
            Assert.AreEqual(NetsightRules.Cost((int)HlTune.BlackoutCost, 3, true), Bandwidth.Cost(Power.Blackout, 3, true), 1e-4f);
            Assert.AreEqual(22f, Bandwidth.Cost(Power.Blackout, 3, true), 1e-4f); Assert.AreEqual(28f, Bandwidth.Cost(Power.Blackout, 3), 1e-4f);
        }

        [Test]
        public void TheAntenna_BelongsToItsOwnPilot_AndNotThePartner()
        {
            var r = Pair(Antenna(), Loadout.Starter());
            Assert.AreEqual(1.5f, r.Mechs[0].Bw.Gain); Assert.AreEqual(1f, r.Mechs[1].Bw.Gain);
            r.Mechs[0].Bw.Add(10); r.Mechs[1].Bw.Add(10);
            Assert.AreEqual(15f, r.Mechs[0].Bw.Value, 1e-4f); Assert.AreEqual(10f, r.Mechs[1].Bw.Value, 1e-4f);
        }

        [Test]
        public void TheHash_SeesTheAntenna()
        {
            Assert.AreNotEqual(Solo(Antenna()).StateHash(), Solo(Loadout.Starter()).StateHash());
        }
    }
}
