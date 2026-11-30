using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // P3 look (Undercity polish round, deep playtest DP-16): nothing big right at the lens (`look lensnear`: a unit within EnemyView.NearLens draws
    // only its shadow; the near plane moves out, never past the world or into the mech) and the lens never inside the Juggernaut (`look bosslift`:
    // the view lifts over a big body, the mech kept in frame). Pure rules only.
    public class HardlightLensFadeTests
    {
        [SetUp] public void Up() => LookProfile.SetAll(true);
        [TearDown] public void Down() => LookProfile.SetAll(true);

        [Test]
        public void Switches_OnByDefault_OffInLookOld()
        {
            Assert.IsTrue(LookProfile.LensNear && LookProfile.BossLift);
            LookProfile.SetAll(false); Assert.IsFalse(LookProfile.LensNear || LookProfile.BossLift);
            LookProfile.Set("lensnear", true); LookProfile.Set("bosslift", true);
            Assert.That(LookProfile.Describe(), Does.Contain("lensnear on").And.Contain("bosslift on"));
        }

        [Test]
        public void NearLens_HidesWithin8m_ShowsPast9AndAHalf()
        {
            var body = new Bounds(new Vector3(0f, 10f, 0f), new Vector3(3f, 1.5f, 3f));
            Assert.IsTrue(EnemyView.NearLensWant(new Vector3(0f, 10f, 9f), body, false), "1.5 m half depth: 7.5 m from the lens");
            Assert.IsFalse(EnemyView.NearLensWant(new Vector3(0f, 10f, 10f), body, false), "8.5 m: drawn");
            Assert.IsTrue(EnemyView.NearLensWant(new Vector3(0f, 10f, 10f), body, true), "hidden stays hidden to 9.5 m");
            Assert.IsFalse(EnemyView.NearLensWant(new Vector3(0f, 10f, 11.5f), body, true), "10 m: back");
            Assert.AreEqual(8f, EnemyView.NearLens, 1e-6f);
        }

        [Test]
        public void NearPlane_OutTo8m_NeverIntoTheMechOrTheWorld()
        {
            Assert.AreEqual(ChaseCamera.NearMax, ChaseCamera.NearPlane(30f, 100f), 1e-5f, "a TopDown lens 30 m off the mech, open air");
            Assert.AreEqual(10f - ChaseCamera.NearMechClear, ChaseCamera.NearPlane(10f, 100f), 1e-5f, "a lens 10 m off the mech's pivot keeps the mech whole");
            Assert.LessOrEqual(ChaseCamera.NearPlane(30f, 5f), 5f * ChaseCamera.NearWorldK + 1e-5f, "a wall 5 m ahead keeps its face");
            Assert.AreEqual(ChaseCamera.NearBase, ChaseCamera.NearPlane(3f, 100f), 1e-5f, "a lens pulled onto the mech: the old near plane");
            Assert.AreEqual(ChaseCamera.NearBase, ChaseCamera.NearPlane(30f, 0f), 1e-5f, "a lens in a wall: the old near plane");
        }

        [Test]
        public void NearPlane_NeverSlicesAPartnerMechOrTheBossHull()
        {
            var lens = new Vector3(0f, 20f, 0f);
            var partner = new List<CamBlocker> { new CamBlocker { Base = new Vector3(0f, 12f, 6f), R = 2f, H = 10f } };   // a co-op mech 4 m off the lens
            float d = ChaseCamera.NearestBody(lens, null, null, partner);
            Assert.AreEqual(4f, d, 1e-4f);
            Assert.LessOrEqual(ChaseCamera.NearPlane(30f, 100f, d), d * ChaseCamera.NearWorldK + 1e-5f, "the partner keeps its front");
            var hull = new List<CamBlocker> { new CamBlocker { Base = new Vector3(0f, 0f, 9f), R = 3f, H = 24f } };      // the Juggernaut (and its raised arms), 6 m off the lens
            var arm = new List<Bounds> { new Bounds(new Vector3(0f, 20f, 5f), new Vector3(2f, 2f, 2f)) };                // a limb 4 m off
            Assert.AreEqual(6f, ChaseCamera.NearestBody(lens, hull, null, null), 1e-4f);
            Assert.AreEqual(4f, ChaseCamera.NearestBody(lens, hull, arm, null), 1e-4f);
            Assert.LessOrEqual(ChaseCamera.NearPlane(30f, 100f, ChaseCamera.NearestBody(lens, hull, arm, null)), 4f * ChaseCamera.NearWorldK + 1e-5f);
            Assert.AreEqual(ChaseCamera.NearMax, ChaseCamera.NearPlane(30f, 100f, ChaseCamera.NearestBody(lens, null, null, null)), 1e-5f, "nothing near: out to 8 m");
            Assert.AreEqual(0f, ChaseCamera.BodyDistance(new Vector3(0f, 5f, 9f), hull[0]), 1e-5f, "inside: 0");
        }

        [Test]
        public void NearBodies_AreEveryLiveMech()
        {
            var r = new Hardlight.Sim.Raid(Hardlight.Sim.HlTune.Seed, 1, waves: false);
            var into = new List<CamBlocker>();
            ChaseCamera.FillNearBodies(r, into);
            Assert.AreEqual(r.Mechs.Count, into.Count);
            Assert.Greater(into[0].R, Hardlight.Sim.HlTune.MechRadius);
        }

        [Test]
        public void WorldDepth_SeesTheFloorAtTheFrameBottom()
        {
            // a chase lens 2 m over the floor, level: the frame's bottom corners reach the floor a few metres out
            var rot = Quaternion.Euler(0f, 0f, 0f);
            float d = ChaseCamera.WorldDepth(new Vector3(0f, 2f, 0f), rot, 60f, 16f / 9f, null, 0f, 12f);
            Assert.Less(d, 4f, "the floor is about 3.5 m out at the bottom edge");
            Assert.LessOrEqual(ChaseCamera.NearPlane(30f, d), d * ChaseCamera.NearWorldK + 1e-5f);
            // the TopDown lens 23 m up: the floor is past the near plane's reach
            float top = ChaseCamera.WorldDepth(new Vector3(0f, 23f, 0f), Quaternion.Euler(40f, 0f, 0f), 52f, 16f / 9f, null, 0f, 12f);
            Assert.AreEqual(12f, top, 1e-4f);
        }

        [Test]
        public void LiftOver_ClearsABodyBetweenTheLensAndTheMech()
        {
            var pivot = new Vector3(0f, 4f, 0f);
            var blockers = new List<CamBlocker>(); var boxes = new List<Bounds>();
            Assert.AreEqual(0f, ChaseCamera.LiftOver(pivot, 40f, 0f, 0f, 30f, blockers, boxes), "nothing in the way: no lift");
            // the Juggernaut 10 m behind the mech, 14 m tall, 5 m round: the TopDown view (40 down, 30 m back) runs through it
            blockers.Add(new CamBlocker { Base = new Vector3(0f, 0f, -10f), R = 5f, H = 14f });
            Assert.IsTrue(ChaseCamera.SegmentBlocked(pivot, ChaseCamera.ViewDir(40f, 0f, 0f, 30f), 30f, blockers, boxes));
            float lift = ChaseCamera.LiftOver(pivot, 40f, 0f, 0f, 30f, blockers, boxes);
            Assert.Greater(lift, 0f);
            Assert.LessOrEqual(40f + lift, ChaseCamera.LiftMaxPitch);
            Assert.IsFalse(ChaseCamera.SegmentBlocked(pivot, ChaseCamera.ViewDir(40f + lift, 0f, 0f, 30f), 30f, blockers, boxes), "the lifted view is clear");
        }

        [Test]
        public void LiftOver_TheBossRoundTheMech_TakesTheLensOverItsHead()
        {
            var pivot = new Vector3(0f, 4f, 0f);
            var blockers = new List<CamBlocker> { new CamBlocker { Base = Vector3.zero, R = 10f, H = 12f } };   // melee: the mech inside its reach, a wall 12 m back
            Assert.IsTrue(ChaseCamera.SegmentBlocked(pivot, ChaseCamera.ViewDir(40f, 0f, 0f, 12f), 12f, blockers, null), "the plain lens sits in the body");
            float lift = ChaseCamera.LiftOver(pivot, 40f, 0f, 0f, 12f, blockers, new List<Bounds>());
            var end = pivot + ChaseCamera.ViewDir(40f + lift, 0f, 0f, 12f) * 12f;
            Assert.Greater(lift, 0f);
            Assert.IsTrue(end.y > 12f || new Vector2(end.x, end.z).magnitude > 10f, "the lens ends outside the body: " + end);
        }

        [Test]
        public void Follow_ABodyRightBehindTheMech_LiftsTheLensOverIt_InsteadOfOntoTheMech()
        {
            var go = new GameObject("lift test"); var camGo = new GameObject("lift cam");
            try
            {
                var cc = go.AddComponent<ChaseCamera>(); cc.Cam = camGo.AddComponent<Camera>();
                cc.Distance = 19f; cc.Height = 4f; cc.Shoulder = 0f; cc.Yaw = 0f; cc.Pitch = 0f;
                var feet = Vector3.zero;
                cc.Blockers.Add(new CamBlocker { Base = feet + new Vector3(0, 0, -4f), R = 1.5f, H = 10f });   // the HardlightCameraViewTests body: the plain pull-in lands on the mech
                cc.SnapLens(); cc.Follow(feet, null, 1f);
                var lens = cc.Cam.transform.position;
                Assert.Greater(cc.Lift, 0f, "lifted");
                Assert.Greater(Vector3.Distance(lens, feet + Vector3.up * 4f), ChaseCamera.LiftKeep, "never on the mech's back: " + lens);
                Assert.Greater(lens.y, 10f, "over the body's top: " + lens);
                Assert.Greater(Vector3.Dot(cc.Cam.transform.forward, (feet + Vector3.up * 4f - lens).normalized), 0.95f, "the mech stays in frame");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); }
        }
    }
}
