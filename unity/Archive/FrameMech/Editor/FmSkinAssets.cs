using System.IO;
using UnityEditor;
using UnityEngine;

namespace FrameMech.EditorTools
{
    // Repaints the pack's armour plate texture for each skin, and makes white-light copies of its emissive maps so a skin can
    // recolour the lights. The pack's files are only read; the copies are 2048 px and live in Assets/FrameMech/Skins.
    public static class FmSkinAssets
    {
        const string Dir = FmSceneBuilder.Root + "/Skins";
        const string Textures = FmSceneBuilder.Pack + "/Textures/";
        const int Size = 2048;

        // The plate texture is a khaki bake with orange markings. The khaki goes through a two-colour ramp, dark to light, the way
        // Hardlight grades its crew frames (TripoKit.GradeCrew), so panel lines and wear stay; the orange markings take the mark colour.
        public static Texture2D Plate(string name, Color dark, Color light, Color accent)
        {
            string path = $"{Dir}/Plate_{name}.jpg";
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (have != null) return have;
            var src = Load(Textures + "Plates_M_Khaki_Color.png", false);
            var luma = new float[src.Length];
            var mark = new bool[src.Length];
            double sum = 0; long n = 0;
            for (int i = 0; i < src.Length; i++)
            {
                float r = src[i].r / 255f, g = src[i].g / 255f, b = src[i].b / 255f;
                luma[i] = 0.299f * r + 0.587f * g + 0.114f * b;
                mark[i] = r > 0.4f && r > 1.35f * g && r > 1.6f * b;
                if (!mark[i]) { sum += luma[i]; n++; }
            }
            float mean = (float)(sum / System.Math.Max(1, n));
            var o = new Color32[src.Length];
            for (int i = 0; i < o.Length; i++)
            {
                float k = Mathf.Clamp(luma[i] / mean, 0.2f, 1.7f);
                var c = mark[i] ? accent * (0.55f + 0.45f * Mathf.Min(k, 1.2f)) : Color.Lerp(dark, light, Mathf.InverseLerp(0.2f, 1.5f, k));
                o[i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b));
            }
            return Save(path, o, false);
        }

        // Any lit pixel of the emissive map becomes white at its own strength, so the material's emission colour sets the hue.
        public static Texture2D Glow(string name, string source)
        {
            string path = $"{Dir}/Glow_{name}.png";
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (have != null) return have;
            var src = Load(Textures + source, true);
            var o = new Color32[src.Length];
            for (int i = 0; i < o.Length; i++)
            {
                byte v = (byte)Mathf.Max(src[i].r, Mathf.Max(src[i].g, src[i].b));
                v = v < 24 ? (byte)0 : (byte)Mathf.Min(255, v * 2);
                o[i] = new Color32(v, v, v, 255);
            }
            return Save(path, o, true);
        }

        // Reads a 4096 px pack texture at half size: averaged for colour, the brightest pixel for lights (they are tiny).
        static Color32[] Load(string path, bool max)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(File.ReadAllBytes(path));
            int w = t.width, s = Mathf.Max(1, w / Size);
            var px = t.GetPixels32();
            Object.DestroyImmediate(t);
            int n = w / s;
            var o = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int r = 0, g = 0, b = 0;
                    for (int dy = 0; dy < s; dy++)
                        for (int dx = 0; dx < s; dx++)
                        {
                            var c = px[(y * s + dy) * w + x * s + dx];
                            if (max) { r = Mathf.Max(r, c.r); g = Mathf.Max(g, c.g); b = Mathf.Max(b, c.b); }
                            else { r += c.r; g += c.g; b += c.b; }
                        }
                    int d = max ? 1 : s * s;
                    o[y * n + x] = new Color32((byte)(r / d), (byte)(g / d), (byte)(b / d), 255);
                }
            return o;
        }

        static Texture2D Save(string path, Color32[] px, bool png)
        {
            Directory.CreateDirectory(Dir);
            int n = (int)Mathf.Sqrt(px.Length);
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.SetPixels32(px);
            File.WriteAllBytes(path, png ? t.EncodeToPNG() : t.EncodeToJPG(90));
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
