using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime
{
    // kr0 2026-12-02 (desk 20c483f5): the 0 is the website's wordmark 0: a THICK pink ring with a PINK slash through it. The font's 0 is thin, so when the Text builds its mesh
    // this finds each glyph quad whose vertex colour is Brand pink (in a Brand-styled line the 0 is the only pink glyph) and draws it again offset in 8 directions (RingK of its
    // height): the ring thickens. Place then lays two bars as siblings of the Text: a thin dark OUTLINE bar just below it (the ring hides it where they cross, so it shows only in the
    // hole and round the ends that poke out) and the PINK bar just above it, from the glyph's lower left to its upper right and a little past the ring. On a pink button
    // (TO METR0NIKS) the ring keeps its dark rim (ink copies offset RimK, drawn behind it) so the pink 0 reads on the pink. It follows every layout, alignment and best-fit size.
    [RequireComponent(typeof(Text))]
    public sealed class SlashedZero : BaseMeshEffect
    {
        public const string BarName = "Slash", EdgeName = "Slash edge";
        static readonly Color32 PinkVert = Brand.Pink;
        static readonly List<UIVertex> stream = new List<UIVertex>();
        readonly List<Rect> zeros = new List<Rect>();
        readonly List<RectTransform> bars = new List<RectTransform>(), edges = new List<RectTransform>();   // one pink bar and one outline per 0
        bool dirty;

        /// The pink glyph boxes (Text-local units) the last mesh build found: one per styled 0. For tests.
        public IReadOnlyList<Rect> Zeros => zeros;
        public int Slashes => zeros.Count;
        /// The dark rim's width as a share of the 0's height, and whether the last mesh build drew it (on a pink button only).
        public const float RimK = 0.2f;
        public bool Rimmed { get; private set; }
        static readonly List<UIVertex> rim = new List<UIVertex>(), ring = new List<UIVertex>();
        static readonly Vector2[] RimDirs = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(0.7071f, 0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, -0.7071f) };
        /// True when this Text sits on a pink button (its nearest Button's image is Brand pink).
        public bool OnPinkButton() { var b = GetComponentInParent<Button>(true); var img = b != null ? b.targetGraphic as Image : null; return img != null && IsPink(img.color); }

        public static bool IsPink(Color32 c) => Mathf.Abs(c.r - PinkVert.r) <= 3 && Mathf.Abs(c.g - PinkVert.g) <= 3 && Mathf.Abs(c.b - PinkVert.b) <= 3;

        public override void ModifyMesh(VertexHelper vh)
        {
            zeros.Clear(); dirty = true; Rimmed = false;
            if (!IsActive() || vh.currentVertCount == 0) return;
            stream.Clear(); vh.GetUIVertexStream(stream);
            bool pinkButton = OnPinkButton(); rim.Clear(); ring.Clear();
            for (int q = 0; q + 5 < stream.Count; q += 6)
            {
                bool pink = true;
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                for (int k = 0; k < 6; k++)
                {
                    var v = stream[q + k];
                    if (!IsPink(v.color)) { pink = false; break; }
                    x0 = Mathf.Min(x0, v.position.x); x1 = Mathf.Max(x1, v.position.x); y0 = Mathf.Min(y0, v.position.y); y1 = Mathf.Max(y1, v.position.y);
                }
                if (pink && x1 > x0 && y1 > y0)
                {
                    zeros.Add(Rect.MinMaxRect(x0, y0, x1, y1));
                    float rw = (y1 - y0) * Brand.RingK;
                    foreach (var d in Brand.RingDirs) for (int k = 0; k < 6; k++) { var v = stream[q + k]; v.position += (Vector3)(d * rw); ring.Add(v); }
                    if (pinkButton)
                    {
                        float w = (y1 - y0) * RimK; Color32 ink = Hardlight.InkKit.Ink.Ink0;
                        foreach (var d in RimDirs) for (int k = 0; k < 6; k++) { var v = stream[q + k]; v.position += (Vector3)(d * w); v.color = ink; rim.Add(v); }
                    }
                }
            }
            if (ring.Count > 0) { rim.AddRange(ring); rim.AddRange(stream); vh.Clear(); vh.AddUIVertexTriangleStream(rim); Rimmed = pinkButton; }   // the rim first, then the ring copies: behind every glyph
        }

        // the bars move after the mesh is built (never during a canvas rebuild)
        void LateUpdate() { if (dirty || zeros.Count > 0) Place(); }
        void OnDisable() { for (int i = 0; i < bars.Count; i++) { if (bars[i] != null) bars[i].gameObject.SetActive(false); if (edges[i] != null) edges[i].gameObject.SetActive(false); } }
        void OnDestroy() { for (int i = 0; i < bars.Count; i++) { if (Application.isPlaying) { if (bars[i] != null) Destroy(bars[i].gameObject); if (edges[i] != null) Destroy(edges[i].gameObject); } } }   // edit mode: the host canvas takes them down

        /// Lays the bars on the glyph boxes the last mesh build found (tests call it after Canvas.ForceUpdateCanvases).
        public void Place()
        {
            dirty = false;
            var rt = (RectTransform)transform; var host = rt.parent as RectTransform;
            if (host == null) return;
            float ratio = host.lossyScale.x > 1e-6f ? rt.lossyScale.x / host.lossyScale.x : 1f;
            while (bars.Count < zeros.Count) { bars.Add(Bar(host, BarName, Brand.Pink)); edges.Add(Bar(host, EdgeName, EdgeColor())); }
            for (int i = 0; i < bars.Count; i++)
            {
                bool on = i < zeros.Count;
                if (bars[i].gameObject.activeSelf != on) { bars[i].gameObject.SetActive(on); edges[i].gameObject.SetActive(on); }
                if (!on) continue;
                bars[i].GetComponent<Image>().color = Brand.Pink; edges[i].GetComponent<Image>().color = EdgeColor();
                Brand.SlashEnds(zeros[i], out var a, out var b);
                float t = zeros[i].width * Brand.SlashThickness, e = zeros[i].width * Brand.SlashEdgeK;
                var d = b - a; float len = d.magnitude + t * 0.5f;
                // Text-local to the parent's local space (the bars live beside the Text)
                var mid = (Vector2)host.InverseTransformPoint(rt.TransformPoint((a + b) * 0.5f));
                var pv = host.pivot; var rot = rt.localRotation * Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                Lay(bars[i], pv, mid, new Vector2(len, t) * ratio, rot);
                Lay(edges[i], pv, mid, new Vector2(len + 2f * e, t + 2f * e) * ratio, rot);
            }
            // the outline just below the Text, the pink bar just above it, adjacent in the parent (only reordered when they are not)
            int n = zeros.Count;
            for (int i = 0; i < n; i++) if (edges[i].GetSiblingIndex() > rt.GetSiblingIndex()) edges[i].SetSiblingIndex(rt.GetSiblingIndex());
            int at = rt.GetSiblingIndex();
            for (int i = 0; i < n; i++)
                if (bars[i].GetSiblingIndex() != at + 1 + i) { bars[i].SetSiblingIndex(Mathf.Min(at + 1 + i, host.childCount - 1)); at = rt.GetSiblingIndex(); }
        }

        static void Lay(RectTransform bar, Vector2 pivot, Vector2 at, Vector2 size, Quaternion rot)
        {
            bar.anchorMin = bar.anchorMax = pivot; bar.pivot = new Vector2(0.5f, 0.5f);
            bar.anchoredPosition = at; bar.sizeDelta = size; bar.localRotation = rot;
        }

        /// The outline's colour: the ink, always (the slash is pink; the outline is what sets it apart from the ring inside the hole).
        public static Color EdgeColor() => (Color)Hardlight.InkKit.Ink.Ink0;

        static RectTransform Bar(RectTransform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
