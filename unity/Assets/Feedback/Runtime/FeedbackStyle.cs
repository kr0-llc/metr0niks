using UnityEngine;

namespace Metr0niks.Feedback
{
    // The modal's own IMGUI look (SailOut's paper card, SoUi), so any scene drops it in without its own styles: paper #fbf6ea, ink #15121e,
    // pink #ff4f9a, drawn on a 1920 x 1080 reference scaled to the screen's height.
    static class FeedbackStyle
    {
        public static readonly Color Paper = Hex(0xfb, 0xf6, 0xea), Ink = Hex(0x15, 0x12, 0x1e), Pink = Hex(0xff, 0x4f, 0x9a), Dark = Hex(0x2c, 0x2a, 0x3e),
            Cyan = Hex(0x5c, 0xf2, 0xff), Grey = Hex(0x9a, 0xa3, 0xb8), NoteBg = new Color(1f, 0.97f, 0.8f);
        public static readonly Color Dim = new Color(0.06f, 0.05f, 0.13f, 0.62f);
        public const float RefHeight = 1080f;

        static Color Hex(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        public static GUIStyle Label, Title, Small, Btn, Field;

        static void Styles()
        {
            if (Label != null) return;
            Label = new GUIStyle { fontSize = 22, richText = true, wordWrap = true, alignment = TextAnchor.MiddleLeft, normal = { textColor = Ink } };
            Title = new GUIStyle(Label) { fontSize = 48, fontStyle = FontStyle.Bold, wordWrap = false };
            Small = new GUIStyle(Label) { fontSize = 17 };
            Btn = new GUIStyle(Label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Color.white } };
            Field = new GUIStyle(GUI.skin.textArea)
            {
                fontSize = 22, richText = false, wordWrap = true, padding = new RectOffset(10, 10, 6, 6),
                normal = { textColor = Ink, background = Texture2D.whiteTexture }, focused = { textColor = Ink, background = Texture2D.whiteTexture },
                hover = { textColor = Ink, background = Texture2D.whiteTexture }, active = { textColor = Ink, background = Texture2D.whiteTexture },
            };
        }

        /// Scales GUI to RefHeight lines high; returns the virtual screen size.
        public static Vector2 Begin()
        {
            Styles();
            float s = Mathf.Max(0.5f, Screen.height / RefHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            return new Vector2(Screen.width / s, RefHeight);
        }

        public static void Fill(Rect r, Color c) => GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, 0);

        /// A paper card with a thin ink edge.
        public static void Card(Rect r)
        {
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Ink);
            Fill(r, Paper);
        }

        public static void Text(Rect r, string s, GUIStyle st = null) => GUI.Label(r, s, st ?? Label);

        public static bool Button(Rect r, string text, Color fill, int size = 28)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Fill(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Ink);
            Fill(r, hover ? Color.Lerp(fill, Color.white, 0.18f) : fill);
            Btn.fontSize = size;
            GUI.Label(r, text, Btn);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static bool Chip(Rect r, string text, bool on) => Button(r, text, on ? Pink : Dark, 22);
    }
}
