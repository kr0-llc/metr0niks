// SailOut Foundry v2: a contact sheet of the Industrial Zone pack's HERO buildings, parts and ground assets, each beside a 4 m post (Bell-E's height),
// so pieces are chosen by shape and scale. Renders one tile per mesh into <dir>/<name>.png in an empty scene; tools/maps/foundry_contact_sheet.py lays them out.
// Batch entry: SailOut.Foundry.FoundryContactSheet.Render("/tmp/...").
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SailOut.Foundry
{
    public static class FoundryContactSheet
    {
        static readonly string[] Dirs = { "Assets/_IndustrialZone/Meshes/HERO_Buildings_2K", "Assets/_IndustrialZone/Meshes/HERO_Buildings_Parts_2K", "Assets/_IndustrialZone/Meshes/HERO_Ground_Assts_2K" };

        public static string Render(string dir, int w = 480, int h = 360)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.6f; sun.transform.rotation = Quaternion.Euler(40f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.17f, 0.2f); cam.fieldOfView = 35f; cam.farClipPlane = 5000f;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.transform.localScale = new Vector3(0.8f, 4f, 0.8f);
            var red = new Material(Shader.Find("Universal Render Pipeline/Unlit")); red.color = new Color(1f, 0.15f, 0.3f); post.GetComponent<Renderer>().sharedMaterial = red;
            var rt = new RenderTexture(w, h, 24); var tex = new Texture2D(w, h, TextureFormat.RGB24, false); int n = 0;
            foreach (var path in Dirs.SelectMany(d => AssetDatabase.FindAssets("t:Model", new[] { d }).Select(AssetDatabase.GUIDToAssetPath)).Distinct().OrderBy(p => p))
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!src) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
                var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { Object.DestroyImmediate(go); continue; }
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);   // centred, standing on y 0
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                post.transform.position = new Vector3(b.min.x - 3f, 2f, b.min.z - 3f);
                float rad = b.extents.magnitude; var dirv = new Vector3(-1f, 0.75f, -1.2f).normalized;
                cam.transform.position = b.center + dirv * rad / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f; cam.transform.LookAt(b.center);
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                var name = Path.GetFileNameWithoutExtension(path);
                File.WriteAllBytes(Path.Combine(dir, $"{name}__{b.size.x:0}x{b.size.z:0}x{b.size.y:0}.png"), tex.EncodeToPNG());
                Object.DestroyImmediate(go); n++;
            }
            return $"{n} tiles in {dir}";
        }
    }
}
