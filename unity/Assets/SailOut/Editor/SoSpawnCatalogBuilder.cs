// SailOut D-1: builds the placeable-enemy catalogue (Enemies/SoSpawnCatalog.asset, not Resources) the F4 picker and the `spawn` command read.
//   riot drone       SailOut's real SoDrone (made at run time by SoDrones from the Orb_01 template), with its AI.
//   Protofactor      the seven robots, instanced as they are (Strip at run time keeps meshes and the Animator), as targets.
//   Hardlight        the one-mesh Tripo models in Hardlight's HlMeshRefs (read as data: no Hardlight assembly, no Sim), each baked into
//                    a prefab under Assets/SailOut/Enemies (a URP Lit material with the baked texture). View only, as targets.
// Menu: Metr0niks/SailOut/Build Enemy Catalogue. The scene builders call Wire(rig) to put a SoSpawner on the rig.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoSpawnCatalogBuilder
    {
        const string Dir = SoSceneBuilder.Root + "/Enemies";
        const string CatalogPath = SoSceneBuilder.Root + "/Enemies/SoSpawnCatalog.asset";
        const string Refs = "Assets/Hardlight/Resources/HlMeshRefs.asset";

        // Protofactor: console name, prefab file name, hp
        static readonly (string name, string prefab, float hp)[] Robots =
        {
            ("assault robot", "AssaultMech", 400f), ("mech biped", "MechBiped_AllInOne", 500f), ("quadraped mech", "QuadrapedMech_Army", 700f),
            ("droid-oi", "Droid-01_Commando", 250f), ("spider bot", "SpiderBot", 300f), ("transport mech", "TransportMech", 600f),
            ("scientist droid", "ScientistDroid_Tint1", 150f),
        };

        // Hardlight: console name, mesh in HlMeshRefs, longest side in metres, yaw to face +Z (TripoKit.Yaw), hp, note
        static readonly (string name, string mesh, float size, float yaw, float hp, string note)[] Hl =
        {
            ("hl walker", "police-walker", 5.5f, 0f, 300f, "police walker body, no legs"),
            ("hl drone", "riot-drone", 3.2f, 90f, 120f, "Hardlight riot drone, no rotors"),
            ("hl riot captain", "elite-torso", 4.0f, 0f, 500f, "Elite torso only"),
            ("hl juggernaut", "juggernaut-torso", 6.0f, 88.78f, 900f, "torso only"),
            ("hl warden", "warden-hull", 7.0f, 0f, 700f, "hull only"),
        };

        [MenuItem("Metr0niks/SailOut/Build Enemy Catalogue")]
        public static string Build()
        {
            Directory.CreateDirectory(Dir); Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            var cat = AssetDatabase.LoadAssetAtPath<SoSpawnCatalog>(CatalogPath);
            if (!cat) { cat = ScriptableObject.CreateInstance<SoSpawnCatalog>(); AssetDatabase.CreateAsset(cat, CatalogPath); }
            cat.Entries = new List<SoSpawnCatalog.Entry>();
            cat.Entries.Add(new SoSpawnCatalog.Entry { Name = "riot drone", Group = "SailOut", Drone = true, Hp = 60f, Note = "Orb_01, hovers and fires" });

            foreach (var r in Robots)
            {
                var guid = AssetDatabase.FindAssets(r.prefab + " t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                    .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == r.prefab);
                var prefab = guid != null ? AssetDatabase.LoadAssetAtPath<GameObject>(guid) : null;
                if (!prefab) { Debug.LogWarning("SoSpawnCatalog: no prefab " + r.prefab); continue; }
                cat.Entries.Add(new SoSpawnCatalog.Entry { Name = r.name, Group = "Protofactor", Prefab = prefab, Hp = r.hp });
            }

            var refs = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(Refs));
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var h in Hl)
            {
                var (mesh, tex) = Find(refs, h.mesh);
                if (!mesh) { Debug.LogWarning("SoSpawnCatalog: no Hardlight mesh " + h.mesh); continue; }
                var prefab = BakePrefab(h.name, mesh, tex, h.size, h.yaw, lit);
                cat.Entries.Add(new SoSpawnCatalog.Entry { Name = h.name, Group = "Hardlight (view only)", Prefab = prefab, Hp = h.hp, Note = h.note });
            }
            var (hull, htex) = Find(refs, "tick-hull"); var (leg, ltex) = Find(refs, "tick-leg");
            if (hull && leg) cat.Entries.Add(new SoSpawnCatalog.Entry { Name = "hl tick", Group = "Hardlight (view only)", Prefab = BakeTick(hull, htex, leg, ltex, lit), Hp = 60f, Note = "hull and six legs, still" });

            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            return "enemy catalogue: " + string.Join(", ", cat.Entries.Select(e => e.Name));
        }

        public static void Wire(GameObject rig)
        {
            var cat = AssetDatabase.LoadAssetAtPath<SoSpawnCatalog>(CatalogPath);
            if (!cat) { Build(); cat = AssetDatabase.LoadAssetAtPath<SoSpawnCatalog>(CatalogPath); }
            var sp = rig.GetComponent<SoSpawner>() ?? rig.AddComponent<SoSpawner>();
            sp.Catalog = cat;
        }

        static (Mesh, Texture2D) Find(SerializedObject refs, string name)
        {
            var arr = refs.FindProperty("entries");
            for (int i = 0; i < arr.arraySize; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("name").stringValue != name) continue;
                return (e.FindPropertyRelative("mesh").objectReferenceValue as Mesh, e.FindPropertyRelative("texture").objectReferenceValue as Texture2D);
            }
            return (null, null);
        }

        static Material Mat(string name, Texture2D tex, Shader lit)
        {
            string path = Dir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 0.15f); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static GameObject BakePrefab(string name, Mesh mesh, Texture2D tex, float size, float yaw, Shader lit)
        {
            var root = new GameObject(name);
            var m = Part(root.transform, "mesh", mesh, Mat(name.Replace(' ', '_'), tex, lit));
            float s = size / Mathf.Max(mesh.bounds.size.x, mesh.bounds.size.y, mesh.bounds.size.z);
            m.transform.localScale = Vector3.one * s;
            m.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return Save(root, name);
        }

        // The tick as Hardlight's TickView mounts it (hull 1.9 m, six legs 1.35 m long on hips ringed round the hull, splayed 42 degrees)
        static GameObject BakeTick(Mesh hull, Texture2D htex, Mesh leg, Texture2D ltex, Shader lit)
        {
            var root = new GameObject("hl tick");
            var hm = Part(root.transform, "hull", hull, Mat("hl_tick_hull", htex, lit));
            float hs = 1.9f / Mathf.Max(hull.bounds.size.x, hull.bounds.size.y, hull.bounds.size.z);
            hm.transform.localScale = Vector3.one * hs; hm.transform.localRotation = Quaternion.Euler(0f, 61.38f, 0f);
            hm.transform.localPosition = -(hm.transform.localRotation * (hull.bounds.center * hs)) + Vector3.up * 1.0f;
            var lmat = Mat("hl_tick_leg", ltex, lit);
            float ls = 1.35f / leg.bounds.size.y;
            var pivot = leg.bounds.min + Vector3.Scale(new Vector3(0.5f, 0.97f, 0.48f), leg.bounds.size);
            for (int i = 0; i < 6; i++)
            {
                var dir = Quaternion.Euler(0f, 30f + 60f * i, 0f) * Vector3.forward;
                var holder = new GameObject("leg " + i); holder.transform.SetParent(root.transform, false);
                holder.transform.localPosition = dir * 0.6f + Vector3.up * 0.95f;
                holder.transform.localRotation = Quaternion.FromToRotation(Vector3.down, dir * Mathf.Sin(42f * Mathf.Deg2Rad) + Vector3.down * Mathf.Cos(42f * Mathf.Deg2Rad));
                var lm = Part(holder.transform, "mesh", leg, lmat);
                lm.transform.localScale = Vector3.one * ls; lm.transform.localRotation = Quaternion.Euler(0f, 61.38f, 0f);
                lm.transform.localPosition = -(lm.transform.localRotation * (pivot * ls));
            }
            return Save(root, "hl tick");
        }

        static GameObject Save(GameObject root, string name)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(root, Dir + "/" + name.Replace(' ', '_') + ".prefab");
            Object.DestroyImmediate(root);
            return p;
        }
    }
}
