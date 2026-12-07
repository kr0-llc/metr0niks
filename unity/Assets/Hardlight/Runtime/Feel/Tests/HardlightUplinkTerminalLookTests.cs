using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Uplink terminal's look (QA U2, 2026-12-07): the lock slabs follow the relays, the lamp blinks under 1 Hz, the node adds no collider
    // and stays a handful of draw calls.
    public class HardlightUplinkTerminalLookTests
    {
        [Test] public void LockSlabs_FollowTheRelays_AndCap()
        {
            Assert.AreEqual(0, DistrictView.LockCount(0));
            Assert.AreEqual(3, DistrictView.LockCount(3));
            Assert.AreEqual(DistrictView.TerminalMaxLocks, DistrictView.LockCount(40));
            Assert.AreEqual(0, DistrictView.LocksLit(0, 0));
            Assert.AreEqual(2, DistrictView.LocksLit(4, 2));
            Assert.AreEqual(DistrictView.TerminalMaxLocks, DistrictView.LocksLit(40, 40));
            Assert.AreEqual(0, DistrictView.LocksLit(4, -1));
        }

        [Test] public void TheLamp_BlinksSlowly_AndHoldsWhenCalm()
        {
            Assert.Less(DistrictView.TerminalLampHz, 1f);
            Assert.AreEqual(DistrictView.LampGlow(null, 0.1f, false), DistrictView.LampGlow(null, 0.9f, false), "dim before the point lights");
            Assert.AreEqual(DistrictView.LampGlow(null, 0f, true), DistrictView.LampGlow(null, 0f, true));
        }

        [Test] public void TheNode_HasNoColliders_AndFewRenderers()
        {
            var r = new Raid(HlTune.Seed, 1, true, HlTune.Seed, null, null, 1);
            var dv = new GameObject("district").AddComponent<DistrictView>(); dv.LocalIdx = 0;
            try
            {
                dv.TickExtract(r, null, 0f);
                Assert.IsTrue(dv.TerminalShown);
                Assert.AreEqual(0, dv.GetComponentsInChildren<Collider>().Length);
                Assert.LessOrEqual(dv.GetComponentsInChildren<MeshRenderer>().Length, 8 + DistrictView.TerminalMaxLocks + 2);
                Assert.AreEqual(DistrictView.LockCount(r.RelaysPlaced), dv.LockSlabCount);
                Assert.AreEqual(DistrictView.LocksLit(r.RelaysPlaced, r.RelaysSpliced), dv.LockSlabsLit);
            }
            finally { Object.DestroyImmediate(dv.gameObject); }
        }
    }
}
