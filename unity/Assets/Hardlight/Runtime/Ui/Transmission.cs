using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime.Ui
{
    // A Krew transmission (GDD-D181, kr0 2026-11-23: "all communication from Krew to Player are via these transmissions like in raid"): a webcam
    // window (the speaker's portrait on a scanline feed, REC and their name) with the line typed out beside it. One at a time; more queue. A click,
    // Enter or Space finishes the typing, then closes; Esc always skips the line. While one is up it blocks clicks to the screen under it.
    // Each line's window glitches in (GlitchFx, the site's glitch). View only: the opening (OpeningFlow) decides what is said and when.
    public sealed class Transmission : MonoBehaviour
    {
        public const float CharsPerSecond = 45f;
        sealed class Line { public KrewSpeaker Who; public string Text; public Action Done; }
        readonly Queue<Line> queue = new Queue<Line>();
        Line now; float typed; int full;
        Image blocker, feedImg; RawImage portrait; Text nameText, body, footer, initials;
        RectTransform window;
        public bool Busy => now != null;
        /// The frame an Esc skipped a line on: the screen under it must not take the same press (HlGame's Esc opens Settings in the garage).
        public int EscFrame { get; private set; } = -1;
        public string ShownText => body != null ? body.text : "";
        public KrewSpeaker Speaker => now != null ? now.Who : KrewSpeaker.None;
        public RectTransform Window => window;
        /// The black screen behind the first transmission (beat 1). OpeningFlow fades it.
        public Image Black { get; private set; }

        public static Transmission Create(Transform parent)
        {
            var c = HlUi.Canvas("HlTransmission", 90); if (parent != null) c.transform.SetParent(parent, false);
            var t = c.gameObject.AddComponent<Transmission>(); t.Build();
            return t;
        }

        void Build()
        {
            var root = HlUi.Node(transform, "Root");
            Black = HlUi.Img(root, "Black", null, new Color(0, 0, 0, 0), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            blocker = HlUi.Img(root, "Blocker", null, new Color(0, 0, 0, 0.35f), Vector2.zero, new Vector2(4000, 3000), new Vector2(0.5f, 0.5f));
            blocker.raycastTarget = true;
            var b = blocker.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(Advance);
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;

            window = HlUi.Img(root, "Window", HlUi.Panel, PInk.Hex("1b1b24"), new Vector2(0, -300), new Vector2(1100, 290), new Vector2(0.5f, 0.5f)).rectTransform;
            HlUi.Img(window, "Paper", HlUi.Panel, HlUi.Paper, Vector2.zero, new Vector2(1088, 278), new Vector2(0.5f, 0.5f));
            // the webcam: a portrait on a dark feed, scanlines over it, a pink REC dot and the speaker's name strip
            feedImg = HlUi.Img(window, "Feed", HlUi.Panel, PInk.Hex("072630"), new Vector2(-400, 0), new Vector2(250, 250), new Vector2(0.5f, 0.5f));
            var pgo = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)); pgo.transform.SetParent(feedImg.transform, false);
            var prt = (RectTransform)pgo.transform; prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f); prt.sizeDelta = new Vector2(234, 234);
            portrait = pgo.GetComponent<RawImage>(); portrait.raycastTarget = false;
            initials = HlUi.Label(feedImg.rectTransform, "", 80, PInk.Hex("7fe6f5"), Vector2.zero, new Vector2(234, 234), TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 39; i++) HlUi.Img(feedImg.rectTransform, "Scan", null, new Color(0f, 0.05f, 0.08f, 0.22f), new Vector2(0, 117 - i * 6f), new Vector2(234, 2), new Vector2(0.5f, 0.5f));
            HlUi.Img(feedImg.rectTransform, "Rec", HlUi.Fill, PInk.Pink, new Vector2(-96, 100), new Vector2(14, 14), new Vector2(0.5f, 0.5f));
            HlUi.Label(feedImg.rectTransform, "REC", 16, Color.white, new Vector2(-62, 100), new Vector2(50, 20), TextAnchor.MiddleLeft, true, 1f);
            var strip = HlUi.Img(feedImg.rectTransform, "Name", HlUi.Panel, PInk.Hex("1b1b24"), new Vector2(0, -104), new Vector2(234, 34), new Vector2(0.5f, 0.5f));
            nameText = HlUi.Label(strip.rectTransform, "", 22, Color.white, Vector2.zero, new Vector2(220, 32), TextAnchor.MiddleCenter, true);

            HlUi.Label(window, "INCOMING TRANSMISSION", 18, PInk.Hex("0e6f82"), new Vector2(130, 112), new Vector2(760, 26), TextAnchor.MiddleLeft, true);
            body = HlUi.Label(window, "", 30, PInk.Hex("1b1b24"), new Vector2(130, 10), new Vector2(760, 170), TextAnchor.UpperLeft);
            footer = HlUi.Label(window, "CLICK OR ENTER · ESC SKIPS", 22, PInk.Hex("2a2a34"), new Vector2(130, -116), new Vector2(760, 30), TextAnchor.MiddleRight);
            SetShown(false);
        }

        bool BlockerSelected() { var es = UnityEngine.EventSystems.EventSystem.current; return es != null && es.currentSelectedGameObject == blocker.gameObject; }

        void SetShown(bool on) { blocker.gameObject.SetActive(on); window.gameObject.SetActive(on); }

        /// Says a line; done runs when it closes (clicked through or skipped). Lines queue behind the one up.
        public void Say(KrewSpeaker who, string text, Action done = null)
        {
            text = StripDraft(text);
            queue.Enqueue(new Line { Who = who, Text = text, Done = done });
            if (now == null) Next();
        }

        /// Feedback 9366bb2a: no line shows a "[Draft]" status tag, whatever its source text says. The text files keep their status.
        public static string StripDraft(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return text.Replace("[Draft]", "").Replace("[draft]", "").TrimStart();
        }

        void Next()
        {
            if (queue.Count == 0) { now = null; SetShown(false); return; }
            now = queue.Dequeue(); typed = 0f; full = now.Text.Length;
            nameText.text = Krew.Name(now.Who); nameText.transform.parent.GetComponent<Image>().color = Krew.Colour(now.Who);
            var tex = Resources.Load<Texture2D>(Krew.PortraitFolder + Krew.PortraitFile(now.Who));
            portrait.texture = tex; portrait.gameObject.SetActive(tex != null);
            initials.text = tex == null ? Krew.Initials(now.Who) : "";
            body.text = ""; SetShown(true);
            Intro.GlitchFx.On(window).Play(Intro.GlitchKind.In);   // kr0 2026-12-02: every Krew transmission glitches in, the brand glitch of the site
            var es = UnityEngine.EventSystems.EventSystem.current; if (es != null) es.SetSelectedGameObject(blocker.gameObject);   // Enter submits the line, never the button under it
            Feel.UiSfx.Play(Feel.Sfx.UiConfirm);
        }

        /// A click, Enter or Space: finish the typing, or close the line when it is all shown.
        public void Advance()
        {
            if (now == null) return;
            if ((int)typed < full) { typed = full; body.text = now.Text; return; }
            Close();
        }

        /// Shows the first n characters typed (captures step the typing by hand; Update types it in play).
        public void TypeTo(int n) { if (now == null) return; typed = Mathf.Clamp(n, 0, full); body.text = now.Text.Substring(0, (int)typed); }

        /// Esc: the line goes at once.
        public void Skip() { if (now != null) Close(); }

        void Close()
        {
            var done = now.Done; now = null;
            Next();
            done?.Invoke();
        }

        void Update()
        {
            if (now != null && (int)typed < full)
            {
                typed = Mathf.Min(full, typed + Time.unscaledDeltaTime * CharsPerSecond);
                body.text = now.Text.Substring(0, (int)typed);
            }
            var k = Keyboard.current;
            if (now != null && k != null && !Metr0niks.Feedback.FeedbackModal.OwnsKeys)   // the Esc that closes the feedback card does not also skip
            {
                if (k.escapeKey.wasPressedThisFrame) { EscFrame = Time.frameCount; Skip(); }
                else if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) && !BlockerSelected()) { EscFrame = Time.frameCount; Advance(); }   // the Enter that closes a line must not also press the screen behind (the city map launched a mission)   // the selected blocker takes Enter itself
            }
        }
    }
}
