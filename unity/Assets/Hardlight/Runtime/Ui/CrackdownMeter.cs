using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D137 Crackdown on the HUD: a strip right under the scrap count, top right. The word CRACKDOWN in the State's red, a tick per
    // tier (8, GDD-D154) that fill as the tiers come, and a red bar to the next tier under them (Raid.CrackdownTierShare). It is a child of the scrap count, so the Netsight map hides
    // it with the scrap. View only: reads the raid.
    //
    // Visibility and juice (kr0 2026-11-20, BOARD Review Desk rulings item 6): a dark plate behind it for contrast, the label 28 px and the
    // bar 18 px; the fill eases to its value and shimmers in the last 10% before the next tier; a tier up pulses the strip x1.3 over 0.6 s,
    // the new tick flashes white into red, the screen's top edge glows red for 0.4 s, and a short siren sting plays (RosterCues, on the
    // sim's CrackdownTier event). Reduced effects: no pulse, no shimmer, no tick flash, the fill snaps, the glow at a third.
    public static class CrackdownStrip
    {
        public const float W = 240f, Gap = 14f, Pad = 8f, LabelH = 32f, RowGap = 4f;   // canvas units; it hangs Gap under the scrap count, the same width
        public const float TickW = 22f, TickH = 12f, TickGap = 5f, BarH = 18f;
        /// <summary>The content's height (label, ticks, bar); the plate adds Pad above and below.</summary>
        public const float H = LabelH + RowGap + TickH + RowGap + BarH;
        public const float PlateH = H + 2f * Pad;
        public const int LabelSize = 28;
        public static readonly Color Red = Hardlight.Runtime.Feel.HlPalette.GovRed;
        public static readonly Color Hot = new Color(1f, 0.62f, 0.6f, 1f);          // the shimmer's light red
        public static readonly Color Dim = new Color(0.30f, 0.27f, 0.36f, 0.55f);   // an unlit tick and the track, lighter than the plate
        public static readonly Color Plate = new Color(0.04f, 0.035f, 0.07f, 0.78f);
        public const float PulseTime = 0.6f, PulseScale = 0.3f, FlashTime = 0.35f, GlowTime = 0.4f, GlowPeak = 0.55f, GlowH = 110f;
        public const float NearShare = 0.9f, ShimmerHz = 1.2f, EaseRate = 6f;

        /// <summary>Total height the strip takes under the scrap count (the pod arrows keep out of it).</summary>
        public const float Foot = Gap + PlateH;

        /// <summary>The pulse scale t seconds after a tier came: 1.3 easing back to 1; always 1 under reduced effects.</summary>
        public static float Pulse(float t, bool reduced) => reduced || t >= PulseTime || t < 0f ? 1f : 1f + PulseScale * (1f - t / PulseTime) * (1f - t / PulseTime);

        /// <summary>The top-edge glow's alpha t seconds after a tier came: GlowPeak fading out over GlowTime; a third of it under reduced effects.</summary>
        public static float Glow(float t, bool reduced) => t < 0f || t >= GlowTime ? 0f : GlowPeak * (1f - t / GlowTime) * (reduced ? 0.35f : 1f);

        /// <summary>The new tier's tick t seconds after it came: white easing into red over FlashTime; plain red under reduced effects.</summary>
        public static Color TickFlash(float t, bool reduced) => reduced || t >= FlashTime || t < 0f ? Red : Color.Lerp(Color.white, Red, t / FlashTime);

        /// <summary>True in the last 10% of the way from this tier to the next (GDD-D158: there is always a next tier).</summary>
        public static bool NearNext(int pts, int tier)
        {
            if (tier < 0) return false;
            int from = HlTune.CrackTierAt(tier), to = HlTune.CrackTierAt(tier + 1);
            return to > from && (pts - from) / (float)(to - from) >= NearShare;
        }

        /// <summary>The shimmer amount (0..1) at clock t: a slow 1.2 Hz swell while near the next tier; 0 otherwise and under reduced effects.</summary>
        public static float Shimmer(float t, bool near, bool reduced) => !near || reduced ? 0f : 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * ShimmerHz);

        /// <summary>The bar's shown fill, eased toward the meter (exponential, frame-rate independent); it snaps under reduced effects.</summary>
        public static float Ease(float shown, float target, float dt, bool reduced) => reduced ? target : shown + (target - shown) * (1f - Mathf.Exp(-EaseRate * Mathf.Max(0f, dt)));

        // GDD-D154 (juicer 2026-11-21, game-feel GF-5): the meter is the campaign's. A raid that starts above tier 0 gives the strip one
        // silent pulse at the drop, so the start tier reads before the first patrol: the scale pulse only, no siren (the sim emits no
        // CrackdownTier event for the start tier), no edge glow, no tick flash. Under reduced effects nothing moves (Pulse is 1).
        /// <summary>True when a raid starting at this meter gets the drop pulse: only above tier 0.</summary>
        public static bool DropPulse(int startPts) => HlTune.CrackTierOf(startPts) > 0;

        /// <summary>The op meter's line (city map): CRACKDOWN · TIER n.</summary>
        public static string CampaignLine(int pts) => Label(HlTune.CrackTierOf(pts));

        /// <summary>The label: CRACKDOWN · TIER n (GDD-D158: no top tier).</summary>
        public static string Label(int tier) => $"CRACKDOWN · TIER {tier}";
        /// <summary>The strip's tier ticks (GDD-D158 has no top: implementer compile fix, the juicer's pass decides how the strip shows tiers past 8).</summary>
        public const int TickCount = 8;
    }

    public sealed class CrackdownMeter
    {
        readonly RectTransform root; readonly Image fill; readonly Image[] ticks; readonly Text label; readonly Image glow;
        int shownTier = -1, flashTick = -1; float pulseT = 99f, clock, fillShown; bool dropPulse; object raidFor;

        public RectTransform Root => root;
        public bool Visible => root.gameObject.activeSelf;
        public int TierShown => shownTier;
        public string LabelShown => label.text;
        public float FillShown => fill.fillAmount;
        public Text LabelText => label;
        public RectTransform Bar => (RectTransform)fill.rectTransform.parent;
        public Image Backing => root.GetComponent<Image>();
        public Image EdgeGlow => glow;
        /// <summary>True while the current pulse is the silent drop pulse (GDD-D154): no glow, no tick flash.</summary>
        public bool DropPulsing => dropPulse && pulseT < CrackdownStrip.PulseTime;
        /// <summary>The strip's pulse scale now.</summary>
        public float ScaleShown => root.localScale.x;

        CrackdownMeter(RectTransform root, Image fill, Image[] ticks, Text label, Image glow) { this.root = root; this.fill = fill; this.ticks = ticks; this.label = label; this.glow = glow; }

        /// <summary>Builds the strip under the scrap count (scrapRoot: top-right anchored, scrapH tall) and the top-edge glow on its parent.</summary>
        public static CrackdownMeter Build(RectTransform scrapRoot, float scrapH, Font shout)
        {
            // the plate is the strip's own image: dark, the full width, Pad round the content
            var bg = HlUi.Img(scrapRoot, "Crackdown", null, CrackdownStrip.Plate, new Vector2(0, -scrapH - CrackdownStrip.Gap), new Vector2(CrackdownStrip.W, CrackdownStrip.PlateH), new Vector2(1, 1));
            var rt = bg.rectTransform;
            float inner = CrackdownStrip.W - 2f * CrackdownStrip.Pad, p = CrackdownStrip.Pad;
            var lbl = HlUi.Label(rt, CrackdownStrip.Label(0), CrackdownStrip.LabelSize, CrackdownStrip.Red, Vector2.zero, new Vector2(inner, CrackdownStrip.LabelH), TextAnchor.MiddleRight, true, 1.5f);
            if (shout != null) lbl.font = shout;
            { var r = lbl.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1); r.anchoredPosition = new Vector2(-p, -p); }
            int n = CrackdownStrip.TickCount;
            var ticks = new Image[n];
            float tickY = -(p + CrackdownStrip.LabelH + CrackdownStrip.RowGap);
            for (int i = 0; i < n; i++)
            {
                float x = -p - (n - 1 - i) * (CrackdownStrip.TickW + CrackdownStrip.TickGap);
                ticks[i] = HlUi.Img(rt, "Tier" + (i + 1), null, CrackdownStrip.Dim, new Vector2(x, tickY), new Vector2(CrackdownStrip.TickW, CrackdownStrip.TickH), new Vector2(1, 1));
            }
            var track = HlUi.Img(rt, "Track", null, CrackdownStrip.Dim, new Vector2(-p, p), new Vector2(inner, CrackdownStrip.BarH), new Vector2(1, 0));
            var f = HlUi.Img(track.rectTransform, "Fill", null, CrackdownStrip.Red, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            { var r = f.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }
            f.sprite = HlUi.Fill; f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 0f;
            Image edge = null;
            if (scrapRoot.parent != null)
            { // the top edge's red glow on a tier up: across the whole screen, behind the rest of the HUD, off until it is needed
                edge = HlUi.Img(scrapRoot.parent, "CrackdownGlow", EdgeSprite(), new Color(CrackdownStrip.Red.r, CrackdownStrip.Red.g, CrackdownStrip.Red.b, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 1f));
                var r = edge.rectTransform; r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f);
                r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(0f, CrackdownStrip.GlowH);
                edge.type = Image.Type.Simple; edge.transform.SetAsFirstSibling(); edge.gameObject.SetActive(false);
            }
            rt.gameObject.SetActive(false);
            return new CrackdownMeter(rt, f, ticks, lbl, edge);
        }

        // A soft vertical fade: opaque at the top, gone at the bottom (built once).
        static Sprite edgeSprite;
        static Sprite EdgeSprite()
        {
            if (edgeSprite != null) return edgeSprite;
            const int n = 32; var t = new Texture2D(1, n, TextureFormat.RGBA32, false) { name = "crackdown edge", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++) { float a = y / (float)(n - 1); t.SetPixel(0, y, new Color(1, 1, 1, a * a)); }
            t.Apply();
            return edgeSprite = Sprite.Create(t, new Rect(0, 0, 1, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static void Tint(Graphic g, Color c) { if (g.color != c) g.color = c; }   // only when it changed, so the canvas is not rebuilt every frame

        /// <summary>Once a frame: shown while a raid is playing with Crackdown on.</summary>
        public void Tick(Raid r, float dt, bool reduced)
        {
            bool on = r != null && HlTune.CrackdownOn && r.State == RaidState.Playing;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) { if (glow != null && glow.gameObject.activeSelf) glow.gameObject.SetActive(false); return; }
            // the tier the raid shows: the sim's, or the start tier before the first tick sets it (silently, GDD-D154)
            int tier = System.Math.Max(r.CrackdownTier, HlTune.CrackTierOf(r.CrackdownStart));
            if (!ReferenceEquals(r, raidFor))
            { // a new raid: show its start tier as it is, with one silent pulse when it is above 0 (GF-5)
                raidFor = r; flashTick = -1; shownTier = tier; label.text = CrackdownStrip.Label(tier); fillShown = r.CrackdownTierShare;
                dropPulse = CrackdownStrip.DropPulse(r.CrackdownStart); pulseT = dropPulse ? 0f : 99f;
            }
            if (tier != shownTier)
            {
                if (tier > shownTier) { pulseT = 0f; flashTick = tier - 1; dropPulse = false; fillShown = 0f; }   // the bar starts over toward the next tier
                shownTier = tier;
                label.text = CrackdownStrip.Label(tier);
            }
            pulseT += dt; clock += dt;
            fillShown = CrackdownStrip.Ease(fillShown, r.CrackdownTierShare, dt, reduced);
            fill.fillAmount = fillShown;
            float shim = CrackdownStrip.Shimmer(clock, CrackdownStrip.NearNext(r.CrackdownPts, tier), reduced);
            Tint(fill, Color.Lerp(CrackdownStrip.Red, CrackdownStrip.Hot, 0.6f * shim));
            for (int i = 0; i < ticks.Length; i++)
                Tint(ticks[i], i < tier ? (i == flashTick ? CrackdownStrip.TickFlash(pulseT, reduced) : CrackdownStrip.Red)
                             : i == tier ? Color.Lerp(CrackdownStrip.Dim, CrackdownStrip.Red, 0.5f * shim) : CrackdownStrip.Dim);
            float s = CrackdownStrip.Pulse(pulseT, reduced);
            root.localScale = new Vector3(s, s, 1f);
            if (glow != null)
            {
                float a = dropPulse ? 0f : CrackdownStrip.Glow(pulseT, reduced);   // the drop pulse is silent: no glow
                bool lit = a > 0.001f;
                if (glow.gameObject.activeSelf != lit) glow.gameObject.SetActive(lit);
                if (lit) { var c = CrackdownStrip.Red; c.a = a; glow.color = c; }
            }
        }
    }
}
