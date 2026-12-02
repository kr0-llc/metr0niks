using System.Collections.Generic;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.CityMap
{
    // The icons of the game types (kr0 desk 3b8a25c6, 2026-12-02): one small white glyph per step kind, drawn here so they tint to any
    // colour. Liberation a held zone (ring and core), First Light a State camera (lens and beam), Uplink a mast with its signal, Convoy a truck, Strike a blast star, Hold a block.
    // The ? stop has no glyph: its chip prints the question mark. View only.
    public static class StepIcons
    {
        const int N = 48;
        static readonly Dictionary<StepKind, Sprite> cache = new Dictionary<StepKind, Sprite>();

        /// True for a kind that draws a glyph (everything but the ?).
        public static bool Has(StepKind k) => k != StepKind.Unknown;

        public static Sprite Of(StepKind k)
        {
            if (!Has(k)) return null;
            if (cache.TryGetValue(k, out var s) && s != null) return s;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "step icon " + k, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float a = Shape(k, (x + 0.5f) / N, (y + 0.5f) / N);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, false);
            s = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            cache[k] = s; return s;
        }

        static float Soft(float d) => Mathf.Clamp01(0.5f - d * N);   // d in unit space: an antialiased edge, positive inside
        static float Box(float x, float y, float x0, float y0, float x1, float y1) => Soft(Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(y0 - y, y - y1)));
        static float Circle(float x, float y, float cx, float cy, float r) => Soft(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r);
        static float RingAt(float x, float y, float cx, float cy, float r, float w) => Soft(Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - w);

        static float Shape(StepKind k, float x, float y)
        {
            switch (k)
            {
                case StepKind.FirstLight:   // kr0 2026-12-02: a State camera: a lens (ring and core) with its beam running down and to the right
                    {
                        float lens = Mathf.Max(RingAt(x, y, 0.34f, 0.64f, 0.2f, 0.055f), Circle(x, y, 0.34f, 0.64f, 0.08f));
                        float along = x - 0.5f, centre = 0.64f - (x - 0.34f) * 0.85f, half = (x - 0.34f) * 0.3f;
                        float beam = along > 0f && y > 0.03f ? Soft(Mathf.Abs(y - centre) - half) * Mathf.Clamp01(along * 14f) : 0f;
                        return Mathf.Max(lens, beam * 0.9f);
                    }
                case StepKind.Liberation: return Mathf.Max(RingAt(x, y, 0.5f, 0.5f, 0.38f, 0.055f), Circle(x, y, 0.5f, 0.5f, 0.17f));
                case StepKind.Uplink:   // a mast: a tapering tower, a beacon on top and two signal arcs
                    {
                        float tower = Mathf.Abs(x - 0.5f) < 0.12f * (1.15f - y) + 0.03f && y > 0.06f && y < 0.7f ? 1f : 0f;
                        float arcs = Mathf.Max(RingAt(x, y, 0.5f, 0.74f, 0.17f, 0.04f), RingAt(x, y, 0.5f, 0.74f, 0.3f, 0.04f)) * (y > 0.68f ? 1f : 0f);
                        return Mathf.Max(Mathf.Max(tower, Circle(x, y, 0.5f, 0.74f, 0.07f)), arcs);
                    }
                case StepKind.Convoy:   // a truck: the box, the cab, two wheels
                    return Mathf.Max(Mathf.Max(Box(x, y, 0.06f, 0.34f, 0.60f, 0.72f), Box(x, y, 0.64f, 0.34f, 0.94f, 0.58f)),
                        Mathf.Max(Circle(x, y, 0.26f, 0.28f, 0.11f), Circle(x, y, 0.76f, 0.28f, 0.11f)));
                case StepKind.Strike:   // a blast: a four-point star
                    {
                        float dx = Mathf.Abs(x - 0.5f), dy = Mathf.Abs(y - 0.5f);
                        return Soft(Mathf.Pow(dx, 0.5f) + Mathf.Pow(dy, 0.5f) - 0.85f);
                    }
                default: return Box(x, y, 0.18f, 0.18f, 0.82f, 0.82f);   // Hold
            }
        }

        /// The short name under an icon.
        public static string Caption(StepKind k) => k == StepKind.FirstLight ? "FIRST LIGHT" : k == StepKind.Liberation ? "LIBERATE" : k == StepKind.Uplink ? "UPLINK" : k == StepKind.Convoy ? "CONVOY" : k == StepKind.Strike ? "STRIKE" : k == StepKind.Unknown ? "STOP" : "HOLD";

        /// The boss portrait under Resources for a district's guard (null when none is built).
        public static string PortraitName(OpBoss b) => b == OpBoss.Warden ? "warden" : b == OpBoss.SniperTeam || b == OpBoss.SniperTeamLarge ? "sniper" : "juggernaut";
        public static Texture2D Portrait(OpBoss b) => Resources.Load<Texture2D>("Ui/Portraits/enemies/" + PortraitName(b));
    }
}
