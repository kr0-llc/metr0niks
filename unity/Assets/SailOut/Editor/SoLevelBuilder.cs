// SailOut: the level list. Every demo scene the Daelonik packs ship becomes a level (found by search, so Neon City,
// Neon Buildings, High City and Underground join the list as soon as they are imported), then the Neon Ads street,
// the Neon Ads catalogue, and the Gallery: an empty floor with every pack prefab laid out in labelled rows.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoLevelBuilder
    {
        const string Packs = "Assets/_DLNK";
        const string AdsFolder = Packs + "/Neon props - Ads";

        public static List<SoLevel> BuildAll()
        {
            var list = new List<SoLevel>();
            if (System.IO.File.Exists(SoRebuild.M1Path)) list.Add(new SoLevel { Name = "Undercity rebuild", Scene = SoRebuild.M1Path, Note = "sections lifted whole from the Neon demos (M1 slums)" });
            list.Add(SoUndercity.Build());   // the first, generated Neon Undercity (retired once the rebuild is accepted)
            // Pack demo scenes other than Neon Ads' own two (those get the stage treatment below).
            var demos = AssetDatabase.FindAssets("t:Scene", new[] { Packs })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.StartsWith(AdsFolder) && !p.Contains("/BundleSource/"))
                .OrderBy(p => p).ToList();
            // Playable demo areas first, the packs' showrooms after them.
            var order = Names.Keys.ToList();
            foreach (var p in demos.OrderBy(p => { int i = order.IndexOf(Path.GetFileNameWithoutExtension(p)); return i < 0 ? 99 : i; }).ThenBy(p => p))
            {
                string file = Path.GetFileNameWithoutExtension(p);
                Names.TryGetValue(file, out var nn);
                string name = nn.name ?? file, note = nn.note ?? p.Substring(Packs.Length + 1).Split('/')[0] + " scene";
                list.Add(SoSceneBuilder.CopyLevel(p, "Pack_" + Safe(file), name, note, false));
            }
            list.Add(SoSceneBuilder.CopyLevel(SoSceneBuilder.AdsDemo, "NeonAdsStreet", "Neon Ads street",
                "Neon Ads demo; its street is Neon City prefabs", true, new Vector3(-2.5f, 0f, -48f), 0f));
            list.Add(SoSceneBuilder.CopyLevel(AdsCatalogue, "NeonAdsCatalogue", "Neon Ads catalogue",
                "the pack's own showroom of every ad", true));
            // The Gallery in four parts: all 2900 pieces in one scene took minutes to load in Play mode.
            const string cb = Packs + "/Neon City/[Prefabs]/City Builder/";
            list.Add(Gallery("GalleryBasic", "Gallery: city basics", "walls, floors, roads, terrain, active pieces",
                p => p.StartsWith(cb + "0_Basic") || p.StartsWith(cb + "3_Active") || !p.StartsWith(Packs + "/Neon")));
            list.Add(Gallery("GalleryDeco", "Gallery: city deco", "signs, props, cables, decoration", p => p.StartsWith(cb + "2_Deco")));
            list.Add(Gallery("GalleryPremade", "Gallery: premade", "whole buildings, rooms, High City and Underground pieces", p => p.StartsWith(cb + "1_Premade")));
            list.Add(Gallery("GalleryAds", "Gallery: Neon Ads", "every screen, hologram and neon piece", p => p.StartsWith(AdsFolder)));
            return list;
        }

        static readonly Dictionary<string, (string name, string note)> Names = new Dictionary<string, (string, string)>
        {
            { "NeonScene00", ("Neon City 1", "Neon City demo street") },
            { "NeonScene01", ("Neon City 2", "Neon City demo street") },
            { "NeonScene02", ("Neon City 3", "Neon City demo street") },
            { "NeonBuildings00", ("Neon Buildings", "Neon Buildings demo: premade blocks") },
            { "Neon High City", ("Neon High City", "High City demo: platforms and bridges") },
            { "NeonUnderground00", ("Neon Underground", "Underground demo: metro and tunnels") },
            { "NeonAssets", ("Neon City showroom", "the pack's own layout of its pieces") },
            { "NeonAssetsUnderground", ("Underground showroom", "the expansion's own layout of its pieces") },
        };

        const string AdsCatalogue = AdsFolder + "/Scene/Neon ADS Assets.unity";

        static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

        // Every prefab under the Daelonik packs, one row per folder, wrapped at 240 m, on a flat night floor.
        static SoLevel Gallery(string file, string name, string note, System.Func<string, bool> take)
        {
            string dst = $"{SoSceneBuilder.LevelDir}/{file}.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SoSceneBuilder.Stage();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Gallery");
            var byFolder = AssetDatabase.FindAssets("t:Prefab", new[] { Packs })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(take)
                .GroupBy(p => Path.GetDirectoryName(p).Replace('\\', '/'))
                .OrderBy(g => g.Key);
            const float wrap = 240f, gap = 4f;
            float z = 0f; int count = 0;
            foreach (var group in byFolder)
            {
                string label = group.Key.Substring(Packs.Length + 1).Replace("[Prefabs]/", "");
                var row = new GameObject(label); row.transform.SetParent(root.transform);
                float x = 0f, depth = 0f;
                Label(row.transform, font, label, new Vector3(-6f, 0.2f, z));
                foreach (var path in group.OrderBy(p => p))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab || prefab.GetComponentsInChildren<Renderer>(true).Length == 0) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, row.transform);
                    Strip(go);
                    if (go.GetComponentsInChildren<Renderer>(true).Length == 0) { Object.DestroyImmediate(go); continue; }   // only particles or lines
                    var b = Bounds(go);
                    float w = Mathf.Clamp(b.size.x, 1f, 120f), d = Mathf.Clamp(b.size.z, 1f, 120f);
                    if (x > 0f && x + w > wrap) { x = 0f; z += depth + 10f; depth = 0f; }
                    // Sit it on the floor with its left edge at x.
                    go.transform.position += new Vector3(x - b.min.x, -b.min.y, z - b.min.z);
                    x += w + gap; depth = Mathf.Max(depth, d);
                    count++;
                }
                z += depth + 18f;
            }
            var spawn = new GameObject("SailOut Spawn");
            spawn.transform.SetPositionAndRotation(new Vector3(-20f, 0f, -20f), Quaternion.Euler(0f, 45f, 0f));
            EditorSceneManager.SaveScene(scene, dst);
            return new SoLevel { Name = name, Scene = dst, Note = $"{note}: {count} pieces in rows by folder" };
        }

        // Display pieces only: cut down to meshes and colliders. Thousands of live lights, scripts,
        // particle systems and probes made the Gallery take minutes to load.
        static void Strip(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform || c is MeshFilter || c is MeshRenderer || c is SkinnedMeshRenderer || c is Collider || c is LODGroup) continue;
                if (c is Rigidbody) continue;   // removed after the joints below
                try { Object.DestroyImmediate(c); }   // a removed-component override on the prefab instance
                catch { if (c is Behaviour b) b.enabled = false; else if (c is Renderer r) r.enabled = false; }
            }
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) { try { Object.DestroyImmediate(rb); } catch { rb.isKinematic = true; } }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // A flat sign on the floor at the start of each row, readable from the mech's height.
        static void Label(Transform parent, Font font, string text, Vector3 at)
        {
            var go = new GameObject("Label " + text);
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, 0f, 0f));
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.font = font; tm.fontSize = 64; tm.characterSize = 0.12f;
            tm.anchor = TextAnchor.UpperRight; tm.color = new Color(0.36f, 0.95f, 1f);
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }
}
