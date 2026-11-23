using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace Hardlight.Lab
{
    // The Showroom's menu, in UI Toolkit so it can be drawn to a RenderTexture and looked at. A slim column at the left (about 26% of
    // the width) holds Assets, Animations, View and Notes; a bar at the bottom holds the keys. Sizes are px in the panel; the panel
    // scales with the screen height (PanelScale), so text is 20 px at 1080p and never under 18 px on screen.
    public sealed class ShowroomUi
    {
        public const float ColumnFraction = 0.26f, MinScale = 0.9f, RowH = 34f, Font = 20f, SmallFont = 20f, HelpH = 64f;
        public static readonly Color PanelBg = new Color(0.06f, 0.065f, 0.085f, 1f), ListBg = new Color(0.1f, 0.11f, 0.15f, 1f),
            Btn = new Color(0.17f, 0.18f, 0.25f, 1f), BtnHover = new Color(0.27f, 0.29f, 0.4f, 1f), Accent = new Color(1f, 0.62f, 0.2f, 1f),
            Ink = new Color(0.94f, 0.95f, 0.98f, 1f), Dim = new Color(0.74f, 0.77f, 0.86f, 1f);

        public readonly ShowroomApp App;
        public PanelSettings Settings { get; private set; }
        public UIDocument Doc { get; private set; }
        public VisualElement Root, Column, HelpBar, NoteBox;
        public ScrollView Assets, Clips;
        public Label Info, Status, TimeLabel, SpeedLabel, TurnLabel, Approx, Title;
        public Scrub ScrubBar, TurnBar;
        public TextField Note;
        public readonly List<VisualElement> AssetRows = new List<VisualElement>(), ClipRows = new List<VisualElement>();
        public readonly Dictionary<string, Label> Buttons = new Dictionary<string, Label>();
        public readonly List<Label> ScaleLabels = new List<Label>();
        Label playBtn, loopBtn, screenshotBtn, skinBtn;
        VisualElement clipBlock, clipControls;
        readonly Dictionary<Label, Func<bool>> lit = new Dictionary<Label, Func<bool>>();

        public ShowroomUi(ShowroomApp app)
        {
            App = app;
            Settings = ScriptableObject.CreateInstance<PanelSettings>();
            Settings.name = "ShowroomPanel";
            Settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            Settings.clearColor = false; Settings.sortingOrder = 100;
            EnsureEventSystem(app.transform);
            var go = new GameObject("ShowroomUI"); go.transform.SetParent(app.transform, false);
            go.SetActive(false);
            Doc = go.AddComponent<UIDocument>();
            Doc.panelSettings = Settings;
            go.SetActive(true);
            Root = Doc.rootVisualElement;
            Root.focusable = false;
            // Prevent Space/Enter from triggering UI Toolkit NavigationSubmit on buttons (e.g. Sandbox).
            Root.RegisterCallback<NavigationSubmitEvent>(e => { if (!Typing) e.StopPropagation(); }, TrickleDown.TrickleDown);
            UpdateScale();
            Build();
        }

        // UI Toolkit takes pointer and keyboard events through an EventSystem with the Input System module (as HlRunner's HUD does).
        static void EnsureEventSystem(Transform parent)
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.SetActive(false);
            es.AddComponent<EventSystem>();
            var ui = es.AddComponent<InputSystemUIInputModule>();
            if (ui.actionsAsset == null || ui.point == null || ui.point.action == null) ui.AssignDefaultActions();
            es.transform.SetParent(parent, false);
            es.SetActive(true);
        }

        // ---- scale
        public float TargetHeight => Settings.targetTexture != null ? Settings.targetTexture.height : Screen.height;
        public float TargetWidth => Settings.targetTexture != null ? Settings.targetTexture.width : Screen.width;
        public static float ScaleFor(float height) => Mathf.Max(MinScale, height / 1080f);
        public float PanelScale => Settings.scale;
        public void UpdateScale() { float s = ScaleFor(TargetHeight); if (!Mathf.Approximately(Settings.scale, s)) Settings.scale = s; }
        // What a text element's size is on screen, in pixels.
        public float PixelFont(VisualElement e) => e.resolvedStyle.fontSize * PanelScale;

        // ---- small builders
        static StyleColor C(Color c) => new StyleColor(c);

        static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r; e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
        }

        static void Pad(VisualElement e, float v, float h)
        {
            e.style.paddingTop = v; e.style.paddingBottom = v; e.style.paddingLeft = h; e.style.paddingRight = h;
        }

        static Label Text(string text, float size, Color color, bool bold = false, bool wrap = true)
        {
            var l = new Label(text);
            l.style.fontSize = size; l.style.color = C(color);
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            l.enableRichText = true; l.pickingMode = PickingMode.Ignore;
            return l;
        }

        // A clickable text button; `on` (optional) says when it is lit.
        Label Button(string text, Action click, Func<bool> on = null, float grow = 0)
        {
            var b = Text(text, Font, Ink, false, false);
            b.pickingMode = PickingMode.Position;
            b.focusable = false;
            b.style.backgroundColor = C(Btn); Radius(b, 4); Pad(b, 4, 10);
            b.style.unityTextAlign = TextAnchor.MiddleCenter; b.style.height = 36; b.style.marginRight = 6; b.style.marginBottom = 6;
            b.style.flexGrow = grow; b.style.flexShrink = 1;
            b.RegisterCallback<PointerEnterEvent>(_ => { if (on == null || !on()) b.style.backgroundColor = C(BtnHover); });
            b.RegisterCallback<PointerLeaveEvent>(_ => { if (on == null || !on()) b.style.backgroundColor = C(Btn); });
            b.RegisterCallback<ClickEvent>(_ => { click(); if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null); });
            if (on != null) lit[b] = on;
            return b;
        }

        static VisualElement LabeledBar(Label label, VisualElement bar)
        {
            var r = new VisualElement(); r.style.flexDirection = FlexDirection.Row; r.style.alignItems = Align.Center; r.style.flexShrink = 0; r.style.height = 36;
            r.Add(label); r.Add(bar); return r;
        }

        static VisualElement Row() { var r = new VisualElement(); r.style.flexDirection = FlexDirection.Row; r.style.flexWrap = Wrap.Wrap; r.style.flexShrink = 0; return r; }

        static ScrollView List()
        {
            var s = new ScrollView(ScrollViewMode.Vertical);
            s.style.backgroundColor = C(ListBg);       // (no rounded corners: a rounded box that clips its children draws white in a RenderTexture)
            s.style.flexGrow = 1; s.style.flexBasis = 0; s.style.minHeight = 3 * RowH + 4; s.style.marginBottom = 4;
            s.verticalScrollerVisibility = ScrollerVisibility.Auto; s.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            s.mouseWheelScrollSize = RowH * 2;
            // the default theme is not loaded, so the clipping and the bar layout the theme would give are set here
            s.style.overflow = Overflow.Hidden; s.contentViewport.style.overflow = Overflow.Hidden; s.contentViewport.style.flexGrow = 1; s.contentViewport.style.flexShrink = 1;
            s.contentContainer.style.flexShrink = 0;
            var both = s.Q(className: "unity-scroll-view__content-and-vertical-scroll-container"); if (both != null) both.style.flexDirection = FlexDirection.Row;
            var sc = s.verticalScroller; sc.style.width = 14; sc.style.flexShrink = 0; sc.style.backgroundColor = C(new Color(0.07f, 0.075f, 0.1f));
            sc.lowButton.style.display = DisplayStyle.None; sc.highButton.style.display = DisplayStyle.None;
            sc.slider.style.flexGrow = 1; sc.slider.style.width = 14;
            var dr = sc.slider.Q(className: "unity-base-slider__dragger"); if (dr != null) { dr.style.backgroundColor = C(Accent); dr.style.width = 8; dr.style.left = 3; Radius(dr, 4); }
            var tr = sc.slider.Q(className: "unity-base-slider__tracker"); if (tr != null) tr.style.backgroundColor = C(new Color(0, 0, 0, 0));
            return s;
        }

        VisualElement ListRow(string text, Action click)
        {
            var r = Text(text, Font, Ink, false, false);
            r.pickingMode = PickingMode.Position;
            r.style.height = RowH; r.style.flexShrink = 0; Pad(r, 0, 12); r.style.unityTextAlign = TextAnchor.MiddleLeft;
            r.style.overflow = Overflow.Hidden; r.style.textOverflow = TextOverflow.Ellipsis;
            r.RegisterCallback<ClickEvent>(_ => click());
            return r;
        }

        // ---- the tree
        void Build()
        {
            Root.pickingMode = PickingMode.Ignore;
            Root.style.position = Position.Absolute; Root.style.left = 0; Root.style.top = 0; Root.style.right = 0; Root.style.bottom = 0;

            Column = new VisualElement { name = "column" };
            Column.style.position = Position.Absolute; Column.style.left = 0; Column.style.top = 0; Column.style.bottom = HelpH;
            Column.style.width = Length.Percent(ColumnFraction * 100f); Column.style.minWidth = 300;
            Column.style.backgroundColor = C(PanelBg); Pad(Column, 10, 12); Column.style.flexDirection = FlexDirection.Column;
            Root.Add(Column);

            Title = Text("Metr<color=#ff4f9a>0</color>niks Showroom", 26, Ink, true, false); Title.style.flexShrink = 0; Title.style.marginBottom = 4;
            Column.Add(Title);

            Column.Add(Section("ASSETS"));
            Assets = List(); Assets.style.flexGrow = 3; Column.Add(Assets);
            Info = Text("", SmallFont, Dim); Info.style.flexShrink = 0; Info.style.marginTop = 2; Info.style.marginBottom = 2; Info.style.minHeight = SmallFont * 3.6f;
            Column.Add(Info);

            Column.Add(Section("ANIMATIONS"));
            clipBlock = new VisualElement(); clipBlock.style.flexGrow = 2; clipBlock.style.flexBasis = 0; clipBlock.style.flexDirection = FlexDirection.Column; clipBlock.style.minHeight = 3 * RowH + 4 + SmallFont * 1.4f;
            Column.Add(clipBlock);
            Clips = List(); Clips.style.flexGrow = 1; clipBlock.Add(Clips);
            Approx = Text("", SmallFont, Dim); Approx.style.flexShrink = 0; Approx.style.minHeight = SmallFont * 1.3f; clipBlock.Add(Approx);

            clipControls = new VisualElement(); clipControls.style.flexShrink = 0; Column.Add(clipControls);
            var r1 = Row();
            playBtn = Button("Pause", () => App.TogglePlay(), null, 1);
            r1.Add(playBtn);
            r1.Add(Button("<", () => App.Anim.Step(-1), null, 1));
            r1.Add(Button(">", () => App.Anim.Step(1), null, 1));
            loopBtn = Button("Loop", () => App.Anim.Loop = !App.Anim.Loop, () => App.Anim.Loop, 1);
            r1.Add(loopBtn);
            clipControls.Add(r1);
            var r2 = Row();
            foreach (float s in new[] { 0.25f, 0.5f, 1f, 2f })
            {
                float sp = s;
                r2.Add(Button(sp.ToString("0.##", CultureInfo.InvariantCulture) + "x", () => App.Anim.Speed = sp, () => Mathf.Approximately(App.Anim.Speed, sp), 1));
            }
            clipControls.Add(r2);
            TimeLabel = Text("", SmallFont, Ink, false, false); TimeLabel.style.width = 128; TimeLabel.style.flexShrink = 0;
            ScrubBar = new Scrub(v => App.Anim.Hold(v * App.Anim.CurrentClip.Length)); ScrubBar.style.flexGrow = 1;
            clipControls.Add(LabeledBar(TimeLabel, ScrubBar));
            TurnLabel = Text("", SmallFont, Ink, false, false); TurnLabel.style.width = 128; TurnLabel.style.flexShrink = 0;
            TurnBar = new Scrub(v => App.Anim.Turn = v * 360f); TurnBar.style.flexGrow = 1;
            clipControls.Add(LabeledBar(TurnLabel, TurnBar));


            var v1 = Row();
            v1.Add(Button("Spin", () => App.Cam.AutoRotate = !App.Cam.AutoRotate, () => App.Cam.AutoRotate, 1));
            v1.Add(Button("Tripo", () => App.ToggleTripo(), () => Hardlight.Runtime.TripoKit.Enabled, 1));
            skinBtn = Button("Skin: P1", () => App.CycleSkin(), () => App.SkinIndex > 0, 1); v1.Add(skinBtn);
            v1.Add(Button("Pole", () => App.ShowScale = !App.ShowScale, () => App.ShowScale, 1));
            v1.Add(Button("Grid", () => App.ShowGrid = !App.ShowGrid, () => App.ShowGrid, 1));
            v1.style.flexShrink = 0; Column.Add(v1);
            foreach (var b in v1.Children()) Buttons[((Label)b).text] = (Label)b;

            var n1 = Row();
            n1.Add(Button("Note", () => App.ToggleNote(), () => App.NoteOpen, 1));
            screenshotBtn = Button("Shot", () => App.RequestShot(), null, 1); n1.Add(screenshotBtn);
            n1.Add(Button("Sandbox", () => App.OpenSandbox(), null, 1));
            n1.Add(Button("Hide", () => App.PanelShown = false, null, 1));
            n1.style.flexShrink = 0; Column.Add(n1);
            foreach (var b in n1.Children()) Buttons[((Label)b).text] = (Label)b;
            Status = Text("", SmallFont, Dim, false, false); Status.style.flexShrink = 0; Status.style.overflow = Overflow.Hidden; Status.style.textOverflow = TextOverflow.Ellipsis;
            Column.Add(Status);

            // the bar of keys, two lines that wrap
            HelpBar = new VisualElement { name = "help" };
            HelpBar.style.position = Position.Absolute; HelpBar.style.left = 0; HelpBar.style.right = 0; HelpBar.style.bottom = 0; HelpBar.style.height = HelpH;
            HelpBar.style.backgroundColor = C(new Color(0.045f, 0.05f, 0.065f, 1f)); Pad(HelpBar, 6, 12); HelpBar.style.overflow = Overflow.Hidden;
            var help = Text("<b>Keys</b>  Up/Down asset · Left/Right animation · Space play · , . frame · [ ] speed · drag orbit · wheel zoom · middle drag or WASD pan · F focus · R spin · T Tripo · Tab panel · F2 note · F12 shot · F10 sandbox",
                SmallFont, Ink);
            HelpBar.Add(help);
            Root.Add(HelpBar);

            // the note box
            NoteBox = new VisualElement { name = "note" };
            NoteBox.style.position = Position.Absolute; NoteBox.style.left = Length.Percent(ColumnFraction * 100f + 2); NoteBox.style.right = Length.Percent(2);
            NoteBox.style.bottom = HelpH + 10; NoteBox.style.backgroundColor = C(PanelBg); Pad(NoteBox, 10, 12); Radius(NoteBox, 6);
            NoteBox.style.display = DisplayStyle.None;
            var nt = Text("Note", Font, Accent, true); nt.name = "noteTitle"; NoteBox.Add(nt);
            Note = new TextField { multiline = true, value = ShowroomApp.Draft };
            Note.style.minHeight = 130; Note.style.marginBottom = 6;
            Note.style.fontSize = Font; Note.style.color = C(Ink);
            var input = Note.Q(TextField.textInputUssName);
            if (input != null) { input.style.backgroundColor = C(ListBg); input.style.color = C(Ink); input.style.fontSize = Font; input.style.whiteSpace = WhiteSpace.Normal; Pad(input, 6, 8); input.style.minHeight = 130; }
            Note.RegisterValueChangedCallback(e => ShowroomApp.Draft = e.newValue);
            NoteBox.Add(Note);
            var nr = Row();
            nr.Add(Button("Screenshot", () => App.WithShot = !App.WithShot, () => App.WithShot, 1));
            nr.Add(Button("Save", () => App.SaveNote(), null, 1));
            nr.Add(Button("Cancel (Esc)", () => App.NoteOpen = false, null, 1));
            NoteBox.Add(nr);
            Root.Add(NoteBox);

            // 1, 2, 4 and 8 m on the pole
            foreach (int m in new[] { 1, 2, 4, 8 })
            {
                var l = Text(m + " m", SmallFont, Ink, true, false);
                l.style.position = Position.Absolute; l.style.backgroundColor = C(new Color(0, 0, 0, 0.55f)); Pad(l, 1, 6); Radius(l, 3);
                Root.Add(l); ScaleLabels.Add(l);
            }
        }

        static Label Section(string text)
        {
            var l = Text(text, Font, Accent, true, false);
            l.style.marginTop = 6; l.style.marginBottom = 2; l.style.flexShrink = 0;
            return l;
        }

        // ---- lists
        public void RebuildAssets(List<ShowEntry> entries)
        {
            Assets.Clear(); AssetRows.Clear();
            for (int i = 0; i < entries.Count; i++)
            {
                int k = i;
                var r = ListRow(entries[i].Name, () => App.Select(k));
                r.name = "asset" + i;
                Assets.Add(r); AssetRows.Add(r);
            }
        }

        public void RebuildClips(LabAnim.Clip[] clips, bool animated)
        {
            Clips.Clear(); ClipRows.Clear();
            clipBlock.style.display = DisplayStyle.Flex;
            if (!animated)
            {
                var l = Text("One static mesh: no animation. The first four assets are animated.", SmallFont, Dim); l.style.paddingLeft = 12; l.style.paddingTop = 8;
                Clips.Add(l);
                return;
            }
            for (int i = 0; i < clips.Length; i++)
            {
                int k = i;
                var r = ListRow(clips[i].Name, () => App.SelectClip(k));
                r.name = "clip" + i;
                Clips.Add(r); ClipRows.Add(r);
            }
        }

        static void Mark(VisualElement r, bool on)
        {
            r.style.backgroundColor = C(on ? Accent : new Color(0, 0, 0, 0));
            r.style.color = C(on ? Color.black : Ink);
            r.style.unityFontStyleAndWeight = on ? FontStyle.Bold : FontStyle.Normal;
        }

        // ---- per frame
        public void Refresh()
        {
            UpdateScale();
            Column.style.display = App.PanelShown ? DisplayStyle.Flex : DisplayStyle.None;
            NoteBox.style.display = App.NoteOpen ? DisplayStyle.Flex : DisplayStyle.None;
            bool animated = App.Entries[App.Selected].Animated;
            for (int i = 0; i < AssetRows.Count; i++) Mark(AssetRows[i], i == App.Selected);
            for (int i = 0; i < ClipRows.Count; i++) Mark(ClipRows[i], i == App.Anim.ClipIndex);
            clipControls.style.display = animated ? DisplayStyle.Flex : DisplayStyle.None;
            Approx.style.display = animated ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var kv in lit) { bool on = kv.Value(); kv.Key.style.backgroundColor = C(on ? Accent : Btn); kv.Key.style.color = C(on ? Color.black : Ink); }
            if (animated)
            {
                var c = App.Anim.CurrentClip;
                playBtn.text = App.Anim.Playing ? "Pause" : "Play";
                TimeLabel.text = $"{App.Anim.ClipTime:0.00} / {c.Length:0.#} s";
                ScrubBar.Value = App.Anim.ClipTime / c.Length;
                TurnLabel.text = $"Turn {App.Anim.Turn:0}";
                TurnBar.Value = App.Anim.Turn / 360f;
                Approx.text = c.Exact ? "Held: exact at this time." : "Held: approximate (gait).";
            }
            Info.text = App.InfoText();
            Status.text = App.Status;
            Buttons["Tripo"].SetEnabled(animated);
            skinBtn.text = App.SkinLabel;
            skinBtn.SetEnabled(animated && App.Anim.Kind == LabAnim.RigKind.Mech);
            screenshotBtn.text = App.Busy ? "Shot..." : "Shot";
            PositionScaleLabels();
        }

        void PositionScaleLabels()
        {
            var cam = App.Camera;
            float colRight = App.PanelShown ? Column.worldBound.xMax : 0f;
            for (int i = 0; i < ScaleLabels.Count; i++)
            {
                int m = i == 0 ? 1 : i == 1 ? 2 : i == 2 ? 4 : 8;
                var l = ScaleLabels[i];
                var sp = cam.WorldToScreenPoint(ShowroomApp.PolePos + new Vector3(0.9f, m, 0));
                var pp = RuntimePanelUtils.ScreenToPanel(Doc.rootVisualElement.panel, new Vector2(sp.x, TargetHeight - sp.y));
                bool ok = App.ShowScale && sp.z > 0 && pp.x > colRight + 4 && pp.x < Root.worldBound.xMax - 60 && pp.y > 4 && pp.y < Root.worldBound.yMax - HelpH - 30;
                l.style.display = ok ? DisplayStyle.Flex : DisplayStyle.None;
                if (ok) { l.style.left = pp.x; l.style.top = pp.y - 12; }
            }
        }

        // ---- pointer
        // The screen position (pixels, origin bottom left) in panel units, origin top left.
        public Vector2 ToPanel(Vector2 screen) => new Vector2(screen.x / PanelScale, (TargetHeight - screen.y) / PanelScale);
        public Vector2 ToScreen(Vector2 panelPos) => new Vector2(panelPos.x * PanelScale, TargetHeight - panelPos.y * PanelScale);

        public bool OverUi(Vector2 screen)
        {
            var p = ToPanel(screen);
            if (App.PanelShown && Column.worldBound.Contains(p)) return true;
            if (HelpBar.worldBound.Contains(p)) return true;
            if (App.NoteOpen && NoteBox.worldBound.Contains(p)) return true;
            return false;
        }

        public bool Typing
        {
            get
            {
                var f = Root.panel?.focusController?.focusedElement as VisualElement;
                return f != null && Note != null && (f == Note || Note.Contains(f));
            }
        }

        public void FocusNote() { Note.Focus(); var i = Note.Q(TextField.textInputUssName); i?.Focus(); }
        public void SetNote(string text) { Note.SetValueWithoutNotify(text); }

        public void Dispose()
        {
            if (Doc != null) UnityEngine.Object.Destroy(Doc.gameObject);
            if (Settings != null) UnityEngine.Object.Destroy(Settings);
        }

        // A horizontal bar you drag: Value 0..1. Draws its own track and thumb (no theme needed).
        public sealed class Scrub : VisualElement
        {
            readonly VisualElement fill, thumb; readonly Action<float> changed; bool dragging;
            float value;
            public float Value { get => value; set { this.value = Mathf.Clamp01(value); Place(); } }

            public Scrub(Action<float> changed)
            {
                this.changed = changed;
                style.height = 30; style.flexShrink = 0; style.marginBottom = 4; style.marginTop = 2; style.backgroundColor = C(new Color(0.2f, 0.22f, 0.3f)); Radius(this, 4);
                fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.style.position = Position.Absolute; fill.style.left = 0; fill.style.top = 0; fill.style.bottom = 0;
                fill.style.backgroundColor = C(new Color(0.55f, 0.35f, 0.12f)); Radius(fill, 4); Add(fill);
                thumb = new VisualElement { pickingMode = PickingMode.Ignore }; thumb.style.position = Position.Absolute; thumb.style.top = 0; thumb.style.bottom = 0; thumb.style.width = 14;
                thumb.style.backgroundColor = C(Accent); Radius(thumb, 3); Add(thumb);
                RegisterCallback<PointerDownEvent>(e => { dragging = true; this.CapturePointer(e.pointerId); Set(e.localPosition.x); e.StopPropagation(); });
                RegisterCallback<PointerMoveEvent>(e => { if (dragging) Set(e.localPosition.x); });
                RegisterCallback<PointerUpEvent>(e => { dragging = false; if (this.HasPointerCapture(e.pointerId)) this.ReleasePointer(e.pointerId); });
                RegisterCallback<GeometryChangedEvent>(_ => Place());
            }

            void Set(float x)
            {
                float w = Mathf.Max(1f, layout.width);
                Value = x / w; changed?.Invoke(value);
            }

            void Place()
            {
                float w = layout.width;
                fill.style.width = value * w; thumb.style.left = Mathf.Clamp(value * w - 7f, 0f, Mathf.Max(0f, w - 14f));
            }
        }
    }
}
