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
    public sealed class PartnerCard : MonoBehaviour
    {
        public static readonly Color Guest = PInk.Cyan, Host = PInk.Orange;
        public static Color SlotColour(int slot) => slot == 0 ? Host : Guest;      // P1 orange, P2 cyan

        // set by the game from the feed
        public string[] Names = new string[0]; public int[] Pings = new int[0];
        Image frame, armor, heat, atb, arrow; Text title, state, dist, tag; RectTransform root, canvas;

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
            var card = HlUi.Img(root, "Card", HlUi.Panel, HlUi.Paper, new Vector2(40, -460), new Vector2(470, 150), new Vector2(0, 1));
            frame = HlUi.Img(card.rectTransform, "Frame", HlUi.Border, Guest, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            frame.rectTransform.anchorMin = Vector2.zero; frame.rectTransform.anchorMax = Vector2.one; frame.rectTransform.sizeDelta = new Vector2(8, 8);
            title = HlUi.Label(card.rectTransform, "", 30, HlUi.Ink0, new Vector2(0, 56), new Vector2(440, 40), TextAnchor.MiddleLeft);
            armor = Mini(card.rectTransform, "ARM", PInk.Pink, 18); heat = Mini(card.rectTransform, "HEAT", PInk.Pink, -14); atb = Mini(card.rectTransform, "HVY", PInk.Cyan, -46);
            state = HlUi.Label(card.rectTransform, "", 24, PInk.Pink, new Vector2(150, 56), new Vector2(160, 40), TextAnchor.MiddleRight);
            arrow = HlUi.Img(root, "EdgeArrow", HlUi.Ring, Guest, Vector2.zero, new Vector2(46, 46), new Vector2(0.5f, 0.5f));
            dist = HlUi.Label(arrow.rectTransform, "", 26, Guest, new Vector2(0, -38), new Vector2(120, 34), TextAnchor.MiddleCenter, true, 2f);
            tag = HlUi.Label(root, "NETSIGHT", 34, PInk.Cyan, Vector2.zero, new Vector2(260, 44), TextAnchor.MiddleCenter, true, 3f);
            arrow.gameObject.SetActive(false); tag.gameObject.SetActive(false); card.gameObject.SetActive(false);
            card.name = "PartnerCardPanel";
        }

        Image Mini(RectTransform parent, string label, Color c, float y)
        {
            HlUi.Label(parent, label, 22, HlUi.Ink0, new Vector2(-185, y), new Vector2(80, 28), TextAnchor.MiddleLeft);
            var track = HlUi.Img(parent, label, HlUi.Panel, Color.white, new Vector2(30, y), new Vector2(320, 24), new Vector2(0.5f, 0.5f));
            var f = HlUi.Img(track.rectTransform, "Fill", HlUi.Fill, c, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one; f.rectTransform.offsetMin = new Vector2(4, 4); f.rectTransform.offsetMax = new Vector2(-4, -4);
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal;
            return f;
        }

        public void Tick(Raid r, int local, Camera cam)
        {
            int p = -1;
            for (int i = 0; i < r.Mechs.Count; i++) if (i != local) { p = i; break; }
            var cardGo = transform.Find("Card"); if (cardGo != null) cardGo.gameObject.SetActive(p >= 0);
            if (p < 0) { arrow.gameObject.SetActive(false); tag.gameObject.SetActive(false); return; }
            var m = r.Mechs[p]; var col = SlotColour(p);
            frame.color = col;
            string name = p < Names.Length && !string.IsNullOrEmpty(Names[p]) ? Names[p] : "Pilot " + (p + 1);
            int ping = p < Pings.Length ? Pings[p] : 0;
            title.text = $"P{p + 1} · {name}" + (ping > 0 ? $" · {ping} ms" : "");
            armor.fillAmount = m.MaxArmor > 0 ? m.Armor / m.MaxArmor : 0; heat.fillAmount = m.Heat / 100f; atb.fillAmount = m.Atb / RulesProfile.Default.AtbFill;
            heat.color = m.Over > 0 ? PInk.Orange : PInk.Pink;
            state.text = m.Dead ? "DOWN" : m.Over > 0 ? "OVERHEAT" : "";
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
                dist.text = Mathf.RoundToInt(Mathf.Sqrt(dx * dx + dz * dz)) + " m";
            }
            // the partner's brace: a cyan tag over their mech (the juicer may dress it)
            bool braced = m.Braced && on && !m.Dead;
            tag.gameObject.SetActive(braced);
            if (braced) tag.rectTransform.anchoredPosition = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y + 60f);
        }
    }
}
