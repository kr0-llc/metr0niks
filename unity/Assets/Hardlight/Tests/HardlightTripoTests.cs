using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The Tripo ink meshes in the views (juicer, 2026-11-02): the mount maths, the F1 switch and the texture cap.
    // View logic only; nothing here touches a rule.
    public class HardlightTripoTests
    {
        sealed class FakeView : ITripoView { public int Calls; public bool Last; public void ApplyTripo(bool on) { Calls++; Last = on; } }

        bool enabledBefore;
        [SetUp] public void Before() { enabledBefore = TripoKit.Enabled; }
        [TearDown] public void After() { TripoKit.Set(enabledBefore); }

        // a 2 x 4 x 6 box centred on the origin, standing in for a mesh
        static TripoAsset Box()
        {
            var m = new Mesh();
            var v = new Vector3[8];
            for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -2 : 2, (i & 4) == 0 ? -3 : 3);
            m.vertices = v;
            m.RecalculateBounds();
            return new TripoAsset { Name = "box", Mesh = m };
        }

        [Test]
        public void Mount_PutsThePivotFractionAtTheTarget()
        {
            var a = Box(); var parent = new GameObject("p").transform;
            var target = new Vector3(1, 2, 3);
            var go = TripoKit.Mount(parent, a, 90f, 0.5f, new Vector3(0.5f, 0f, 0.5f), target, new Material(Shader.Find("Hidden/InternalErrorShader")), "m");
            // the bottom centre of the turned box is the mesh's (0, -2, 0)
            var at = parent.InverseTransformPoint(go.transform.TransformPoint(new Vector3(0, -2, 0)));
            Assert.That((at - target).magnitude, Is.LessThan(1e-4f));
            Object.DestroyImmediate(parent.gameObject);
        }

        [Test]
        public void Point_MatchesWhereTheMeshCornerLands()
        {
            var a = Box(); var parent = new GameObject("p").transform;
            var target = new Vector3(-2, 1, 0.5f);
            float yaw = 90f, scale = 0.7f;
            var go = TripoKit.Mount(parent, a, yaw, scale, new Vector3(0.5f, 0f, 0.5f), target, new Material(Shader.Find("Hidden/InternalErrorShader")), "m");
            var predicted = TripoKit.Point(a, yaw, scale, new Vector3(0.5f, 0f, 0.5f), target, new Vector3(1f, 1f, 1f));
            // the oriented max corner in the mesh's own frame is the inverse turn of (max x, max y, max z)
            var o = TripoKit.Oriented(a, yaw);
            var corner = Quaternion.Inverse(Quaternion.Euler(0, yaw, 0)) * o.max;
            var landed = parent.InverseTransformPoint(go.transform.TransformPoint(corner));
            Assert.That((landed - predicted).magnitude, Is.LessThan(1e-4f));
            Object.DestroyImmediate(parent.gameObject);
        }

        [Test]
        public void Toggle_FlipsTheFlagAndTellsEveryView()
        {
            var v = new FakeView(); TripoKit.Register(v);
            TripoKit.Set(true);
            TripoKit.Toggle();
            Assert.That(TripoKit.Enabled, Is.False);
            Assert.That(v.Last, Is.False);
            TripoKit.Toggle();
            Assert.That(v.Last, Is.True);
            Assert.That(v.Calls, Is.EqualTo(3));
            TripoKit.Unregister(v);
            TripoKit.Toggle();
            Assert.That(v.Calls, Is.EqualTo(3), "an unregistered view hears nothing");
        }

        [Test]
        public void Textures_AreShrunkToTheCap()
        {
            foreach (TripoPart p in System.Enum.GetValues(typeof(TripoPart)))
            {
                var a = TripoKit.Get(p);
                Assert.That(a, Is.Not.Null, p + " should load from Resources/Meshes");
                Assert.That(a.Mesh.vertexCount, Is.GreaterThan(1000), p + " is a real mesh");
                Assert.That(a.Tex, Is.Not.Null, p + " keeps its baked ink texture");
                Assert.That(a.Tex.width, Is.LessThanOrEqualTo(TripoKit.TextureSize), p + " texture is over the cap");
            }
        }

        [Test]
        public void EveryMesh_IsNormalisedToOneAcrossItsLongestSide()
        {
            foreach (TripoPart p in System.Enum.GetValues(typeof(TripoPart)))
            {
                var s = TripoKit.Get(p).Mesh.bounds.size;
                Assert.That(Mathf.Max(s.x, Mathf.Max(s.y, s.z)), Is.EqualTo(1f).Within(0.02f), p + " (the mounts scale from 1.0)");
            }
        }

        [Test]
        public void TimORig_BuildsAndTogglesCleanly()
        {
            var b = Hardlight.InkKit.Breaker.Build(null);
            var rig = TripoRig.Attach(b, 0, "tim-o");
            Assert.That(rig.Built, Is.True, "Tim-o modular TripoRig should build from HlMeshRefs");
            TripoKit.Set(true);
            Assert.That(rig.Showing, Is.True);
            TripoKit.Set(false);
            Assert.That(rig.Showing, Is.False);
            Object.DestroyImmediate(b.gameObject);
        }
    }
}
