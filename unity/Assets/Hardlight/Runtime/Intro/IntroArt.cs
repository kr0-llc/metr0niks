using System;
using UnityEngine;

namespace Hardlight.Runtime.Intro
{
    // The intro reel's code-made shapes (kr0 2026-12-02): flat cel silhouettes with an ink rim (white fill, tinted by the Image; black rim
    // that stays black), a soft glow disc, the sky gradient, the State's reticle and its scan beam. Built once, remade if Unity unloaded them.
    public static class IntroArt
    {
        static Sprite phone, standing, seated, glow, sky, reticle, beam, pill;

        /// A pilot-less citizen with their head bowed over a phone held at the chest (64 x 160 px; the phone sits at PhoneAt).
        public static Sprite Phone => Live(ref phone, () => Figure("phone", 64, 160, (x, y) => Min(
            Circle(x, y, 36, 133, 11), Cap(x, y, 32, 120, 32, 74, 13), Cap(x, y, 22, 117, 42, 117, 7),
            Cap(x, y, 26, 74, 25, 6, 6), Cap(x, y, 38, 74, 39, 6, 6),
            Cap(x, y, 19, 116, 22, 92, 5), Cap(x, y, 22, 92, 34, 104, 5), Cap(x, y, 45, 116, 47, 92, 5), Cap(x, y, 47, 92, 38, 106, 5))));
        public static readonly Vector2 PhoneAt = new Vector2(37f / 64f, 107f / 160f), PhoneFace = new Vector2(37f / 64f, 126f / 160f);

        /// A citizen standing straight, arms down (64 x 160 px).
        public static Sprite Standing => Live(ref standing, () => Figure("standing", 64, 160, (x, y) => Min(
            Circle(x, y, 32, 138, 11), Cap(x, y, 32, 122, 32, 74, 13), Cap(x, y, 22, 117, 42, 117, 7),
            Cap(x, y, 26, 74, 25, 6, 6), Cap(x, y, 38, 74, 39, 6, 6), Cap(x, y, 19, 116, 16, 76, 5), Cap(x, y, 45, 116, 48, 76, 5))));
        public static readonly Vector2 StandingHead = new Vector2(0.5f, 138f / 160f), StandingChest = new Vector2(0.5f, 104f / 160f);

        /// A citizen slumped in a bay chair, legs out, arms limp (96 x 120 px); the head (and the visor) at SeatedHead.
        public static Sprite Seated => Live(ref seated, () => Figure("seated", 96, 120, (x, y) => Min(
            Circle(x, y, 40, 103, 11), Cap(x, y, 40, 89, 36, 50, 13), Cap(x, y, 36, 48, 70, 46, 8), Cap(x, y, 70, 46, 72, 6, 6), Cap(x, y, 37, 86, 54, 58, 5))));
        public static readonly Vector2 SeatedHead = new Vector2(40f / 96f, 104f / 120f);

        /// A soft round glow (alpha falls off with the square of the radius).
        public static Sprite Glow => Live(ref glow, () => Make("glow", 64, 64, (x, y) => { float r = Mathf.Sqrt((x - 32) * (x - 32) + (y - 32) * (y - 32)) / 32f; float a = Mathf.Clamp01(1f - r); return new Color(1, 1, 1, a * a); }));
        /// The sky: white at the top to 45 % grey at the foot (alpha 1; tinted by the Image).
        public static Sprite Sky => Live(ref sky, () => Make("sky", 4, 64, (x, y) => { float v = Mathf.Lerp(0.45f, 1f, y / 63f); return new Color(v, v, v, 1); }));
        /// The State's lock: four corner brackets.
        public static Sprite Reticle => Live(ref reticle, () => Make("reticle", 64, 64, (x, y) =>
        {
            bool edge = x < 6 || x > 57 || y < 6 || y > 57, corner = (x < 20 || x > 43) && (y < 20 || y > 43);
            return new Color(1, 1, 1, edge && corner ? 1f : 0f);
        }));
        /// The eye's scan beam: a wedge from its top point, fading toward its foot (pivot at the top).
        public static Sprite Beam => Live(ref beam, () => Make("beam", 64, 256, (x, y) =>
        {
            float down = 1f - y / 255f, half = 2f + 30f * down;
            return new Color(1, 1, 1, Mathf.Abs(x - 31.5f) < half ? 0.55f * (1f - 0.7f * down) : 0f);
        }, new Vector2(0.5f, 1f)));
        /// A capsule pill (32 x 14): white, tinted pastel.
        public static Sprite Pill => Live(ref pill, () => Figure("pill", 32, 14, (x, y) => Cap(x, y, 7, 7, 25, 7, 6), 1.5f));

        static Sprite Live(ref Sprite s, Func<Sprite> make) { if (s == null) s = make(); return s; }

        static float Min(params float[] d) { float m = float.MaxValue; foreach (var v in d) if (v < m) m = v; return m; }
        static float Circle(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        static float Cap(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
            float h = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(1e-4f, dx * dx + dy * dy));
            float ex = px - dx * h, ey = py - dy * h;
            return Mathf.Sqrt(ex * ex + ey * ey) - r;
        }

        /// A cel figure from a signed distance (px): white inside, a black ink rim `rim` px wide at the edge, clear outside (anti-aliased).
        static Sprite Figure(string name, int w, int h, Func<float, float, float> sdf, float rim = 2.2f) => Make(name, w, h, (x, y) =>
        {
            float d = sdf(x, y);
            float a = Mathf.Clamp01(0.5f - d), ink = Mathf.Clamp01(d + rim + 0.5f);
            float v = 1f - ink; return new Color(v, v, v, a);
        });

        static Sprite Make(string name, int w, int h, Func<float, float, Color> f, Vector2? pivot = null)
        {
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) px[j * w + i] = f(i + 0.5f, j + 0.5f);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "intro " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot ?? new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
