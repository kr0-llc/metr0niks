using System;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    /// <summary>GDD-D233 (4), kr0 2026-11-30 ("the slay the spire approach"): the vow icons, drawn in code like HlUi's gear and arrow, white
    /// on clear and tinted by the Image. One glyph per key in Vows.Icons; an unknown key gets a plain dot.</summary>
    public static class VowGlyphs
    {
        const int Px = 64;
        static readonly System.Collections.Generic.Dictionary<string, Sprite> cache = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// The glyph's tint on its dark ink chip: heat sodium, armour cyan, dash pink, charge yellow, drones violet, scrap bone, overclock pink.
        public static Color Tint(string key) => key switch
        {
            "heat" => PInk.Hex("ffb347"),
            "armour" => PInk.Hex("38e1ff"),
            "dash" => PInk.Hex("ff4f9a"),
            "charge" => PInk.Hex("ffe14d"),
            "drones" => PInk.Hex("c58bff"),
            "scrap" => PInk.Hex("e8e0cc"),
            "overclock" => PInk.Hex("ff4f9a"),
            _ => PInk.Hex("e8e0cc"),
        };

        public static Sprite Get(string key)
        {
            key ??= "";
            if (cache.TryGetValue(key, out var s) && s != null) return s;   // a destroyed sprite (a test's asset unload) is remade
            s = Make(key, Shape(key));
            cache[key] = s; return s;
        }

        /// The glyph's coverage at (x, y) in 0..1 (y up): 1 inside, 0 outside.
        public static Func<float, float, bool> Shape(string key) => key switch
        {
            "armour" => Shield,
            "heat" => Flame,
            "dash" => Chevrons,
            "charge" => Bolt,
            "drones" => Drone,
            "scrap" => Gear,
            "overclock" => Gauge,
            _ => (x, y) => Len(x - 0.5f, y - 0.5f) < 0.2f,
        };

        static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        static float Seg(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / (dx * dx + dy * dy));
            return Len(px - ax - t * dx, py - ay - t * dy);
        }
        static bool Poly(float x, float y, float[] p)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                if ((p[i + 1] > y) != (p[j + 1] > y) && x < (p[j] - p[i]) * (y - p[i + 1]) / (p[j + 1] - p[i + 1]) + p[i]) inside = !inside;
            return inside;
        }

        // a heater shield: straight shoulders, sides tapering to a point; a notch down the middle reads as a plate seam
        static bool Shield(float x, float y)
        {
            if (y > 0.9f || y < 0.06f) return false;
            float hw = y >= 0.5f ? 0.38f : 0.38f * Mathf.Pow((y - 0.06f) / 0.44f, 0.7f);
            float dx = Mathf.Abs(x - 0.5f);
            return dx < hw && !(dx < 0.035f && y > 0.24f && y < 0.8f);
        }
        // a flame: a round base and a swaying tongue
        static bool Flame(float x, float y)
        {
            if (Len(x - 0.5f, y - 0.32f) < 0.25f) return true;
            if (y < 0.32f || y > 0.94f) return false;
            float k = (y - 0.32f) / 0.62f, hw = 0.25f * Mathf.Pow(1f - k, 1.3f);
            return Mathf.Abs(x - 0.5f - 0.08f * Mathf.Sin(k * 3.2f)) < hw;
        }
        // two forward chevrons: >>
        static bool Chevrons(float x, float y)
        {
            float d = Mathf.Abs(y - 0.5f); if (d > 0.34f) return false;
            foreach (float cx in new[] { 0.1f, 0.42f }) if (Mathf.Abs(x - (cx + 0.34f - d * 0.85f)) < 0.085f) return true;
            return false;
        }
        static readonly float[] BoltPts = { 0.6f, 0.96f, 0.2f, 0.44f, 0.47f, 0.44f, 0.36f, 0.04f, 0.8f, 0.58f, 0.53f, 0.58f };
        static bool Bolt(float x, float y) => Poly(x, y, BoltPts);
        // a quad drone from above: a body, four arms, four rotor rings
        static bool Drone(float x, float y)
        {
            float dx = x - 0.5f, dy = y - 0.5f;
            if (Len(dx, dy) < 0.12f) return true;
            for (int i = 0; i < 4; i++)
            {
                float rx = (i & 1) == 0 ? -0.27f : 0.27f, ry = (i & 2) == 0 ? -0.27f : 0.27f;
                if (Seg(dx, dy, 0, 0, rx, ry) < 0.045f) return true;
                float r = Len(dx - rx, dy - ry); if (r < 0.16f && r > 0.09f) return true;
            }
            return false;
        }
        // the scrap cog (HlUi.Gear's shape)
        static bool Gear(float x, float y)
        {
            float dx = x - 0.5f, dy = y - 0.5f, r = Len(dx, dy), a = Mathf.Atan2(dy, dx);
            return r < (Mathf.Cos(a * 8f) > 0.2f ? 0.48f : 0.38f) && r > 0.15f;
        }
        // a rev gauge: an open arc across the top, a needle pinned to the right, a hub
        static bool Gauge(float x, float y)
        {
            float dx = x - 0.5f, dy = y - 0.42f, r = Len(dx, dy), a = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (r > 0.33f && r < 0.45f && a > -30f && a < 210f) return true;
            if (r < 0.09f) return true;
            return Seg(dx, dy, 0, 0, 0.28f, 0.2f) < 0.05f;
        }

        static Sprite Make(string name, Func<float, float, bool> inside)
        {
            const int S = 3;   // 3 x 3 supersampling: soft ink edges
            var px = new Color32[Px * Px];
            for (int j = 0; j < Px; j++)
                for (int i = 0; i < Px; i++)
                {
                    int hit = 0;
                    for (int sj = 0; sj < S; sj++) for (int si = 0; si < S; si++) if (inside((i + (si + 0.5f) / S) / Px, (j + (sj + 0.5f) / S) / Px)) hit++;
                    px[j * Px + i] = new Color32(255, 255, 255, (byte)(255 * hit / (S * S)));
                }
            var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { name = "vow-" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, Px, Px), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }

    /// <summary>GDD-D233 (4): a vow card's face, read like a relic: the name and its kind tag, the lore line quieter in italics, then one row per
    /// stat, an icon on a dark ink chip and the plain numbers. Wide: the Chapel's 700 x 100 card (lore left, stats right). Tall: the
    /// Collection's 300 x 290 card (the card's own name and kind stay; lore, then the stat rows under it). Views only.</summary>
    public sealed class VowCardFace
    {
        public const int MaxStats = 2;
        public const int LoreSize = 20, StatSize = 20, StatMinSize = 16, NameSize = 26, StatBoxH = 48;
        public static readonly Color LoreInk = PInk.Hex("5a4d72");   // the route line's muted violet, a touch darker for a paper card
        static readonly Color TagBuff = PInk.Hex("0b93a8"), TagPrice = PInk.Hex("d6334f"), TagMix = PInk.Hex("a86500");

        public RectTransform Root { get; private set; }
        public Text Name { get; private set; }   // null on the Tall face (the Collection card has its own)
        public Text Lore { get; private set; }
        public readonly Image[] Chips = new Image[MaxStats];
        public readonly Image[] Icons = new Image[MaxStats];
        public readonly Text[] Stats = new Text[MaxStats];
        /// The icon key each row shows now (tests).
        public readonly string[] IconKeys = new string[MaxStats];
        readonly bool wide, card;
        Image rule; int rows; bool collapsed;
        /// <summary>77e888aa (kr0 2026-12-02): collapsed, the Wide card shows only its name and kind, centred; the lore and the stat rows open on hover. Off by default (the Collection's card is always open).</summary>
        public bool Collapsed { get => collapsed; set { if (collapsed == value) return; collapsed = value; Apply(); } }
        void Apply()
        {
            if (Root == null) return;
            if (Lore != null) Lore.gameObject.SetActive(!collapsed);
            if (rule != null) rule.gameObject.SetActive(!collapsed);
            for (int i = 0; i < MaxStats; i++) { bool on = !collapsed && i < rows; Chips[i].gameObject.SetActive(on); Stats[i].gameObject.SetActive(on); }
            if (wide && Name != null)
            {
                Name.rectTransform.anchoredPosition = collapsed ? Vector2.zero : new Vector2(-160, 27);
                Name.rectTransform.sizeDelta = collapsed ? new Vector2(640, 32) : new Vector2(360, 32);
                Name.alignment = collapsed ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            }
        }

        public static string Tag(VowKind k) => k == VowKind.Buff ? "BUFF" : k == VowKind.Price ? "PRICE" : "MIX";
        public static Color TagColour(VowKind k) => k == VowKind.Buff ? TagBuff : k == VowKind.Price ? TagPrice : TagMix;
        /// The name line: "GLASS   MIX", the tag in its colour.
        public static string NameLine(VowDef v) => $"{v.Name.ToUpperInvariant()}   <size={NameSize - 8}><color=#{ColorUtility.ToHtmlStringRGB(TagColour(v.Kind))}>{Tag(v.Kind)}</color></size>";

        VowCardFace(bool wide, bool card = false) { this.wide = wide; this.card = card; }

        /// <summary>kr0 report 77e888aa (2026-12-07, "keep it simple like slay the spire"): the Chapel's face on a tall stop card (CardW x CardH,
        /// the emblem above it): the name and kind centred, the lore under it, then the stat rows. Always open (QA 2026-12-02).</summary>
        public static VowCardFace Card(RectTransform card, float w, float h)
        {
            var f = new VowCardFace(false, true);
            f.Root = HlUi.Node(card, "VowFace");
            f.Name = HlUi.Label(f.Root, "", NameSize, HlUi.Ink0, new Vector2(0, CardNameY), new Vector2(w - 30, 44), TextAnchor.MiddleCenter, true);
            f.Lore = HlUi.Label(f.Root, "", LoreSize, LoreInk, new Vector2(0, CardLoreY), new Vector2(w - 36, CardLoreH), TextAnchor.UpperCenter);
            f.Lore.fontStyle = FontStyle.Italic; f.Lore.lineSpacing = 0.92f;
            for (int i = 0; i < MaxStats; i++) f.Row(i, new Vector2(-w / 2 + 14, 0), w - 72f);
            return f;
        }
        /// The tall card's rows, from its centre: the name under the emblem, the lore, then the stat rows (CardRowY0, CardRowStep apart).
        public const float CardNameY = 50f, CardLoreY = -26f, CardLoreH = 96f, CardRowY0 = -100f, CardRowStep = 48f;

        /// The Chapel's face on a 700 x 100 card: name and lore in the left column, the stat rows in the right, a thin rule between.
        public static VowCardFace Wide(RectTransform card)
        {
            var f = new VowCardFace(true);
            f.Root = HlUi.Node(card, "VowFace");
            f.Name = HlUi.Label(f.Root, "", NameSize, HlUi.Ink0, new Vector2(-160, 27), new Vector2(360, 32), TextAnchor.MiddleLeft, true);
            f.Lore = HlUi.Label(f.Root, "", LoreSize, LoreInk, new Vector2(-160, -17), new Vector2(360, 58), TextAnchor.UpperLeft);
            f.Lore.fontStyle = FontStyle.Italic; f.Lore.lineSpacing = 0.92f;
            f.rule = HlUi.Img(f.Root, "Rule", null, new Color(HlUi.Ink0.r, HlUi.Ink0.g, HlUi.Ink0.b, 0.25f), new Vector2(31, 0), new Vector2(2, 80), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < MaxStats; i++) f.Row(i, new Vector2(42, 0), 258f);
            return f;
        }

        /// The Collection's face on a 300 x 290 card, under its own name and kind: lore, then the stat rows.
        public static VowCardFace Tall(RectTransform card, float w)
        {
            var f = new VowCardFace(false);
            f.Root = HlUi.Node(card, "VowFace");
            f.Lore = HlUi.Label(f.Root, "", LoreSize, LoreInk, new Vector2(0, 8), new Vector2(w - 34, 96), TextAnchor.UpperCenter);
            f.Lore.fontStyle = FontStyle.Italic; f.Lore.lineSpacing = 0.92f;
            for (int i = 0; i < MaxStats; i++) f.Row(i, new Vector2(-w / 2 + 20, 0), w - 78f);
            return f;
        }

        void Row(int i, Vector2 at, float textW)
        {
            Chips[i] = HlUi.Img(Root, "Chip " + i, HlUi.Panel, HlUi.Dark, at + new Vector2(18, 0), new Vector2(36, 36), new Vector2(0.5f, 0.5f));
            Icons[i] = HlUi.Img(Chips[i].rectTransform, "Icon", null, Color.white, Vector2.zero, new Vector2(26, 26), new Vector2(0.5f, 0.5f));
            Icons[i].preserveAspect = true;
            Stats[i] = HlUi.Label(Root, "", StatSize, HlUi.Ink0, at + new Vector2(44 + textW / 2, 0), new Vector2(textW, StatBoxH), TextAnchor.MiddleLeft);   // two 18 pt lines need 45 px
            Stats[i].lineSpacing = 0.9f;
            Stats[i].resizeTextForBestFit = true; Stats[i].resizeTextMinSize = StatMinSize; Stats[i].resizeTextMaxSize = StatSize;   // a long row shrinks to fit, never past two lines
        }

        /// The row's centre height for row i of n: Wide rows stack in the right column; Tall rows sit under the lore.
        public float RowY(int i, int n) => card ? CardRowY0 - CardRowStep * i : wide ? (n <= 1 ? 0f : 22f - 44f * i) : -62f - 50f * i;

        public void SetActive(bool on) { if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on); }

        /// Shows vow v: name (Wide only), lore and up to MaxStats rows. A vow with no lore (a cut one) shows its Text as the lore line.
        public void Show(VowDef v)
        {
            SetActive(true);
            if (Name != null) Name.text = NameLine(v);
            Lore.text = string.IsNullOrEmpty(v.Lore) ? v.Text : v.Lore;
            int n = Mathf.Min(MaxStats, v.Stats != null ? v.Stats.Length : 0);
            for (int i = 0; i < MaxStats; i++)
            {
                bool on = i < n;
                Chips[i].gameObject.SetActive(on); Stats[i].gameObject.SetActive(on);
                IconKeys[i] = on ? v.Stats[i].Icon : null;
                if (!on) continue;
                Icons[i].sprite = VowGlyphs.Get(v.Stats[i].Icon); Icons[i].color = VowGlyphs.Tint(v.Stats[i].Icon);
                Stats[i].text = v.Stats[i].Text;
                float y = RowY(i, n);
                var c = Chips[i].rectTransform; c.anchoredPosition = new Vector2(c.anchoredPosition.x, y);
                var s = Stats[i].rectTransform; s.anchoredPosition = new Vector2(s.anchoredPosition.x, y);
            }
            rows = n; Apply();
        }
    }
}
