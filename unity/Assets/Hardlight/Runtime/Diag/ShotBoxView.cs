using Hardlight.Web;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hardlight.Runtime.Diag
{
    // The frozen screenshot on the web feedback form, with the one box the player drags on it (TDD-D44). Press, drag, release: the
    // rectangle (image pixels, any corner order) goes through FeedbackBox.Normalise to BugReportPanel.Box. A second drag replaces it;
    // a click without a drag clears it.
    public sealed class ShotBoxView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        RawImage image; RectTransform imageRt, boxRt; Vector2 maxSize; Vector2 start; bool dragging;

        public static ShotBoxView Create(Transform parent, Vector2 pos, Vector2 maxSize)
        {
            var go = new GameObject("ShotBox", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ShotBoxView>();
            v.imageRt = (RectTransform)go.transform; v.imageRt.anchorMin = v.imageRt.anchorMax = v.imageRt.pivot = new Vector2(0.5f, 0.5f);
            v.imageRt.anchoredPosition = pos; v.imageRt.sizeDelta = maxSize; v.maxSize = maxSize;
            v.image = go.GetComponent<RawImage>(); v.image.color = Color.white; v.image.raycastTarget = true;
            v.image.enabled = false;   // nothing drawn until Show hands it the frozen frame (a bare RawImage is a white box)
            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            box.transform.SetParent(go.transform, false);
            v.boxRt = (RectTransform)box.transform; v.boxRt.anchorMin = v.boxRt.anchorMax = Vector2.zero; v.boxRt.pivot = Vector2.zero;
            var bi = box.GetComponent<Image>(); bi.color = new Color(1f, 0.31f, 0.6f, 0.25f); bi.raycastTarget = false;
            var ol = box.AddComponent<Outline>(); ol.effectColor = new Color(1f, 0.31f, 0.6f, 1f); ol.effectDistance = new Vector2(3, -3);
            box.SetActive(false);
            return v;
        }

        /// Shows a texture (or nothing) fitted inside the maximum size, aspect kept, and the box already chosen.
        public Texture Shown => image.texture;

        public void Show(Texture tex, FeedbackBox box)
        {
            image.texture = tex; image.enabled = tex != null;
            if (tex != null)
            {
                float s = Mathf.Min(maxSize.x / tex.width, maxSize.y / tex.height);
                imageRt.sizeDelta = new Vector2(tex.width * s, tex.height * s);
            }
            ShowBox(box);
        }

        void ShowBox(FeedbackBox b)
        {
            boxRt.gameObject.SetActive(b.Valid);
            if (!b.Valid) return;
            var sz = imageRt.rect.size;
            boxRt.anchoredPosition = new Vector2(b.X * sz.x, (1f - b.Y - b.H) * sz.y);   // image origin is bottom left here, the box's is top left
            boxRt.sizeDelta = new Vector2(b.W * sz.x, b.H * sz.y);
        }

        // The point in the image as pixels from its top left.
        bool Local(PointerEventData e, out Vector2 px)
        {
            px = default;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(imageRt, e.position, e.pressEventCamera, out var p)) return false;
            var r = imageRt.rect; var tex = image.texture;
            if (tex == null || r.width <= 0 || r.height <= 0) return false;
            px = new Vector2((p.x - r.xMin) / r.width * tex.width, (r.yMax - p.y) / r.height * tex.height);
            return true;
        }

        public void OnPointerDown(PointerEventData e) { if (Local(e, out start)) dragging = true; }
        public void OnDrag(PointerEventData e) { if (dragging && Local(e, out var p)) Apply(p); }
        public void OnPointerUp(PointerEventData e) { if (dragging && Local(e, out var p)) Apply(p); dragging = false; }

        void Apply(Vector2 end)
        {
            var tex = image.texture;
            var b = FeedbackBox.Normalise(start.x, start.y, end.x, end.y, tex.width, tex.height);
            var panel = BugReportPanel.Instance; if (panel != null) panel.Box = b;
            ShowBox(b);
        }
    }
}
