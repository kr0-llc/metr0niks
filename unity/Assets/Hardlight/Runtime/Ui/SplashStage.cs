using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    /// The drop splash's picture in uGUI (ASSET-055 r10, r12): the plate, the falling Breaker with its afterimages, shadow, painted dust,
    /// puffs, chips and lens flash under a RectMask2D of the picture, the canon (r12) or the rest pixels (r10), lamp glows and rain, the
    /// dark reveal and the white flash. Built once per scene from its SplashScene; Apply poses every layer from a SplashFrame. Views only:
    /// it reads nothing but the art and the frame.
    public sealed class SplashStage
    {
        public const float W = 1920f, H = 1080f;
        const int RainDrops = 120, Chips = 22, Streaks = 10;
        /// The overlay rain leans RainLean degrees and drifts along that same lean (2026-11-21: it leaned 12.5 degrees but fell almost straight,
        /// so the drops slid sideways, and the plates paint their rain near vertical); RainNearA and RainFarA its alpha (was 0.28 and 0.18: unseen).
        const float RainLean = 4f, RainNearA = 0.4f, RainFarA = 0.24f;
        static readonly float RainDrift = Mathf.Tan(RainLean * Mathf.Deg2Rad);

        public RectTransform Stage { get; private set; }   // the 1920 x 1080 picture, scaled to cover the screen
        public RectTransform Shake { get; private set; }   // the plate and everything on it: shaken and zoomed at the impact
        public RectTransform Clip { get; private set; }    // the RectMask2D over the picture (nothing draws on the dark band under it)
        public RectTransform BreakerPivot { get; private set; }
        public RawImage Plate { get; private set; }
        public RawImage Canon { get; private set; }
        public RawImage Rest { get; private set; }
        public RawImage Breaker { get; private set; }
        public RawImage Dust { get; private set; }
        public CanvasGroup Darkness { get; private set; }
        public Image FlashImage { get; private set; }
        public SplashScene Scene { get; private set; }
        public SplashSequence Seq { get; private set; }

        RectTransform dustPivot; Image shadow, lensOuter, lensInner, idle; CanvasGroup fx;
        readonly List<RawImage> after = new List<RawImage>();
        readonly List<Image> puffs = new List<Image>(), chips = new List<Image>(), streaks = new List<Image>(), lamps = new List<Image>(), rain = new List<Image>();
        readonly List<float> puffAngle = new List<float>();

        static Sprite glow, puff, oval;
        static readonly Color PuffCol = new Color(214 / 255f, 196 / 255f, 168 / 255f), ChipCol = new Color(48 / 255f, 44 / 255f, 58 / 255f),
            StreakCol = new Color(205 / 255f, 222 / 255f, 250 / 255f), ShadowCol = new Color(8 / 255f, 10 / 255f, 22 / 255f), Sodium = new Color(1f, 170 / 255f, 80 / 255f),
            LensOuterCol = new Color(1f, 180 / 255f, 220 / 255f), RainCol = new Color(201 / 255f, 210 / 255f, 234 / 255f), Cyan = new Color(56 / 255f, 225 / 255f, 1f);

        /// The soft round glow (canvas radial gradient: full at the centre to 0 at the rim), the puff (r8: a, 0.6 a at 60%, 0 at the rim) and a solid oval.
        public static Sprite Glow => glow != null ? glow : (glow = Radial("splash glow", d => 1f - d));
        static Sprite Puff => puff != null ? puff : (puff = Radial("splash puff", d => d < 0.6f ? 1f - 0.4f * d / 0.6f : 0.6f * (1f - (d - 0.6f) / 0.4f)));
        static Sprite Oval => oval != null ? oval : (oval = Radial("splash oval", d => Mathf.Clamp01((1f - d) * 24f)));

        static Sprite Radial(string name, System.Func<float, float> a)
        {
            const int n = 64; var px = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f, d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(d >= 1f ? 0f : a(d))));
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// A node whose plate-px box (x, y down) sits at the parent's top-left, pivot p.
        public static RectTransform Place(Transform parent, string name, float x, float y, float w, float h, Vector2 p)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = p; rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + p.x * w, -(y + (1f - p.y) * h));
            return rt;
        }
        static RawImage Raw(Transform parent, string name, Texture tex, float x, float y, float w, float h, Vector2 p)
        {
            var r = Place(parent, name, x, y, w, h, p).gameObject.AddComponent<RawImage>(); r.texture = tex; r.raycastTarget = false; return r;
        }
        static Image Spr(Transform parent, string name, Sprite s, Color c, float cx, float cy, float w, float h)
        {
            var i = Place(parent, name, cx - w / 2f, cy - h / 2f, w, h, new Vector2(0.5f, 0.5f)).gameObject.AddComponent<Image>(); i.sprite = s; i.color = c; i.raycastTarget = false; return i;
        }
        static RectTransform Full(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(W, H); return rt;
        }

        /// Builds the picture for a scene under `parent` (the splash's root, under the UI layers).
        public static SplashStage Build(Transform parent, SplashScene scene)
        {
            var st = new SplashStage { Scene = scene, Seq = scene != null ? scene.Seq : null };
            st.Stage = Full(parent, "Stage " + (scene != null ? scene.name : "none"));
            st.Shake = Full(st.Stage, "Shake");
            var q = st.Seq; if (q == null) return st;
            st.Plate = Raw(st.Shake, "Plate", scene.Plate, 0, 0, W, H, new Vector2(0.5f, 0.5f));
            st.Clip = Place(st.Shake, "Clip", 0, 0, W, q.ClipBottom, new Vector2(0.5f, 0.5f)); st.Clip.gameObject.AddComponent<RectMask2D>();
            st.fx = st.Clip.gameObject.AddComponent<CanvasGroup>(); st.fx.blocksRaycasts = false; st.fx.interactable = false;
            float fx = q.FootX, fy = q.FootY;
            st.shadow = Spr(st.Clip, "Shadow", Oval, ShadowCol, fx, fy - 6f, 2f * q.ShadowRx, 2f * q.ShadowRy);
            var back = Place(st.Clip, "Puffs back", 0, 0, W, H, new Vector2(0.5f, 0.5f));
            if (scene.Rest != null && q.Rest.W > 0f) st.Rest = Raw(st.Clip, "Rest", scene.Rest, q.Rest.X, q.Rest.Y, q.Rest.W, q.Rest.H, new Vector2(0.5f, 0.5f));
            st.dustPivot = Place(st.Clip, "Dust pivot", fx, fy, 0, 0, new Vector2(0.5f, 0.5f));
            if (scene.Dust != null && q.Dust.W > 0f) st.Dust = Raw(st.dustPivot, "Dust", scene.Dust, q.Dust.X - fx, q.Dust.Y - fy, q.Dust.W, q.Dust.H, new Vector2(0f, 1f));
            st.BreakerPivot = Place(st.Clip, "Breaker pivot", fx, fy, 0, 0, new Vector2(0.5f, 0.5f));
            var b = q.Breaker;
            for (int k = q.Afterimages; k >= 1; k--)
            {
                var a = Raw(st.BreakerPivot, "Afterimage " + k, scene.Breaker, b.X - fx, b.Y - fy - k * q.AfterStep, b.W, b.H, new Vector2(0f, 1f));
                a.color = new Color(1f, 1f, 1f, 0.14f * (4 - k) / 3f); st.after.Add(a);
            }
            st.Breaker = Raw(st.BreakerPivot, "Breaker", scene.Breaker, b.X - fx, b.Y - fy, b.W, b.H, new Vector2(0f, 1f));
            st.idle = Spr(st.BreakerPivot, "Idle glow", Glow, PInk.Pink, q.LensX - fx, q.LensY - fy, 68, 68);
            st.lensOuter = Spr(st.BreakerPivot, "Lens outer", Glow, LensOuterCol, q.LensX - fx, q.LensY - fy, 2f * q.LensOuter, 2f * q.LensOuter);
            st.lensInner = Spr(st.BreakerPivot, "Lens inner", Glow, Color.white, q.LensX - fx, q.LensY - fy, 2f * q.LensInner, 2f * q.LensInner);
            var front = Place(st.Clip, "Puffs front", 0, 0, W, H, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < q.Puffs; i++)
            {
                float th = i / (float)q.Puffs * Mathf.PI * 2f + SplashPlayer.Rnd(i) * 0.3f;
                st.puffs.Add(Spr(Mathf.Sin(th) >= 0f ? front : back, "Puff " + i, Puff, PuffCol, fx, fy, 2, 2)); st.puffAngle.Add(th);
            }
            for (int i = 0; i < Chips; i++) st.chips.Add(Spr(st.Clip, "Chip " + i, null, ChipCol, fx, fy, 8, 5));
            for (int i = 0; i < Streaks; i++)
            {
                var s = Spr(st.Clip, "Streak " + i, null, StreakCol, fx, fy, 10, 3); s.rectTransform.pivot = new Vector2(0f, 0.5f); st.streaks.Add(s);
            }
            if (scene.Canon != null) st.Canon = Raw(st.Shake, "Canon", scene.Canon, 0, 0, W, H, new Vector2(0.5f, 0.5f));
            foreach (var l in q.Lamps) st.lamps.Add(Spr(st.Shake, "Lamp", Glow, Sodium, l[0], l[1], 2f * l[2], 2f * l[2]));
            var rainNode = Full(st.Stage, "Rain");
            for (int i = 0; i < RainDrops; i++)
            {
                bool near = i % 4 == 0; float len = near ? 34f : 16f;
                var d = Spr(rainNode, "Drop", null, new Color(RainCol.r, RainCol.g, RainCol.b, near ? RainNearA : RainFarA), 0, 0, near ? 2f : 1.5f, len);
                d.rectTransform.localRotation = Quaternion.Euler(0, 0, -RainLean); st.rain.Add(d);
            }
            var dark = Full(st.Stage, "Darkness"); st.Darkness = dark.gameObject.AddComponent<CanvasGroup>(); st.Darkness.blocksRaycasts = false;
            var fill = dark.gameObject.AddComponent<Image>(); fill.color = new Color(q.DarkR, q.DarkG, q.DarkB, DarkAlpha(q.DarkA)); fill.raycastTarget = false;
            foreach (var l in q.DarkLamps) Spr(dark, "Lamp glow", Glow, new Color(Sodium.r, Sodium.g, Sodium.b, GlowAlpha(q.LampAlpha)), l[0], l[1], 2f * l[2] * q.LampScale, 2f * l[2] * q.LampScale);
            foreach (var s in q.Signs) Spr(dark, "Sign glow", Glow, new Color(s.Cyan ? Cyan.r : PInk.Pink.r, s.Cyan ? Cyan.g : PInk.Pink.g, s.Cyan ? Cyan.b : PInk.Pink.b, GlowAlpha(q.SignGlowA)), (s.X0 + s.X1) / 2f, (s.Y0 + s.Y1) / 2f, 2f * q.SignGlowR, 2f * q.SignGlowR);
            var flash = Full(st.Stage, "Flash"); st.FlashImage = flash.gameObject.AddComponent<Image>(); st.FlashImage.color = new Color(1f, 1f, 1f, 0f); st.FlashImage.raycastTarget = false;
            return st;
        }

        public void Destroy() { if (Stage == null) return; if (Application.isPlaying) Object.Destroy(Stage.gameObject); else Object.DestroyImmediate(Stage.gameObject); }

        /// The sequence's alphas are for an sRGB canvas (the animatics); the project blends UI in linear space, where a dark wash reads lighter
        /// and a light glow brighter. These two map them so the build's frames match the animatics' brightness (checked on the captures).
        static bool Linear => QualitySettings.activeColorSpace == ColorSpace.Linear;
        public static float DarkAlpha(float a) => Linear ? 1f - Mathf.Pow(1f - a, 1.7f) : a;
        public static float GlowAlpha(float a) => Linear ? a * 0.55f : a;

        static void A(Graphic g, float a) { if (g == null) return; var c = g.color; c.a = a; g.color = c; g.enabled = a > 0.002f; }

        /// Poses every layer for frame f; `cover` scales the 1920 x 1080 picture to fill the screen (the UI keeps its own 1920 x 1080 box).
        public void Apply(in SplashFrame f, float cover)
        {
            var q = Seq; if (q == null) return;
            Stage.localScale = new Vector3(cover, cover, 1f);
            Shake.localScale = new Vector3(f.Zoom, f.Zoom, 1f);
            Shake.anchoredPosition = new Vector2(f.ShakeX, -f.ShakeY);
            fx.alpha = f.FxAlpha;
            float fx0 = q.FootX, fy0 = q.FootY;
            BreakerPivot.gameObject.SetActive(f.BreakerOn);
            BreakerPivot.anchoredPosition = new Vector2(fx0, -(fy0 + f.Dy));
            BreakerPivot.localScale = new Vector3(f.Sx, f.Sy, 1f);
            A(Breaker, f.BreakerAlpha);
            for (int i = 0; i < after.Count; i++) { int k = q.Afterimages - i; A(after[i], f.AfterAlpha * 0.14f * (4 - k) / 3f); }
            A(idle, GlowAlpha(f.IdleGlow)); A(lensOuter, GlowAlpha(0.85f * f.Lens)); A(lensInner, GlowAlpha(0.95f * f.Lens));
            shadow.rectTransform.sizeDelta = new Vector2(2f * f.ShadowRx, 2f * q.ShadowRy); A(shadow, f.BreakerOn ? f.ShadowAlpha : 0f);
            dustPivot.localScale = new Vector3(f.DustSx, f.DustSy, 1f); A(Dust, f.DustAlpha);
            A(Rest, f.RestAlpha); A(Canon, f.CanonAlpha);
            // the faint puff ring (r8 dustRing)
            for (int i = 0; i < puffs.Count; i++)
            {
                var p = puffs[i]; if (f.RingQ < 0f) { p.enabled = false; continue; }
                float r = f.RingQ, e = 1f - Mathf.Pow(1f - Mathf.Min(1f, r * 1.4f), 3f), th = puffAngle[i], rx = q.RingFrom + (q.RingTo - q.RingFrom) * e;
                float x = fx0 + Mathf.Cos(th) * rx * (0.85f + 0.3f * SplashPlayer.Rnd(i + 9)), y = fy0 - 14f + Mathf.Sin(th) * rx * q.RingSquashY - 50f * r * SplashPlayer.Rnd(i + 4);
                float rad = 36f + 70f * e * (0.7f + 0.5f * SplashPlayer.Rnd(i + 2));
                p.rectTransform.anchoredPosition = new Vector2(x, -y); p.rectTransform.sizeDelta = new Vector2(2f * rad, 2f * rad);
                A(p, 0.5f * (1f - r) * (1f - 0.4f * r));
            }
            // chips and water streaks (r12)
            for (int i = 0; i < chips.Count; i++)
            {
                var c = chips[i]; float t = f.ChipQ; if (t < 0f) { c.enabled = false; continue; }
                float an = (SplashPlayer.Rnd(i + 70) - 0.5f) * 2.6f, v = 420f + 560f * SplashPlayer.Rnd(i + 80);
                float vx = Mathf.Sin(an) * v * 1.3f, vy = -Mathf.Cos(an) * v * 0.9f - 220f * SplashPlayer.Rnd(i + 90);
                float x = fx0 + vx * t, y = fy0 - 10f + vy * t + 1500f * t * t;
                if (y > fy0 + 4f) { c.enabled = false; continue; }
                float w = 5f + 9f * SplashPlayer.Rnd(i + 5);
                c.rectTransform.anchoredPosition = new Vector2(x, -y); c.rectTransform.sizeDelta = new Vector2(w, w * 0.66f);
                c.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Rad2Deg * t * 12f * (SplashPlayer.Rnd(i) - 0.5f));
                A(c, Mathf.Clamp01(1.4f - t * 1.75f));
            }
            for (int i = 0; i < streaks.Count; i++)
            {
                var s = streaks[i]; float t = f.ChipQ; if (t < 0f) { s.enabled = false; continue; }
                float th = i / 10f * Mathf.PI + 0.1f, l = 40f + 200f * (1f - Mathf.Pow(1f - Mathf.Clamp01(t * 3f), 3f)), sg = i % 2 == 1 ? 1f : -1f;
                float x0 = fx0 + Mathf.Cos(th) * 90f * sg, y0 = fy0 - 6f, x1 = fx0 + Mathf.Cos(th) * (100f + l) * sg, y1 = fy0 - 10f - Mathf.Sin(th) * l * 0.6f;
                float dx = x1 - x0, dy = y1 - y0;
                s.rectTransform.anchoredPosition = new Vector2(x0, -y0); s.rectTransform.sizeDelta = new Vector2(Mathf.Sqrt(dx * dx + dy * dy), 3f);
                s.rectTransform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                A(s, 0.7f * (1f - t / 0.8f));
            }
            // ambient: lamp breathing and flicker, rain in screen space
            for (int i = 0; i < lamps.Count; i++)
            {
                float ph = ((f.T - 0.5f - i * 0.37f) % 3f + 3f) % 3f, fl = ph < 0.06f ? 0.25f : 1f;
                A(lamps[i], GlowAlpha(0.13f + 0.05f * Mathf.Sin(2f * Mathf.PI * (f.T / 2.5f + SplashPlayer.Rnd(i)))) * fl);
            }
            for (int i = 0; i < rain.Count; i++)
            {
                bool near = i % 4 == 0; float sp = near ? 2600f : 1700f;
                float y = (SplashPlayer.Rnd(i + 999) * H + f.T * sp) % (H + 60f) - 30f, x = SplashPlayer.Rnd(i) * (W + 300f) - 150f + (H * 0.5f - y) * RainDrift;
                rain[i].rectTransform.anchoredPosition = new Vector2(x, -y);
            }
            Darkness.alpha = f.Dark; Darkness.gameObject.SetActive(f.Dark > 0.002f);
            A(FlashImage, Linear ? Mathf.Pow(f.Flash, 2.2f) : f.Flash);   // white over the picture: sRGB alpha a is about a^2.2 in linear
        }
    }
}
