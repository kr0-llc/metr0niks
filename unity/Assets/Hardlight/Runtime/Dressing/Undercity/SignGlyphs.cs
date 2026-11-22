using Hardlight.Runtime.Feel;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity sign text on a sign face (ASSET-101 r2: real English and traditional Chinese words, UndercityPlan.Font from
    // Resources/Undercity/sign-words.json). Each character is drawn as geometry, not a texture: its filled outline (baked from Noto Sans CJK
    // HK Bold) as flat triangles on HlDressing's neon material with the solid flag (uv1.z = Solid, HlNeon.shader), so the words share the
    // neon material and its day-to-night level (+0 materials, +0 textures) and stay crisp at any distance. The tube primitives below draw
    // the rings, arrows and cables.
    //
    // Vertex alpha carries the flicker (HlNeon.shader): under 2 is the old hum phase; 2 + phase steady, 3 + phase hum, 4 + phase stutter,
    // 5 + phase a dead segment (a tube that has gone dark and catches now and then). Quality low draws every sign steady.
    public static class SignGlyphs
    {
        /// uv1.z flags read by HlNeon.shader: Solid lights the vertex colour with no mask texture; Line is solid too, fogged like a backing,
        /// and drops out of the depth prepass past LineFar metres (dithered from LineFadeFrom), so the ink pass draws no outline on a thin line far off.
        public const float Solid = -1f, Line = -2f;
        public const float LineFadeFrom = 45f, LineFar = 60f;
        /// A Chinese line set top to bottom steps VStep em a character; the slash on kr0's 0 is SlashShare of the 0's width thick.
        public const float VStep = 1.02f, SlashShare = 0.12f;
        public static readonly Color Kr0Pink = HlPalette.Hex("ff4f9a");

        public static float FlickerAlpha(UcFlicker f, byte variant, bool low)
        {
            float ph = (variant & 127) / 128f;
            if (low) return 2f + ph;
            switch (f)
            {
                case UcFlicker.Hum: return 3f + ph;
                case UcFlicker.Stutter: return 4f + ph;
                default: return 2f + ph;   // DeadSegment: the sign is steady, one glyph is dead (DeadAlpha)
            }
        }
        public static float DeadAlpha(byte variant) => 5f + (variant & 127) / 128f;

        /// Which character of a line of chars characters is dead on a DeadSegment sign (-1: none).
        public static int DeadIndex(in UcPiece p, bool low, int chars) => low || p.Flicker != UcFlicker.DeadSegment || chars <= 0 ? -1 : p.Variant % chars;

        /// The characters of s that draw (spaces do not).
        public static int Inked(string s) { int n = 0; if (s != null) foreach (char ch in s) if (ch != ' ') n++; return n; }

        static Color Lin(Color c, float a) { var l = c.linear; l.a = a; return l; }

        static void Pad(HlDressing.MeshB b) { while (b.U1.Count < b.V.Count) b.U1.Add(Vector3.zero); }

        /// A flat quad (w along right, h along up) facing n, lit by the vertex colour alone (no mask), alpha = flicker, uv1.z = flag.
        internal static void SolidQuad(HlDressing.MeshB b, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, Color c, float alpha, float flag = Solid)
        {
            Pad(b);
            var du = right * (w * 0.5f); var dv = up * (h * 0.5f);
            int i0 = b.V.Count; var lc = Lin(c, alpha); var u1 = new Vector3(0f, 0f, flag);
            b.V.Add(centre - du - dv); b.V.Add(centre + du - dv); b.V.Add(centre + du + dv); b.V.Add(centre - du + dv);
            for (int i = 0; i < 4; i++) { b.N.Add(n); b.C.Add(lc); b.U1.Add(u1); }
            b.U.Add(new Vector2(0, 0)); b.U.Add(new Vector2(1, 0)); b.U.Add(new Vector2(1, 1)); b.U.Add(new Vector2(0, 1));
            b.T.Add(i0); b.T.Add(i0 + 1); b.T.Add(i0 + 2); b.T.Add(i0); b.T.Add(i0 + 2); b.T.Add(i0 + 3);
        }

        /// A solid box (six faces) on the neon material: a cable or line segment (flag Line) or a lit door.
        internal static void SolidBox(HlDressing.MeshB b, Vector3 centre, Quaternion rot, Vector3 size, Color c, float alpha, float flag)
        {
            var r = rot * Vector3.right; var u = rot * Vector3.up; var f = rot * Vector3.forward; var h = size * 0.5f;
            SolidQuad(b, centre + f * h.z, r, u, f, size.x, size.y, c, alpha, flag);
            SolidQuad(b, centre - f * h.z, -r, u, -f, size.x, size.y, c, alpha, flag);
            SolidQuad(b, centre + r * h.x, -f, u, r, size.z, size.y, c, alpha, flag);
            SolidQuad(b, centre - r * h.x, f, u, -r, size.z, size.y, c, alpha, flag);
            SolidQuad(b, centre + u * h.y, r, -f, u, size.x, size.z, c, alpha, flag);
            SolidQuad(b, centre - u * h.y, r, f, -u, size.x, size.z, c, alpha, flag);
        }

        /// A neon tube from a to b on a face with normal n (square caps half a width past each end).
        internal static void Tube(HlDressing.MeshB b, Vector3 a, Vector3 bb, Vector3 n, float width, Color c, float alpha)
        {
            var d = bb - a; float len = d.magnitude;
            if (len < 1e-4f) { Dot(b, a, n, width, c, alpha); return; }
            d /= len;
            SolidQuad(b, (a + bb) * 0.5f, d, Vector3.Cross(n, d), n, len + width, width, c, alpha);
        }

        /// A dot: a small diamond facing n.
        internal static void Dot(HlDressing.MeshB b, Vector3 at, Vector3 n, float size, Color c, float alpha)
        {
            var r = Vector3.Cross(n, Vector3.up); if (r.sqrMagnitude < 1e-4f) r = Vector3.right; r.Normalize();
            var u = Vector3.Cross(r, n);
            SolidQuad(b, at, (r + u).normalized, (u - r).normalized, n, size, size, c, alpha);
        }

        /// The viewer's right on a face with outward normal n (a viewer in front, looking along -n).
        public static Vector3 RightOf(Vector3 n) { var r = Vector3.Cross(n, Vector3.up); return r.sqrMagnitude < 1e-4f ? Vector3.right : r.normalized; }

        /// One character's outline at pen origin o (em units scaled by s) on a face (right, up, normal n).
        static void Glyph(HlDressing.MeshB b, UcSignFont.Glyph g, Vector3 o, Vector3 right, Vector3 up, Vector3 n, float s, Color c, float alpha)
        {
            Pad(b);
            int i0 = b.V.Count; var lc = Lin(c, alpha); var u1 = new Vector3(0f, 0f, Solid);
            foreach (var v in g.V) { b.V.Add(o + right * (v.x * s) + up * (v.y * s)); b.N.Add(n); b.C.Add(lc); b.U1.Add(u1); b.U.Add(Vector2.zero); }
            foreach (int t in g.T) b.T.Add(i0 + t);
        }

        // kr0's zero: the 0 in brand pink with a slash from its bottom left to its top right (the styled wordmark's slashed zero).
        static void Zero(HlDressing.MeshB b, UcSignFont.Glyph g, Vector3 o, Vector3 right, Vector3 up, Vector3 n, float s, float alpha)
        {
            Glyph(b, g, o, right, up, n, s, Kr0Pink, alpha);
            var r = g.Box; float t = r.width * SlashShare * s;
            Vector3 P(float x, float y) => o + right * (x * s) + up * (y * s) + n * 0.002f;
            Tube(b, P(r.xMin + r.width * 0.2f, r.yMin + r.height * 0.14f), P(r.xMax - r.width * 0.2f, r.yMax - r.height * 0.14f), n, t, Kr0Pink, alpha);
        }

        /// A line of text in a w by h field centred at centre, as large as fits: left to right (its ink centred), or top to bottom when
        /// vertical (each character centred on the column, VStep em apart). kr0 draws its 0 pink and slashed. dead is the index (of the
        /// drawn characters) set at deadAlpha. Returns how many characters it drew (a character the font lacks is skipped).
        internal static int Text(HlDressing.MeshB b, UcSignFont f, string s, bool kr0, Vector3 centre, Vector3 right, Vector3 up, Vector3 n,
                                 float w, float h, bool vertical, Color col, float alpha, int dead = -1, float deadAlpha = 5f)
        {
            if (f == null || string.IsNullOrEmpty(s) || w <= 0f || h <= 0f) return 0;
            int drawn = 0, k = 0;
            if (vertical)
            {
                float colW = 0f; int rows = 0;
                foreach (char ch in s) { if (ch == ' ' || !f.TryGlyph(ch, out var g) || !g.Ink) continue; colW = Mathf.Max(colW, g.Box.width); rows++; }
                if (rows == 0) return 0;
                float sc = Mathf.Min(w / Mathf.Max(0.5f, colW), h / (rows * VStep));
                int r = 0;
                foreach (char ch in s)
                {
                    if (ch == ' ' || !f.TryGlyph(ch, out var g) || !g.Ink) continue;
                    var cell = centre + up * (((rows - 1) * 0.5f - r) * VStep * sc);
                    var o = cell - right * (g.Box.center.x * sc) - up * (g.Box.center.y * sc);
                    if (kr0 && ch == '0') Zero(b, g, o, right, up, n, sc, k == dead ? deadAlpha : alpha);
                    else Glyph(b, g, o, right, up, n, sc, col, k == dead ? deadAlpha : alpha);
                    r++; k++; drawn++;
                }
                return drawn;
            }
            float pen = 0f, x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (char ch in s)
            {
                if (!f.TryGlyph(ch, out var g)) continue;
                if (g.Ink) { x0 = Mathf.Min(x0, pen + g.Box.xMin); x1 = Mathf.Max(x1, pen + g.Box.xMax); y0 = Mathf.Min(y0, g.Box.yMin); y1 = Mathf.Max(y1, g.Box.yMax); }
                pen += g.Adv;
            }
            if (x1 <= x0 || y1 <= y0) return 0;
            float scale = Mathf.Min(w / (x1 - x0), h / (y1 - y0));
            var start = centre - right * ((x0 + x1) * 0.5f * scale) - up * ((y0 + y1) * 0.5f * scale);
            pen = 0f;
            foreach (char ch in s)
            {
                if (!f.TryGlyph(ch, out var g)) continue;
                if (g.Ink)
                {
                    var o = start + right * (pen * scale);
                    if (kr0 && ch == '0') Zero(b, g, o, right, up, n, scale, k == dead ? deadAlpha : alpha);
                    else Glyph(b, g, o, right, up, n, scale, col, k == dead ? deadAlpha : alpha);
                    k++; drawn++;
                }
                pen += g.Adv;
            }
            return drawn;
        }

        /// What Text draws for s on a w by h field at the origin (right +x, up +y): characters, vertices, triangles, the ink's extent, the
        /// centres of the first and last characters, and whether any vertex is kr0 pink. For tests and the tuning console.
        public struct TextProbe { public int Chars, Verts, Tris; public Vector2 Min, Max, First, Last; public bool Pink; }

        public static TextProbe Probe(UcSignFont f, string s, bool kr0, float w, float h, bool vertical)
        {
            var b = new HlDressing.MeshB(); var r = new TextProbe();
            r.Chars = Text(b, f, s, kr0, Vector3.zero, Vector3.right, Vector3.up, Vector3.back, w, h, vertical, Color.white, 2f);
            r.Verts = b.V.Count; r.Tris = b.T.Count / 3;
            if (r.Verts == 0) return r;
            r.Min = new Vector2(float.MaxValue, float.MaxValue); r.Max = new Vector2(float.MinValue, float.MinValue);
            var pink = Lin(Kr0Pink, 2f);
            for (int i = 0; i < b.V.Count; i++)
            {
                r.Min = Vector2.Min(r.Min, b.V[i]); r.Max = Vector2.Max(r.Max, b.V[i]);
                if (Mathf.Abs(b.C[i].r - pink.r) < 1e-3f && Mathf.Abs(b.C[i].g - pink.g) < 1e-3f && Mathf.Abs(b.C[i].b - pink.b) < 1e-3f) r.Pink = true;
            }
            // the first and last characters: the vertices of their glyphs (each glyph's vertex count, in order)
            int firstN = 0, lastN = 0; char fc = '\0', lc = '\0';
            foreach (char ch in s) if (ch != ' ' && f.TryGlyph(ch, out var g) && g.Ink) { if (fc == '\0') { fc = ch; firstN = g.V.Length; } lc = ch; lastN = g.V.Length; }
            Vector2 Mean(int from, int n) { var m = Vector2.zero; for (int i = from; i < from + n; i++) m += (Vector2)b.V[i]; return n > 0 ? m / n : m; }
            r.First = Mean(0, firstN);
            r.Last = Mean(kr0 && lc == '0' ? b.V.Count - lastN - 4 : b.V.Count - lastN, lastN);   // kr0's 0 ends with its slash (one quad)
            return r;
        }

        /// A tube ring just inside a w by h panel (a chamfer on each corner when cut > 0: the pill and the round plate).
        static readonly Vector3[] ring = new Vector3[8];   // no allocation on a region rebuild (round 3)
        internal static void Ring(HlDressing.MeshB b, Vector3 centre, Vector3 right, Vector3 up, Vector3 n, float w, float h, float width, float cut, Color col, float alpha)
        {
            float x = w * 0.5f - width, y = h * 0.5f - width; cut = Mathf.Clamp(cut, 0f, Mathf.Min(x, y));
            Vector3 P(float px, float py) => centre + right * px + up * py;
            if (cut <= 1e-3f)
            {
                Tube(b, P(-x, -y), P(x, -y), n, width, col, alpha); Tube(b, P(x, -y), P(x, y), n, width, col, alpha);
                Tube(b, P(x, y), P(-x, y), n, width, col, alpha); Tube(b, P(-x, y), P(-x, -y), n, width, col, alpha);
                return;
            }
            ring[0] = P(-x + cut, -y); ring[1] = P(x - cut, -y); ring[2] = P(x, -y + cut); ring[3] = P(x, y - cut); ring[4] = P(x - cut, y); ring[5] = P(-x + cut, y); ring[6] = P(-x, y - cut); ring[7] = P(-x, -y + cut);
            for (int i = 0; i < 8; i++) Tube(b, ring[i], ring[(i + 1) % 8], n, width, col, alpha);
        }
    }
}
