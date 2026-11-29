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
            // Pack demo scenes other than Neon Ads' own two (those get the stage treatment below).
            var demos = AssetDatabase.FindAssets("t:Scene", new[] { Packs })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.StartsWith(AdsFolder) && !p.Contains("/BundleSource/"))
                .OrderBy(p => p).ToList();
            foreach (var p in demos)
            {
                string name = Path.GetFileNameWithoutExtension(p);
                string pack = p.Substring(Packs.Length + 1).Split('/')[0];
                list.Add(SoSceneBuilder.CopyLevel(p, "Pack_" + Safe(name), name, pack + " demo", false));
            }
            list.Add(SoSceneBuilder.CopyLevel(SoSceneBuilder.AdsDemo, "NeonAdsStreet", "Neon Ads street",
                "Neon Ads demo; its street is Neon City prefabs", true, new Vector3(-2.5f, 0f, -48f), 0f));
            list.Add(SoSceneBuilder.CopyLevel(AdsCatalogue, "NeonAdsCatalogue", "Neon Ads catalogue",
                "the pack's own showroom of every ad", true));
            list.Add(Gallery());
            return list;
        }

        const string AdsCatalogue = AdsFolder + "/Scene/Neon ADS Assets.unity";

        static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

        // Every prefab under the Daelonik packs, one row per folder, wrapped at 240 m, on a flat night floor.
        static SoLevel Gallery()
        {
            string dst = $"{SoSceneBuilder.LevelDir}/Gallery.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SoSceneBuilder.Stage();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("Gallery");
            var byFolder = AssetDatabase.FindAssets("t:Prefab", new[] { Packs })
                .Select(AssetDatabase.GUIDToAssetPath)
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
            return new SoLevel { Name = "Gallery", Scene = dst, Note = $"empty floor, {count} pack prefabs in rows by folder" };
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
