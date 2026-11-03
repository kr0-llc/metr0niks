using UnityEngine;

namespace Hardlight.Lab
{
    // The lab's one readable IMGUI look, shared by the Showroom and the combat sandbox panel: a solid dark panel, white text,
    // big rows, a font that scales with the screen height. Layout is in "units" where the base font is 14; Begin() scales the
    // GUI so one unit is FontPx/14 pixels (22 px text at 1080p, never under 18).
    public static class LabUi
    {
        public const int Base = 14;                                   // font size in units
        public static readonly Color Panel = new Color(0.06f, 0.065f, 0.085f, 0.97f), Accent = new Color(1f, 0.62f, 0.2f), Pink = new Color(1f, 0.31f, 0.6f);

        public static int FontPx(int screenHeight) => Mathf.Max(18, Mathf.RoundToInt(screenHeight * 0.02f));
        public static float Scale(int screenHeight) => FontPx(screenHeight) / (float)Base;

        static GUISkin skin;
        public static GUIStyle Row, RowSel, Heading, Help, Small, Bar;

        static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point };
            t.SetPixel(0, 0, c); t.Apply(); return t;
        }

        static void Fill(GUIStyle s, Color normal, Color hover, Color active, Color text)
        {
            s.normal.background = Tex(normal); s.hover.background = Tex(hover); s.active.background = Tex(active);
            s.onNormal.background = Tex(active); s.onHover.background = Tex(active); s.onActive.background = Tex(active);
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.onNormal.textColor = s.onHover.textColor = s.onActive.textColor = text;
            s.fontSize = Base;
        }

        public static GUISkin Skin
        {
            get
            {
                if (skin != null) return skin;
                skin = Object.Instantiate(GUI.skin);
                skin.hideFlags = HideFlags.HideAndDontSave;
                var ink = new Color(0.94f, 0.95f, 0.98f);
                skin.label.fontSize = Base; skin.label.normal.textColor = ink; skin.label.richText = true; skin.label.wordWrap = true;
                skin.box.normal.background = Tex(Panel); skin.box.normal.textColor = ink; skin.box.fontSize = Base;
                Fill(skin.button, new Color(0.17f, 0.18f, 0.24f), new Color(0.26f, 0.28f, 0.38f), Accent, ink);
                skin.button.padding = new RectOffset(10, 10, 5, 5); skin.button.margin = new RectOffset(2, 2, 2, 2); skin.button.alignment = TextAnchor.MiddleCenter;
                Fill(skin.toggle, new Color(0, 0, 0, 0), new Color(0.2f, 0.22f, 0.3f), new Color(0, 0, 0, 0), ink);
                skin.toggle.padding = new RectOffset(24, 4, 4, 4);
                Fill(skin.textField, new Color(0.12f, 0.13f, 0.17f), new Color(0.15f, 0.16f, 0.21f), new Color(0.15f, 0.16f, 0.21f), ink);
                Fill(skin.textArea, new Color(0.12f, 0.13f, 0.17f), new Color(0.15f, 0.16f, 0.21f), new Color(0.15f, 0.16f, 0.21f), ink);
                skin.textField.padding = skin.textArea.padding = new RectOffset(8, 8, 5, 5);
                skin.horizontalSlider.normal.background = Tex(new Color(0.22f, 0.24f, 0.32f));
                skin.horizontalSlider.fixedHeight = 10; skin.horizontalSlider.margin = new RectOffset(4, 4, 10, 10);
                skin.horizontalSliderThumb.normal.background = skin.horizontalSliderThumb.hover.background = skin.horizontalSliderThumb.active.background = Tex(Accent);
                skin.horizontalSliderThumb.fixedWidth = 16; skin.horizontalSliderThumb.fixedHeight = 24;
                skin.horizontalSliderThumb.border = new RectOffset(0, 0, 0, 0); skin.horizontalSlider.border = new RectOffset(0, 0, 0, 0);
                skin.verticalScrollbar.normal.background = Tex(new Color(0.12f, 0.13f, 0.17f));
                skin.verticalScrollbarThumb.normal.background = Tex(new Color(0.4f, 0.42f, 0.55f));

                Row = new GUIStyle(skin.button) { alignment = TextAnchor.MiddleLeft, fixedHeight = 28, padding = new RectOffset(12, 8, 3, 3) };
                RowSel = new GUIStyle(Row);
                RowSel.normal.background = RowSel.hover.background = RowSel.active.background = Tex(Accent);
                RowSel.normal.textColor = RowSel.hover.textColor = RowSel.active.textColor = Color.black; RowSel.fontStyle = FontStyle.Bold;
                Heading = new GUIStyle(skin.label) { fontSize = Base + 3, fontStyle = FontStyle.Bold, margin = new RectOffset(2, 2, 14, 4) };
                Heading.normal.textColor = Accent;
                Small = new GUIStyle(skin.label) { fontSize = Base - 1 }; Small.normal.textColor = new Color(0.72f, 0.75f, 0.84f);
                Help = new GUIStyle(skin.label) { alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset(12, 12, 0, 0) };
                Bar = new GUIStyle(skin.box);
                return skin;
            }
        }

        // Call first in OnGUI: sets the skin and the scale; w and h are the screen size in units.
        public static void Begin(out float w, out float h)
        {
            var s = Skin;
            GUI.skin = s;
            float k = Scale(Screen.height);
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            w = Screen.width / k; h = Screen.height / k;
        }

        public static bool Select(bool selected, string text) => GUILayout.Button(text, selected ? RowSel : Row);

        // A check box as a row: "[x]" lit orange when on. (The default toggle graphics do not survive the solid-colour skin.)
        public static bool Check(bool on, string text, params GUILayoutOption[] opts) => GUILayout.Button((on ? "[x]  " : "[  ]  ") + text, on ? RowSel : Row, opts) ? !on : on;

        public static bool Ready => skin != null;
    }
}
