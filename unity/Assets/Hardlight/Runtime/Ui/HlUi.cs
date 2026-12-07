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
        public static Sprite Panel => Live(ref panel, () => InkUiArt.Panel());
        public static Sprite Border => Live(ref border, () => InkUiArt.Panel(1f, false));
        public static Sprite Fill => Live(ref fill, () => InkUiArt.Fill());
        public static Sprite Ring => Live(ref ring, () => InkUiArt.Ring(7f, 0, 4f));
        public static readonly Color Paper = PInk.Hex("fbf6ea"), Dark = PInk.Hex("2c2a3e"), Ink0 = PInk.Ink0;
        static Sprite zigzag, dashes, dots, hatch, gear, down, softCorner;
        /// A soft dark corner (verifier: the title's logo wash was a hard-edged box): full at the bottom-left, fading out to the top and the right.
        public static Sprite SoftCorner => Live(ref softCorner, () => MakeSprite("soft corner", 64, 64, (x, y) => (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, x))) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, y))), false));
        /// A ▼ (the fonts have no triangle): the Bandwidth markers over the bar (HUD and Netsight).
        public static Sprite Down => Live(ref down, () => MakeSprite("down", 32, 24, (x, y) => y > 2f * Mathf.Abs(x - 0.5f) ? 1f : 0f, false));
        /// The receipt's torn foot (UI S4, canon report-receipt-v1): white teeth pointing down, tinted by the Image; tile it across.
        public static Sprite Zigzag => Live(ref zigzag, () => MakeSprite("zigzag", 32, 16, (x, y) => y >= 1f - 2f * Mathf.Abs(x - 0.5f) ? 1f : 0f, true));
        /// A dashed rule (white, tiled): the receipt's two rules.
        public static Sprite Dashes => Live(ref dashes, () => MakeSprite("dashes", 16, 4, (x, y) => x < 0.6f ? 1f : 0f, true));
        /// A dotted leader (white, tiled): between a receipt line's words and its number.
        public static Sprite Dots => Live(ref dots, () => MakeSprite("dots", 8, 4, (x, y) => x < 0.4f && y > 0.25f && y < 0.75f ? 1f : 0f, true));
        /// The hatched card (garage shelf): a part with no card art yet; grey diagonal stripes on white.
        public static Sprite Hatch => Live(ref hatch, () => MakeSprite("hatch", 32, 32, (x, y) => ((x + y) * 4f % 1f) < 0.4f ? 0.82f : 1f, true, true));
        /// The scrap gear (the shout font has no ⚙): a white cog, tinted by the Image.
        public static Sprite Gear => Live(ref gear, () => MakeSprite("gear", 64, 64, (x, y) =>
        {
            float dx = x - 0.5f, dy = y - 0.5f, r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
            float rim = Mathf.Cos(a * 8f) > 0.2f ? 0.48f : 0.38f;
            return r < rim && r > 0.15f ? 1f : 0f;
        }, false));

        /// A cached code-made sprite that is remade when Unity destroyed it (a test run's asset unload, a scene reset): `??=` sees a
        /// destroyed sprite as not null, and every Image then drew nothing (release pass 2026-11-18).
        static Sprite Live(ref Sprite s, Func<Sprite> make) { if (s == null) s = make(); return s; }

        /// A small code-made sprite: f(x, y) in 0..1 gives the white level (0 = clear); grey keeps alpha 1 and darkens instead.
        static Sprite MakeSprite(string name, int w, int h, Func<float, float, float> f, bool repeat, bool grey = false)
        {
            var px = new Color32[w * h];
            for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    float v = f((i + 0.5f) / w, (j + 0.5f) / h);
                    px[j * w + i] = grey ? new Color32((byte)(255 * v), (byte)(255 * v), (byte)(255 * v), 255) : new Color32(255, 255, 255, (byte)(255 * v));
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// A tiled strip (a rule, a leader, the torn foot): the sprite repeats along the width.
        public static Image Strip(Transform parent, string name, Sprite s, Color c, Vector2 pos, Vector2 size, Vector2 anchor)
        {
            var img = Img(parent, name, s, c, pos, size, anchor);
            img.type = Image.Type.Tiled; img.pixelsPerUnitMultiplier = 100f / Mathf.Max(1f, size.y) * s.rect.height / 100f;
            return img;
        }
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
            b.targetGraphic = img;   // set here, not left to Selectable.Awake: a button built under an inactive panel (a closed tab) has no Awake yet, so b.image was null (an NRE on a new campaign's first garage, 2026-11)
            var cs = b.colors; cs.highlightedColor = new Color(1.15f, 1.15f, 1.15f); cs.selectedColor = new Color(1.25f, 1.2f, 1.1f); cs.pressedColor = new Color(0.8f, 0.8f, 0.8f); cs.colorMultiplier = 1.3f; b.colors = cs;
            var focus = img.gameObject.AddComponent<Outline>(); focus.effectColor = new Color(1f, 0.31f, 0.6f, 0f); focus.effectDistance = new Vector2(5, -5);
            img.gameObject.AddComponent<FocusRing>().Ring = focus;
            b.onClick.AddListener(() => { Hardlight.Runtime.Feel.UiSfx.Play(primary ? Hardlight.Runtime.Feel.Sfx.UiConfirm : Hardlight.Runtime.Feel.Sfx.UiClick); click(); });
            img.gameObject.AddComponent<UiHoverTick>();
            Label(img.rectTransform, text, fontSize, (shoutFont || c == Dark) ? Color.white : Ink0, Vector2.zero, size - new Vector2(24, 8), TextAnchor.MiddleCenter, shoutFont, shoutFont ? 2.5f : 0);
            return b;
        }

        public static void SetText(Button b, string s) => b.GetComponentInChildren<Text>(true).text = s;

        public static readonly Color Note = PInk.Hex("fff1a8"), Done = PInk.Hex("1aa89c");
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        /// A word button (the title's small line, the pause's tips row): no panel, the shout font in paper with an ink edge; the focus
        /// shows as a pink edge. Sized to its text so a HorizontalLayoutGroup can line several up.
        public static Button Word(Transform parent, string text, Vector2 pos, Action click, int fontSize = 44, Color? colour = null, bool shoutFont = true)
        {
            var img = Img(parent, text, null, new Color(0, 0, 0, 0), pos, new Vector2(200, fontSize + 16), Mid);
            img.raycastTarget = true;
            var label = Label(img.rectTransform, text, fontSize, colour ?? Paper, Vector2.zero, new Vector2(200, fontSize + 16), TextAnchor.MiddleCenter, shoutFont, shoutFont ? 2.5f : 0);
            var r = label.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = label;
            var cs = b.colors; cs.highlightedColor = new Color(1f, 0.8f, 0.9f); cs.selectedColor = new Color(1f, 0.75f, 0.88f); cs.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cs;
            // the focus edge is ink round pink words (a pink edge on pink letters smeared them into a doubled, garbled label)
            var focus = label.gameObject.AddComponent<Outline>(); var ring = (colour ?? Paper) == PInk.Pink ? Ink0 : PInk.Pink; ring.a = 0f; focus.effectColor = ring; focus.effectDistance = new Vector2(2, -2);
            img.gameObject.AddComponent<FocusRing>().Ring = focus;
            b.onClick.AddListener(() => { Hardlight.Runtime.Feel.UiSfx.Play(Hardlight.Runtime.Feel.Sfx.UiClick); click(); });
            img.gameObject.AddComponent<UiHoverTick>();
            FitWord(b);
            return b;
        }

        /// Resizes a word button to its text (after SetText).
        public static void FitWord(Button b)
        {
            var t = b.GetComponentInChildren<Text>(true); var rt = (RectTransform)b.transform;
            float w = t.preferredWidth + 12f;
            rt.sizeDelta = new Vector2(w, rt.sizeDelta.y);
            var le = b.GetComponent<LayoutElement>(); if (le == null) le = b.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = rt.sizeDelta.y;
        }

        /// A key cap (pause CONTROLS, canon pause-v1): a small white ink box around the key's name in the shout font.
        public static Image KeyCap(Transform parent, string key, int fontSize = 30)
        {
            var img = Img(parent, "Key " + key, Panel, Color.white, Vector2.zero, new Vector2(60, fontSize + 22), Mid);
            var t = Label(img.rectTransform, key, fontSize, Ink0, Vector2.zero, new Vector2(400, fontSize + 16), TextAnchor.MiddleCenter, true);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            float w = Mathf.Max(fontSize + 22f, t.preferredWidth + 26f);
            img.rectTransform.sizeDelta = new Vector2(w, fontSize + 22);
            var le = img.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = w; le.preferredHeight = fontSize + 22; le.minWidth = w;
            return img;
        }

        /// A single-line text field on a white ink panel (the lobby's join code, the title's save code).
        public static InputField Field(Transform parent, string placeholder, Vector2 pos, Vector2 size, int fontSize = 40)
        {
            var img = Img(parent, "Field", Panel, Color.white, pos, size, Mid); img.raycastTarget = true;
            img.gameObject.AddComponent<RectMask2D>();
            var f = img.gameObject.AddComponent<InputField>();
            var t = Label(img.rectTransform, "", fontSize, Ink0, Vector2.zero, size - new Vector2(40, 10), TextAnchor.MiddleLeft);
            var ph = Label(img.rectTransform, placeholder, Mathf.Max(22, fontSize - 6), PInk.Hex("a39d93"), Vector2.zero, size - new Vector2(40, 10), TextAnchor.MiddleLeft);
            t.supportRichText = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; ph.horizontalOverflow = HorizontalWrapMode.Overflow;
            f.textComponent = t; f.placeholder = ph; f.lineType = InputField.LineType.SingleLine; f.characterLimit = 0; f.targetGraphic = img;
            return f;
        }

        /// A thin horizontal ink slider (Settings): a slim white rail, a pink fill and a small round ink handle, no end buttons; arrows move it when it has the focus.
        /// The track itself is a clear 40 px strip so the click target stays easy to hit.
        public static Slider Slider(Transform parent, Vector2 pos, float width, float min, float max, Action<float> changed)
        {
            var track = Img(parent, "Slider", null, new Color(1, 1, 1, 0), pos, new Vector2(width, 40), Mid); track.raycastTarget = true;
            var rail = Img(track.rectTransform, "Rail", Panel, Color.white, Vector2.zero, new Vector2(0, 14), Mid);
            var rr = rail.rectTransform; rr.anchorMin = new Vector2(0, 0.5f); rr.anchorMax = new Vector2(1, 0.5f); rr.offsetMin = new Vector2(0, -7); rr.offsetMax = new Vector2(0, 7);
            var fillArea = Node(track.rectTransform, "Fill Area"); fillArea.offsetMin = new Vector2(8, 15); fillArea.offsetMax = new Vector2(-8, -15);
            var fillImg = Img(fillArea, "Fill", Fill, PInk.Pink, Vector2.zero, Vector2.zero, Vector2.zero);
            fillImg.type = Image.Type.Simple;
            var fr = fillImg.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = new Vector2(0, 1); fr.offsetMin = fr.offsetMax = Vector2.zero; fr.pivot = Mid;
            var handleArea = Node(track.rectTransform, "Handle Area"); handleArea.offsetMin = new Vector2(14, 0); handleArea.offsetMax = new Vector2(-14, 0);
            var handle = Img(handleArea, "Handle", Panel, Color.white, Vector2.zero, new Vector2(30, 30), Mid);
            var hr = handle.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0, 0.5f); hr.sizeDelta = new Vector2(30, 30); hr.anchoredPosition = Vector2.zero;
            handle.raycastTarget = true;
            var s = track.gameObject.AddComponent<InkSlider>();
            s.fillRect = fr; s.handleRect = hr; s.targetGraphic = handle; s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = true;
            var focus = rail.gameObject.AddComponent<Outline>(); focus.effectColor = new Color(1f, 0.31f, 0.6f, 0f); focus.effectDistance = new Vector2(4, -4);   // the ring draws on the rail (a clear track draws nothing)
            track.gameObject.AddComponent<FocusRing>().Ring = focus;
            s.onValueChanged.AddListener(v => changed(v));
            return s;
        }

        /// A one-question box over a dim (title NEW CLIMB and QUIT, pause ABANDON RAID): a message and up to three buttons.
        public sealed class Confirm
        {
            public GameObject Root; public Text Message; public Button[] Buttons;
            public bool Open => Root != null && Root.activeSelf;
            public void Show(bool on)
            {
                Root.SetActive(on);
                var es = UnityEngine.EventSystems.EventSystem.current;
                if (on && es != null && Buttons.Length > 0) es.SetSelectedGameObject(Buttons[Buttons.Length - 1].gameObject);   // the last button is the safe one (BACK, KEEP FIGHTING)
            }
        }

        public static Confirm MakeConfirm(Transform parent, string message, params (string label, Color colour, Action click)[] buttons)
        {
            var root = Node(parent, "Confirm");
            var dim = Img(root, "Dim", null, new Color(0.04f, 0.03f, 0.1f, 0.6f), Vector2.zero, new Vector2(4000, 3000), Mid); dim.raycastTarget = true;
            var card = Img(root, "Card", Panel, Paper, Vector2.zero, new Vector2(1000, 340), Mid).rectTransform;
            var msg = Label(card, message, 40, Ink0, new Vector2(0, 70), new Vector2(900, 150));
            var c = new Confirm { Root = root.gameObject, Message = msg, Buttons = new Button[buttons.Length] };
            float w = 900f / Mathf.Max(1, buttons.Length);
            for (int i = 0; i < buttons.Length; i++)
            {
                var (label, colour, click) = buttons[i];
                c.Buttons[i] = Button(card, label, new Vector2(-450 + w * (i + 0.5f), -90), new Vector2(w - 30, 84), colour, click, 36);
            }
            root.gameObject.SetActive(false);
            return c;
        }

        /// The Metr0niks logo text: the 0 is a zero in the brand pink (#ff4f9a).
        public const string Logo = Brand.WordmarkText;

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

namespace Hardlight.Runtime.Ui
{
    // A slider whose arrow keys move Step units (5%), not the 1 unit wholeNumbers gives (100 presses from 100% to 0%).
    public sealed class InkSlider : UnityEngine.UI.Slider
    {
        public float Step = 5f;
        public override void OnMove(UnityEngine.EventSystems.AxisEventData e)
        {
            if (!IsActive() || !IsInteractable()) { base.OnMove(e); return; }
            if (e.moveDir == UnityEngine.EventSystems.MoveDirection.Left) value -= Step;
            else if (e.moveDir == UnityEngine.EventSystems.MoveDirection.Right) value += Step;
            else base.OnMove(e);
        }
    }
}
