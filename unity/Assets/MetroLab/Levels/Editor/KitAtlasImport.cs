using UnityEditor;
using UnityEngine;

namespace Metr0niks.MetroLab.Levels.Editor
{
    // Import rules for the ASSET-042 atlas (unity/Assets/MetroLab/Art/Kit/kit-atlas.png). The cutter keeps the cream paper colour under alpha 0, so a
    // bilinear or mipmapped sample at a cut edge would pull a cream halo into the card. This importer overwrites the colour of every pixel below
    // alpha 128 with the nearest solid colour (a few spread passes), keeping its alpha, so the edge blends into the ink line instead.
    public sealed class KitAtlasImport : AssetPostprocessor
    {
        const string Folder = "MetroLab/Art/Kit/";
        static bool Mine(string path) => path.Contains(Folder) && path.EndsWith(".png");

        void OnPreprocessTexture()
        {
            if (!Mine(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = false;   // the importer's own bleed would fight ours
            ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = true; ti.maxTextureSize = 4096; ti.isReadable = false;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPostprocessTexture(Texture2D tex)
        {
            if (!Mine(assetPath)) return;
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32(0);
            var solid = new bool[px.Length];
            for (int i = 0; i < px.Length; i++) solid[i] = px[i].a >= 128;
            var next = new bool[px.Length];
            for (int pass = 0; pass < 6; pass++)
            {
                System.Array.Copy(solid, next, solid.Length);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (solid[i]) continue;
                        int r = 0, g = 0, b = 0, n = 0;
                        if (x > 0 && solid[i - 1]) { r += px[i - 1].r; g += px[i - 1].g; b += px[i - 1].b; n++; }
                        if (x < w - 1 && solid[i + 1]) { r += px[i + 1].r; g += px[i + 1].g; b += px[i + 1].b; n++; }
                        if (y > 0 && solid[i - w]) { r += px[i - w].r; g += px[i - w].g; b += px[i - w].b; n++; }
                        if (y < h - 1 && solid[i + w]) { r += px[i + w].r; g += px[i + w].g; b += px[i + w].b; n++; }
                        if (n == 0) continue;
                        px[i].r = (byte)(r / n); px[i].g = (byte)(g / n); px[i].b = (byte)(b / n);
                        next[i] = true;
                    }
                var t = solid; solid = next; next = t;
            }
            tex.SetPixels32(px, 0);
            tex.Apply(true);
        }
    }
}
