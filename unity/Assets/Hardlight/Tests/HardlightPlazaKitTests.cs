using System;
using System.Collections.Generic;
using System.IO;
using Hardlight.Gen;
using Hardlight.Runtime;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Hardlight.Tests
{
    // The street kit on the uplink area's breakables (GDD-D121, ASSET-050): the fit table (pure) and the view that mounts the meshes. One rule per test.
    // No Unity process was run for these when they were written (the three-Editor cap): the integrator runs them with the full suite.
    public class HardlightPlazaKitTests
    {
        // ---- the table

        [Test]
        public void EverySlot_HasAnEntry_AMeshOrAnExplicitFallback()
        {
            Assert.AreEqual(Enum.GetValues(typeof(KitSlot)).Length, PlazaKitTable.Count);
            foreach (KitSlot s in Enum.GetValues(typeof(KitSlot)))
            {
                var f = PlazaKitTable.Of(s);
                if (f.HasMesh)
                {
                    Assert.Greater(f.NatX, 0f, $"{s}"); Assert.Greater(f.NatY, 0f, $"{s}"); Assert.Greater(f.NatZ, 0f, $"{s}");
                    Assert.Greater(f.TarX, 0f, $"{s}"); Assert.Greater(f.TarY, 0f, $"{s}"); Assert.Greater(f.TarZ, 0f, $"{s}");
                }
                else Assert.IsNotEmpty(f.Why, $"{s}: a slot with no mesh says why");
            }
        }

        [Test]
        public void EveryPropKind_MapsToASlot()
        {
            foreach (PropKind k in Enum.GetValues(typeof(PropKind))) Assert.AreEqual(k.ToString(), PlazaKitTable.SlotOf(k).ToString(), $"{k}");
            Assert.AreEqual(KitSlot.Ambulance, PlazaKitTable.SlotOf(PropKind.Ambulance));
            Assert.AreEqual(KitSlot.Patrol, PlazaKitTable.SlotOf(PropKind.Patrol));
        }

        // The scale of each mesh stays close to 1, the scaled height is under section 11's cap, and the long side is near the box's.
        [Test]
        public void TheFit_KeepsScalesNearOne_HeightsUnderTheCap_AndFootprintsOnTheBox()
        {
            foreach (KitSlot s in Enum.GetValues(typeof(KitSlot)))
            {
                var f = PlazaKitTable.Of(s); if (!f.HasMesh) continue;
                foreach (float k in new[] { f.ScaleX, f.ScaleY, f.ScaleZ }) Assert.That(k, Is.InRange(0.5f, 2f), $"{s}");
                Assert.LessOrEqual(f.TarY, f.MaxHeight + 0.01f, $"{s} height"); Assert.GreaterOrEqual(f.TarY, 0.5f * f.MaxHeight, $"{s} height");
                if (f.BoxLong > 0f) Assert.AreEqual(f.BoxLong, f.LongAxisX ? f.TarX : f.TarZ, 0.15f * f.BoxLong, $"{s} long side");
            }
            Assert.AreEqual(5f / 6f, PlazaKitTable.Of(KitSlot.TrainCar).ScaleY, 0.01f, "the m3 metroliner car is 6 m tall, scaled to 5");
            Assert.AreEqual(5f / 6.4f, PlazaKitTable.Of(KitSlot.TrainCar).ScaleX, 0.01f, "and 6.4 m wide, scaled to 5");
        }

        // Section 11's vehicle slot is 10 m long and at most 5 m wide: the m3 patrol car (6.5 m wide) is scaled into it, the ambulance fits as it is.
        [Test]
        public void TheVehicles_FitSectionElevensSlot()
        {
            foreach (var s in new[] { KitSlot.Patrol, KitSlot.Ambulance })
            {
                var f = PlazaKitTable.Of(s);
                Assert.LessOrEqual(f.TarX, 5f + 1e-4f, $"{s} width"); Assert.AreEqual(10f, f.TarZ, 1e-4f, $"{s} length");
            }
            Assert.AreEqual(5f / 6.5f, PlazaKitTable.Of(KitSlot.Patrol).ScaleX, 0.01f, "the README's x scale for the patrol car");
            Assert.AreEqual(1f, PlazaKitTable.Of(KitSlot.Patrol).ScaleY, 1e-4f, "natural height, under the 4.5 m cap");
        }

        // The barricade keeps its proportions when it is scaled to the box's 8 m length.
        [Test]
        public void TheBarricade_ScalesUniformlyToEightMetres()
        {
            var f = PlazaKitTable.Of(KitSlot.Barricade);
            Assert.AreEqual(8f, f.TarX, 1e-4f);
            Assert.AreEqual(f.ScaleX, f.ScaleY, 0.005f); Assert.AreEqual(f.ScaleX, f.ScaleZ, 0.005f);
        }

        [Test]
        public void TheYaw_LaysTheLongAxisAlongTheBox()
        {
            var barricade = PlazaKitTable.Of(KitSlot.Barricade); var car = PlazaKitTable.Of(KitSlot.Ambulance);
            Assert.AreEqual(0f, PlazaKitTable.YawFor(barricade, true)); Assert.AreEqual(90f, PlazaKitTable.YawFor(barricade, false));
            Assert.AreEqual(90f, PlazaKitTable.YawFor(car, true)); Assert.AreEqual(0f, PlazaKitTable.YawFor(car, false));
            var q = Quaternion.Euler(0, 90, 0) * Vector3.forward;
            Assert.AreEqual(1f, q.x, 1e-4f, "yaw 90 turns +Z onto +x");
        }

        // Every mesh the table names is imported (GLB and meta under Art/Meshes) so Hardlight > Build > Rebuild Mesh Refs finds it.
        [Test]
        public void EveryNamedMesh_IsImportedUnderArtMeshes()
        {
            foreach (var n in PlazaKitTable.MeshNames())
            {
                string p = Path.Combine(Application.dataPath, "Hardlight/Art/Meshes", n + ".glb");
                Assert.IsTrue(File.Exists(p), p); Assert.IsTrue(File.Exists(p + ".meta"), p + ".meta");
            }
        }

        // Pod c (heavier roof cables) dresses exactly one car of the three, picked from the seed, and is fitted to the same 5 x 5 x 26 car.
        [Test]
        public void PodC_IsOneCarOfThree_PickedFromTheSeed()
        {
            var seen = new bool[3];
            for (int seed = 1; seed <= 60; seed++)
            {
                int n = 0; for (int c = 0; c < 3; c++) if (PlazaKitTable.PodCAt(seed, c)) { n++; seen[c] = true; }
                Assert.AreEqual(1, n, $"seed {seed}");
            }
            Assert.IsTrue(seen[0] && seen[1] && seen[2], "the pick moves along the train from seed to seed");
            var f = PlazaKitTable.TrainPodC;
            Assert.AreEqual(5f, f.TarX, 1e-4f); Assert.AreEqual(5f, f.TarY, 1e-4f); Assert.AreEqual(26f, f.TarZ, 1e-4f);
            CollectionAssert.Contains(PlazaKitTable.MeshNames(), "street-metro-pod-c");
        }

        // Crew pink #ff4f9a through the megacorp tint lands at least 35 degrees of hue away (about 41, toward violet).
        [Test]
        public void MegacorpTint_PullsMagentaWellOffCrewPink()
        {
            var pink = new Color(1f, 0x4f / 255f, 0x9a / 255f);
            Color.RGBToHSV(pink, out float h0, out _, out _);
            Color.RGBToHSV(pink * PlazaKitTable.MegacorpTint, out float h1, out _, out _);
            float d = Mathf.Abs(h0 - h1) * 360f; if (d > 180f) d = 360f - d;
            Assert.GreaterOrEqual(d, 35f, $"hue {h0 * 360f:0} -> {h1 * 360f:0}");
        }

        // ---- the view

        static TripoAsset Cube(string name) => new TripoAsset { Name = name, Mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx"), Tex = null, HadTexture = false };

        static int ExpectedMounts(District d)
        {
            int n = 0; foreach (var p in d.Level.Props) if (PlazaKitTable.Of(PlazaKitTable.SlotOf(p.Kind)).HasMesh && p.Kind != PropKind.Patrol) n++;
            return n + 3;
        }

        [Test]
        public void WithNoMeshes_TheVoxelBoxesStay()
        {
            var old = DistrictView.KitLoader; DistrictView.KitLoader = _ => null;
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try { dv.Init(new District(HlTune.Seed, null)); Assert.AreEqual(0, dv.PlazaMounted); Assert.Greater(dv.Triangles, 0); }
            finally { DistrictView.KitLoader = old; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void WithMeshes_EachKitPropAndThreeTrainCarsMount_AndTheirVoxelsLeaveTheColumns()
        {
            var old = DistrictView.KitLoader; var oldOn = DistrictView.PlazaKitOn;
            var d = new District(HlTune.Seed, null);
            var plain = new GameObject("plain").AddComponent<DistrictView>(); var kit = new GameObject("kit").AddComponent<DistrictView>();
            try
            {
                DistrictView.KitLoader = null; DistrictView.PlazaKitOn = false; plain.Init(d);
                DistrictView.KitLoader = Cube; DistrictView.PlazaKitOn = true; kit.Init(d);
                Assert.AreEqual(ExpectedMounts(d), kit.PlazaMounted); Assert.AreEqual(kit.PlazaMounted, kit.PlazaActive);
                var cars = kit.PlazaTrainMeshes; Assert.AreEqual(3, cars.Count);
                for (int c = 0; c < 3; c++) Assert.AreEqual(PlazaKitTable.PodCAt(d.Level.Seed, c) ? "street-metro-pod-c" : "street-metroliner-car", cars[c], $"car {c}");
                Assert.Less(kit.Triangles, plain.Triangles, "the mounted props' voxels are out of the column meshes");
                int solid = 0; foreach (var c in d.Grid.Cells) if (c != 0) solid++;
                Assert.Greater(solid, 0, "the sim's grid keeps its voxels (they are only left out while a column is meshed)");
            }
            finally
            {
                DistrictView.KitLoader = old; DistrictView.PlazaKitOn = oldOn;
                UnityEngine.Object.DestroyImmediate(plain.gameObject); UnityEngine.Object.DestroyImmediate(kit.gameObject);
            }
        }

        [Test]
        public void WhenAPropsChunkBreaks_ItsMeshHides()
        {
            var old = DistrictView.KitLoader; DistrictView.KitLoader = Cube;
            var d = new District(HlTune.Seed, new List<HlEvent>());
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try
            {
                dv.Init(d); int before = dv.PlazaActive;
                int k = d.Level.Props.FindIndex(p => p.Kind == PropKind.Mast);
                var c = d.Chunks[d.PropChunk[k]]; int i = c.Cells[0], x = i % d.Grid.W, z = (i / d.Grid.W) % d.Grid.D, y = i / (d.Grid.W * d.Grid.D);
                Assert.IsTrue(d.Damage(x, y, z, HlRoster.BossPlow, -1));
                foreach (var e in d.Events) dv.OnEvent(e);
                Assert.AreEqual(before - 1, dv.PlazaActive, "one mesh hidden");
            }
            finally { DistrictView.KitLoader = old; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }

        [Test]
        public void WhenASpanUnderTheTrainFalls_TheCarSwapsForItsVoxels()
        {
            var old = DistrictView.KitLoader; DistrictView.KitLoader = Cube;
            var d = new District(HlTune.Seed, new List<HlEvent>());
            var dv = new GameObject("district").AddComponent<DistrictView>();
            try
            {
                dv.Init(d); int before = dv.PlazaActive;
                var mid = d.ChunkAtCell(d.Level.Decks[1].A0 + 9, 1 + RaidGen.StationTop + 1, d.Level.Extract[2]);
                Assert.AreEqual(ChunkKind.Span, mid.Kind);
                dv.OnEvent(new HlEvent { Type = HlEv.ChunkFall, A = mid.Id });
                Assert.Less(dv.PlazaActive, before, "the car over that span is swapped");
            }
            finally { DistrictView.KitLoader = old; UnityEngine.Object.DestroyImmediate(dv.gameObject); }
        }
    }
}
