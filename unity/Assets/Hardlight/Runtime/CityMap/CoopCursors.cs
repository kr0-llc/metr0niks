using System;
using Hardlight.Netplay;
using Hardlight.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime.CityMap
{
    // The partners' cursors on the shared city map (GDD-D232: "both players see their cursors", the Slay the Spire way; TDD-D56). Each partner's
    // last pointer (NetPeer.Cursors, 10 a second) is drawn where it points on this machine: a planet or ground point through this machine's own
    // map camera, a card point at the same place on the 1920 x 1080 reference canvas. An arrow in the pilot's colour (pilot 1 pink, pilot 2
    // cyan) with the pilot's name under it; it glides to each new point so 10 updates a second read as a moving hand. A view: it reads the
    // net layer and the map, never sends or changes anything. The local pilot's pointer is the system cursor.
    public sealed class CoopCursors : MonoBehaviour
    {
        public const float ArrowSize = 34f, Glide = 22f;
        public static readonly Color[] SlotColours = { NetsightMesh.Pink, PartnerCard.Guest, NetsightMesh.Amber, NetsightMesh.Blue };

        sealed class Hand { public RectTransform Rt; public Image Arrow; public Text Name; public Vector2 At; public bool Placed; }

        CityMapScreen screen; Func<NetPeer> peerOf;
        RectTransform root;
        readonly Hand[] hands = new Hand[NetPeer.CursorSlots];

        /// Built over the map's cards (last sibling of its canvas root).
        public static CoopCursors Attach(CityMapScreen s, RectTransform canvasRoot, Func<NetPeer> peer)
        {
            var go = new GameObject("CoopCursors", typeof(RectTransform)); go.transform.SetParent(canvasRoot, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = Vector2.zero;
            var c = go.AddComponent<CoopCursors>(); c.screen = s; c.peerOf = peer; c.root = rt; c.Build();
            return c;
        }

        void Build()
        {
            for (int i = 0; i < hands.Length; i++)
            {
                var h = new Hand { Rt = HlUi.Node(root, "Hand" + i) };
                h.Rt.anchorMin = h.Rt.anchorMax = h.Rt.pivot = new Vector2(0.5f, 0.5f); h.Rt.sizeDelta = Vector2.zero;
                h.Arrow = HlUi.Img(h.Rt, "Arrow", ArrowSprite, SlotColours[i], new Vector2(ArrowSize * 0.5f, -ArrowSize * 0.5f), new Vector2(ArrowSize, ArrowSize), new Vector2(0.5f, 0.5f));
                h.Arrow.raycastTarget = false;
                h.Name = HlUi.Label(h.Rt, "", 20, SlotColours[i], new Vector2(ArrowSize + 70f, -ArrowSize - 4f), new Vector2(200f, 28f), TextAnchor.MiddleLeft, true, 2f);
                h.Name.raycastTarget = false;
                h.Rt.gameObject.SetActive(false);
                hands[i] = h;
            }
        }

        /// Slot's hand shows (tests).
        public bool Shown(int slot) => slot >= 0 && slot < hands.Length && hands[slot].Rt.gameObject.activeSelf;
        /// Slot's hand on the canvas (centre 0, 0; tests).
        public Vector2 HandAt(int slot) => hands[slot].Rt.anchoredPosition;
        public string NameOf(int slot) => hands[slot].Name.text;

        void LateUpdate() => Tick(Time.unscaledDeltaTime);

        /// One frame: each live partner's hand moves toward where its pointer is on this machine (dt 0 or less snaps it there).
        public void Tick(float dt)
        {
            var peer = peerOf != null ? peerOf() : null;
            if (root.GetSiblingIndex() != root.parent.childCount - 1) root.SetAsLastSibling();   // over every card and label
            for (int s = 0; s < hands.Length; s++)
            {
                var h = hands[s];
                Vector2 target = default;
                bool on = peer != null && peer.CursorLive(s) && screen.CursorPoint(peer.Cursors[s], out target);
                if (!on) { if (h.Rt.gameObject.activeSelf) h.Rt.gameObject.SetActive(false); h.Placed = false; continue; }
                if (!h.Rt.gameObject.activeSelf) h.Rt.gameObject.SetActive(true);
                h.At = !h.Placed || dt <= 0f ? target : Vector2.Lerp(h.At, target, 1f - Mathf.Exp(-Glide * dt));
                h.Placed = true; h.Rt.anchoredPosition = h.At;
                string name = s < peer.Pilots.Count && !string.IsNullOrEmpty(peer.Pilots[s].Name) ? peer.Pilots[s].Name : "Pilot " + (s + 1);
                if (h.Name.text != name) h.Name.text = name;
            }
        }

        // ---- the arrow: a pointer with an ink edge, drawn once into a small texture (no art asset)
        static Sprite arrow;
        static Sprite ArrowSprite
        {
            get
            {
                if (arrow != null) return arrow;
                const int n = 48;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "CoopCursorArrow" };
                // the classic pointer, tip at the top left; coordinates in a 0..1 box, y down
                Vector2[] outer = { new Vector2(0.04f, 0.02f), new Vector2(0.04f, 0.86f), new Vector2(0.27f, 0.66f), new Vector2(0.42f, 0.98f), new Vector2(0.58f, 0.91f), new Vector2(0.44f, 0.60f), new Vector2(0.74f, 0.60f) };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        var p = new Vector2((x + 0.5f) / n, 1f - (y + 0.5f) / n);
                        bool inside = Inside(outer, p);
                        float edge = inside ? EdgeDist(outer, p) : 0f;
                        px[y * n + x] = !inside ? new Color32(0, 0, 0, 0) : edge < 0.07f ? new Color32(20, 18, 28, 255) : new Color32(255, 255, 255, 255);
                    }
                tex.SetPixels32(px); tex.Apply(false, true);
                arrow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0f, 1f), 100f);
                return arrow;
            }
        }

        static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }

        static float EdgeDist(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                var a = poly[j]; var b = poly[i]; var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
    }
}
