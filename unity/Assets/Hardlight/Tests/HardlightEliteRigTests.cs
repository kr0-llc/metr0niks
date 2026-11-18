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
            Assert.AreEqual(14, parts.Length, "base, torso, two arms of two parts, four legs of two parts");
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
                Assert.AreEqual(14, rig.Root.GetComponentsInChildren<MeshRenderer>(true).Length - 1, "14 parts and the chest lamp");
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
                    if (r.transform.parent.name != "tell") Assert.AreEqual(HlLook.EnemyLayer, r.renderingLayerMask & (HlLook.ActorLayer | HlLook.EnemyLayer), "in the actor mask as an enemy");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }
    }
}
