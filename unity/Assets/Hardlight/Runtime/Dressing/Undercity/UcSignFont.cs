using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // ASSET-101 r2 (kr0, Review Desk 2026-11-22: "I rather have Chinese or English words"): the Undercity sign words and the outlines of the
    // characters they use, one file (Resources/Undercity/sign-words.json) baked by art/hardlight/kit/kitbash/blender/sign_font.py from the
    // lore-writer's list (content/text/_proposed/2026-11-22-undercity-sign-words.json) and Noto Sans CJK HK Bold (OFL, licence beside it).
    // Each character is its filled outline as flat triangles in em units (pen origin, baseline y = 0), so a sign's text is geometry on the
    // neon material (SignGlyphs.Text): no font file, no OS font (the web build has none), no texture, crisp at any distance.
    public sealed class UcSignFont
    {
        public struct Word
        {
            public UcWordKind Kind; public string En, Zh; public bool Flagged;
            /// kr0's easter egg: the 0 is brand pink and slashed (CLAUDE.md Brand); never vertical.
            public bool Kr0 => En == "kr0";
            /// The Chinese line is in Latin letters (kr0): never set top to bottom.
            public bool ZhLatin { get { foreach (char ch in Zh) if (ch >= 0x2E80) return false; return true; } }
        }

        public sealed class Glyph
        {
            public char C; public float Adv; public Vector2[] V; public int[] T; public Rect Box;   // em units
            public bool Ink => T != null && T.Length > 0;
        }

        [Serializable] class J { public string source, font; public int capHeight; public JW[] words; public JG[] glyphs; }
        [Serializable] class JW { public string kind, en, zh; public bool flagged; }
        [Serializable] class JG { public string c; public int adv; public int[] v, t, box; }

        public static readonly UcSignFont Empty = new UcSignFont();

        public readonly List<Word> Words = new List<Word>();
        /// The wayfinding words of the signs under the transit deck (kind "way" in the file; the ads takeover, 2026-12-06): never a shop or screen word, so Words and Of(kind) keep their lists.
        public readonly List<Word> Way = new List<Word>();
        readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
        readonly List<int>[] byKind = new List<int>[8];
        public float CapHeight = 0.733f;
        public string FontName = "";

        UcSignFont() { for (int i = 0; i < byKind.Length; i++) byKind[i] = new List<int>(); }

        public int Count => Words.Count;
        public int GlyphCount => glyphs.Count;
        /// The words of a kind (indices into Words), in the list's order.
        public IReadOnlyList<int> Of(UcWordKind k) => byKind[(int)k];
        public bool TryGlyph(char c, out Glyph g) => glyphs.TryGetValue(c, out g);

        public static bool TryKind(string s, out UcWordKind k) => Enum.TryParse(s, true, out k) && Enum.IsDefined(typeof(UcWordKind), k);

        /// Parses sign-words.json; a word whose kind is unknown is skipped.
        public static UcSignFont Parse(string json)
        {
            var f = new UcSignFont();
            if (string.IsNullOrEmpty(json)) return f;
            var j = JsonUtility.FromJson<J>(json);
            if (j == null) return f;
            f.FontName = j.font ?? "";
            if (j.capHeight > 0) f.CapHeight = j.capHeight / 1000f;
            if (j.words != null)
                foreach (var w in j.words)
                {
                    if (w != null && w.kind == "way" && !string.IsNullOrEmpty(w.en) && !string.IsNullOrEmpty(w.zh)) { f.Way.Add(new Word { Kind = UcWordKind.Market, En = w.en, Zh = w.zh, Flagged = w.flagged }); continue; }
                    if (w == null || !TryKind(w.kind, out var k) || string.IsNullOrEmpty(w.en) || string.IsNullOrEmpty(w.zh)) continue;
                    f.byKind[(int)k].Add(f.Words.Count);
                    f.Words.Add(new Word { Kind = k, En = w.en, Zh = w.zh, Flagged = w.flagged });
                }
            if (j.glyphs != null)
                foreach (var g in j.glyphs)
                {
                    if (g == null || string.IsNullOrEmpty(g.c)) continue;
                    var v = g.v ?? new int[0];
                    var pts = new Vector2[v.Length / 2];
                    for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(v[2 * i] / 1000f, v[2 * i + 1] / 1000f);
                    var b = g.box != null && g.box.Length == 4 ? Rect.MinMaxRect(g.box[0] / 1000f, g.box[1] / 1000f, g.box[2] / 1000f, g.box[3] / 1000f) : new Rect();
                    f.glyphs[g.c[0]] = new Glyph { C = g.c[0], Adv = g.adv / 1000f, V = pts, T = g.t ?? new int[0], Box = b };
                }
            return f;
        }

        /// The wayfinding word whose English is en, or -1.
        public int WayIndex(string en) { for (int i = 0; i < Way.Count; i++) if (Way[i].En == en) return i; return -1; }

        /// Every character of s has a glyph (spaces count).
        public bool Covers(string s) { foreach (char ch in s) if (!glyphs.ContainsKey(ch)) return false; return true; }
    }
}
