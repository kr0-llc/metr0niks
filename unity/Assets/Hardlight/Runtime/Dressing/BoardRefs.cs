using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// The two board families (art/style/hardlight-ink.md, Signs and lettering): State propaganda (red constructivist, smiles) and
    /// megacorp ads (glossy cyan and magenta). Never on one face or one building together.
    public enum Faction : byte { State, Commerce }

    /// One canon ASSET-042 cut a board can show. Pic is the picture rect in fractions of the cut (v up, 0 at the bottom). Slogan cuts
    /// (kr0 feedback a6026d0a, 2026-11-23) carry the canon's clean slogan lettering, so their Pic is the whole poster, words included:
    /// never cropped through a word; boards and tiles letterbox it (Contain). The other cuts have garbled image-model words (art/bible.md,
    /// Text in images): their Pic lies clear of every Band, where the lettering is. A test checks both.
    public struct BoardCut
    {
        public string Id; public Faction Fac; public int W, H; public Rect Pic; public bool Words, Slogan; public Rect[] Bands;
        public float Aspect => W / (float)H;
        public float PicAspect => Pic.width * W / (Pic.height * H);
    }

    // Board art refs (BOARD.md, Propaganda, billboards and street props, item 1): the two family atlases and their rect JSON, held by one
    // ScriptableObject in Resources (Resources/HlBoardRefs.asset) the way HlShaderRefs holds the shaders. The textures stay in Art/Boards,
    // outside Resources (npm test caps every Resources file at 2 MB). The atlases are tools/boards/pack_v0.py's repack of the canon cuts.
    public sealed class BoardRefs : ScriptableObject
    {
        public Texture2D state, commerce;
        public TextAsset rects;

        /// Free pack prefabs for StreetPropKit rows whose Source is PackPrefab (empty until kr0 adds a pack; research/2026-11-16-asset-store-free-street-props.md).
        [Serializable] public class PropPrefab { public StreetPropKind kind; public GameObject prefab; }
        public PropPrefab[] propPrefabs = new PropPrefab[0];

        public bool PrefabFor(StreetPropKind k, out GameObject prefab)
        {
            prefab = null;
            if (propPrefabs != null) foreach (var p in propPrefabs) if (p != null && p.kind == k && p.prefab != null) { prefab = p.prefab; return true; }
            return false;
        }

        static Rect Top(float x0, float top, float x1, float bottom) => new Rect(x0, 1f - bottom, x1 - x0, bottom - top);   // from top-down fractions

        /// The cuts, by family. Pic and Bands come from the cuts read at 10 percent steps (tools/boards, 2026-11-16).
        public static readonly BoardCut[] Cuts =
        {
            new BoardCut { Id = "a-eye-crowd", Fac = Faction.State, W = 678, H = 829, Words = true, Slogan = true, Pic = Top(.012f, .010f, .988f, .990f), Bands = new[] { Top(0, .775f, 1, 1) } },
            new BoardCut { Id = "a-brick-hands", Fac = Faction.State, W = 393, H = 411, Words = true, Slogan = true, Pic = Top(.015f, .015f, .985f, .985f), Bands = new[] { Top(0, .72f, 1, 1) } },
            new BoardCut { Id = "a-many-hands", Fac = Faction.State, W = 373, H = 411, Words = true, Slogan = true, Pic = Top(.015f, .015f, .985f, .985f), Bands = new[] { Top(0, .72f, 1, 1) } },
            new BoardCut { Id = "a-gear-heart", Fac = Faction.State, W = 339, H = 410, Words = true, Slogan = true, Pic = Top(.015f, .015f, .985f, .985f), Bands = new[] { Top(0, .73f, 1, 1) } },
            new BoardCut { Id = "a-labor-tower", Fac = Faction.State, W = 506, H = 774, Words = true, Slogan = true, Pic = Top(.012f, .010f, .988f, .992f), Bands = new[] { Top(0, .74f, 1, 1) } },
            new BoardCut { Id = "a-officer-drones", Fac = Faction.State, W = 470, H = 896, Words = true, Slogan = true, Pic = Top(.02f, .005f, 1f, .995f), Bands = new[] { Top(0, .85f, 1, 1) } },   // the English line starts at 0.858 (pixel scan), the picture ends near 0.84
            new BoardCut { Id = "a-feeds-all", Fac = Faction.State, W = 504, H = 787, Words = true, Slogan = true, Pic = Top(.012f, .008f, .988f, .992f), Bands = new[] { Top(0, 0, 1, .245f), Top(0, .805f, 1, 1) } },   // the Nutrient+ wrappers stay (canon, narrative-consistency pass)
            new BoardCut { Id = "f-eye-truss", Fac = Faction.State, W = 603, H = 386, Words = true, Pic = Top(.10f, .10f, .90f, .58f), Bands = new[] { Top(0, .60f, 1, .82f) } },
            new BoardCut { Id = "b-exec-smile", Fac = Faction.Commerce, W = 520, H = 411, Words = true, Pic = Top(.05f, .07f, .70f, .72f), Bands = new[] { Top(0, .78f, 1, .97f), Top(.74f, .03f, 1, .22f) } },
            new BoardCut { Id = "b-grin", Fac = Faction.Commerce, W = 586, H = 498, Words = true, Slogan = true, Pic = Top(.045f, .10f, .94f, .975f), Bands = new[] { Top(0, .80f, 1, .97f), Top(0, .59f, 1, .80f) } },
            new BoardCut { Id = "b-helper-bot", Fac = Faction.Commerce, W = 610, H = 486, Words = true, Slogan = true, Pic = Top(.085f, .09f, .96f, .90f), Bands = new[] { Top(.65f, .10f, .92f, .28f), Top(0, .70f, 1, .90f) } },
            new BoardCut { Id = "b-holo-doctor", Fac = Faction.Commerce, W = 345, H = 643, Words = false, Pic = Top(.08f, .03f, .92f, .72f), Bands = new Rect[0] },
            new BoardCut { Id = "b-pill-pack", Fac = Faction.Commerce, W = 457, H = 592, Words = false, Pic = Top(.06f, .04f, .94f, .96f), Bands = new Rect[0] },
            new BoardCut { Id = "b-umbrella-family", Fac = Faction.Commerce, W = 504, H = 594, Words = true, Slogan = true, Pic = Top(.04f, .012f, .945f, .955f), Bands = new[] { Top(0, .80f, 1, .97f) } },
        };

        /// Cuts kept off v0 and why (narrative-consistency 2026-11-16 and the plan): a test checks none is in Cuts.
        public static readonly string[] Excluded = { "a-not-ours", "b-metro-fuel-a", "b-metro-fuel-b", "b-titan-flex", "a-re-education", "f-torn-fist", "b-nutrient", "b-hacked-skull" };

        /// The Commerce family's tint in the board material (NC-8): it pulls the ads' magenta at least 20 degrees of hue off crew pink #ff4f9a.
        public static readonly Color CommerceTint = new Color(0.82f, 0.9f, 1f, 1f);

        /// The colour a cut's lit face throws (holograms and ads pass, change 7: ad spill takes the picture's colour): the mean of the brighter half of its
        /// picture, read from the two atlases (tech-artist 2026-11-30), at full value. Pale by nature (saturation 0.04 to 0.5); warm white for an unknown id.
        public static Color GlowOf(string id)
        {
            if (glow == null)   // built on first use (never in a static initialiser of a ScriptableObject)
            {
                glow = new Dictionary<string, Color>();
                for (int i = 0; i < GlowHex.Length; i += 2) glow[GlowHex[i]] = H(GlowHex[i + 1]);
            }
            return id != null && glow.TryGetValue(id, out var c) ? c : WarmGlow;
        }
        public static Color GlowOf(int cut) => cut >= 0 && cut < Cuts.Length ? GlowOf(Cuts[cut].Id) : WarmGlow;
        static readonly Color WarmGlow = new Color(1f, 0.94f, 0.82f, 1f);
        /// Id, hex pairs: the brighter half's mean of each cut's picture.
        public static readonly string[] GlowHex =
        {
            "a-brick-hands", "d1a793", "a-eye-crowd", "c79b8a", "a-feeds-all", "e1bda9", "a-gear-heart", "c58b7b",
            "a-labor-tower", "dcbca7", "a-many-hands", "dbb19e", "a-officer-drones", "e5c4b1", "f-eye-truss", "b65a5b",
            "b-exec-smile", "95d3df", "b-grin", "dac5bc", "b-helper-bot", "baced2", "b-holo-doctor", "b0f2f5",
            "b-pill-pack", "bdbfc4", "b-umbrella-family", "bdc5cf",
        };
        static Dictionary<string, Color> glow;
        // a hex at full value (the glow is a hue and a saturation; the source's own gain sets how bright)
        static Color H(string hex)
        {
            int v = Convert.ToInt32(hex, 16);
            Color.RGBToHSV(new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f), out float h, out float s, out _);
            var o = Color.HSVToRGB(h, s, 1f); o.a = 1f; return o;
        }

        static int[] stateIdx, commerceIdx;
        /// Indices into Cuts of one family, in table order.
        public static int[] Of(Faction f)
        {
            if (stateIdx == null)
            {
                var s = new List<int>(); var c = new List<int>();
                for (int i = 0; i < Cuts.Length; i++) (Cuts[i].Fac == Faction.State ? s : c).Add(i);
                stateIdx = s.ToArray(); commerceIdx = c.ToArray();
            }
            return f == Faction.State ? stateIdx : commerceIdx;
        }

        /// The picture rect cropped to a face of aspect w / h, centred (so a wide pole board takes a band of a tall poster). Cut fractions, v up.
        public static Rect Fit(in BoardCut c, float aspect)
        {
            if (c.Slogan) return c.Pic;   // the whole poster, slogan and all: callers letterbox with Contain
            var p = c.Pic; float a = c.PicAspect;
            if (a > aspect) { float nw = p.width * aspect / a; return new Rect(p.x + (p.width - nw) * 0.5f, p.y, nw, p.height); }
            float nh = p.height * a / aspect; return new Rect(p.x, p.y + (p.height - nh) * 0.5f, p.width, nh);
        }

        /// The largest box of the cut's own picture aspect inside `box` (a slogan cut is letterboxed, never stretched or cropped through a word).
        public static Vector2 Contain(in BoardCut c, Vector2 box)
        {
            float a = c.PicAspect, w = box.x, h = w / a;
            if (h > box.y) { h = box.y; w = h * a; }
            return new Vector2(w, h);
        }

        // ---- the atlas rects (JSON from tools/boards/pack_v0.py)

        [Serializable] public class InkLine { public float a, b; }   // a line of lettering found in the cut's pixels by tools/boards/pack_v0.py: top and bottom, fractions of the cut from the top
        [Serializable] public class RectJson { public string id, family; public int x, y, w, h; public float u0, v0, u1, v1; public InkLine[] ink; }
        [Serializable] public class AtlasInfo { public string file, magenta; public int width, height; }
        [Serializable] public class Atlases { public AtlasInfo state, commerce; }
        [Serializable] public class AtlasJson { public Atlases atlases; public RectJson[] rects; }

        AtlasJson parsed; Dictionary<string, RectJson> byId;
        public AtlasJson Json { get { Parse(); return parsed; } }

        void Parse()
        {
            if (parsed != null || rects == null) return;
            parsed = JsonUtility.FromJson<AtlasJson>(rects.text);
            byId = new Dictionary<string, RectJson>();
            foreach (var r in parsed.rects) byId[r.id] = r;
        }

        /// The atlas UV rect of a cut (v up), or false when the atlas does not hold it.
        public bool TryUv(string id, out Rect uv)
        {
            Parse(); uv = default;
            if (byId == null || !byId.TryGetValue(id, out var r)) return false;
            uv = new Rect(r.u0, r.v0, r.u1 - r.u0, r.v1 - r.v0); return true;
        }

        /// A rect in cut fractions mapped into the atlas, half a texel in so a neighbour never bleeds across.
        public static Rect Into(Rect atlas, Rect frac, float texel)
        {
            float x0 = atlas.x + frac.x * atlas.width, y0 = atlas.y + frac.y * atlas.height;
            float x1 = x0 + frac.width * atlas.width, y1 = y0 + frac.height * atlas.height;
            return Rect.MinMaxRect(x0 + texel, y0 + texel, x1 - texel, y1 - texel);
        }

        // ---- Round 3: the commerce atlas under the Undercity look (kr0 2026-12-01: no cyan on commerce, pink only 35 degrees or more off the Krew pink).
        // The canon art file is never edited: a copy of the atlas is hue-mapped once at runtime (BoardPalette.CommerceSafe) and the commerce materials use it.
        static Texture2D ucCommerce; static readonly Dictionary<Texture, Texture2D> ucMapped = new Dictionary<Texture, Texture2D>();
        public static Texture2D UndercityCommerceCached => ucCommerce;
        /// The commerce atlas with its cyan turned white or amber and its pinks moved off the Krew pink; the source texture is untouched. Cached per source.
        public static Texture2D UndercityCommerce(Texture2D src) { var o = UndercityRemap(src); if (!ReferenceEquals(o, src)) ucCommerce = o; return o; }

        /// A copy of any texture (the atlas, a kit GLB's baked colour) hue-mapped by BoardPalette.CommerceSafe: cyan and teal go white or amber, pink moves 35 degrees or more off the Krew pink. The source is never edited;
        /// the copy is cached per source and read back through the GPU, so a non-readable texture works. Returns the source when it is null or there is no GPU.
        public static Texture2D UndercityRemap(Texture2D src)
        {
            if (src == null) return null;
            if (ucMapped.TryGetValue(src, out var hit) && hit != null) return hit;
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return src;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            var o = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true, false) { name = src.name + " undercity", wrapMode = src.wrapMode, filterMode = src.filterMode, anisoLevel = src.anisoLevel };
            Graphics.Blit(src, rt); RenderTexture.active = rt;
            o.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0, false); RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = o.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var p = px[i]; int mx = Mathf.Max(p.r, Mathf.Max(p.g, p.b)), mn = Mathf.Min(p.r, Mathf.Min(p.g, p.b));
                if (mx < 77 || mx - mn < 0.08f * mx) continue;   // dark or grey: no hue to move
                var c = BoardPalette.CommerceSafe(new Color32(p.r, p.g, p.b, p.a), 0.08f); px[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), p.a);
            }
            o.SetPixels32(px); o.Apply(true, false);
            ucMapped[src] = o; return o;
        }

        static BoardRefs cached;
        /// The refs asset (one Resources.Load, cached); null when it is missing (the boards then draw frames and slots only).
        public static BoardRefs Load()
        {
            // kr0 report 08484338 (2026-12-07): the Editor keeps statics across plays (no domain reload), and an unloaded asset is a destroyed
            // object that is not C# null; a one-shot `tried` flag kept handing it back, so the report's NEW poster drew its title card. Unity's
            // == null sees the destroyed object, so load again whenever the cache is gone.
            if (cached == null) cached = Resources.Load<BoardRefs>("HlBoardRefs");
            return cached;
        }
    }
}
