using System.Diagnostics;
using Hardlight.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // Netsight's hologram on the district columns (review round 1, item 4): closing never re-meshes, even after a chunk broke while the map
    // was open. The district is faked as "column x,z" children with street materials; a re-mesh is faked the way DistrictView does it
    // (fresh street material arrays on that column). One rule per test.
    public class HardlightColumnSwapTests
    {
        GameObject root; Material holo, a, b, c;

        [SetUp]
        public void Make()
        {
            var sh = Shader.Find("Hidden/InternalErrorShader");
            holo = new Material(sh) { name = "holo" }; a = new Material(sh) { name = "a" }; b = new Material(sh) { name = "b" }; c = new Material(sh) { name = "c" };
            root = new GameObject("district");
            for (int i = 0; i < 400; i++) Column(i, a, b);
        }

        [TearDown]
        public void Drop() { Object.DestroyImmediate(root); foreach (var m in new[] { holo, a, b, c }) Object.DestroyImmediate(m); }

        MeshRenderer Column(int i, params Material[] mats)
        {
            var go = new GameObject($"column {i},0"); go.transform.SetParent(root.transform, false);
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats; return mr;
        }

        MeshRenderer Col(int i) => root.transform.GetChild(i).GetComponent<MeshRenderer>();

        [Test]
        public void OpeningPutsTheHologramOnEveryColumn()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            Assert.AreEqual(400, s.Columns);
            foreach (var m in Col(7).sharedMaterials) Assert.AreSame(holo, m);
        }

        [Test]
        public void ClosingPutsTheStreetBack()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo); s.End();
            CollectionAssert.AreEqual(new[] { a, b }, Col(7).sharedMaterials);
        }

        [Test]
        public void AColumnReMeshedWhileOpenGetsTheHologramAgainOnTheNextSync()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            Col(3).sharedMaterials = new[] { c, a, b };          // a chunk broke: DistrictView re-meshed this column with street materials
            Assert.AreEqual(1, s.Sync());
            foreach (var m in Col(3).sharedMaterials) Assert.AreSame(holo, m);
        }

        [Test]
        public void ClosingAfterAChunkBrokeRestoresTheNewStreetNotTheOld()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            Col(3).sharedMaterials = new[] { c, a, b }; s.Sync();
            s.End();
            CollectionAssert.AreEqual(new[] { c, a, b }, Col(3).sharedMaterials);
            CollectionAssert.AreEqual(new[] { a, b }, Col(4).sharedMaterials);
        }

        [Test]
        public void AColumnReMeshedOnTheClosingFrameKeepsItsFreshStreet()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            Col(5).sharedMaterials = new[] { c };                  // re-meshed after the last Sync, before the close
            s.End();
            CollectionAssert.AreEqual(new[] { c }, Col(5).sharedMaterials);
        }

        [Test]
        public void AColumnMadeWhileOpenIsPickedUpAndRestored()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            var fresh = Column(400, b, c); s.Sync();
            Assert.AreSame(holo, fresh.sharedMaterial);
            s.End();
            CollectionAssert.AreEqual(new[] { b, c }, fresh.sharedMaterials);
        }

        [Test]
        public void NonColumnChildrenAreLeftAlone()
        {
            var piece = new GameObject("piece 3"); piece.transform.SetParent(root.transform, false);
            var mr = piece.AddComponent<MeshRenderer>(); mr.sharedMaterials = new[] { c };
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            Assert.AreSame(c, mr.sharedMaterial);
        }

        [Test]
        public void CloseAfterABreakStaysUnderTheBudget()
        {
            var s = new ColumnSwap(); s.Begin(root.transform, holo);
            for (int i = 0; i < 12; i++) Col(i * 30).sharedMaterials = new[] { c, b };
            s.Sync();
            var w = Stopwatch.StartNew(); s.End(); w.Stop();
            Assert.Less(w.Elapsed.TotalMilliseconds, NetsightView.SlowSetOpenMs, "400 columns, 12 re-meshed while open");
        }
    }
}
