using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime
{
    // kr0 2026-11-17: the pink 0 of a styled wordmark carries a slash so it reads as a zero (Brand.Style puts this on every styled UI Text).
    // Neither display font has a slashed-zero glyph, so the slash is drawn: when the Text builds its mesh, this finds each glyph quad whose
    // vertex colour is Brand pink (in a Brand-styled line the 0 is the only pink glyph; Outline copies carry the outline colour) and keeps
    // its box; Place then lays an ink bar and a pink bar on it as two Images, from the glyph's lower left to its upper right. kr0 2026-11-23:
    // the slash goes BEHIND the 0 ("the slash should be behind"; it read as a bean when drawn over the ring), so the bars are siblings placed
    // just under the Text in its parent, not children, and the ring draws over them with the slash showing through the hole and poking past
    // the top and bottom. They follow every layout, alignment and best-fit size, and the mesh is not touched.
    // kr0 2026-11-30: on a pink button (TO METR0NIKS) the pink 0 vanished into the pink, so there the 0 gets a dark rim: ink copies of its
    // glyph, offset in 8 directions by RimK of its height, drawn behind it (0.2: thinner was lost under the text outline). Only when the nearest Button's image is Brand pink; elsewhere the
    // 0 stays as it was.
    [RequireComponent(typeof(Text))]
    public sealed class SlashedZero : BaseMeshEffect
    {
        /// The ink edge round the pink bar, as a share of the bar's thickness on each side.
        public const float EdgeK = 0.4f;
        public const string InkName = "Slash ink", PinkName = "Slash";
        static readonly Color32 PinkVert = Brand.Pink;
        static readonly List<UIVertex> stream = new List<UIVertex>();
        readonly List<Rect> zeros = new List<Rect>();
        readonly List<RectTransform> bars = new List<RectTransform>();   // ink, pink, ink, pink, ...
        bool dirty;

        /// The pink glyph boxes (Text-local units) the last mesh build found: one per styled 0. For tests.
        public IReadOnlyList<Rect> Zeros => zeros;
        public int Slashes => zeros.Count;
        /// The dark rim's width as a share of the 0's height, and whether the last mesh build drew it (on a pink button only).
        public const float RimK = 0.2f;
        public bool Rimmed { get; private set; }
        static readonly List<UIVertex> rim = new List<UIVertex>();
        static readonly Vector2[] RimDirs = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(0.7071f, 0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, -0.7071f) };
        /// True when this Text sits on a pink button (its nearest Button's image is Brand pink).
        public bool OnPinkButton() { var b = GetComponentInParent<Button>(true); var img = b != null ? b.targetGraphic as Image : null; return img != null && IsPink(img.color); }

        public static bool IsPink(Color32 c) => Mathf.Abs(c.r - PinkVert.r) <= 3 && Mathf.Abs(c.g - PinkVert.g) <= 3 && Mathf.Abs(c.b - PinkVert.b) <= 3;

        public override void ModifyMesh(VertexHelper vh)
        {
            zeros.Clear(); dirty = true; Rimmed = false;
            if (!IsActive() || vh.currentVertCount == 0) return;
            stream.Clear(); vh.GetUIVertexStream(stream);
            bool pinkButton = OnPinkButton(); rim.Clear();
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
                    if (pinkButton)
                    {
                        float w = (y1 - y0) * RimK; Color32 ink = Hardlight.InkKit.Ink.Ink0;
                        foreach (var d in RimDirs) for (int k = 0; k < 6; k++) { var v = stream[q + k]; v.position += (Vector3)(d * w); v.color = ink; rim.Add(v); }
                    }
                }
            }
            if (rim.Count > 0) { rim.AddRange(stream); vh.Clear(); vh.AddUIVertexTriangleStream(rim); Rimmed = true; }   // the rim first: behind every glyph
        }

        // the bars move after the mesh is built (never during a canvas rebuild)
        void LateUpdate() { if (dirty || zeros.Count > 0) Place(); }
        void OnDisable() { for (int i = 0; i < bars.Count; i++) if (bars[i] != null) bars[i].gameObject.SetActive(false); }
        void OnDestroy() { for (int i = 0; i < bars.Count; i++) if (bars[i] != null) { if (Application.isPlaying) Destroy(bars[i].gameObject); } }   // edit mode: the host canvas takes them down

        /// Lays the bars on the glyph boxes the last mesh build found (tests call it after Canvas.ForceUpdateCanvases).
        public void Place()
        {
            dirty = false;
            var rt = (RectTransform)transform; var host = rt.parent as RectTransform;
            if (host == null) return;
            float ratio = host.lossyScale.x > 1e-6f ? rt.lossyScale.x / host.lossyScale.x : 1f;
            while (bars.Count < zeros.Count * 2) { bars.Add(Bar(host, bars.Count % 2 == 0 ? InkName : PinkName, bars.Count % 2 == 0 ? (Color)Hardlight.InkKit.Ink.Ink0 : Brand.Pink)); }
            for (int i = 0; i < bars.Count; i++)
            {
                int z = i / 2; bool on = z < zeros.Count;
                if (bars[i].gameObject.activeSelf != on) bars[i].gameObject.SetActive(on);
                if (!on) continue;
                Brand.SlashEnds(zeros[z], out var a, out var b);
                float t = zeros[z].width * Brand.SlashThickness * (i % 2 == 0 ? 1f + 2f * EdgeK : 1f);
                var d = b - a; float len = d.magnitude + t * 0.5f;
                // Text-local to the parent's local space (the bars live beside the Text)
                var mid = (Vector2)host.InverseTransformPoint(rt.TransformPoint((a + b) * 0.5f));
                var pv = host.pivot;
                bars[i].anchorMin = bars[i].anchorMax = pv; bars[i].pivot = new Vector2(0.5f, 0.5f);
                bars[i].anchoredPosition = mid;
                bars[i].sizeDelta = new Vector2(len, t) * ratio;
                bars[i].localRotation = rt.localRotation * Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            // behind the glyphs: ink, pink, ink, pink, then the Text, all adjacent in the parent (only reordered when they are not)
            int n = zeros.Count * 2, at = rt.GetSiblingIndex();
            for (int i = 0; i < n; i++)
                if (bars[i].GetSiblingIndex() != at - n + i) { bars[i].SetSiblingIndex(rt.GetSiblingIndex()); at = rt.GetSiblingIndex(); }
        }

        static RectTransform Bar(RectTransform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return (RectTransform)go.transform;
        }
    }
}
