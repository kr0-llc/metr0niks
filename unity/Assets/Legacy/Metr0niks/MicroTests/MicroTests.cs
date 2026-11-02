using System.Collections.Generic;
using System.IO;
using System.Linq;
using Regex = System.Text.RegularExpressions.Regex;
using Metr0niks.Sim;
using NUnit.Framework;
using UnityEngine;

namespace Metr0niks.Micro.Tests
{
    // One rule per test. The micro lattice is a look: none of it may reach the sim.
    public class MicroTests
    {
        // Static state (the shared Voxel material, the part-material and mesh caches) is reset around every test, so
        // no test depends on what another built and none frees meshes another holds.
        Material savedMat;
        [SetUp] public void SetUp() { savedMat = Models.Mat; Models.Mat = new Material(Shader.Find("Metr0niks/Voxel")); MicroParts.Clear(); }
        [TearDown]
        public void TearDown()
        {
            Models.ResetCaches(); MicroParts.Clear();
            if (Models.Mat != null) Object.DestroyImmediate(Models.Mat);
            Models.Mat = savedMat;
        }

        static string ShaderText() => File.ReadAllText(Path.Combine(Application.dataPath, "Legacy/Metr0niks/Shaders/Voxel.shader"));

        static Rig Build(string kind, Transform root, ModelStyle style = ModelStyle.Micro)
        {
            switch (kind)
            {
                case "mech": return Models.Mech(root, style, new Color(.88f, .44f, .17f));
                case "bot": return Models.Bot(root, style);
                case "loader": return Models.Loader(root, style);
                case "scuttler": return Models.Scuttler(root, style);
                case "bulwark": return Models.Bulwark(root, style);
                default: return Models.Sniper(root, style);
            }
        }

        static float Height(Rig r)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var rr in r.Renderers) { var b = rr.bounds; lo = Mathf.Min(lo, b.min.y); hi = Mathf.Max(hi, b.max.y); }
            return hi - lo;
        }

        [Test]
        public void HashHasFixedGoldenValues()
        {
            Assert.AreEqual(2998343390u, MicroGrid.Hash(1, 2, 3));
            Assert.AreEqual(3945881588u, MicroGrid.Hash(-4, 5, 6));
            Assert.AreEqual(1732123203u, MicroGrid.Hash(19, 0, 0));
            Assert.AreEqual(4232569635u, MicroGrid.Hash(100, -3, 7));
            Assert.AreEqual(2909368072u, MicroGrid.Hash(0, 0, 1));
        }

        // The shader cannot run in an EditMode test, so its half is pinned by reading it: MHash has the same constants and
        // shifts as MicroGrid.Hash, and its header documents the same golden values; MPane has the pane ranges of MicroGrid.
        [Test]
        public void ShaderMHashAndMPaneMatchTheCSharpConstants()
        {
            var sh = ShaderText();
            foreach (var c in new[] { "73856093", "19349663", "83492791", "0x5bd1e995u", "h ^= h >> 13", "h *= 0x5bd1e995u", "h ^= h >> 15" }) StringAssert.Contains(c, sh);
            foreach (var g in new[] { MicroGrid.Hash(1, 2, 3), MicroGrid.Hash(-4, 5, 6), MicroGrid.Hash(19, 0, 0), MicroGrid.Hash(100, -3, 7), MicroGrid.Hash(0, 0, 1) }) StringAssert.Contains(g.ToString(), sh, "documented golden value");
            var body = sh.Substring(sh.IndexOf("int MPane(int2 m)"), 400);
            var nums = Regex.Matches(body, @"m\.[xy] (?:>=|<=) (\d+)").Cast<System.Text.RegularExpressions.Match>().Select(m => int.Parse(m.Groups[1].Value)).ToArray();
            CollectionAssert.AreEqual(MicroGrid.PaneCols.Concat(MicroGrid.PaneRows).ToArray(), nums, "MPane ranges: columns then rows");
            StringAssert.Contains("nOS.x > 0.5 || nOS.z < -0.5", sh, "the u-is-up faces are the ones MicroGrid.UIsUp names (0 +x and 5 back)");
        }

        [Test]
        public void WindowPanesAreTwoFloorsOfTenOnEveryVerticalFace()
        {
            foreach (int face in new[] { 0, 1, 4, 5 })
            {
                var across = new HashSet<int>(); var up = new HashSet<int>(); int cells = 0;
                for (int v = 0; v < 20; v++) for (int u = 0; u < 20; u++)
                    {
                        if (MicroGrid.PaneOnFace(face, u, v) < 0) continue;
                        cells++;
                        // the vertical coordinate is v unless the face has u up
                        if (MicroGrid.UIsUp(face)) { up.Add(u); across.Add(v); } else { up.Add(v); across.Add(u); }
                    }
                Assert.AreEqual(4 * 42, cells, "face " + face);
                CollectionAssert.AreEquivalent(Enumerable.Range(2, 6).Concat(Enumerable.Range(12, 6)).ToArray(), up.ToArray(), "face " + face + ": 6 rows in each floor of 10");
                CollectionAssert.AreEquivalent(Enumerable.Range(2, 7).Concat(Enumerable.Range(11, 7)).ToArray(), across.ToArray(), "face " + face + ": 7 columns in each pane");
            }
        }

        [Test]
        public void HashDependsOnlyOnTheCoordinatesNotTheCallOrder()
        {
            var fwd = new List<uint>(); var back = new List<uint>();
            for (int i = 0; i < 200; i++) fwd.Add(MicroGrid.Hash(i % 7 - 3, i % 11 - 5, i));
            for (int i = 199; i >= 0; i--) back.Add(MicroGrid.Hash(i % 7 - 3, i % 11 - 5, i));
            back.Reverse();
            CollectionAssert.AreEqual(fwd, back);
        }

        [Test]
        public void NeighbouringMicroVoxelsHashDifferently()
        {
            for (int i = 0; i < 100; i++)
            {
                int x = i * 3 - 150, y = i % 9, z = i * 5 % 40;
                uint h = MicroGrid.Hash(x, y, z);
                Assert.AreNotEqual(h, MicroGrid.Hash(x + 1, y, z)); Assert.AreNotEqual(h, MicroGrid.Hash(x - 1, y, z));
                Assert.AreNotEqual(h, MicroGrid.Hash(x, y + 1, z)); Assert.AreNotEqual(h, MicroGrid.Hash(x, y - 1, z));
                Assert.AreNotEqual(h, MicroGrid.Hash(x, y, z + 1)); Assert.AreNotEqual(h, MicroGrid.Hash(x, y, z - 1));
            }
        }

        [Test]
        public void AFaceIs400MicroCellsAndACubeIs2400()
        {
            Assert.AreEqual(20, MicroGrid.PerCell);
            Assert.AreEqual(400, MicroGrid.FaceCells);
            Assert.AreEqual(2400, MicroGrid.CubeCells);
            Assert.AreEqual(0.05f, MicroGrid.Voxel, 1e-6f);
        }

        [Test]
        public void CellDebrisIs24PiecesInsideTheCellAndTheSameTwice()
        {
            var a = MicroGrid.Debris(12, 7, 3); var b = MicroGrid.Debris(12, 7, 3);
            Assert.AreEqual(24, a.Length);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Local, b[i].Local); Assert.AreEqual(a[i].Velocity, b[i].Velocity);
                Assert.That(a[i].Local.x, Is.InRange(0f, 1f)); Assert.That(a[i].Local.y, Is.InRange(0f, 1f)); Assert.That(a[i].Local.z, Is.InRange(0f, 1f));
            }
            Assert.AreNotEqual(a[0].Local, MicroGrid.Debris(13, 7, 3)[0].Local, "another cell breaks differently");
        }

        [Test]
        public void DebrisArcsAreClosedFormAndStopAtTheGround()
        {
            var c = MicroGrid.Debris(5, 5, 4)[3];
            Assert.AreEqual(MicroGrid.ChipAt(c, .4f, -4), MicroGrid.ChipAt(c, .4f, -4));
            Assert.AreEqual(-4 + MicroGrid.Voxel * .5f, MicroGrid.ChipAt(c, 5f, -4).y, 1e-4f, "rests on the ground");
        }

        [Test]
        public void GrimeFadesWithHeight()
        {
            Assert.AreEqual(1f, MicroGrid.Grime(0, 1.4f), 1e-6f);
            Assert.Greater(MicroGrid.Grime(.2f, 1.4f), MicroGrid.Grime(.9f, 1.4f));
            Assert.AreEqual(0f, MicroGrid.Grime(1.4f, 1.4f), 1e-6f);
            Assert.AreEqual(0f, MicroGrid.Grime(3f, 1.4f), 1e-6f);
        }

        [Test]
        public void AGlowFaceHasFourPanes()
        {
            var counts = new Dictionary<int, int>();
            for (int v = 0; v < 20; v++) for (int u = 0; u < 20; u++) { int p = MicroGrid.Pane(u, v); if (p >= 0) counts[p] = counts.TryGetValue(p, out var n) ? n + 1 : 1; }
            Assert.AreEqual(MicroGrid.PaneCount, counts.Count);
            Assert.IsTrue(counts.Values.All(n => n == 42), "each pane is 7 x 6 micro voxels (two floors of 10)");
        }

        [Test]
        public void AboutThreePercentOfStreetCellsCarryATag()
        {
            int tags = 0, total = 0;
            for (int z = 0; z < 3; z++) for (int y = 0; y < 48; y++) for (int x = 0; x < 64; x++) { total++; if (MicroGrid.HasTag(x, y, z)) tags++; }
            Assert.That(tags / (float)total, Is.InRange(.02f, .04f));
            Assert.IsFalse(MicroGrid.HasTag(10, 10, 3), "no tags above the street");
        }

        [Test]
        public void Look5IsGrimeMicroAndLooks1To4AreUntouched()
        {
            Assert.AreEqual(5, Looks.All.Length);
            Assert.AreEqual("Grime Micro", Looks.All[4].Name);
            Assert.AreEqual(20f, Looks.All[4].Micro);
            Assert.AreEqual(ModelStyle.Micro, Looks.All[4].Style);
            for (int i = 0; i < 4; i++) { Assert.AreEqual(0f, Looks.All[i].Micro, "look " + (i + 1) + " keeps the _Micro 0 path"); Assert.IsNull(Looks.All[i].Style); }
            Assert.AreEqual(4, System.Enum.GetValues(typeof(ModelStyle)).Length);
        }

        [Test]
        public void TheMicroMechIs32VoxelsTall()
        {
            var root = new GameObject("t").transform;
            try
            {
                float h = Height(Build("mech", root));
                Assert.That(h / MicroGrid.Voxel, Is.InRange(31f, 33f), "mech height " + h + " m");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // Every enemy keeps the height it has in Tune.cs, as a ratio to the mech, within one voxel (plus the half voxel
        // that snapping the top and the bottom to the lattice can each add).
        [TestCase("bot")] [TestCase("loader")] [TestCase("scuttler")] [TestCase("bulwark")] [TestCase("sniper")]
        public void EachEnemyRigKeepsItsTuneHeightRatioToTheMech(string kind)
        {
            var t = new Tune(); var root = new GameObject("t").transform;
            try
            {
                float tune = kind == "bot" ? t.BotHeight : kind == "loader" ? t.LoaderHeight : kind == "scuttler" ? t.ScuttlerHeight : kind == "bulwark" ? t.BulwarkHeight : t.SniperHeight;
                float mech = Height(Build("mech", root)), rig = Height(Build(kind, root));
                float expected = tune / t.Height * mech;
                Assert.AreEqual(expected, rig, MicroGrid.Voxel * 1.5f, kind + " " + rig + " m against Tune " + tune + " (mech " + mech + " m)");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        [Test]
        public void BakeReportLeavesLiveRigMeshesAlone()
        {
            var root = new GameObject("t").transform;
            try
            {
                var rig = Build("mech", root);
                var mesh = rig.Renderers[0].GetComponent<MeshFilter>().sharedMesh;
                Models.BakeReport();
                Assert.IsTrue(mesh != null, "the live rig's mesh survives a bake report");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // The real guarantee is the assembly direction: Sim cannot see Micro or Runtime, so a look cannot reach a rule.
        [Test]
        public void SimAssemblyReferencesNeitherMicroNorRuntime()
        {
            var refs = typeof(Match).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            CollectionAssert.DoesNotContain(refs, "Metr0niks.Micro"); CollectionAssert.DoesNotContain(refs, "Metr0niks.Runtime");
        }

        // A smoke test of that: building every mesh and calling the grid while a match runs changes nothing.
        [Test]
        public void UsingTheMicroCodeBesideAMatchLeavesItsStateHashAlone()
        {
            var inp = new MechInput { Keys = MechInput.W, L = true, Ax = 10, Ay = 10, Az = .6f };
            var a = new Match(5); var b = new Match(5);
            for (int i = 0; i < 600; i++) { a.SetInput(0, inp); a.Step(); a.Events.Clear(); }
            var root = new GameObject("t").transform;
            try
            {
                foreach (var k in new[] { "mech", "bot", "loader", "scuttler", "bulwark", "sniper" }) Build(k, root);
                for (int i = 0; i < 600; i++)
                {
                    b.SetInput(0, inp); b.Step(); b.Events.Clear();
                    MicroGrid.Hash(i, i * 3, -i); MicroGrid.Debris(i % 64, i % 48, i % 10);
                }
            }
            finally { Object.DestroyImmediate(root.gameObject); }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        [Test]
        public void DebrisNeverHoldsMoreThan600LivePieces()
        {
            var d = new MicroDebris();
            for (int i = 0; i < 100; i++) d.Spawn(i % 64, i % 48, 2, Color.gray, 24, 0f);
            Assert.AreEqual(MicroDebris.Cap, d.Live);
            Assert.AreEqual(600, MicroDebris.Cap);
            Assert.LessOrEqual(MicroDebris.Cap, MicroDebris.Batch, "one instanced draw holds them all");
        }

        [Test]
        public void DebrisPiecesComeFromTheCellHashAndExpire()
        {
            var d = new MicroDebris();
            var red = new Color(1, 0, 0);
            d.Spawn(4, 5, 2, red, 24, 0f);
            Assert.AreEqual(24, d.Fill(.5f));
            var chips = MicroGrid.Debris(4, 5, 2);
            for (int i = 0; i < 24; i++)
            {
                var pos = d.MatrixAt(i).GetColumn(3);
                // the newest piece is drawn first, so piece i is chip 23 - i
                var c = chips[23 - i];
                var want = new Vector3(4, 2, -6) + MicroGrid.ChipAt(c, .5f, -2);
                Assert.AreEqual(want.x, pos.x, 1e-4f); Assert.AreEqual(want.y, pos.y, 1e-4f); Assert.AreEqual(want.z, pos.z, 1e-4f);
                Assert.AreEqual(MicroGrid.Voxel, d.MatrixAt(i).lossyScale.x, 1e-5f, "a micro cube");
                Assert.AreEqual(c.Shade, d.ColourAt(i).r, 1e-5f, "the cell colour times the piece's shade");
            }
            Assert.AreEqual(0, d.Fill(MicroDebris.Life + .1f));
            Assert.AreEqual(0, d.Live, "expired pieces leave the buffer");
            d.Clear(); d.Draw(0);   // nothing to draw: no error
        }
    }
}
