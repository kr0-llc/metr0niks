using System.Collections.Generic;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // The active-effects row under the vitals (GDD-D107, kr0 2026-11-13: "show active effects with the vitals"). One chip per entry of
    // Raid.Effects: the effect's name, its seconds left, a draining bar and a tiny line saying what it does. Generic: a new MechEffect adds a
    // case to the three lookups below and nothing else. Views only; reads Raid.Effects each frame into one reused list.
    public static class EffectChips
    {
        public const int LineSize = 22;                                      // the what-it-does line: the 22 px floor at 1080 (release pass 2026-11-18)
        public const int Capacity = 2;                                       // chips that fit above the comms card; raise it only with CommsCard.At
        public const float X = 40f, Top = -196f, Width = 470f, Height = 52f, Gap = 2f;   // canvas units, top-left anchor: the top-left column under the co-op partner card (to -180; GDD-D253 moved the bars bottom left)

        /// The chip's rectangle in canvas units (origin top left, y up, so Top is negative).
        public static Rect RectOf(int slot) => new Rect(X, Top - slot * (Height + Gap) - Height, Width, Height);

        public static string Label(MechEffect k) { switch (k) { case MechEffect.Overclock: return "OVERCLOCK"; default: return k.ToString().ToUpperInvariant(); } }
        public static Color Colour(MechEffect k) { switch (k) { case MechEffect.Overclock: return PInk.Pink; default: return PInk.Cyan; } }

        /// What the effect does, in one tiny line, from the rules in force (so a tuned value stays true).
        public static string Line(MechEffect k, RulesProfile r)
        {
            switch (k)
            {
                case MechEffect.Overclock: return "+" + Mathf.RoundToInt((r.OverclockMul - 1f) * 100f) + "% FIRE, +" + Mathf.RoundToInt((r.OverclockDmg - 1f) * 100f) + "% DMG, NO HEAT · OVERHEATS AT END";
                default: return "";
            }
        }

        // "12.4s" by tenth, built on demand and kept, so the per-frame text never allocates once seen
        static readonly string[] tenths = new string[1200];
        public static string Seconds(float left)
        {
            int t = Mathf.Clamp(Mathf.CeilToInt(left * 10f), 0, tenths.Length - 1);
            return tenths[t] ??= (t / 10) + "." + (t % 10) + "s";
        }

        /// The bar's share 0..1 left (Left / Total).
        public static float Share(in ActiveEffect e) => e.Total <= 0f ? 0f : Mathf.Clamp01(e.Left / e.Total);

        /// The last seconds blink the chip's bar (a steady bar with reduced effects).
        public const float WarnSeconds = 3f;
        public static float Blink(float left, float time, bool reduced) => reduced || left > WarnSeconds ? 1f : 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(time * 14f));
    }

    public sealed class EffectsRow
    {
        sealed class Chip
        {
            public RectTransform Root; public Image Bar; public Text Name, Time, Line;
            public int Tenths = -1; public MechEffect Kind = (MechEffect)255;
        }

        readonly Chip[] chips = new Chip[EffectChips.Capacity];
        readonly List<ActiveEffect> list = new List<ActiveEffect>(EffectChips.Capacity + 2);
        RulesProfile linesFor; readonly string[] lines = new string[8];
        public int Shown { get; private set; }

        public static EffectsRow Create(Transform parent)
        {
            var row = new EffectsRow();
            for (int i = 0; i < row.chips.Length; i++) row.chips[i] = row.Build(parent, i);
            return row;
        }

        Chip Build(Transform parent, int slot)
        {
            var r = EffectChips.RectOf(slot);
            var c = new Chip();
            var bg = HlUi.Img(parent, "Effect" + (slot + 1), HlUi.Panel, HlUi.Paper, new Vector2(r.x, r.yMax), r.size, new Vector2(0, 1));
            c.Root = bg.rectTransform;
            // release pass 2026-11-18 (playtester run 2, finding 12: the title sat on its own fill bar): name and seconds on the top row, the
            // what-it-does line under them, the draining bar along the chip's foot, nothing on top of anything
            c.Name = HlUi.Label(c.Root, "", 24, PInk.Pink, new Vector2(10, -4), new Vector2(250, NameH), TextAnchor.MiddleLeft, true);
            c.Name.rectTransform.anchorMin = c.Name.rectTransform.anchorMax = new Vector2(0, 1); c.Name.rectTransform.pivot = new Vector2(0, 1);
            c.Name.rectTransform.anchoredPosition = new Vector2(14, -1);
            c.Time = HlUi.Label(c.Root, "", 24, PInk.Ink0, Vector2.zero, new Vector2(150, NameH), TextAnchor.MiddleRight);
            c.Time.rectTransform.anchorMin = c.Time.rectTransform.anchorMax = new Vector2(1, 1); c.Time.rectTransform.pivot = new Vector2(1, 1);
            c.Time.rectTransform.anchoredPosition = new Vector2(-14, -1);
            var track = HlUi.Img(c.Root, "Track", null, new Color(0.08f, 0.07f, 0.12f, 0.28f), new Vector2(14, -(EffectChips.Height - BarH - 1f)), new Vector2(r.width - 28f, BarH), new Vector2(0, 1));
            c.Bar = HlUi.Img(track.rectTransform, "Fill", HlUi.Fill, PInk.Pink, Vector2.zero, Vector2.zero, Vector2.zero);
            var f = c.Bar.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero;
            c.Bar.type = Image.Type.Filled; c.Bar.fillMethod = Image.FillMethod.Horizontal;
            c.Line = HlUi.Label(c.Root, "", EffectChips.LineSize, HlUi.Dark, Vector2.zero, new Vector2(r.width - 28f, LineH), TextAnchor.MiddleLeft);   // release pass: 22 px at 1080, was 17
            c.Line.rectTransform.anchorMin = c.Line.rectTransform.anchorMax = new Vector2(0, 1); c.Line.rectTransform.pivot = new Vector2(0, 1);
            c.Line.rectTransform.anchoredPosition = new Vector2(14, -1f - NameH);
            c.Line.horizontalOverflow = HorizontalWrapMode.Overflow; c.Line.verticalOverflow = VerticalWrapMode.Overflow;
            c.Root.gameObject.SetActive(false);
            return c;
        }

        /// Reads the mech's effects and shows one chip each (hidden when empty). No garbage after the first sight of each tenth.
        public void Tick(Raid raid, Mech m, float time, bool reduced)
        {
            int n = raid.Effects(m, list);
            if (raid.Rules != linesFor) { linesFor = raid.Rules; System.Array.Clear(lines, 0, lines.Length); }
            if (n > chips.Length) n = chips.Length;
            for (int i = 0; i < chips.Length; i++)
            {
                var c = chips[i];
                bool on = i < n;
                if (c.Root.gameObject.activeSelf != on) c.Root.gameObject.SetActive(on);
                if (!on) continue;
                var e = list[i];
                if (c.Kind != e.Kind)
                {
                    c.Kind = e.Kind;
                    int k = (int)e.Kind; if (k >= lines.Length) k = 0;
                    c.Name.text = EffectChips.Label(e.Kind);
                    c.Line.text = lines[k] ??= EffectChips.Line(e.Kind, raid.Rules);
                    c.Name.color = EffectChips.Colour(e.Kind);
                }
                c.Bar.fillAmount = EffectChips.Share(e);
                var col = EffectChips.Colour(e.Kind); col.a = EffectChips.Blink(e.Left, time, reduced);
                c.Bar.color = col;
                int tenths = Mathf.CeilToInt(e.Left * 10f);
                if (tenths != c.Tenths) { c.Tenths = tenths; c.Time.text = EffectChips.Seconds(e.Left); }
            }
            Shown = n;
        }

        public const float NameH = 24f, LineH = 22f, BarH = 4f;   // rows inside the 52 px chip: 1 + 24 + 22, then the bar at the foot

        // read by the tests
        public RectTransform ChipNameRect(int i) => chips[i].Name.rectTransform;
        public RectTransform ChipBar(int i) => (RectTransform)chips[i].Bar.rectTransform.parent;
        public RectTransform ChipLineRect(int i) => chips[i].Line.rectTransform;
        public int ChipLineSize(int i) => chips[i].Line.fontSize;
        public bool ChipActive(int i) => chips[i].Root.gameObject.activeSelf;
        public string ChipTime(int i) => chips[i].Time.text;
        public string ChipName(int i) => chips[i].Name.text;
        public string ChipLine(int i) => chips[i].Line.text;
        public float ChipFill(int i) => chips[i].Bar.fillAmount;
    }
}
