using System.Collections.Generic;
using System.IO;
using Hardlight.Kitbash;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using Hardlight.Sim;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Tests
{
    // ASSET-102, kr0's district kitbash: the UCX postprocessor (kept from the handoff, scoped to our folder), no BigMediumSmall sign word in any
    // imported node, mesh, material or prefab name, the uc-kit table (parse, order, fill only unset shapes, take back only its own), the
    // shipped kit meshes (readable, coloured, at most 900 triangles, centred), the quarter turn, `look uckit`, and the build carrying none
    // of the pack GLBs, prefabs or the preview scene. View only: nothing here reads or writes the sim.
    public class HardlightKitbashTests
    {
        [SetUp] public void Up() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }
        [TearDown] public void Down() { LookProfile.SetAll(true); UndercityDressing.ClearKit(); }

        // ---- the postprocessor

        [Test]
        public void Postprocessor_UcxChildBecomesAConvexColliderWithoutARenderer()
        {
            var root = new GameObject("piece");
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.name = "UCX_piece"; cube.transform.SetParent(root.transform);
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            var vis = GameObject.CreatePrimitive(PrimitiveType.Cube); vis.name = "piece_visual"; vis.transform.SetParent(root.transform);
            try
            {
                Assert.AreEqual(1, KitbashPostprocessor.ConvertUcx(root));
                var mc = cube.GetComponent<MeshCollider>();
                Assert.IsNotNull(mc); Assert.IsTrue(mc.convex); Assert.AreSame(cube.GetComponent<MeshFilter>().sharedMesh, mc.sharedMesh);
                Assert.IsNull(cube.GetComponent<MeshRenderer>(), "the hull draws nothing");
                Assert.IsNotNull(vis.GetComponent<MeshRenderer>(), "other children keep their renderer");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Postprocessor_OnlyOurKitbashFolder()
        {
            Assert.IsTrue(KitbashPostprocessor.Applies("Assets/Hardlight/Art/Kitbash/pack_11_kowloon_favela/x.fbx"));
            Assert.IsFalse(KitbashPostprocessor.Applies("Assets/Hardlight/Art/Meshes/pack_dumpster.fbx"), "the handoff's \"pack_\" match was too wide");
            Assert.IsFalse(KitbashPostprocessor.Applies(null));
        }

        // ---- names

        [Test]
        public void Banned_MatchesWholeWordsOnly()
        {
            Assert.AreEqual("UTGL", KitbashNames.Banned("Hero_UTGL_Megablock"));
            Assert.AreEqual("UTGL", KitbashNames.Banned("City_Barrels_UTGL.001"));
            Assert.AreEqual("22 STAR", KitbashNames.Banned("Sign_22_STAR_Vertical"));
            Assert.AreEqual("MARKET 24", KitbashNames.Banned("Sign_MARKET_24_Horizontal"));
            Assert.AreEqual("TEK", KitbashNames.Banned("Sign_TEK_Circle"));
            Assert.AreEqual("MARTINI", KitbashNames.Banned("Sign_Martini_Lounge"));
            Assert.IsNull(KitbashNames.Banned("Tekton_Stack"));
            Assert.IsNull(KitbashNames.Banned("Sign_Bar_Lounge"));
        }

        static IEnumerable<string> Assets(string folder, string ext)
        {
            foreach (var g in AssetDatabase.FindAssets("", new[] { folder }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(ext)) yield return p;
            }
        }

        static void NamesOf(GameObject go, List<string> into)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                into.Add(t.name);
                var mf = t.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) into.Add(mf.sharedMesh.name);
                var r = t.GetComponent<Renderer>(); if (r != null) foreach (var m in r.sharedMaterials) if (m != null) into.Add(m.name);
            }
        }

        [Test]
        public void NoKitbashPrefabOrPreviewScene_CarriesAStateSloganBoard()   // kr0 2026-11-22: our own propaganda kit covers them
        {
            int files = 0;
            foreach (var p in Assets(KitbashBuilder.PrefabDir, ".prefab"))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); Assert.IsNotNull(go, p); files++;
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) Assert.IsFalse(KitbashNames.Dropped(t.name), p + " keeps " + t.name);
            }
            Assert.GreaterOrEqual(files, 13);
            foreach (var dep in AssetDatabase.GetDependencies(KitbashBuilder.Scene, false))
                if (dep.EndsWith(".prefab")) Assert.IsTrue(dep.StartsWith(KitbashBuilder.PrefabDir + "/", System.StringComparison.Ordinal), "the preview scene holds the built prefabs only: " + dep);
        }

        [Test]
        public void Dropped_MatchesThePackAndMasterStateBoards_Only()
        {
            Assert.IsTrue(KitbashNames.Dropped("Prop_State_Eye_Unity")); Assert.IsTrue(KitbashNames.Dropped("City_Prop_State_Feeds_All"));
            Assert.IsFalse(KitbashNames.Dropped("Prop_Hospital_Sign")); Assert.IsFalse(KitbashNames.Dropped("State_Cream")); Assert.IsFalse(KitbashNames.Dropped(null));
        }

        [Test]
        public void NoImportedNodeMeshMaterialOrPrefabCarriesABmsSignWord()
        {
            var names = new List<string>(); int files = 0;
            foreach (var folder in new[] { KitbashBuilder.Root, KitbashBuilder.KitDir })
                foreach (var ext in new[] { ".glb", ".prefab" })
                    foreach (var p in Assets(folder, ext))
                    {
                        var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                        Assert.IsNotNull(go, p);
                        names.Add(Path.GetFileNameWithoutExtension(p)); NamesOf(go, names); files++;
                    }
            Assert.GreaterOrEqual(files, 14 + 15, "the 14 kitbash GLBs and the 15 kit meshes are imported");
            foreach (var n in names) Assert.IsNull(KitbashNames.Banned(n), "a name keeps a BMS sign word: " + n);
        }

        [Test]
        public void ResignReports_NoLetteringLeft_InEveryPack()
        {
            // resign.py runs each piece's sign rules again on the edited piece and writes what they still find (ASSET-102 spec, Signage replaced)
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art", "hardlight", "kit", "kitbash", "report"));
            var files = Directory.GetFiles(dir, "*.json");
            Assert.AreEqual(14, files.Length, "a report per pack");
            foreach (var f in files)
            {
                var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(f), "\"lettering_left\":\\s*(\\d+)\\s*,\\s*\"pack\"");
                Assert.IsTrue(m.Success, Path.GetFileName(f) + " carries the pack's lettering_left");
                Assert.AreEqual("0", m.Groups[1].Value, Path.GetFileName(f) + ": lettering left behind");
            }
        }

        [Test]
        public void ResignReports_SignsSayOnlyListWords_NoBmsWord_NoGlyphRunLeft()
        {
            // ASSET-101 r2 (kr0's fix, 2026-11-22): every kit sign face says a word of the Undercity sign list (sign-words.json), whole, and
            // nothing else; the r1 glyph runs are gone; kr0 only as itself; no BigMediumSmall sign word in any word said
            var font = UcSignFont.Parse(File.ReadAllText("Assets/Hardlight/Runtime/Resources/Undercity/sign-words.json"));
            var list = new HashSet<string>();
            foreach (var w in font.Words) list.Add(w.En + "|" + w.Zh);
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art", "hardlight", "kit", "kitbash", "report"));
            int said = 0;
            foreach (var f in Directory.GetFiles(dir, "*.json"))
            {
                var src = File.ReadAllText(f);
                StringAssert.DoesNotContain("\"glyphs\"", src, Path.GetFileName(f) + ": an r1 glyph run is left");
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(src, "\\{\\s*\"en\":\\s*\"([^\"]*)\",\\s*\"script\":\\s*\"(\\w+)\",\\s*\"zh\":\\s*\"([^\"]*)\"\\s*\\}"))
                {
                    string en = System.Text.RegularExpressions.Regex.Unescape(m.Groups[1].Value), zh = System.Text.RegularExpressions.Regex.Unescape(m.Groups[3].Value);
                    Assert.IsTrue(list.Contains(en + "|" + zh), Path.GetFileName(f) + ": " + en + " / " + zh + " is not a list word");
                    CollectionAssert.Contains(new[] { "en", "zh", "both" }, m.Groups[2].Value);
                    Assert.IsNull(KitbashNames.Banned(en), Path.GetFileName(f) + ": a BMS word " + en);
                    said++;
                }
            }
            Assert.Greater(said, 50, "the kit's sign faces say words");
        }

        // ---- the uc-kit table

        static Mesh M(string name) => new Mesh { name = name };

        [Test]
        public void Table_ParsesShapeAndVariant_OrdersVariants_SkipsOthers()
        {
            Assert.IsTrue(UndercityKitbash.Parse("uc-kit-WaterTank-2", out var s, out var v)); Assert.AreEqual(UcShape.WaterTank, s); Assert.AreEqual(2, v);
            Assert.IsFalse(UndercityKitbash.Parse("kit-f-bay-blank-lod0", out _, out _));
            Assert.IsFalse(UndercityKitbash.Parse("uc-kit-Nope-1", out _, out _));
            var a = M("a"); var b = M("b"); var c = M("c");
            var t = UndercityKitbash.Table(new[] { new KeyValuePair<string, Mesh>("uc-kit-Dish-1", b), new KeyValuePair<string, Mesh>("uc-kit-Dish-0", a),
                                                   new KeyValuePair<string, Mesh>("breaker-leg", c) });
            Assert.AreEqual(1, t.Count); CollectionAssert.AreEqual(new[] { a, b }, t[UcShape.Dish]);
            Object.DestroyImmediate(a); Object.DestroyImmediate(b); Object.DestroyImmediate(c);
        }

        [Test]
        public void Sync_FillsOnlyUnsetShapes_OffTakesBackOnlyItsOwn()
        {
            var tank = new[] { M("t") }; var dish = new[] { M("d") }; var mine = new[] { M("mine") };
            var from = new Dictionary<UcShape, Mesh[]> { { UcShape.WaterTank, tank }, { UcShape.Dish, dish } };
            UndercityDressing.SetKit(UcShape.Dish, mine);              // a tool or test set this one: the kitbash leaves it
            UndercityKitbash.Sync(true, from);
            Assert.AreSame(tank, UndercityDressing.Kit[UcShape.WaterTank]);
            Assert.AreSame(mine, UndercityDressing.Kit[UcShape.Dish]);
            UndercityKitbash.Sync(false, from);
            Assert.IsFalse(UndercityDressing.Kit.ContainsKey(UcShape.WaterTank), "off takes back what it filled");
            Assert.AreSame(mine, UndercityDressing.Kit[UcShape.Dish], "and only that");
            UndercityDressing.ClearKit(); UndercityKitbash.Sync(true, from);
            Assert.AreSame(dish, UndercityDressing.Kit[UcShape.Dish], "after a clear it fills again");
            UndercityKitbash.Sync(false, from);
            foreach (var m in new[] { tank[0], dish[0], mine[0] }) Object.DestroyImmediate(m);
        }

        [Test]
        public void ShippedKit_RoofClutterAndGoods_ReadableColouredLightCentred()
        {
            var t = UndercityKitbash.Shipped;
            var want = new Dictionary<UcShape, int> { { UcShape.WaterTank, 4 }, { UcShape.RoofShack, 3 }, { UcShape.Antenna, 2 }, { UcShape.Dish, 4 }, { UcShape.Counter, 2 } };
            foreach (var kv in want)
            {
                Assert.IsTrue(t.ContainsKey(kv.Key), "HlMeshRefs carries uc-kit-" + kv.Key);
                Assert.AreEqual(kv.Value, t[kv.Key].Length, kv.Key.ToString());
                foreach (var m in t[kv.Key])
                {
                    Assert.IsTrue(m.isReadable, m.name + " is merged on the CPU");
                    Assert.AreEqual(m.vertexCount, m.colors.Length, m.name + " carries our palette as vertex colour");
                    int cap = kv.Key == UcShape.Counter ? 300 : 600;   // resign.py KIT_TRIS: counters 300 (about 130 stalls a district), roof clutter 600
                    Assert.LessOrEqual(m.triangles.Length / 3, cap, m.name + " within the kit budget");
                    Assert.Less(m.bounds.center.magnitude, 0.05f, m.name + " is centred on its box");
                }
            }
            Assert.IsFalse(t.ContainsKey(UcShape.Awning), "awnings stay procedural");
            Assert.IsFalse(t.ContainsKey(UcShape.SignBox), "signs stay ours (ASSET-101)");
        }

        [Test]
        public void QuarterTurn_OnlyWhenTheLongSidesCross()
        {
            var longX = new Bounds(Vector3.zero, new Vector3(5f, 4f, 3.6f));
            Assert.IsFalse(UndercityKitbash.QuarterTurn(longX, new Vector3(8f, 5f, 5f)));
            Assert.IsTrue(UndercityKitbash.QuarterTurn(longX, new Vector3(5f, 5f, 8f)));
            Assert.IsFalse(UndercityKitbash.QuarterTurn(new Bounds(Vector3.zero, new Vector3(2.6f, 5f, 2.6f)), new Vector3(2.6f, 5f, 2.6f)), "a square tank never turns");
        }

        // ---- `look uckit` on a real build

        [Test]
        public void LookUcKit_OnFillsTheKit_OffIsThePlaceholders_NoDrawAdded()
        {
            var d = new District(4, new List<HlEvent>());
            var a = new GameObject("dressing"); var b = new GameObject("dressing");
            try
            {
                LookProfile.Set("uckit", false);
                StringAssert.Contains("uckit off", LookProfile.Describe());
                var off = a.AddComponent<HlDressing>(); off.Build(d, 4);
                Assert.IsTrue(off.UndercityOn);
                Assert.IsFalse(UndercityDressing.Kit.ContainsKey(UcShape.WaterTank), "off: the placeholder boxes");
                int offR = a.GetComponentsInChildren<Renderer>(true).Length;
                LookProfile.Set("uckit", true);
                var on = b.AddComponent<HlDressing>(); on.Build(d, 4);
                Assert.IsTrue(UndercityDressing.Kit.ContainsKey(UcShape.WaterTank), "on: the kitbash tanks");
                var tank = on.Uc.Find(p => p.Shape == UcShape.WaterTank);
                Assert.IsNotNull(UndercityDressing.KitMesh(tank));
                Assert.AreEqual(offR, b.GetComponentsInChildren<Renderer>(true).Length, "merged into the regions' lit meshes: no renderer added");
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        // ---- the build

        [Test]
        public void Build_CarriesTheKitMeshesOnly_NoPackGlbPrefabOrPreviewScene()
        {
            foreach (var s in EditorBuildSettings.scenes) Assert.AreNotEqual(KitbashBuilder.Scene, s.path, "the preview scene is a lab scene");
            var roots = new List<string> { KitbashBuilder.RefsPath };
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) roots.Add(s.path);
            foreach (var dep in AssetDatabase.GetDependencies(roots.ToArray(), true))
                Assert.IsFalse(dep.StartsWith(KitbashBuilder.Root + "/", System.StringComparison.Ordinal), "the build pulls in " + dep);
        }
    }
}
