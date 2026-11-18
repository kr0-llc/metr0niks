using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime
{
    // kr0 2026-11-17: the pink 0 of a styled wordmark carries a slash so it reads as a zero (Brand.Style puts this on every styled UI Text).
    // Neither display font has a slashed-zero glyph, so the slash is drawn: when the Text builds its mesh, this finds each glyph quad whose
    // vertex colour is Brand pink (in a Brand-styled line the 0 is the only pink glyph; Outline copies carry the outline colour) and keeps
    // its box; Place then lays an ink bar and a pink bar on it as two child Images, from the glyph's lower left to its upper right. So the
    // slash follows every layout, alignment and best-fit size, and the mesh is not touched.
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

        public static bool IsPink(Color32 c) => Mathf.Abs(c.r - PinkVert.r) <= 3 && Mathf.Abs(c.g - PinkVert.g) <= 3 && Mathf.Abs(c.b - PinkVert.b) <= 3;

        public override void ModifyMesh(VertexHelper vh)
        {
            zeros.Clear(); dirty = true;
            if (!IsActive() || vh.currentVertCount == 0) return;
            stream.Clear(); vh.GetUIVertexStream(stream);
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
                if (pink && x1 > x0 && y1 > y0) zeros.Add(Rect.MinMaxRect(x0, y0, x1, y1));
            }
        }

        // the bars move after the mesh is built (never during a canvas rebuild)
        void LateUpdate() { if (dirty) Place(); }

        /// Lays the bars on the glyph boxes the last mesh build found (tests call it after Canvas.ForceUpdateCanvases).
        public void Place()
        {
            dirty = false;
            var rt = (RectTransform)transform;
            while (bars.Count < zeros.Count * 2) { bars.Add(Bar(rt, bars.Count % 2 == 0 ? InkName : PinkName, bars.Count % 2 == 0 ? (Color)Hardlight.InkKit.Ink.Ink0 : Brand.Pink)); }
            for (int i = 0; i < bars.Count; i++)
            {
                int z = i / 2; bool on = z < zeros.Count;
                if (bars[i].gameObject.activeSelf != on) bars[i].gameObject.SetActive(on);
                if (!on) continue;
                Brand.SlashEnds(zeros[z], out var a, out var b);
                float t = zeros[z].width * Brand.SlashThickness * (i % 2 == 0 ? 1f + 2f * EdgeK : 1f);
                var d = b - a; float len = d.magnitude + t * 0.5f;
                bars[i].anchorMin = bars[i].anchorMax = rt.pivot; bars[i].pivot = new Vector2(0.5f, 0.5f);
                bars[i].anchoredPosition = (a + b) * 0.5f;
                bars[i].sizeDelta = new Vector2(len, t);
                bars[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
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
