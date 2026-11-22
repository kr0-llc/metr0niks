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
    // fields, tube rings, ASSET-101 glyphs, shop-mouth glow, cables: the solid flag, SignGlyphs) and the halo material (sign halos, sign-lit
    // puddles, the warm spill in front of a mouth). +0 materials, +0 textures, and no new renderer outside a region that has none.
    // Each piece rides its Chunk like HlDressing's signs (falls with its wall or roof, goes when it lands or breaks); a line snaps when
    // either end goes; a counter is trampled like a crate (its region is rebuilt without it).
    //
    // The kit swap point (kr0's Undercity kit, later): Kit, keyed by UcShape, each entry an array of meshes picked by UcPiece.Variant.
    // An empty table (today) draws the placeholder boxes below. A kit mesh is authored in metres around its box centre, +z out of the wall
    // (+y up), and is scaled per axis to the piece's Size (roof clutter: x and z the footprint, turned 0 or 180 degrees by Variant). It must be
    // readable (Read/Write on import): it is merged into the region's lit mesh, so a kit adds no draw. Its vertex colours are kept when it has
    // them, else it takes the piece's role colour. It replaces the body only: signs keep their glow face, ring and glyphs, MouthGlow its glow,
    // and lines and puddles are always procedural.
    public static class UndercityDressing
    {
        // ---- the swap point

        /// Shape to meshes: kit[Shape][Variant % count]. Fill it before the district is built (or call HlDressing.Rebuild after).
        public static readonly Dictionary<UcShape, Mesh[]> Kit = new Dictionary<UcShape, Mesh[]>();

        /// The kit mesh a piece takes, or null for the placeholder.
        public static Mesh KitMesh(in UcPiece p)
        {
            if (p.Band == UcBand.Line || p.Shape == UcShape.Puddle) return null;
            if (!Kit.TryGetValue(p.Shape, out var arr) || arr == null || arr.Length == 0) return null;
            var m = arr[p.Variant % arr.Length];
            return m != null && m.isReadable ? m : null;
        }

        // ---- look values (vertex colour gains on the neon material, whose _Intensity is 2.4 at night: HlDressing.SetSignLevel)

        /// Sign glyphs and rings take the role colour as is; the field behind them is a dim wash of it; a shop mouth's warm glow stays
        /// under the bloom threshold (2.4 x 0.42 = 1.0) with a darker inner band; puddles and the mouth's street spill are flat halo bands.
        public const float FieldGain = 0.6f, CoreCream = 0.6f, MouthGain = 0.42f, MouthInner = 0.24f, PuddleOuter = 0.35f, PuddleInner = 0.35f, SpillOuter = 0.3f, SpillInner = 0.22f, BulbGain = 0.9f;
        /// The stall glow read from the chase camera (tuning round 1): a warm floor patch on the neon material (shows by day too), centred
        /// FloorSpillOut metres out; the counter top and the awning's underside in the glow colour; the awning drawn AwningDepth deep and the
        /// counter set back CounterBack from its placed depth.
        public const float FloorSpillOut = 2.4f, FloorOuter = 0.42f, FloorInner = 0.6f, CounterTop = 0.5f, AwningUnder = 0.4f, AwningDepth = 0.6f, CounterBack = 0.5f;
        /// By day the neon material keeps at least this share of its night glow while the new layer is on (bright fills in daylight).
        public const float DaySignFloor = 0.8f;
        /// Blades are drawn 5 to 8 m tall where the wall has room (bottom kept, top at most BladeHi over the street and under the wall top).
        public const float BladeMin = 5f, BladeMax = 8f;
        public const float HaloGrow = 1.6f, Lift = 0.04f;
        public static readonly Color BodyInk = HlPalette.Hex("1d1b2c"), FrameInk = HlPalette.Hex("2c2d42"), Cable = HlPalette.Hex("15121e"), Cream = HlPalette.Hex("f2eeff");
        static readonly string[] Plaster = { "8a6a58", "6a6a80", "7a7f9c", "a8786f", "4f6a64", "9a8fb0" };
        static readonly string[] Tanks = { "6f7da0", "5f6688", "7a5a48", "8d90a8" };
        static readonly string[] Goods = { "c8a878", "8a6a58", "6f7da0", "a8786f", "5f8c76", "cfc4ad" };
        static readonly string[] Cloth = { "cfc4ad", "9a8fb0", "a8786f", "6f7da0", "c8a878", "ff8fb8" };
        static Color H(string hex) => HlPalette.Hex(hex);

        // ---- what the new layer replaces

        /// The new layer draws in this district: `look undercity` on and the district is the Undercity.
        public static bool On(District d) => LookProfile.Undercity && d != null && d.Level != null && d.Level.Profile == ProfileId.Undercity;

        /// Today's Undercity shop neon (blade, fascia and vertical signs; not a megacorp face) steps aside for the new signs.
        /// Tuning round 1 (orchestrator, 2026-11-22: "on" must beat "off" at the play camera, more and bigger neon, not less): today's big
        /// Undercity shop neon stays (KeepOldNeon); only the roof props and a shutter over an open mouth step aside.
        public const bool KeepOldNeon = true;
        public static bool StepsAside(in HlDressing.Item it, RaidLevel lv)
            => !KeepOldNeon && lv != null && (it.Kind == HlDressing.Kind.BladeSign || it.Kind == HlDressing.Kind.FasciaSign || (it.Kind == HlDressing.Kind.VerticalSign && !it.Ad))
               && BuildingKinds.BandOf(lv, it.Cx) == Band.Undercity;

        /// Today's Undercity roof props step aside for the new roof clutter.
        public static bool RoofStepsAside(in HlDressing.Roof r, RaidLevel lv) => lv != null && BuildingKinds.BandOf(lv, Mathf.FloorToInt(r.Pos.x)) == Band.Undercity;

        /// Quality low drops the puddles, the mouth spill and the roof lines (and the flicker: SignGlyphs.FlickerAlpha).
        public static bool Drawn(in UcPiece p, bool low) => !(low && (p.Shape == UcShape.Puddle || p.Band == UcBand.Line));

        /// The roof shapes merge per roof (UcPiece.Group): one region holds a whole roof's clutter and frame.
        public static bool OnRoof(in UcPiece p) => p.Band == UcBand.RoofClutter || p.Band == UcBand.Roof;

        // ---- meshing

        internal static void Draw(in UcPiece p, UndercityPlan.UcGlyphSet glyphs, HlDressing.MeshB lit, HlDressing.MeshB neon, HlDressing.MeshB halo, bool low)
        {
            if (!Drawn(p, low)) return;
            var col = UndercityPlan.ColourOf(p.Colour);
            float alpha = SignGlyphs.FlickerAlpha(p.Flicker, p.Variant, low);
            int dead = SignGlyphs.DeadIndex(p, low); float deadA = SignGlyphs.DeadAlpha(p.Variant);
            float phase = (p.Variant % 64) / 64f;
            var core = Color.Lerp(col, Cream, CoreCream);   // glyph strokes: a cream core over the lit field (the old sign panel's look 7 core)
            var kit = KitMesh(p);
            if (p.Band == UcBand.Line) { Line(p, lit, neon); return; }
            if (p.Shape == UcShape.Puddle) { Puddle(halo, p.Pos, p.Dir, p.Size.x, p.Size.z, col, PuddleOuter, PuddleInner, p.Variant, phase); return; }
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
                        SignGlyphs.Ring(neon, fc + n * 0.01f, right, up, n, w - 0.06f, h - 0.06f, tube, cut, col, alpha);
                        SignGlyphs.Run(neon, glyphs, p.Glyphs, fc + n * 0.016f, right, up, n, w - 0.06f - 4f * tube - cut, h * 0.62f, false, core, alpha, dead, deadA);
                        halo.Quad(fc + n * 0.1f, rot, new Vector3(w + HaloGrow, h + HaloGrow, 0f), col, Unit, phase);
                        break;
                    }
                case UcShape.StateNotice:
                    {
                        // white on red, unlit: on the lit material (no glow, no flicker, no halo)
                        Body(lit, kit, p, rot, UndercityPlan.ColourOf(UcColour.StateRed));
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.006f);
                        lit.Box(fc, rot, new Vector3(p.Size.x * 0.86f, p.Size.y * 0.12f, 0.01f), Cream * 0.9f);
                        SignGlyphs.Run(lit, glyphs, p.Glyphs, fc - up * (p.Size.y * 0.12f) + n * 0.008f, right, up, n, p.Size.x * 0.8f, p.Size.y * 0.66f, true, Cream, 1f);
                        break;
                    }
                case UcShape.SignArrow:
                    {
                        Body(lit, kit, p, rot, BodyInk);
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.012f);
                        float w = p.Size.x, h = p.Size.y, tube = Mathf.Clamp(h * 0.06f, 0.035f, 0.07f), x = w * 0.5f - tube, y = h * 0.5f - tube, hd = h * 0.45f;
                        float s = (p.Variant & 1) == 0 ? 1f : -1f;     // points along the wall, either way
                        Vector3 P(float px, float py) => fc + n * 0.01f + right * (px * s) + up * py;
                        var pts = new[] { P(-x, -y * 0.55f), P(x - hd, -y * 0.55f), P(x - hd, -y), P(x, 0f), P(x - hd, y), P(x - hd, y * 0.55f), P(-x, y * 0.55f) };
                        SignGlyphs.SolidQuad(neon, fc - right * (hd * 0.5f * s), right, up, n, w - hd - 0.06f, h * 0.55f, col * FieldGain, alpha);
                        for (int i = 0; i < pts.Length; i++) SignGlyphs.Tube(neon, pts[i], pts[(i + 1) % pts.Length], n, tube, col, alpha);
                        SignGlyphs.Run(neon, glyphs, p.Glyphs, fc + n * 0.016f - right * (hd * 0.5f * s), right, up, n, w - hd - 4f * tube, h * 0.42f, false, core, alpha, dead, deadA);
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
                            foreach (float sy in new[] { -0.5f, 0.5f }) lit.Box(back + up * (h * sy), rot, new Vector3(w, bar, d), FrameInk);
                            for (int i = 0; i <= 4; i++) lit.Box(back + right * ((i / 4f - 0.5f) * w), rot, new Vector3(bar, h, d), FrameInk);
                            lit.Box(back, rot, new Vector3(w, bar * 0.6f, d * 0.5f), FrameInk);
                        }
                        var fc = p.Pos + n * (p.Size.z * 0.5f + 0.01f);
                        SignGlyphs.Run(neon, glyphs, p.Glyphs, fc, right, up, n, w * 0.9f, h * 0.7f, false, col, alpha, dead, deadA);
                        halo.Quad(fc + n * 0.1f, rot, new Vector3(w + HaloGrow, h + HaloGrow, 0f), col, Unit, phase);
                        break;
                    }
                case UcShape.SignBlade:
                case UcShape.SignBladeStack:
                    Blade(p, kit, glyphs, lit, neon, halo, rot, col, alpha, dead, deadA, phase);
                    break;
                case UcShape.RoofFrame:
                    Frame(p, kit, glyphs, lit, neon, halo, rot, right, col, alpha, dead, deadA, phase);
                    break;
                case UcShape.MouthGlow:
                    {
                        // the lit interior, a darker band low in it (the room behind the counter), two shelves, the jambs and the lintel
                        var warm = col; float w = p.Size.x, h = p.Size.y;
                        SignGlyphs.SolidQuad(neon, p.Pos, right, up, n, w, h, warm * MouthGain, 2f);
                        SignGlyphs.SolidQuad(neon, p.Pos + n * 0.006f - up * (h * 0.27f), right, up, n, w * 0.9f, h * 0.42f, warm * MouthInner, 2f);
                        foreach (float sy in new[] { 0.12f, 0.3f }) lit.Box(p.Pos + n * 0.04f + up * (h * sy), rot, new Vector3(w * 0.78f, 0.07f, 0.06f), FrameInk);
                        if (kit != null) Body(lit, kit, p, rot, FrameInk);
                        else
                        {
                            lit.Box(p.Pos + n * 0.1f + up * (h * 0.5f + 0.15f), rot, new Vector3(w + 0.5f, 0.3f, 0.22f), FrameInk);
                            foreach (float sx in new[] { -0.5f, 0.5f }) lit.Box(p.Pos + n * 0.08f + right * ((w * 0.5f + 0.1f) * Mathf.Sign(sx)), rot, new Vector3(0.2f, h, 0.18f), FrameInk);
                        }
                        // the warm spill on the street in front of the mouth (two flat bands, halo material)
                        var spillAt = new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * FloorSpillOut;
                        FloorPatch(neon, spillAt, p.Dir, w * 1.15f, 3f, warm, FloorOuter, FloorInner, (byte)(p.Variant ^ 0x5A));
                        if (!low) Puddle(halo, spillAt + Vector3.up * 0.01f, p.Dir, w * 1.1f, 2.6f, warm, SpillOuter, SpillInner, (byte)(p.Variant ^ 0x33), phase);
                        break;
                    }
                case UcShape.Counter:
                    {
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

        static void Body(HlDressing.MeshB lit, Mesh kit, in UcPiece p, Quaternion rot, Color c)
        {
            if (kit != null) { AppendKit(lit, kit, p.Pos, rot, p.Size, c); return; }
            lit.Box(p.Pos, rot, p.Size, c);
        }

        // A blade (or a 3-blade stack) square to the wall: two arms from the wall, the panel past them, a face, ring and vertical glyph run
        // on each side, a halo each side.
        static void Blade(in UcPiece p, Mesh kit, UndercityPlan.UcGlyphSet glyphs, HlDressing.MeshB lit, HlDressing.MeshB neon, HlDressing.MeshB halo, Quaternion rot, Color col, float alpha, int dead, float deadA, float phase)
        {
            var n = p.Normal; var up = Vector3.up; var side = rot * Vector3.right;
            float gap = Mathf.Min(0.25f, p.Size.z * 0.25f), depth = p.Size.z - gap, thick = Mathf.Min(p.Size.x, 0.35f);
            var wallAt = p.Pos - n * (p.Size.z * 0.5f);
            var panel = wallAt + n * (gap + depth * 0.5f);
            foreach (float sy in new[] { -0.36f, 0.36f })
                lit.Box(wallAt + n * (gap * 0.5f + 0.15f) + up * (p.Size.y * sy), rot, new Vector3(0.12f, 0.12f, gap + 0.3f), FrameInk);
            int parts = p.Shape == UcShape.SignBladeStack ? 3 : 1;
            float space = 0.18f, ph = (p.Size.y - space * (parts - 1)) / parts;
            for (int k = 0; k < parts; k++)
            {
                var c = panel + up * ((parts - 1) * 0.5f - k) * (ph + space);
                var sz = new Vector3(thick, ph, depth);
                if (kit != null) AppendKit(lit, kit, c, rot, sz, BodyInk); else lit.Box(c, rot, sz, BodyInk);
                int[] ids = parts == 1 ? p.Glyphs : (p.Glyphs != null && k < p.Glyphs.Length ? new[] { p.Glyphs[k] } : null);
                int dk = parts == 1 ? dead : (dead == k ? 0 : -1);
                float tube = Mathf.Clamp(depth * 0.07f, 0.035f, 0.07f);
                foreach (float s in new[] { 1f, -1f })
                {
                    var fn = side * s; var fr = SignGlyphs.RightOf(fn);
                    var fc = c + fn * (thick * 0.5f + 0.012f);
                    SignGlyphs.SolidQuad(neon, fc, fr, up, fn, depth - 0.06f, ph - 0.06f, col * FieldGain, alpha);
                    SignGlyphs.Ring(neon, fc + fn * 0.01f, fr, up, fn, depth - 0.06f, ph - 0.06f, tube, 0f, col, alpha);
                    SignGlyphs.Run(neon, glyphs, ids, fc + fn * 0.016f, fr, up, fn, depth - 4f * tube, ph - 4f * tube, true, Color.Lerp(col, Cream, CoreCream), alpha, dk, deadA);
                    halo.Quad(fc + fn * 0.1f, Quaternion.LookRotation(fn, up), new Vector3(depth + HaloGrow, ph + HaloGrow, 0f), col, Unit, phase);
                }
            }
        }

        // A roof frame (ASSET-100 sign kit frame 8): legs and a braced rail from the roof to the panel, the panel facing the street below.
        static void Frame(in UcPiece p, Mesh kit, UndercityPlan.UcGlyphSet glyphs, HlDressing.MeshB lit, HlDressing.MeshB neon, HlDressing.MeshB halo, Quaternion rot, Vector3 right, Color col, float alpha, int dead, float deadA, float phase)
        {
            var n = p.Normal; var up = Vector3.up; var along = rot * Vector3.right;
            float w = p.Size.x, h = p.Size.y, bottom = p.Bottom, legH = Mathf.Max(0.2f, bottom - p.Base);
            int legs = w > 9f ? 3 : 2;
            var foot = new Vector3(p.Pos.x, p.Base, p.Pos.z);
            for (int i = 0; i < legs; i++)
            {
                float a = legs == 1 ? 0f : (i / (legs - 1f) - 0.5f) * (w - 0.6f);
                lit.Box(foot + along * a + up * (legH * 0.5f) - n * 0.1f, rot, new Vector3(0.22f, legH, 0.22f), FrameInk);
                lit.Box(foot + along * a + up * (legH * 0.45f) - n * 0.9f, rot * Quaternion.Euler(-Mathf.Atan2(0.8f, legH) * Mathf.Rad2Deg, 0f, 0f), new Vector3(0.16f, legH, 0.16f), FrameInk);   // the back strut
            }
            if (legH > 1.2f)
            {
                lit.Box(foot + up * (legH * 0.5f) - n * 0.1f, rot, new Vector3(w - 0.4f, 0.16f, 0.16f), FrameInk);
                float diag = Mathf.Sqrt((w - 0.6f) * (w - 0.6f) / (legs - 1f) / (legs - 1f) + legH * legH * 0.25f);
                for (int i = 0; i + 1 < legs; i++)
                {
                    float a0 = (i / (legs - 1f) - 0.5f) * (w - 0.6f), a1 = ((i + 1) / (legs - 1f) - 0.5f) * (w - 0.6f);
                    var c = foot + along * ((a0 + a1) * 0.5f) + up * (legH * 0.75f) - n * 0.1f;
                    float ang = Mathf.Atan2(legH * 0.5f, a1 - a0) * Mathf.Rad2Deg;
                    lit.Box(c, rot * Quaternion.Euler(0f, 0f, ((i & 1) == 0 ? ang : -ang)), new Vector3(diag, 0.15f, 0.15f), FrameInk);
                }
            }
            Body(lit, kit, p, rot, BodyInk);
            var fc = p.Pos + n * (p.Size.z * 0.5f + 0.012f);
            float tube = Mathf.Clamp(h * 0.04f, 0.06f, 0.14f);
            SignGlyphs.SolidQuad(neon, fc, right, up, n, w - 0.1f, h - 0.1f, col * FieldGain, alpha);
            SignGlyphs.Ring(neon, fc + n * 0.01f, right, up, n, w - 0.1f, h - 0.1f, tube, 0f, col, alpha);
            SignGlyphs.Run(neon, glyphs, p.Glyphs, fc + n * 0.016f, right, up, n, w - 6f * tube, h * 0.6f, false, Color.Lerp(col, Cream, CoreCream), alpha, dead, deadA);
            halo.Quad(fc + n * 0.15f, rot, new Vector3(w + HaloGrow * 2f, h + HaloGrow * 2f, 0f), col, Unit, phase);
        }

        // Roof clutter, one mesh each (a roof's pieces share a region, so they merge into its lit mesh): a water tank on legs, a roof shack
        // with a lit door, an antenna cluster, a dish. Gauge 0.15 m at the least.
        static void RoofClutter(in UcPiece p, Mesh kit, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            var yaw = Quaternion.Euler(0f, (p.Variant & 1) * 180f, 0f);
            var s = p.Size; var f = new Vector3(p.Pos.x, p.Floor, p.Pos.z); var up = Vector3.up;
            if (kit != null) { AppendKit(lit, kit, p.Pos, yaw, s, H(Plaster[p.Variant % Plaster.Length])); return; }
            var dark = FrameInk; var id = yaw;
            Vector3 L(float x, float y, float z) => f + yaw * new Vector3(x, y, z);
            switch (p.Shape)
            {
                case UcShape.WaterTank:
                    {
                        float legH = 1.6f, tankH = Mathf.Max(1.2f, s.y - legH - 0.5f), r = s.x * 0.5f - 0.25f;
                        foreach (float lx in new[] { -r, r }) foreach (float lz in new[] { -r, r }) lit.Box(L(lx, legH * 0.5f, lz), id, new Vector3(0.2f, legH, 0.2f), dark);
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
                default:   // Dish
                    {
                        lit.Box(L(0f, 0.35f, 0f), id, new Vector3(s.x * 0.6f, 0.7f, s.z * 0.6f), dark);
                        lit.Box(L(0f, 1.2f, 0f), id, new Vector3(0.2f, 1.4f, 0.2f), dark);
                        lit.Box(L(0f, s.y - 0.6f, 0.2f), id * Quaternion.Euler(-40f, 0f, 0f), new Vector3(s.x - 0.1f, 0.16f, s.z - 0.1f), H("cfc4ad"));
                        lit.Box(L(0f, s.y - 0.25f, 0.75f), id * Quaternion.Euler(-40f, 0f, 0f), new Vector3(0.15f, 0.15f, 1.1f), dark);
                        break;
                    }
            }
        }

        public const int LineSegments = 10;
        /// A point on a line's sag: Pos to End, dropping Sag at the middle.
        public static Vector3 LineAt(in UcPiece p, float t) => Vector3.Lerp(p.Pos, p.End, t) + Vector3.down * (p.Sag * 4f * t * (1f - t));

        // A cable or laundry line between two roofs: the wire on the neon material with the Line flag (gauge at least 0.15 m; no outline
        // past SignGlyphs.LineFar), and on a laundry line, cloths hanging every metre or so on the lit material.
        static void Line(in UcPiece p, HlDressing.MeshB lit, HlDressing.MeshB neon)
        {
            float g = Mathf.Max(p.Size.x, UndercityPlan.LineGauge);
            for (int i = 0; i < LineSegments; i++)
            {
                var a = LineAt(p, i / (float)LineSegments); var b = LineAt(p, (i + 1f) / LineSegments);
                var d = b - a; float len = d.magnitude; if (len < 1e-3f) continue;
                SignGlyphs.SolidBox(neon, (a + b) * 0.5f, Quaternion.LookRotation(d / len, Vector3.up), new Vector3(g, g, len + g * 0.5f), Cable, 2f, SignGlyphs.Line);
            }
            if (p.Shape != UcShape.LaundryLine) return;
            var flat = p.End - p.Pos; flat.y = 0f; float span = flat.magnitude; if (span < 2f) return;
            var rot = Quaternion.LookRotation(Vector3.Cross(flat / span, Vector3.up), Vector3.up);   // a cloth faces across the line
            int k = Mathf.Clamp(Mathf.FloorToInt(span / 1.1f) - 1, 1, 24);
            for (int i = 1; i <= k; i++)
            {
                uint h = HlDressing.Hash(p.Cx, p.Cz, i, p.Variant, 77);
                if ((h & 3) == 0) continue;   // a gap now and then
                float t = i / (k + 1f), cw = 0.5f + ((h >> 2) & 3) * 0.12f, ch = 0.55f + ((h >> 4) & 3) * 0.14f;
                var at = LineAt(p, t);
                lit.Box(at - Vector3.up * (ch * 0.5f + g * 0.5f), rot * Quaternion.Euler(0f, 90f, 0f), new Vector3(cw, ch, 0.04f), H(Cloth[(h >> 6) % (uint)Cloth.Length]));
            }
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

        // A warm floor patch on the neon material (solid flag, opaque): two bands, one value step, lying just over the street.
        static void FloorPatch(HlDressing.MeshB neon, Vector3 at, int dir, float along, float outw, Color c, float outer, float inner, byte variant)
        {
            var n = dir < 0 ? Vector3.forward : HlDressing.Outward(dir); var side = new Vector3(-n.z, 0f, n.x);
            SolidPoly(neon, at, side, n, along * 0.5f, outw * 0.5f, c * outer, variant);
            SolidPoly(neon, at + Vector3.up * 0.006f, side, n, along * 0.32f, outw * 0.3f, Color.Lerp(c, Cream, 0.4f) * inner, (byte)(variant * 7 + 3));   // a paler core
        }

        static void SolidPoly(HlDressing.MeshB b, Vector3 centre, Vector3 ax, Vector3 az, float rx, float rz, Color c, byte variant)
        {
            while (b.U1.Count < b.V.Count) b.U1.Add(Vector3.zero);
            const int K = 9;
            int i0 = b.V.Count; var lc = c.linear; lc.a = 2f; var u1 = new Vector3(0f, 0f, SignGlyphs.Decal);
            b.V.Add(centre); b.N.Add(Vector3.up); b.C.Add(lc); b.U.Add(Vector2.zero); b.U1.Add(u1);
            for (int i = 0; i < K; i++)
            {
                float a = i * Mathf.PI * 2f / K, j = 0.78f + 0.22f * (((variant * 31 + i * 17) & 15) / 15f);
                b.V.Add(centre + ax * (Mathf.Cos(a) * rx * j) + az * (Mathf.Sin(a) * rz * j));
                b.N.Add(Vector3.up); b.C.Add(lc); b.U.Add(Vector2.zero); b.U1.Add(u1);
            }
            for (int i = 0; i < K; i++) { b.T.Add(i0); b.T.Add(i0 + 1 + (i + 1) % K); b.T.Add(i0 + 1 + i); }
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
        /// Today's Undercity shop neon items and roof props stepped aside in this build (tests and the A/B read them).
        public int SteppedAsideSigns { get; private set; }
        public int SteppedAsideRoofs { get; private set; }
        public int SteppedAsideShutters { get; private set; }
        public int TrampledCounters => trampledUc.Count;

        bool builtUc, builtUcLow;
        District ucFor; int ucSeed; List<UcPiece> ucCache;
        readonly HashSet<(Kind, Vector3)> ucHidden = new HashSet<(Kind, Vector3)>();
        readonly HashSet<int> trampledUc = new HashSet<int>();
        readonly List<int> ucCounters = new List<int>();
        readonly Dictionary<int, int> ucGroupRegion = new Dictionary<int, int>();

        bool UcHides(in Item it) => ucHidden.Count > 0 && ucHidden.Contains((it.Kind, it.Pos));

        // At Build, after Items and the boards: the pieces (placed once per district and seed), what steps aside, the spill candidates.
        void PlaceUndercity(District d, int seed)
        {
            Uc.Clear(); ucHidden.Clear(); trampledUc.Clear(); ucCounters.Clear(); ucGroupRegion.Clear();
            SteppedAsideSigns = SteppedAsideRoofs = SteppedAsideShutters = 0;
            builtUc = UndercityDressing.On(d); builtUcLow = LookProfile.LowQuality;
            if (!builtUc) return;
            if (!ReferenceEquals(ucFor, d) || ucSeed != seed || ucCache == null) { ucCache = UndercityPlan.Place(d, seed); ucFor = d; ucSeed = seed; }
            Uc.AddRange(ucCache);
            TallBlades(d);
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
                if (UndercityDressing.StepsAside(it, lv)) { ucHidden.Add((it.Kind, it.Pos)); SteppedAsideSigns++; continue; }
                // a shutter (and the tag on it) does not close an open shop mouth
                if ((it.Kind == Kind.Shutter || it.Kind == Kind.Graffiti) && BuildingKinds.BandOf(lv, it.Cx) == Band.Undercity && BehindMouth(it, mouths))
                { ucHidden.Add((it.Kind, it.Pos)); if (it.Kind == Kind.Shutter) SteppedAsideShutters++; }
            }
            SpillItems.RemoveAll(it => ucHidden.Contains((it.Kind, it.Pos)));
            foreach (var p in Uc)
            {
                if (!p.IsSign || !p.Lit) continue;
                bool jut = p.Shape == UcShape.SignBlade || p.Shape == UcShape.SignBladeStack;
                SpillItems.Add(new Item { Kind = jut ? Kind.BladeSign : Kind.VerticalSign, Chunk = p.Chunk, Pos = p.Pos, Size = p.Size, Dir = p.Dir, Colour = UndercityPlan.ColourOf(p.Colour), Cx = p.Cx, Cy = p.Cy, Cz = p.Cz });
            }
        }

        // Tuning round 1: blades drawn BladeMin to BladeMax tall (the old 6 to 10 m signs' scale), bottom kept, top under BladeHi over the street
        // and under the wall's top. A view copy of the piece: UndercityPlan's list (and its tests) are unchanged.
        void TallBlades(District d)
        {
            var g = d.Grid;
            for (int i = 0; i < Uc.Count; i++)
            {
                var p = Uc[i];
                if (p.Shape != UcShape.SignBlade && p.Shape != UcShape.SignBladeStack) continue;
                int wall = 0; while (p.Cy + wall < g.H && g.Get(p.Cx, p.Cy + wall, p.Cz) != 0) wall++;
                float bottom = p.Bottom, top = Mathf.Min(p.Floor + UndercityPlan.BladeHi, p.Floor + wall - 0.3f, bottom + UndercityDressing.BladeMax);
                float h = top - bottom;
                if (h <= p.Size.y) continue;
                h = Mathf.Max(h, Mathf.Min(UndercityDressing.BladeMin, h));
                p.Size.y = h; p.Pos.y = bottom + h * 0.5f;
                Uc[i] = p;
            }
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

        void UcRegionKeys(HashSet<int> keys) { foreach (var p in Uc) keys.Add(UcRegion(p)); }

        bool UcDraws(int i, int region, int chunk)
        {
            var p = Uc[i];
            if (p.Shape == UcShape.Counter && trampledUc.Contains(i)) return false;
            if (chunk == 0) return UcRegion(p) == region && !gone.Contains(p.Chunk) && (p.Chunk2 == 0 || !gone.Contains(p.Chunk2));
            return p.Chunk == chunk && p.Band != UcBand.Line && !gone.Contains(p.Chunk);
        }

        // Into the region's (or the falling chunk's) lit, neon and halo builders, before they are emitted.
        void DrawUndercity(int region, int chunk)
        {
            if (!builtUc || Uc.Count == 0) return;
            var set = UndercityPlan.Glyphs;
            for (int i = 0; i < Uc.Count; i++)
                if (UcDraws(i, region, chunk)) UndercityDressing.Draw(Uc[i], set, lit, neon, halo, builtUcLow);
        }

        // A chunk broke or let go: the regions holding its pieces (or a line tied to it) are rebuilt without them.
        void UcTake(int chunk)
        {
            foreach (var p in Uc) if (p.Chunk == chunk || p.Chunk2 == chunk) dirtyRegions.Add(UcRegion(p));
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
