using System.Collections.Generic;
using System.Text.RegularExpressions;
using Metr0niks.MetroLab.GenBase;
using Metr0niks.MetroLab.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Metr0niks.MetroLab.Tests
{
    // Slice 2, the level picker (TDD-D33, metrolab-tdd.md section 6). The rules that need no Play loop, one per test; the
    // loads and swaps are in MetroLevelPlayTests.
    public class MetroLevelTests
    {
        const string PrefabPath = "Assets/MetroLab/Levels/FrameSandbox.prefab";

        // ---- the picker

        [Test] public void Picker_ListsHardlightFirst_ThenTheSandbox_TheCity_AndShowcaseStreetLast()
        {
            CollectionAssert.AreEqual(new[] { "Hardlight level", "FrameMech sandbox", "Procedural city", "Showcase Street" }, MetroLevelHost.Names);
            Assert.AreEqual(0, MetroLevelHost.Hardlight); Assert.AreEqual(1, MetroLevelHost.Sandbox); Assert.AreEqual(2, MetroLevelHost.City); Assert.AreEqual(3, MetroLevelHost.Showcase);
            Assert.AreEqual(MetroLevelHost.Names[MetroLevelHost.Showcase], new ShowcaseLevel(null).Name);
        }

        [Test] public void Showcase_HasNoSeed_AndLeavesTheSeedKeysAlone()
        {
            var s = new ShowcaseLevel(null);
            Assert.IsFalse(s.HasSeed, "[ ] step stops here and R does nothing");
            Assert.IsFalse(s.OwnsPanelKey); Assert.IsFalse(s.OwnsOverlays);
            StringAssert.Contains("[ ] stop", s.Keys); StringAssert.Contains("V walk", s.Keys);
        }

        [Test] public void Levels_NameThemselvesFromThePicker()
        {
            Assert.AreEqual(MetroLevelHost.Names[MetroLevelHost.Sandbox], new FrameSandboxLevel(null).Name);
            Assert.AreEqual(MetroLevelHost.Names[MetroLevelHost.City], new CityLevel(null).Name);
        }

        [Test] public void Sandbox_HasNoSeed_TheCityHasOne()
        {
            Assert.IsFalse(new FrameSandboxLevel(null).HasSeed, "the sandbox is fixed: [ ] and R do nothing there");
            Assert.IsTrue(new CityLevel(null).HasSeed);
        }

        [Test] public void City_AnswersItsOwnPanelAndOverlays()
        {
            var c = new CityLevel(null);
            Assert.IsTrue(c.OwnsPanelKey, "F2 is MetroControlsPanel");
            Assert.IsTrue(c.OwnsOverlays, "MetroOverlays stays the city's");
            Assert.IsFalse(new FrameSandboxLevel(null).OwnsPanelKey);
        }

        // The race this guards (two city runners meshing at once through GreedyMesher's static arrays) corrupts vertices, which no count shows.
        [Test] public void CityWorker_IsOneStaticTask()
        {
            var f = typeof(MetroLabRunner).GetField("worker", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(f, "MetroLabRunner.worker");
            Assert.IsTrue(f.IsStatic, "one worker for every runner, so a new city waits for the old one's last chunk");
        }

        // ---- the marker

        [Test] public void Marker_IsSixPointFiveMetresTall()
        {
            var m = LevelMarker.Build();
            try { Assert.AreEqual(6.5f, LevelMarker.MeasureHeight(m), .02f); }
            finally { Object.DestroyImmediate(m); }
        }

        [Test] public void Marker_IsTheOldEightMetreProxyScaledByPointEightOneTwoFive()
        {
            Assert.AreEqual(6.5f, 8f * LevelMarker.ProxyScale, 1e-5f);
            Assert.AreEqual(LevelMarker.Height, 8f * LevelMarker.ProxyScale, 1e-5f);
        }

        [Test] public void Marker_HasNoCollider_SoTheGroundRayPassesThroughIt()
        {
            var m = LevelMarker.Build();
            try { Assert.AreEqual(0, m.GetComponentsInChildren<Collider>().Length); }
            finally { Object.DestroyImmediate(m); }
        }

        // ---- the sandbox prefab

        static GameObject Prefab() { var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath); Assert.IsNotNull(p, PrefabPath); return p; }

        [Test] public void SandboxPrefab_HasSixteenRangeBoxes_AndEightCrates()
        {
            var p = Prefab();
            Assert.AreEqual(16, p.transform.Find("Range").GetComponentsInChildren<MeshRenderer>(true).Length, "range boxes");
            int crates = 0; foreach (Transform t in p.transform) if (t.name.StartsWith("Crate ")) crates++;
            Assert.AreEqual(8, crates);
            Assert.IsNotNull(p.GetComponentInChildren<Light>(true), "the sun");
        }

        // The scene is read as text: opening it in the Editor logs an error for the missing pack prefabs (the six target mechs).
        sealed class SceneTransform { public string Name, FatherName; public Vector3 Pos, Scale; public long Father; public bool Plain; public Quaternion Rot; }

        // Every crate, and every child of Range, with its world position, rotation and scale (parents are read up the chain; a rotated parent fails).
        static List<SceneTransform> SceneBoxes()
        {
            var docs = Regex.Split(System.IO.File.ReadAllText("Assets/FrameMech/Scenes/FrameMechPrototype.unity"), "--- !u!");
            var names = new Dictionary<long, string>(); var tf = new Dictionary<long, SceneTransform>(); var owner = new Dictionary<long, long>();
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            Vector3 V(string doc, string key) { var m = Regex.Match(doc, key + ": [{]x: ([-0-9.eE]+), y: ([-0-9.eE]+), z: ([-0-9.eE]+)[}]"); return new Vector3(float.Parse(m.Groups[1].Value, culture), float.Parse(m.Groups[2].Value, culture), float.Parse(m.Groups[3].Value, culture)); }
            foreach (var d in docs)
            {
                var head = Regex.Match(d, "^([0-9]+) &([0-9]+)");
                if (!head.Success || d.Substring(0, d.IndexOf((char)10)).Contains("stripped")) continue;   // a stripped transform belongs to a prefab instance
                long id = long.Parse(head.Groups[2].Value);
                if (head.Groups[1].Value == "1") { names[id] = Regex.Match(d, "m_Name: (.*)").Groups[1].Value.Trim(); }
                else if (head.Groups[1].Value == "4")
                {
                    bool plain = Regex.IsMatch(d, "m_LocalRotation: [{]x: -?0, y: -?0, z: -?0, w: 1[}]");
                    var q = Regex.Match(d, "m_LocalRotation: [{]x: ([-0-9.eE]+), y: ([-0-9.eE]+), z: ([-0-9.eE]+), w: ([-0-9.eE]+)[}]");
                    float Q(int i) => float.Parse(q.Groups[i].Value, culture);
                    tf[id] = new SceneTransform { Plain = plain, Rot = new Quaternion(Q(1), Q(2), Q(3), Q(4)), Pos = V(d, "m_LocalPosition"), Scale = V(d, "m_LocalScale"), Father = long.Parse(Regex.Match(d, "m_Father: [{]fileID: (-?[0-9]+)[}]").Groups[1].Value) };
                    owner[id] = long.Parse(Regex.Match(d, "m_GameObject: [{]fileID: ([0-9]+)[}]").Groups[1].Value);
                }
            }
            var found = new List<SceneTransform>();
            foreach (var kv in tf)
            {
                string n = names[owner[kv.Key]];
                string fatherName = kv.Value.Father != 0 && tf.ContainsKey(kv.Value.Father) ? names[owner[kv.Value.Father]] : "";
                if (!n.StartsWith("Crate ") && fatherName != "Range") continue;
                Vector3 pos = kv.Value.Pos, scale = kv.Value.Scale; var rot = kv.Value.Rot; long f = kv.Value.Father;
                while (f != 0 && tf.TryGetValue(f, out var up))
                {
                    Assert.IsTrue(up.Plain, "a rotated parent of " + n + ": this test reads the chain as translation and scale only");
                    pos = up.Pos + Vector3.Scale(up.Scale, pos); scale = Vector3.Scale(up.Scale, scale); f = up.Father;
                }
                found.Add(new SceneTransform { Name = n, FatherName = fatherName, Pos = pos, Scale = scale, Rot = rot });
            }
            return found;
        }

        [Test] public void SandboxPrefab_KeepsTheScenesCrateTransforms()
        {
            var want = new Dictionary<string, SceneTransform>();
            foreach (var t in SceneBoxes()) if (t.Name.StartsWith("Crate ")) want[t.Name] = t;
            Assert.AreEqual(8, want.Count, "the scene's crates");
            var p = Prefab();
            foreach (var kv in want)
            {
                var got = p.transform.Find(kv.Key);
                Assert.IsNotNull(got, kv.Key);
                Assert.AreEqual(0f, Vector3.Distance(kv.Value.Pos, got.position), 1e-3f, kv.Key + " position");
                Assert.AreEqual(0f, Vector3.Distance(kv.Value.Scale, got.lossyScale), 1e-3f, kv.Key + " scale");
                Assert.AreEqual(0f, Quaternion.Angle(kv.Value.Rot, got.rotation), .05f, kv.Key + " rotation");
            }
        }

        [Test] public void SandboxPrefab_KeepsTheScenesSixteenRangeBoxes_Ramp_Included()
        {
            var want = new List<SceneTransform>();
            foreach (var t in SceneBoxes()) if (t.FatherName == "Range") want.Add(t);
            Assert.AreEqual(16, want.Count, "the scene's range boxes");
            var boxes = new List<Transform>(Prefab().transform.Find("Range").GetComponentsInChildren<Transform>(true));
            boxes.RemoveAt(0);   // Range itself
            Assert.AreEqual(16, boxes.Count);
            bool anyTilted = false;
            foreach (var w in want)
            {
                // the boxes are all named Cube: pair each with the prefab box at the same place, one to one
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < boxes.Count; i++) { float d = Vector3.Distance(w.Pos, boxes[i].position); if (d < bestD) { bestD = d; best = i; } }
                Assert.Less(bestD, 1e-3f, "a prefab box at " + w.Pos);
                var got = boxes[best]; boxes.RemoveAt(best);
                Assert.AreEqual(0f, Vector3.Distance(w.Scale, got.lossyScale), 1e-3f, "scale at " + w.Pos);
                Assert.AreEqual(0f, Quaternion.Angle(w.Rot, got.rotation), .05f, "rotation at " + w.Pos);
                if (Quaternion.Angle(w.Rot, Quaternion.identity) > 1f) anyTilted = true;
            }
            Assert.IsTrue(anyTilted, "the range has a tilted box (the ramp), so rotation is really compared");
        }

        [Test] public void SandboxPrefab_NeedsNoScriptAndNoPackAsset()
        {
            var p = Prefab();
            Assert.AreEqual(0, p.GetComponentsInChildren<MonoBehaviour>(true).Length, "no scripts (FmTarget is stripped)");
            string yaml = System.IO.File.ReadAllText(PrefabPath);
            var allowed = new HashSet<string> { "Assets/FrameMech/FmBlock.mat", "Assets/FrameMech/FmFloor.mat" };
            foreach (Match m in Regex.Matches(yaml, @"guid: ([0-9a-f]{32})"))
            {
                string g = m.Groups[1].Value;
                if (g.StartsWith("0000000000000000")) continue;   // Unity's built-in cube mesh
                Assert.Contains(AssetDatabase.GUIDToAssetPath(g), new List<string>(allowed), "the prefab references " + g);
            }
        }

        // ---- the city carries its settings across a swap

        [Test] public void City_KeepsItsSettingsAndSeed_WhenTheLevelIsLeft()
        {
            var city = new CityLevel(null);
            var go = new GameObject("test runner");
            try
            {
                var r = go.AddComponent<MetroLabRunner>();   // no Start in EditMode: only the carry rule runs
                var s = MetroSettings.Default(9); s.Trams = 3; s.Rail = 0;
                r.Settings = s; r.Seed = 9;
                city.Remember(r);
                Assert.AreEqual(3, city.Settings.Trams); Assert.AreEqual(0, city.Settings.Rail); Assert.AreEqual(9, city.SeedValue);
                Assert.AreEqual(9, city.Seed, "the level reports the carried seed while it is not built");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test] public void City_Remember_IgnoresALevelThatWasNeverBuilt()
        {
            var city = new CityLevel(null); var before = city.Settings;
            city.Remember(null);
            Assert.AreEqual(before, city.Settings); Assert.AreEqual(4, city.SeedValue);
        }
    }

}
