using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using Hardlight.Runtime.Feel;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Fix round W, item f (tech-artist): HlOutskirts, the map edge's ground skirt and two rings of blocky skyline cards. Budget (at most two
    // draw calls and 6k triangles, the web too), everything outside the grid, the cards 40 to 140 m tall in their rings, no collider, the
    // layout a pure function of the seed, quality low cheaper. Look only; nothing here is read by the sim.
    public class HardlightOutskirtsTests
    {
        const int W = 600, D = 480;   // the Foundry Belt's grid (DistrictProfile FoundryBelt: L 600, D 480)

        [SetUp] public void On() { LookProfile.SetAll(true); HlOutskirts.On = true; }
        [TearDown] public void Off() { LookProfile.SetAll(true); HlOutskirts.On = true; }

        [Test]
        public void Budget_TwoSubmeshes_AtMost6kTriangles_EverySeed()
        {
            var m = new Mesh();
            try
            {
                int most = 0, fewest = int.MaxValue;
                for (int seed = 1; seed <= 60; seed++)
                    foreach (bool low in new[] { false, true })
                    {
                        int tris = HlOutskirts.Fill(m, W, D, 1f, seed, low);
                        Assert.That(m.subMeshCount, Is.EqualTo(HlOutskirts.Draws), "one draw for the skirt, one for the cards");
                        Assert.That(tris, Is.LessThanOrEqualTo(HlOutskirts.MaxTris), $"seed {seed} low {low}");
                        Assert.That(m.GetTriangles(0).Length / 3, Is.EqualTo(8), "the skirt: four trapezoids");
                        Assert.That(m.GetTriangles(1).Length / 3, Is.GreaterThan(400), $"seed {seed}: a real skyline");
                        Assert.That(m.indexFormat, Is.EqualTo(UnityEngine.Rendering.IndexFormat.UInt16), "a 16-bit index buffer (the web)");
                        if (!low) { most = Mathf.Max(most, tris); fewest = Mathf.Min(fewest, tris); }
                    }
                Debug.Log($"outskirts: {fewest}..{most} triangles (desktop and web), seeds 1-60");
                // quality low: ring 1 only, no stepped tops
                int hi = HlOutskirts.Fill(m, W, D, 1f, 4242, false), lo = HlOutskirts.Fill(m, W, D, 1f, 4242, true);
                Assert.That(lo, Is.LessThan(hi * 0.7f), "quality low is cheaper");
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void Cards_SitOutsideTheGrid_InTheirRings_40To140mTall()
        {
            var m = new Mesh();
            try
            {
                foreach (int seed in new[] { 1, 7, 4242 })
                {
                    HlOutskirts.Fill(m, W, D, 2f, seed, false);
                    var v = m.vertices; var cards = m.GetTriangles(1); var skirt = m.GetTriangles(0);
                    var seen = new HashSet<int>(cards);
                    float top = float.MinValue;
                    foreach (int i in seen)
                    {
                        var p = v[i];
                        float ox = Mathf.Max(Mathf.Max(-p.x, p.x - W), 0f), oz = Mathf.Max(Mathf.Max(-p.z, p.z - D), 0f);
                        float outBy = Mathf.Max(ox, oz);
                        Assert.That(outBy, Is.GreaterThanOrEqualTo(HlOutskirts.Ring1In - 0.01f), $"seed {seed}: a card vertex {p} at least {HlOutskirts.Ring1In} m past the edge");
                        Assert.That(outBy, Is.LessThanOrEqualTo(HlOutskirts.Ring2Out + 0.01f), $"seed {seed}: and inside ring 2");
                        Assert.That(p.y, Is.InRange(2f - 0.06f, 2f + HlOutskirts.MaxHeight), "street to 140 m");
                        top = Mathf.Max(top, p.y);
                    }
                    Assert.That(top - 2f, Is.GreaterThan(HlOutskirts.Ring2Lo), "some towers rise over ring 2's floor");
                    // every box's roof is at least the ring's low height over the street: a card top (normal up) sits 40 m or more up
                    var n = m.normals;
                    for (int t = 0; t < cards.Length; t += 3)
                        if (n[cards[t]].y > 0.9f) Assert.That(v[cards[t]].y - 2f, Is.GreaterThanOrEqualTo(HlOutskirts.Ring1Lo - 0.01f), "a card roof");
                    // the skirt: at the street (a hair under), outside or on the grid's rect, reaching SkirtOut
                    float far = 0f;
                    foreach (int i in skirt)
                    {
                        var p = v[i];
                        Assert.That(p.y, Is.EqualTo(2f - 0.05f).Within(1e-4f));
                        Assert.That(p.x <= 0f || p.x >= W || p.z <= 0f || p.z >= D, Is.True, $"skirt vertex {p} not inside the grid");
                        far = Mathf.Max(far, Mathf.Max(-p.x, p.x - W));
                        Assert.That(n[i], Is.EqualTo(Vector3.up));
                    }
                    Assert.That(far, Is.EqualTo(HlOutskirts.SkirtOut).Within(0.01f));
                    // the skirt faces up: its triangles wind clockwise seen from above (Unity's front face)
                    for (int t = 0; t < skirt.Length; t += 3)
                        Assert.That(Vector3.Cross(v[skirt[t + 1]] - v[skirt[t]], v[skirt[t + 2]] - v[skirt[t]]).y, Is.GreaterThan(0f), "skirt triangle faces up");
                    // every card face winds toward its normal
                    for (int t = 0; t < cards.Length; t += 3)
                        Assert.That(Vector3.Dot(Vector3.Cross(v[cards[t + 1]] - v[cards[t]], v[cards[t + 2]] - v[cards[t]]), n[cards[t]]), Is.GreaterThan(0f), "card face toward its normal");
                }
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void Layout_IsAPureFunctionOfTheSeed()
        {
            Mesh a = new Mesh(), b = new Mesh();
            try
            {
                HlOutskirts.Fill(a, W, D, 1f, 4242, false); HlOutskirts.Fill(b, W, D, 1f, 4242, false);
                CollectionAssert.AreEqual(a.vertices, b.vertices, "both co-op machines draw the same skyline");
                HlOutskirts.Fill(b, W, D, 1f, 4243, false);
                CollectionAssert.AreNotEqual(a.vertices, b.vertices, "another seed, another skyline");
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void Built_HasNoCollider_NoShadow_TwoMaterials_InTheFacadeKind()
        {
            var go = new GameObject("fog"); var o = go.AddComponent<HlOutskirts>();
            try
            {
                o.Init(null, null);
                o.BuildFor(W, D, 1f, 4242, false);
                var root = o.Root;
                Assert.That(root, Is.Not.Null); Assert.That(o.Mesh, Is.Not.Null);
                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty, "no collider: nothing to walk or shoot");
                var mr = root.GetComponent<MeshRenderer>();
                Assert.That(mr.sharedMaterials.Length, Is.EqualTo(HlOutskirts.Draws));
                Assert.That(mr.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off)); Assert.That(mr.receiveShadows, Is.False);
                var cards = mr.sharedMaterials[1];
                Assert.That(cards, Is.Not.Null, "Hardlight/InkLit resolves");
                Assert.That(cards.shader.name, Is.EqualTo("Hardlight/InkLit"), "the ink look: lines, wash, fog");
                Assert.That(cards.GetFloat("_FacadeKind"), Is.EqualTo(HlOutskirts.FacadeKind), "the far facade kind");
                Assert.That(cards.GetFloat("_SeeThrough"), Is.EqualTo(0f));
                Assert.That(mr.sharedMaterials[0].GetFloat("_FacadeKind"), Is.EqualTo(0f), "the skirt is plain ground");
                Assert.That(cards.shaderKeywords, Is.Empty, "no keyword, no variant");
                // no raid: LateUpdate hides it (op 2 only)
                var t = typeof(HlOutskirts).GetMethod("LateUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                t.Invoke(o, null);
                Assert.That(root.activeSelf, Is.False, "no Foundry raid: no outskirts");
            }
            finally
            {
                if (o.Root != null) { var mr = o.Root.GetComponent<MeshRenderer>(); foreach (var mat in mr.sharedMaterials) if (mat != null) Object.DestroyImmediate(mat); }
                if (o.Root != null && o.Root.GetComponent<MeshFilter>().sharedMesh != null) Object.DestroyImmediate(o.Root.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(go);
            }
        }
    }
}
