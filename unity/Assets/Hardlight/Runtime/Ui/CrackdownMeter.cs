using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D137 Crackdown on the HUD: a strip at the very top right, the scrap count under it (kr0 web feedback c60ded21, 2026-11-23). The words
    // CRACKDOWN · TIER n in the State's red, five big pips (the GTA stars, the Risk of Rain 2 difficulty meter) that fill as the tiers come, and
    // a red bar of the meter under them. It is a child of the scrap count, so the Netsight map hides
    // it with the scrap. View only: reads the raid.
    //
    // Visibility and juice (kr0 2026-11-20, BOARD Review Desk rulings item 6): a dark plate behind it for contrast, the label 28 px and the
    // bar 18 px; the fill eases to its value and shimmers in the last 10% before the next tier; a tier up pulses the strip x1.3 over 0.6 s,
    // the new tick flashes white into red, the screen's top edge glows red for 0.4 s, and a short siren sting plays (RosterCues, on the
    // sim's CrackdownTier event). Reduced effects: no pulse, no shimmer, no tick flash, the fill snaps, the glow at a third.
    public static class CrackdownStrip
    {
        public const float W = 320f, Gap = 10f, Pad = 10f, LabelH = 38f, RowGap = 6f;   // canvas units; the plate sits Gap above the scrap count, right-aligned with it
        public const float TickH = 26f, TickGap = 6f, BarH = 20f, Top = 30f;       // the pips are five chunky blocks across the plate; Top is the plate's top from the canvas top
        /// <summary>The content's height (label, ticks, bar); the plate adds Pad above and below.</summary>
        public const float H = LabelH + RowGap + TickH + RowGap + BarH;
        public const float PlateH = H + 2f * Pad;
        public const int LabelSize = 32;
        public static readonly Color Red = Hardlight.Runtime.Feel.HlPalette.GovRed;
        public static readonly Color Hot = new Color(1f, 0.62f, 0.6f, 1f);          // the shimmer's light red
        public static readonly Color Dim = new Color(0.38f, 0.34f, 0.46f, 0.85f);   // an unlit tick and the track, lighter than the plate (more visible 2026-11-23: the five pips read at a glance)
        public static readonly Color Plate = new Color(0.04f, 0.035f, 0.07f, 0.78f);
        public const float PulseTime = 0.6f, PulseScale = 0.3f, FlashTime = 0.35f, GlowTime = 0.4f, GlowPeak = 0.55f, GlowH = 110f;
        public const float NearShare = 0.9f, ShimmerHz = 1.2f, EaseRate = 6f;

        /// <summary>Height the strip takes above the scrap count (the scrap count sits this far below the plate's top: Top + Head).</summary>
        public const float Head = Gap + PlateH;

        /// <summary>The pulse scale t seconds after a tier came: 1.3 easing back to 1; always 1 under reduced effects.</summary>
        public static float Pulse(float t, bool reduced) => reduced || t >= PulseTime || t < 0f ? 1f : 1f + PulseScale * (1f - t / PulseTime) * (1f - t / PulseTime);

        /// <summary>The top-edge glow's alpha t seconds after a tier came: GlowPeak fading out over GlowTime; a third of it under reduced effects.</summary>
        public static float Glow(float t, bool reduced) => t < 0f || t >= GlowTime ? 0f : GlowPeak * (1f - t / GlowTime) * (reduced ? 0.35f : 1f);

        /// <summary>The new tier's tick t seconds after it came: white easing into red over FlashTime; plain red under reduced effects.</summary>
        public static Color TickFlash(float t, bool reduced) => reduced || t >= FlashTime || t < 0f ? Red : Color.Lerp(Color.white, Red, t / FlashTime);

        /// <summary>True in the last 10% of the way from this tier to the next (never at the last tier).</summary>
        public static bool NearNext(int pts, int tier)
        {
            var tiers = HlTune.CrackTiers;
            if (tier < 0 || tier >= tiers.Length) return false;
            int from = tier == 0 ? 0 : tiers[tier - 1], to = tiers[tier];
            return to > from && (pts - from) / (float)(to - from) >= NearShare;
        }

        /// <summary>The shimmer amount (0..1) at clock t: a slow 1.2 Hz swell while near the next tier; 0 otherwise and under reduced effects.</summary>
        public static float Shimmer(float t, bool near, bool reduced) => !near || reduced ? 0f : 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI * ShimmerHz);

        /// <summary>The bar's shown fill, eased toward the meter (exponential, frame-rate independent); it snaps under reduced effects.</summary>
        public static float Ease(float shown, float target, float dt, bool reduced) => reduced ? target : shown + (target - shown) * (1f - Mathf.Exp(-EaseRate * Mathf.Max(0f, dt)));

        // GDD-D153 (8), juicer 2026-11-20 (game-feel GF-1): Wipe the file shows as a crew-pink WIPED tag on the strip's left while the raid's
        // Crackdown clock runs slow (RulesProfile.CrackTimeEvery above 1). Pink: the pilot's own advantage; the meter itself stays State red.
        public const string WipedText = "WIPED";
        public const float TagW = 92f, TagH = 30f, TagGap = 6f;
        public const int TagSize = 20;
        public static readonly Color TagColour = Brand.Pink;
        /// <summary>True while the raid runs under Wipe the file: its Crackdown clock is slowed.</summary>
        public static bool Wiped(Metr0niks.Core.RulesProfile rules) => rules != null && rules.CrackTimeEvery > 1;

        // GDD-D153 (8) reworked (kr0 2026-11-20): the Plans' Heat shows as a FLAGGED tag, State red with ink letters, under the WIPED slot on the plate's left
        // while the raid started with the Crackdown already running (RulesProfile.CrackStart above 0): the State is already on you.
        public const string FlaggedText = "FLAGGED";
        public const float FlagW = 120f;
        public static readonly Color FlagColour = Red;
        /// <summary>True while the raid started under the Plans' Heat.</summary>
        public static bool Flagged(Metr0niks.Core.RulesProfile rules) => rules != null && rules.CrackStart > 0;

        /// <summary>The label: CRACKDOWN · TIER n, or CRACKDOWN · MAX at the last tier.</summary>
        public static string Label(int tier) => tier >= HlTune.CrackTiers.Length ? "CRACKDOWN · MAX" : $"CRACKDOWN · TIER {tier}";
    }

    public sealed class CrackdownMeter
    {
        readonly RectTransform root; readonly Image fill; readonly Image[] ticks; readonly Text label; readonly Image glow; readonly Image wipedTag; readonly Image flaggedTag;
        int shownTier = -1, flashTick = -1; float pulseT = 99f, clock, fillShown; object raidFor;

        public RectTransform Root => root;
        public bool Visible => root.gameObject.activeSelf;
        public int TierShown => shownTier;
        public string LabelShown => label.text;
        public float FillShown => fill.fillAmount;
        public Text LabelText => label;
        public RectTransform Bar => (RectTransform)fill.rectTransform.parent;
        public Image Backing => root.GetComponent<Image>();
        public Image EdgeGlow => glow;
        /// <summary>True while the WIPED tag shows (Wipe the file, GDD-D153 (8)).</summary>
        public bool WipedShown => wipedTag != null && wipedTag.gameObject.activeSelf;
        /// <summary>True while the FLAGGED tag shows (the Plans' Heat, GDD-D153 (8)).</summary>
        public bool FlaggedShown => flaggedTag != null && flaggedTag.gameObject.activeSelf;
        public Image FlaggedTag => flaggedTag;

        CrackdownMeter(RectTransform root, Image fill, Image[] ticks, Text label, Image glow, Image wipedTag, Image flaggedTag) { this.root = root; this.fill = fill; this.ticks = ticks; this.label = label; this.glow = glow; this.wipedTag = wipedTag; this.flaggedTag = flaggedTag; }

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
            int n = HlTune.CrackTiers.Length;
            var ticks = new Image[n];
            float tickY = -(p + CrackdownStrip.LabelH + CrackdownStrip.RowGap);
            float tickW = (inner - (n - 1) * CrackdownStrip.TickGap) / n;
            for (int i = 0; i < n; i++)
            {
                float x = -p - (n - 1 - i) * (tickW + CrackdownStrip.TickGap);
                ticks[i] = HlUi.Img(rt, "Tier" + (i + 1), null, CrackdownStrip.Dim, new Vector2(x, tickY), new Vector2(tickW, CrackdownStrip.TickH), new Vector2(1, 1));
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
            // the WIPED tag hangs off the plate's left edge at the label row: a pink chip with ink letters, off unless the raid is wiped
            var tag = HlUi.Img(rt, "Wiped", null, CrackdownStrip.TagColour, new Vector2(-CrackdownStrip.TagGap, -p), new Vector2(CrackdownStrip.TagW, CrackdownStrip.TagH), new Vector2(0, 1));
            { var r = tag.rectTransform; r.pivot = new Vector2(1, 1); r.anchoredPosition = new Vector2(-CrackdownStrip.TagGap, -p); }
            var tagText = HlUi.Label(tag.rectTransform, CrackdownStrip.WipedText, CrackdownStrip.TagSize, HlUi.Ink0, Vector2.zero, new Vector2(CrackdownStrip.TagW, CrackdownStrip.TagH), TextAnchor.MiddleCenter, true);
            if (shout != null) tagText.font = shout;
            tag.gameObject.SetActive(false);
            // the FLAGGED tag hangs under it, State red with ink letters, off unless the raid started flagged
            float flagY = -(p + CrackdownStrip.TagH + CrackdownStrip.TagGap);
            var flag = HlUi.Img(rt, "Flagged", null, CrackdownStrip.FlagColour, new Vector2(-CrackdownStrip.TagGap, flagY), new Vector2(CrackdownStrip.FlagW, CrackdownStrip.TagH), new Vector2(0, 1));
            { var r = flag.rectTransform; r.pivot = new Vector2(1, 1); r.anchoredPosition = new Vector2(-CrackdownStrip.TagGap, flagY); }
            var flagText = HlUi.Label(flag.rectTransform, CrackdownStrip.FlaggedText, CrackdownStrip.TagSize, HlUi.Ink0, Vector2.zero, new Vector2(CrackdownStrip.FlagW, CrackdownStrip.TagH), TextAnchor.MiddleCenter, true);
            if (shout != null) flagText.font = shout;
            flag.gameObject.SetActive(false);
            rt.gameObject.SetActive(false);
            return new CrackdownMeter(rt, f, ticks, lbl, edge, tag, flag);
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
            if (!ReferenceEquals(r, raidFor)) { raidFor = r; shownTier = -1; flashTick = -1; pulseT = 99f; fillShown = r.CrackdownShare; }
            bool wiped = CrackdownStrip.Wiped(r.Rules);
            if (wipedTag != null && wipedTag.gameObject.activeSelf != wiped) wipedTag.gameObject.SetActive(wiped);
            bool flagged = CrackdownStrip.Flagged(r.Rules);
            if (flaggedTag != null && flaggedTag.gameObject.activeSelf != flagged) flaggedTag.gameObject.SetActive(flagged);
            int tier = r.CrackdownTier;
            if (tier != shownTier)
            {
                if (shownTier >= 0 && tier > shownTier) { pulseT = 0f; flashTick = tier - 1; }
                shownTier = tier;
                label.text = CrackdownStrip.Label(tier);
            }
            pulseT += dt; clock += dt;
            fillShown = CrackdownStrip.Ease(fillShown, r.CrackdownShare, dt, reduced);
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
                float a = CrackdownStrip.Glow(pulseT, reduced);
                bool lit = a > 0.001f;
                if (glow.gameObject.activeSelf != lit) glow.gameObject.SetActive(lit);
                if (lit) { var c = CrackdownStrip.Red; c.a = a; glow.color = c; }
            }
        }
    }
}
