using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Metr0niks.Feedback
{
    // The one feedback modal of every Metr0niks scene (kr0 2026-12-01: SailOut's card, shared). F2 on any keyboard or a typed ? (FeedbackHotkey's
    // guards), or a button calling Begin(), grabs the frame as shown (the scene hides its own tool overlays while Capturing), then opens the
    // card: the screenshot with an include toggle, pen marks in pink, cyan or yellow, an INCLUDE LOGS toggle (on: the scrubbed session log goes along), optional kind chips, a 500-character note, SEND and
    // CANCEL. While open the scene's Opened hook pauses it and uGUI input under the card is switched off. SEND posts a FeedbackReport through
    // FeedbackIntake: "Sent", or on desktop "Saved, sends when online" (the outbox), or on the web "Not sent (text kept)". Esc, F2 or CANCEL close it.
    public sealed class FeedbackModal : MonoBehaviour
    {
        public static FeedbackModal Instance { get; private set; }
        /// True while the frame is grabbed: hosts hide their own tool overlays.
        public static bool Capturing { get; private set; }
        public static bool IsOpen { get; private set; }
        /// The modal holds the keyboard: open, capturing, or closed this very frame (so the Esc that closed it opens nothing else).
        public static bool OwnsKeys => IsOpen || Capturing || closedFrame == Time.frameCount;
        static int closedFrame = -1;

        public const string SentLine = "Sent with the screenshot, your note, build, scene and system info.";
        public const string SentLineNoShot = "Sent with your note, build, scene and system info.";
        public const string LogsLine = " Logs too.";
        public const string Sent = "Sent", Saved = "Saved, sends when online", NotSent = "Not sent (text kept)", NotSaved = "Not saved (text kept)", Sending = "Sending...";
        public const float ToastSeconds = 4f;
        static readonly Color32[] Inks = { new Color32(255, 79, 154, 255), new Color32(92, 242, 255, 255), new Color32(255, 214, 64, 255) };
        static readonly string[] InkNames = { "PINK", "CYAN", "YELLOW" };

        // the open card
        Texture2D shot; Color32[] orig, pixels;
        public bool IncludeShot = true;
        /// INCLUDE LOGS (on by default, kr0 2026-12-01): the session log (FeedbackLogs) goes with the report.
        public bool IncludeLogs = true;
        public string Note = "", Kind = "";
        public int Ink;
        public bool Marked { get; private set; }
        public bool HasShot => shot != null;
        /// The card's status line: Sending..., Not sent (text kept); and the last outcome for tests.
        public string Status { get; private set; }
        public string Toast { get; private set; }
        float toastUntil;
        bool hasLast; float lastX, lastY;
        string sourceLine = "";

        // posts in flight: the card's own (closes on success) and console quick sends
        struct Pending { public int Id; public string Json; public int Card; }   // Card: the open id of the card that sent it, 0 for SendNow
        int openId;   // counts cards, so a late result never closes a newer one (review 5)
        readonly List<Pending> pending = new List<Pending>();
        public bool Busy => pending.Count > 0;

        bool opening; float openingSince;
        readonly List<EventSystem> muted = new List<EventSystem>();

        /// One modal for the whole run, on its own object that survives scene loads.
        public static FeedbackModal Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("FeedbackModal");
            if (Application.isPlaying) { DontDestroyOnLoad(go); go.hideFlags = HideFlags.HideInHierarchy; }
            else go.hideFlags = HideFlags.HideAndDontSave;
            return Instance = go.AddComponent<FeedbackModal>();   // EditMode runs no Awake on AddComponent
        }

        /// Opens the modal (a menu's SEND FEEDBACK button): grabs the frame, then shows the card.
        public static void Begin()
        {
            var m = Ensure();
            if (!IsOpen && !Capturing && !m.opening && m.isActiveAndEnabled) m.StartCoroutine(m.Grab());
        }

        /// A quick send with no card (a console's `feedback <kind> <note>` or `shot`): the frame with the overlays hidden, the note and the kind.
        public static void SendNow(string note, string kind = "")
        {
            var m = Ensure();
            if (m.isActiveAndEnabled && !Capturing) m.StartCoroutine(m.Quick(note, kind));
        }

        void Awake() { if (Instance != null && Instance != this) { Destroy(this); return; } Instance = this; }
        void OnDestroy()
        {
            if (Instance != this) return;
            if (IsOpen) Close();
            Instance = null; Capturing = false; IsOpen = false; closedFrame = -1; Unhook(); KillShot();   // gone: it owns no key this frame either
        }

        /// Destroys the modal and clears its statics. EditMode tests call it: DestroyImmediate runs no OnDestroy there, so an open card would leak into the next test.
        public static void DestroyNow()
        {
            if (Instance != null) { var m = Instance; m.Unhook(); m.KillShot(); m.MuteUgui(false); if (Application.isPlaying) Destroy(m.gameObject); else DestroyImmediate(m.gameObject); }
            ResetStatics();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Instance = null; Capturing = false; IsOpen = false; closedFrame = -1; }

        // ---- keys

        // ? arrives as typed text (Keyboard.onTextInput), so any layout's ? works, wherever the key sits
        Keyboard hooked; bool typedQuestion;
        void Hook(Keyboard k)
        {
            if (hooked == k) return;
            Unhook();
            hooked = k;
            if (hooked != null) hooked.onTextInput += OnText;
        }
        void Unhook() { if (hooked != null) hooked.onTextInput -= OnText; hooked = null; }
        void OnText(char c) { if (c == '?') typedQuestion = true; }
        void OnDisable() { Unhook(); if (Capturing) Capturing = false; opening = false; }

        void Update()
        {
            Hook(Keyboard.current);
            bool f2 = FeedbackHotkey.AnyF2();
            bool q = typedQuestion; typedQuestion = false;
            bool blocked = FeedbackSource.IsBlocked;
            HealStuck();
            if (IsOpen)
            {
                var k = Keyboard.current;
                if ((k != null && k.escapeKey.wasPressedThisFrame) || f2) Close();
            }
            else if (FeedbackHotkey.WantsF2(f2, blocked) || (q && FeedbackHotkey.Wants('?', FeedbackHotkey.TextFieldFocused(), blocked, IsOpen))) Begin();
            Poll();
        }

        // A grab whose coroutine was stopped part way (its object switched off, an exception in a hook) would leave F2 dead until a restart:
        // after StuckAfter seconds with no card it lets go.
        void HealStuck()
        {
            float since = Time.unscaledTime - openingSince;
            if (FeedbackHotkey.Stuck(opening, Capturing && since < FeedbackHotkey.StuckAfter, IsOpen, false, since))
            {
                opening = false; Capturing = false;
                Debug.LogWarning("[Feedback] the hotkey was stuck: reset");
            }
        }

        // ---- open and close

        IEnumerator Grab()
        {
            opening = true; openingSince = Time.unscaledTime;
            Texture2D tex = null;
            try
            {
                Capturing = true;
                yield return null;                         // the scene hides its overlays this frame
                yield return new WaitForEndOfFrame();
                tex = FeedbackShot.Capture();
            }
            finally { Capturing = false; }                 // the screen comes back whatever happens
            opening = false;
            Open(FeedbackShot.Fit(tex));
        }

        /// Shows the card on this picture (null: no screenshot); it owns the texture from here. Grab calls it; tests call it directly.
        public void Open(Texture2D picture)
        {
            if (IsOpen) Close();
            KillShot();
            shot = picture;
            orig = shot != null ? shot.GetPixels32() : null; pixels = orig != null ? (Color32[])orig.Clone() : null;
            Note = ""; Kind = ""; IncludeShot = true; IncludeLogs = true; Marked = false; hasLast = false; Status = null; openId++;
            sourceLine = FeedbackSource.SourceLine(FeedbackSource.GameId, FeedbackSource.Scene, FeedbackSource.LevelNow, FeedbackSource.BuildNow);
            IsOpen = true;
            MuteUgui(true);
            FeedbackSource.RaiseOpened();
        }

        /// "<game> · <scene> · <level> · build <build>" as the open card shows it.
        public string SourceLine => sourceLine;

        /// CANCEL, Esc or F2: the card goes, the scene resumes. The note is dropped.
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false; closedFrame = Time.frameCount;
            KillShot(); Status = null;
            GUIUtility.keyboardControl = 0;   // the note's focus goes with the card (a stale focus would block a scene's ? check)
            MuteUgui(false);
            FeedbackSource.RaiseClosed();
        }

        void KillShot()
        {
            if (shot != null) { if (Application.isPlaying) Destroy(shot); else DestroyImmediate(shot); }
            shot = null; orig = pixels = null;
        }

        // IMGUI draws over uGUI, but uGUI would still take the clicks and the Enter under the card: its EventSystems are off while it is open.
        void MuteUgui(bool on)
        {
            if (on)
            {
                foreach (var es in FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) if (es.enabled) { es.enabled = false; muted.Add(es); }
                return;
            }
            foreach (var es in muted) if (es != null) es.enabled = true;
            muted.Clear();
        }

        // ---- send

        /// SEND: posts the card. The outcome comes through Poll.
        public void Send()
        {
            if (!IsOpen || CardSending) return;
            string png = null;
            if (IncludeShot && shot != null) { try { png = Convert.ToBase64String(shot.EncodeToPNG()); } catch (Exception) { png = null; } }
            Post(Build(Note, Kind, png, IncludeShot && png != null, Marked, IncludeLogs ? FeedbackLogs.Collect() : null), true);
        }

        /// The report body as SEND would post it now.
        public static string Build(string note, string kind, string pngBase64, bool includeShot, bool marked, string logs = null)
        {
            return new FeedbackReport
            {
                Game = FeedbackSource.GameId, Scene = FeedbackSource.Scene, Build = FeedbackSource.BuildNow, Level = FeedbackSource.LevelNow,
                Platform = Application.platform.ToString(), Uid = FeedbackSource.UidNow, Kind = kind ?? "", Text = note ?? "",
                SystemText = FeedbackSource.SystemNow, Context = FeedbackSource.ContextNow, Shot = pngBase64 ?? "", IncludeShot = includeShot, Marked = marked, Logs = logs ?? "",
            }.ToJson();
        }

        bool CardSending => pending.Exists(p => p.Card == openId && p.Card != 0);

        void Post(string json, bool card)
        {
            int id = FeedbackIntake.Post(json);
            if (id > 0) { pending.Add(new Pending { Id = id, Json = json, Card = card ? openId : 0 }); if (card) Status = Sending; return; }
            Failed(json, card);
        }

        void Failed(string json, bool card)
        {
            if (FeedbackIntake.Queues)
            {
                if (FeedbackIntake.Queue(json)) { Done(Saved, card); return; }
                SetStatus(NotSaved, card); if (!card) ShowToast(NotSaved);
                return;
            }
            SetStatus(NotSent, card); if (!card) ShowToast("Not sent");   // the card stays open with its text
        }

        // a result that is not the open card's (SendNow, a cancelled card) leaves the open card's status line alone
        void SetStatus(string word, bool card) { if (card || !IsOpen) Status = word; }

        void Done(string word, bool card)
        {
            if (card) Close();                             // Close clears Status, so the outcome is set after it
            SetStatus(word, card); ShowToast(word);
        }

        /// Reads the posts in flight (every frame; tests call it after Send).
        public void Poll()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                var p = pending[i]; int st = FeedbackIntake.Status(p.Id);
                if (st == 0) continue;
                pending.RemoveAt(i);
                bool mine = p.Card != 0 && p.Card == openId && IsOpen;   // a card cancelled while sending: its result only toasts
                if (st == 1) Done(Sent, mine);
                else Failed(p.Json, mine);
            }
        }

        public void ShowToast(string s) { Toast = s; toastUntil = Time.unscaledTime + ToastSeconds; }

        IEnumerator Quick(string note, string kind)
        {
            Texture2D tex = null;
            try
            {
                Capturing = true;
                yield return null;
                yield return new WaitForEndOfFrame();
                tex = FeedbackShot.Capture();
            }
            finally { Capturing = false; }
            tex = FeedbackShot.Fit(tex);
            string png = null;
            if (tex != null) { try { png = Convert.ToBase64String(tex.EncodeToPNG()); } catch (Exception) { } Destroy(tex); }
            Post(Build(note, kind, png, png != null, false, FeedbackLogs.Collect()), false);
            if (pending.Count > 0) ShowToast(Sending);
        }

        // ---- pen

        public void ClearMarks()
        {
            if (shot == null || orig == null) return;
            pixels = (Color32[])orig.Clone(); shot.SetPixels32(pixels); shot.Apply(false); Marked = false;
        }

        /// One pen stroke on the picture in its pixels (row 0 at the bottom).
        public void Mark(float x0, float y0, float x1, float y1)
        {
            if (shot == null || pixels == null) return;
            if (FeedbackShot.Stamp(pixels, shot.width, shot.height, x0, y0, x1, y1, FeedbackShot.PenRadius(shot.width), Inks[Mathf.Clamp(Ink, 0, Inks.Length - 1)]))
            {
                shot.SetPixels32(pixels); shot.Apply(false); Marked = true;
            }
        }

        // ---- the card

        void OnGUI()
        {
            if (Capturing) return;
            GUI.depth = -1000;
            bool toast = Time.unscaledTime < toastUntil && !string.IsNullOrEmpty(Toast);
            if (!IsOpen && !toast) return;
            var oldMatrix = GUI.matrix;
            var sz = FeedbackStyle.Begin();
            if (toast && !IsOpen)
            {
                var r = new Rect(20, sz.y - 70, Mathf.Min(sz.x - 40, 900), 50);
                FeedbackStyle.Fill(r, new Color(0.04f, 0.03f, 0.08f, 0.85f));
                FeedbackStyle.Text(new Rect(r.x + 16, r.y, r.width - 32, r.height), "<color=#5cf2ff>Feedback: " + Toast + "</color>");
            }
            if (IsOpen) Card(sz);
            GUI.matrix = oldMatrix;
        }

        void Card(Vector2 sz)
        {
            if (Note == null) Note = "";
            FeedbackStyle.Fill(new Rect(0, 0, sz.x, sz.y), FeedbackStyle.Dim);
            var card = new Rect(sz.x / 2f - 520, sz.y / 2f - 400, 1040, 800);
            FeedbackStyle.Card(card);
            FeedbackStyle.Text(new Rect(card.x + 30, card.y + 14, 600, 70), "SEND FEEDBACK", FeedbackStyle.Title);
            FeedbackStyle.Text(new Rect(card.x + 640, card.y + 14, 370, 70), "<color=#9aa3b8>F2 or Esc closes</color>", FeedbackStyle.SmallRight);

            float rx = card.x + 660;
            if (shot != null)
            {
                // the picture at its own aspect inside 600 x 330
                float w = 600, h = w * shot.height / shot.width;
                if (h > 330) { h = 330; w = h * shot.width / shot.height; }
                var tr = new Rect(card.x + 30, card.y + 90, w, h);
                FeedbackStyle.Fill(new Rect(tr.x - 3, tr.y - 3, tr.width + 6, tr.height + 6), IncludeShot ? FeedbackStyle.Ink : FeedbackStyle.Grey);
                var pc = GUI.color; if (!IncludeShot) GUI.color = new Color(1, 1, 1, 0.25f);
                GUI.DrawTexture(tr, shot, ScaleMode.StretchToFill, false);
                GUI.color = pc;
                if (IncludeShot) Pen(tr);
                if (FeedbackStyle.Chip(new Rect(rx, card.y + 90, 350, 52), (IncludeShot ? "[x]" : "[  ]") + " INCLUDE SCREENSHOT", IncludeShot)) IncludeShot = !IncludeShot;
                if (IncludeShot)
                {
                    FeedbackStyle.Text(new Rect(rx, card.y + 150, 350, 40), "<b>Mark it</b>: drag on the shot");
                    for (int i = 0; i < Inks.Length; i++)
                        if (FeedbackStyle.Chip(new Rect(rx + i * 118, card.y + 192, 108, 46), InkNames[i], Ink == i)) Ink = i;
                    if (Marked && FeedbackStyle.Button(new Rect(rx, card.y + 248, 230, 46), "CLEAR MARKS", FeedbackStyle.Dark, 20)) ClearMarks();
                }
            }
            else FeedbackStyle.Text(new Rect(card.x + 30, card.y + 100, 600, 60), "<color=#ff4f9a>no screenshot (the frame read blank)</color>");

            bool withShot = IncludeShot && shot != null;
            if (FeedbackStyle.Chip(new Rect(rx, card.y + 304, 350, 46), (IncludeLogs ? "[x]" : "[  ]") + " INCLUDE LOGS", IncludeLogs)) IncludeLogs = !IncludeLogs;
            FeedbackStyle.Text(new Rect(rx, card.y + 360, 350, 76), (withShot ? SentLine : SentLineNoShot) + (IncludeLogs ? LogsLine : "") + "\n<b>" + Esc(sourceLine) + "</b>", FeedbackStyle.Caption);

            var kinds = FeedbackSource.Kinds ?? FeedbackSource.DefaultKinds;
            if (kinds.Length > 0)
            {
                FeedbackStyle.Text(new Rect(card.x + 30, card.y + 440, 300, 40), "<b>Kind</b> (optional)");
                float gap = 12, cw = Mathf.Min(180, (980 - gap * (kinds.Length - 1)) / kinds.Length);
                for (int i = 0; i < kinds.Length; i++)
                    if (FeedbackStyle.Chip(new Rect(card.x + 30 + i * (cw + gap), card.y + 482, cw, 52), (kinds[i] ?? "").ToUpperInvariant(), Kind == kinds[i])) Kind = Kind == kinds[i] ? "" : kinds[i];
            }
            FeedbackStyle.Text(new Rect(card.x + 30, card.y + 545, 400, 40), "<b>What did you see?</b>");
            FeedbackStyle.Text(new Rect(card.x + 700, card.y + 545, 310, 40), $"<color=#9aa3b8>{Note.Length}/{FeedbackReport.MaxText}</color>", FeedbackStyle.LabelRight);
            // Up and Down in the note crashed the Editor natively (2026-12-02, kr0: SIGSEGV in TextSelectionService::MoveUp from GUI.TextArea, Unity 6.6),
            // and the player has the same native code: the arrows are eaten before the box sees them (no line-up and line-down in a short note).
            var ke = Event.current;
            if (ke.type == EventType.KeyDown && BlocksNoteKey(ke.keyCode) && GUI.GetNameOfFocusedControl() == "fb-note") ke.Use();
            GUI.SetNextControlName("fb-note");
            var prev = GUI.backgroundColor; GUI.backgroundColor = FeedbackStyle.NoteBg;
            Note = GUI.TextArea(new Rect(card.x + 30, card.y + 585, 980, 115), Note ?? "", FeedbackReport.MaxText, FeedbackStyle.Field);
            GUI.backgroundColor = prev;
            if (GUI.GetNameOfFocusedControl() == "") GUI.FocusControl("fb-note");

            bool sending = CardSending;
            if (FeedbackStyle.Button(new Rect(card.x + 30, card.y + 715, 300, 70), sending ? "SENDING" : "SEND", sending ? FeedbackStyle.Grey : FeedbackStyle.Pink, 36) && !sending) Send();
            if (FeedbackStyle.Button(new Rect(card.x + 350, card.y + 715, 300, 70), "CANCEL", FeedbackStyle.Dark, 34)) Close();
            if (!string.IsNullOrEmpty(Status)) FeedbackStyle.Text(new Rect(card.x + 670, card.y + 715, 340, 70), "<color=#ff4f9a>" + Status + "</color>");
        }

        /// <summary>Keys the note box never sees: the vertical caret moves that crash Unity's native text selection.</summary>
        public static bool BlocksNoteKey(KeyCode k) => k == KeyCode.UpArrow || k == KeyCode.DownArrow || k == KeyCode.PageUp || k == KeyCode.PageDown;

        static string Esc(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");

        // Pen strokes on the screenshot itself (what is sent is what the player marked).
        void Pen(Rect tr)
        {
            var e = Event.current;
            if (e.type == EventType.MouseUp) { hasLast = false; return; }
            if ((e.type != EventType.MouseDown && e.type != EventType.MouseDrag) || e.button != 0 || !tr.Contains(e.mousePosition)) return;
            float px = (e.mousePosition.x - tr.x) / tr.width * shot.width, py = (1f - (e.mousePosition.y - tr.y) / tr.height) * shot.height;
            bool fresh = e.type == EventType.MouseDown || !hasLast;
            Mark(fresh ? px : lastX, fresh ? py : lastY, px, py);
            lastX = px; lastY = py; hasLast = true;
            e.Use();
        }
    }
}
