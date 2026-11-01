using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Metr0niks.ArtBoards.Tests
{
    public class ArtBoardTests
    {
        static List<Part> Sphere08() => new List<Part>
        {
            new Part { Shape = Shape.Sphere, Mode = Mode.Add, Center = Vector3.zero, Size = Vector3.one * .8f, Rot = Quaternion.identity, Rgb = 0xFFFFFF },
        };

        // A 0.8 m sphere centred on a lattice corner holds exactly the voxel centres within 0.4 m of it.
        [TestCase(.2f, 32)]
        [TestCase(.1f, 280)]
        [TestCase(.05f, 2176)]
        public void SphereVoxelizesToExpectedCount(float voxel, int expected)
        {
            var m = Voxelizer.Build(Sphere08(), voxel);
            Assert.AreEqual(expected, m.CountSolid());
            float analytic = 4f / 3f * Mathf.PI * .064f / (voxel * voxel * voxel);
            Assert.That(Mathf.Abs(m.CountSolid() - analytic) / analytic, Is.LessThan(.05f), "close to the sphere's volume");
        }

        // The three styles use the sizes the plan names: 8, 32 and 16 voxels to the 1.6 m mech.
        [Test]
        public void StylesUseThePlannedVoxelSizes()
        {
            Assert.AreEqual(3, BoardStyle.All.Length);
            Assert.AreEqual(8, Mathf.RoundToInt(1.6f / BoardStyle.All[0].Voxel));
            Assert.AreEqual(32, Mathf.RoundToInt(1.6f / BoardStyle.All[1].Voxel));
            Assert.AreEqual(16, Mathf.RoundToInt(1.6f / BoardStyle.All[2].Voxel));
        }

        static IEnumerable<Subject> AllSubjects()
        {
            yield return BoardSubjects.TimO();
            foreach (var e in BoardSubjects.Enemies()) yield return e;
            foreach (var b in BoardSubjects.Buildings()) yield return b;
            yield return BoardSubjects.Ground(4, 4, 1);
        }

        // Every Add part used at a style's voxel size writes at least one voxel, so nothing silently vanishes.
        [Test]
        public void EverySubjectBuildsWithNoEmptyPart()
        {
            foreach (var style in BoardStyle.All)
                foreach (var subj in AllSubjects())
                {
                    var counts = new int[subj.Parts.Count];
                    var m = Voxelizer.Build(subj.Parts, style.Voxel, counts);
                    Assert.That(m.CountSolid(), Is.GreaterThan(0), $"{subj.Id} at {style.Voxel} m");
                    for (int i = 0; i < subj.Parts.Count; i++)
                        if (subj.Parts[i].Mode == Mode.Add && subj.Parts[i].UsedAt(style.Voxel))
                            Assert.That(counts[i], Is.GreaterThan(0), $"{subj.Id} part {i} ({subj.Parts[i].Shape}) is empty at {style.Voxel} m");
                }
        }

        // Tim-o matches the canon frame: the minigun is on his right arm (+X, the viewer's left in hero-v1),
        // the pile-bunker spike on his left (-X), and the reactor pack rises behind him.
        [Test]
        public void TimOMinigunRightSpikeLeftPackBehind()
        {
            var t = BoardSubjects.TimO();
            Part spike = default; bool found = false;
            foreach (var p in t.Parts) if (p.Shape == Shape.Cone && p.Rgb == BoardSubjects.Spike) { spike = p; found = true; }
            Assert.IsTrue(found, "spike");
            Assert.Less(spike.Center.x, 0, "spike on his left (-X)");
            int barrels = 0;
            foreach (var p in t.Parts) if (p.Rgb == BoardSubjects.GunDark && p.Shape == Shape.Cylinder && p.Center.x > .3f) barrels++;
            Assert.Greater(barrels, 0, "minigun barrels on his right (+X)");
            var m = Voxelizer.Build(t.Parts, .05f);
            float top = 0;
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
                if (m.Get(x, y, z) != 0) top = Mathf.Max(top, (m.Origin.y + y + 1) * m.Size);
            Assert.That(top, Is.InRange(1.55f, 1.7f), "about 1.6 m tall");
        }

        // Greedy meshing merges a flat-coloured box into six quads and keeps every face.
        [Test]
        public void GreedyMeshMergesAFlatBox()
        {
            var parts = new List<Part> { new Part { Shape = Shape.Box, Mode = Mode.Add, Center = new Vector3(.5f, .5f, .5f), Size = Vector3.one, Rot = Quaternion.identity, Rgb = 0x808080 } };
            var m = Voxelizer.Build(parts, .1f);
            Assert.AreEqual(1000, m.CountSolid());
            Assert.AreEqual(6, VoxelMesher.Mesh(m, false).Quads);
        }

        // The style pass is deterministic and the 8-colour palette only ever returns palette colours.
        [Test]
        public void StreetBlockPaletteHasEightColours()
        {
            var seen = new HashSet<uint>();
            var m = Voxelizer.Build(BoardSubjects.TimO().Parts, .2f);
            StyleFx.Apply(m, BoardStyle.All[0], Faction.Crew, false);
            foreach (var c in m.Cells) if (c != 0 && VoxelModel.GlowOf(c) == 0) seen.Add(VoxelModel.Rgb(c));
            foreach (var c in seen) CollectionAssert.Contains(BoardStyle.Eight, c);
        }
            // Board A's hand-placed Tim-o: the minigun barrels at +X (his right, the viewer's left in hero-v1), the
        // spike at -X, both up at forearm height and pointing forward, never down beside the legs.
        [Test]
        public void StreetBlockTimOWeaponSidesReadAboveTheLegs()
        {
            var m = Voxelizer.Build(BoardSubjects.TimO().Parts, .2f);
            int gun = 0, spike = 0;
            for (int z = 0; z < m.D; z++) for (int y = 0; y < m.H; y++) for (int x = 0; x < m.W; x++)
            {
                uint c = m.Get(x, y, z);
                if (c == 0) continue;
                var p = m.CellCenter(x, y, z);
                uint rgb = VoxelModel.Rgb(c);
                if (rgb == BoardSubjects.GunDark) { gun++; Assert.Greater(p.x, .4f, "minigun on his right"); Assert.Greater(p.y, .4f, "minigun above the shins"); Assert.Greater(p.z, .2f, "barrel forward"); }
                if (rgb == BoardSubjects.Spike) { spike++; Assert.Less(p.x, -.4f, "spike on his left"); Assert.Greater(p.y, .4f, "spike above the shins"); Assert.Greater(p.z, .4f, "spike tip forward"); }
                if (p.y < .6f && Mathf.Abs(p.x) > .4f) Assert.Fail($"an arm reaches down beside the legs at {p}");
            }
            Assert.Greater(gun, 0); Assert.Greater(spike, 0);
        }

        // The insets must match the Prototype's game camera: its size is read from GameRunner, and the pitch and yaw
        // mirrored here must match the rotation GameRunner sets.
        [Test]
        public void InsetCameraMatchesGameRunner()
        {
            var go = new GameObject("game runner probe"); go.SetActive(false);
            float size = go.AddComponent<Metr0niks.GameRunner>().CameraSize;
            Object.DestroyImmediate(go);
            Assert.AreEqual(size, ArtBoardRunner.GameOrthoSize);
            var src = File.ReadAllText("Assets/Metr0niks/Runtime/GameRunner.cs");
            var m = Regex.Match(src, @"cam\.transform\.rotation = Quaternion\.Euler\((\d+), (\d+), 0\)");
            Assert.IsTrue(m.Success, "GameRunner still sets the camera rotation inline");
            Assert.AreEqual(ArtBoardRunner.GamePitch, float.Parse(m.Groups[1].Value));
            Assert.AreEqual(ArtBoardRunner.GameYaw, float.Parse(m.Groups[2].Value));
        }
    }
}
