using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime.Dressing
{
    // The board view (BOARD.md, Propaganda, billboards and street props, items 1, 3, 6 and 9). Wall-hung boards (paste-ups, the banner and
    // plate fields, wall billboards, the plaza screen, the ad tower) draw into their region: frames and slots into the region's lit mesh,
    // faces into one State and one Commerce mesh (two more for the lit screens), so they fall with their chunk like every sign. Pole and
    // rooftop boards are their own objects (at most 14): they ride their chunk through the props list, and one allocation-free check a frame
    // hides any that stands between the camera and the mech. Plain, readable boards only: BoardLook (tech-artist) adds the night look.
    public sealed partial class HlDressing
    {
        public readonly List<Board> Boards = new List<Board>();
        /// HlNeonSpill's candidates: the dressing's Items followed by the lit board faces (plaza screen, ad tower), as ad signs. Items itself
        /// never changes with the boards.
        public readonly List<Item> SpillItems = new List<Item>();
        List<Item> ucSpill;   // the Undercity pass's copy of SpillItems (hidden shutters out, shop neon tinted, lit signs in); null off the Undercity
        /// What the neon spill picks from: the Undercity copy when that look is built, else SpillItems.
        public List<Item> SpillCandidates => ucSpill ?? SpillItems;

        // Dao pays for propaganda (GDD-D135): the Place indices of the boards torn down this raid. A torn board is left out of its region's mesh (the region is
        // rebuilt) or, for a pole or roof board, its object is hidden. Kept across a look rebuild of the same district; cleared for a new one.
        readonly HashSet<int> tornBoards = new HashSet<int>();
        District tornFor;
        public int TornCount => tornBoards.Count;
        public bool IsTorn(int place) => tornBoards.Contains(place);

        /// Tears the board at its index in Boards (= Billboards.Place order) out of the view. False when it was already down or out of range.
        public bool TearBoard(int place)
        {
            if (place < 0 || place >= Boards.Count || !tornBoards.Add(place)) return false;
            var b = Boards[place];
            if (b.Lit) { SpillItems.RemoveAll(it => it.Ad && it.Chunk == b.Chunk && it.Pos == b.Pos); ucSpill?.RemoveAll(it => it.Ad && it.Chunk == b.Chunk && it.Pos == b.Pos); }   // a torn screen throws no light
            if (b.Standalone)
            {
                for (int i = 0; i < stands.Count; i++) if (stands[i].Index == place && stands[i].Go != null) stands[i].Go.SetActive(false);
                return true;
            }
            dirtyRegions.Add(RegionOf(b.Pos));   // LateUpdate rebuilds the region without it
            return true;
        }

        Material stateMat, commerceMat, stateLitMat, commerceLitMat, stateGlowMat, commerceGlowMat;   // Glow: Hardlight/Screen board faces (`look adpics`)
        BoardRefs boardRefs; float boardGlow;
        readonly MeshB bState = new MeshB(), bCommerce = new MeshB(), bStateLit = new MeshB(), bCommerceLit = new MeshB();
        static readonly Color Gunmetal = BoardPalette.Hex("3a3c58"), FrameDark = BoardPalette.Hex("24233a"), CommerceInk = BoardPalette.Hex("1d1b2c");
        /// The floodlight on a lit board face at full night (flat _EmissionColor until HlInkLit takes its _BaseGlow line; every channel at most 1).
        public static readonly Color Flood = new Color(0.4f, 0.38f, 0.34f, 1f);   // added flat on the face: more washes the picture out (captures 2026-11-16)
        static readonly Color SpillWarm = BoardPalette.Hex("fff0d0");

        /// Round 3: a commerce board's spill colour under the Undercity look has no cyan and no Krew pink (BoardPalette.CommerceSafe); every other board keeps the picture's own.
        static Color UcCommerceSpill(Board b, Color c) => b.Fac == Faction.Commerce && BoardPalette.UndercityLevel && LookProfile.Undercity ? BoardPalette.CommerceSafe(c) : c;
        bool commerceIsUc;
        /// Round 3: the materials outlive a level, so each placement re-reads which commerce atlas the level wants (the hue-mapped copy under the Undercity look, the canon file elsewhere).
        void CommerceAtlasFollowsLevel()
        {
            var src = boardRefs != null ? boardRefs.commerce : null; if (src == null) return;
            bool want = BoardPalette.UndercityLevel && LookProfile.Undercity;
            if (want == commerceIsUc) return;
            var tex = want ? BoardRefs.UndercityCommerce(src) : src; commerceIsUc = want && !ReferenceEquals(tex, src);
            foreach (var m in new[] { commerceMat, commerceLitMat, commerceGlowMat }) if (m != null) m.SetTexture("_BaseMap", tex);
        }

        void PlaceBoards(District d, int seed)
        {
            CommerceAtlasFollowsLevel();
            Boards.Clear(); ucSpill = null; SpillItems.Clear(); SpillItems.AddRange(Items);
            if (!ReferenceEquals(tornFor, d)) { tornBoards.Clear(); tornFor = d; }
            if (!LookProfile.Boards) return;
            Boards.AddRange(Billboards.Place(d, seed, Items));
            foreach (var b in Boards)
                if (b.Lit) SpillItems.Add(new Item { Kind = Kind.VerticalSign, Ad = true, Chunk = b.Chunk, Pos = b.Pos, Size = new Vector3(b.W, b.H, 0.5f), Dir = b.Dir, Colour = LookProfile.WashSrc ? UcCommerceSpill(b, BoardRefs.GlowOf(b.Cut)) : SpillWarm, Cy = b.StreetY });   // `look washsrc`: the picture's own colour (holograms and ads change 7)
        }

        void BoardMaterials()
        {
            boardRefs = BoardRefs.Load();
            Texture2D st = boardRefs != null ? boardRefs.state : null, co = boardRefs != null ? boardRefs.commerce : null;
            if (co != null && BoardPalette.UndercityLevel && LookProfile.Undercity) co = BoardRefs.UndercityCommerce(co);   // round 3: no cyan, pink 35 degrees off the Krew's, on the commerce art
            commerceIsUc = ReferenceEquals(co, BoardRefs.UndercityCommerceCached);
            if (st != null) st.wrapMode = TextureWrapMode.Clamp;
            if (co != null) co.wrapMode = TextureWrapMode.Clamp;
            Material M(string name, Texture2D tex, Color tint)
            {
                var m = new Material(HlPalette.Lit) { name = name };
                m.SetColor("_BaseColor", tint); m.SetFloat("_UseVertexColor", 1f); m.SetFloat("_WashScale", 0.6f);   // vertex colour on: HlInkLit paints no window cells
                if (tex != null) m.SetTexture("_BaseMap", tex);
                m.SetColor("_EmissionColor", Color.black);
                return m;
            }
            stateMat = M("hl boards state", st, Color.white);
            commerceMat = M("hl boards commerce", co, BoardRefs.CommerceTint);
            stateLitMat = M("hl boards state lit", st, Color.white);
            commerceLitMat = M("hl boards commerce lit", co, BoardRefs.CommerceTint);
            // holograms and ads change 3 (`look adpics`): the lit faces glow with their own picture (Hardlight/Screen, mode 1) instead of the flat grey flood;
            // `look adpics off` keeps HlInkLit and the flood exactly as before
            Material G(string name, Texture2D tex, Color tint)
            {
                var m = HlShaderRefs.NewMaterial("Hardlight/Screen", name); if (m == null) return null;
                if (tex != null) m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", tint); m.SetFloat("_Mode", 1f); m.SetFloat("_Day", BoardDay); m.SetFloat("_Glow", BoardNight);
                m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.Zero); m.SetFloat("_ZWrite", 1f); m.renderQueue = 2000;
                return m;
            }
            stateGlowMat = G("hl boards state glow", st, Color.white);
            commerceGlowMat = G("hl boards commerce glow", co, BoardRefs.CommerceTint);
            SetBoardGlow(boardGlow);
        }

        /// The lit faces' floodlight: level 0 (day) to 1 (night), from the sign schedule. Posters and printed boards never emit.
        public void SetBoardGlow(float level)
        {
            boardGlow = Mathf.Clamp01(level);
            var e = Flood * boardGlow; e.a = 1f;
            if (stateLitMat != null) stateLitMat.SetColor("_EmissionColor", e);
            if (commerceLitMat != null) commerceLitMat.SetColor("_EmissionColor", e);
            if (stateGlowMat != null) stateGlowMat.SetFloat("_Level", boardGlow);
            if (commerceGlowMat != null) commerceGlowMat.SetFloat("_Level", boardGlow);
        }

        /// A lit face's brightness by day and its picture's glow at full night (Hardlight/Screen, `look adpics`).
        public const float BoardDay = 0.9f, BoardNight = 1.15f;

        public Material BoardMaterial(Faction f, bool lit) => lit ? LitMat(f) : f == Faction.State ? stateMat : commerceMat;
        Material LitMat(Faction f)
        {
            bool glow = LookProfile.AdPics && stateGlowMat != null && commerceGlowMat != null;
            return f == Faction.State ? (glow ? stateGlowMat : stateLitMat) : (glow ? commerceGlowMat : commerceLitMat);
        }
        public float BoardGlow => boardGlow;

        // ---- drawing

        Rect BoardUv(in Board b, float aspect, bool full)
        {
            var cut = BoardRefs.Cuts[b.Cut];
            if (boardRefs == null || !boardRefs.TryUv(cut.Id, out var atlas)) return new Rect(0, 0, 0.001f, 0.001f);
            var frac = full ? new Rect(0, 0, 1, 1) : BoardRefs.Fit(cut, aspect);
            return BoardRefs.Into(atlas, frac, 0.5f / 2048f);
        }

        /// The UV rect a board's picture samples in the default look (tests read it: never a band with drawn words).
        public static Rect PictureFrac(in Board b) => BoardRefs.Fit(BoardRefs.Cuts[b.Cut], b.W / b.H);

        MeshB FaceMesh(in Board b) => b.Fac == Faction.State ? (b.Lit ? bStateLit : bState) : (b.Lit ? bCommerceLit : bCommerce);

        void DrawBoards(int key, int chunk)
        {
            bState.Clear(); bCommerce.Clear(); bStateLit.Clear(); bCommerceLit.Clear();
            for (int i = 0; i < Boards.Count; i++)
            {
                var b = Boards[i];
                if (b.Standalone || tornBoards.Contains(i) || coveredBoards.Contains(i)) continue;
                bool draw = chunk == 0 ? RegionOf(b.Pos) == key && !gone.Contains(b.Chunk) : b.Chunk == chunk && !gone.Contains(b.Chunk);
                if (draw) DrawBoard(b, lit, FaceMesh(b), neon);
            }
        }

        void EmitBoards(GameObject root)
        {
            Emit(root, "boards state", bState, stateMat, false);
            Emit(root, "boards commerce", bCommerce, commerceMat, false);
            Emit(root, "boards state lit", bStateLit, LitMat(Faction.State), false);
            Emit(root, "boards commerce lit", bCommerceLit, LitMat(Faction.Commerce), false);
        }

        // One board: its face (picture and text slot, or the whole cut under `look boardwords on`), frame, scaffold or pole, and tag (DrawBoardUpright), then the rooftop lean.
        void DrawBoard(in Board b, MeshB frame, MeshB face, MeshB tags)
        {
            int fr0 = frame.V.Count, fc0 = face.V.Count, tg0 = tags.V.Count;
            DrawBoardUpright(b, frame, face, tags);
            // holograms and ads change 6 (`look adface`): a rooftop board leans back RoofCant degrees about its panel's bottom edge, so its face looks up at
            // the high play camera (legs and catwalk stay; the frame, face, lamps and tag above the bottom edge turn)
            if (b.Kind == BoardKind.Rooftop && LookProfile.AdFace)
            {
                var pivot = new Vector3(b.Pos.x, b.Bottom, b.Pos.z); var axis = Billboards.Tangent(b.Dir); float minY = b.Bottom - 0.01f;
                TiltAbove(frame, fr0, pivot, axis, RoofCant, minY); TiltAbove(face, fc0, pivot, axis, RoofCant, minY); TiltAbove(tags, tg0, pivot, axis, RoofCant, minY);
            }
        }

        /// Change 6: degrees a rooftop board leans back (its top away from the street).
        public const float RoofCant = 30f;

        /// Turns the vertices of m from index `from` that stand at minY or higher by deg degrees about axis through pivot (normals too).
        internal static void TiltAbove(MeshB m, int from, Vector3 pivot, Vector3 axis, float deg, float minY)
        {
            var q = Quaternion.AngleAxis(deg, axis);
            for (int i = from; i < m.V.Count; i++)
            {
                if (m.V[i].y < minY) continue;
                m.V[i] = pivot + q * (m.V[i] - pivot);
                if (i < m.N.Count) m.N[i] = q * m.N[i];
            }
        }

        void DrawBoardUpright(in Board b, MeshB frame, MeshB face, MeshB tags)
        {
            var n = Billboards.Outward(b.Dir); var t = Billboards.Tangent(b.Dir); var rot = Quaternion.LookRotation(n, Vector3.up);
            var cut = BoardRefs.Cuts[b.Cut];
            float total = b.H + b.Slot;
            var mid = b.Pos - Vector3.up * (b.Slot * 0.5f);     // the centre of picture plus slot
            if (LookProfile.BoardWords)
            {
                // the cut as kr0 kept it, words drawn, letterboxed in the same rectangle
                float a = cut.Aspect, w = b.W, h = w / a; if (h > total) { h = total; w = h * a; }
                face.Sheet(mid + n * 0.01f, n, w, h, Color.white, BoardUv(b, a, true));
            }
            else if (cut.Slogan)
            {
                // a poster with its slogan: the whole Pic, letterboxed (never stretched or cropped through a word) in the picture and slot area; the slot's glyph blocks stay off
                bool paste = b.Kind == BoardKind.PasteUp;
                var sz = BoardRefs.Contain(cut, new Vector2(b.W, paste ? b.H : total));
                int tear = b.Torn ? (int)((b.Hash >> 3) & 3) : -1;
                face.Sheet((paste ? b.Pos : mid) + n * 0.01f, n, sz.x, sz.y, b.Torn ? new Color(0.9f, 0.88f, 0.86f) : Color.white, BoardUv(b, sz.x / sz.y, false), tear, 0.25f + ((b.Hash >> 6) & 3) * 0.06f);
            }
            else
            {
                int tear = b.Torn ? (int)((b.Hash >> 3) & 3) : -1;
                face.Sheet(b.Pos + n * 0.01f, n, b.W, b.H, b.Torn ? new Color(0.9f, 0.88f, 0.86f) : Color.white, BoardUv(b, b.W / b.H, false), tear, 0.25f + ((b.Hash >> 6) & 3) * 0.06f);
                if (b.Slot > 0f) Slot(b, frame, n, rot);
            }
            if (b.Tagged) tags.Quad(b.Pos + n * 0.03f + Vector3.up * (b.H * 0.12f), rot, new Vector3(b.W * 0.95f, b.H * 0.45f, 0), b.Tag * 0.55f, GlyphRun(b.TagGlyph), 0.2f);
            switch (b.Kind)
            {
                case BoardKind.Wall: case BoardKind.AdTower: Framed(frame, b, n, rot, mid, total); break;
                case BoardKind.PlazaScreen:
                    Framed(frame, b, n, rot, mid, total);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var c = b.Pos + t * s * (b.W * 0.5f + 1f + Billboards.BannerW * 0.5f) + Vector3.up * (Billboards.BannerH * 0.5f - b.H * 0.5f - 0.5f) - n * (b.Out * 0.5f);
                        frame.Box(c, rot, new Vector3(Billboards.BannerW, Billboards.BannerH, b.Out), BuildingKinds.StateRed);
                        frame.Box(c + n * (b.Out * 0.5f) + Vector3.up * (Billboards.BannerH * 0.2f), rot, new Vector3(Billboards.BannerW * 0.62f, Billboards.BannerW * 0.62f, 0.1f), BuildingKinds.StateCream);   // the emblem field (a glyph block)
                    }
                    break;
                case BoardKind.Rooftop:
                    {
                        Framed(frame, b, n, rot, mid, total);
                        float legH = b.Bottom - b.Foot.y;
                        for (int s = -1; s <= 1; s++)
                        {
                            var leg = b.Foot + t * s * (b.W * 0.5f - 0.6f) - n * 0.6f + Vector3.up * (legH * 0.5f);
                            frame.Box(leg, rot, new Vector3(0.3f, legH, 0.3f), FrameDark);
                            frame.Box(leg - n * 0.5f - Vector3.up * (legH * 0.5f - 0.15f), rot, new Vector3(0.3f, 0.3f, 1.3f), FrameDark);   // foot
                            // three lamp heads on arms over the top, angled down at the face (dark by day; BoardLook lights them on the lamp schedule)
                            var head = b.Pos + t * s * (b.W / 3f) + Vector3.up * (b.H * 0.5f + 0.9f) + n * 1.1f;
                            frame.Box(head - n * 0.55f, rot, new Vector3(0.12f, 0.12f, 1.1f), FrameDark);
                            frame.Box(b.Pos + t * s * (b.W / 3f) + Vector3.up * (b.H * 0.5f + 0.45f) + n * 0.05f, rot, new Vector3(0.12f, 0.95f, 0.12f), FrameDark);   // S1: the arm's post, up from the frame's top bar (no lamp hangs in the air)
                            frame.Box(head, rot * Quaternion.Euler(35f, 0, 0), new Vector3(0.7f, 0.3f, 0.45f), Gunmetal);
                        }
                        frame.Box(b.Foot + Vector3.up * (legH - 0.05f) + n * 0.1f, rot, new Vector3(b.W, 0.15f, 1.4f), FrameDark);   // the catwalk (S1: it spans from the legs to the frame, so the frame stands on its legs)
                        frame.Box(b.Foot + Vector3.up * (legH * 0.5f) - n * 0.6f, rot, new Vector3(b.W - 0.8f, 0.18f, 0.18f), FrameDark);   // a brace
                        break;
                    }
                case BoardKind.Pole:
                    {
                        Framed(frame, b, n, rot, mid, total);
                        float colH = b.Bottom - b.Foot.y;
                        frame.Box(b.Foot + Vector3.up * (colH * 0.5f), rot, new Vector3(0.45f, colH, 0.45f), Gunmetal);
                        frame.Box(b.Foot + Vector3.up * 0.2f, rot, new Vector3(0.9f, 0.4f, 0.9f), FrameDark);
                        break;
                    }
            }
        }

        // a frame: a back panel from the wall to the face and four bars round it
        static void Framed(MeshB m, in Board b, Vector3 n, Quaternion rot, Vector3 mid, float total)
        {
            float depth = Mathf.Max(0.2f, b.Kind == BoardKind.Rooftop || b.Kind == BoardKind.Pole ? 0.3f : b.Out - 0.05f);
            m.Box(mid - n * (depth * 0.5f), rot, new Vector3(b.W + 0.5f, total + 0.5f, depth), FrameDark);
            float fw = 0.35f;
            m.Box(mid + Vector3.up * (total * 0.5f + fw * 0.5f) + n * 0.05f, rot, new Vector3(b.W + 2 * fw, fw, 0.2f), Gunmetal);
            m.Box(mid - Vector3.up * (total * 0.5f + fw * 0.5f) + n * 0.05f, rot, new Vector3(b.W + 2 * fw, fw, 0.2f), Gunmetal);
            var t = Billboards.Tangent(b.Dir);
            m.Box(mid + t * (b.W * 0.5f + fw * 0.5f) + n * 0.05f, rot, new Vector3(fw, total, 0.2f), Gunmetal);
            m.Box(mid - t * (b.W * 0.5f + fw * 0.5f) + n * 0.05f, rot, new Vector3(fw, total, 0.2f), Gunmetal);
        }

        // the text slot under the picture: State red or cream, megacorp ink, with placeholder glyph blocks until kr0 accepts a line
        static void Slot(in Board b, MeshB m, Vector3 n, Quaternion rot)
        {
            var t = Billboards.Tangent(b.Dir);
            var c = b.Pos - Vector3.up * (b.H * 0.5f + b.Slot * 0.5f) + n * 0.01f;
            Color field = b.Fac == Faction.Commerce ? CommerceInk : ((b.Hash >> 5) & 1) == 0 ? BuildingKinds.StateRed : BuildingKinds.StateCream;
            Color ink = b.Fac == Faction.Commerce ? BoardPalette.Hex("6f86a8") : Color.Lerp(field, Color.black, 0.5f);
            m.Box(c - n * 0.02f, rot, new Vector3(b.W, b.Slot, 0.06f), field);
            int blocks = Mathf.Clamp(Mathf.RoundToInt(b.W / 1.2f), 2, 6);
            float bw = b.W * 0.8f / blocks;
            for (int i = 0; i < blocks; i++)
                m.Box(c + t * (-b.W * 0.4f + bw * (i + 0.5f)) + n * 0.02f, rot, new Vector3(bw * 0.7f, b.Slot * 0.5f, 0.04f), ink);
        }

        static Rect GlyphRun(int g) { float c = 1f / 8f; int col = g % 8, row = g / 8 % 8; return new Rect(col * c, row * c, 3 * c, c); }

        // ---- pole and rooftop boards: their own objects, hidden while they hold the lens between the camera and the mech

        struct Stand { public GameObject Go; public MeshRenderer A, B; public Bounds Box; public bool Hidden; public int Index; }
        readonly List<Stand> stands = new List<Stand>();
        Camera lensCam;
        public int StandaloneCount => stands.Count;
        public GameObject StandaloneObject(int i) => stands[i].Go;
        public int LensHidden { get { int n = 0; foreach (var s in stands) if (s.Hidden) n++; return n; } }

        void BuildStandaloneBoards()
        {
            stands.Clear(); lensCam = null;   // a rebuild (scene reload, look switch) looks the camera up again
            var root = new GameObject("boards standalone").transform; root.SetParent(transform, false); regions[-5] = root.gameObject;
            var fr = new MeshB(); var fc = new MeshB(); var tg = new MeshB();
            for (int bi = 0; bi < Boards.Count; bi++)
            {
                var b = Boards[bi];
                if (!b.Standalone || tornBoards.Contains(bi) || coveredBoards.Contains(bi)) continue;
                fr.Clear(); fc.Clear(); tg.Clear();
                DrawBoard(b, fr, fc, tg);
                var go = new GameObject(b.Kind == BoardKind.Pole ? "board pole" : "board roof"); go.transform.SetParent(root, false);
                var a = Emit(go, "frame", fr, litMat, true); var f = Emit(go, "face", fc, BoardMaterial(b.Fac, false), false);
                props.Add((go, b.Chunk, 0));
                var box = new Bounds(); box.SetMinMax(b.Lo, b.Hi);
                stands.Add(new Stand { Go = go, A = a != null ? a.GetComponent<MeshRenderer>() : null, B = f != null ? f.GetComponent<MeshRenderer>() : null, Box = box, Index = bi });
            }
        }

        void TickBoards(Vector3 mechFeet)
        {
            if (stands.Count == 0) return;
            if (lensCam == null) lensCam = Camera.main;   // once; the dressing has no camera of its own
            if (lensCam == null) return;
            LensCheck(lensCam.transform.position, mechFeet + Vector3.up * HlTune.ChestY);
        }

        /// Hides every pole or rooftop board whose box the line from the camera to the mech's chest crosses, shows the rest. No allocation.
        public void LensCheck(Vector3 cam, Vector3 target)
        {
            var d = target - cam; float len = d.magnitude;
            if (len < 0.01f) return;
            var ray = new Ray(cam, d / len);
            for (int i = 0; i < stands.Count; i++)
            {
                var s = stands[i];
                bool hide = s.Box.IntersectRay(ray, out float at) && at < len;
                if (hide == s.Hidden) continue;
                s.Hidden = hide;
                if (s.A != null) s.A.enabled = !hide;
                if (s.B != null) s.B.enabled = !hide;
                stands[i] = s;
            }
        }
    }
}
