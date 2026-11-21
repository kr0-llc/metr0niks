using NUnit.Framework;
using UnityEngine;
using Hardlight.Runtime;

namespace Hardlight.Tests
{
    // ASSET-051 r5 (kr0 keep 2026-11-21): the Breaker wears the kept pelvis and legs, seated as in
    // art/characters/breaker/canon/assembled-r5-4-views.jpg.
    public class HardlightBreakerR5Tests
    {
        GameObject root;
        [TearDown] public void Down() { if (root != null) Object.DestroyImmediate(root); }

        Hardlight.InkKit.Breaker Build()
        {
            if (!TripoKit.Available(TripoPart.BreakerPelvis) || !TripoKit.Available(TripoPart.BreakerR5Thigh) || !TripoKit.Available(TripoPart.BreakerR5Shin))
                Assert.Ignore("the r5 GLBs are not in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs)");
            root = new GameObject("r5 test");
            var b = Hardlight.InkKit.Breaker.Build(root.transform);
            TripoRig.Attach(b);
            b.Hips.localPosition = new Vector3(0, b.HipHeight, 0);   // the rest pose LateUpdate would set
            return b;
        }

        Bounds Of(string name, int which = 0)
        {
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
                if (r.enabled && r.name == name && n++ == which) return r.bounds;
            Assert.Fail("no renderer " + name);
            return default;
        }

        [Test] public void FeetOnTheGround_AndTheMechIsBreakerHeight()
        {
            var b = Build();
            Assert.AreEqual(TripoRig.R5.HipHeight(Of("tripo torso").size.y), b.HipHeight, 1e-3f, "the hips sit at the r5 height for this torso");
            Assert.AreEqual(0f, Of("tripo shin mesh", 0).min.y, 0.03f, "left sole on the ground");
            Assert.AreEqual(0f, Of("tripo shin mesh", 1).min.y, 0.03f, "right sole on the ground");
            Assert.AreEqual(ActorViews.BreakerHeight, Of("tripo torso").max.y, 0.05f, "the r5 Breaker stands BreakerHeight tall");
        }

        [Test] public void TorsoSeatsOnThePelvis_AndTheLegsAreCentred()
        {
            Build();
            var pelvis = Of("tripo pelvis mesh"); var torso = Of("tripo torso");
            Assert.AreEqual(0f, pelvis.center.x, 0.03f, "the pelvis is centred between the legs");
            Assert.AreEqual(-Of("tripo thigh mesh", 0).center.x, Of("tripo thigh mesh", 1).center.x, 0.03f, "the legs mirror each other");
            Assert.Less(torso.min.y, pelvis.max.y, "the torso's waist beds into the pelvis (no gap)");
            Assert.Greater(torso.min.y, pelvis.max.y - 0.4f, "and does not sink through it");
        }

        // Quality pass 2026-11-21 (kr0: the shoulder did not match the concept; the knee and hip overlapped oddly).
        [Test] public void BothShouldersWearAPauldron_AndTheMinigunHangsUnderIt()
        {
            Build();
            MeshFilter torso = null, gun = null;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(false))
            {
                if (f.name == "tripo torso") torso = f;
                if (f.name == "tripo minigun") gun = f;
            }
            Assert.IsNotNull(torso); Assert.IsNotNull(gun);
            var b = torso.sharedMesh.bounds;
            StringAssert.Contains("two pauldrons", torso.sharedMesh.name);
            Assert.AreEqual(b.max.z - TripoRig.PauldronMirrorZ, TripoRig.PauldronMirrorZ - b.min.z, 0.03f, "the mirrored pauldron reaches as far out as the original");
            float top = float.MinValue; var v = gun.sharedMesh.vertices;
            foreach (var i in gun.sharedMesh.triangles) top = Mathf.Max(top, v[i].y);   // the drawn corners (the cut mesh keeps every vertex)
            Assert.LessOrEqual(top, TripoRig.GunShoulderCutY + 0.08f, "the arm's own shoulder plate and disc are cut off");
        }

        [Test] public void EachKneeAndHipHasAJointDrum()
        {
            Build();
            int knees = 0, hips = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(false))
            {
                if (t.name == "tripo knee drum") knees++;
                if (t.name == "tripo hip drum") hips++;
            }
            Assert.AreEqual(2, knees); Assert.AreEqual(2, hips);
        }
    }
}
