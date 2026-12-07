using Hardlight.Sim;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime.Ui
{
    // The partner on the HUD in a networked raid: a small card (frame cyan for the guest, orange for the host; the local
    // pilot is "you") with armour, heat and ATB, the ping, an edge arrow with the distance when they are off screen, and a
    // cyan tag over their mech while they hold Netsight. View only: it reads the Raid and never changes it.
    // Co-op revive (G): while the partner is down the card swaps its bars for the price and my wallet; while I am down a banner over
    // the screen says whom I watch and what brings me back ("DOWN · WATCHING kr0 · REVIVE AT WAVE END: 44 SCRAP (HAS 31)").
    public sealed class PartnerCard : MonoBehaviour
    {
        public static Color Guest => ColorVision.Map(PInk.Cyan);   // team colours follow the colourblind setting
        public static Color Host => ColorVision.Map(PInk.Orange);
        public static Color SlotColour(int slot) => slot == 0 ? Host : Guest;      // P1 orange, P2 cyan
        /// The card's old place (GDD-D253). GDD-D272: the card never shows now (the scrap plate and comms hold the top left).
        public static readonly Vector2 At = new Vector2(HlHud.VitalsX, -30f), Size = new Vector2(300f, 150f);

        // set by the game from the feed
        public string[] Names = new string[0]; public int[] Pings = new int[0];
        Image frame, armor, heat, atb, arrow; Text title, state, dist, tag, revive, banner; RectTransform root, canvas, bars;
        long shownKey = long.MinValue, bannerKey = long.MinValue;
        string shownTitle, shownState; int shownTitleP = -1, shownPing = -1, shownDist = -1;   // the last strings shown: Text.text is set only when one changes
        /// The down banner sits low on the screen (it was at the top, over the partner card, objective panel and Convoy clock) (op 2 co-op M2).
        public const float BannerY = -330f;
        public string BannerText => banner != null && banner.gameObject.activeSelf ? banner.text : "";   // tests read what the screen says
        RectTransform cardRoot;
        public bool CardShown => cardRoot != null && cardRoot.gameObject.activeInHierarchy;   // HlHud.BusyFor keeps the boss bar off it
        public string CardLine => revive != null && revive.gameObject.activeSelf ? revive.text : "";

        public static PartnerCard Create(Transform parent)
        {
            var go = new GameObject("PartnerCard", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var c = go.AddComponent<PartnerCard>(); c.root = rt; c.canvas = (RectTransform)parent.root; c.Build();
            return c;
        }

        void Build()
        {
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, At, Size, new Vector2(0, 1)); cardRoot = card.rectTransform;
            frame = HlUi.Img(card.rectTransform, "Frame", HlUi.Border, Guest, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one; frame.rectTransform.sizeDelta = new Vector2(8, 8);
            title = HlUi.Label(card.rectTransform, "", 24, HlUi.Ink0, new Vector2(0, 52), new Vector2(Size.x - 28f, 34), TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            bars = HlUi.Node(card.rectTransform, "Bars");
            armor = Mini(bars, "ARM", PInk.Pink, 16); heat = Mini(bars, "HEAT", HudText.HeatCool, -16); atb = Mini(bars, "HVY", PInk.Cyan, -48);
            revive = HlUi.Label(card.rectTransform, "", 22, HlUi.Ink0, new Vector2(0, -16), new Vector2(Size.x - 28f, 90), TextAnchor.MiddleLeft);
            revive.gameObject.SetActive(false);
            banner = HlUi.Label(root, "", 38, PInk.Pink, new Vector2(0, BannerY), new Vector2(1700, 56), TextAnchor.MiddleCenter, true, 3f);
            banner.gameObject.SetActive(false);
            state = HlUi.Label(card.rectTransform, "", 22, PInk.Pink, new Vector2(Size.x * 0.5f - 74f, 52), new Vector2(120, 30), TextAnchor.MiddleRight);
            arrow = HlUi.Img(root, "EdgeArrow", HlUi.Ring, Guest, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f));
            dist = HlUi.Label(arrow.rectTransform, "", 26, Guest, new Vector2(0, -38), new Vector2(120, 34), TextAnchor.MiddleCenter, true, 2f);
            tag = HlUi.Label(root, "NETSIGHT", 34, PInk.Cyan, Vector2.zero, new Vector2(260, 44), TextAnchor.MiddleCenter, true, 3f);
            arrow.gameObject.SetActive(false); tag.gameObject.SetActive(false); card.gameObject.SetActive(false);
            card.name = "PartnerCardPanel";
        }

        // The down partner's price on the card, and my own down banner. The strings are rebuilt only when a number in them changes.
        void TickRevive(Raid r, int local, int p, bool partnerDown, string partnerName)
        {
            var when = ReviveText.When(r);
            int price = Revive.Price(r.Rules, r.LevelNo);
            var me = r.Mechs[local];
            if (bars.gameObject.activeSelf == partnerDown) bars.gameObject.SetActive(!partnerDown);
            if (revive.gameObject.activeSelf != partnerDown) revive.gameObject.SetActive(partnerDown);
            if (partnerDown)
            {
                long key = ((long)when * 100000 + price) * 1000000 + me.Scrap;
                if (key != shownKey) { shownKey = key; revive.text = ReviveText.Card(when, price, me.Scrap); }
            }
            int watch = Spectate.Target(r, local);
            bool down = watch != local;
            if (banner.gameObject.activeSelf != down) banner.gameObject.SetActive(down);
            if (down)
            {
                int has = r.Mechs[watch].Scrap;
                long key = (((long)when * 8 + watch) * 100000 + price) * 1000000 + has;
                if (key != bannerKey) { bannerKey = key; banner.text = ReviveText.Banner(watch == p ? partnerName : "Pilot " + (watch + 1), when, price, has, r.Truck != null); }
            }
        }

        Image Mini(RectTransform parent, string label, Color c, float y)
        {
            HlUi.Label(parent, label, 22, HlUi.Ink0, new Vector2(-Size.x * 0.5f + 48f, y), new Vector2(70, 28), TextAnchor.MiddleLeft);
            var track = HlUi.Img(parent, label, HlUi.Panel, Color.white, new Vector2(34, y), new Vector2(Size.x - 112f, 24), new Vector2(0.5f, 0.5f));
            var f = HlUi.Img(track.rectTransform, "Fill", HlUi.Fill, c, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one; f.rectTransform.offsetMin = new Vector2(4, 4); f.rectTransform.offsetMax = new Vector2(-4, -4);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal;
            return f;
        }

        public void Tick(Raid r, int local, Camera cam)
        {
            int p = -1;
            for (int i = 0; i < r.Mechs.Count; i++) if (i != local) { p = i; break; }
            if (cardRoot.gameObject.activeSelf) cardRoot.gameObject.SetActive(false);   // GDD-D272 (HUD layout A): no card; the OBJECTIVES box's REVIVE row and the arrow, tag and banner say it (its words still tick for the tests)
            if (p < 0) { arrow.gameObject.SetActive(false); tag.gameObject.SetActive(false); banner.gameObject.SetActive(false); return; }
            var m = r.Mechs[p]; var col = SlotColour(p);
            frame.color = col;
            string name = p < Names.Length && !string.IsNullOrEmpty(Names[p]) ? Names[p] : "Pilot " + (p + 1);
            int ping = p < Pings.Length ? Pings[p] : 0;
            if (p != shownTitleP || ping != shownPing || name != shownTitle)
            {
                shownTitleP = p; shownPing = ping; shownTitle = name;
                title.text = $"P{p + 1} · {name}" + (ping > 0 ? $" · {ping} ms" : "");
            }
            armor.fillAmount = m.MaxArmor > 0 ? m.Armor / m.MaxArmor : 0; heat.fillAmount = m.Heat / 100f; atb.fillAmount = m.Atb / r.Rules.AtbFill;
            heat.color = HudText.HeatColour(m.Heat / 100f, m.Over > 0);
            string st = m.Dead ? "DOWN" : m.Over > 0 ? "OVERHEAT" : "";
            if (st != shownState) { shownState = st; state.text = st; }
            TickRevive(r, local, p, m.Dead, name);
            // off screen: an edge arrow with the distance; on screen: nothing (the mech is there)
            var me = r.Mechs[local];
            var vp = cam.WorldToViewportPoint(new Vector3(m.X, m.Y + 4f, m.Z));
            bool on = vp.z > 0 && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.04f && vp.y < 0.96f;
            arrow.gameObject.SetActive(!on && !m.Dead); arrow.color = col; dist.color = col;
            var size = canvas.rect.size;
            if (!on)
            {
                var d = new Vector2(vp.x - 0.5f, vp.y - 0.5f); if (vp.z < 0) d = -d;
                if (d.sqrMagnitude < 1e-4f) d = Vector2.up;
                d.Normalize();
                float k = Mathf.Min(0.44f * size.x / Mathf.Max(0.01f, Mathf.Abs(d.x)), 0.40f * size.y / Mathf.Max(0.01f, Mathf.Abs(d.y)));
                arrow.rectTransform.anchoredPosition = d * k;
                float dx = m.X - me.X, dz = m.Z - me.Z;
                int metres = Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dz * dz));
                if (metres != shownDist) { shownDist = metres; dist.text = metres + " m"; }
            }
            // the partner's brace: a cyan tag over their mech (the juicer may dress it)
            bool braced = m.InNet && on && !m.Dead;   // GDD-D267: no brace; the tag says the partner is in Netsight (weapons off)
            tag.gameObject.SetActive(braced);
            if (braced) tag.rectTransform.anchoredPosition = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y + 60f);
        }
    }
}
