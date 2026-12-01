// SailOut Foundry v2, task V2: makes the Industrial Zone pack's imported materials usable in URP.
// The FBX bring their materials in as Universal Render Pipeline/Lit already, but the assemblies' mask-blended Blender materials
// ("Steel_refinery_02_rust_panel", "Clarifier_03_concrete_main") have no base texture (the pack blends tiles by a mask the export cannot bake).
// This maps each such material to one shared URP Lit material per tile kind ("Rust_panel": Rust_panel_color / _normal / _metal), stored in
// Assets/_IndustrialZone/Materials/ (gitignored with the pack), through the importer's material remap. Props whose own material already has a
// base texture are left alone. It also sets the heavy meshes to no Read/Write and Medium mesh compression. Safe to run twice.
// Menu: SailOut/Fix Foundry v2 materials. Batch entry: Fix().
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.Foundry
{
    public static class FoundryMaterials
    {
        const string Pack = "Assets/_IndustrialZone";
        const string Tex = Pack + "/Textures";
        const string MatDir = Pack + "/Materials";
        const int HeavyTriangles = 50000;

        // the pack names a mask material "<Set>_<NN>_<tile>" ("Steel_refinery_02_rust_panel"), "<Set>_<tile>" ("Oil_plant_beams_trim") or a bare tile;
        // the tile is the longest known texture set the name ends with. Names with no set of their own map to the nearest one.
        static readonly Dictionary<string, string> Alias = new Dictionary<string, string>
        {
            ["concrete_main"] = "concrete_panel", ["main"] = "concrete_panel", ["rust-chrome_panel"] = "chrome_panel", ["basic_yellow"] = "yellow_basic",
            ["glass_basic"] = "glass", ["concrete_ground"] = "concrete_ground",
        };
        static string Tile(string name, Dictionary<string, string> kinds)
        {
            string n = name.ToLowerInvariant(), best = null;
            foreach (var k in kinds.Keys.Concat(Alias.Keys))
                if ((n == k || n.EndsWith("_" + k)) && (best == null || k.Length > best.Length)) best = k;
            if (best == null) return null;
            if (Alias.TryGetValue(best, out var a)) best = a;
            return kinds.TryGetValue(best, out var stem) ? stem : null;
        }

        [MenuItem("SailOut/Fix Foundry v2 materials")]
        public static string Fix()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "..", MatDir));
            // tile kinds that exist as texture sets: lower-case name -> the file stem, e.g. "rust_panel" -> "Rust_panel"
            var kinds = new Dictionary<string, string>();
            foreach (var p in Directory.GetFiles(Path.Combine(Application.dataPath, "..", Tex), "*_color.jpg"))
            {
                var stem = Path.GetFileName(p).Replace("_color.jpg", "");
                kinds[stem.ToLowerInvariant()] = stem;
            }
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            int remapped = 0, heavy = 0, left = 0, files = 0; var leftNames = new HashSet<string>();
            var cache = new Dictionary<string, Material>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in AssetDatabase.FindAssets("t:Model", new[] { Pack + "/Meshes" }).Select(AssetDatabase.GUIDToAssetPath))
                {
                    var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (!imp) continue;
                    files++;
                    bool dirty = false;
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var mats = new HashSet<Material>();
                    if (asset) foreach (var r in asset.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m) mats.Add(m);
                    foreach (var m in mats)
                    {
                        if (AssetDatabase.GetAssetPath(m) != path) continue;                          // already remapped
                        var b = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                        if (b) continue;                                                              // a prop with its own colour texture
                        var stem = Tile(m.name, kinds);
                        if (stem == null) { left++; leftNames.Add(m.name); continue; }
                        if (!cache.TryGetValue(stem, out var shared)) cache[stem] = shared = Shared(stem, urpLit);
                        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), shared);
                        remapped++; dirty = true;
                    }
                    if (imp.isReadable || imp.meshCompression != ModelImporterMeshCompression.Medium)
                    {
                        // the manifest's triangle counts are not read here: the big assemblies dominate, so every mesh over HeavyTriangles gets it
                        int tris = 0;
                        if (asset) foreach (var mf in asset.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh) tris += (int)(mf.sharedMesh.GetIndexCount(0) / 3);
                        if (tris >= HeavyTriangles || imp.isReadable) { imp.isReadable = false; imp.meshCompression = ModelImporterMeshCompression.Medium; dirty = true; heavy++; }
                    }
                    if (dirty) imp.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            var msg = $"{files} models, {remapped} materials remapped to {cache.Count} shared tiles, {heavy} meshes set to no Read/Write + Medium compression, {left} untextured left ({string.Join(", ", leftNames.Take(12))})";
            Debug.Log("[FoundryMaterials] " + msg);
            return msg;
        }

        static Material Shared(string stem, Shader urpLit)
        {
            string path = MatDir + "/" + stem + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(urpLit); AssetDatabase.CreateAsset(m, path); }
            Assign(m, "_BaseMap", stem + "_color", false);
            if (Assign(m, "_BumpMap", stem + "_normal", true)) m.EnableKeyword("_NORMALMAP");
            if (Assign(m, "_MetallicGlossMap", stem + "_metal", false)) m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static bool Assign(Material m, string prop, string texName, bool normal)
        {
            string p = Tex + "/" + texName + ".jpg";
            if (!File.Exists(Path.Combine(Application.dataPath, "..", p))) return false;
            if (normal && AssetImporter.GetAtPath(p) is TextureImporter ti && ti.textureType != TextureImporterType.NormalMap)
            { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            if (!t) return false;
            m.SetTexture(prop, t);
            return true;
        }
    }
}
