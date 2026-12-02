using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // Drawing kit of the SailOut game HUD (U-3), after the SailOut Game UI canvas: inked Bangers shout text, Patrick Hand SC letters,
    // outlined rounded bars, paper cards with hard ink shadows, arcs and rings, diamonds, arrows, the gear. IMGUI, drawn at a 1080-line height.
    public static class SoHudDraw
    {
        public static readonly Color Ink = Hex("15121e"), Paper = Hex("fbf6ea"), Pink = Hex("ff4f9a"), Cyan = Hex("38e1ff"), State = Hex("e8323c"),
            Heat = Hex("ffad33"), Green = Hex("2fbf71"), GreenLight = Hex("7dffb0"), Dark = Hex("2c2a3e"), Muted = Hex("6a6488"), Teal = Hex("1d9fbf"), Pale = Hex("cffaff");

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static Font bangers, patrick; static bool fontsTried;
        static GUIStyle st;
        static Texture2D triTex, gearTex;

        public static Font Bangers { get { Fonts(); return bangers; } }
        public static Font Patrick { get { Fonts(); return patrick; } }
        static void Fonts()
        {
            if (fontsTried && bangers) return;
            fontsTried = true;
            bangers = Resources.Load<Font>("SoFonts/Bangers-Regular");
            patrick = Resources.Load<Font>("SoFonts/PatrickHandSC-Regular");
        }

        // The virtual screen: 1080 lines high. Returns its width; sets the GUI matrix.
        public static float Begin(out float scale)
        {
            scale = Mathf.Max(0.5f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            return Screen.width / scale;
        }

        // GUIUtility.RotateAroundPivot reads its pivot in screen pixels when the matrix scales; these work in the 1080-line space.
        public static void RotateAround(float deg, Vector2 p)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(p.x, p.y, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, deg)) * Matrix4x4.Translate(new Vector3(-p.x, -p.y, 0f));
        }
        public static void ScaleAround(Vector2 sc, Vector2 p)
        {
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(new Vector3(p.x, p.y, 0f)) * Matrix4x4.Scale(new Vector3(sc.x, sc.y, 1f)) * Matrix4x4.Translate(new Vector3(-p.x, -p.y, 0f));
        }

        // ---------------------------------------------------------------- shapes

        public static void Fill(Rect r, Color c, float radius = 0f)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            float rad = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, Vector4.zero, new Vector4(rad, rad, rad, rad));
        }

        public static void Outline(Rect r, Color c, float width, float radius = 0f)
        {
            float rad = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, new Vector4(width, width, width, width), new Vector4(rad, rad, rad, rad));
        }

        // A paper card: ink border and a hard ink shadow down and to the right.
        public static void Paper_(Rect r, float border = 3f, Color? paper = null)
        {
            Fill(new Rect(r.x + 3f, r.y + 4f, r.width, r.height), Ink);
            Fill(new Rect(r.x - border, r.y - border, r.width + border * 2f, r.height + border * 2f), Ink);
            Fill(r, paper ?? Paper);
        }

        // An outlined bar: ink rim, white well, the fill clipped inside; the shadow like the canvas' .bar.
        public static void Bar(Rect r, float f, Color fill)
        {
            f = Mathf.Clamp01(f);
            Fill(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), Ink, r.height * 0.5f);
            Fill(r, Ink, r.height * 0.5f);
            var w = new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f);
            Fill(w, Color.white, w.height * 0.5f);
            if (f > 0.001f) Fill(new Rect(w.x, w.y, Mathf.Max(w.height, w.width * f), w.height), fill, w.height * 0.5f);
        }

        public static void Diamond(Vector2 c, float size, Color col, bool filled = true)
        {
            var m = GUI.matrix;
            SoHudDraw.RotateAround(45f, c);
            Fill(new Rect(c.x - size * 0.5f + 2f, c.y - size * 0.5f + 2f, size, size), Ink);
            Fill(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), Ink);
            Fill(new Rect(c.x - size * 0.5f + 3f, c.y - size * 0.5f + 3f, size - 6f, size - 6f), filled ? col : Color.white);
            GUI.matrix = m;
        }

        public static void Circle(Vector2 c, float r, Color col) => Fill(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), col, r);
        public static void Ring(Vector2 c, float r, float width, Color col) => Outline(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), col, width, r);

        // An arc of a ring, angles in degrees clockwise from the right (screen space), drawn as short rotated bars.
        public static void Arc(Vector2 c, float radius, float a0, float a1, float thick, Color col)
        {
            float span = Mathf.Abs(a1 - a0); if (span < 0.5f) return;
            int n = Mathf.Max(2, Mathf.CeilToInt(span / 5f));
            float seg = radius * span * Mathf.Deg2Rad / n + 1.5f;
            var m = GUI.matrix;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0, a1, (i + 0.5f) / n);
                var p = c + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * radius;
                GUI.matrix = m; SoHudDraw.RotateAround(a, p);
                GUI.DrawTexture(new Rect(p.x - thick * 0.5f, p.y - seg * 0.5f, thick, seg), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, col, 0f, 0f);
            }
            GUI.matrix = m;
        }

        // An inked arc: a fat ink stroke under the colour.
        public static void InkArc(Vector2 c, float radius, float a0, float a1, float thick, Color col, float rim = 3f)
        {
            Arc(c, radius, a0, a1, thick + rim * 2f, Ink);
            Arc(c, radius, a0, a1, thick, col);
        }

        public static void Arrow(Vector2 at, float angleDeg, float size, Color col)
        {
            Tex();
            var m = GUI.matrix;
            SoHudDraw.RotateAround(angleDeg, at);
            var big = size * 1.32f;
            GUI.color = Ink; GUI.DrawTexture(new Rect(at.x - big * 0.5f, at.y - big * 0.5f, big, big), triTex);
            GUI.color = col; GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), triTex);
            GUI.color = Color.white; GUI.matrix = m;
        }

        // A plain triangle in the current GUI colour, pointing at the angle (0 = right).
        public static void ArrowPlain(Vector2 at, float angleDeg, float size)
        {
            Tex();
            var m = GUI.matrix;
            SoHudDraw.RotateAround(angleDeg, at);
            GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), triTex);
            GUI.matrix = m;
        }

        public static void Gear(Rect r) { Tex(); GUI.DrawTexture(r, gearTex); }

        static void Tex()
        {
            if (triTex) return;
            const int n = 64;
            triTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            // a triangle pointing right, from the left edge to the point at the right-middle
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                bool inside = Mathf.Abs(v - 0.5f) < (1f - u) * 0.5f && u > 0.04f && u < 0.98f;
                float a = inside ? 1f : 0f;
                triTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            triTex.Apply();
            gearTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float rr = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                float R = 0.6f + 0.17f * Mathf.SmoothStep(-0.25f, 0.25f, Mathf.Sin(a * 8f));
                float ring = 0.1f;
                float inOuter = Mathf.Clamp01((R + ring - rr) * n * 0.5f + 0.5f), inFill = Mathf.Clamp01((R - rr) * n * 0.5f + 0.5f), hole = Mathf.Clamp01((0.2f - rr) * n * 0.5f + 0.5f);
                var col = Color.Lerp(Ink, Color.white, inFill);
                col = Color.Lerp(col, Ink, hole);
                gearTex.SetPixel(x, y, new Color(col.r, col.g, col.b, inOuter));
            }
            gearTex.Apply();
        }

        // ---------------------------------------------------------------- text

        static void Style(Font f, int size, TextAnchor a, Color c)
        {
            if (st == null) st = new GUIStyle { richText = false, wordWrap = false, clipping = TextClipping.Overflow };
            st.font = f; st.fontSize = size; st.alignment = a; st.normal.textColor = c;
        }

        public static float Width(string t, int size, bool shout = true)
        {
            Style(shout ? Bangers : Patrick, size, TextAnchor.MiddleLeft, Color.white);
            return st.CalcSize(new GUIContent(t)).x;
        }

        // Bangers with the canvas' .sh outline: white (or a colour) with an ink stroke all round and a drop.
        public static void Shout(Rect r, string t, int size, Color? col = null, TextAnchor a = TextAnchor.MiddleCenter, float o = 2f)
        {
            Style(Bangers, size, a, Ink);
            GUI.Label(new Rect(r.x - o, r.y - o, r.width, r.height), t, st);
            GUI.Label(new Rect(r.x + o, r.y - o, r.width, r.height), t, st);
            GUI.Label(new Rect(r.x - o, r.y + o, r.width, r.height), t, st);
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), t, st);
            GUI.Label(new Rect(r.x, r.y + o + 1f, r.width, r.height), t, st);
            st.normal.textColor = col ?? Color.white;
            GUI.Label(r, t, st);
        }

        // Bangers, one colour, no outline (on paper).
        public static void InkText(Rect r, string t, int size, Color? col = null, TextAnchor a = TextAnchor.MiddleCenter)
        {
            Style(Bangers, size, a, col ?? Ink); GUI.Label(r, t, st);
        }

        // Patrick Hand SC, one colour.
        public static void Letter(Rect r, string t, int size, Color? col = null, TextAnchor a = TextAnchor.MiddleLeft)
        {
            Style(Patrick, size, a, col ?? Ink); GUI.Label(r, t, st);
        }

        // A key cap: white, ink border, a hard shadow; the word in Bangers.
        public static Rect KeyCap(Vector2 c, string key, float scale = 1f, int size = 39)
        {
            float w = Mathf.Max(66f, Width(key, size) + 30f) * scale, h = 66f * scale;
            var r = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            Fill(new Rect(r.x + 4f, r.y + 6f, w, h), Ink, 10f);
            Fill(new Rect(r.x - 4f, r.y - 4f, w + 8f, h + 8f), Ink, 11f);
            Fill(r, Color.white, 8f);
            InkText(r, key, Mathf.RoundToInt(size * scale), Ink);
            return r;
        }

        // A stamp: coloured word in a coloured box, slightly rotated.
        public static void Stamp(Vector2 c, string t, int size, Color col, float rot, float scale = 1f, float alpha = 1f, bool back = true)
        {
            var m = GUI.matrix;
            SoHudDraw.RotateAround(rot, c);
            SoHudDraw.ScaleAround(new Vector2(scale, scale), c);
            float w = Width(t, size) + 40f, h = size * 1.1f + 12f;
            var r = new Rect(c.x - w * 0.5f, c.y - h * 0.5f, w, h);
            var cc = new Color(col.r, col.g, col.b, alpha);
            if (back) Fill(r, new Color(Ink.r, Ink.g, Ink.b, 0.72f * alpha));
            Fill(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), new Color(Ink.r, Ink.g, Ink.b, alpha));
            Outline(r, cc, 6f);
            InkText(new Rect(r.x, r.y + 2f, r.width, r.height), t, size, cc);
            GUI.matrix = m;
        }

        public static void Dashes(float x0, float x1, float y, Color col, float dash = 14f, float gap = 8f, float th = 3f)
        {
            for (float x = x0; x < x1; x += dash + gap) Fill(new Rect(x, y, Mathf.Min(dash, x1 - x), th), col);
        }

        public static void Dots(float x0, float x1, float y, Color col)
        {
            for (float x = x0; x < x1; x += 7f) Fill(new Rect(x, y, 3f, 3f), col, 1.5f);
        }
    }
}
