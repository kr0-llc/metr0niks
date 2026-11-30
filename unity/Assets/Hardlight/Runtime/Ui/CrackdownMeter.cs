using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D137 Crackdown on the HUD: a strip at the very top right, the scrap count under it (kr0 web feedback c60ded21, 2026-11-23). The words
    // CRACKDOWN · TIER n in the State's red (GDD-D158: the op's meter, no top tier), 8 big pips (the GTA stars, the Risk of Rain 2 difficulty
    // meter) that fill as the tiers come (all lit past 8; the label carries the count), and a red bar to the next tier under them
    // (Raid.CrackdownTierShare). Pips 5 to 8 stand full height, 1 to 4 a little shorter: from tier 5 every enemy lands tougher.
    // Tier 5+ (juicer 2026-11-21, GDD-D158 Player moment "the strip ticks to TIER 5"): the plate turns a dark State red and stays so, and each
    // tier from 5 on pulses x1.5 over 0.8 s with a stronger, longer edge glow (0.8 peak, 0.6 s); the siren cue is the existing one. It is a child of the scrap count, so the Netsight map hides
    // it with the scrap. View only: reads the raid.
    //
    // Visibility and juice (kr0 2026-11-20, BOARD Review Desk rulings item 6): a dark plate behind it for contrast, the label 28 px and the
    // bar 18 px; the fill eases to its value and shimmers in the last 10% before the next tier; a tier up pulses the strip x1.3 over 0.6 s,
    // the new tick flashes white into red, the screen's top edge glows red for 0.4 s, and a short siren sting plays (RosterCues, on the
    // sim's CrackdownTier event). Reduced effects: no pulse, no shimmer, no tick flash, the fill snaps, the glow at a third.
    public static class CrackdownStrip
    {
        public const float W = 320f, Gap = 10f, Pad = 10f, LabelH = 38f, RowGap = 6f;   // canvas units; the plate sits Gap above the scrap count, right-aligned with it
        public const float TickH = 26f, TickGap = 6f, BarH = 20f, Top = 30f;       // the pips are eight chunky blocks across the plate; Top is the plate's top from the canvas top
        /// <summary>The content's height (label, ticks, bar); the plate adds Pad above and below.</summary>
        public const float H = LabelH + RowGap + TickH + RowGap + BarH;
        public const float PlateH = H + 2f * Pad;
        public const int LabelSize = 32;
        public static readonly Color Red = Hardlight.Runtime.Feel.HlPalette.GovRed;
        public static readonly Color Hot = new Color(1f, 0.62f, 0.6f, 1f);          // the shimmer's light red
        public static readonly Color Dim = new Color(0.38f, 0.34f, 0.46f, 0.85f);   // an unlit tick and the track, lighter than the plate (more visible 2026-11-23: the pips read at a glance)
        public static readonly Color Plate = new Color(0.04f, 0.035f, 0.07f, 0.78f);
        public const float PulseTime = 0.6f, PulseScale = 0.3f, FlashTime = 0.35f, GlowTime = 0.4f, GlowPeak = 0.55f, GlowH = 110f;
        public const float NearShare = 0.9f, ShimmerHz = 1.2f, EaseRate = 6f;
        // tier 5+ (HlTune.CrackScaleFrom): the stronger beat, and the plate's colour while the raid is there
        public const float HardPulseTime = 0.8f, HardPulseScale = 0.5f, HardGlowTime = 0.6f, HardGlowPeak = 0.8f, SoftTickH = 20f;   // SoftTickH: pips 1 to 4 (pips 5 to 8 are TickH)
        public static readonly Color HardPlate = new Color(0.20f, 0.02f, 0.05f, 0.86f);
        /// <summary>True from the tier where every enemy lands tougher (HlTune.CrackScaleFrom, 5): the strip's hard look and beat.</summary>
        public static bool Hard(int tier) => tier >= HlTune.CrackScaleFrom;
        /// <summary>The lit ticks at a tier: one a tier up to TickCount, all of them past it (no top: the label carries the number).</summary>
        public static int LitTicks(int tier) => tier <= 0 ? 0 : tier >= TickCount ? TickCount : tier;

        /// <summary>Height the strip takes above the scrap count (the scrap count sits this far below the plate's top: Top + Head).</summary>
        public const float Head = Gap + PlateH;

        /// <summary>The pulse scale t seconds after a tier came: 1.3 easing back to 1; always 1 under reduced effects.</summary>
        public static float Pulse(float t, bool reduced) => Pulse(t, reduced, false);
        /// <summary>The pulse at a tier up; hard (tier 5+): x1.5 over 0.8 s. Always 1 under reduced effects.</summary>
        public static float Pulse(float t, bool reduced, bool hard)
        {
            float time = hard ? HardPulseTime : PulseTime, k = hard ? HardPulseScale : PulseScale;
            return reduced || t >= time || t < 0f ? 1f : 1f + k * (1f - t / time) * (1f - t / time);
        }

        /// <summary>The top-edge glow's alpha t seconds after a tier came: GlowPeak fading out over GlowTime; a third of it under reduced effects.</summary>
        public static float Glow(float t, bool reduced) => Glow(t, reduced, false);
        /// <summary>The edge glow at a tier up; hard (tier 5+): 0.8 peak over 0.6 s. One fade, never a strobe; a third under reduced effects.</summary>
        public static float Glow(float t, bool reduced, bool hard)
        {
            float time = hard ? HardGlowTime : GlowTime, peak = hard ? HardGlowPeak : GlowPeak;
            return t < 0f || t >= time ? 0f : peak * (1f - t / time) * (reduced ? 0.35f : 1f);
        }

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

        // GDD-D158 (juicer 2026-11-21, game-feel GF-5): the meter is the op's. A raid that starts above tier 0 gives the strip one
        // silent pulse at the drop, so the start tier reads before the first patrol: the scale pulse only, no siren (the sim emits no
        // CrackdownTier event for the start tier), no edge glow, no tick flash. Under reduced effects nothing moves (Pulse is 1).
        /// <summary>True when a raid starting at this meter gets the drop pulse: only above tier 0.</summary>
        public static bool DropPulse(int startPts) => HlTune.CrackTierOf(startPts) > 0;

        /// <summary>The op meter's line (city map): CRACKDOWN · TIER n.</summary>
        public static string CampaignLine(int pts) => Label(HlTune.CrackTierOf(pts));

        /// <summary>The label: CRACKDOWN · TIER n (GDD-D158: no top tier).</summary>
        public static string Label(int tier) => $"CRACKDOWN · TIER {tier}";
        /// <summary>GF-2 (crackdown build, S4): the clock counts double (Raid.CrackdownLate: after Liberation's wave 4, from an Uplink raid's third
        /// splice), and the plate says so with a small tag left of it. One silent pulse at the switch (no glow, no siren).</summary>
        public static string LateTag => LateWords;
        const string LateWords = "x2";
        public const int LateSize = 30;
        public const float LateW = 52f, LateGap = 8f;   // the tag's box, outside the plate's left edge at the label row
        public static bool LateShown(Raid r) => r != null && r.State == RaidState.Playing && r.CrackdownLate;

        /// <summary>The strip's tier ticks: 8, all lit past tier 8 (GDD-D158 has no top; the label carries the number).</summary>
        public const int TickCount = 8;
    }

    public sealed class CrackdownMeter
    {
        readonly RectTransform root; readonly Image fill; readonly Image[] ticks; readonly Text label; readonly Image glow; readonly Image plate;
        int shownTier = -1, flashTick = -1; float pulseT = 99f, clock, fillShown; bool dropPulse, hardPulse, lateShown; object raidFor;
        Text late;
        /// <summary>The x2 tag is up (GF-2).</summary>
        public bool LateTagShown => late != null && late.gameObject.activeInHierarchy;
        public Text LateText => late;

        public RectTransform Root => root;
        public bool Visible => root.gameObject.activeSelf;
        public int TierShown => shownTier;
        public string LabelShown => label.text;
        public float FillShown => fill.fillAmount;
        public Text LabelText => label;
        public RectTransform Bar => (RectTransform)fill.rectTransform.parent;
        public Image Backing => plate;
        public Image EdgeGlow => glow;
        /// <summary>True while the current pulse is the silent drop pulse (GDD-D158): no glow, no tick flash.</summary>
        public bool DropPulsing => dropPulse && pulseT < CrackdownStrip.PulseTime;
        /// <summary>The strip's pulse scale now.</summary>
        public float ScaleShown => root.localScale.x;
        /// <summary>True while the current pulse is a tier 5+ one (the stronger beat).</summary>
        public bool HardPulsing => hardPulse && pulseT < CrackdownStrip.HardPulseTime;
        /// <summary>True while the plate wears its tier 5+ red.</summary>
        public bool HardShown => Backing.color == CrackdownStrip.HardPlate;

        CrackdownMeter(RectTransform root, Image fill, Image[] ticks, Text label, Image glow) { this.root = root; this.fill = fill; this.ticks = ticks; this.label = label; this.glow = glow; plate = root.GetComponent<Image>(); }

        /// <summary>Builds the strip above the scrap count (scrapRoot: top-right anchored, scrapH tall) and the top-edge glow on its parent.</summary>
        public static CrackdownMeter Build(RectTransform scrapRoot, float scrapH, Font shout)
        {
            // the plate is the strip's own image: dark, the full width, Pad round the content
            var bg = HlUi.Img(scrapRoot, "Crackdown", null, CrackdownStrip.Plate, new Vector2(0, CrackdownStrip.Head), new Vector2(CrackdownStrip.W, CrackdownStrip.PlateH), new Vector2(1, 1));
            var rt = bg.rectTransform;
            float inner = CrackdownStrip.W - 2f * CrackdownStrip.Pad, p = CrackdownStrip.Pad;
            var lbl = HlUi.Label(rt, CrackdownStrip.Label(0), CrackdownStrip.LabelSize, CrackdownStrip.Red, Vector2.zero, new Vector2(inner, CrackdownStrip.LabelH), TextAnchor.MiddleRight, true, 1.5f);
            if (shout != null) lbl.font = shout;
            { var r = lbl.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1); r.anchoredPosition = new Vector2(-p, -p); }
            int n = CrackdownStrip.TickCount;
            lbl.resizeTextForBestFit = true; lbl.resizeTextMinSize = 20; lbl.resizeTextMaxSize = CrackdownStrip.LabelSize;   // TIER 12 and up never wraps
            var ticks = new Image[n];
            float tickY = -(p + CrackdownStrip.LabelH + CrackdownStrip.RowGap);
            float tickW = (inner - (n - 1) * CrackdownStrip.TickGap) / n;
            for (int i = 0; i < n; i++)
            {
                float x = -p - (n - 1 - i) * (tickW + CrackdownStrip.TickGap);
                float th = CrackdownStrip.Hard(i + 1) ? CrackdownStrip.TickH : CrackdownStrip.SoftTickH;   // pips 5 to 8 full height, 1 to 4 shorter, bottom-aligned
                ticks[i] = HlUi.Img(rt, "Tier" + (i + 1), null, CrackdownStrip.Dim, new Vector2(x, tickY - (CrackdownStrip.TickH - th)), new Vector2(tickW, th), new Vector2(1, 1));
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
            // GF-2: the x2 tag, outside the plate on its left at the label row, off until the clock counts double
            var tag = HlUi.Label(rt, CrackdownStrip.LateTag, CrackdownStrip.LateSize, CrackdownStrip.Hot, Vector2.zero, new Vector2(CrackdownStrip.LateW, CrackdownStrip.LabelH), TextAnchor.MiddleRight, true, 1.5f);
            if (shout != null) tag.font = shout;
            { var r = tag.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(1, 1); r.anchoredPosition = new Vector2(-CrackdownStrip.LateGap, -p); }
            tag.gameObject.SetActive(false);
            rt.gameObject.SetActive(false);
            return new CrackdownMeter(rt, f, ticks, lbl, edge) { late = tag };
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
            // the tier the raid shows: the sim's, or the start tier before the first tick sets it (silently, GDD-D158)
            int tier = System.Math.Max(r.CrackdownTier, HlTune.CrackTierOf(r.CrackdownStart));
            if (!ReferenceEquals(r, raidFor))
            { // a new raid: show its start tier as it is, with one silent pulse when it is above 0 (GF-5)
                raidFor = r; flashTick = -1; shownTier = tier; lateShown = CrackdownStrip.LateShown(r); if (late != null) late.gameObject.SetActive(lateShown); label.text = CrackdownStrip.Label(tier); fillShown = r.CrackdownTierShare;
                dropPulse = CrackdownStrip.DropPulse(r.CrackdownStart); pulseT = dropPulse ? 0f : 99f; hardPulse = false;
            }
            if (tier != shownTier)
            {
                if (tier > shownTier) { pulseT = 0f; flashTick = System.Math.Min(tier, CrackdownStrip.TickCount) - 1; dropPulse = false; hardPulse = CrackdownStrip.Hard(tier); fillShown = 0f; }   // the bar starts over toward the next tier
                shownTier = tier;
                label.text = CrackdownStrip.Label(tier);
            }
            bool lateNow = CrackdownStrip.LateShown(r);
            if (lateNow != lateShown)
            {
                if (lateNow && pulseT >= CrackdownStrip.PulseTime) { pulseT = 0f; dropPulse = true; hardPulse = false; }   // one silent pulse at the switch
                lateShown = lateNow; if (late != null) late.gameObject.SetActive(lateNow);
            }
            pulseT += dt; clock += dt;
            fillShown = CrackdownStrip.Ease(fillShown, r.CrackdownTierShare, dt, reduced);
            fill.fillAmount = fillShown;
            float shim = CrackdownStrip.Shimmer(clock, CrackdownStrip.NearNext(r.CrackdownPts, tier), reduced);
            Tint(fill, Color.Lerp(CrackdownStrip.Red, CrackdownStrip.Hot, 0.6f * shim));
            int litN = CrackdownStrip.LitTicks(tier);
            Tint(Backing, CrackdownStrip.Hard(tier) ? CrackdownStrip.HardPlate : CrackdownStrip.Plate);
            for (int i = 0; i < ticks.Length; i++)
                Tint(ticks[i], i < litN ? (i == flashTick ? CrackdownStrip.TickFlash(pulseT, reduced) : CrackdownStrip.Red)
                             : i == litN ? Color.Lerp(CrackdownStrip.Dim, CrackdownStrip.Red, 0.5f * shim) : CrackdownStrip.Dim);
            float s = CrackdownStrip.Pulse(pulseT, reduced, hardPulse);
            root.localScale = new Vector3(s, s, 1f);
            if (glow != null)
            {
                float a = dropPulse ? 0f : CrackdownStrip.Glow(pulseT, reduced, hardPulse);   // the drop pulse is silent: no glow
                bool lit = a > 0.001f;
                if (glow.gameObject.activeSelf != lit) glow.gameObject.SetActive(lit);
                if (lit) { var c = CrackdownStrip.Red; c.a = a; glow.color = c; }
            }
        }
    }
}
