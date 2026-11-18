using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// Whose sign it is: a shop of the undercity, a State plate (red, slogans only), a megacorp ad face (cyan and magenta).
    public enum SignFaction : byte { Shop, State, Megacorp }

    /// One sign's wording: an English line and a Chinese line (Chinglish, art/style/hardlight-ink.md "Signs and lettering").
    public struct SignWord
    {
        public string Id, En, Zh, Tag;          // Tag: a small third line (megacorp tagline), may be null
        public SignFaction Faction;
        public BuildingKind Kind;                // the shop's building kind (None: any shop building)
        public bool PinkZero;                    // kr0's easter egg: the whole sign is brand pink, so the 0 is pink (CLAUDE.md Brand)
    }

    // The sign wording of the district, in one pure table so kr0 can swap any line (tech-artist buildings pass, 2026-11-18). Every string is
    // PROPOSED: the State slogans and the six shop names are ASSET-050's (art/specs/ASSET-050-street-kit-meshes.md, "State sign wording"); the
    // generic shop words marked (ta) are the tech artist's, descriptive (no proper noun, no brand). The Chinese lines are unchecked by a
    // native reader. Rules the tests pin (HardlightSignWordsTests): State slogans go on State plates only, shop names on shops only, the
    // megacorp line on megacorp ad faces only, kr0 Noodle only on a noodle shack, and the pick is a pure function of a hash.
    public static class SignWords
    {
        public static readonly SignWord[] All =
        {
            // shops (undercity neon: fascias, blades, verticals)
            new SignWord { Id = "lucky-noodle", En = "LUCKY NOODLE", Zh = "好运面馆", Faction = SignFaction.Shop, Kind = BuildingKind.Noodle },
            new SignWord { Id = "kr0-noodle", En = "kr0 NOODLE", Zh = "零号面", Faction = SignFaction.Shop, Kind = BuildingKind.Noodle, PinkZero = true },
            new SignWord { Id = "hot-soup", En = "HOT SOUP 24H", Zh = "热汤面", Faction = SignFaction.Shop, Kind = BuildingKind.Noodle },                 // (ta)
            new SignWord { Id = "cyber-cafe", En = "NET CAFE", Zh = "网吧", Faction = SignFaction.Shop, Kind = BuildingKind.Noodle },                     // (ta)
            new SignWord { Id = "happy-clinic", En = "HAPPY CLINIC", Zh = "快乐诊所", Faction = SignFaction.Shop, Kind = BuildingKind.Clinic },
            new SignWord { Id = "fresh-market", En = "FRESH FRESH MARKET", Zh = "新鲜市场", Faction = SignFaction.Shop, Kind = BuildingKind.Clinic },
            new SignWord { Id = "hug-lounge", En = "HUG LOUNGE", Zh = "拥抱馆", Faction = SignFaction.Shop, Kind = BuildingKind.Clinic },               // (ta) ASSET-029's hugging lounges
            new SignWord { Id = "transit-office", En = "TRANSIT OFFICE", Zh = "交通办公室", Tag = "PLEASE WAIT 请等待", Faction = SignFaction.Shop, Kind = BuildingKind.Transit },
            new SignWord { Id = "vr-escape", En = "VR ESCAPE ROOM", Zh = "虚拟逃脱", Faction = SignFaction.Shop, Kind = BuildingKind.Transit },       // (ta) ASSET-029's VR escape rooms
            // State plates (red, cheerful-dystopian)
            new SignWord { Id = "unity-mandatory", En = "UNITY IS MANDATORY", Zh = "团结是义务", Faction = SignFaction.State },
            new SignWord { Id = "smile-safe", En = "SMILE, YOU ARE SAFE", Zh = "微笑，你很安全", Faction = SignFaction.State },
            new SignWord { Id = "tidy-street", En = "A TIDY STREET IS A HAPPY STREET", Zh = "整洁街道，快乐街道", Faction = SignFaction.State },
            new SignWord { Id = "report-hug", En = "REPORT A NEIGHBOUR, EARN A HUG", Zh = "举报邻居，获得拥抱", Faction = SignFaction.State },
            new SignWord { Id = "safety-duty", En = "SAFETY IS EVERYONE'S DUTY", Zh = "安全人人有责", Faction = SignFaction.State },
            new SignWord { Id = "state-loves", En = "THE STATE LOVES YOU", Zh = "国家爱你", Faction = SignFaction.State },
            new SignWord { Id = "queue-calm", En = "QUEUE CALMLY, LIVE LONGER", Zh = "排队冷静，活得更久", Faction = SignFaction.State },
            new SignWord { Id = "many-faces", En = "MANY FACES, ONE STATE", Zh = "万人一心", Faction = SignFaction.State },
            new SignWord { Id = "annex-7", En = "STATE ANNEX 7 · AUTHORISED SMILES ONLY", Zh = "国家附楼七号", Faction = SignFaction.State, Kind = BuildingKind.StateAnnex },
            // megacorp ad faces (cyan and magenta, never crew pink)
            new SignWord { Id = "sky-glow", En = "SKY GLOW", Zh = "天光", Tag = "LIVE BRIGHTER 更亮生活", Faction = SignFaction.Megacorp, Kind = BuildingKind.Megacorp },
        };

        /// kr0 Noodle is rare: one noodle shack in this many (by its building hash) carries it.
        public const int Kr0OneIn = 7;

        static readonly int[] shopAny, stateAny, mega;
        static readonly Dictionary<BuildingKind, int[]> shopsOf = new Dictionary<BuildingKind, int[]>();
        static int kr0 = -1, annex = -1;

        static SignWords()
        {
            var any = new List<int>(); var st = new List<int>(); var mg = new List<int>();
            var by = new Dictionary<BuildingKind, List<int>>();
            for (int i = 0; i < All.Length; i++)
            {
                var w = All[i];
                if (w.PinkZero) { kr0 = i; continue; }
                switch (w.Faction)
                {
                    case SignFaction.Shop:
                        any.Add(i);
                        if (!by.TryGetValue(w.Kind, out var l)) by[w.Kind] = l = new List<int>();
                        l.Add(i); break;
                    case SignFaction.State: if (w.Kind == BuildingKind.StateAnnex) annex = i; else st.Add(i); break;
                    case SignFaction.Megacorp: mg.Add(i); break;
                }
            }
            shopAny = any.ToArray(); stateAny = st.ToArray(); mega = mg.ToArray();
            foreach (var kv in by) shopsOf[kv.Key] = kv.Value.ToArray();
        }

        /// The shop sign of a building of kind k (key: its building hash, so every sign on one building says the same name).
        public static int Shop(BuildingKind k, uint key)
        {
            key = Mix(key);
            if (k == BuildingKind.Noodle && kr0 >= 0 && key % Kr0OneIn == 0) return kr0;
            var set = shopsOf.TryGetValue(k, out var s) ? s : shopAny;
            return set[(int)((key >> 4) % (uint)set.Length)];
        }

        /// The shop sign of kind k, never the easter egg.
        public static int ShopNoEgg(BuildingKind k, uint key)
        {
            var set = shopsOf.TryGetValue(k, out var s) ? s : shopAny;
            return set[(int)((Mix(key) >> 4) % (uint)set.Length)];
        }

        /// A State plate's slogan; the annex plate names the annex now and then (one in three).
        public static int State(BuildingKind k, uint key)
        {
            key = Mix(key);
            if (k == BuildingKind.StateAnnex && annex >= 0 && key % 3 == 0) return annex;
            return stateAny[(int)((key >> 3) % (uint)stateAny.Length)];
        }

        /// A megacorp ad face's line.
        public static int Megacorp(uint key) => mega[(int)(Mix(key) % (uint)mega.Length)];

        /// Item.Word is the index plus one (0 = no words); null for 0 or out of range.
        public static SignWord? Of(int word) => word > 0 && word <= All.Length ? All[word - 1] : (SignWord?)null;

        static uint Mix(uint h) { unchecked { h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; h ^= h >> 16; return h; } }

        // The megacorp section's own colours (art/style/hardlight-ink.md: glossy cyan and magenta, never mixed with State posters and never crew pink).
        public static readonly Color MegaCyan = BoardPalette.Hex("38e1ff"), MegaMagenta = BoardPalette.Hex("d23cff");
        /// State tickers are government red.
        public static readonly Color StateTicker = BoardPalette.Hex("e0283c");
        public static readonly Color Kr0Pink = BoardPalette.Hex("ff4f9a");
    }

    // The sign word atlas (tech-artist buildings pass): every SignWords line set once at start with an OS font into one R8 texture, the
    // same one neon material the abstract glyphs used (so no new material and no new draw call). H entries are stacked lines (Chinese
    // over English, a tagline under), V entries the Chinese stacked top to bottom (English letters when the font has no CJK). A row of
    // the old radical glyphs is kept for the crew's graffiti. Safe fallbacks: no CJK glyph in the font gives English only; no usable font
    // gives null and the dressing keeps the radical glyphs.
    public sealed class SignAtlas
    {
        public const int W = 2048, H = 1024, Cell = 64, Gutter = 12;
        public Texture2D Tex;
        public bool HasZh;
        public string FontName;
        public Rect[] HRect, VRect;        // uv rects per SignWords.All index (width 0: no entry)
        public float[] HAspect, VAspect;   // entry width over height

        /// The first OS font that has Chinese (sans first), then a Latin sans; Unity's built-in font last.
        public static readonly string[] ZhFonts = { "Noto Sans CJK SC Bold", "Noto Sans CJK SC", "PingFang SC", "Hiragino Sans GB", "Heiti SC", "STHeiti", "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "WenQuanYi Zen Hei", "Source Han Sans SC", "Noto Sans Mono CJK SC Bold", "Droid Sans Fallback", "Noto Serif CJK SC" };
        public static readonly string[] LatinFonts = { "DejaVu Sans", "Liberation Sans", "Helvetica Neue", "Helvetica", "Arial", "Segoe UI", "Ubuntu" };
        const string ZhProbe = "面国爱";

        /// Uv of a run of n graffiti glyphs from cell g (the kept row of radicals along the top).
        public Rect Graffiti(int g, int n) => new Rect((g % 8) * Cell / (float)W, (H - Cell) / (float)H, n * Cell / (float)W, Cell / (float)H);

        struct Draw { public char C; public int Size; public float X, Y; }   // Y: baseline in atlas pixels
        struct Entry { public int Word; public bool V; public float Wd, Ht; public List<Draw> Ds; public int Zero; }

        public static SignAtlas Build(Color32[] glyphPx, int glyphSize, bool readable = false)
        {
            Font font = null; bool zh = false; string fname = null;
            try
            {
                var have = new HashSet<string>(Font.GetOSInstalledFontNames());
                foreach (var n in ZhFonts)
                {
                    if (!have.Contains(n)) continue;
                    var f = Font.CreateDynamicFontFromOSFont(n, 64);
                    if (f != null && Has(f, ZhProbe)) { font = f; zh = true; fname = n; break; }
                }
                if (font == null)
                    foreach (var n in LatinFonts)
                        if (have.Contains(n)) { font = Font.CreateDynamicFontFromOSFont(n, 64); fname = n; break; }
                if (font == null) { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); fname = "LegacyRuntime"; }
                if (font == null || !Has(font, "AZ")) return null;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var at = Render(font, zh, fname, glyphPx, glyphSize, readable);
                Debug.Log("HLSIGNS atlas " + (at != null ? "font " + fname + (zh ? " (Chinese)" : " (English only)") : "failed, radical glyphs") + " in " + sw.ElapsedMilliseconds + " ms");
                return at;
            }
            catch (System.Exception e) { Debug.LogWarning("SignAtlas: no sign words (" + e.Message + "); the radical glyphs stay"); return null; }
        }

        static bool Has(Font f, string s) { foreach (var c in s) if (!f.HasCharacter(c)) return false; return true; }

        const FontStyle Style = FontStyle.Bold;
        const int ZhSize = 64, EnSize = 30, EnBig = 48, TagSize = 22, VSize = 60;

        static SignAtlas Render(Font font, bool zh, string fname, Color32[] glyphPx, int glyphSize, bool readable)
        {
            var words = SignWords.All;
            // what each entry draws, and at which sizes
            var need = new Dictionary<int, System.Text.StringBuilder>();
            void Need(string s, int size) { if (string.IsNullOrEmpty(s)) return; if (!need.TryGetValue(size, out var sb)) need[size] = sb = new System.Text.StringBuilder(); sb.Append(s); }
            foreach (var w in words)
            {
                if (zh) { Need(w.Zh, ZhSize); Need(w.En, EnSize); Need(Tag(w, zh), TagSize); if (w.Faction == SignFaction.Shop) Need(w.Zh, VSize); }
                else { Need(w.En, EnBig); Need(Tag(w, zh), TagSize); if (w.Faction == SignFaction.Shop) Need(w.En, VSize); }
            }
            Need("国", ZhSize); Need("M", EnBig);
            bool rebuilt = false; void Rb(Font f) { if (f == font) rebuilt = true; }
            Font.textureRebuilt += Rb;
            try
            {
                for (int pass = 0; pass < 4; pass++)
                {
                    rebuilt = false;
                    foreach (var kv in need) font.RequestCharactersInTexture(kv.Value.ToString(), kv.Key, Style);
                    if (!rebuilt) break;
                }
            }
            finally { Font.textureRebuilt -= Rb; }

            float Adv(char c, int size) => font.GetCharacterInfo(c, out var ci, size, Style) ? ci.advance : size * 0.5f;
            float LineW(string s, int size) { float x = 0; foreach (var c in s) x += Adv(c, size); return x; }

            // ---- lay out every entry in its own box (origin bottom-left)
            var entries = new List<Entry>();
            for (int i = 0; i < words.Length; i++)
            {
                var w = words[i];
                var lines = new List<(string s, int size)>();
                if (zh) { lines.Add((w.Zh, ZhSize)); lines.Add((w.En, EnSize)); }
                else lines.Add((w.En, EnBig));
                var tag = Tag(w, zh); if (tag != null) lines.Add((tag, TagSize));
                entries.Add(Lines(i, lines, LineW, Adv));
                if (w.Faction == SignFaction.Shop) entries.Add(Stack(i, zh ? w.Zh : w.En.Replace(" ", ""), VSize, Adv));
            }

            // ---- shelf pack below the graffiti row; the flip marker sits bottom-right, its mirror top-right stays empty
            var at = new SignAtlas { HasZh = zh, FontName = fname, HRect = new Rect[words.Length], VRect = new Rect[words.Length], HAspect = new float[words.Length], VAspect = new float[words.Length] };
            var order = new List<int>(); for (int i = 0; i < entries.Count; i++) order.Add(i);
            order.Sort((a, b) => entries[b].Ht.CompareTo(entries[a].Ht));
            float sx = Gutter, sy = Gutter, shelf = 0, top = H - Cell - Gutter, right = W - 96 - Gutter;
            var placed = new Vector2[entries.Count];
            foreach (var k in order)
            {
                var e = entries[k];
                if (sx + e.Wd > right) { sx = Gutter; sy += shelf + Gutter; shelf = 0; }
                if (sy + e.Ht > top) { placed[k] = new Vector2(-1, -1); continue; }   // out of room: the sign keeps glyphs
                placed[k] = new Vector2(sx, sy); sx += e.Wd + Gutter; shelf = Mathf.Max(shelf, e.Ht);
            }

            // ---- draw: GL quads from the font texture into a render target, read back once. The quads are drawn with UI/Default (in the
            // project's Always Included shaders, so a player build keeps it) and _TextureSampleAdd (1,1,1,0): the alpha-only font texture
            // gives white with the glyph's coverage as alpha, the same as the font's own GUI/Text shader, which a player may strip.
            var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var prev = RenderTexture.active;
            var zeros = new List<Rect>();
            byte[] px = new byte[W * H];
            Material mat = null;
            try
            {
                var ui = Shader.Find("UI/Default");
                mat = ui != null ? new Material(ui) { mainTexture = font.material.mainTexture } : new Material(font.material);
                if (ui != null) mat.SetVector("_TextureSampleAdd", new Vector4(1f, 1f, 1f, 0f));
                RenderTexture.active = rt;
                GL.Clear(true, true, Color.clear);
                GL.PushMatrix(); GL.LoadPixelMatrix(0, W, 0, H);
                mat.SetPass(0);
                GL.Begin(GL.QUADS); GL.Color(Color.white);
                void Glyph(char c, int size, float x, float y)
                {
                    if (!font.GetCharacterInfo(c, out var ci, size, Style)) return;
                    GL.TexCoord(ci.uvBottomLeft); GL.Vertex3(x + ci.minX, y + ci.minY, 0);
                    GL.TexCoord(ci.uvTopLeft); GL.Vertex3(x + ci.minX, y + ci.maxY, 0);
                    GL.TexCoord(ci.uvTopRight); GL.Vertex3(x + ci.maxX, y + ci.maxY, 0);
                    GL.TexCoord(ci.uvBottomRight); GL.Vertex3(x + ci.maxX, y + ci.minY, 0);
                }
                for (int k = 0; k < entries.Count; k++)
                {
                    var e = entries[k]; var o = placed[k]; if (o.x < 0) continue;
                    for (int d = 0; d < e.Ds.Count; d++)
                    {
                        var dr = e.Ds[d];
                        Glyph(dr.C, dr.Size, o.x + dr.X, o.y + dr.Y);
                        if (d == e.Zero) zeros.Add(ZeroBox(font, dr, o));
                    }
                }
                // the flip marker: a solid-ish glyph in the bottom-right corner
                char mk = zh ? '国' : 'M'; int ms = zh ? ZhSize : EnBig;
                Glyph(mk, ms, W - 80, 14);
                GL.End(); GL.PopMatrix();
                var read = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
                read.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); read.Apply(false);
                var raw = read.GetRawTextureData<byte>();   // RGBA32: the red byte of each pixel, no Color32 copy
                for (int i = 0; i < px.Length; i++) px[i] = raw[i * 4];
                Object.DestroyImmediate(read);
            }
            finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); if (mat != null) Object.DestroyImmediate(mat); }

            // a read back upside down (some graphics APIs): the marker shows at the top instead, so flip every row
            long Cover(int y0) { long s = 0; for (int y = y0; y < y0 + 80; y++) for (int x = W - 90; x < W; x++) s += px[y * W + x]; return s; }
            long lo = Cover(0), hi = Cover(H - 80);
            if (lo == 0 && hi == 0) { Debug.LogWarning("SignAtlas: the font drew nothing (" + fname + "); the radical glyphs stay"); return null; }
            if (hi > lo) for (int y = 0; y < H / 2; y++) for (int x = 0; x < W; x++) { int a = y * W + x, b = (H - 1 - y) * W + x; var t = px[a]; px[a] = px[b]; px[b] = t; }
            for (int y = 0; y < 100; y++) for (int x = W - 100; x < W; x++) px[y * W + x] = 0;   // marker gone
            // a garbled atlas (strokes missing from most entries) is worse than no words: every placed entry must carry ink
            int blank = 0, placedN = 0;
            for (int k = 0; k < entries.Count; k++)
            {
                var e = entries[k]; var o = placed[k]; if (o.x < 0) continue;
                placedN++; long ink = 0;
                for (int y = (int)o.y; y < (int)(o.y + e.Ht) && ink == 0; y++) for (int x = (int)o.x; x < (int)(o.x + e.Wd); x++) ink += px[y * W + x];
                if (ink == 0) blank++;
            }
            if (placedN == 0 || blank > 0) { Debug.LogWarning("SignAtlas: " + blank + " of " + placedN + " entries blank (" + fname + "); the radical glyphs stay"); return null; }
            // kr0's zero gets its slash (the styled wordmark's slashed zero)
            foreach (var z in zeros) Slash(px, z);
            // the graffiti row: the old atlas's bottom row of radicals, cells 0..7 and 0..1 again so a run of 3 never wraps
            if (glyphPx != null)
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell * 10; x++)
                    {
                        int sxp = x % (Cell * 8); if (sxp >= glyphSize) continue;
                        px[(H - Cell + y) * W + x] = glyphPx[y * glyphSize + sxp].r;
                    }

            for (int k = 0; k < entries.Count; k++)
            {
                var e = entries[k]; var o = placed[k]; if (o.x < 0) continue;
                var r = new Rect(o.x / W, o.y / H, e.Wd / W, e.Ht / H);
                if (e.V) { at.VRect[e.Word] = r; at.VAspect[e.Word] = e.Wd / e.Ht; }
                else { at.HRect[e.Word] = r; at.HAspect[e.Word] = e.Wd / e.Ht; }
            }
            var tex = new Texture2D(W, H, TextureFormat.R8, true) { name = "hl sign words", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixelData(px, 0); tex.Apply(true, !readable);   // readable only for tests
            at.Tex = tex;
            return at;
        }

        static string Tag(SignWord w, bool zh)
        {
            if (w.Tag == null) return null;
            if (zh) return w.Tag;
            int cut = w.Tag.Length; for (int i = 0; i < w.Tag.Length; i++) if (w.Tag[i] > 0x2E7F) { cut = i; break; }   // English only: drop the CJK tail
            return w.Tag.Substring(0, cut).Trim();
        }

        const float Pad = 8f;

        // Lines stacked top to bottom, each centred; the box is the widest line plus padding.
        static Entry Lines(int word, List<(string s, int size)> lines, System.Func<string, int, float> lineW, System.Func<char, int, float> adv)
        {
            var e = new Entry { Word = word, Ds = new List<Draw>(), Zero = -1 };
            float wMax = 0, hSum = 0;
            foreach (var l in lines) { wMax = Mathf.Max(wMax, lineW(l.s, l.size)); hSum += l.size * 1.12f; }
            e.Wd = Mathf.Ceil(wMax + Pad * 2); e.Ht = Mathf.Ceil(hSum + Pad * 2);
            float y = e.Ht - Pad;
            foreach (var l in lines)
            {
                y -= l.size * 1.12f;
                float x = (e.Wd - lineW(l.s, l.size)) * 0.5f, base0 = y + l.size * 0.2f;
                for (int i = 0; i < l.s.Length; i++)
                {
                    char c = l.s[i];
                    if (SignWords.All[word].PinkZero && c == '0' && e.Zero < 0) e.Zero = e.Ds.Count;
                    e.Ds.Add(new Draw { C = c, Size = l.size, X = x, Y = base0 });
                    x += adv(c, l.size);
                }
            }
            return e;
        }

        // Characters stacked top to bottom, each centred on the column.
        static Entry Stack(int word, string s, int size, System.Func<char, int, float> adv)
        {
            var e = new Entry { Word = word, V = true, Ds = new List<Draw>(), Zero = -1 };
            float step = size * 1.06f, colW = 0;
            foreach (var c in s) colW = Mathf.Max(colW, adv(c, size));
            e.Wd = Mathf.Ceil(colW + Pad * 2); e.Ht = Mathf.Ceil(step * s.Length + Pad * 2);
            float y = e.Ht - Pad;
            foreach (var c in s)
            {
                y -= step;
                if (SignWords.All[word].PinkZero && c == '0' && e.Zero < 0) e.Zero = e.Ds.Count;
                e.Ds.Add(new Draw { C = c, Size = size, X = (e.Wd - adv(c, size)) * 0.5f, Y = y + size * 0.2f });
            }
            return e;
        }

        static Rect ZeroBox(Font font, Draw d, Vector2 o)
        {
            font.GetCharacterInfo(d.C, out var ci, d.Size, Style);
            return new Rect(o.x + d.X + ci.minX, o.y + d.Y + ci.minY, ci.maxX - ci.minX, ci.maxY - ci.minY);
        }

        // A slash from the zero's bottom-left to its top-right, as thick as its stroke.
        static void Slash(byte[] px, Rect z)
        {
            float t = Mathf.Max(1.5f, z.width * 0.11f);
            var a = new Vector2(z.xMin + z.width * 0.12f, z.yMin + z.height * 0.1f); var b = new Vector2(z.xMax - z.width * 0.12f, z.yMax - z.height * 0.1f);
            var ab = b - a; float l2 = Mathf.Max(1e-3f, ab.sqrMagnitude);
            for (int y = Mathf.FloorToInt(z.yMin) - 2; y <= Mathf.CeilToInt(z.yMax) + 2; y++)
                for (int x = Mathf.FloorToInt(z.xMin) - 2; x <= Mathf.CeilToInt(z.xMax) + 2; x++)
                {
                    if (x < 0 || y < 0 || x >= W || y >= H) continue;
                    var p = new Vector2(x, y); float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                    byte v = (byte)(255 * Mathf.Clamp01(t * 0.5f - Vector2.Distance(p, a + ab * k) + 0.5f));
                    int i = y * W + x; if (v > px[i]) px[i] = v;
                }
        }
    }
}
