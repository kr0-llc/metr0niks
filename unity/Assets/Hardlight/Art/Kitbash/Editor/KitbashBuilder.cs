using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hardlight.Kitbash
{
    // ASSET-102: kr0's district kitbash in Unity. art/hardlight/kit/kitbash/blender/resign.py writes the pack GLBs (Art/Kitbash/<pack>/, three
    // materials KB_Lit, KB_Glow, KB_Glass, our palette in vertex colour) and the Undercity kit GLBs (Art/Meshes/UndercityKit/uc-kit-*). This:
    //   1. keeps three InkLit materials in Art/Kitbash/Materials (lit and glass: vertex colour; glow: vertex colour as emission);
    //   2. saves a prefab per pack in Art/Kitbash/Prefabs with the glTFast materials remapped onto those three (the master city too: a
    //      preview prefab only, never the level);
    //   3. lays every prefab out in Hardlight/Lab/KitbashPreview.unity (not in Build Settings);
    //   4. writes the uc-kit-* entries of HlMeshRefs (only those: the other entries and their textures are left as they are), so the build
    //      carries the kit meshes and nothing else of the kitbash.
    // Menu: Hardlight > Build > Kitbash (ASSET-102).
    public static class KitbashBuilder
    {
        public const string Root = "Assets/Hardlight/Art/Kitbash", PrefabDir = Root + "/Prefabs", MatDir = Root + "/Materials",
            KitDir = "Assets/Hardlight/Art/Meshes/UndercityKit", Scene = "Assets/Hardlight/Lab/KitbashPreview.unity", RefsPath = "Assets/Hardlight/Resources/HlMeshRefs.asset";
        public static readonly string[] Roles = { "KB_Lit", "KB_Glow", "KB_Glass" };

        [MenuItem("Hardlight/Build/Kitbash (ASSET-102)")]
        public static void BuildAll()
        {
            var mats = Materials();
            var prefabs = Prefabs(mats);
            PreviewScene(prefabs);
            MeshRefs();
            AssetDatabase.SaveAssets();
            Debug.Log("KITBASH built: " + prefabs.Count + " prefabs, scene " + Scene);
        }

        public static Material[] Materials()
        {
            Directory.CreateDirectory(MatDir);
            var shader = Shader.Find("Hardlight/InkLit");
            var outm = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                string path = MatDir + "/" + Roles[i].ToLowerInvariant().Replace('_', '-') + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetColor("_BaseColor", Color.white); m.SetFloat("_UseVertexColor", 1f);
                if (i == 1) { m.SetFloat("_EmissionFromVertex", 1f); m.SetColor("_EmissionColor", new Color(1.6f, 1.6f, 1.6f, 1f)); }
                else { m.SetFloat("_EmissionFromVertex", 0f); m.SetColor("_EmissionColor", Color.black); }
                EditorUtility.SetDirty(m); outm[i] = m;
            }
            return outm;
        }

        /// The pack GLBs under Art/Kitbash (one folder each).
        public static List<string> Glbs()
        {
            var l = new List<string>();
            foreach (var g in AssetDatabase.FindAssets("t:GameObject", new[] { Root }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith(".glb")) l.Add(p);
            }
            l.Sort(System.StringComparer.Ordinal);
            return l;
        }

        public static int RoleOf(Material m)
        {
            if (m == null) return 0;
            for (int i = 0; i < Roles.Length; i++) if (m.name.StartsWith(Roles[i], System.StringComparison.Ordinal)) return i;
            return 0;
        }

        public static List<GameObject> Prefabs(Material[] mats)
        {
            Directory.CreateDirectory(PrefabDir);
            var outp = new List<GameObject>();
            foreach (var glb in Glbs())
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
                if (src == null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = Path.GetFileNameWithoutExtension(glb);
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var sm = r.sharedMaterials;
                    for (int i = 0; i < sm.Length; i++) sm[i] = mats[RoleOf(sm[i])];
                    r.sharedMaterials = sm;
                }
                DropPieces(inst);
                var path = PrefabDir + "/" + inst.name + ".prefab";
                outp.Add(PrefabUtility.SaveAsPrefabAsset(inst, path));
                Object.DestroyImmediate(inst);
            }
            return outp;
        }

        /// Destroys every node KitbashNames.Dropped names (the State slogan boards) under root; returns how many went.
        public static int DropPieces(GameObject root)
        {
            var gone = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root.transform && KitbashNames.Dropped(t.name) && (t.parent == null || !KitbashNames.Dropped(t.parent.name))) gone.Add(t.gameObject);
            foreach (var g in gone) Object.DestroyImmediate(g);
            return gone.Count;
        }

        /// Drops the State slogan boards from the prefabs already built, in place (no rebuild, so the other pieces keep their file ids). The
        /// preview scene holds prefab instances, so it follows. Batch: -executeMethod Hardlight.Kitbash.KitbashBuilder.DropStatePieces
        [MenuItem("Hardlight/Build/Kitbash: drop the State boards")]
        public static void DropStatePieces()
        {
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var root = PrefabUtility.LoadPrefabContents(path);
                try { int k = DropPieces(root); if (k > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); n += k; Debug.Log("KITBASH dropped " + k + " from " + path); } }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("KITBASH dropped " + n + " State boards");
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// Every pack on a grid of four columns (24 m gaps), the master city in a row of its own behind; a sun and an orthographic 3/4 camera
        /// fitted to it all.
        public static void PreviewScene(List<GameObject> prefabs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.2f; sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            const int Cols = 4; const float Gap = 24f;
            float x = 0f, z = 0f, rowDepth = 0f; int col = 0;
            Bounds all = new Bounds(Vector3.zero, Vector3.zero); bool first = true;
            GameObject master = null;
            foreach (var p in prefabs)
            {
                if (p == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(p, scene);
                if (go.name.Contains("city_master")) { master = go; continue; }
                var b = BoundsOf(go);
                if (col == Cols) { col = 0; x = 0f; z += rowDepth + Gap; rowDepth = 0f; }
                go.transform.position = new Vector3(x - b.min.x, 0f, z - b.min.z);
                x += b.size.x + Gap; rowDepth = Mathf.Max(rowDepth, b.size.z); col++;
                var nb = BoundsOf(go); if (first) { all = nb; first = false; } else all.Encapsulate(nb);
            }
            if (master != null)
            {
                var b = BoundsOf(master);
                master.transform.position = new Vector3(all.center.x - b.center.x, 0f, all.max.z + Gap * 2f - b.min.z);
                all.Encapsulate(BoundsOf(master));
            }
            var cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.farClipPlane = 6000f;
            cam.orthographic = true;
            cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            cam.transform.position = all.center - cam.transform.forward * 2000f;
            cam.orthographicSize = Mathf.Max(all.size.x / (16f / 9f), all.size.z * Mathf.Sin(50f * Mathf.Deg2Rad) + all.size.y) * 0.52f;
            Directory.CreateDirectory(Path.GetDirectoryName(Scene));
            EditorSceneManager.SaveScene(scene, Scene);
        }

        /// The uc-kit-* entries of HlMeshRefs from Art/Meshes/UndercityKit (Rebuild Mesh Refs picks the same GLBs up; this writes only them).
        public static int MeshRefs()
        {
            var refs = AssetDatabase.LoadAssetAtPath<HlMeshRefs>(RefsPath);
            if (refs == null) { Debug.LogError("KITBASH no " + RefsPath); return 0; }
            var list = new List<HlMeshRefs.Entry>();
            foreach (var e in refs.entries) if (e != null && !e.name.StartsWith(UndercityKitbash.Prefix, System.StringComparison.Ordinal)) list.Add(e);
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:GameObject", new[] { KitDir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (!p.EndsWith(".glb")) continue;
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                var mf = go != null ? go.GetComponentInChildren<MeshFilter>(true) : null;
                if (mf == null || mf.sharedMesh == null) continue;
                list.Add(new HlMeshRefs.Entry { name = Path.GetFileNameWithoutExtension(p), mesh = mf.sharedMesh, texture = null }); n++;
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            refs.entries = list.ToArray();
            EditorUtility.SetDirty(refs);
            return n;
        }
    }
}
