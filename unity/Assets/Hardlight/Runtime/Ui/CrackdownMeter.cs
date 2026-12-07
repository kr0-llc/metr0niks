using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D234: Crackdown is called Alert Level on every screen and counts in levels ("ALERT LEVEL n"); the code keeps the Crackdown names
    // (a later rename slice, design/proposals.md). The HUD view is AlertLevelPanel (the RoR2-style panel); this class keeps the column's
    // constants (W, Top, Head, Pad: the scrap count, HudKeepOut, PodWatch and MissionHud follow them), the State's colours, the words the
    // city map and the safehouse read (Label, CampaignLine) and the beat curves (Pulse, Glow, TickFlash, Shimmer, Ease, DropPulse) the
    // juicer's AlertLevelBeat drives. History: GDD-D137 strip (kr0 web feedback c60ded21), GDD-D158 no top level, GF-2 the x2 tag, GF-5
    // the drop pulse; the old 8-pip CrackdownMeter view is gone (2026-11-30).
    public static class CrackdownStrip
    {
        public const float W = 400f, Gap = 10f,   // GDD-D272: 400 wide, the head of the top-right column (the OBJECTIVES box under it, the same width)
            Pad = 10f, LabelH = 38f, RowGap = 6f;   // canvas units; the plate sits Gap above the scrap count, right-aligned with it
        public const float TickH = 26f, TickGap = 6f, BarH = 20f, Top = 30f;       // the pips are eight chunky blocks across the plate; Top is the plate's top from the canvas top
        /// <summary>The content's height (the Alert Level panel: number and timer row, striped bar, name strip); the plate adds Pad above and below.</summary>
        public const float H = AlertLevelPanel.TopH + AlertLevelPanel.Gap + AlertLevelPanel.BarH + AlertLevelPanel.Gap + AlertLevelPanel.NamesH;
        public const float PlateH = H + 2f * Pad;
        public const int LabelSize = 32;
        public static readonly Color Red = Hardlight.Runtime.Feel.HlPalette.GovRed;
        public static readonly Color Hot = new Color(1f, 0.62f, 0.6f, 1f);          // the shimmer's light red
        public static readonly Color Dim = new Color(0.38f, 0.34f, 0.46f, 0.85f);   // an unlit tick and the track, lighter than the plate (more visible 2026-11-23: the pips read at a glance)
        public static readonly Color Plate = new Color(0x1d / 255f, 0x21 / 255f, 0x26 / 255f, 0.92f);   // GDD-D234: the FLAT gunmetal (1d2126), the scrap plate too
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

        /// <summary>The op meter's line (city map, safehouse): ALERT LEVEL n (GDD-D234).</summary>
        public static string CampaignLine(int pts) => Label(HlTune.CrackTierOf(pts));

        /// <summary>The label: ALERT LEVEL n (GDD-D234; GDD-D158: no top level).</summary>
        public static string Label(int tier) => AlertWords.Label(tier);
        /// <summary>GF-2 (crackdown build, S4): the clock counts double (Raid.CrackdownLate: after Liberation's wave 4, from an Uplink raid's third
        /// splice), and the plate says so with a small tag left of it. One silent pulse at the switch (no glow, no siren).</summary>
        public static string LateTag => LateWords;
        const string LateWords = "x2";
        public const int LateSize = 30;
        public const float LateW = 52f, LateGap = 8f;   // the old tag's box left of the plate; the tag now sits inside the panel (GDD-D234), kept as the objective strip's margin
        public static bool LateShown(Raid r) => r != null && r.State == RaidState.Playing && r.CrackdownLate;

        /// <summary>The strip's tier ticks: 8, all lit past tier 8 (GDD-D158 has no top; the label carries the number).</summary>
        public const int TickCount = 8;
    }
}
