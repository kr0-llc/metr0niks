using UnityEngine;

namespace Hardlight.InkKit
{
    /// Hand-drawn-looking UI sprites made in code: comic panels with wobbly black borders, inked rings,
    /// a crosshair and a hatched bar fill. White parts take the Image colour; black ink stays black.
    public static class InkUiArt
    {
        static float Wobble(float a, float seed, float amp) =>
            (Mathf.PerlinNoise(a * 3.1f + seed, seed * 0.7f) - 0.5f) * 2f * amp;

        static Sprite Make(Color32[] px, int w, int h, Vector4 border, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// A rounded comic panel: white fill, a 4 to 7 px wobbly ink border. 9-sliced at 28 px.
        public static Sprite Panel(float seed = 1f, bool filled = true)
        {
            const int S = 128; const float rad = 16f;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    // signed distance to a rounded rect inset by 4 px
                    float qx = Mathf.Abs(x + 0.5f - S / 2f) - (S / 2f - 4f - rad);
                    float qy = Mathf.Abs(y + 0.5f - S / 2f) - (S / 2f - 4f - rad);
                    float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - rad;
                    float along = (x + y * 1.37f) / S;
                    float thick = 2.4f + Wobble(along, seed, 1.1f);
                    float a = Mathf.Clamp01(0.5f - d);                       // inside
                    float ink = Mathf.Clamp01(1f - (Mathf.Abs(d + thick) - thick) );  // band of width 2*thick ending at the edge
                    byte v = (byte)(255 * (1f - ink));
                    px[y * S + x] = new Color32(v, v, v, (byte)(255 * (filled ? Mathf.Max(a, ink) : ink)));
                }
            return Make(px, S, S, new Vector4(28, 28, 28, 28), "InkPanel");
        }

        /// An inked ring: a white band with black edges and a few dry-brush gaps.
        public static Sprite Ring(float band = 9f, int gaps = 3, float seed = 2f)
        {
            const int S = 256; float R = S / 2f - 10f;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                    float a = Mathf.Atan2(dy, dx);
                    float r = Mathf.Sqrt(dx * dx + dy * dy) + Wobble(a, seed, 2.2f);
                    float half = band * 0.5f + Wobble(a + 9f, seed, 1.5f);
                    float d = Mathf.Abs(r - R);
                    float gap = gaps > 0 ? Mathf.Abs(Mathf.Sin(a * gaps * 0.5f + seed)) : 1f;
                    float alpha = Mathf.Clamp01(half + 2.5f - d) * Mathf.Clamp01((gap - 0.06f) * 20f);
                    float core = Mathf.Clamp01(half - 0.5f - d);
                    byte v = (byte)(255 * core);
                    px[y * S + x] = new Color32(v, v, v, (byte)(255 * alpha));
                }
            return Make(px, S, S, Vector4.zero, "InkRing");
        }

        /// A crosshair: four inked ticks round an empty centre.
        public static Sprite Cross()
        {
            const int S = 128;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - S / 2f), dy = Mathf.Abs(y + 0.5f - S / 2f);
                    float along = Mathf.Max(dx, dy), across = Mathf.Min(dx, dy);
                    bool tick = along > 16f && along < 60f;
                    float alpha = tick ? Mathf.Clamp01(5.5f - across) : 0f;
                    float core = tick ? Mathf.Clamp01(3f - across) : 0f;
                    if (along > 16f && along < 19f || along > 57f) core = 0f;
                    byte v = (byte)(255 * core);
                    px[y * S + x] = new Color32(v, v, v, (byte)(255 * alpha));
                }
            return Make(px, S, S, Vector4.zero, "InkCross");
        }

        /// A bar fill: white with faint diagonal pencil hatching, like a coloured-in box.
        public static Sprite Fill()
        {
            const int W = 64, H = 32;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float h = Mathf.Repeat(x + y, 7f) < 1.2f ? 0.86f : 1f;
                    byte v = (byte)(255 * h);
                    px[y * W + x] = new Color32(v, v, v, 255);
                }
            return Make(px, W, H, new Vector4(4, 4, 4, 4), "InkFill");
        }

        /// Full-screen scope mask for aim-down-sights: clear circle, ink-edged rim, dark outside.
        public static Sprite Scope()
        {
            const int S = 256; float R = S * 0.44f;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) + Wobble(Mathf.Atan2(dy, dx), 5f, 1.5f);
                    float outside = Mathf.Clamp01(r - R);
                    float rim = Mathf.Clamp01(4f - Mathf.Abs(r - R));
                    byte v = (byte)(30 * (1 - rim));
                    px[y * S + x] = new Color32(v, v, (byte)(v + 12 * (1 - rim)), (byte)(255 * Mathf.Max(outside * 0.92f, rim)));
                }
            return Make(px, S, S, Vector4.zero, "InkScope");
        }
    }
}
