using System;
using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The Netsight map's pictograms, drawn once in code as signed-distance shapes (the way InkUiArt draws the HUD panels):
    // a white fill that takes the Image tint, a dark ink outline, ink detail lines. No texture files, nothing in Resources.
    public static class NetsightArt
    {
        public static readonly Color32 InkColour = new Color32(20, 18, 30, 255);
        static readonly System.Collections.Generic.Dictionary<string, Sprite> cache = new System.Collections.Generic.Dictionary<string, Sprite>();

        // ---- signed-distance primitives, coordinates in -1..1 with y up (negative inside)
        static float Circle(float x, float y, float cx, float cy, float r) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        static float Box(float x, float y, float cx, float cy, float hx, float hy)
        {
            float dx = Mathf.Abs(x - cx) - hx, dy = Mathf.Abs(y - cy) - hy;
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0);
        }
        static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, qx = bx - ax, qy = by - ay;
            float h = Mathf.Clamp01((px * qx + py * qy) / Mathf.Max(1e-6f, qx * qx + qy * qy));
            float dx = px - qx * h, dy = py - qy * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }
        static float Ring(float x, float y, float cx, float cy, float r, float w) => Mathf.Abs(Circle(x, y, cx, cy, r)) - w;
        static float Un(float a, float b) => Mathf.Min(a, b);

        // Fill: d < 0 white; ink outline from 0 to `outline`; detail < 0 paints ink inside the fill.
        static Sprite Draw(string name, int size, Func<float, float, float> shape, Func<float, float, float> detail = null, float outline = 0.1f)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            var px = new Color32[size * size];
            float aa = 2.2f / size;
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                {
                    float x = (i + 0.5f) / size * 2f - 1f, y = (j + 0.5f) / size * 2f - 1f;
                    float d = shape(x, y);
                    float inside = Mathf.Clamp01(0.5f - d / aa);
                    float edge = Mathf.Clamp01(0.5f - (d - outline) / aa);       // fill + outline together
                    float det = detail == null ? 0f : Mathf.Clamp01(0.5f - detail(x, y) / aa) * inside;
                    float ink = Mathf.Max(edge - inside, det);
                    byte v = (byte)(255 * (1f - ink));
                    byte a = (byte)(255 * Mathf.Max(inside, edge));
                    px[j * size + i] = new Color32((byte)(v + (InkColour.r * ink)), (byte)(v + (InkColour.g * ink)), (byte)(v + (InkColour.b * ink)), a);
                }
            return cache[name] = Make(px, size, name);
        }

        static Sprite Make(Color32[] px, int size, string name)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "netsight " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        // ---- the pictograms

        public static Sprite Mech() => Draw("mech", 96, (x, y) =>
        {
            float d = Circle(x, y, 0, 0.62f, 0.2f);
            d = Un(d, Box(x, y, 0, 0.2f, 0.4f, 0.28f));
            d = Un(d, Box(x, y, -0.58f, 0.3f, 0.14f, 0.22f)); d = Un(d, Box(x, y, 0.58f, 0.3f, 0.14f, 0.22f));
            d = Un(d, Box(x, y, -0.2f, -0.42f, 0.14f, 0.34f)); d = Un(d, Box(x, y, 0.2f, -0.42f, 0.14f, 0.34f));
            d = Un(d, Box(x, y, -0.22f, -0.8f, 0.2f, 0.09f)); d = Un(d, Box(x, y, 0.22f, -0.8f, 0.2f, 0.09f));
            return d;
        }, (x, y) => Un(Box(x, y, 0, 0.64f, 0.13f, 0.035f), Box(x, y, 0, 0.0f, 0.04f, 0.18f)));

        // the Decoy's hologram: the mech with scan bars through it
        public static Sprite MechHolo() => Draw("mech-holo", 96, (x, y) =>
        {
            float d = Circle(x, y, 0, 0.62f, 0.2f);
            d = Un(d, Box(x, y, 0, 0.2f, 0.4f, 0.28f));
            d = Un(d, Box(x, y, -0.58f, 0.3f, 0.14f, 0.22f)); d = Un(d, Box(x, y, 0.58f, 0.3f, 0.14f, 0.22f));
            d = Un(d, Box(x, y, -0.2f, -0.42f, 0.14f, 0.34f)); d = Un(d, Box(x, y, 0.2f, -0.42f, 0.14f, 0.34f));
            d = Un(d, Box(x, y, -0.22f, -0.8f, 0.2f, 0.09f)); d = Un(d, Box(x, y, 0.22f, -0.8f, 0.2f, 0.09f));
            return d;
        }, (x, y) => Mathf.Abs(Mathf.Repeat(y * 6f, 1f) - 0.5f) < 0.12f ? -1f : 1f);

        public static Sprite Drone() => Draw("drone", 96, (x, y) =>
        {
            float d = Circle(x, y, 0, 0, 0.36f);
            d = Un(d, Box(x, y, -0.66f, 0.4f, 0.3f, 0.07f)); d = Un(d, Box(x, y, 0.66f, 0.4f, 0.3f, 0.07f));
            d = Un(d, Capsule(x, y, -0.3f, 0.2f, -0.5f, 0.36f, 0.06f)); d = Un(d, Capsule(x, y, 0.3f, 0.2f, 0.5f, 0.36f, 0.06f));
            d = Un(d, Capsule(x, y, -0.2f, -0.3f, -0.45f, -0.75f, 0.07f)); d = Un(d, Capsule(x, y, 0.2f, -0.3f, 0.45f, -0.75f, 0.07f));
            return d;
        }, (x, y) => Circle(x, y, 0, 0, 0.13f));

        public static Sprite Walker() => Draw("walker", 96, (x, y) =>
        {
            float d = Box(x, y, 0, 0.25f, 0.5f, 0.32f);
            d = Un(d, Capsule(x, y, -0.4f, -0.05f, -0.8f, -0.8f, 0.09f)); d = Un(d, Capsule(x, y, -0.15f, -0.05f, -0.3f, -0.8f, 0.09f));
            d = Un(d, Capsule(x, y, 0.15f, -0.05f, 0.3f, -0.8f, 0.09f)); d = Un(d, Capsule(x, y, 0.4f, -0.05f, 0.8f, -0.8f, 0.09f));
            d = Un(d, Capsule(x, y, 0.4f, 0.4f, 0.9f, 0.55f, 0.08f));
            return d;
        }, (x, y) => Box(x, y, 0, 0.3f, 0.32f, 0.09f));

        public static Sprite Crown() => Draw("crown", 64, (x, y) =>
        {
            float d = Box(x, y, 0, -0.3f, 0.7f, 0.22f);
            d = Un(d, Capsule(x, y, -0.62f, -0.2f, -0.62f, 0.55f, 0.1f));
            d = Un(d, Capsule(x, y, 0f, -0.2f, 0f, 0.75f, 0.1f));
            d = Un(d, Capsule(x, y, 0.62f, -0.2f, 0.62f, 0.55f, 0.1f));
            return d;
        }, null, 0.12f);

        public static Sprite Crate() => Draw("crate", 64, (x, y) => Box(x, y, 0, 0, 0.62f, 0.52f),
            (x, y) => Un(Box(x, y, 0, 0, 0.62f, 0.06f), Box(x, y, 0, 0, 0.06f, 0.52f)), 0.12f);

        public static Sprite Pillar() => Draw("pillar", 96, (x, y) => Un(Box(x, y, 0, 0.05f, 0.26f, 0.8f), Box(x, y, 0, -0.82f, 0.5f, 0.12f)),
            (x, y) => Un(Capsule(x, y, -0.16f, 0.35f, 0.16f, -0.25f, 0.04f), Capsule(x, y, 0.16f, 0.35f, -0.16f, -0.25f, 0.04f)));

        public static Sprite Blackout() => Draw("blackout", 96, (x, y) => Circle(x, y, 0, 0, 0.82f), (x, y) => Circle(x, y, 0, 0, 0.5f), 0.1f);

        public static Sprite Trace() => Draw("trace", 96, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float d = Un(Circle(x, y, 0, 0, 0.14f), Ring(x, y, 0, 0, 0.45f, 0.07f));
            return Un(d, Ring(x, y, 0, 0, 0.78f, 0.07f) + (r > 0.9f ? 1f : 0f));
        }, null, 0.07f);

        public static Sprite Mark() => Draw("mark", 96, (x, y) => Un(Box(x, y, 0, 0, 0.24f, 0.72f), Box(x, y, 0, -0.72f, 0.42f, 0.1f)),
            (x, y) => Un(Capsule(x, y, -0.14f, 0.3f, 0.14f, -0.2f, 0.04f), Capsule(x, y, 0.14f, 0.3f, -0.14f, -0.2f, 0.04f)));

        public static Sprite Supply() => Draw("supply", 96, (x, y) =>
        {
            float dome = Mathf.Max(Circle(x, y, 0, 0.35f, 0.62f), 0.1f - y);
            float d = Un(dome, Box(x, y, 0, -0.55f, 0.28f, 0.22f));
            d = Un(d, Capsule(x, y, -0.5f, 0.1f, -0.2f, -0.35f, 0.025f)); d = Un(d, Capsule(x, y, 0.5f, 0.1f, 0.2f, -0.35f, 0.025f));
            return d;
        }, (x, y) => Un(Box(x, y, 0, -0.55f, 0.28f, 0.04f), Box(x, y, 0, -0.55f, 0.04f, 0.22f)));

        public static Sprite Tick() => Draw("tick", 32, (x, y) =>
        {   // a heading wedge pointing up
            float d = Mathf.Max(Mathf.Abs(x) * 1.4f + y * 0.7f - 0.55f, -y - 0.7f);
            return d;
        }, null, 0.12f);

        public static Sprite Reticle() => Draw("reticle", 128, (x, y) =>
        {
            float d = Ring(x, y, 0, 0, 0.62f, 0.045f);
            d = Un(d, Box(x, y, 0, 0.84f, 0.04f, 0.14f)); d = Un(d, Box(x, y, 0, -0.84f, 0.04f, 0.14f));
            d = Un(d, Box(x, y, 0.84f, 0, 0.14f, 0.04f)); d = Un(d, Box(x, y, -0.84f, 0, 0.14f, 0.04f));
            return Un(d, Circle(x, y, 0, 0, 0.05f));
        }, null, 0.045f);

        // the extraction point (GDD-D101): a mast on a base with two arcs of signal either side, the Krew's beacon
        public static Sprite Beacon() => Draw("beacon", 96, (x, y) =>
        {
            float d = Un(Box(x, y, 0, -0.2f, 0.08f, 0.55f), Box(x, y, 0, -0.8f, 0.4f, 0.09f));
            d = Un(d, Circle(x, y, 0, 0.42f, 0.14f));
            float r1 = Mathf.Abs(Circle(x, y, 0, 0.42f, 0.4f)) - 0.05f, r2 = Mathf.Abs(Circle(x, y, 0, 0.42f, 0.66f)) - 0.05f;
            float side = Mathf.Abs(x) < Mathf.Abs(y - 0.42f) * 0.9f ? 1f : 0f;     // keep only the left and right arcs
            return Un(d, Mathf.Max(Un(r1, r2), side));
        }, null, 0.07f);

        public static Sprite Disc() => Draw("disc", 32, (x, y) => Circle(x, y, 0, 0, 0.8f), null, 0.12f);

        public static Sprite Compass() => Draw("compass", 128, (x, y) =>
        {
            float d = Ring(x, y, 0, 0, 0.78f, 0.04f);
            d = Un(d, Box(x, y, 0, 0, 0.02f, 0.9f)); d = Un(d, Box(x, y, 0, 0, 0.9f, 0.02f));
            // the north needle, a filled kite
            float kite = Mathf.Max(Mathf.Abs(x) * 2.2f + (y < 0.1f ? (0.1f - y) * 0.6f : (y - 0.1f) * 0.9f) - 0.34f, Mathf.Abs(y - 0.4f) - 0.55f);
            return Un(d, kite);
        }, null, 0.05f);

        // a soft vignette: clear in the middle, dark at the corners (alpha only; the Image tint is the wash colour)
        public static Sprite Vignette()
        {
            if (cache.TryGetValue("vignette", out var s) && s != null) return s;
            const int S = 128; var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(x * x * 0.8f + y * y * 1.1f);
                    float a = Mathf.SmoothStep(0.35f, 1.35f, r);
                    px[j * S + i] = new Color32(255, 255, 255, (byte)(255 * a));
                }
            return cache["vignette"] = Make(px, S, "vignette");
        }

        // a tiled hatch for the paper-map ground: thin diagonal ink lines, alpha only
        public static Sprite Hatch()
        {
            if (cache.TryGetValue("hatch", out var s) && s != null) return s;
            const int S = 32; var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                    px[j * S + i] = new Color32(255, 255, 255, (byte)(Mathf.Abs(Mathf.Repeat((i + j) / 8f, 1f) - 0.5f) < 0.07f ? 255 : 0));
            var spr = Make(px, S, "hatch"); spr.texture.wrapMode = TextureWrapMode.Repeat;
            return cache["hatch"] = spr;
        }

        // an ink splat: a ragged blob with a few drops round it (the cast's stamp)
        public static Sprite Splat()
        {
            if (cache.TryGetValue("splat", out var s) && s != null) return s;
            const int S = 128; var px = new Color32[S * S];
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                    float edge = 0.62f + 0.12f * Mathf.Sin(a * 5f + 1f) + 0.07f * Mathf.Sin(a * 11f) + 0.04f * Mathf.Sin(a * 17f + 2f);
                    float blob = Mathf.Clamp01((edge - r) * 40f);
                    float drops = 0f;
                    for (int k = 0; k < 7; k++)
                    {
                        float ka = k * 0.9f + 0.4f, kr = 0.78f + 0.1f * ((k * 37) % 5) / 5f;
                        float dx = x - Mathf.Cos(ka) * kr, dy = y - Mathf.Sin(ka) * kr;
                        drops = Mathf.Max(drops, Mathf.Clamp01((0.045f + 0.012f * (k % 3) - Mathf.Sqrt(dx * dx + dy * dy)) * 60f));
                    }
                    px[j * S + i] = new Color32(255, 255, 255, (byte)(255 * Mathf.Max(blob, drops)));
                }
            return cache["splat"] = Make(px, S, "splat");
        }

        public static Sprite Of(Hardlight.Sim.Power p) =>
            p == Hardlight.Sim.Power.Blackout ? Blackout() : p == Hardlight.Sim.Power.Trace ? Trace()
            : p == Hardlight.Sim.Power.Decoy ? MechHolo() : p == Hardlight.Sim.Power.Supply ? Supply() : Disc();
    }
}
