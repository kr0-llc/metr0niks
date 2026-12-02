using UnityEngine;
using UnityEngine.UI;

namespace Hardlight.Runtime
{
    // The studio's name and colour in one place: kr0 and Metr0niks are written with a zero, and the 0 is crew pink (CLAUDE.md, Brand).
    // kr0 2026-11-17: wherever the name is styled, the pink 0 carries a slash so it reads as a zero. Neither display font has a slashed-zero
    // glyph (Bangers and Patrick Hand SC have no U+0338, and their Ø is a letter), so the slash is drawn: SlashedZero on a UI Text, a thin
    // dark cut on a 3D TextMesh. Every styled wordmark is built from the strings below and goes through Style.
    public static class Brand
    {
        public const string PinkHex = "#ff4f9a";
        public const string PinkTag = "<color=" + PinkHex + ">";                          // opens a pink rich-text run; close it with </color>
        public const string PinkZero = PinkTag + "0</color>";                              // the styled 0 (gets the slash)
        public const string WordmarkText = "Metr" + PinkZero + "niks";                    // Metr<color=#ff4f9a>0</color>niks
        public const string WordmarkCaps = "METR" + PinkZero + "NIKS";                    // the shout-case wordmark (wall signs, the dev console)
        public const string Kr0Caps = "KR" + PinkZero;                                     // the crew tag

        public static readonly Color Pink = Parse(PinkHex);

        public static string Wordmark() => WordmarkText;

        /// A string with the styled pink 0 in it: the text that must carry the slash.
        public static bool IsStyled(string s) => s != null && s.Contains(PinkZero);

        /// The slash's two ends inside the 0's glyph box (local units): from the lower left to the upper right, inset so it stays on the digit (the top and bottom overshoot a little, as a slashed zero does).
        // kr0 2026-12-01: the 0 is the website's: a THICK pink ring (the font's own 0 is thin, so the ring is the glyph drawn again offset in 8 directions by RingK of its height)
        // cut by ONE thin diagonal in the colour of what is behind the text (it interrupts the ring and shows the background, it is not a bar over it), running a little past the ring.
        public const float RingK = 0.035f;
        public static readonly Vector2[] RingDirs = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1), new Vector2(0.7071f, 0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, -0.7071f) };
        public const float SlashInsetX = 0.14f, SlashInsetY = -0.04f, SlashThickness = 0.11f;   // of the glyph's width, height, width (a negative inset pokes past the ring)
        public static void SlashEnds(Rect zero, out Vector2 a, out Vector2 b)
        {
            a = new Vector2(zero.xMin + zero.width * SlashInsetX, zero.yMin + zero.height * SlashInsetY);
            b = new Vector2(zero.xMax - zero.width * SlashInsetX, zero.yMax - zero.height * SlashInsetY);
        }

        /// A UI Text with a styled wordmark: the text, and the drawn slash on its pink 0.
        public static Text Style(Text t, string styled) { t.text = styled; return Style(t); }

        public static Text Style(Text t)
        {
            if (t != null && t.GetComponent<SlashedZero>() == null) t.gameObject.AddComponent<SlashedZero>();
            return t;
        }

        /// A 3D TextMesh with a styled wordmark (one line, as the garage's wall signs): a thin pink bar across its pink 0, a child named
        /// SlashName, in the TextMesh's local space. Placed from the font's glyph metrics, calibrated against the mesh's own bounds.
        public const string SlashName = "slashed zero";
        public static GameObject Style(TextMesh tm, Material slash)
        {
            if (tm == null || !IsStyled(tm.text) || tm.font == null) return null;
            var mr = tm.GetComponent<MeshRenderer>(); if (mr == null) return null;
            if (!ZeroBox(tm, mr.localBounds, out var box)) return null;
            var old = tm.transform.Find(SlashName); if (old != null) Object.DestroyImmediate(old.gameObject);
            SlashEnds(box, out var a, out var b);
            var d = b - a; float len = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var go = new GameObject(SlashName, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(tm.transform, false);
            go.transform.localPosition = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, -box.width * 0.05f);   // kr0 2026-12-01: IN FRONT of the ring, as a cut (the caller passes the sign's dark)
            go.transform.localRotation = Quaternion.Euler(0, 0, ang);
            go.transform.localScale = new Vector3(len, box.width * SlashThickness, box.width * 0.04f);
            go.GetComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Get(PrimitiveType.Cube);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = slash; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go;
        }

        /// The pink 0's glyph box in a one-line TextMesh's local space. Walks the rich text (colour and size tags), sums the glyph advances,
        /// then maps font pixels to local units with the mesh's own bounds (its left glyph edge and its glyph height).
        public static bool ZeroBox(TextMesh tm, Bounds local, out Rect box)
        {
            box = default;
            var font = tm.font; string s = tm.text; var style = tm.fontStyle;
            int baseSize = tm.fontSize > 0 ? tm.fontSize : font.fontSize;
            float x = 0f, gMinX = float.MaxValue, gMaxX = float.MinValue, gMinY = float.MaxValue, gMaxY = float.MinValue;
            Rect zero = default; bool found = false, pink = false; int size = baseSize;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\n') return false;   // one line only
                if (s[i] == '<')
                {
                    int close = s.IndexOf('>', i); if (close < 0) break;
                    string tag = s.Substring(i + 1, close - i - 1);
                    if (tag.StartsWith("color=")) pink = tag == "color=" + PinkHex;
                    else if (tag == "/color") pink = false;
                    else if (tag.StartsWith("size=") && int.TryParse(tag.Substring(5), out int sz)) size = sz;
                    else if (tag == "/size") size = baseSize;
                    i = close; continue;
                }
                font.RequestCharactersInTexture(s[i].ToString(), size, style);
                if (!font.GetCharacterInfo(s[i], out var ci, size, style)) continue;
                if (s[i] != ' ')
                {
                    gMinX = Mathf.Min(gMinX, x + ci.minX); gMaxX = Mathf.Max(gMaxX, x + ci.maxX);
                    gMinY = Mathf.Min(gMinY, ci.minY); gMaxY = Mathf.Max(gMaxY, ci.maxY);
                }
                if (pink && s[i] == '0' && !found) { zero = Rect.MinMaxRect(x + ci.minX, ci.minY, x + ci.maxX, ci.maxY); found = true; }
                x += ci.advance;
            }
            if (!found || gMaxX <= gMinX || gMaxY <= gMinY) return false;
            float kx = local.size.x / (gMaxX - gMinX), ky = local.size.y / (gMaxY - gMinY);
            box = Rect.MinMaxRect(local.min.x + (zero.xMin - gMinX) * kx, local.min.y + (zero.yMin - gMinY) * ky,
                                  local.min.x + (zero.xMax - gMinX) * kx, local.min.y + (zero.yMax - gMinY) * ky);
            return true;
        }

        static Color Parse(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }
}
