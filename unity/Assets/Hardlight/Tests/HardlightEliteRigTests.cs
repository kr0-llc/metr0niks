using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // ASSET-075: the Elite walker's own body, the Riot Captain (kr0 2026-11-18). View only; no rule.
    public class HardlightEliteRigTests
    {
        static EnemyView Make(Transform parent) =>
            EnemyView.Make(parent, new Enemy { Id = 1, Kind = EnemyKind.Walker, Elite = true, R = HlTune.WalkerRadius * HlTune.EliteSize, H = HlTune.WalkerHeight * HlTune.EliteSize });

        [Test]
        public void TheRigDataIsAJointTreeWithEveryParentBeforeItsChildren()
        {
            var parts = EliteRigData.Parts;
            Assert.AreEqual(15, parts.Length, "base, torso, two arms of two parts, four legs of two parts, the spear (ASSET-076)");
            Assert.AreEqual(-1, parts[0].Parent);
            for (int i = 1; i < parts.Length; i++) Assert.That(parts[i].Parent, Is.InRange(0, i - 1), parts[i].Name);
            foreach (var p in parts) Assert.Contains(p.Glb, EliteRigData.Glbs);
            Assert.Greater(EliteRigData.HeightUnits, 1f);
            // the left side mirrors the right
            Assert.AreEqual(parts[EliteRigData.ThighFr].Pos.x, -parts[EliteRigData.ThighFl].Pos.x, 1e-4f);
            Assert.IsTrue(parts[EliteRigData.ThighFl].Mirror && !parts[EliteRigData.ThighFr].Mirror);
        }

        [Test]
        public void TheRamReadsAsRearBackThenDriveIn()
        {
            var start = ElitePose.Of(EState.Tell, HlTune.WalkerTell, 0f, 0f);
            var late = ElitePose.Of(EState.Tell, 0.02f, 0f, 0f);
            Assert.Less(late.TorsoPitch, start.TorsoPitch - 15f, "the torso rears back through the tell");
            Assert.Less(late.ArmRaise, -60f, "fists come up");
            Assert.AreEqual(0f, late.GaitMul, "it stands to wind up");
            var charge = ElitePose.Of(EState.Charge, 0.3f, 0f, 0f);
            Assert.Greater(charge.TorsoPitch, 15f, "into the plow");
            Assert.Greater(charge.GaitMul, 1f, "full stride");
            var walk = ElitePose.Of(EState.Hunt, 0f, 0f, 0f);
            Assert.AreEqual(1f, walk.GaitMul);
            Assert.Greater(ElitePose.Of(EState.Hunt, 0f, 0f, 2f).TorsoPitch, 20f, "Blackout: it sags");
            Assert.Less(ElitePose.Of(EState.Hunt, 0f, 0.5f, 0f).TorsoPitch, 0f, "a stagger reels it back");
        }

        // ---- GDD-D142: the Riot Captain's kit poses and sockets

        [Test]
        public void TheSpearTell_WindsTheLeftArmBack_ThenWhipsThrough()
        {
            var start = ElitePose.Of(EState.Spear, HlElite.SpearTell, 0f, 0f);
            var atLock = ElitePose.Of(EState.Spear, HlElite.SpearLock, 0f, 0f);
            var release = ElitePose.Of(EState.Spear, 0.001f, 0f, 0f);
            Assert.Less(atLock.ArmL, -120f, "wound back at the lock");
            Assert.Greater(release.ArmL, atLock.ArmL + 80f, "whips through on the release");
            Assert.AreEqual(ElitePose.CarryArmR, atLock.ArmR, "the gun arm stays carried");
            Assert.AreEqual(0f, start.GaitMul, "it stands to throw");
        }

        [Test]
        public void TheLock_SplaysAndHunkers_AndStaysLowWhileUp()
        {
            var tell = ElitePose.Of(EState.Lock, 0.01f, 0f, 0f);
            Assert.Greater(tell.Dig, 15f); Assert.Greater(tell.Drop, 0.05f); Assert.AreEqual(0f, tell.GaitMul);
            var up = ElitePose.Of(EState.Hunt, 0f, 0f, 0f, true); var free = ElitePose.Of(EState.Hunt, 0f, 0f, 0f);
            Assert.Greater(up.Drop, free.Drop, "lower while the lock is up"); Assert.AreEqual(1f, up.GaitMul, "it keeps walking");
        }

        [Test]
        public void TheSurge_PlantsTheSpear_FistsDown()
        {
            var p = ElitePose.Of(EState.Surge, 0.6f, 0f, 0f);
            Assert.Greater(p.TorsoPitch, 15f); Assert.Greater(p.ArmRaise, -40f, "fists down, not up"); Assert.AreEqual(0f, p.GaitMul);
        }

        [Test]
        public void TheGunYaw_TurnsTowardTheMech_Clamped()
        {
            var r = new Raid(HlTune.Seed, 1, false); var m = r.Mechs[0];
            var e = new Enemy { X = m.X, Z = m.Z - 20f, Head = 0f };   // facing +z, the mech straight ahead
            Assert.AreEqual(0f, EliteView.GunYaw(e, r), 0.5f);
            e.Head = Mathf.PI / 2f;                                  // facing +x: the mech is 90 degrees to its left
            Assert.AreEqual(-ElitePose.GunYawMax, EliteView.GunYaw(e, r), 0.01f);
            Assert.AreEqual(0f, EliteView.GunYaw(e, null));
        }

        [Test]
        public void TheKitSockets_FallBackToTheForearmTips()
        {
            bool muzzle = typeof(EliteRigData).GetField("GunMuzzle") != null, spear = typeof(EliteRigData).GetField("Spear") != null;
            if (!muzzle) Assert.AreEqual(EliteKitView.MuzzleFallback, EliteKitView.MuzzleSocket);
            if (!spear) Assert.AreEqual(EliteKitView.SpearFallback, EliteKitView.SpearSocket);
            Assert.Less(EliteKitView.MuzzleSocket.y, -0.2f, "toward the hand end of the forearm");
        }

        [Test]
        public void TheKitView_ShowsTheAimLine_InTheSpearTell_AndTheRingsInTheSurge()
        {
            if (!EliteRig.Ready) Assert.Ignore("the Elite GLBs are not in HlMeshRefs");
            var root = new GameObject("t").transform;
            try
            {
                var v = EliteView.Build(root, HlTune.WalkerHeight * HlTune.EliteSize, a => new Material(Shader.Find("Hidden/InternalErrorShader")));
                Assert.IsNotNull(v); Assert.IsNotNull(v.Kit.Muzzle); Assert.IsNotNull(v.Kit.SpearHold);
                var e = new Enemy { Id = 7, Kind = EnemyKind.Walker, Elite = true, K = new EliteKit { AimX = 10, AimY = 3, AimZ = 10 } };
                v.Kit.Tick(e, null, 0.016f);
                Assert.IsFalse(v.Kit.Aim.enabled); Assert.IsFalse(v.Kit.Pull.enabled);
                e.State = EState.Spear; v.Kit.Tick(e, null, 0.016f);
                Assert.IsTrue(v.Kit.Aim.enabled, "the red aim line");
                e.State = EState.Surge; e.T = HlElite.SurgeTime; v.Kit.Tick(e, null, 0.016f);
                Assert.IsTrue(v.Kit.Pull.enabled && v.Kit.Slam.enabled, "the pull and slam rings"); Assert.IsFalse(v.Kit.Aim.enabled);
                var r = new Raid(HlTune.Seed, 1, false); r.Spears.Add(new Spear { X = 1, Y = 2, Z = 3, Vx = 40, From = 7, Life = 1 });
                e.State = EState.Hunt; v.Kit.Tick(e, r, 0.016f);
                Assert.IsTrue(v.Kit.Flying.gameObject.activeSelf, "the thrown spear flies"); Assert.IsFalse(v.Kit.SpearHold.GetChild(0).gameObject.activeSelf, "the held spear hides");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void TheRiotCaptain_HasElbows_AndCarriesTheBreakerMinigun_ThatSpinsWhileItFires()
        {
            if (!EliteRig.Ready) Assert.Ignore("the Elite GLBs are not in HlMeshRefs");
            if (TripoKit.Get(TripoPart.Housing) == null || TripoKit.Get(TripoPart.Barrels) == null) Assert.Ignore("the Breaker minigun meshes are not in HlMeshRefs");
            var root = new GameObject("t").transform;
            try
            {
                var v = EliteView.Build(root, HlTune.WalkerHeight * HlTune.EliteSize, a => new Material(Shader.Find("Hidden/InternalErrorShader")));
                var rig = v.Rig;
                Assert.IsNotNull(rig.Elbows[0]); Assert.IsNotNull(rig.Elbows[1]);
                Assert.IsNotNull(rig.Gun); Assert.IsNotNull(rig.Barrels);
                Assert.AreSame(rig.Muzzle, v.Kit.Muzzle, "bolts and flash leave the barrel mouths");
                Assert.IsTrue(rig.Gun.IsChildOf(rig.Pivots[EliteRigData.ForearmR]), "the gun rides the right forearm");
                // at a walk the gun is carried forward: the forearm bent at the elbow, the muzzle ahead of the chest
                v.Apply(ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 0f, 0f, 0f, false, 0f);
                Assert.Greater(root.InverseTransformPoint(rig.Muzzle.position).z, root.InverseTransformPoint(rig.Torso.position).z + 0.2f * rig.Mpu, "the gun points forward");
                var fa = rig.Pivots[EliteRigData.ForearmR];
                Assert.Greater(Quaternion.Angle(rig.Rest[EliteRigData.ForearmR], fa.localRotation), 45f, "the elbow is bent");
                // the barrels spin up while it fires and run down after
                for (int i = 0; i < 30; i++) v.PoseGun(true, 0.02f);
                Assert.Greater(v.BarrelSpin, 1000f);
                for (int i = 0; i < 200; i++) v.PoseGun(false, 0.02f);
                Assert.AreEqual(0f, v.BarrelSpin, 0.01f);
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void ThePoseEases_InsteadOfSnapping()
        {
            var walk = ElitePose.Of(EState.Hunt, 0f, 0f, 0f); var tell = ElitePose.Of(EState.Tell, 0.01f, 0f, 0f);
            var half = ElitePose.Lerp(walk, tell, 0.5f);
            Assert.AreEqual((walk.ArmRaise + tell.ArmRaise) * 0.5f, half.ArmRaise, 0.001f);
            Assert.AreEqual((walk.ElbowR + tell.ElbowR) * 0.5f, half.ElbowR, 0.001f);
            Assert.Less(walk.ElbowR, -45f, "at a walk the gun arm is bent, carrying the gun forward");
        }

        [Test]
        public void AnEliteWithItsMeshesIsTheRiotCaptainAndWalks()
        {
            if (!EliteRig.Ready) Assert.Ignore("the Elite GLBs are not in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
            var root = new GameObject("t").transform;
            try
            {
                var v = Make(root);
                if (!TripoKit.Enabled) Assert.Ignore("Tripo look off");
                Assert.IsNotNull(v.EliteBody);
                Assert.IsFalse(v.HasEliteSkin, "no crest and slabs on the new body");
                var rig = v.EliteBody.Rig;
                int extra = (rig.Gun != null ? 2 : 0) + 4 * 2;   // kr0 2026-11-22: the minigun (housing, barrels); per arm an elbow drum, its lamp, a bicep piston and a shoulder drum
                Assert.AreEqual(15 + extra, rig.Root.GetComponentsInChildren<MeshRenderer>(true).Length - 1, "15 parts (the spear is one, ASSET-076), the joints and gun, and the chest lamp");
                // standing height about the sim's H
                var b = new Bounds(); bool any = false;
                foreach (var r in rig.Root.GetComponentsInChildren<MeshRenderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                Assert.That(b.max.y - root.position.y, Is.InRange(0.8f * HlTune.WalkerHeight * HlTune.EliteSize, 1.25f * HlTune.WalkerHeight * HlTune.EliteSize));
                // walking moves the legs; a tell raises the fists
                var thigh = rig.Pivots[EliteRigData.ThighFr]; var rest = thigh.localRotation;
                v.EliteBody.Apply(ElitePose.Of(EState.Hunt, 0f, 0f, 0f), 1f, 1f, 0f, false, 0f);
                Assert.Greater(Quaternion.Angle(rest, thigh.localRotation), 5f);
                var arm = rig.Pivots[EliteRigData.UpperArmR]; var armRest = arm.localRotation;
                v.EliteBody.Apply(ElitePose.Of(EState.Tell, 0.01f, 0f, 0f), 0f, 0f, 0f, false, 0f);
                Assert.Greater(Quaternion.Angle(armRest, arm.localRotation), 60f);
                foreach (var r in rig.Root.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.transform.parent.name != "tell" && r.transform.parent.name != "spear hold") Assert.AreEqual(HlLook.EnemyLayer, r.renderingLayerMask & (HlLook.ActorLayer | HlLook.EnemyLayer), "in the actor mask as an enemy");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
    }
}
