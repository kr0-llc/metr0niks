using System;
using System.IO;
using System.Linq;
using Hardlight.Gen.Maps;
using NUnit.Framework;

namespace Hardlight.Gen.Tests
{
    // Foundry overhaul K3: art/hardlight/kit/iz/shapes/*.json baked to Gen/Kit/IzKitShapes.g.cs by tools/maps/iz_bake.py (npm run iz:bake), and a foundry
    // map lot "iz/<piece>" stamps that shape's voxels. Engine-free (tier 1).
    public class IzKitShapesTests
    {
        static string ShapesDir()
        {
            var d = new DirectoryInfo(Directory.GetCurrentDirectory());
            for (; d != null; d = d.Parent)
            {
                var p = Path.Combine(d.FullName, "art", "hardlight", "kit", "iz", "shapes");
                if (Directory.Exists(p)) return p;
            }
            return null;
        }

        static string[] Files()
        {
            var dir = ShapesDir();
            Assume.That(dir, Is.Not.Null, "art/hardlight/kit/iz/shapes is not reachable from the working folder");
            return Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal).ToArray();
        }

        // Tiny json reader for the voxelizer's file: {"piece","scale","w","d","h","inks":[...],"runs":[[[y0,y1,ink],...],...]}.
        static void Read(string path, out int w, out int d, out int h, out string[] inks, out int[][][] runs)
        {
            var t = File.ReadAllText(path);
            int Num(string key) { int i = t.IndexOf("\"" + key + "\":", StringComparison.Ordinal) + key.Length + 3; int j = i; while (char.IsDigit(t[j])) j++; return int.Parse(t.Substring(i, j - i)); }
            w = Num("w"); d = Num("d"); h = Num("h");
            int a = t.IndexOf("\"inks\":[", StringComparison.Ordinal) + 8, b = t.IndexOf(']', a);
            inks = t.Substring(a, b - a).Split(',').Select(s => s.Trim().Trim('"')).ToArray();
            int r = t.IndexOf("\"runs\":", StringComparison.Ordinal) + 7;
            var cols = new System.Collections.Generic.List<int[][]>();
            var cur = new System.Collections.Generic.List<int[]>();
            int depth = 0; var num = new System.Collections.Generic.List<int>(); int n = -1;
            for (int i = r; i < t.Length; i++)
            {
                char c = t[i];
                if (c == '[') { depth++; if (depth == 3) num.Clear(); }
                else if (c == ']')
                {
                    if (depth == 3) { if (n >= 0) num.Add(n); n = -1; cur.Add(num.ToArray()); }
                    else if (depth == 2) { cols.Add(cur.ToArray()); cur.Clear(); }
                    depth--; if (depth == 0) break;
                }
                else if (char.IsDigit(c)) n = (n < 0 ? 0 : n * 10) + (c - '0');
                else if (c == ',' && depth == 3) { num.Add(n); n = -1; }
            }
            runs = cols.ToArray();
        }

        [Test]
        public void EveryJsonHasAMatchingBakedShape()
        {
            var files = Files();
            Assert.AreEqual(files.Length, IzKitShapes.All.Length, "re-run npm run iz:bake: the baked shapes differ from the json files");
            foreach (var f in files)
            {
                var stem = Path.GetFileNameWithoutExtension(f);
                Read(f, out int w, out int d, out int h, out var inks, out var runs);
                Assert.IsTrue(IzKitShapes.Provider.TryGet("iz/" + stem, out var s), stem + " is not baked (npm run iz:bake)");
                Assert.AreEqual(new[] { w, d, h, 2 }, new[] { s.W, s.D, s.H, s.Front }, stem);
                Assert.AreEqual(runs.Length, s.Runs.Length, stem + " columns");
                for (int i = 0; i < runs.Length; i++)
                {
                    Assert.AreEqual(runs[i].Length * 3, s.Runs[i].Length, stem + " column " + i);
                    for (int k = 0; k < runs[i].Length; k++)
                    {
                        Assert.AreEqual(runs[i][k][0], s.Runs[i][k * 3]); Assert.AreEqual(runs[i][k][1], s.Runs[i][k * 3 + 1]);
                        Assert.AreEqual(UndercityGen.InkOf(inks[runs[i][k][2] - 1]), s.Runs[i][k * 3 + 2]);
                    }
                }
                Assert.AreEqual(KitStamp.Hash(s), s.Hash, stem + " hash");
            }
        }

        [Test]
        public void UnknownIdsAreNotResolved()
        {
            Assert.IsFalse(IzKitShapes.Provider.TryGet("iz/no_such_piece", out _));
            Assert.IsFalse(IzKitShapes.Provider.TryGet("foundry/block", out _));
        }

        // The real path: foundry2.json with one iz lot, built by AuthoredMap.Build; each run's first cell carries the shape's ink.
        [Test]
        public void AnIzLotStampsItsVoxelsThroughAuthoredMapBuild()
        {
            var json = AuthoredMap.FileSource("foundry2");
            Assume.That(json, Is.Not.Null, "Resources/Maps/foundry2.json is missing (run from unity/)");
            var piece = IzKitShapes.All.OrderBy(s => s.W * s.D).First();
            var spec = AuthoredMap.Parse(json);
            spec.Lots.Clear(); spec.Prims.Clear(); spec.Ext.Remove("kitPieces");   // nothing else draws over the lot
            const int X = 300, Z = 300;
            spec.Lots.Add(new MapLot { Shape = piece.Key, X = X, Z = Z, Rot = 0, Y = 0, ScalePct = 100 });
            var lv = AuthoredMap.Build(spec, new FoundryKitShapes(), 1);
            Assert.IsTrue(IzKitShapes.Provider.TryGet(piece.Key, out var shape));
            int v = (int)lv.Grid.VoxPerM, stamped = 0, mismatch = 0;
            for (int lz = 0; lz < shape.D; lz++)
                for (int lx = 0; lx < shape.W; lx++)
                {
                    var col = shape.Runs[lz * shape.W + lx];
                    for (int i = 0; i + 2 < col.Length; i += 3)
                    {
                        if (col[i + 2] == 0) continue;
                        stamped++;
                        if (lv.Grid.Get((X + lx) * v, 1 + col[i] * v, (Z + lz) * v) != col[i + 2]) mismatch++;
                    }
                }
            Assert.Greater(stamped, 0);
            Assert.AreEqual(0, mismatch, "run cells that do not carry the shape's ink (of " + stamped + ")");
        }

        [Test]
        public void AnUnknownIzIdStillThrows()
        {
            var json = AuthoredMap.FileSource("foundry2");
            Assume.That(json, Is.Not.Null);
            var spec = AuthoredMap.Parse(json);
            spec.Lots.Add(new MapLot { Shape = "iz/no_such_piece", X = 10, Z = 10, ScalePct = 100 });
            Assert.Throws<FormatException>(() => AuthoredMap.Build(spec, new FoundryKitShapes(), 1));
        }
    }
}
