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
                if (!path.EndsWith(".glb")) continue;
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
            entries.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var refs = AssetDatabase.LoadAssetAtPath<HlMeshRefs>(RefsPath);
            if (refs == null) { refs = ScriptableObject.CreateInstance<HlMeshRefs>(); AssetDatabase.CreateAsset(refs, RefsPath); }
            refs.entries = entries.ToArray();
            EditorUtility.SetDirty(refs); AssetDatabase.SaveAssets();
            Debug.Log($"HLMESH refs rebuilt: {entries.Count} models");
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
