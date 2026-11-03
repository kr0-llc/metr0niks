using System;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // uGUI built in code with InkPoc's hand-drawn art (as HlHud does): panels, labels, bars and buttons for the M2 screens.
    public static class HlUi
    {
        static Font letter, shout; static Sprite panel, border, fill, ring;
        public static Font Letter => letter ??= Resources.Load<Font>("Fonts/PatrickHandSC-Regular");
        public static Font Shout => shout ??= Resources.Load<Font>("Fonts/Bangers-Regular");
        public static Sprite Panel => panel ??= InkUiArt.Panel();
        public static Sprite Border => border ??= InkUiArt.Panel(1f, false);
        public static Sprite Fill => fill ??= InkUiArt.Fill();
        public static Sprite Ring => ring ??= InkUiArt.Ring(7f, 0, 4f);
        public static readonly Color Paper = PInk.Hex("fbf6ea"), Dark = PInk.Hex("2c2a3e"), Ink0 = PInk.Ink0;
        public static readonly Color Better = PInk.Cyan, Worse = PInk.Pink, Rare = PInk.Hex("5fb7ff"), Epic = PInk.Hex("c58bff");

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // the whole 1920 x 1080 layout fits any Game view aspect
            go.AddComponent<GraphicRaycaster>();
            return c;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        // An image anchored at `anchor` (pivot too), placed at pos with size.
        public static Image Img(Transform parent, string name, Sprite s, Color c, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = s; img.color = c; img.raycastTarget = false;
            img.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color c, Vector2 pos, Vector2 box, TextAnchor align = TextAnchor.MiddleCenter, bool shoutFont = false, float outline = 0)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.text = text; t.font = shoutFont ? Shout : Letter; t.fontSize = size; t.color = c; t.alignment = align; t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            if (outline > 0)
            {
                var o = go.AddComponent<Outline>(); o.effectColor = Ink0; o.effectDistance = new Vector2(outline, -outline);
            }
            return t;
        }

        public static Button Button(Transform parent, string text, Vector2 pos, Vector2 size, Color c, Action click, int fontSize = 44, bool shoutFont = true)
        {
            bool primary = c == PInk.Pink;     // the pink button is the one that moves you on: it confirms, the dark ones click
            var img = Img(parent, text, Panel, c, pos, size, new Vector2(0.5f, 0.5f));
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var cs = b.colors; cs.highlightedColor = new Color(1.15f, 1.15f, 1.15f); cs.selectedColor = new Color(1.25f, 1.2f, 1.1f); cs.pressedColor = new Color(0.8f, 0.8f, 0.8f); cs.colorMultiplier = 1.3f; b.colors = cs;
            var focus = img.gameObject.AddComponent<Outline>(); focus.effectColor = new Color(1f, 0.31f, 0.6f, 0f); focus.effectDistance = new Vector2(5, -5);
            img.gameObject.AddComponent<FocusRing>().Ring = focus;
            b.onClick.AddListener(() => { Hardlight.Runtime.Feel.UiSfx.Play(primary ? Hardlight.Runtime.Feel.Sfx.UiConfirm : Hardlight.Runtime.Feel.Sfx.UiClick); click(); });
            img.gameObject.AddComponent<UiHoverTick>();
            Label(img.rectTransform, text, fontSize, (shoutFont || c == Dark) ? Color.white : Ink0, Vector2.zero, size - new Vector2(24, 8), TextAnchor.MiddleCenter, shoutFont, shoutFont ? 2.5f : 0);
            return b;
        }

        public static void SetText(Button b, string s) => b.GetComponentInChildren<Text>().text = s;

        // A labelled bar: the track, the current fill, and a preview fill drawn under it in the better or worse colour.
        public sealed class Bar
        {
            public Image Now, Preview; public Text Label, Value;
            public void Set(float now, float preview, float max, bool higherIsBetter, string value)
            {
                float a = Mathf.Clamp01(now / max), b = Mathf.Clamp01(preview / max);
                Now.fillAmount = Mathf.Min(a, b);
                Preview.fillAmount = Mathf.Max(a, b);
                bool better = higherIsBetter ? b > a : b < a;
                Preview.color = Mathf.Abs(a - b) < 1e-4f ? Now.color : better ? Better : Worse;
                Value.text = value;
            }
        }

        public static Bar MakeBar(Transform parent, string label, Vector2 pos, float width)
        {
            var track = Img(parent, label, Panel, Color.white, pos, new Vector2(width, 46), new Vector2(0.5f, 0.5f));
            Image F(Color c)
            {
                var f = Img(track.rectTransform, "Fill", Fill, c, Vector2.zero, Vector2.zero, new Vector2(0, 0));
                var r = f.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(6, 6); r.offsetMax = new Vector2(-6, -6);
                f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; return f;
            }
            var bar = new Bar { Preview = F(Better), Now = F(PInk.Hex("9a98a8")) };
            var edge = Img(track.rectTransform, "Edge", Border, Color.white, Vector2.zero, Vector2.zero, new Vector2(0, 0));
            edge.rectTransform.anchorMax = Vector2.one; edge.rectTransform.sizeDelta = Vector2.zero;
            bar.Label = Label(track.rectTransform, label, 30, Ink0, new Vector2(-width / 2 + 110, 0), new Vector2(200, 44), TextAnchor.MiddleLeft);
            bar.Value = Label(track.rectTransform, "", 28, Ink0, new Vector2(width / 2 - 110, 0), new Vector2(200, 44), TextAnchor.MiddleRight);
            return bar;
        }
    }
}

namespace Hardlight.Runtime.Ui
{
    // The keyboard focus shows as a thick pink ink edge on the selected button.
    public sealed class FocusRing : UnityEngine.MonoBehaviour
    {
        public UnityEngine.UI.Outline Ring;
        void Update()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            bool on = es != null && es.currentSelectedGameObject == gameObject;
            var c = Ring.effectColor; c.a = on ? 1f : 0f; Ring.effectColor = c;
        }
    }
}

namespace Hardlight.Runtime.Ui
{
    // A quiet tick when the pointer or the keyboard focus lands on a button.
    public sealed class UiHoverTick : UnityEngine.MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.ISelectHandler
    {
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiHover);
        public void OnSelect(UnityEngine.EventSystems.BaseEventData e) => Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiHover);
    }
}
