using System;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    /// <summary>
    /// GDD-D253: the minimap radar's code-made sprites, built once a session and cached. White where the Image tint shows, ink black where an
    /// outline is baked in (so a red tint gives a red blip with an ink edge). Shapes follow the behaviour demo (art/hardlight/ui/minimap-radar/page-source.html).
    /// </summary>
    public static class RadarArt
    {
        static Sprite disc, plainDisc, square, diamond, dashRing, me, partner, chevron, eye, bezel, ticks, rangeRings, thinRing, glowRing, rimRing, rippleRing, pipRing, termFill, termRing;

        public static Sprite Disc => disc ??= Poly("radar disc", 64, null, 0.13f, true);            // a filled dot with an ink edge (drone, tick, Elite, boss, relay fill)
        public static Sprite PlainDisc => plainDisc ??= RingOrDisc("radar face", 256, 0f, 0f);     // the face and its mask
        public static Sprite Square => square ??= Poly("radar square", 64, new[] { -0.85f, -0.85f, 0.85f, -0.85f, 0.85f, 0.85f, -0.85f, 0.85f }, 0.13f, false);
        public static Sprite Diamond => diamond ??= Poly("radar diamond", 64, new[] { 0f, 0.96f, 0.8f, 0f, 0f, -0.96f, -0.8f, 0f }, 0.13f, false);
        public static Sprite DashRing => dashRing ??= Dashed("radar heard", 64, 10, 0.16f);
        public static Sprite Me => me ??= Poly("radar me", 64, new[] { 0f, 0.95f, 0.71f, -0.67f, 0f, -0.29f, -0.71f, -0.67f }, 0.1f, false);
        public static Sprite Partner => partner ??= Poly("radar partner", 64, new[] { 0f, 0.9f, 0.68f, -0.68f, -0.68f, -0.68f }, 0.1f, false);
        public static Sprite Chevron => chevron ??= Poly("radar chevron", 64, new[] { -0.95f, -0.35f, 0f, 0.7f, 0.95f, -0.35f, 0f, 0.09f }, 0.12f, false);
        public static Sprite Eye => eye ??= MakeEye();
        public static Sprite Bezel => bezel ??= RingOrDisc("radar bezel", 256, 0f, 0.022f);          // paper disc, ink rim
        public static Sprite Ticks => ticks ??= MakeTicks();
        public static Sprite RangeRings => rangeRings ??= MakeRangeRings();
        public static Sprite ThinRing => thinRing ??= RingOrDisc("radar pulse", 256, 0.016f, -1f);
        public static Sprite GlowRing => glowRing ??= RingOrDisc("radar glow", 256, 0.08f, -1f);
        public static Sprite RimRing => rimRing ??= RingOrDisc("radar rim", 256, 0.035f, -1f);
        public static Sprite RippleRing => rippleRing ??= RingOrDisc("radar ripple", 256, 0.03f, -1f);
        public static Sprite PipRing => pipRing ??= RingOrDisc("radar pip ring", 64, 0.16f, -1f);
        public static Sprite TermFill => termFill ??= Poly("radar terminal", 64, new[] { 0f, 0.9f, 0.9f, 0f, 0f, -0.9f, -0.9f, 0f }, 0f, false);
        public static Sprite TermRing => termRing ??= PolyLine("radar terminal ring", 64, new[] { 0f, 0.9f, 0.9f, 0f, 0f, -0.9f, -0.9f, 0f }, 0.16f);

        /// The tick ring's share of the scope: the face edge (FaceR / (Size / 2)) and the tick lengths (short, long every quarter), from the demo.
        public static float FaceShare => MinimapRadar.FaceR / (MinimapRadar.Size * 0.5f);

        static Sprite Make(string name, int n, Func<float, float, Color32> f)
        {
            var px = new Color32[n * n];
            float h = n * 0.5f;
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    px[j * n + i] = f((i + 0.5f - h) / h, (j + 0.5f - h) / h);   // -1..1, y up
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(px); tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        static byte A(float v) => (byte)(255f * Mathf.Clamp01(v));
        static Color32 Px(float alpha, float ink) { byte c = (byte)(255f * (1f - Mathf.Clamp01(ink))); return new Color32(c, c, c, A(alpha)); }

        /// A disc (fill 1, ring 0: rim width in a share of the radius) or a ring (ring > 0, rimInk -1: a white band of that width at the edge).
        static Sprite RingOrDisc(string name, int n, float ring, float rimInk)
        {
            float px1 = 2f / n;   // one pixel in -1..1 units
            return Make(name, n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y), r = 1f - px1;
                float outside = (d - r) / px1;
                if (ring > 0f) { float inner = (r - ring - d) / px1; return Px(Mathf.Clamp01(0.5f - outside) * Mathf.Clamp01(0.5f - inner), 0f); }
                return Px(Mathf.Clamp01(0.5f - outside), rimInk > 0f ? Mathf.Clamp01((d - (r - rimInk)) / px1 + 0.5f) : 0f);
            });
        }

        // A filled polygon (pts x, y pairs in -1..1, y up; null = a disc of radius 0.9) with an ink outline `edge` wide (a share of 1).
        static Sprite Poly(string name, int n, float[] pts, float edge, bool round)
        {
            float px1 = 2f / n;
            return Make(name, n, (x, y) =>
            {
                float sd = pts == null ? Mathf.Sqrt(x * x + y * y) - 0.9f : SignedDist(pts, x, y);
                float alpha = Mathf.Clamp01(0.5f - sd / px1);
                float ink = edge > 0f ? Mathf.Clamp01((sd + edge) / px1 + 0.5f) : 0f;
                return Px(alpha, ink);
            });
        }

        // An outline only (white), `w` wide inside the polygon's edge.
        static Sprite PolyLine(string name, int n, float[] pts, float w)
        {
            float px1 = 2f / n;
            return Make(name, n, (x, y) =>
            {
                float sd = SignedDist(pts, x, y);
                return Px(Mathf.Clamp01(0.5f - sd / px1) * Mathf.Clamp01((sd + w) / px1 + 0.5f), 0f);
            });
        }

        static Sprite Dashed(string name, int n, int dashes, float w)
        {
            float px1 = 2f / n;
            return Make(name, n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y), r = 1f - px1;
                float band = Mathf.Clamp01(0.5f - (d - r) / px1) * Mathf.Clamp01(0.5f - (r - w - d) / px1);
                float a = (Mathf.Atan2(y, x) / (2f * Mathf.PI) + 1f) * dashes;
                return Px(band * ((a - Mathf.Floor(a)) < 0.55f ? 1f : 0f), 0f);
            });
        }

        // A State camera's eye: a dark ellipse with a white rim and pupil (tinted State red: red rim and pupil, ink body).
        static Sprite MakeEye()
        {
            float px1 = 2f / 64;
            return Make("radar eye", 64, (x, y) =>
            {
                float e = Mathf.Sqrt(x * x + (y / 0.64f) * (y / 0.64f)) - 0.92f;   // ellipse 7 x 4.5
                float alpha = Mathf.Clamp01(0.5f - e / px1);
                float rim = Mathf.Clamp01((e + 0.22f) / px1 + 0.5f);
                float pupil = Mathf.Clamp01(0.5f - (Mathf.Sqrt(x * x + y * y) - 0.28f) / px1);
                return Px(alpha, 1f - Mathf.Max(rim, pupil));
            });
        }

        // 24 ink ticks round the face, a long one every sixth (the demo's bezel), on a sprite as big as the whole scope.
        static Sprite MakeTicks()
        {
            const int n = 256; float px1 = 2f / n, face = FaceShare, s = 1f / (MinimapRadar.Size * 0.5f);
            return Make("radar ticks", n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                float a = Mathf.Atan2(x, y) / (2f * Mathf.PI) * 24f; a = (a % 24f + 24f) % 24f;
                int k = Mathf.RoundToInt(a) % 24; float off = Mathf.Abs(a - Mathf.Round(a)) * (2f * Mathf.PI / 24f) * d;   // arc distance to the tick's line
                float r0 = face + 3f * s, r1 = face + (k % 6 == 0 ? 11f : 7f) * s;
                float along = Mathf.Clamp01(0.5f - (r0 - d) / px1) * Mathf.Clamp01(0.5f - (d - r1) / px1);
                float across = Mathf.Clamp01(0.5f - (off - 0.9f * s) / px1);
                return new Color32(0, 0, 0, A(along * across));
            });
        }

        // The face's two range rings at a third and two thirds of the scope's reach.
        static Sprite MakeRangeRings()
        {
            const int n = 256; float px1 = 2f / n, k = MinimapRadar.ScopeR / MinimapRadar.FaceR, w = 1.2f * px1;
            return Make("radar range rings", n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                float a = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(d - k / 3f) / w), Mathf.Clamp01(1f - Mathf.Abs(d - 2f * k / 3f) / w));
                return Px(a, 0f);
            });
        }

        // The signed distance from (x, y) to a closed polygon (negative inside).
        static float SignedDist(float[] p, float x, float y)
        {
            int n = p.Length / 2; float best = float.MaxValue; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
                if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
                float ex = xj - xi, ey = yj - yi, wx = x - xi, wy = y - yi;
                float t = Mathf.Clamp01((wx * ex + wy * ey) / Mathf.Max(1e-6f, ex * ex + ey * ey));
                float dx = wx - ex * t, dy = wy - ey * t; best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return inside ? -best : best;
        }
    }
}
