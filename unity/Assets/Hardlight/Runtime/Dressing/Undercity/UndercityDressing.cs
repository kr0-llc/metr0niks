using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity visible pass, sub-slice A, the view half (BOARD.md "Undercity visible pass: plan", 2026-11-22; tech-artist build; ASSET-100
    // canon fight street and sign kit). UndercityPlan places the pieces (pure); this meshes them into HlDressing's 32 m regions on the
    // dressing's own three materials: the lit material (bodies, frames, awnings, counters, roof clutter, laundry), the neon material (sign
    // fields, tube rings, ASSET-101 r2 sign words, shop-mouth glow, cables: the solid flag, SignGlyphs) and the halo material (sign halos, sign-lit
    // puddles, the warm spill in front of a mouth). +0 materials, +0 textures, and no new renderer outside a region that has none.
    // Each piece rides its Chunk like HlDressing's signs (falls with its wall or roof, goes when it lands or breaks); a line snaps when
    // either end goes; a counter is trampled like a crate (its region is rebuilt without it).
    //
    // The kit swap point (kr0's Undercity kit, later): Kit, keyed by UcShape, each entry an array of meshes picked by UcPiece.Variant.
    // An empty table (today) draws the placeholder boxes below. A kit mesh is authored in metres around its box centre, +z out of the wall
    // (+y up), and is scaled per axis to the piece's Size (roof clutter: x and z the footprint, turned 0 or 180 degrees by Variant). It must be
    // readable (Read/Write on import): it is merged into the region's lit mesh, so a kit adds no draw. Its vertex colours are kept when it has
    // them, else it takes the piece's role colour. It replaces the body only: signs keep their glow face, ring and words, MouthGlow its glow,
    // and lines and puddles are always procedural.
    public static class UndercityDressing
    {
        // ---- the swap point

        /// Shape to meshes: kit[Shape][Variant % count]. Fill it with SetKit before the district is built (or call HlDressing.Rebuild after).
        static readonly Dictionary<UcShape, Mesh[]> kit = new Dictionary<UcShape, Mesh[]>();
        public static IReadOnlyDictionary<UcShape, Mesh[]> Kit => kit;
        /// Sets (or with null, clears) one shape's meshes; clears the merge cache so a reimported mesh is read again.
        public static void SetKit(UcShape shape, Mesh[] meshes) { if (meshes == null || meshes.Length == 0) kit.Remove(shape); else kit[shape] = meshes; kitCache.Clear(); }
        public static void ClearKit() { kit.Clear(); kitCache.Clear(); warned.Clear(); }
        static readonly HashSet<Mesh> warned = new HashSet<Mesh>();

        /// The kit mesh a piece takes, or null for the placeholder (a mesh without Read/Write is skipped, with one warning).
        public static Mesh KitMesh(in UcPiece p)
        {
            if (p.Band == UcBand.Line || p.Shape == UcShape.Puddle) return null;
            if (!kit.TryGetValue(p.Shape, out var arr) || arr == null || arr.Length == 0) return null;
            var m = arr[p.Variant % arr.Length];
            if (m == null) return null;
            if (!m.isReadable) { if (warned.Add(m)) Debug.LogWarning("UndercityDressing.Kit: mesh '" + m.name + "' for " + p.Shape + " is not readable (turn on Read/Write); the placeholder draws instead."); return null; }
            return m;
        }

        // ---- look values (vertex colour gains on the neon material, whose _Intensity is 2.4 at night: HlDressing.SetSignLevel)

        /// Round 3: a sign face is a lightbox, its field in the role colour at FieldGain (vertex colour over 1: by day the neon material is at
        /// 0.25 of its night glow, so the fill still reads 0.9 of the colour; at night the shader's clamp holds it at the neon peak), the glyphs
        /// in dark ink on it and the tube ring a cream core of the colour. Only the new faces are brighter by day: the material's intensity is
        /// today's 2.4 x glow everywhere. A shop mouth's warm glow at MouthGain with a darker inner band.
        public const float FieldGain = 1.5f, CoreCream = 0.6f, MouthGain = 0.6f, MouthInner = 0.24f, PuddleOuter = 0.35f, PuddleInner = 0.35f, BulbGain = 0.9f;
        /// The stall glow read from the chase camera (tuning rounds 1 and 2): a soft additive radial pool on the halo material (no depth write,
        /// so no outline; night only, as the halo schedule: no disc by day), anchored at the wall, SpillWide along it and up to SpillDeep out
        /// but never past the kerb into the lane (MouthGlow's Proud carries the kerb in the view copy); the counter top and the awning's
        /// underside in the glow colour; the awning drawn AwningDepth deep and the counter set back CounterBack from its placed depth.
        public const float SpillWide = 3f, SpillDeep = 2.6f, SpillGain = 1.3f, CounterTop = 0.5f, AwningUnder = 0.8f, AwningBand = 1.2f, AwningDepth = 0.6f, CounterBack = 0.5f;
        /// Blades are drawn 6 to 9 m tall where the wall has room (round 3; bottom kept, top under the wall's top: may pass the plan's 10 m band top).
        public const float BladeMin = 6f, BladeMax = 9f;
        public const float HaloGrow = 1.6f, Lift = 0.04f;
        public static readonly Color GlyphInk = HlPalette.Hex("1d1b2c"), Lattice = HlPalette.Hex("8d90a8");
        public static Color RingOf(Color c) => Color.Lerp(c, Cream, CoreCream);
        static readonly float[] Halves = { -0.5f, 0.5f }, Shelves = { 0.12f, 0.3f }, Arms = { -0.36f, 0.36f }, Sides = { 1f, -1f };
        static readonly Vector3[] pts = new Vector3[8];
        public static readonly Color BodyInk = HlPalette.Hex("1d1b2c"), FrameInk = HlPalette.Hex("2c2d42"), Cable = HlPalette.Hex("15121e"), Cream = HlPalette.Hex("f2eeff");
        static readonly string[] Plaster = { "8a6a58", "6a6a80", "7a7f9c", "a8786f", "6a7684", "9a9a90" };   // no green, no lilac
        static readonly string[] Tanks = { "6f7da0", "5f6688", "7a5a48", "8d90a8" };
        static readonly string[] Goods = { "c8a878", "8a6a58", "6f7da0", "a8786f", "5f8c76", "cfc4ad" };
        static readonly string[] Cloth = { "cfc4ad", "b8b2a2", "a8786f", "6f7da0", "c8a878", "9a9a90" };   // S7 round 4: no lilac, no pink
        static Color H(string hex) => HlPalette.Hex(hex);

        // ---- what the new layer replaces

        /// The new layer draws in this district: `look undercity` on and the district is the Undercity.
        public static bool On(District d) => LookProfile.Undercity && d != null && d.Level != null && d.Level.Profile == ProfileId.Undercity;

        /// Round 3: today's big Undercity shop neon stays, recoloured by shop kind (HlDressing.UcTint); only the roof props and a shutter over an
        /// open mouth step aside.
        public static bool OldShopNeon(in HlDressing.Item it, RaidLevel lv)
            => lv != null && (it.Kind == HlDressing.Kind.BladeSign || it.Kind == HlDressing.Kind.FasciaSign || (it.Kind == HlDressing.Kind.VerticalSign && !it.Ad))
               && BuildingKinds.BandOf(lv, it.Cx) == Band.Undercity;

        /// Today's Undercity roof props step aside for the new roof clutter.
        public static bool RoofStepsAside(in HlDressing.Roof r, RaidLevel lv) => lv != null && BuildingKinds.BandOf(lv, Mathf.FloorToInt(r.Pos.x)) == Band.Undercity;

        /// Quality low drops the puddles, the mouth spill and the roof lines (and the flicker: SignGlyphs.FlickerAlpha).
        public static bool Drawn(in UcPiece p, bool low) => !(low && (p.Shape == UcShape.Puddle || p.Band == UcBand.Line));

        /// The roof shapes merge per roof (UcPiece.Group): one region holds a whole roof's clutter and frame.
        public static bool OnRoof(in UcPiece p) => p.Band == UcBand.RoofClutter || p.Band == UcBand.Roof;

        // ---- meshing

        internal static void Draw(in UcPiece p, UcSignFont font, HlDressing.MeshB lit, HlDressing.MeshB neon, HlDressing.MeshB halo, bool low)
        {
            if (!Drawn(p, low)) return;
            var col = UndercityPlan.ColourOf(p.Colour);
            float alpha = SignGlyphs.FlickerAlpha(p.Flicker, p.Variant, low);
            float deadA = SignGlyphs.DeadAlpha(p.Variant);
            float phase = (p.Variant % 64) / 64f;
            var core = GlyphInk;   // round 3: dark glyphs on a lit field (the lightbox)
            var kit = KitMesh(p);
            if (UndercityPlan.IsMarketStall(p)) { Stall(p, lit, neon); return; }
            if (UndercityPlan.IsGroundMark(p)) { GroundMark(p, lit); return; }
            if (UndercityPlan.IsLaneWall(p)) { LaneWall(p, lit); return; }
            if (p.Band == UcBand.Line) { Line(p, lit, neon); return; }
            if (p.Shape == UcShape.Puddle) { Puddle(halo, p.Pos, p.Dir, p.Size.x, p.Size.z, UcSafeStreet.Ground(col, p.Pos, LookProfile.UcSafeRed), PuddleOuter, PuddleInner, p.Variant, phase); return; }
            if (OnRoof(p) && p.Shape != UcShape.RoofFrame) { RoofClutter(p, kit, lit, neon); return; }

            var n = p.Normal; var rot = Quaternion.LookRotation(n, Vector3.up);
            var right = SignGlyphs.RightOf(n); var up = Vector3.up;
            switch (p.Shape)
            {
                case UcShape.SignBox:
                case UcShape.SignPill:
                case UcShape.SignRound:
                    {
                        Body(lit, kit, p, rot, BodyInk);
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.012f);
                        float w = p.Size.x, h = p.Size.y, tube = Mathf.Clamp(h * 0.07f, 0.05f, 0.08f);
                        float cut = p.Shape == UcShape.SignPill ? h * 0.34f : p.Shape == UcShape.SignRound ? w * 0.3f : 0f;
                        SignGlyphs.SolidQuad(neon, fc, right, up, n, w - 0.06f, h - 0.06f, col * FieldGain, alpha);
                        SignGlyphs.Ring(neon, fc + n * 0.01f, right, up, n, w - 0.06f, h - 0.06f, tube, cut, RingOf(col), alpha);
                        Say(neon, font, p, 0, fc + n * 0.016f, right, up, n, w - 0.06f - 4f * tube - cut, h * 0.62f, false, core, alpha, deadA, low);
                        halo.Quad(fc + n * 0.1f, rot, new Vector3(w + HaloGrow, h + HaloGrow, 0f), col, Unit, phase);
                        break;
                    }
                case UcShape.StateNotice:
                    {
                        // white on red, unlit: on the lit material (no glow, no flicker, no halo)
                        Body(lit, kit, p, rot, UndercityPlan.ColourOf(UcColour.StateRed));
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.006f);
                        lit.Box(fc, rot, new Vector3(p.Size.x * 0.86f, p.Size.y * 0.12f, 0.01f), Cream * 0.9f);
                        // r2: no shop words on a State notice (the word list has none, by design): ruled lines of print under the header bar
                        for (int i = 0; i < NoticeLines; i++)
                        {
                            float len = p.Size.x * (((p.Variant >> i) & 1) == 0 ? 0.74f : 0.52f), y = p.Size.y * (0.18f - i * 0.15f);
                            lit.Box(fc + up * y - right * ((p.Size.x * 0.74f - len) * 0.5f) + n * 0.004f, rot, new Vector3(len, p.Size.y * 0.05f, 0.01f), Cream * 0.9f);
                        }
                        break;
                    }
                case UcShape.SignArrow:
                    {
                        Body(lit, kit, p, rot, BodyInk);
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.012f);
                        float w = p.Size.x, h = p.Size.y, tube = Mathf.Clamp(h * 0.06f, 0.035f, 0.07f), x = w * 0.5f - tube, y = h * 0.5f - tube, hd = h * 0.45f;
                        float s = (p.Variant & 1) == 0 ? 1f : -1f;     // points along the wall, either way
                        Vector3 P(float px, float py) => fc + n * 0.01f + right * (px * s) + up * py;
                        pts[0] = P(-x, -y * 0.55f); pts[1] = P(x - hd, -y * 0.55f); pts[2] = P(x - hd, -y); pts[3] = P(x, 0f); pts[4] = P(x - hd, y); pts[5] = P(x - hd, y * 0.55f); pts[6] = P(-x, y * 0.55f);
                        SignGlyphs.SolidQuad(neon, fc - right * (hd * 0.5f * s), right, up, n, w - hd - 0.06f, h * 0.55f, col * FieldGain, alpha);
                        for (int i = 0; i < 7; i++) SignGlyphs.Tube(neon, pts[i], pts[(i + 1) % 7], n, tube, RingOf(col), alpha);
                        Say(neon, font, p, 0, fc + n * 0.016f - right * (hd * 0.5f * s), right, up, n, w - hd - 4f * tube, h * 0.42f, false, core, alpha, deadA, low);
                        halo.Quad(fc + n * 0.1f, rot, new Vector3(w + HaloGrow, h + HaloGrow, 0f), col, Unit, phase);
                        break;
                    }
                case UcShape.SignGrille:
                    {
                        // wire letters on a grille: a mesh frame of bars, the glyphs floating in front, no field
                        float w = p.Size.x, h = p.Size.y, bar = 0.08f, d = Mathf.Min(0.12f, p.Size.z);
                        var back = p.Pos - n * (p.Size.z * 0.5f - d * 0.5f);
                        if (kit != null) Body(lit, kit, p, rot, FrameInk);
                        else
                        {
                            foreach (float sy in Halves) lit.Box(back + up * (h * sy), rot, new Vector3(w, bar, d), FrameInk);
                            for (int i = 0; i <= 4; i++) lit.Box(back + right * ((i / 4f - 0.5f) * w), rot, new Vector3(bar, h, d), FrameInk);
                            lit.Box(back, rot, new Vector3(w, bar * 0.6f, d * 0.5f), FrameInk);
                        }
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.01f);
                        Say(neon, font, p, 0, fc, right, up, n, w * 0.9f, h * 0.6f, false, col, alpha, deadA, low);
                        halo.Quad(fc + n * 0.1f, rot, new Vector3(w + HaloGrow, h + HaloGrow, 0f), col, Unit, phase);
                        break;
                    }
                case UcShape.SignBlade:
                case UcShape.SignBladeStack:
                    Blade(p, kit, font, lit, neon, halo, rot, col, alpha, deadA, low, phase);
                    break;
                case UcShape.RoofFrame:
                    Frame(p, kit, font, lit, neon, halo, rot, right, col, alpha, deadA, low, phase);
                    break;
                case UcShape.MouthGlow:
                    {
                        // the lit interior, a darker band low in it (the room behind the counter), two shelves, the jambs and the lintel
                        var warm = col; float w = p.Size.x, h = p.Size.y;
                        SignGlyphs.SolidQuad(neon, p.Pos, right, up, n, w, h, warm * MouthGain, 2f);
                        SignGlyphs.SolidQuad(neon, p.Pos + n * 0.006f - up * (h * 0.27f), right, up, n, w * 0.9f, h * 0.42f, warm * MouthInner, 2f);
                        foreach (float sy in Shelves) lit.Box(p.Pos + n * 0.04f + up * (h * sy), rot, new Vector3(w * 0.78f, 0.07f, 0.06f), FrameInk);
                        if (kit != null) Body(lit, kit, p, rot, FrameInk);
                        else
                        {
                            lit.Box(p.Pos + n * 0.1f + up * (h * 0.5f + 0.15f), rot, new Vector3(w + 0.5f, 0.3f, 0.22f), FrameInk);
                            foreach (float sx in Halves) lit.Box(p.Pos + n * 0.08f + right * ((w * 0.5f + 0.1f) * Mathf.Sign(sx)), rot, new Vector3(0.2f, h, 0.18f), FrameInk);
                        }
                        // the warm spill on the street in front of the mouth (two flat bands, halo material)
                        // the pool: brightest at its middle, 0 at its rim (HlNeonHalo's falloff), centred half its depth out from the wall
                        float deep = SpillDepth(p);
                        if (!low && deep > 0.5f)
                            halo.Quad(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * (deep * 0.5f), Quaternion.LookRotation(Vector3.up, n), new Vector3(SpillWide, deep, 0f), warm * SpillGain, Unit, phase);
                        break;
                    }
                case UcShape.Counter:
                    {
                        if (UndercityPlan.IsPile(p)) { Pile(lit, p, rot, right); break; }
                        if (kit != null) { Body(lit, kit, p, rot, UndercityPlan.ColourOf(p.Colour)); break; }
                        // set back: CounterBack shallower than placed, against the wall
                        float dz = Mathf.Max(0.4f, p.Size.z - CounterBack);
                        var cp = p.Pos - n * ((p.Size.z - dz) * 0.5f); var cs = new Vector3(p.Size.x, p.Size.y, dz);
                        lit.Box(cp, rot, cs, H("8a6a58"));
                        SignGlyphs.SolidQuad(neon, cp + up * (cs.y * 0.5f + 0.035f), right, -n, up, cs.x + 0.1f, cs.z + 0.1f, UndercityPlan.ColourOf(UcColour.Warm) * CounterTop, 2f);   // the lit counter top
                        int k = 3 + (p.Variant & 1);
                        for (int i = 0; i < k; i++)
                        {
                            float gx = (i + 0.5f) / k - 0.5f, gh = 0.25f + ((p.Variant >> (i + 1)) & 3) * 0.12f;
                            lit.Box(cp + right * (gx * cs.x * 0.85f) + up * (cs.y * 0.5f + 0.07f + gh * 0.5f), rot, new Vector3(cs.x / k * 0.7f, gh, cs.z * 0.6f), H(Goods[(p.Variant + i) % Goods.Length]));
                        }
                        break;
                    }
                case UcShape.Awning:
                    {
                        if (UndercityPlan.IsKerbAwning(p))
                        {
                            var kc = H(Tarps[p.Variant % Tarps.Length]); var ktilt = rot * Quaternion.Euler(12f, 0f, 0f);
                            lit.Box(p.Pos, ktilt, p.Size, kc);
                            lit.Box(p.Pos + n * (p.Size.z * 0.5f) - up * 0.18f, rot, new Vector3(p.Size.x, 0.3f, 0.05f), kc * 0.82f);
                            break;
                        }
                        var tilt = rot * Quaternion.Euler(14f, 0f, 0f);
                        var c = UndercityPlan.ColourOf(p.Colour);
                        // drawn AwningDepth deep against the wall (tuning round 1: the stall's glow reads past it from the chase camera)
                        var aw = p; aw.Size.z = Mathf.Min(p.Size.z, AwningDepth); aw.Pos = p.Pos - n * ((p.Size.z - aw.Size.z) * 0.5f);
                        if (kit != null) { Body(lit, kit, aw, tilt, c); break; }
                        lit.Box(aw.Pos, tilt, aw.Size, c);
                        SignGlyphs.SolidQuad(neon, aw.Pos - tilt * new Vector3(0f, aw.Size.y * 0.5f + 0.02f, 0f), tilt * Vector3.right, tilt * Vector3.forward, -(tilt * Vector3.up), aw.Size.x, aw.Size.z, UndercityPlan.ColourOf(UcColour.Warm) * AwningUnder, 2f);   // the lit underside
                        // a valance on the front edge and darker stripes
                        var tip = aw.Pos + tilt * new Vector3(0f, 0f, aw.Size.z * 0.5f);
                        lit.Box(tip - up * 0.16f, rot, new Vector3(p.Size.x, 0.32f, 0.05f), c * 0.8f);
                        // round 3: a warm glow band under the front edge, facing the street and the play camera (the mouth reads from above)
                        SignGlyphs.SolidQuad(neon, tip - up * 0.4f + n * 0.03f, right, up, n, p.Size.x * 0.96f, 0.16f, UndercityPlan.ColourOf(UcColour.Warm) * AwningBand, 2f);
                        // three warm bulbs under the front edge (the stall's light, read from the play camera over the awning; ASSET-100 fight street)
                        var bulbCol = UndercityPlan.ColourOf(UcColour.Warm) * BulbGain;
                        for (int i = 0; i < 3; i++)
                            SignGlyphs.SolidBox(neon, tip - up * 0.45f - n * 0.12f + right * ((i - 1) * p.Size.x * 0.3f), rot, new Vector3(0.2f, 0.2f, 0.2f), bulbCol, 2f, SignGlyphs.Solid);
                        for (int i = 0; i < 4; i++) lit.Box(aw.Pos + tilt * new Vector3(((i + 0.5f) / 4f - 0.5f) * aw.Size.x, aw.Size.y * 0.5f + 0.005f, 0f), tilt, new Vector3(aw.Size.x / 8f, 0.01f, aw.Size.z), c * 0.72f);
                        break;
                    }
            }
        }

        internal static readonly Rect Unit = new Rect(0, 0, 1, 1);

        /// How deep a mouth's warm pool reaches out from the wall: SpillDeep, cut at the kerb (the street's edge of the 16 m lane), which
        /// HlDressing writes into the view copy's Proud (UndercityPlan.Kerb of the bay's free run; an alley has no lane, so SpillDeep).
        public static float SpillDepth(in UcPiece mouth) => Mathf.Min(SpillDeep, mouth.Proud);

        /// ASSET-101 r2: ruled print lines on a State notice (no words); the Both script's Chinese line takes ZhShare of the field's height.
        public const int NoticeLines = 3;
        public const float ZhShare = 0.58f, EnShare = 0.3f;

        // Word k of the piece on a w by h field: its English or Chinese line (Chinese top to bottom when vertical), or the Chinese over the
        // English. A dead-segment sign dims one character of the first line (none when noDead: quality low, or another blade of a stack).
        internal static int Say(HlDressing.MeshB b, UcSignFont font, in UcPiece p, int k, Vector3 c, Vector3 right, Vector3 up, Vector3 n,
                                float w, float h, bool vertical, Color col, float alpha, float deadA, bool noDead)
        {
            if (font == null || p.Words == null || k >= p.Words.Length || p.Words[k] < 0 || p.Words[k] >= font.Count) return 0;
            var wd = font.Words[p.Words[k]];
            if (vertical || p.Script == UcScript.Zh)
                return SignGlyphs.Text(b, font, wd.Zh, wd.Kr0, c, right, up, n, w, h, vertical, col, alpha, noDead ? -1 : SignGlyphs.DeadIndex(p, false, SignGlyphs.Inked(wd.Zh)), deadA);
            if (p.Script == UcScript.En)
                return SignGlyphs.Text(b, font, wd.En, wd.Kr0, c, right, up, n, w, h, false, col, alpha, noDead ? -1 : SignGlyphs.DeadIndex(p, false, SignGlyphs.Inked(wd.En)), deadA);
            int a = SignGlyphs.Text(b, font, wd.Zh, wd.Kr0, c + up * (h * 0.5f - h * ZhShare * 0.5f), right, up, n, w, h * ZhShare, false, col, alpha, noDead ? -1 : SignGlyphs.DeadIndex(p, false, SignGlyphs.Inked(wd.Zh)), deadA);
            return a + SignGlyphs.Text(b, font, wd.En, wd.Kr0, c - up * (h * 0.5f - h * EnShare * 0.5f), right, up, n, w * 0.8f, h * EnShare, false, col, alpha);
        }

        static void Body(HlDressing.MeshB lit, Mesh kit, in UcPiece p, Quaternion rot, Color c)
        {
            if (kit != null) { AppendKit(lit, kit, p.Pos, rot, p.Size, c); return; }
            lit.Box(p.Pos, rot, p.Size, c);
        }

        // A blade (or a 3-blade stack) square to the wall: two arms from the wall, the panel past them, a face, ring and vertical glyph run
        // on each side, a halo each side.
        static void Blade(in UcPiece p, Mesh kit, UcSignFont font, HlDressing.MeshB lit, HlDressing.MeshB neon, HlDressing.MeshB halo, Quaternion rot, Color col, float alpha, float deadA, bool low, float phase)
        {
            var n = p.Normal; var up = Vector3.up; var side = rot * Vector3.right;
            float gap = Mathf.Min(0.25f, p.Size.z * 0.25f), depth = p.Size.z - gap, thick = Mathf.Min(p.Size.x, 0.35f);
            var wallAt = p.Pos - n * (p.Size.z * 0.5f);
            var panel = wallAt + n * (gap + depth * 0.5f);
            foreach (float sy in Arms)
                lit.Box(wallAt + n * (gap * 0.5f + 0.15f) + up * (p.Size.y * sy), rot, new Vector3(0.12f, 0.12f, gap + 0.3f), FrameInk);
            int parts = p.Shape == UcShape.SignBladeStack ? 3 : 1;
            // S7: an unlit blade is a painted board: field and glyphs on the lit material in a dimmed role colour, no glow, ring or halo
            bool painted = !p.Lit; var fieldB = painted ? lit : neon; if (painted) { col *= 0.72f; alpha = 1f; }
            float space = 0.18f, ph = (p.Size.y - space * (parts - 1)) / parts;
            for (int k = 0; k < parts; k++)
            {
                var c = panel + up * ((parts - 1) * 0.5f - k) * (ph + space);
                var sz = new Vector3(thick, ph, depth);
                if (kit != null) AppendKit(lit, kit, c, rot, sz, BodyInk); else lit.Box(c, rot, sz, BodyInk);
                bool deadPart = parts == 1 || p.Variant % parts == k;   // a stack's dead segment is on one of its blades
                float tube = Mathf.Clamp(depth * 0.07f, 0.035f, 0.07f);
                foreach (float s in Sides)
                {
                    var fn = side * s; var fr = SignGlyphs.RightOf(fn);
                    var fc = c + fn * (thick * 0.5f + 0.012f);
                    SignGlyphs.SolidQuad(fieldB, fc, fr, up, fn, depth - 0.06f, ph - 0.06f, painted ? col : col * FieldGain, alpha);
                    if (!painted) SignGlyphs.Ring(neon, fc + fn * 0.01f, fr, up, fn, depth - 0.06f, ph - 0.06f, tube, 0f, RingOf(col), alpha);
                    Say(fieldB, font, p, k, fc + fn * 0.016f, fr, up, fn, depth - 4f * tube, ph - 4f * tube, true, GlyphInk, alpha, deadA, low || !deadPart);
                    if (!painted) halo.Quad(fc + fn * 0.1f, Quaternion.LookRotation(fn, up), new Vector3(depth + HaloGrow, ph + HaloGrow, 0f), col, Unit, phase);
                }
            }
        }

        // A roof frame (ASSET-100 sign kit frame 8): legs and a braced rail from the roof to the panel, the panel facing the street below.
        static void Frame(in UcPiece p, Mesh kit, UcSignFont font, HlDressing.MeshB lit, HlDressing.MeshB neon, HlDressing.MeshB halo, Quaternion rot, Vector3 right, Color col, float alpha, float deadA, bool low, float phase)
        {
            var n = p.Normal; var up = Vector3.up; var along = rot * Vector3.right;
            float w = p.Size.x, h = p.Size.y, bottom = p.Bottom, legH = Mathf.Max(0.2f, bottom - p.Base);
            int legs = w > 9f ? 3 : 2;
            var foot = new Vector3(p.Pos.x, p.Base, p.Pos.z);
            for (int i = 0; i < legs; i++)
            {
                float a = legs == 1 ? 0f : (i / (legs - 1f) - 0.5f) * (w - 0.6f);
                lit.Box(foot + along * a + up * (legH * 0.5f) - n * 0.1f, rot, new Vector3(0.22f, legH, 0.22f), Lattice);
                lit.Box(foot + along * a + up * (legH * 0.45f) - n * 0.9f, rot * Quaternion.Euler(-Mathf.Atan2(0.8f, legH) * Mathf.Rad2Deg, 0f, 0f), new Vector3(0.16f, legH, 0.16f), Lattice);   // the back strut
            }
            if (legH > 1.2f)
            {
                lit.Box(foot + up * (legH * 0.5f) - n * 0.1f, rot, new Vector3(w - 0.4f, 0.16f, 0.16f), Lattice);
                float diag = Mathf.Sqrt((w - 0.6f) * (w - 0.6f) / (legs - 1f) / (legs - 1f) + legH * legH * 0.25f);
                for (int i = 0; i + 1 < legs; i++)
                {
                    float a0 = (i / (legs - 1f) - 0.5f) * (w - 0.6f), a1 = ((i + 1) / (legs - 1f) - 0.5f) * (w - 0.6f);
                    var c = foot + along * ((a0 + a1) * 0.5f) + up * (legH * 0.75f) - n * 0.1f;
                    float ang = Mathf.Atan2(legH * 0.5f, a1 - a0) * Mathf.Rad2Deg;
                    lit.Box(c, rot * Quaternion.Euler(0f, 0f, ((i & 1) == 0 ? ang : -ang)), new Vector3(diag, 0.15f, 0.15f), Lattice);
                }
            }
            if (kit != null) Body(lit, kit, p, rot, BodyInk);
            else
            {
                // round 3 (sign-kit frame 8): a thin panel at the front and a grey steel lattice behind it, not a dark slab
                float t = 0.12f, back = p.Size.z - t;
                lit.Box(p.Pos + n * (p.Size.z * 0.5f - t * 0.5f), rot, new Vector3(w, h, t), BodyInk);
                var bc = p.Pos - n * (t * 0.5f);
                foreach (float sy in Halves) lit.Box(bc + up * (h * sy), rot, new Vector3(w, 0.14f, back), Lattice);
                int posts = Mathf.Max(2, Mathf.RoundToInt(w / 2.5f) + 1);
                for (int i = 0; i < posts; i++) lit.Box(bc + along * ((i / (posts - 1f) - 0.5f) * (w - 0.14f)), rot, new Vector3(0.14f, h, back), Lattice);
                float bay = (w - 0.14f) / (posts - 1f), dl = Mathf.Sqrt(bay * bay + h * h), da = Mathf.Atan2(h, bay) * Mathf.Rad2Deg;
                for (int i = 0; i + 1 < posts; i++) lit.Box(bc - n * (back * 0.5f - 0.05f) + along * (((i + 0.5f) / (posts - 1f) - 0.5f) * (w - 0.14f)), rot * Quaternion.Euler(0f, 0f, (i & 1) == 0 ? da : -da), new Vector3(dl, 0.1f, 0.1f), Lattice);
            }
            var fc = p.Pos + n * (p.Size.z * 0.5f + 0.012f);
            float tube = Mathf.Clamp(h * 0.04f, 0.06f, 0.14f);
            SignGlyphs.SolidQuad(neon, fc, right, up, n, w - 0.1f, h - 0.1f, col * FieldGain, alpha);
            SignGlyphs.Ring(neon, fc + n * 0.01f, right, up, n, w - 0.1f, h - 0.1f, tube, 0f, RingOf(col), alpha);
            Say(neon, font, p, 0, fc + n * 0.016f, right, up, n, w - 6f * tube, h * 0.6f, false, GlyphInk, alpha, deadA, low);
            halo.Quad(fc + n * 0.05f, rot, new Vector3(w + HaloGrow * 2f, h + HaloGrow * 2f, 0f), col, Unit, phase);   // w1 fix: 0.05 m off the panel (was 0.15), so the glow card touches the panel on its legs (the float lint)
        }

        // Roof clutter, one mesh each (a roof's pieces share a region, so they merge into its lit mesh): a water tank on legs, a roof shack
        // with a lit door, an antenna cluster, a dish. Gauge 0.15 m at the least.
        static void RoofClutter(in UcPiece p, Mesh kit, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            if (p.Shape == UcShape.Dish && p.Size.y < 2f) kit = null;   // S7: an AC bank has no kit mesh
            if (p.Dir == -2) { FlatRoof(p, lit, neon); return; }   // round 5: a lit skylight or a tarp on crates
            var yaw = Quaternion.Euler(0f, (p.Variant & 1) * 180f, 0f);
            var s = p.Size; var f = new Vector3(p.Pos.x, p.Floor, p.Pos.z); var up = Vector3.up;
            if (kit != null)
            {
                // ASSET-102: a long kit shack on a footprint long the other way turns a quarter (UndercityKitbash.QuarterTurn), not stretched
                if (UndercityKitbash.QuarterTurn(kit.bounds, s)) { yaw *= Quaternion.Euler(0f, 90f, 0f); s = new Vector3(s.z, s.y, s.x); }
                AppendKit(lit, kit, p.Pos, yaw, s, H(Plaster[p.Variant % Plaster.Length]));
                // a kit shack keeps the placeholder's lit window on the neon material (night glow; the region keeps its neon mesh)
                if (p.Shape == UcShape.RoofShack)
                {
                    var fn = yaw * Vector3.forward; var fr = SignGlyphs.RightOf(fn);
                    var at = new Vector3(p.Pos.x, p.Floor, p.Pos.z) + fn * (s.z * 0.5f + 0.04f) + fr * (s.x * 0.18f) + Vector3.up * Mathf.Min(s.y - 0.8f, 1.7f);
                    SignGlyphs.SolidQuad(neon, at, fr, Vector3.up, fn, 1.0f, 0.6f, UndercityPlan.ColourOf(UcColour.Warm) * MouthGain, 2f);
                }
                return;
            }
            var dark = FrameInk; var id = yaw;
            Vector3 L(float x, float y, float z) => f + yaw * new Vector3(x, y, z);
            switch (p.Shape)
            {
                case UcShape.WaterTank:
                    {
                        float legH = 1.6f, tankH = Mathf.Max(1.2f, s.y - legH - 0.5f), r = s.x * 0.5f - 0.25f;
                        foreach (float lx in Halves) foreach (float lz in Halves) lit.Box(L(lx * 2f * r, legH * 0.5f, lz * 2f * r), id, new Vector3(0.2f, legH, 0.2f), dark);
                        lit.Box(L(0f, legH, 0f), id, new Vector3(s.x - 0.2f, 0.18f, s.z - 0.2f), dark);
                        var tc = H(Tanks[p.Variant % Tanks.Length]);
                        lit.Box(L(0f, legH + tankH * 0.5f + 0.09f, 0f), id, new Vector3(s.x - 0.5f, tankH, s.z - 0.5f), tc);
                        lit.Box(L(0f, legH + tankH * 0.5f + 0.09f, 0f), id * Quaternion.Euler(0f, 45f, 0f), new Vector3(s.x - 0.75f, tankH, s.z - 0.75f), tc);
                        lit.Box(L(0f, legH + tankH + 0.3f, 0f), id * Quaternion.Euler(0f, 45f, 0f), new Vector3(s.x * 0.6f, 0.45f, s.z * 0.6f), tc * 0.75f);
                        lit.Box(L(0f, legH + tankH * 0.62f, 0f), id, new Vector3(s.x - 0.45f, 0.12f, s.z - 0.45f), dark);
                        break;
                    }
                case UcShape.RoofShack:
                    {
                        var wall = H(Plaster[p.Variant % Plaster.Length]);
                        float wallH = s.y - 0.3f;
                        lit.Box(L(0f, wallH * 0.5f, 0f), id, new Vector3(s.x, wallH, s.z), wall);
                        lit.Box(L(0f, wallH + 0.12f, 0f), id * Quaternion.Euler(4f, 0f, 0f), new Vector3(s.x + 0.6f, 0.2f, s.z + 0.6f), H("4b4e6c"));
                        // a door and a lit window on its +z face (turned by Variant), the window warm on the neon material
                        var fn = yaw * Vector3.forward; var fr = SignGlyphs.RightOf(fn);
                        var face = L(0f, 0f, s.z * 0.5f + 0.02f);
                        lit.Box(face + fr * (-s.x * 0.25f) + up * 1.05f, Quaternion.LookRotation(fn), new Vector3(0.95f, 2.1f, 0.06f), dark);
                        SignGlyphs.SolidQuad(neon, face + fn * 0.02f + fr * (s.x * 0.18f) + up * (Mathf.Min(wallH - 0.8f, 1.7f)), fr, up, fn, 1.3f, 0.8f, UndercityPlan.ColourOf(UcColour.Warm) * MouthGain, 2f);
                        break;
                    }
                case UcShape.Antenna:
                    {
                        lit.Box(L(0f, 0.2f, 0f), id, new Vector3(s.x, 0.4f, s.z), dark);
                        lit.Box(L(0f, s.y * 0.5f, 0f), id, new Vector3(0.18f, s.y, 0.18f), dark);
                        for (int i = 0; i < 3; i++) lit.Box(L(0f, s.y * (0.5f + i * 0.15f), 0f), id * Quaternion.Euler(0f, i * 35f, 0f), new Vector3(s.x * (1.1f - i * 0.2f), 0.15f, 0.15f), dark);
                        lit.Box(L(0.35f, s.y * 0.3f, 0.35f), id, new Vector3(0.15f, s.y * 0.6f, 0.15f), dark);
                        break;
                    }
                default:   // Dish, or an AC bank (a Dish under 2 m high)
                    {
                        if (s.y < 2f)
                        {
                            var body = H(Tanks[p.Variant % Tanks.Length]);
                            lit.Box(L(0f, 0.3f, 0f), id, new Vector3(s.x, 0.6f, s.z), dark);   // the plinth
                            int units = s.x > 3.1f ? 2 : 1; float uw = s.x / units;
                            for (int i = 0; i < units; i++)
                            {
                                float cx = (i + 0.5f) / units * s.x - s.x * 0.5f;
                                lit.Box(L(cx, 0.6f + (s.y - 0.6f) * 0.5f, 0f), id, new Vector3(uw - 0.2f, s.y - 0.6f, s.z - 0.2f), body);
                                lit.Box(L(cx, s.y + 0.04f, 0f), id, new Vector3(uw - 0.7f, 0.08f, s.z - 0.7f), dark);   // the fan
                                lit.Box(L(cx, s.y * 0.65f, (s.z - 0.2f) * 0.5f + 0.02f), id, new Vector3(uw - 0.5f, 0.45f, 0.05f), dark);   // louvres
                            }
                            break;
                        }
                        lit.Box(L(0f, 0.35f, 0f), id, new Vector3(s.x * 0.6f, 0.7f, s.z * 0.6f), Lattice);   // round 3: a lighter base
                        lit.Box(L(0f, 1.2f, 0f), id, new Vector3(0.2f, 1.4f, 0.2f), Lattice);
                        lit.Box(L(0f, s.y - 0.6f, 0.2f), id * Quaternion.Euler(-40f, 0f, 0f), new Vector3(s.x - 0.1f, 0.16f, s.z - 0.1f), H("cfc4ad"));
                        lit.Box(L(0f, s.y - 0.25f, 0.75f), id * Quaternion.Euler(-40f, 0f, 0f), new Vector3(0.15f, 0.15f, 1.1f), dark);
                        break;
                    }
            }
        }

        /// A market stall (S7 round 4): origin at the floor, +z toward the lane. Counter with goods lit warm on top, a back table, four poles, a sloping
        /// canvas awning with a lit warm underside and a row of bulbs on its front edge, crates or a bin at one end. Emissive only, no light.
        static void Stall(in UcPiece p, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            int sub = (p.Group - UndercityPlan.MarketGroup) >> 16;
            if (sub > 0) { StreetLife(p, sub, lit, neon); return; }
            var n = HlDressing.Outward(p.Dir); var rot = Quaternion.LookRotation(n, Vector3.up); var right = rot * Vector3.right; var up = Vector3.up;
            var o = new Vector3(p.Pos.x, p.Floor, p.Pos.z);
            Vector3 P(float x, float y, float z) => o + right * x + up * y + n * z;
            uint h = HlDressing.Hash(p.Cx, p.Cz, p.Variant, 761, 5);
            var cloth = H(Tarps[(h >> 3) % (uint)Tarps.Length]); var wood = H(Wood[(h >> 7) % (uint)Wood.Length]); var dark = FrameInk;
            var warm = UndercityPlan.ColourOf(UcColour.Warm);
            // counter and goods
            lit.Box(P(0f, 0.5f, 0.7f), rot, new Vector3(3.6f, 1.0f, 0.8f), wood);
            SignGlyphs.SolidQuad(neon, P(0f, 1.035f, 0.7f), right, -n, up, 3.6f, 0.8f, warm * CounterTop * 2.4f, 2f);
            for (int i = 0; i < 5; i++)
            {
                uint g = (h >> (i + 4)) * 2654435761u; float gh = 0.25f + ((g >> 7) & 3) * 0.12f;
                lit.Box(P(-1.4f + i * 0.7f, 1.05f + gh * 0.5f, 0.7f + (((g >> 11) & 1) - 0.5f) * 0.15f), rot, new Vector3(0.5f, gh, 0.45f), H(Goods[(g >> 3) % (uint)Goods.Length]));
            }
            lit.Box(P(0f, 0.75f, -0.9f), rot, new Vector3(3.4f, 1.5f, 0.4f), dark);   // back shelf
            // poles: front 3.3 m, back 3.8 m
            foreach (float sx in Halves) { lit.Box(P(sx * 3.8f, 1.65f, 1.15f), Quaternion.identity, new Vector3(0.12f, 3.3f, 0.12f), dark); lit.Box(P(sx * 3.8f, 1.95f, -1.15f), Quaternion.identity, new Vector3(0.12f, 3.9f, 0.12f), dark); }
            // the awning: back edge 3.8, front edge 3.3, 2.5 deep; two stripes
            float slope = Mathf.Atan2(0.5f, 2.3f) * Mathf.Rad2Deg;
            var tilt = rot * Quaternion.Euler(slope, 0f, 0f);
            lit.Box(P(-1.1f, 3.55f + 0.06f, 0f), tilt, new Vector3(2.2f, 0.07f, 2.55f), cloth);
            lit.Box(P(1.1f, 3.55f + 0.06f, 0f), tilt, new Vector3(2.2f, 0.07f, 2.55f), cloth * 0.88f);
            lit.Box(P(0f, 3.3f - 0.06f, 1.27f), rot, new Vector3(4.4f, 0.3f, 0.06f), cloth * 0.8f);   // the valance
            // lit underside and bulbs (emissive: the warm light the stall throws; HlNightPools pools it on the street)
            SignGlyphs.SolidQuad(neon, P(0f, 3.47f, 0f), tilt * Vector3.right, tilt * Vector3.forward, -(tilt * Vector3.up), 4.1f, 2.4f, warm * AwningUnder * 2.6f, 2f);
            var bulb = warm * StringGain * 1.5f;
            for (int i = 0; i < 5; i++) SignGlyphs.SolidBox(neon, P(-1.9f + i * 0.95f, 3.1f, 1.3f), Quaternion.identity, new Vector3(0.3f, 0.3f, 0.3f), bulb, 2f, SignGlyphs.Line);
            // crates or a bin at one end, on the back side
            float ex = (h & 1) == 0 ? 2.9f : -2.9f;
            if (((h >> 1) & 1) == 0)
            {
                lit.Box(P(ex, 0.4f, -0.2f), rot, new Vector3(1.0f, 0.8f, 0.9f), wood);
                lit.Box(P(ex + 0.1f, 1.05f, -0.2f), rot * Quaternion.Euler(0f, 12f, 0f), new Vector3(0.8f, 0.5f, 0.8f), wood * 0.85f);
            }
            else
            {
                lit.Box(P(ex, 0.55f, -0.2f), rot, new Vector3(0.8f, 1.1f, 0.8f), dark);
                lit.Box(P(ex, 1.13f, -0.2f), rot, new Vector3(0.9f, 0.08f, 0.9f), FrameInk * 1.4f);
            }
        }

        /// Ground marks lie this far over the floor decals (the sidewalk bands, repair patches, covers and lane paint of UndercityFloor sit at 0 to 0.009 over Y 1.03): a mark never shares a plane with one.
        public const float MarkLift = 0.015f;
        /// The tonal marks' value steps off the street colour (1 step = 0.01 of HSV value; flat bands, as UndercityFloor's).
        public const float PatchDark = -0.055f, PatchLight = 0.035f, OilSteps = -0.085f, ManholeSteps = -0.11f, GutterSteps = -0.08f;
        static Color OnStreet(float steps) => HlDressing.StreetCast(HlDressing.Shift(BoardPalette.District(Hardlight.Gen.Ink.Street, Color.magenta, Band.Undercity), steps));

        // A ground mark (S7 round 5): flat quads a few centimetres over the street floor, in the lit mesh. Yaw in Proud (degrees about +y), colour in End.
        static void GroundMark(in UcPiece p, HlDressing.MeshB lit)
        {
            var c = new Color(p.End.x, p.End.y, p.End.z); float yaw = p.Proud; var at = p.Pos + Vector3.up * MarkLift; float w = p.Size.x, d = p.Size.z;
            // the tonal marks (repair patches, oil, covers, gutters) take the street's own grey a few steps off, never their authored navy and lilac, which read as camouflage, holes and floating tiles on the asphalt (uclook fix1)
            var kindOf = UndercityPlan.MarkOf(p);
            if (kindOf == UndercityPlan.Mark.Patch) c = OnStreet(c.r + c.g + c.b > 0.8f ? PatchLight : PatchDark);
            else if (kindOf == UndercityPlan.Mark.Oil) c = OnStreet(OilSteps);
            else if (kindOf == UndercityPlan.Mark.Manhole) c = OnStreet(ManholeSteps);
            else if (kindOf == UndercityPlan.Mark.Gutter) c = OnStreet(GutterSteps);
            var f = Quaternion.Euler(0f, yaw, 0f); var fwd = f * Vector3.forward; var rt = f * Vector3.right;
            uint h = HlDressing.Hash(p.Cx, p.Cz, p.Variant, 782, 9);
            int cv0 = lit.V.Count;   // District 1 item 6: the low clutter (crates, cones) never blocks a mech, so it steps back
            GroundMarkShape(p, lit, kindOf, c, at, w, d, yaw, f, fwd, rt, h);
            if (kindOf == UndercityPlan.Mark.Crates || kindOf == UndercityPlan.Mark.Cones) CoverTone.Apply(lit, cv0, false);
        }

        static void GroundMarkShape(in UcPiece p, HlDressing.MeshB lit, UndercityPlan.Mark kindOf, Color c, Vector3 at, float w, float d, float yaw, Quaternion f, Vector3 fwd, Vector3 rt, uint h)
        {
            switch (UndercityPlan.MarkOf(p))
            {
                case UndercityPlan.Mark.Patch: lit.Flat(at, yaw, w, d, c); lit.Flat(at + Vector3.up * 0.004f + rt * (w * 0.2f) + fwd * (d * 0.15f), yaw + 7f, w * 0.45f, d * 0.4f, c * 1.08f); break;
                case UndercityPlan.Mark.Oil:
                    lit.Flat(at, yaw, w, d, c); lit.Flat(at + Vector3.up * 0.004f + rt * (w * 0.25f), yaw + 40f, w * 0.55f, d * 0.6f, OnStreet(OilSteps + 0.04f)); break;
                case UndercityPlan.Mark.Manhole:
                    lit.Flat(at, 0f, w, w, c); lit.Flat(at + Vector3.up * 0.004f, 45f, w, w, c); lit.Flat(at + Vector3.up * 0.008f, 0f, w * 0.7f, w * 0.7f, OnStreet(ManholeSteps + 0.07f));
                    for (int i = -1; i <= 1; i++) lit.Flat(at + Vector3.up * 0.012f + rt * (i * 0.2f), yaw, 0.07f, w * 0.6f, OnStreet(ManholeSteps - 0.03f)); break;
                case UndercityPlan.Mark.Bays:
                    for (int i = 0; i < 3; i++) lit.Flat(at + rt * ((i - 1) * w) , yaw, 0.12f, d, c);
                    lit.Flat(at - fwd * (d * 0.5f), yaw + 90f, w * 2f + 0.12f, 0.12f, c); break;
                case UndercityPlan.Mark.Arrow:
                    lit.Flat(at - fwd * (d * 0.1f), yaw, 0.3f, d * 0.7f, c); lit.Flat(at + fwd * (d * 0.2f) + rt * 0.32f, yaw - 40f, 0.28f, d * 0.34f, c); lit.Flat(at + fwd * (d * 0.2f) - rt * 0.32f, yaw + 40f, 0.28f, d * 0.34f, c); break;
                case UndercityPlan.Mark.Stencil:
                    for (int i = 0; i < 4; i++) if (((h >> i) & 3) != 0) lit.Flat(at + rt * ((i - 1.5f) * 0.75f), yaw, 0.5f, d * (0.5f + ((h >> (i + 4)) & 3) * 0.15f), c * (0.75f + ((h >> (i + 8)) & 3) * 0.1f)); break;
                case UndercityPlan.Mark.Gutter:
                    lit.Flat(at, yaw, w, d, c);
                    for (int i = 0; i < 6; i++)
                    {
                        uint g = (h >> i) * 2654435761u; var lp = at + rt * (((g >> 4) & 255) / 255f - 0.5f) * (w - 0.6f) + fwd * ((((g >> 12) & 255) / 255f - 0.5f) * 0.5f);
                        lit.Box(lp + Vector3.up * 0.06f, Quaternion.Euler(0f, ((g >> 20) & 255) * 1.4f, 0f), new Vector3(0.22f + ((g >> 2) & 3) * 0.06f, 0.1f, 0.16f + ((g >> 6) & 3) * 0.05f), H(Cloth[(g >> 9) % (uint)Cloth.Length]));
                    }
                    break;
                case UndercityPlan.Mark.Hatch:
                    {
                        // a hatched box: outline and diagonal stripes, worn
                        float hw = w * 0.5f, hd = d * 0.5f;
                        lit.Flat(at + rt * hw, yaw, 0.14f, d, c); lit.Flat(at - rt * hw, yaw, 0.14f, d, c); lit.Flat(at + fwd * hd, yaw, w, 0.14f, c); lit.Flat(at - fwd * hd, yaw, w, 0.14f, c);
                        for (int i = -2; i <= 2; i++) if (((h >> (i + 2)) & 3) != 0) lit.Flat(at + fwd * (i * 0.85f), yaw + 45f, 0.11f, w * 1.1f, c * 0.9f);
                        break;
                    }
                case UndercityPlan.Mark.Grate:
                    lit.Flat(at, yaw, w, d, c); for (int i = -2; i <= 2; i++) lit.Flat(at + Vector3.up * 0.004f + rt * (i * 0.28f), yaw, 0.07f, d * 0.8f, new Color(0.34f, 0.34f, 0.42f)); break;
                case UndercityPlan.Mark.Tyre:
                    lit.Flat(at + rt * 0.5f, yaw, 0.32f, d, c); lit.Flat(at - rt * 0.5f, yaw + 0.8f, 0.32f, d * 0.9f, c); break;
                case UndercityPlan.Mark.Cones:
                    lit.Box(at + Vector3.up * 0.25f, Quaternion.Euler(0f, yaw, 0f), new Vector3(0.3f, 0.5f, 0.3f), c * 1.5f); lit.Box(at + Vector3.up * 0.3f, Quaternion.Euler(0f, yaw, 0f), new Vector3(0.34f, 0.1f, 0.34f), new Color(0.75f, 0.72f, 0.65f)); break;
                case UndercityPlan.Mark.BayBox:
                    {
                        float hw = w * 0.5f, hd = d * 0.5f;
                        lit.Flat(at + rt * hw, yaw, 0.12f, d, c); lit.Flat(at - rt * hw, yaw, 0.12f, d, c); lit.Flat(at + fwd * hd, yaw, w, 0.12f, c); lit.Flat(at - fwd * hd, yaw, w, 0.12f, c);
                        break;
                    }
                case UndercityPlan.Mark.Crates:
                    lit.Box(at + Vector3.up * 0.2f, Quaternion.Euler(0f, yaw, 0f), new Vector3(w, 0.4f, d), c); lit.Box(at + Vector3.up * 0.45f + rt * 0.15f, Quaternion.Euler(0f, yaw + 14f, 0f), new Vector3(w * 0.6f, 0.2f, d * 0.7f), c * 1.15f); break;
                default:
                    for (int i = 0; i < 3; i++) lit.Flat(at + fwd * ((i - 1) * d * 0.38f), yaw, w, d * 0.22f, c); break;
            }
        }

        // A roof skylight (Colour Warm: a dark curb with an emissive warm pane) or a roof tarp (Colour Canvas: faded cloth tilted over two crates), Dir -2.
        static void FlatRoof(in UcPiece p, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            var s = p.Size; var f = new Vector3(p.Pos.x, p.Base, p.Pos.z); float top = s.y;
            if (p.Colour == UcColour.Warm)
            {
                lit.Box(f + Vector3.up * (top * 0.5f), Quaternion.identity, new Vector3(s.x, top, s.z), FrameInk);
                SignGlyphs.SolidQuad(neon, f + Vector3.up * (top + 0.02f), Vector3.right, Vector3.back, Vector3.up, s.x - 0.5f, s.z - 0.5f, UndercityPlan.ColourOf(UcColour.Warm) * MouthGain * 1.6f, 2f);
                lit.Box(f + Vector3.up * (top + 0.05f), Quaternion.identity, new Vector3(0.1f, 0.1f, s.z - 0.3f), dark2);
                return;
            }
            var cloth = H(Tarps[p.Variant % Tarps.Length]);
            lit.Box(f + new Vector3(-s.x * 0.3f, 0.3f, 0f), Quaternion.identity, new Vector3(0.9f, 0.6f, s.z * 0.7f), H(Wood[p.Variant % Wood.Length]));
            lit.Box(f + new Vector3(s.x * 0.3f, 0.25f, 0f), Quaternion.identity, new Vector3(0.9f, 0.5f, s.z * 0.7f), H(Wood[(p.Variant + 1) % Wood.Length]) * 0.9f);
            lit.Box(f + Vector3.up * (top - 0.04f), Quaternion.Euler(4f, 0f, ((p.Variant & 1) == 0 ? 5f : -5f)), new Vector3(s.x, 0.08f, s.z), cloth);
        }
        static readonly Color dark2 = new Color(0.1f, 0.1f, 0.15f);

        // A lane wall piece (S7 round 6b), flush to the face, on the lit material only (never a lit sign): 0 AC unit, 1 balcony, 2 pipe, 3 painted sign board.
        static void LaneWall(in UcPiece p, HlDressing.MeshB lit)
        {
            var n = HlDressing.Outward(p.Dir); var rot = Quaternion.LookRotation(n, Vector3.up); var right = rot * Vector3.right; var up = Vector3.up;
            var col = new Color(p.End.x, p.End.y, p.End.z); var s = p.Size; var c = p.Pos; uint h = HlDressing.Hash(p.Cx, p.Cz, p.Variant, 803, 3);
            switch (p.Group - UndercityPlan.LaneGroup)
            {
                case 0:   // AC unit: body, louvre face, a dark fan disc
                    lit.Box(c, rot, s, col);
                    lit.Box(c + n * (s.z * 0.5f - 0.02f), rot, new Vector3(s.x - 0.2f, s.y - 0.2f, 0.06f), col * 0.7f);
                    lit.Box(c + n * (s.z * 0.5f + 0.01f) + right * (s.x * 0.2f), rot, new Vector3(0.5f, 0.5f, 0.04f), FrameInk);
                    break;
                case 1:   // balcony: slab, rail and a few pots
                    lit.Box(c - up * (s.y * 0.5f - 0.07f), rot, new Vector3(s.x, 0.14f, s.z), col);
                    lit.Box(c + n * (s.z * 0.5f - 0.05f) + up * 0.1f, rot, new Vector3(s.x, s.y - 0.1f, 0.06f), col * 1.25f);
                    foreach (float sx in Sides) lit.Box(c + right * (sx * (s.x * 0.5f - 0.05f)) + n * (s.z * 0.5f - 0.05f) + up * 0.1f, rot, new Vector3(0.06f, s.y - 0.1f, 0.06f), col);
                    lit.Box(c - up * (s.y * 0.5f - 0.35f) + right * (s.x * 0.2f), rot, new Vector3(0.5f, 0.45f, 0.4f), H(Wood[h % (uint)Wood.Length]));
                    break;
                case 2:   // pipe: a vertical run with two clamps
                    lit.Box(c, rot, new Vector3(s.x, s.y, s.z - 0.1f), col);
                    for (int i = 0; i < 3; i++) lit.Box(c + up * (s.y * (0.15f + i * 0.3f) - s.y * 0.5f), rot, new Vector3(s.x + 0.12f, 0.12f, s.z), col * 0.7f);
                    break;
                default:  // painted sign board: field and two dark strokes (no words, no glow)
                    lit.Box(c, rot, s, col);
                    lit.Box(c + n * (s.z * 0.5f + 0.01f), rot, new Vector3(s.x - 0.12f, s.y - 0.12f, 0.03f), col * 1.12f);
                    lit.Box(c + n * (s.z * 0.5f + 0.03f) + right * (-s.x * 0.12f), rot, new Vector3(s.x * 0.5f, 0.1f, 0.03f), FrameInk);
                    lit.Box(c + n * (s.z * 0.5f + 0.03f) + right * (s.x * 0.08f) - up * 0.14f, rot, new Vector3(s.x * 0.3f, 0.08f, 0.03f), FrameInk);
                    break;
            }
        }

        // Two poles across a street and three light strings between their tops at 9.6, 10.4 and 11.2 m, with bulbs and now and then a red State banner (round 8).
        static void StringPair(in UcPiece p, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            var a = p.Pos; var b = p.End; float len = p.Size.x; uint h = HlDressing.Hash(p.Cx, p.Cz, p.Variant, 772, 5);
            foreach (var e in new[] { a, b }) lit.Box(new Vector3(e.x, p.Floor + 5.0f, e.z), Quaternion.identity, new Vector3(0.2f, 10.0f, 0.2f), FrameInk);
            var dir = (b - a); dir.y = 0f; dir.Normalize(); var rot = Quaternion.LookRotation(dir, Vector3.up);
            float sag = 0.4f + len * 0.025f; var bulb = UndercityPlan.ColourOf(UcColour.Warm) * StringGain;
            for (int s = 0; s < 3; s++)
            {
                float y0 = 9.6f + s * 0.8f + (s == 1 ? ((h & 1) == 0 ? 0.3f : -0.2f) : 0f);
                Vector3 At(float t) => Vector3.Lerp(new Vector3(a.x, y0, a.z), new Vector3(b.x, y0, b.z), t) + Vector3.down * (sag * 4f * t * (1f - t));
                int segs = 8;
                for (int i = 0; i < segs; i++)
                {
                    var p0 = At(i / (float)segs); var p1 = At((i + 1f) / segs); var d = p1 - p0; float l = d.magnitude;
                    SignGlyphs.SolidBox(neon, (p0 + p1) * 0.5f, Quaternion.LookRotation(d / l, Vector3.up), new Vector3(0.12f, 0.12f, l + 0.06f), Cable, 2f, SignGlyphs.Line);
                }
                int k = Mathf.Clamp(Mathf.FloorToInt(len / 1.5f), 3, 14);
                for (int i = 1; i <= k; i++) SignGlyphs.SolidBox(neon, At(i / (k + 1f)) - Vector3.up * 0.2f, Quaternion.identity, new Vector3(0.3f, 0.3f, 0.3f), bulb, 2f, SignGlyphs.Line);
                if (s == 1 && ((h >> 3) & 3) == 0)
                {
                    var m = At(0.5f);
                    lit.Box(m - Vector3.up * 1.6f, rot, new Vector3(0.06f, 3.0f, 2.0f), new Color(0.62f, 0.10f, 0.14f));
                    var fr = rot * Vector3.right;
                    foreach (float sd in Sides) lit.Box(m - Vector3.up * 1.2f + fr * (0.05f * sd), rot, new Vector3(0.04f, 0.55f, 1.1f), new Color(0.86f, 0.82f, 0.74f));
                }
                // A1: the market has no laundry (it is not a residential lane): MarketCloth stays false
        const bool MarketCloth = false;
                if (s == 2 && UndercityPlan.ClothOn && MarketCloth) { var m = At(0.3f); lit.Box(m - Vector3.up * 0.9f, rot, new Vector3(0.05f, 1.2f, 1.8f), H(Laundry[(h >> 6) % (uint)Laundry.Length])); }
            }
        }

        // Street life at the kerb (round 7), origin at the floor, +z toward the lane: 1 food cart, 2 kiosk, 3 parked vehicle (long side along the street), 4 barrels and crates.
        // Emissive undersides and windows only (no light, no collider); gunmetal, grey, dirty white, rust, sodium; a rare red tail-lamp.
        static void StreetLife(in UcPiece p, int sub, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            if (sub == 5) { StringPair(p, lit, neon); return; }
            var n = HlDressing.Outward(p.Dir); var rot = Quaternion.LookRotation(n, Vector3.up); var right = rot * Vector3.right; var up = Vector3.up;
            var o = new Vector3(p.Pos.x, p.Floor, p.Pos.z); Vector3 P(float x, float y, float z) => o + right * x + up * y + n * z;
            uint h = HlDressing.Hash(p.Cx, p.Cz, p.Variant, 771, 5); var warm = UndercityPlan.ColourOf(UcColour.Warm); var dark = FrameInk;
            var cloth = H(Tarps[(h >> 3) % (uint)Tarps.Length]); var wood = H(Wood[(h >> 7) % (uint)Wood.Length]);
            switch (sub)
            {
                case 1:   // food cart: counter body on two wheels, a pole awning with a lit underside and bulbs
                    lit.Box(P(0f, 0.75f, 0f), rot, new Vector3(2.2f, 0.9f, 1.1f), wood);
                    SignGlyphs.SolidQuad(neon, P(0f, 1.215f, 0f), right, -n, up, 2.2f, 1.1f, warm * CounterTop * 2.4f, 2f);
                    foreach (float sx in Sides) { lit.Box(P(sx * 0.95f, 0.35f, 0.1f), rot, new Vector3(0.12f, 0.7f, 0.7f), dark); lit.Box(P(sx * 1.05f, 1.55f, -0.45f), Quaternion.identity, new Vector3(0.1f, 3.1f, 0.1f), dark); }
                    lit.Box(P(0f, 3.0f, 0.1f), rot * Quaternion.Euler(8f, 0f, 0f), new Vector3(2.8f, 0.07f, 2.0f), cloth);
                    SignGlyphs.SolidQuad(neon, P(0f, 2.94f, 0.1f), right, -n, up, 2.6f, 1.8f, warm * AwningUnder * 2.6f, 2f);
                    for (int i = 0; i < 3; i++) SignGlyphs.SolidBox(neon, P(-1f + i, 2.8f, 1.05f), Quaternion.identity, new Vector3(0.28f, 0.28f, 0.28f), warm * StringGain * 1.5f, 2f, SignGlyphs.Line);
                    break;
                case 2:   // kiosk: a box with a lit service window, an awning over it, a painted board on top
                    lit.Box(P(0f, 1.5f, 0f), rot, new Vector3(2.6f, 3.0f, 2.2f), H("6a7684") * 0.85f);
                    SignGlyphs.SolidQuad(neon, P(0f, 1.6f, 1.12f), right, up, n, 1.8f, 1.0f, warm * MouthGain * 2.2f, 2f);
                    lit.Box(P(0f, 2.55f, 1.55f), rot * Quaternion.Euler(10f, 0f, 0f), new Vector3(2.9f, 0.08f, 1.3f), cloth);
                    SignGlyphs.SolidQuad(neon, P(0f, 2.48f, 1.55f), right, -n, up, 2.7f, 1.1f, warm * AwningUnder * 2.4f, 2f);
                    lit.Box(P(0f, 3.25f, 0f), rot, new Vector3(2.0f, 0.5f, 0.15f), h % 3 == 0 ? new Color(0.62f, 0.12f, 0.16f) : new Color(0.70f, 0.46f, 0.14f));
                    lit.Box(P(0f, 3.05f, 0f), rot, new Vector3(2.7f, 0.1f, 2.3f), dark);
                    break;
                case 3:   // parked vehicle: its long side along the street (right axis), body, cabin, wheels, warm head lamps and a red tail lamp
                    {
                        var body = ((h >> 2) & 3) == 0 ? new Color(0.62f, 0.60f, 0.54f) : ((h >> 2) & 3) == 1 ? new Color(0.30f, 0.32f, 0.38f) : ((h >> 2) & 3) == 2 ? new Color(0.36f, 0.22f, 0.16f) : new Color(0.20f, 0.21f, 0.27f);
                        lit.Box(P(0f, 0.75f, 0f), rot, new Vector3(4.0f, 0.8f, 1.7f), body);
                        lit.Box(P(-0.2f, 1.45f, 0f), rot, new Vector3(2.2f, 0.65f, 1.5f), body * 0.9f);
                        lit.Box(P(-0.2f, 1.47f, 0f), rot, new Vector3(2.0f, 0.45f, 1.52f), dark);
                        foreach (float sx in Sides) foreach (float sz in Sides) lit.Box(P(sx * 1.3f, 0.35f, sz * 0.8f), rot, new Vector3(0.7f, 0.7f, 0.25f), dark);
                        SignGlyphs.SolidBox(neon, P(2.02f, 0.85f, 0.5f), rot, new Vector3(0.05f, 0.22f, 0.3f), warm * 1.6f, 2f, SignGlyphs.Line);
                        SignGlyphs.SolidBox(neon, P(2.02f, 0.85f, -0.5f), rot, new Vector3(0.05f, 0.22f, 0.3f), warm * 1.6f, 2f, SignGlyphs.Line);
                        SignGlyphs.SolidBox(neon, P(-2.02f, 0.85f, 0.5f), rot, new Vector3(0.05f, 0.2f, 0.28f), new Color(1.4f, 0.1f, 0.12f), 2f, SignGlyphs.Line);
                        SignGlyphs.SolidBox(neon, P(-2.02f, 0.85f, -0.5f), rot, new Vector3(0.05f, 0.2f, 0.28f), new Color(1.4f, 0.1f, 0.12f), 2f, SignGlyphs.Line);
                        break;
                    }
                default:  // barrels and crates
                    for (int i = 0; i < 3; i++)
                    {
                        float bx = -1.5f + i * 0.9f; var bc = i == 1 ? new Color(0.36f, 0.22f, 0.16f) : new Color(0.30f, 0.32f, 0.38f);
                        lit.Box(P(bx, 0.55f, 0.1f), rot, new Vector3(0.7f, 1.1f, 0.7f), bc); lit.Box(P(bx, 0.55f, 0.1f), rot * Quaternion.Euler(0f, 45f, 0f), new Vector3(0.7f, 1.1f, 0.7f), bc);
                        lit.Box(P(bx, 0.7f, 0.1f), rot, new Vector3(0.76f, 0.1f, 0.76f), dark);
                    }
                    lit.Box(P(1.5f, 0.4f, 0f), rot, new Vector3(1.1f, 0.8f, 0.9f), wood); lit.Box(P(1.6f, 1.05f, 0f), rot * Quaternion.Euler(0f, 12f, 0f), new Vector3(0.8f, 0.5f, 0.8f), wood * 0.85f);
                    break;
            }
        }

        static readonly string[] Wood = { "8a6a58", "a8786f", "6f5a4a", "c8a878" };

        // Kerb clutter (S7), one Counter in Canvas: by Variant, crates side by side with one on top, a barrel and a crate, low sacks, or a bin
        // with a leaning plank. Inside its Size, against the wall, lit material only.
        static void Pile(HlDressing.MeshB lit, in UcPiece p, Quaternion rot, Vector3 right)
        {
            var s = p.Size; var up = Vector3.up; var n = p.Normal;
            var foot = p.Pos - up * (s.y * 0.5f);
            var wood = H(Wood[p.Variant % Wood.Length]); var dark = FrameInk;
            switch (p.Variant & 3)
            {
                case 0:
                    {
                        float w = s.x * 0.5f - 0.05f, h1 = s.y * 0.6f, h2 = s.y * 0.4f;
                        lit.Box(foot + right * (-s.x * 0.25f) + up * (h1 * 0.5f), rot, new Vector3(w, h1, s.z), wood);
                        lit.Box(foot + right * (s.x * 0.25f) + up * (h1 * 0.5f), rot, new Vector3(w, h1, s.z), wood * 0.85f);
                        lit.Box(foot + right * (-s.x * 0.2f) + up * (h1 + h2 * 0.5f), rot * Quaternion.Euler(0f, 8f, 0f), new Vector3(w * 0.9f, h2, s.z * 0.9f), wood * 1.1f);
                        break;
                    }
                case 1:
                    {
                        float r = Mathf.Min(s.z, s.x * 0.5f) - 0.05f;
                        var tc = H(Tanks[p.Variant % Tanks.Length]);
                        lit.Box(foot + right * (-s.x * 0.25f) + up * (s.y * 0.5f), rot, new Vector3(r, s.y, r), tc);
                        lit.Box(foot + right * (-s.x * 0.25f) + up * (s.y * 0.5f), rot * Quaternion.Euler(0f, 45f, 0f), new Vector3(r, s.y, r), tc);
                        lit.Box(foot + right * (-s.x * 0.25f) + up * (s.y * 0.55f), rot, new Vector3(r + 0.06f, 0.08f, r + 0.06f), dark);
                        lit.Box(foot + right * (s.x * 0.25f) + up * (s.y * 0.3f), rot, new Vector3(s.x * 0.45f, s.y * 0.6f, s.z), wood);
                        break;
                    }
                case 2:
                    {
                        for (int i = 0; i < 3; i++)
                            lit.Box(foot + right * ((i - 1) * s.x * 0.3f) + up * (0.2f + (i == 1 ? 0.2f : 0f)), rot * Quaternion.Euler(0f, (i - 1) * 9f, 0f), new Vector3(s.x * 0.3f, 0.4f + (i == 1 ? 0.4f : 0f), s.z * 0.9f), H(Cloth[(p.Variant + i) % Cloth.Length]));
                        break;
                    }
                default:
                    {
                        lit.Box(foot + right * (-s.x * 0.2f) + up * (s.y * 0.35f), rot, new Vector3(s.x * 0.4f, s.y * 0.7f, s.z), dark);
                        lit.Box(foot + right * (-s.x * 0.2f) + up * (s.y * 0.72f), rot, new Vector3(s.x * 0.44f, 0.08f, s.z + 0.04f), FrameInk * 1.4f);
                        lit.Box(foot + right * (s.x * 0.28f) + up * (s.y * 0.5f) + n * (-s.z * 0.2f), rot * Quaternion.Euler(-70f, 0f, 0f), new Vector3(0.3f, s.y * 1.1f, 0.06f), wood);
                        break;
                    }
            }
        }

        public const int LineSegments = 10;
        /// A point on a line's sag: Pos to End, dropping Sag at the middle.
        public static Vector3 LineAt(in UcPiece p, float t)
        {
            var at = Vector3.Lerp(p.Pos, p.End, t) + Vector3.down * (p.Sag * 4f * t * (1f - t));
            if (p.Dir >= 0 && p.Proud > 0f && !UndercityPlan.IsSail(p)) at += HlDressing.Outward(p.Dir) * (p.Proud * 4f * t * (1f - t));   // S7: a swag along a wall bows out from it (Proud metres at the middle)
            return at;
        }

        // A cable or laundry line between two roofs: the wire on the neon material with the Line flag (gauge at least 0.15 m; no outline
        // past SignGlyphs.LineFar), and on a laundry line, cloths hanging every metre or so on the lit material.
        public const float LaneBulbGain = StringGain * 0.7f;   // District 1 item 1: a fight lane's bulbs (UndercityPlan.IsLaneWire); market and plaza strings keep StringGain
        public const float StringGain = 1.7f;   // string-light bulbs glow harder than a shop bulb, so they read at night and under bloom
        static readonly string[] Laundry = { "cfc4ad", "e6e1d6", "8c8f94", "a8786f", "c8a878", "6f7da0", "b8b2a2" };   // A1: faded cream, white, State grey, brick, ochre, dull blue; never pink or cyan

        // A plaza sail: a sloping canvas panel from the wall edge out to Proud metres and down SailDrop, two poles from its outer corners to the
        // floor, and a string of lights along the outer edge.
        static void Sail(in UcPiece p, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            var n = HlDressing.Outward(p.Dir); float reach = p.Proud, drop = p.Size.y;
            var a = p.Pos; var b = p.End; var ao = a + n * reach - Vector3.up * drop; var bo = b + n * reach - Vector3.up * drop;
            var cloth = H(Tarps[p.Variant % Tarps.Length]);
            int segs = Mathf.Clamp(Mathf.CeilToInt((b - a).magnitude / 2f), 3, 8);
            for (int i = 0; i < segs; i++)
            {
                float t0 = i / (float)segs, t1 = (i + 1f) / segs;
                var w0 = Vector3.Lerp(a, b, t0); var w1 = Vector3.Lerp(a, b, t1);
                var o0 = Vector3.Lerp(ao, bo, t0); var o1 = Vector3.Lerp(ao, bo, t1);
                var mid = (w0 + w1 + o0 + o1) * 0.25f; var slope = ((o0 + o1) - (w0 + w1)) * 0.5f;
                float len = slope.magnitude; var along = (w1 - w0);
                lit.Box(mid, Quaternion.LookRotation(slope / len, Vector3.up), new Vector3(along.magnitude + 0.02f, 0.06f, len), i % 2 == 0 ? cloth : cloth * 0.9f);
            }
            var pole = FrameInk;
            foreach (var o in new[] { ao, bo })
            {
                float h = o.y - p.Floor;
                lit.Box(new Vector3(o.x, p.Floor + h * 0.5f, o.z), Quaternion.identity, new Vector3(0.16f, h, 0.16f), pole);
            }
            float span = (bo - ao).magnitude; int k = Mathf.Clamp(Mathf.FloorToInt(span / p.Size.z), 3, 14);
            lit.Box((ao + bo) * 0.5f - Vector3.up * 0.05f, Quaternion.LookRotation((bo - ao) / span, Vector3.up), new Vector3(0.06f, 0.06f, span), Cable);
            var bulb = UndercityPlan.ColourOf(UcColour.Warm) * StringGain;
            for (int i = 0; i <= k; i++)
                SignGlyphs.SolidBox(neon, Vector3.Lerp(ao, bo, i / (float)k) - Vector3.up * 0.22f, Quaternion.identity, new Vector3(0.3f, 0.3f, 0.3f), bulb, 2f, SignGlyphs.Line);
        }

        static readonly string[] Tarps = { "6a7684", "7a5a48", "cfc4ad", "9a7a4a", "5f6b7a", "a8786f", "8a6a58", "b8b2a2" };   // faded canvas, rust, grey-blue, dirty white, ochre: no green, lime, pink or cyan

        static void Line(in UcPiece p, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            float g = Mathf.Max(p.Size.x, UndercityPlan.IsOverhead(p) ? UndercityPlan.OverheadGauge : UndercityPlan.LineGauge);   // S7: an overhead wire is thinner than a roof line
            float span3 = (p.End - p.Pos).magnitude;
            int segs = Mathf.Clamp(Mathf.CeilToInt(span3 / 2.5f), 4, LineSegments);   // S7: a short span needs fewer boxes
            bool tarp = UndercityPlan.ClothOn && UndercityPlan.IsTarp(p) && p.Colour != UcColour.StateRed, lights = UndercityPlan.IsLights(p);
            if (UndercityPlan.IsSail(p)) { if (UndercityPlan.ClothOn) Sail(p, lit, neon); return; }   // K3: the sail is cloth (off until task A1 textures it)
            for (int i = 0; i < segs; i++)
            {
                var a = LineAt(p, i / (float)segs); var b = LineAt(p, (i + 1f) / segs);
                var d = b - a; float len = d.magnitude; if (len < 1e-3f) continue;
                SignGlyphs.SolidBox(neon, (a + b) * 0.5f, Quaternion.LookRotation(d / len, Vector3.up), new Vector3(g, g, len + g * 0.5f), Cable, 2f, SignGlyphs.Line);
                if (!tarp) continue;
                // a tarp (A1): weathered canvas, a ragged lower edge, a darker stain band along it, a seam, a patch and grommets along the wire (vertex-colour pattern)
                TarpPanel(lit, p, i, a, b, d / len, len, g);
            }
            if (p.Colour == UcColour.StateRed)
            {
                // a hanging State banner: red cloth at the middle of the span, a white eye on both faces
                var mid = LineAt(p, 0.5f); var dir = (p.End - p.Pos); dir.y = 0f; dir.Normalize(); var brot = Quaternion.LookRotation(dir, Vector3.up); var bright = brot * Vector3.right;
                float bh = p.Size.y;
                lit.Box(mid - Vector3.up * (bh * 0.5f + g * 0.5f), brot, new Vector3(0.06f, bh, 2.0f), new Color(0.62f, 0.10f, 0.14f));
                var bwhite = new Color(0.86f, 0.82f, 0.74f);   // A1: State red and white: a white band at the top and at the foot, the white eye between
                lit.Box(mid - Vector3.up * (0.16f + g * 0.5f), brot, new Vector3(0.08f, 0.2f, 2.02f), bwhite); lit.Box(mid - Vector3.up * (bh + g * 0.5f - 0.1f), brot, new Vector3(0.08f, 0.2f, 2.02f), bwhite);
                foreach (float sd in Sides) { var fn = bright * sd; lit.Box(mid - Vector3.up * (bh * 0.45f) + fn * 0.05f, brot, new Vector3(0.04f, 0.55f, 1.1f), new Color(0.86f, 0.82f, 0.74f)); lit.Box(mid - Vector3.up * (bh * 0.45f) + fn * 0.08f, brot, new Vector3(0.03f, 0.3f, 0.3f), new Color(0.62f, 0.10f, 0.14f)); }
            }
            if (lights)
            {
                // string lights: a warm bulb every Size.z metres on the neon material (fading with the wire's distance)
                int k = Mathf.Clamp(Mathf.FloorToInt(span3 / p.Size.z), 2, 24);
                var bulb = UndercityPlan.ColourOf(UcColour.Warm) * (UndercityPlan.IsLaneWire(p) ? LaneBulbGain : StringGain);   // District 1 item 1: lane bulbs under the bloom knee
                for (int i = 1; i <= k; i++)
                {
                    var at = LineAt(p, i / (k + 1f)) - Vector3.up * (g * 0.5f + 0.15f);
                    SignGlyphs.SolidBox(neon, at, Quaternion.identity, new Vector3(0.3f, 0.3f, 0.3f), bulb, 2f, SignGlyphs.Line);
                }
            }
            if (p.Shape != UcShape.LaundryLine || !UndercityPlan.ClothOn) return;   // no cloth when ClothOn is false (the wire stays)
            var flat = p.End - p.Pos; flat.y = 0f; float span = flat.magnitude; if (span < 2f) return;
            var rot = Quaternion.LookRotation(Vector3.Cross(flat / span, Vector3.up), Vector3.up);   // a cloth faces across the line
            int ck = Mathf.Clamp(Mathf.FloorToInt(span / 1.7f) - 1, 1, 12);
            for (int i = 1; i <= ck; i++)
            {
                uint h = HlDressing.Hash(p.Cx, p.Cz, i, p.Variant, 77);
                if ((h & 3) == 0) continue;   // a gap now and then
                float t = i / (ck + 1f);
                var at = LineAt(p, t) - Vector3.up * (g * 0.5f);   // the garment's top edge hangs from the wire
                Garment(lit, at, rot, h, flat / span);
            }
        }

        // ---- A1: the overhead cloth with real faces, in vertex colour (the lit mesh carries a colour per box): garments, weathered tarps. Small, faded, never pink or cyan.

        /// The garment kinds a laundry line carries (told apart by silhouette: sleeves, two legs, a stripe).
        /// The hex colours the overhead cloth draws in (garments, tarps), for the palette test: none is Krew pink or cyan.
        public static IEnumerable<string> ClothPalette() { foreach (var h in Laundry) yield return h; foreach (var h in Tarps) yield return h; foreach (var h in Cloth) yield return h; }

        public enum GarmentKind : byte { Shirt, Trousers, Sheet, Towel }
        public static GarmentKind ClothKind(uint h) { uint k = (h >> 8) % 100u; return k < 36 ? GarmentKind.Shirt : k < 68 ? GarmentKind.Trousers : k < 86 ? GarmentKind.Sheet : GarmentKind.Towel; }

        // One garment hung by its top edge at `top` (centre of that edge), facing across the wire: its plane holds the wire's direction (right) and up. Depth 0.04.
        static void Garment(HlDressing.MeshB lit, Vector3 top, Quaternion rot, uint h, Vector3 along)
        {
            var kind = ClothKind(h);
            var body = H(Laundry[(h >> 12) % (uint)Laundry.Length]);
            var trim = body * 0.78f; trim.a = 1f;
            var back = (h >> 16 & 1) == 0 ? H("8c8f94") : H("6f7da0");   // a second cloth colour: a collar, a waistband, a stripe
            float sway = (((h >> 18) & 7) - 3.5f) * 1.2f;               // a few degrees off plumb
            var rs = rot * Quaternion.Euler(0f, 0f, sway);
            var right = rs * Vector3.right; var up = rs * Vector3.up;
            const float D = 0.04f;
            // clothes pegs: two small dark blocks on the wire
            foreach (float sx in Halves) lit.Box(top + right * (sx * 0.16f) - up * 0.04f, rs, new Vector3(0.06f, 0.12f, 0.07f), FrameInk);
            switch (kind)
            {
                case GarmentKind.Shirt:
                    {
                        float sc = 0.85f + ((h >> 21) & 3) * 0.08f;
                        lit.Box(top - up * (0.4f * sc), rs, new Vector3(0.62f * sc, 0.74f * sc, D), body);                                 // torso
                        foreach (float sx in Sides)
                        {
                            var sl = rs * Quaternion.Euler(0f, 0f, -sx * 26f);                                                              // sleeves hang out from the shoulders
                            lit.Box(top + right * (sx * 0.43f * sc) - up * (0.3f * sc), sl, new Vector3(0.24f * sc, 0.6f * sc, D * 1.1f), trim);
                        }
                        lit.Box(top - up * (0.03f * sc), rs, new Vector3(0.24f * sc, 0.09f * sc, D * 1.4f), back);                         // the collar
                        lit.Box(top - up * (0.72f * sc), rs, new Vector3(0.62f * sc, 0.07f * sc, D * 1.2f), trim);                         // the hem
                        break;
                    }
                case GarmentKind.Trousers:
                    {
                        float sc = 0.85f + ((h >> 21) & 3) * 0.08f;
                        lit.Box(top - up * (0.06f * sc), rs, new Vector3(0.6f * sc, 0.12f * sc, D * 1.3f), back);                          // the waistband
                        foreach (float sx in Sides)
                            lit.Box(top + right * (sx * 0.16f * sc) - up * (0.48f * sc), rs * Quaternion.Euler(0f, 0f, sx * 2f), new Vector3(0.25f * sc, 0.84f * sc, D), sx > 0 ? body : trim);   // two legs, a gap between
                        break;
                    }
                case GarmentKind.Sheet:
                    {
                        float w = 1.3f + ((h >> 21) & 3) * 0.12f, ht = 0.8f + ((h >> 23) & 3) * 0.08f;
                        lit.Box(top - up * (ht * 0.5f), rs, new Vector3(w, ht, D), body);
                        lit.Box(top - up * (ht * 0.9f), rs, new Vector3(w, 0.12f, D * 1.3f), back);                                        // a woven stripe near the hem
                        lit.Box(top - up * (ht - 0.04f), rs, new Vector3(w, 0.08f, D * 1.3f), trim);                                       // the hem
                        break;
                    }
                default:
                    {
                        float ht = 0.8f + ((h >> 21) & 3) * 0.08f;
                        lit.Box(top - up * (ht * 0.5f), rs, new Vector3(0.5f, ht, D), body);
                        lit.Box(top - up * (ht * 0.78f), rs, new Vector3(0.5f, 0.07f, D * 1.3f), back);
                        lit.Box(top - up * (ht * 0.9f), rs, new Vector3(0.5f, 0.07f, D * 1.3f), back);                                     // two woven stripes
                        break;
                    }
            }
        }

        // One tarp segment under the wire from a to b: canvas with a stain band, a seam, a patch and grommets, the lower edge ragged.
        static void TarpPanel(HlDressing.MeshB lit, in UcPiece p, int i, Vector3 a, Vector3 b, Vector3 dir, float len, float g)
        {
            uint th = HlDressing.Hash(p.Cx, p.Cz, i, p.Variant, 79);
            float drop = p.Size.y * (0.8f + ((th >> 3) & 3) * 0.1f);
            var canvas = H(Tarps[p.Variant % Tarps.Length]);
            var mid = (a + b) * 0.5f; var rot = Quaternion.LookRotation(dir, Vector3.up);
            var topc = mid - Vector3.up * (g * 0.5f);
            float stain = Mathf.Max(0.25f, drop * 0.22f);
            lit.Box(topc - Vector3.up * (drop * 0.5f), rot, new Vector3(0.06f, drop, len + 0.02f), canvas);                                           // the sheet
            lit.Box(topc - Vector3.up * (drop - stain * 0.5f), rot, new Vector3(0.075f, stain, len + 0.02f), canvas * 0.62f);                          // the weathered, stained lower band
            lit.Box(topc - Vector3.up * 0.08f, rot, new Vector3(0.08f, 0.16f, len + 0.02f), canvas * 0.8f);                                           // the hemmed top edge
            lit.Box(topc - Vector3.up * (drop * 0.5f), rot, new Vector3(0.08f, drop, 0.05f), canvas * 0.7f);                                          // a seam at the segment's middle
            if (((th >> 6) & 3) != 0)
            {
                var patch = H(Tarps[(p.Variant + 3 + (int)((th >> 8) & 3)) % Tarps.Length]);                                                          // a patch in another canvas
                float off = (((th >> 10) & 7) / 7f - 0.5f) * len * 0.5f;
                lit.Box(topc + dir * off - Vector3.up * (drop * 0.45f), rot, new Vector3(0.09f, drop * 0.34f, Mathf.Min(0.9f, len * 0.4f)), patch);
            }
            for (int k = 0; k < 3; k++) lit.Box(topc + dir * ((k - 1) * len * 0.36f) - Vector3.up * 0.14f, rot, new Vector3(0.1f, 0.1f, 0.1f), FrameInk);   // grommets
        }

        // A flat puddle on the street (halo material, uv at its centre so the halo is flat): an irregular outer band and an inner band,
        // one value step apart, in the colour above it.
        static void Puddle(HlDressing.MeshB halo, Vector3 at, int dir, float along, float outw, Color c, float outer, float inner, byte variant, float phase)
        {
            var n = dir < 0 ? Vector3.forward : HlDressing.Outward(dir); var side = new Vector3(-n.z, 0f, n.x);
            var centre = at; centre.y += Lift - 0.02f;
            Poly(halo, centre, side, n, along * 0.5f, outw * 0.5f, c * outer, variant, phase);
            Poly(halo, centre + Vector3.up * 0.005f, side, n, along * 0.3f, outw * 0.28f, c * inner, (byte)(variant * 7 + 3), phase);
        }

        static void Poly(HlDressing.MeshB b, Vector3 centre, Vector3 ax, Vector3 az, float rx, float rz, Color c, byte variant, float phase)
        {
            while (b.U1.Count < b.V.Count) b.U1.Add(Vector3.zero);
            const int K = 9;
            int i0 = b.V.Count; var lc = c.linear; lc.a = phase;
            b.V.Add(centre); b.N.Add(Vector3.up); b.C.Add(lc); b.U.Add(new Vector2(0.5f, 0.5f)); b.U1.Add(Vector3.zero);
            for (int i = 0; i < K; i++)
            {
                float a = i * Mathf.PI * 2f / K, j = 0.72f + 0.28f * (((variant * 31 + i * 17) & 15) / 15f);
                b.V.Add(centre + ax * (Mathf.Cos(a) * rx * j) + az * (Mathf.Sin(a) * rz * j));
                b.N.Add(Vector3.up); b.C.Add(lc); b.U.Add(new Vector2(0.5f, 0.5f)); b.U1.Add(Vector3.zero);
            }
            for (int i = 0; i < K; i++) { b.T.Add(i0); b.T.Add(i0 + 1 + (i + 1) % K); b.T.Add(i0 + 1 + i); }
        }

        // ---- the kit: a readable mesh merged into the region's lit mesh, scaled per axis to the piece's box

        static readonly Dictionary<Mesh, (Vector3[] v, Vector3[] n, Color[] c, int[] t, Bounds b)> kitCache = new Dictionary<Mesh, (Vector3[], Vector3[], Color[], int[], Bounds)>();

        static void AppendKit(HlDressing.MeshB lit, Mesh m, Vector3 centre, Quaternion rot, Vector3 size, Color tint)
        {
            if (!kitCache.TryGetValue(m, out var k)) { k = (m.vertices, m.normals, m.colors, m.triangles, m.bounds); kitCache[m] = k; }
            var bs = k.b.size;
            var sc = new Vector3(bs.x > 1e-4f ? size.x / bs.x : 1f, bs.y > 1e-4f ? size.y / bs.y : 1f, bs.z > 1e-4f ? size.z / bs.z : 1f);
            int i0 = lit.V.Count; var lt = tint.linear;
            bool hasN = k.n != null && k.n.Length == k.v.Length, hasC = k.c != null && k.c.Length == k.v.Length;
            for (int i = 0; i < k.v.Length; i++)
            {
                lit.V.Add(centre + rot * Vector3.Scale(k.v[i] - k.b.center, sc));
                lit.N.Add(hasN ? (rot * new Vector3(k.n[i].x / sc.x, k.n[i].y / sc.y, k.n[i].z / sc.z)).normalized : Vector3.up);
                lit.C.Add(hasC ? k.c[i] : lt);
                lit.U.Add(Vector2.zero);
            }
            foreach (var t in k.t) lit.T.Add(i0 + t);
        }
    }

    // ---- HlDressing's side: the pieces of this build, the step-aside, the regions, the chunk ride and the trampled counters

    public sealed partial class HlDressing
    {
        /// The Undercity pieces this build draws (empty when the new layer is off or the district is not the Undercity).
        public readonly List<UcPiece> Uc = new List<UcPiece>();
        /// The new layer drew this build (UndercityDressing.On at Build).
        public bool UndercityOn => builtUc;
        /// Round 3: today's Undercity shop neon recoloured by shop kind in this build, and how many of those stayed pink (at most 1 a block);
        /// roof props and shutters over a mouth stepped aside (tests and the A/B read them).
        public int RecolouredSigns => ucTint.Count;
        public int OldPinkSigns { get; private set; }
        public int SteppedAsideRoofs { get; private set; }
        public int SteppedAsideShutters { get; private set; }
        public int TrampledCounters => trampledUc.Count;

        bool builtUc, builtUcLow, builtUcKit, builtUcFloor; int builtUcLook;   // builtUcLook: LookProfile.UcBuildStamp (District 1 pass)
        District ucFor; int ucSeed; List<UcPiece> ucCache; bool ucCacheLane;
        readonly HashSet<(Kind, Vector3)> ucHidden = new HashSet<(Kind, Vector3)>();
        readonly Dictionary<(Kind, Vector3), Color> ucTint = new Dictionary<(Kind, Vector3), Color>();
        /// The block an old sign counts in for the pink cap (48 m cells: about a city block with its streets).
        public const int PinkBlock = 48;

        /// An item as this build draws it: an old Undercity shop sign takes its shop kind's colour (round 3).
        Item UcTint(in Item it) { if (ucTint.Count == 0 || !ucTint.TryGetValue((it.Kind, it.Pos), out var c)) return it; var t = it; t.Colour = c; return t; }
        public Color DrawnColour(in Item it) => UcTint(it).Colour;
        readonly HashSet<int> trampledUc = new HashSet<int>();
        readonly List<int> ucCounters = new List<int>();
        readonly Dictionary<int, int> ucGroupRegion = new Dictionary<int, int>();

        bool UcHides(in Item it) => ucHidden.Count > 0 && ucHidden.Contains((it.Kind, it.Pos));
        /// True when the Undercity pass hides this item (an old shop neon stepping aside, a shutter over an open mouth); tests read it.
        public bool UcHidesItem(in Item it) => UcHides(it);

        // At Build, after Items and the boards: the pieces (placed once per district and seed), what steps aside, the spill candidates.
        void PlaceUndercity(District d, int seed)
        {
            Uc.Clear(); ucHidden.Clear(); ucTint.Clear(); pinkBlocks.Clear(); trampledUc.Clear(); ucCounters.Clear(); ucGroupRegion.Clear();
            OldPinkSigns = SteppedAsideRoofs = SteppedAsideShutters = 0;
            builtUc = UndercityDressing.On(d); builtUcLow = LookProfile.LowQuality; builtUcKit = LookProfile.UcKit; builtUcFloor = LookProfile.UcFloor; builtUcLook = LookProfile.UcBuildStamp;
            UndercityKitbash.Sync(builtUc && builtUcKit);   // ASSET-102: kr0's kitbash in the swap table (`look uckit`)
            if (!builtUc) { PlaceHousing(d); return; }
            if (!ReferenceEquals(ucFor, d) || ucSeed != seed || ucCache == null || ucCacheLane != LookProfile.UcLaneWires) { ucCache = UndercityPlan.Place(d, seed); ucFor = d; ucSeed = seed; ucCacheLane = LookProfile.UcLaneWires; }
            Uc.AddRange(ucCache);
            TallBlades(d);
            MouthKerbs(d);
            var mouths = new List<UcPiece>();
            for (int i = 0; i < Uc.Count; i++)
            {
                var p = Uc[i];
                if (UndercityDressing.OnRoof(p) && !ucGroupRegion.ContainsKey(p.Group)) ucGroupRegion[p.Group] = RegionOf(p.Pos);
                if (p.Shape == UcShape.Counter) ucCounters.Add(i);
                if (p.Shape == UcShape.MouthGlow) mouths.Add(p);
            }
            var lv = d.Level;
            foreach (var it in Items)
            {
                if (UndercityDressing.OldShopNeon(it, lv)) { TintOld(it, seed); continue; }
                // a shutter (and the tag on it) does not close an open shop mouth
                if ((it.Kind == Kind.Shutter || it.Kind == Kind.Graffiti) && BuildingKinds.BandOf(lv, it.Cx) == Band.Undercity && BehindMouth(it, mouths))
                { ucHidden.Add((it.Kind, it.Pos)); if (it.Kind == Kind.Shutter) SteppedAsideShutters++; }
            }
            // V3: a tag painted on a shutter that stepped aside for a mouth goes with it (it would hang 0.38 m off the wall)
            if (SteppedAsideShutters > 0)
            {
                var drawn = new List<Item>(); foreach (var it in Items) if (it.Kind == Kind.Shutter && !it.Hidden && !ucHidden.Contains((it.Kind, it.Pos))) drawn.Add(it);
                foreach (var it in Items)
                    if (it.Kind == Kind.Graffiti && !it.Hidden && !ucHidden.Contains((it.Kind, it.Pos)) && OnShutter(Items, it) && !OnShutter(drawn, it)) ucHidden.Add((it.Kind, it.Pos));
            }
            // the Undercity's view of the spill candidates is a copy: SpillItems stays the boards layer's (Items plus the lit board faces)
            ucSpill = new List<Item>(SpillItems);
            ucSpill.RemoveAll(it => ucHidden.Contains((it.Kind, it.Pos)));
            for (int i = 0; i < ucSpill.Count; i++) ucSpill[i] = UcTint(ucSpill[i]);
            PlaceHousing(d);   // pass B: the housing kit (UndercityHousingView), after pass A's pieces (a storefront steps aside for a shop mouth)
            foreach (var p in Uc)
            {
                if (!p.IsSign || !p.Lit) continue;
                bool jut = p.Shape == UcShape.SignBlade || p.Shape == UcShape.SignBladeStack;
                ucSpill.Add(new Item { Kind = jut ? Kind.BladeSign : Kind.VerticalSign, Chunk = p.Chunk, Pos = p.Pos, Size = p.Size, Dir = p.Dir, Colour = UndercityPlan.ColourOf(p.Colour), Cx = p.Cx, Cy = p.Cy, Cz = p.Cz });
            }
        }

        // Tuning rounds 1 and 3: blades drawn BladeMin to BladeMax (6 to 9 m) tall where the wall has room, bottom and proud kept, top under
        // the wall's top (it may pass the plan's 10 m blade band top: orchestrator round 3). A view copy of the piece: UndercityPlan's list (and its tests) are unchanged.
        void TallBlades(District d)
        {
            var g = d.Grid;
            for (int i = 0; i < Uc.Count; i++)
            {
                var p = Uc[i];
                if (p.Shape != UcShape.SignBlade && p.Shape != UcShape.SignBladeStack) continue;
                int wall = 0; while (p.Cy + wall < g.H && g.Get(p.Cx, p.Cy + wall, p.Cz) != 0) wall++;
                float bottom = p.Bottom, top = Mathf.Min(p.Floor + wall - 0.3f, bottom + UndercityDressing.BladeMax);
                float h = top - bottom;
                if (h <= p.Size.y) continue;
                h = Mathf.Max(h, Mathf.Min(UndercityDressing.BladeMin, h));
                p.Size.y = h; p.Pos.y = bottom + h * 0.5f;
                Uc[i] = p;
            }
        }

        // Tuning round 2: a mouth's warm pool stops at the kerb. The view copy's Proud (0.03 as placed, unused by the mesh) carries the
        // kerb in metres; an alley narrower than the lane keeps SpillDeep.
        void MouthKerbs(District d)
        {
            for (int i = 0; i < Uc.Count; i++)
            {
                var p = Uc[i];
                if (p.Shape != UcShape.MouthGlow) continue;
                float kerb = UndercityPlan.Kerb(FreeRun(d.Grid, p.Cx, p.Cy, p.Cz, p.Dir));
                p.Proud = Mathf.Min(UndercityDressing.SpillDeep, kerb);
                Uc[i] = p;
            }
        }

        readonly HashSet<long> pinkBlocks = new HashSet<long>();
        // One colour per building by shop kind (food 35, repair 25, bar 30, crew 10: UndercityPlan.ShopOf); a crew sign stays pink only if
        // its block has none yet, else it goes violet.
        void TintOld(in Item it, int seed)
        {
            uint h = it.Bkey != 0 ? Hash((int)it.Bkey, (int)(it.Bkey >> 32), 41, 0, seed) : Hash(it.Cx, it.Cy, it.Cz, 41, seed);
            var role = UndercityPlan.ShopColour(UndercityPlan.ShopOf(h), h >> 8);
            if (role == UcColour.Crew)
            {
                long block = ((long)(it.Cx / PinkBlock) << 32) | (uint)(it.Cz / PinkBlock);
                if (pinkBlocks.Add(block)) OldPinkSigns++; else role = UcColour.Bar;
            }
            ucTint[(it.Kind, it.Pos)] = UndercityPlan.ColourOf(role);
        }

        static bool BehindMouth(in Item it, List<UcPiece> mouths)
        {
            foreach (var m in mouths)
            {
                if (m.Dir != it.Dir || m.Cy != it.Cy) continue;
                float plane = it.Dir < 2 ? Mathf.Abs(m.Pos.x - it.Pos.x) : Mathf.Abs(m.Pos.z - it.Pos.z);
                float along = it.Dir < 2 ? Mathf.Abs(m.Pos.z - it.Pos.z) : Mathf.Abs(m.Pos.x - it.Pos.x);
                if (plane < 1f && along < 2.8f + 1.7f) return true;
            }
            return false;
        }

        int UcRegion(in UcPiece p) => UndercityDressing.OnRoof(p) && ucGroupRegion.TryGetValue(p.Group, out var k) ? k : RegionOf(p.Pos);

        void UcRegionKeys(HashSet<int> keys) { foreach (var p in Uc) keys.Add(UcRegion(p)); HousingRegionKeys(keys); }

        bool UcDraws(int i, int region, int chunk)
        {
            var p = Uc[i];
            if (p.Shape == UcShape.Counter && trampledUc.Contains(i)) return false;
            if (OnGate(p.Pos)) return false;   // Undercity pass C: a skinned gateway carries no pass A piece (UndercityKitView)
            if (chunk == 0) return UcRegion(p) == region && !gone.Contains(p.Chunk) && (p.Chunk2 == 0 || !gone.Contains(p.Chunk2));
            return p.Chunk == chunk && p.Band != UcBand.Line && !gone.Contains(p.Chunk);
        }

        // Into the region's (or the falling chunk's) lit, neon and halo builders, before they are emitted.
        void DrawUndercity(int region, int chunk)
        {
            DrawHousing(region, chunk);
            if (!builtUc || Uc.Count == 0) return;
            var font = UndercityPlan.Font;
            for (int i = 0; i < Uc.Count; i++)
                if (UcDraws(i, region, chunk)) UndercityDressing.Draw(Uc[i], font, lit, neon, halo, builtUcLow);
        }

        // A chunk broke or let go: the regions holding its pieces (or a line tied to it) are rebuilt without them.
        void UcTake(int chunk)
        {
            foreach (var p in Uc) if (p.Chunk == chunk || p.Chunk2 == chunk) dirtyRegions.Add(UcRegion(p));
            HousingTake(chunk);
        }

        // The neon pools (day to night, HlNeonSpill switches them): the new blade and roof signs stand in for the old ones that stepped aside.
        void UcPools(HashSet<int> used)
        {
            if (!builtUc) return;
            foreach (var p in Uc)
            {
                if (lights.Count >= MaxLights) break;
                if (!p.Lit || (p.Band != UcBand.Blade && p.Band != UcBand.Roof) || p.Dir < 0) continue;
                int cell = ((int)p.Pos.x / 40) * 100 + (int)p.Pos.z / 40;
                if (!used.Add(cell)) continue;
                var go = new GameObject("neon pool");
                go.transform.SetParent(transform, false);
                go.transform.position = p.Pos + p.Normal * 3f;
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = UndercityPlan.ColourOf(p.Colour); l.range = 20f; l.intensity = 2.4f; l.shadows = LightShadows.None;
                l.enabled = false;
                lights.Add(l); lightChunks.Add(p.Chunk);
            }
        }

        // A counter at the wall foot is trampled like a crate: its region is rebuilt without it, with the same dust puff.
        void TickUndercity(Vector3 mechFeet)
        {
            if (!builtUc) return;
            for (int k = 0; k < ucCounters.Count; k++)
            {
                int i = ucCounters[k];
                if (trampledUc.Contains(i)) continue;
                var p = Uc[i];
                if (Mathf.Abs(mechFeet.x - p.Pos.x) > 6f || Mathf.Abs(mechFeet.z - p.Pos.z) > 6f || gone.Contains(p.Chunk)) continue;
                if (!Tramples(mechFeet, new Item { Pos = p.Pos, Size = p.Size })) continue;
                trampledUc.Add(i); dirtyRegions.Add(UcRegion(p));
                Trampled?.Invoke(p.Pos);
            }
        }

        /// Tramples the counter at index i of Uc (tests; the mech does it through Tick).
        public bool TrampleCounter(int i)
        {
            if (i < 0 || i >= Uc.Count || Uc[i].Shape != UcShape.Counter || !trampledUc.Add(i)) return false;
            dirtyRegions.Add(UcRegion(Uc[i]));
            return true;
        }
    }
}
