using UnityEngine;

namespace SailOut
{
    // The shared look of SailOut's IMGUI screens, copied from Hardlight's paper panels (HlUi): paper cards with ink text,
    // pink and dark buttons over a dimmed screen. Everything is drawn at a 1080-line virtual height.
    public static class SoUi
    {
        public static readonly Color Paper = Hex("fbf6ea"), Dark = Hex("2c2a3e"), Ink = Hex("15121e"), Pink = Hex("ff4f9a"), Cyan = Hex("5cf2ff"), Grey = Hex("9aa3b8"), Note = Hex("fff1a8");
        public static readonly Color Dim = new Color(0.06f, 0.05f, 0.13f, 0.62f);

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static GUIStyle label, big, small, btn, mono, field;
        public static GUIStyle Label => label; public static GUIStyle Big => big; public static GUIStyle Small => small;
        public static GUIStyle Mono => mono; public static GUIStyle Field => field;

        public static void Styles()
        {
            if (label != null) return;
            label = new GUIStyle { fontSize = 22, richText = true, wordWrap = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = Ink } };
            big = new GUIStyle(label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(label) { fontSize = 17 };
            btn = new GUIStyle(label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Color.white } };
            mono = new GUIStyle(label) { fontSize = 18, font = Font.CreateDynamicFontFromOSFont(new[] { "DejaVu Sans Mono", "Consolas", "Courier New", "Liberation Mono" }, 18), wordWrap = false, normal = { textColor = new Color(0.85f, 0.9f, 1f) } };
            field = new GUIStyle(GUI.skin.textField) { fontSize = 22, richText = false, normal = { textColor = Ink, background = Texture2D.whiteTexture }, focused = { textColor = Ink, background = Texture2D.whiteTexture }, padding = new RectOffset(10, 10, 6, 6) };
        }

        // Scales GUI to 1080 lines high; returns the virtual screen size.
        public static Vector2 Begin()
        {
            Styles();
            float s = Mathf.Max(0.5f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            return new Vector2(Screen.width / s, 1080f);
        }

        public static void Fill(Rect r, Color c) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0);

        public static void Shade(Vector2 sz) => Fill(new Rect(0, 0, sz.x, sz.y), Dim);

        // A paper card with a thin ink edge.
        public static void Card(Rect r, Color? c = null)
        {
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Ink);
            Fill(r, c ?? Paper);
        }

        public static void Text(Rect r, string s, GUIStyle st = null, Color? col = null)
        {
            var prev = GUI.color; if (col.HasValue) GUI.color = col.Value;
            GUI.Label(r, s, st ?? label); GUI.color = prev;
        }

        public static bool Button(Rect r, string text, Color? fill = null, int size = 28)
        {
            var c = fill ?? Dark;
            bool hover = r.Contains(Event.current.mousePosition);
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Ink);
            Fill(r, hover ? Color.Lerp(c, Color.white, 0.18f) : c);
            btn.fontSize = size;
            GUI.Label(r, text, btn);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static bool Chip(Rect r, string text, bool on) => Button(r, text, on ? Pink : Dark, 22);

        // A horizontal slider drawn as a bar; returns the new value.
        public static float Slider(Rect r, float v, float min, float max)
        {
            Fill(new Rect(r.x, r.y + r.height / 2 - 6, r.width, 12), Ink);
            float t = Mathf.InverseLerp(min, max, v);
            Fill(new Rect(r.x, r.y + r.height / 2 - 6, r.width * t, 12), Pink);
            Fill(new Rect(r.x + r.width * t - 7, r.y + 2, 14, r.height - 4), Dark);
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { GUIUtility.hotControl = id; e.Use(); }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && GUIUtility.hotControl == id)
            { v = Mathf.Lerp(min, max, Mathf.Clamp01((e.mousePosition.x - r.x) / r.width)); e.Use(); }
            if (e.type == EventType.MouseUp && GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
            return v;
        }

        // Metr0niks with the pink zero.
        public const string Wordmark = "<color=#15121e>Metr</color><color=#ff4f9a>0</color><color=#15121e>niks</color>";
    }
}
