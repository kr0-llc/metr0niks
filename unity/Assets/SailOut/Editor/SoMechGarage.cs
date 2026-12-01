// SailOut: the Mech garage level (kr0 2026-12-01: "a level where i can see the different mech assets that we have from
// protofactor and frame project, in a single place"). Every whole robot and mech prefab from FRAME (Frame_M_BW) and
// Protofactor (Sci Fi Robots Vol 1, the Quadraped Mech) stands on its own pad in a row per family, at its own scale, with
// its Animator playing its default state. Loose weapon parts get one row of their own. A 4 m post marks Bell-E's height.
// Menu: Metr0niks/SailOut/Build Mech Garage (adds the level to SailOutLab's list, or refreshes it).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoMechGarage
    {
        const string File = SoSceneBuilder.LevelDir + "/MechGarage.unity";
        public const string LevelName = "Mech garage";
        static readonly string[] Roots = { "Assets/Frame_M_BW", "Assets/Protofactor" };

        [MenuItem("Metr0niks/SailOut/Build Mech Garage")]
        public static string Build()
        {
            var level = BuildScene();
            // add or refresh the level in SailOutLab's list
            var scene = EditorSceneManager.OpenScene(SoSceneBuilder.ScenePath, OpenSceneMode.Single);
            var lv = Object.FindAnyObjectByType<SoLevels>();
            lv.Levels.RemoveAll(l => l.Name == LevelName);
            lv.Levels.Insert(Mathf.Min(1, lv.Levels.Count), level);
            EditorUtility.SetDirty(lv);
            EditorSceneManager.SaveScene(scene);
            return level.Note;
        }

        static string Family(string path)
        {
            var dir = Path.GetDirectoryName(path).Replace('\\', '/');
            if (dir.StartsWith("Assets/Frame_M_BW")) return "FRAME (Bell-E's pack)";
            foreach (var part in dir.Split('/'))
                if (part != "Prefabs" && part != "Prefab" && part != "AllInOneVersion" && part != "SplitVersion" && !part.StartsWith("Sci Fi") && !part.StartsWith("SciFi") && part != "Assets" && part != "Protofactor")
                    return part;
            return "Protofactor";
        }

        static bool IsPart(string name) =>
            name.StartsWith("Cannon") || name.StartsWith("GatlinGun") || name.StartsWith("Missile") || name.StartsWith("MechBiped_Minigun") ||
            name.StartsWith("MechBiped_Missile") || name.Contains("Weapon");

        static SoLevel BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SoSceneBuilder.Stage();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Mech garage");
            var prefabs = AssetDatabase.FindAssets("t:Prefab", Roots.Where(AssetDatabase.IsValidFolder).ToArray())
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().ToList();
            var rows = prefabs.GroupBy(p => IsPart(Path.GetFileNameWithoutExtension(p)) ? "Weapon parts" : Family(p))
                .OrderBy(g => g.Key.StartsWith("FRAME") ? 0 : g.Key == "Weapon parts" ? 2 : 1).ThenBy(g => g.Key);
            var pad = AssetDatabase.LoadAssetAtPath<Material>(SoSceneBuilder.Root + "/Materials/SoCityFloor.mat");
            float z = 0f; int count = 0;
            const float gap = 3f, wrap = 120f;
            foreach (var g in rows)
            {
                var row = new GameObject(g.Key); row.transform.SetParent(root.transform);
                Label(row.transform, font, g.Key, new Vector3(-3f, 2.2f, z + 2f), 0.9f, TextAnchor.MiddleRight);
                float x = 0f, depth = 0f;
                foreach (var path in g.OrderBy(p => p))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab || prefab.GetComponentsInChildren<Renderer>(true).Length == 0) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, row.transform);
                    Strip(go);
                    var b = Bounds(go);
                    float w = Mathf.Clamp(b.size.x, 2f, 40f) + 2f, d = Mathf.Clamp(b.size.z, 2f, 40f) + 2f;
                    if (x > 0f && x + w > wrap) { x = 0f; z += depth + 8f; depth = 0f; }
                    var at = new Vector3(x + w * 0.5f, 0f, z + d * 0.5f);
                    go.transform.position += at - new Vector3(b.center.x, b.min.y, b.center.z);
                    go.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * go.transform.rotation;   // face the walkway (-z)
                    var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder); p.name = "pad"; p.transform.SetParent(row.transform);
                    p.transform.position = at + Vector3.down * 0.04f; p.transform.localScale = new Vector3(w * 0.9f, 0.05f, d * 0.9f);
                    Object.DestroyImmediate(p.GetComponent<Collider>()); if (pad) p.GetComponent<Renderer>().sharedMaterial = pad;
                    Label(row.transform, font, Path.GetFileNameWithoutExtension(path) + $"  {b.size.y:0.0} m", at + new Vector3(0f, 0.55f, -d * 0.5f - 0.5f), 0.22f);
                    x += w + gap; depth = Mathf.Max(depth, d);
                    count++;
                }
                z += depth + 14f;
            }
            // Bell-E's height: a 4 m post at the front
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.name = "Bell-E height 4 m"; post.transform.SetParent(root.transform);
            post.transform.position = new Vector3(-8f, 2f, -6f); post.transform.localScale = new Vector3(0.3f, 4f, 0.3f);
            Label(root.transform, font, "Bell-E: 4 m", new Vector3(-8f, 4.6f, -6f), 0.4f);
            // light the hall: the garage is loaded into the lab at night, so it carries its own light. A key from the front (the mechs
            // face -z, the walkway), a cool fill from behind, and a few soft point lights over the rows; no shadows (task M-5: the
            // first build read as dark silhouettes and the labels were flat on the floor).
            var key = new GameObject("key light").AddComponent<Light>(); key.transform.SetParent(root.transform);
            key.type = LightType.Directional; key.intensity = 1.6f; key.color = new Color(1f, 0.96f, 0.9f); key.shadows = LightShadows.None;
            key.transform.rotation = Quaternion.Euler(38f, 15f, 0f);
            var fill = new GameObject("fill light").AddComponent<Light>(); fill.transform.SetParent(root.transform);
            fill.type = LightType.Directional; fill.intensity = 0.7f; fill.color = new Color(0.6f, 0.75f, 1f); fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(30f, 200f, 0f);
            for (float lz = 0f; lz <= z; lz += 30f)
                for (float lx = 0f; lx <= wrap; lx += 40f)
                {
                    var l = new GameObject("hall light").AddComponent<Light>(); l.transform.SetParent(root.transform);
                    l.type = LightType.Point; l.range = 45f; l.intensity = 40f; l.color = new Color(0.85f, 0.9f, 1f); l.shadows = LightShadows.None;
                    l.transform.position = new Vector3(lx, 14f, lz);
                }
            var spawn = new GameObject("SailOut Spawn");
            spawn.transform.SetPositionAndRotation(new Vector3(-10f, 0f, -14f), Quaternion.Euler(0f, 35f, 0f));
            EditorSceneManager.SaveScene(scene, File);
            return new SoLevel { Name = LevelName, Scene = File, Note = $"every FRAME and Protofactor mech and robot, {count} prefabs in rows by family" };
        }

        // Keep what shows and moves (meshes, skinned meshes, Animators); drop scripts, physics, audio and particles.
        static void Strip(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform || c is MeshFilter || c is MeshRenderer || c is SkinnedMeshRenderer || c is Animator || c is LODGroup) continue;
                try { Object.DestroyImmediate(c); } catch { if (c is Behaviour b) b.enabled = false; }
            }
            foreach (var a in go.GetComponentsInChildren<Animator>(true)) { a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullCompletely; }
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void Label(Transform parent, Font font, string text, Vector3 at, float size, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("label " + text); go.transform.SetParent(parent);
            go.transform.position = at; go.transform.rotation = Quaternion.identity;   // upright, readable from the walkway at -z
            var tm = go.AddComponent<TextMesh>(); tm.text = text; tm.font = font; tm.fontSize = 64; tm.characterSize = size * 0.25f;
            tm.anchor = anchor; tm.color = new Color(0.36f, 0.95f, 1f);
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }
}
