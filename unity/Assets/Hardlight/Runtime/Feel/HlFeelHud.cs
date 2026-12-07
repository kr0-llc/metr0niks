using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.UI;
using Metr0niks.Core;

namespace Hardlight.Runtime.Feel
{
    // The feel layer's screen pieces, on a canvas just under the HUD (so the HUD's ring and grade word stay on top):
    //   grade stamp: an ink splat slammed down behind the crosshair on release (pink Perfect, cyan Good, grey Miss)
    //   shock ring: the stamp's ring thrown outward
    //   impact frame: one comic speed-line frame on a Perfect (about 50 ms; off with reduced effects; never repeats faster than 0.4 s)
    //   damage edge: a red ink edge when the mech is hit
    //   torso reticle: a small diamond where the torso actually points, tethered to the crosshair while it lags
    public sealed class HlFeelHud : MonoBehaviour
    {
        Image stamp, shock, impact, edge, torso, tether;
        Text toast, banner; Outline bannerOutline;
        float bannerT = -1, bannerLen = 0.8f, tintA; Color bannerCol, tintCol;
        float stampT = -1, shockT = -1, impactT = -1, lastImpact = -99, edgeA, toastT, repairA;
        float stampRot; Color stampCol;
        uint rng = 777u;
        public const float StampSlam = 0.09f, StampHold = 0.55f, StampFade = 0.2f, ImpactTime = 0.05f, ImpactGap = 0.4f;

        public static HlFeelHud Create(Transform parent)
        {
            var go = new GameObject("HlFeelHud");
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 9;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var h = go.AddComponent<HlFeelHud>();
            h.Build();
            return h;
        }

        void Build()
        {
            impact = Img("Impact", Speedlines(), new Vector2(2400, 1400));
            edge = Img("DamageEdge", EdgeSprite(), new Vector2(1920, 1080));
            var ert = edge.rectTransform; ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one; ert.sizeDelta = Vector2.zero;
            shock = Img("Shock", InkUiArt.Ring(6f, 5, 7f), new Vector2(150, 150));
            stamp = Img("Stamp", Splat(), new Vector2(300, 300));
            tether = Img("Tether", null, new Vector2(2, 3));
            tether.rectTransform.pivot = new Vector2(0, 0.5f);
            torso = Img("Torso", Diamond(), new Vector2(34, 34));
            toast = new GameObject("FeelToast", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            toast.transform.SetParent(transform, false);
            toast.font = Resources.Load<Font>("Fonts/PatrickHandSC-Regular"); toast.fontSize = 34; toast.alignment = TextAnchor.MiddleCenter;
            toast.color = new Color(0.98f, 0.96f, 0.92f); toast.raycastTarget = false;
            toast.rectTransform.anchorMin = toast.rectTransform.anchorMax = new Vector2(0.5f, 0); toast.rectTransform.anchoredPosition = new Vector2(0, 90);
            toast.rectTransform.sizeDelta = new Vector2(900, 60);
            banner = new GameObject("PowerBanner", typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            banner.transform.SetParent(transform, false);
            banner.font = Resources.Load<Font>("Fonts/Bangers-Regular"); banner.fontSize = 120; banner.alignment = TextAnchor.MiddleCenter; banner.raycastTarget = false;
            banner.horizontalOverflow = HorizontalWrapMode.Overflow; banner.verticalOverflow = VerticalWrapMode.Overflow;
            var bo = bannerOutline = banner.GetComponent<Outline>(); bo.effectColor = new Color(0.08f, 0.06f, 0.12f, 1); bo.effectDistance = new Vector2(5, -5);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); banner.rectTransform.anchoredPosition = new Vector2(0, -210);
            banner.rectTransform.sizeDelta = new Vector2(1200, 160);
            banner.enabled = false;
            foreach (var i in new[] { impact, edge, shock, stamp }) i.enabled = false;
            toast.enabled = false;
        }

        Image Img(string name, Sprite s, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>(); img.sprite = s; img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        float R() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffff) / 65535f; }

        // Set by HlFeel while it plays another pilot's event (PilotScope): the stamp, impact frame, damage and repair edges and toasts are this
        // pilot's own, so a partner's event (or any feel piece it reaches, such as a tick's hurt edge) shows none of them here.
        public bool Partner;

        public void Stamp(Metr0niks.Core.Grade g)
        {
            if (Partner) return;
            stampCol = g == Metr0niks.Core.Grade.Perfect ? Hardlight.InkKit.Ink.Pink : g == Metr0niks.Core.Grade.Good ? Hardlight.InkKit.Ink.Cyan : new Color(0.5f, 0.48f, 0.55f);
            stampRot = (R() * 2 - 1) * 14f;
            stamp.rectTransform.sizeDelta = Vector2.one * (g == Metr0niks.Core.Grade.Perfect ? 300 : g == Metr0niks.Core.Grade.Good ? 230 : 160);
            stampT = 0; shockT = g == Metr0niks.Core.Grade.Miss ? -1 : 0;
            shock.color = stampCol;
        }

        public void Impact()
        {
            if (Partner || !FeelSettings.ImpactFrame || Time.unscaledTime - lastImpact < ImpactGap) return;
            lastImpact = Time.unscaledTime; impactT = 0;
            impact.rectTransform.localRotation = Quaternion.Euler(0, 0, R() * 360f);
        }

        public void Hurt(float a) { if (Partner) return; edgeA = Mathf.Max(edgeA, FeelSettings.Flash(a)); }

        // wave-clear repair: a cyan pulse round the screen edge and a short line over the help text
        public void Repaired(float a, int amount)
        {
            if (Partner) return;
            repairA = Mathf.Max(repairA, FeelSettings.Flash(a));
            Toast(amount > 0 ? $"Field repair: armour +{amount}" : "Field repair");   // GDD-D270: SailOut's words
        }

        // A big word under the crosshair for about a second (the Overclock pickup): slams in from large, holds, fades. Reduced effects: no slam, a plain fade.
        public void Banner(string word, Color col, float seconds)
        {
            if (Partner) return;
            banner.text = word; bannerCol = col; bannerT = 0; bannerLen = Mathf.Max(0.1f, seconds);
        }

        // A one-shot tint round the screen edge in colour c (the same ragged edge as damage and repair), fading in about 0.5 s.
        public void Tint(Color c, float a)
        {
            if (Partner) return;
            tintCol = c; tintA = Mathf.Max(tintA, FeelSettings.Flash(a));
        }

        public void Toast(string s) { if (Partner) return; toast.text = s; toastT = 1.6f; }

        // read by the tests: what is on screen now
        public bool Stamping => stampT >= 0;
        public bool ImpactShowing => impactT >= 0;
        public float EdgeAlpha => edgeA;
        public bool BannerShowing => bannerT >= 0;
        public string BannerText => banner.text;
        public float TintAlpha => tintA;

        public void Clear() { stampT = shockT = impactT = -1; edgeA = 0; repairA = 0; tintA = 0; bannerT = -1; if (banner != null) banner.enabled = false; }

        // Torso reticle: where the torso points (screen), and where the crosshair is (screen centre).
        public void Tick(Vector3? torsoScreen, bool show)
        {
            float dt = Time.unscaledDeltaTime;
            var canvasRt = (RectTransform)transform;
            float sx = canvasRt.rect.width / Mathf.Max(1, Screen.width), sy = canvasRt.rect.height / Mathf.Max(1, Screen.height);

            if (stampT >= 0)
            {
                stampT += dt; float total = StampSlam + StampHold + StampFade;
                if (stampT > total) { stampT = -1; stamp.enabled = false; }
                else
                {
                    stamp.enabled = true;
                    float k = Mathf.Clamp01(stampT / StampSlam);
                    float s = stampT < StampSlam ? Mathf.Lerp(1.7f, 0.94f, k * k) : Mathf.Lerp(0.94f, 1f, Mathf.Clamp01((stampT - StampSlam) / 0.08f));
                    stamp.rectTransform.localScale = Vector3.one * s;
                    stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, stampRot);
                    var c = stampCol; c.a = 0.82f * (1f - Mathf.Clamp01((stampT - StampSlam - StampHold) / StampFade));
                    stamp.color = c;
                }
            }
            if (shockT >= 0)
            {
                shockT += dt;
                if (shockT > 0.28f) { shockT = -1; shock.enabled = false; }
                else { shock.enabled = true; float k = shockT / 0.28f; shock.rectTransform.localScale = Vector3.one * (1f + 3.2f * (1 - (1 - k) * (1 - k))); var c = shock.color; c.a = 1 - k; shock.color = c; }
            }
            if (impactT >= 0)
            {
                impactT += dt;
                if (impactT > ImpactTime + 0.08f) { impactT = -1; impact.enabled = false; }
                else { impact.enabled = true; impact.color = new Color(1, 1, 1, impactT < ImpactTime ? 0.9f : 0.9f * (1 - (impactT - ImpactTime) / 0.08f)); }
            }
            edgeA = Mathf.MoveTowards(edgeA, 0, dt / 0.35f);
            repairA = Mathf.MoveTowards(repairA, 0, dt / 0.6f);
            // the same ragged edge sprite: red for damage, tinted cyan for a repair (damage wins if both)
            tintA = Mathf.MoveTowards(tintA, 0, dt / 0.5f);
            edge.enabled = edgeA > 0.01f || repairA > 0.01f || tintA > 0.01f;
            edge.color = edgeA > 0.01f ? new Color(1, 1, 1, edgeA) : repairA > 0.01f ? new Color(0.2f, 1.2f, 1.15f, repairA) : new Color(tintCol.r * 1.2f, tintCol.g * 1.2f, tintCol.b * 1.2f, tintA);
            if (bannerT >= 0)
            {
                bannerT += dt;
                if (bannerT >= bannerLen) { bannerT = -1; banner.enabled = false; }
                else
                {
                    banner.enabled = true;
                    float slam = 0.09f, fade = 0.2f;
                    float s = FeelSettings.Reduced || bannerT >= slam ? 1f : Mathf.Lerp(1.7f, 1f, (bannerT / slam) * (bannerT / slam));
                    banner.rectTransform.localScale = Vector3.one * s;
                    banner.rectTransform.localRotation = Quaternion.Euler(0, 0, FeelSettings.Reduced ? 0f : -3f);
                    var c = bannerCol; c.a = 1f - Mathf.Clamp01((bannerT - (bannerLen - fade)) / fade);
                    banner.color = c;
                    var ec = bannerOutline.effectColor; ec.a = c.a; bannerOutline.effectColor = ec;
                }
            }
            toastT -= dt; toast.enabled = toastT > 0;

            bool on = show && torsoScreen.HasValue && torsoScreen.Value.z > 0;
            torso.enabled = on;
            if (!on) { tether.enabled = false; return; }
            var p = new Vector2((torsoScreen.Value.x - Screen.width * 0.5f) * sx, (torsoScreen.Value.y - Screen.height * 0.5f) * sy);
            float lag = p.magnitude;
            // clamp the marker inside the screen so a torso turned far away still points somewhere useful
            var half = canvasRt.rect.size * 0.46f;
            p.x = Mathf.Clamp(p.x, -half.x, half.x); p.y = Mathf.Clamp(p.y, -half.y, half.y);
            torso.rectTransform.anchoredPosition = p;
            torso.color = lag < 14f ? new Color(0.27f, 0.88f, 1f, 0.95f) : new Color(1f, 0.31f, 0.6f, 0.95f);
            torso.rectTransform.localScale = Vector3.one * (lag < 14f ? 0.8f : 1f);
            tether.enabled = lag > 22f;
            if (tether.enabled)
            {
                tether.color = new Color(1f, 0.31f, 0.6f, Mathf.Clamp01((lag - 22f) / 60f) * 0.7f);
                tether.rectTransform.anchoredPosition = Vector2.zero;
                tether.rectTransform.sizeDelta = new Vector2(Mathf.Max(0, p.magnitude - 30f), 3f);
                tether.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg);
            }
        }

        // ---- procedural ink sprites (made once)

        static Sprite Make(int size, System.Func<float, float, Color> f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "hl ui" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) px[y * size + x] = f((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1);
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static float H(float a) { a = Mathf.Sin(a * 127.1f) * 43758.5453f; return a - Mathf.Floor(a); }

        // a splat: a round blot with spikes and a few thrown droplets, a dark ink rim
        static Sprite Splat() => Make(256, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            float spikes = 0.52f + 0.1f * Mathf.Sin(a * 7f + 1f) + 0.07f * Mathf.Sin(a * 13f) + 0.22f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a * 5f + 0.4f)), 12f);
            float body = spikes - r;
            float drops = 0;
            for (int i = 0; i < 7; i++) { float da = i * 0.9f + 0.3f, dr = 0.72f + 0.2f * H(i); float dx = x - Mathf.Cos(da) * dr, dy = y - Mathf.Sin(da) * dr; drops = Mathf.Max(drops, 0.05f + 0.03f * H(i + 9) - Mathf.Sqrt(dx * dx + dy * dy)); }
            float v = Mathf.Max(body, drops);
            if (v <= 0) return new Color(0, 0, 0, 0);
            // hollow: the target under the crosshair stays visible through the stamp
            float hole = 0.34f + 0.03f * Mathf.Sin(a * 9f) - r;
            if (hole > 0) return new Color(0, 0, 0, 0);
            if (hole > -0.035f) return new Color(0.08f, 0.06f, 0.12f, 1);
            float rim = v < 0.035f ? 1 : 0;
            return rim > 0 ? new Color(0.08f, 0.06f, 0.12f, 1) : new Color(1, 1, 1, 1);
        });

        // speed lines radiating from the centre, clear in the middle so the crosshair and target stay readable
        static Sprite Speedlines() => Make(512, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            if (r < 0.32f) return new Color(0, 0, 0, 0);
            float k = a * 34f / Mathf.PI; float cell = Mathf.Floor(k); float f = k - cell;
            float w = 0.12f + 0.3f * H(cell);
            float start = 0.34f + 0.35f * H(cell + 40);
            bool line = Mathf.Abs(f - 0.5f) < w * Mathf.Clamp01((r - start) * 3f);
            return line ? new Color(0.06f, 0.05f, 0.1f, 1) : new Color(0, 0, 0, 0);
        });

        // the damage edge: a ragged red ink border, clear in the middle
        static Sprite EdgeSprite() => Make(256, (x, y) =>
        {
            float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y));
            float a = Mathf.Atan2(y, x);
            float rag = 0.06f * Mathf.Sin(a * 23f) + 0.04f * Mathf.Sin(a * 57f + 2f);
            float v = Mathf.Clamp01((d - 0.78f + rag) / 0.16f);
            return new Color(0.88f, 0.15f, 0.25f, v * 0.85f);
        });

        static Sprite Diamond() => Make(64, (x, y) =>
        {
            float d = Mathf.Abs(x) + Mathf.Abs(y);
            if (d > 0.95f) return new Color(0, 0, 0, 0);
            if (d > 0.62f) return new Color(0.07f, 0.05f, 0.1f, 1);
            if (d > 0.36f) return new Color(1, 1, 1, 1);
            return new Color(0, 0, 0, 0);
        });
    }
}
