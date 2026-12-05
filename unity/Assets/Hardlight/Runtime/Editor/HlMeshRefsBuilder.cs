using System.IO;
using UnityEditor;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Writes Resources/HlMeshRefs.asset from the GLBs in Hardlight/Art/Meshes: each model's Mesh by reference, and its base
    // colour texture shrunk to 2048 px (what TripoKit shrinks it to at run time anyway), saved as Art/Meshes/Tex/<name>.jpg with
    // block-compressed import settings. Run it after adding or replacing a GLB: Hardlight > Build > Rebuild Mesh Refs.
    public static class HlMeshRefsBuilder
    {
        const string MeshDir = "Assets/Hardlight/Art/Meshes", TexDir = "Assets/Hardlight/Art/Meshes/Tex", RefsPath = "Assets/Hardlight/Resources/HlMeshRefs.asset";
        public const int Size = 2048;

        [MenuItem("Hardlight/Build/Rebuild Mesh Refs")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(TexDir);
            var entries = new System.Collections.Generic.List<HlMeshRefs.Entry>();
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { MeshDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".glb") || path.Contains("/_retired/")) continue;   // retired meshes stay in the repo, out of the build
                var name = Path.GetFileNameWithoutExtension(path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var mf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>(true) : null;
                var mr = prefab != null ? prefab.GetComponentInChildren<MeshRenderer>(true) : null;
                if (mf == null || mf.sharedMesh == null) { Debug.LogWarning("HLMESH no mesh in " + path); continue; }
                Texture src = null;
                if (mr != null && mr.sharedMaterial != null)
                    foreach (var prop in new[] { "baseColorTexture", "_BaseMap", "_MainTex" })
                        if (mr.sharedMaterial.HasProperty(prop) && mr.sharedMaterial.GetTexture(prop) != null) { src = mr.sharedMaterial.GetTexture(prop); break; }
                Texture2D tex = null;
                if (name.StartsWith("kit-")) src = null;   // kit pieces: vertex-coloured, on the shared atlas; glTFast keeps meshes readable (it has no mesh Read/Write setting), and the kit test asserts isReadable
                if (src != null)
                {
                    var jpg = $"{TexDir}/{name}.jpg";
                    File.WriteAllBytes(jpg, EncodeShrunk(src));
                    AssetDatabase.ImportAsset(jpg, ImportAssetOptions.ForceUpdate);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(jpg);
                    ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.None;
                    ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.maxTextureSize = Size; ti.npotScale = TextureImporterNPOTScale.None;
                    ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.crunchedCompression = false;
                    ti.isReadable = false;
                    ti.SaveAndReimport();
                    tex = AssetDatabase.LoadAssetAtPath<Texture2D>(jpg);
                }
                entries.Add(new HlMeshRefs.Entry { name = name, mesh = mf.sharedMesh, texture = tex });
            }
            float[] strips = new float[0], stripsH = new float[0];
            var atlas = KitAtlas(KitAtlasName, KitLayout, out strips);
            if (atlas != null) entries.Add(new HlMeshRefs.Entry { name = KitAtlasName, mesh = null, texture = atlas });
            var atlasH = KitAtlas(KitAtlasNameH, KitLayoutH, out stripsH);   // the housing set (ASSET-086, slice 4b)
            if (atlasH != null) entries.Add(new HlMeshRefs.Entry { name = KitAtlasNameH, mesh = null, texture = atlasH });
            var ground = GroundAtlas();   // the Foundry floor's atlas G (ASSET-094, slice F1): linear, channel-packed
            if (ground != null) entries.Add(new HlMeshRefs.Entry { name = GroundAtlasName, mesh = null, texture = ground });
            entries.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var refs = AssetDatabase.LoadAssetAtPath<HlMeshRefs>(RefsPath);
            if (refs == null) { refs = ScriptableObject.CreateInstance<HlMeshRefs>(); AssetDatabase.CreateAsset(refs, RefsPath); }
            refs.entries = entries.ToArray();
            refs.foundryKitStrips = strips;
            refs.foundryKitStripsH = stripsH;
            SetJuggernautV5(refs);
            EditorUtility.SetDirty(refs); AssetDatabase.SaveAssets();
            Debug.Log($"HLMESH refs rebuilt: {entries.Count} models");
        }

        // ---- the Juggernaut Robot V5 (GDD-D268): a skinned GLB with its clips, not a rigid Tripo part, so it gets its own two fields
        public const string JuggernautV5Path = MeshDir + "/JuggernautV5/juggernaut-v5.glb";

        [MenuItem("Hardlight/Build/Rebuild Juggernaut V5 Refs")]
        public static void RebuildJuggernautV5()
        {
            var refs = AssetDatabase.LoadAssetAtPath<HlMeshRefs>(RefsPath);
            if (refs == null) { Debug.LogError("HLMESH no " + RefsPath + ": run Rebuild Mesh Refs"); return; }
            SetJuggernautV5(refs);
            EditorUtility.SetDirty(refs); AssetDatabase.SaveAssets();
            Debug.Log($"HLMESH Juggernaut V5: {(refs.juggernautV5 != null ? refs.juggernautV5.name : "missing")}, {refs.juggernautV5Clips.Length} clips");
        }

        static void SetJuggernautV5(HlMeshRefs refs)
        {
            refs.juggernautV5 = AssetDatabase.LoadAssetAtPath<GameObject>(JuggernautV5Path);
            var clips = new System.Collections.Generic.List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(JuggernautV5Path)) if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips.Add(c);
            clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            refs.juggernautV5Clips = clips.ToArray();
        }

        // ---- the Foundry kit (kit plan section 3): the pieces stay readable (KitMeshes merges them on the CPU); the atlas is imported as a
        // 2048 block-compressed, mipped, repeating texture (tools/web/webgl-texture-sizes.py caps it to 1024 on the web), and its strip table is
        // copied from trim_layout.json so the code-built stand-ins sample the same strips.
        public const string KitAtlasName = "foundry-kit-f-trim", KitAtlasNameH = "foundry-kit-h-trim";
        const string KitLayout = "../art/hardlight/kit/foundry/blender/trim_layout.json", KitLayoutH = "../art/hardlight/kit/foundry/blender/trim_layout_h.json";

        // ---- the Foundry floor (slice F1, look paper s5): foundry-ground.png is channel-packed data (R tone, G paint, B paint colour, A ink),
        // so it imports LINEAR (sRGB off), mipped, bilinear, repeat, BC7 2048 desktop (CompressedHQ); tools/web/webgl-texture-sizes.py caps it at 1024 on the web.
        public const string GroundAtlasName = "foundry-ground";

        static Texture2D GroundAtlas()
        {
            string path = TexDir + "/" + GroundAtlasName + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return null;
            bool dirty = ti.textureType != TextureImporterType.Default || ti.sRGBTexture || !ti.mipmapEnabled || ti.maxTextureSize != Size || ti.wrapMode != TextureWrapMode.Repeat
                || ti.textureCompression != TextureImporterCompression.CompressedHQ || ti.isReadable || ti.alphaSource != TextureImporterAlphaSource.FromInput || ti.alphaIsTransparency;
            if (dirty)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false;
                ti.mipmapEnabled = true; ti.anisoLevel = 4; ti.maxTextureSize = Size; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.crunchedCompression = false; ti.isReadable = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D KitAtlas(string atlasName, string layoutPath, out float[] strips)
        {
            strips = new float[0];
            string atlasPath = TexDir + "/" + atlasName + ".jpg";
            var ti = AssetImporter.GetAtPath(atlasPath) as TextureImporter;
            if (ti == null) return null;
            bool dirty = ti.textureType != TextureImporterType.Default || !ti.sRGBTexture || !ti.mipmapEnabled || ti.maxTextureSize != Size || ti.wrapMode != TextureWrapMode.Repeat
                || ti.textureCompression != TextureImporterCompression.CompressedHQ || ti.isReadable;
            if (dirty)
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.None; ti.mipmapEnabled = true;
                ti.anisoLevel = 4; ti.maxTextureSize = Size; ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Repeat;
                ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.crunchedCompression = false; ti.isReadable = false;
                ti.SaveAndReimport();
            }
            var layout = Path.Combine(Application.dataPath, "..", layoutPath);
            if (File.Exists(layout)) strips = KitStrips(File.ReadAllText(layout));
            return AssetDatabase.LoadAssetAtPath<Texture2D>(atlasPath);
        }

        /// The strips the code-built pieces use (panel = the clean `panel` strip, or `mass` in an older layout; trim; pane = glazing; door =
        /// roller; roof = the Rust roof sheets, ASSET-081 r3, or the panel in a layout without one), each its low and high V inside the pad.
        /// ASSET-081 r2: `mass` is the grimy base strip, so the stand-ins read `panel`.
        public static float[] KitStrips(string json)
        {
            var size = System.Text.RegularExpressions.Regex.Match(json, "\"size_px\"\\s*:\\s*(\\d+)");
            var pad = System.Text.RegularExpressions.Regex.Match(json, "\"pad_px\"\\s*:\\s*(\\d+)");
            float n = size.Success ? float.Parse(size.Groups[1].Value) : 2048f, padPx = pad.Success ? float.Parse(pad.Groups[1].Value) : 4f;
            var o = new float[10];
            string[] want = { "panel", "trim", "glazing", "roller", "roof" };
            for (int k = 0; k < 5; k++)
            {
                System.Text.RegularExpressions.Match Find(string name) => System.Text.RegularExpressions.Regex.Match(json, "\"name\"\\s*:\\s*\"" + name + "\"\\s*,\\s*\"y_px\"\\s*:\\s*(\\d+)\\s*,\\s*\"h_px\"\\s*:\\s*(\\d+)");
                var m = Find(want[k]);
                if (!m.Success && k == 0) m = Find("mass");
                if (!m.Success && k == 4) { o[8] = o[0]; o[9] = o[1]; continue; }
                if (!m.Success) return new float[0];
                float y = float.Parse(m.Groups[1].Value), h = float.Parse(m.Groups[2].Value);
                o[2 * k] = 1f - (y + h - padPx) / n; o[2 * k + 1] = 1f - (y + padPx) / n;   // y counts down from the top; V up from the bottom
            }
            return o;
        }

        static byte[] EncodeShrunk(Texture src)
        {
            var rt = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var t = new Texture2D(Size, Size, TextureFormat.RGB24, false, false);
                t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
                t.Apply();
                var bytes = t.EncodeToJPG(95);
                Object.DestroyImmediate(t);
                return bytes;
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); }
        }
    }
}
