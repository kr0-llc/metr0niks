using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.Ui
{
    // GDD-D137 Crackdown on the HUD: a quiet strip right under the scrap count, top right. The word CRACKDOWN in the State's red, five tier
    // ticks that fill as the tiers come, and a thin red bar of the meter under them. It never blinks; a new tier gives one short pulse (none
    // under reduced effects). It is a child of the scrap count, so the Netsight map hides it with the scrap. View only: reads the raid.
    public static class CrackdownStrip
    {
        public const float W = 240f, H = 34f, Gap = 4f;                // canvas units; it hangs Gap under the scrap count, the same width
        public const float TickW = 18f, TickH = 10f, TickGap = 5f, BarH = 5f;
        public static readonly Color Red = Hardlight.Runtime.Feel.HlPalette.GovRed;
        public static readonly Color Dim = new Color(0.08f, 0.07f, 0.12f, 0.45f);
        public const float PulseTime = 0.6f;

        /// <summary>Total height the strip takes under the scrap count (the pod arrows keep out of it).</summary>
        public const float Foot = Gap + H;

        /// <summary>The pulse scale t seconds after a tier came: 1.15 easing back to 1; always 1 under reduced effects.</summary>
        public static float Pulse(float t, bool reduced) => reduced || t >= PulseTime || t < 0f ? 1f : 1f + 0.15f * (1f - t / PulseTime) * (1f - t / PulseTime);

        /// <summary>The label: CRACKDOWN, or CRACKDOWN MAX at the last tier.</summary>
        public static string Label(int tier) => tier >= HlTune.CrackTiers.Length ? "CRACKDOWN MAX" : "CRACKDOWN";
    }

    public sealed class CrackdownMeter
    {
        readonly RectTransform root; readonly Image fill; readonly Image[] ticks; readonly Text label;
        int shownTier = -1; float pulseT = 99f; object raidFor;

        public RectTransform Root => root;
        public bool Visible => root.gameObject.activeSelf;
        public int TierShown => shownTier;
        public string LabelShown => label.text;
        public float FillShown => fill.fillAmount;

        CrackdownMeter(RectTransform root, Image fill, Image[] ticks, Text label) { this.root = root; this.fill = fill; this.ticks = ticks; this.label = label; }

        /// <summary>Builds the strip under the scrap count (scrapRoot: top-right anchored, scrapH tall).</summary>
        public static CrackdownMeter Build(RectTransform scrapRoot, float scrapH, Font shout)
        {
            var bg = HlUi.Img(scrapRoot, "Crackdown", null, new Color(0, 0, 0, 0), new Vector2(0, -scrapH - CrackdownStrip.Gap), new Vector2(CrackdownStrip.W, CrackdownStrip.H), new Vector2(1, 1));
            var rt = bg.rectTransform;
            var lbl = HlUi.Label(rt, "CRACKDOWN", 20, CrackdownStrip.Red, Vector2.zero, new Vector2(150, 22), TextAnchor.MiddleLeft, true, 1.5f);
            if (shout != null) lbl.font = shout;
            { var r = lbl.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(4, -2); }
            int n = HlTune.CrackTiers.Length;
            var ticks = new Image[n];
            for (int i = 0; i < n; i++)
            {
                float x = -(n - 1 - i) * (CrackdownStrip.TickW + CrackdownStrip.TickGap);
                ticks[i] = HlUi.Img(rt, "Tier" + (i + 1), null, CrackdownStrip.Dim, new Vector2(x, -7), new Vector2(CrackdownStrip.TickW, CrackdownStrip.TickH), new Vector2(1, 1));
            }
            var track = HlUi.Img(rt, "Track", null, CrackdownStrip.Dim, new Vector2(0, 2), new Vector2(CrackdownStrip.W, CrackdownStrip.BarH), new Vector2(1, 0));
            var f = HlUi.Img(track.rectTransform, "Fill", null, CrackdownStrip.Red, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            { var r = f.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero; }
            f.sprite = HlUi.Fill; f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 0f;
            rt.gameObject.SetActive(false);
            return new CrackdownMeter(rt, f, ticks, lbl);
        }

        /// <summary>Once a frame: shown while a raid is playing with Crackdown on.</summary>
        public void Tick(Raid r, float dt, bool reduced)
        {
            bool on = r != null && HlTune.CrackdownOn && r.State == RaidState.Playing;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) return;
            if (!ReferenceEquals(r, raidFor)) { raidFor = r; shownTier = -1; pulseT = 99f; }
            int tier = r.CrackdownTier;
            if (tier != shownTier)
            {
                if (shownTier >= 0 && tier > shownTier) pulseT = 0f;
                shownTier = tier;
                for (int i = 0; i < ticks.Length; i++) ticks[i].color = i < tier ? CrackdownStrip.Red : CrackdownStrip.Dim;
                label.text = CrackdownStrip.Label(tier);
            }
            fill.fillAmount = r.CrackdownShare;
            pulseT += dt;
            float s = CrackdownStrip.Pulse(pulseT, reduced);
            root.localScale = new Vector3(s, s, 1f);
        }
    }
}
