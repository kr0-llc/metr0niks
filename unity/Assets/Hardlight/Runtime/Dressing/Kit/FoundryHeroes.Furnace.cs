using System.Collections.Generic;
using UnityEngine;
using RInk = Hardlight.Gen.Ink;

namespace Hardlight.Runtime.Dressing
{
    /// <summary>Slice C, the blast furnace works past the grid's west edge (BOARD.md "Foundry industrial scale slices B-D plan", item 4;
    /// design/city-planning.md s13 O2, K21, K25; look ASSET-090 r2 ink, key art ASSET-093 r2): the furnace (hearth, bosh, shaft cone, a 70 m
    /// lattice head frame with its decks, uptakes, a stair, a skip bridge down toward the city, a bustle ring, the cast house with its tap holes
    /// glowing on the west and north faces only), three tall domed stoves in a row to its north with their inverted-U flues into the hot-blast
    /// main, and an 84 m banded chimney to its south-west fed by a downcomer arc on one support tower. Seen from the west road, the north
    /// street's west end and the smelter yard, the painting's order reads left to right: chimney, furnace, stoves.
    /// Placement (slice C, the implementer's): the plan's site (-76, 400) put the head frame at 15 degrees and the chimney lip at 16 over
    /// the horizon from (140, 305), over the objective panel (K25, about 10 degrees at the resting pitch); the works moved west until every
    /// vertex sits under the panel from the three street points, the chimney (the tallest) the farthest out. Merged into slice A's one mesh on
    /// the kit's F and glow materials: no new material, no caster, no collider, no voxel, never hashed (TDD-D52). Fixed tunables, no Rng.</summary>
    public static partial class FoundryHeroes
    {
        /// <summary>The first of slice C's parts in HeroPart order (slices A and B's are below it).</summary>
        public const HeroPart FurnaceFirst = HeroPart.Furnace;

        // ---- the furnace (hearth 24 across, bosh to 28 at 24 m, shaft cone to 14 at 47, throat to 52), its cast house and head frame
        public const float FurnX = -230f, FurnZ = 400f;
        public const float HearthR = 12f, HearthH = 12f, BoshR = 14f, BoshY = 24f, ShaftTopR = 7f, ShaftTopY = 47f, ThroatR = 6f, ThroatTopY = 52f;
        public const int FurnSegs = 20;
        /// <summary>The head frame: four columns FrameHalf off the axis (22 m square: the plan's 20, widened so the columns clear the bosh),
        /// girts and X braces in three bays, a mid deck at the shaft's top and the top deck at 70 with its rail.</summary>
        public const float FrameHalf = 11f, FrameMidY = 47f, FrameDeckY = 70f, FrameColW = 1.2f, FrameBraceW = 0.7f, RailH = 1.2f, DeckOver = 2f;
        public static readonly float[] FrameBayY = { 0f, BoshY, FrameMidY, FrameDeckY };
        /// <summary>The cast house round the hearth (a low block the hearth rises out of) and its tap holes (west and north faces only).</summary>
        public const float CastHalf = 20f, CastH = 8f, TapW = 4f, TapH = 3f, TapY = 0.6f;
        public static readonly float[] TapWestZs = { FurnZ - 7f, FurnZ + 7f };
        public const float TapNorthX = FurnX - 6f;
        /// <summary>The bustle ring round the bosh, fed from the hot-blast main.</summary>
        public const float BustleY = 22f, BustleR = 17f, BustlePipeR = 1.4f;
        /// <summary>The skip bridge: an inclined truss from the head frame's east face (SkipTopY) down east to the ground at SkipFootX.</summary>
        public const float SkipTopY = 66f, SkipFootX = FurnX + 62f, SkipHalfW = 2f, SkipDepth = 3f;
        public const int SkipBays = 8;
        /// <summary>The stair: flights zigzag up the head frame's south face from the cast house roof to the mid deck.</summary>
        public const int StairFlights = 5;
        public const float StairW = 1.4f;
        /// <summary>The uptakes meet at UptakeY over the throat, where the downcomer leaves west and arcs down into the chimney's side at DowncomerInY.</summary>
        public const float UptakeY = 62f, UptakeR = 1.2f, DowncomerR = 1.6f, DowncomerInY = 30f, DowncomerBow = 6f, SupportT = 0.7f, SupportHalf = 2.2f;
        public static readonly float[] FurnBandY = { HearthH, 30f, 40f };

        // ---- the three stoves (14 across, 50 to the dome top) in a row north of the furnace, their flues and the hot-blast main
        public const float StoveX = -248f, StoveR = 7f, StoveDrumH = 43f, StovePlinthHalf = 9f, StovePlinthH = 3f;
        public static float StoveTop => StoveDrumH + StoveR;
        public static readonly float[] StoveZs = { 440f, 460f, 480f };
        public static readonly float[] StoveBandY = { 16f, 32f };
        public const int StoveSegs = 16;
        /// <summary>The hot-blast main along z at MainX (3.5 m), on trestles every MainPitch, its south end dropping into the bustle ring.</summary>
        public const float MainX = FurnX, MainY = 24f, MainR = 1.75f, FlueR = 1.75f, FlueRise = 54f, MainZ1 = 488f;
        /// <summary>Each flue leaves its dome FlueOut east of the stove's axis; its U's apex (centreline) over the street.</summary>
        public const float FlueOut = 4f;
        public static float FlueApex => FlueRise + (MainX - StoveX - FlueOut) * 0.5f;
        public static readonly float[] MainLegZs = { 432f, 450f, 470f, 486f };

        // ---- the chimney (10 to 6.4 across, 84 tall, Ochre bands every 15 m)
        public const float ChimX = -290f, ChimZ = 355f, ChimH = 84f, ChimBaseD = 10f, ChimTopD = 6.4f, ChimBandEvery = 15f, ChimBandH = 2.5f, ChimPlinthHalf = 8f;
        public const int ChimSegs = 16;
        public static float ChimR(float y) => Mathf.Lerp(ChimBaseD, ChimTopD, Mathf.Clamp01(y / ChimH)) * 0.5f;

        // ---- the budget (plan item 7: slice C 5,000)
        public const int FurnaceMaxTris = 5000, FurnaceTris = 2700, StovesTris = 1500, ChimneyTris = 800;

        /// <summary>The tap holes' glow: the ladle pits' slag hue (the pits paint Ink.WinWarm; the kit draws it as its furnace amber), always lit.</summary>
        public static Color32 SlagGlow { get { var c = KitMeshes.AmberGlow; c.a = Feel.HlLook.KitAlwaysLit; return c; } }

        static void Furnace(HeroMesh m)
        {
            m.Begin(HeroPart.Furnace); FurnaceBody(m); m.End();
            m.Begin(HeroPart.Stoves); Stoves(m); m.End();
            m.Begin(HeroPart.Chimney); Chimney(m); m.End();
        }

        /// <summary>Slice C's key points: the head frame's top deck centre, the middle stove's dome top, the chimney's mouth.</summary>
        static Vector3 FurnaceTop(HeroPart p) => p switch
        {
            HeroPart.Furnace => new Vector3(FurnX, Ground + FrameDeckY, FurnZ),
            HeroPart.Stoves => new Vector3(StoveX, Ground + StoveTop, StoveZs[1]),
            _ => new Vector3(ChimX, Ground + ChimH, ChimZ),
        };

        /// <summary>The downcomer's centreline (a quadratic arc from the uptakes' meeting point over the throat, bowed west out of the head
        /// frame, into the chimney's side at DowncomerInY), DowncomerSegs segments.</summary>
        public const int DowncomerSegs = 12;
        public static List<Vector3> DowncomerPath()
        {
            var p0 = new Vector3(FurnX, Ground + UptakeY, FurnZ);
            var d = new Vector2(FurnX - ChimX, FurnZ - ChimZ).normalized; float rIn = ChimR(DowncomerInY) - 0.4f;
            var p2 = new Vector3(ChimX + d.x * rIn, Ground + DowncomerInY, ChimZ + d.y * rIn);
            var p1 = new Vector3(FurnX - 24f, Ground + UptakeY + DowncomerBow, FurnZ - 6f);
            var l = new List<Vector3>();
            for (int i = 0; i <= DowncomerSegs; i++) { float t = i / (float)DowncomerSegs; l.Add((1 - t) * (1 - t) * p0 + 2 * t * (1 - t) * p1 + t * t * p2); }
            return l;
        }

        /// <summary>The downcomer's support tower: under the arc at SupportT (xz centre).</summary>
        public static Vector3 SupportAt()
        {
            var l = DowncomerPath(); float f = SupportT * DowncomerSegs; int i = Mathf.Min(DowncomerSegs - 1, Mathf.FloorToInt(f));
            return Vector3.Lerp(l[i], l[i + 1], f - i);
        }

        /// <summary>Slice C's solid footprints: the furnace with its cast house and the skip bridge's foot, the stove row with the main's
        /// trestles, the chimney's plinth, the downcomer's support tower.</summary>
        public static Rect[] FurnaceFootprints()
        {
            var s = SupportAt(); float sh = SupportHalf + 0.8f;
            return new[]
            {
                Rect.MinMaxRect(FurnX - CastHalf, FurnZ - CastHalf, SkipFootX + 3f, FurnZ + CastHalf),
                Rect.MinMaxRect(StoveX - StovePlinthHalf, StoveZs[0] - StovePlinthHalf, MainX + 2f, StoveZs[StoveZs.Length - 1] + StovePlinthHalf),
                Rect.MinMaxRect(ChimX - ChimPlinthHalf, ChimZ - ChimPlinthHalf, ChimX + ChimPlinthHalf, ChimZ + ChimPlinthHalf),
                Rect.MinMaxRect(s.x - sh, s.z - sh, s.x + sh, s.z + sh),
            };
        }

        /// <summary>The works' sight corridor (not solid): the ground between the grid's west edge and the works that the lines from the K25
        /// street points (west road 260, north street 140, the smelter yard) cross on their way to the chimney, the head frame and the stoves.
        /// HlOutskirts keeps its cards out of it (plus its margin) as out of a footprint: ring 1's west cards are 40 to 90 m tall and stood in
        /// front of the works. x stops at -60 (ring 1's inner edge; the keep-out's margin takes it to -40).</summary>
        public static Rect[] FurnaceSightCorridors() => new[] { Rect.MinMaxRect(-262f, 300f, -60f, 460f) };

        // ---------------------------------------------------------------- the furnace (ASSET-090 r2: rust shell, lattice head frame, skip bridge)

        static void FurnaceBody(HeroMesh m)
        {
            float g = Ground, cx = FurnX, cz = FurnZ, x = FurnX;
            var rust = m.Col(RInk.Rust, 1, x); var rustLow = m.Col(RInk.Rust, 0, x);
            // the shell: hearth, bosh, shaft cone, shaded as the towers (shadow and mid steps), the hearth band darker
            var rings = new List<Vector2> { new Vector2(g - Sink, HearthR), new Vector2(g + HearthH, HearthR), new Vector2(g + BoshY, BoshR), new Vector2(g + 36f, Mathf.Lerp(BoshR, ShaftTopR, (36f - BoshY) / (ShaftTopY - BoshY))), new Vector2(g + ShaftTopY, ShaftTopR) };
            m.LatheShaded(cx, cz, rings, FurnSegs, (band, seg, upper) => Shade(band == 0 ? rustLow : rust, SideShade((seg + 0.5f) * Mathf.PI * 2f / FurnSegs)));
            // the throat and its cap
            var slate = m.Col(RInk.Slate, 1, x); var dark = m.Col(RInk.Slate, 0, x);
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + ShaftTopY, ThroatR), new Vector2(g + ThroatTopY, ThroatR) }, FurnSegs, slate, false);
            m.Annulus(cx, g + ThroatTopY, cz, 0f, ThroatR, FurnSegs, dark, true);
            // Ochre bands, proud of the shell
            var ochre = m.Col(RInk.Ochre, 2, x);
            foreach (float y in FurnBandY)
            {
                float r = ShellR(y) + 0.35f;
                m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + y, r), new Vector2(g + y + 1.2f, r) }, FurnSegs, ochre, false);
            }
            // the cast house: a low block round the hearth, its tap holes on the west and north faces (slag glow; never toward the city)
            var stone = m.Col(RInk.Stone, 0, x);
            m.Box(cx - CastHalf, g - Sink, cz - CastHalf, cx + CastHalf, g + CastH, cz + CastHalf, stone, false);
            var slag = SlagGlow; float wx = cx - CastHalf - 0.06f, nz = cz + CastHalf + 0.06f, h = TapW * 0.5f;
            foreach (float tz in TapWestZs)
                m.GlowQuad(new Vector3(wx, g + TapY, tz - h), new Vector3(wx, g + TapY, tz + h), new Vector3(wx, g + TapY + TapH, tz + h), new Vector3(wx, g + TapY + TapH, tz - h), Vector3.left, slag);
            m.GlowQuad(new Vector3(TapNorthX - h, g + TapY, nz), new Vector3(TapNorthX + h, g + TapY, nz), new Vector3(TapNorthX + h, g + TapY + TapH, nz), new Vector3(TapNorthX - h, g + TapY + TapH, nz), Vector3.forward, slag);
            // the head frame: four columns, girts at each bay line, X braces on every face, the mid deck and the top deck with its rail
            float f = FrameHalf, top = g + FrameDeckY;
            var corners = new[] { new Vector2(-f, -f), new Vector2(f, -f), new Vector2(f, f), new Vector2(-f, f) };
            foreach (var c in corners) m.Beam(new Vector3(cx + c.x, g - Sink, cz + c.y), new Vector3(cx + c.x, top, cz + c.y), FrameColW, slate);
            for (int b = 0; b + 1 < FrameBayY.Length; b++)
            {
                float y0 = g + Mathf.Max(FrameBayY[b], CastH), y1 = g + FrameBayY[b + 1];
                for (int k = 0; k < 4; k++)
                {
                    var a = corners[k]; var e = corners[(k + 1) % 4];
                    var a0 = new Vector3(cx + a.x, y0, cz + a.y); var e0 = new Vector3(cx + e.x, y0, cz + e.y);
                    var a1 = new Vector3(cx + a.x, y1, cz + a.y); var e1 = new Vector3(cx + e.x, y1, cz + e.y);
                    m.Beam(a1, e1, FrameBraceW, slate);
                    m.Beam(a0, e1, FrameBraceW, dark); m.Beam(e0, a1, FrameBraceW, dark);
                }
            }
            float dh = f + DeckOver;
            m.Box(cx - dh, g + FrameMidY - 0.6f, cz - dh, cx + dh, g + FrameMidY, cz + dh, dark, true);
            m.Box(cx - dh, top - 0.6f, cz - dh, cx + dh, top, cz + dh, dark, true);
            var rail = new[] { new Vector3(cx - dh, top + RailH, cz - dh), new Vector3(cx + dh, top + RailH, cz - dh), new Vector3(cx + dh, top + RailH, cz + dh), new Vector3(cx - dh, top + RailH, cz + dh) };
            for (int k = 0; k < 4; k++) m.Beam(rail[k], rail[(k + 1) % 4], 0.25f, ochre);
            foreach (var r in rail) m.Beam(new Vector3(r.x, top, r.z), r, 0.25f, ochre);
            // the uptakes: two pipes from the throat's rim rising to meet over it at UptakeY
            var rustPipe = m.Col(RInk.Rust, 0, x);
            foreach (float s in new[] { -1f, 1f })
                m.Tube(new List<Vector3> { new Vector3(cx + s * (ThroatR - 1.5f), g + ThroatTopY - 0.5f, cz), new Vector3(cx + s * (ThroatR - 1.5f), g + UptakeY - 4f, cz), new Vector3(cx, g + UptakeY, cz) }, UptakeR, 8, rustPipe, false, false);
            // the downcomer arc to the chimney, and its support tower (four legs and two X braces)
            var path = DowncomerPath();
            m.Tube(path, DowncomerR, 10, rust, true, false);
            var sp = SupportAt(); float sy = sp.y - DowncomerR, sw = SupportHalf;
            var legs = new[] { new Vector2(-sw, -sw), new Vector2(sw, -sw), new Vector2(sw, sw), new Vector2(-sw, sw) };
            foreach (var l in legs) m.Beam(new Vector3(sp.x + l.x, g - Sink, sp.z + l.y), new Vector3(sp.x + l.x * 0.5f, sy, sp.z + l.y * 0.5f), 0.8f, slate);
            m.Beam(new Vector3(sp.x - sw, g, sp.z - sw), new Vector3(sp.x + sw * 0.5f, sy - 2f, sp.z + sw * 0.5f), 0.5f, dark);
            m.Beam(new Vector3(sp.x + sw, g, sp.z - sw), new Vector3(sp.x - sw * 0.5f, sy - 2f, sp.z + sw * 0.5f), 0.5f, dark);
            // the bustle ring round the bosh, at BustleY
            var ring = new List<Vector3>();
            for (int j = 0; j <= 16; j++) { float a = j * Mathf.PI * 2f / 16f; ring.Add(new Vector3(cx + BustleR * Mathf.Cos(a), g + BustleY, cz + BustleR * Mathf.Sin(a))); }
            m.Tube(ring, BustlePipeR, 6, rustPipe, false, false);
            // the skip bridge: two side trusses (bottom and top chords, verticals, diagonals) from the head frame's east face to the ground
            var b0 = new Vector3(cx + f, g + SkipTopY, cz); var b1 = new Vector3(SkipFootX, g, cz);
            var along = (b1 - b0).normalized; var upN = Vector3.Cross(along, Vector3.forward).normalized; if (upN.y < 0f) upN = -upN;
            foreach (float s in new[] { -SkipHalfW, SkipHalfW })
            {
                var o = Vector3.forward * s; var t0 = b0 + o + upN * SkipDepth; var t1 = b1 + o + upN * SkipDepth;
                m.Beam(b0 + o, b1 + o, 0.7f, slate); m.Beam(t0, t1, 0.6f, slate);
                for (int i = 0; i <= SkipBays; i++)
                {
                    float t = i / (float)SkipBays; var lo = Vector3.Lerp(b0, b1, t) + o; var hi = lo + upN * SkipDepth;
                    m.Beam(lo, hi, 0.4f, dark);
                    if (i < SkipBays) { var lo1 = Vector3.Lerp(b0, b1, (i + 1) / (float)SkipBays) + o; m.Beam(hi, lo1, 0.4f, dark); }
                }
            }
            for (int i = 0; i <= SkipBays; i += 2) { var p = Vector3.Lerp(b0, b1, i / (float)SkipBays); m.Beam(p - Vector3.forward * SkipHalfW, p + Vector3.forward * SkipHalfW, 0.4f, dark); }
            // the stair: flights zigzag up the south face, outside the columns, from the cast house roof to the mid deck, with landings
            float sz = cz - f - 2.2f, sx0 = cx - f + 1.5f, sx1 = cx + f - 1.5f, rise = (FrameMidY - CastH) / StairFlights;
            var stair = m.Col(RInk.Ochre, 1, x);
            for (int i = 0; i < StairFlights; i++)
            {
                float y0 = g + CastH + i * rise, y1 = y0 + rise; bool east = i % 2 == 0;
                m.Beam(new Vector3(east ? sx0 : sx1, y0, sz), new Vector3(east ? sx1 : sx0, y1, sz), StairW, stair);
                float lx = east ? sx1 : sx0;
                m.Box(lx - 1.2f, y1 - 0.3f, sz - 1f, lx + 1.2f, y1, sz + 1f, stair, true);
            }
            // Sodium service lamps: the top deck's four corners, two on the mid deck, one at the skip bridge's foot
            foreach (var c in corners) m.Lamp(new Vector3(cx + c.x * 1.1f, top, cz + c.y * 1.1f));
            m.Lamp(new Vector3(cx + dh - 0.8f, g + FrameMidY, cz)); m.Lamp(new Vector3(cx - dh + 0.8f, g + FrameMidY, cz));
            m.Lamp(new Vector3(SkipFootX - 2f, g + 4f, cz + SkipHalfW + 1.5f));
        }

        /// <summary>The furnace shell's radius at height y (hearth, bosh, shaft cone).</summary>
        public static float ShellR(float y) =>
            y <= HearthH ? HearthR : y <= BoshY ? Mathf.Lerp(HearthR, BoshR, (y - HearthH) / (BoshY - HearthH)) : Mathf.Lerp(BoshR, ShaftTopR, Mathf.Clamp01((y - BoshY) / (ShaftTopY - BoshY)));

        // ---------------------------------------------------------------- the stoves (tall drums, hemisphere domes, inverted-U flues, the main)

        static void Stoves(HeroMesh m)
        {
            float g = Ground, x = StoveX;
            var steel = m.Col(RInk.Slate, 1, x); var steelLit = m.Col(RInk.Slate, 2, x); var rustBand = m.Col(RInk.Rust, 1, x); var streak = m.Col(RInk.Rust, 0, x);
            var plinth = m.Col(RInk.Stone, 0, x); var flueCol = m.Col(RInk.Slate, 1, x); var mainCol = m.Col(RInk.Rust, 1, x); var dark = m.Col(RInk.Slate, 0, x);
            int k = 0;
            foreach (float zc in StoveZs)
            {
                // the drum and the dome, one shaded shell (the dome paler on the lit side)
                var rings = new List<Vector2> { new Vector2(g - Sink, StoveR), new Vector2(g + 14f, StoveR), new Vector2(g + 28f, StoveR), new Vector2(g + StoveDrumH, StoveR) };
                int drumBands = rings.Count - 1;
                foreach (int e in new[] { 30, 60, 90 }) { float a = e * Mathf.Deg2Rad; rings.Add(new Vector2(g + StoveDrumH + StoveR * Mathf.Sin(a), e == 90 ? 0f : StoveR * Mathf.Cos(a))); }
                m.LatheShaded(StoveX, zc, rings, StoveSegs, (band, seg, upper) =>
                {
                    float sh = SideShade((seg + 0.5f) * Mathf.PI * 2f / StoveSegs);
                    return Shade(band >= drumBands && sh >= 1f ? steelLit : steel, sh);
                });
                // two Rust bands, proud of the drum
                foreach (float y in StoveBandY)
                {
                    float r = StoveR + 0.3f;
                    m.Lathe(StoveX, zc, new List<Vector2> { new Vector2(g + y, r), new Vector2(g + y + 1.2f, r) }, StoveSegs, rustBand, false);
                }
                // two rust streaks down from under the dome (a fixed pattern a stove)
                for (int s = 0; s < 2; s++)
                {
                    float a = (40f + 75f * s + 25f * k) * Mathf.Deg2Rad; var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); var t = new Vector3(-n.z, 0f, n.x) * 1.1f;
                    var c = new Vector3(StoveX, 0f, zc) + n * (StoveR + 0.08f); float y1 = g + StoveDrumH - 1f, y0 = y1 - (14f + 6f * ((k + s) % 3));
                    m.Quad(c - t + Vector3.up * y0, c + t + Vector3.up * y0, c + t * 0.6f + Vector3.up * y1, c - t * 0.6f + Vector3.up * y1, n, streak);
                }
                // the plinth
                m.Box(StoveX - StovePlinthHalf, g - Sink, zc - StovePlinthHalf, StoveX + StovePlinthHalf, g + StovePlinthH, zc + StovePlinthHalf, plinth, false);
                // the inverted-U flue: up out of the dome's east shoulder, over in a half circle, down into the hot-blast main's top
                float x0 = StoveX + FlueOut, y0f = g + StoveDrumH + Mathf.Sqrt(StoveR * StoveR - FlueOut * FlueOut) - 0.6f, ux = (x0 + MainX) * 0.5f, ur = (MainX - x0) * 0.5f;
                var flue = new List<Vector3> { new Vector3(x0, y0f, zc) };
                for (int i = 0; i <= 8; i++) { float a = Mathf.PI * (1f - i / 8f); flue.Add(new Vector3(ux + ur * Mathf.Cos(a), g + FlueRise + ur * Mathf.Sin(a), zc)); }
                flue.Add(new Vector3(MainX, g + MainY + MainR * 0.5f, zc));
                m.Tube(flue, FlueR, 8, flueCol, false, false);
                // a Sodium lamp on the dome's top
                m.Lamp(new Vector3(StoveX, g + StoveTop - 0.3f, zc));
                k++;
            }
            // the hot-blast main along z on its trestles, its south end bending down into the bustle ring's north point
            var main = new List<Vector3> { new Vector3(MainX, g + MainY, MainZ1), new Vector3(MainX, g + MainY, FurnZ + BustleR + 7f), new Vector3(MainX, g + BustleY + 0.5f, FurnZ + BustleR + 1.5f), new Vector3(MainX, g + BustleY, FurnZ + BustleR - 0.4f) };
            m.Tube(main, MainR, 10, mainCol, true, false);
            foreach (float lz in MainLegZs)
            {
                m.Beam(new Vector3(MainX - 1.5f, g - Sink, lz), new Vector3(MainX - 1.5f, g + MainY - MainR, lz), 0.7f, dark);
                m.Beam(new Vector3(MainX + 1.5f, g - Sink, lz), new Vector3(MainX + 1.5f, g + MainY - MainR, lz), 0.7f, dark);
                m.Box(MainX - 2.4f, g + MainY - MainR - 0.6f, lz - 0.5f, MainX + 2.4f, g + MainY - MainR, lz + 0.5f, dark, true);
            }
        }

        // ---------------------------------------------------------------- the chimney (banded, 84 m, a ladder line on its city face)

        static void Chimney(HeroMesh m)
        {
            float g = Ground, cx = ChimX, cz = ChimZ, x = ChimX;
            var rust = m.Col(RInk.Rust, 1, x);
            var rings = new List<Vector2>();
            for (int i = 0; i <= 6; i++) { float y = ChimH * i / 6f; rings.Add(new Vector2(g + (i == 0 ? -Sink : y), ChimR(y))); }
            m.LatheShaded(cx, cz, rings, ChimSegs, (band, seg, upper) => Shade(rust, SideShade((seg + 0.5f) * Mathf.PI * 2f / ChimSegs)));
            // the mouth: a rim, a short inner wall and a dark floor
            float rt = ChimR(ChimH), ri = rt - 0.4f;
            m.Annulus(cx, g + ChimH, cz, ri, rt, ChimSegs, m.Col(RInk.Slate, 1, x), true);
            m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + ChimH - 3f, ri), new Vector2(g + ChimH, ri) }, ChimSegs, m.Col(RInk.Slate, 0, x), true);
            m.Annulus(cx, g + ChimH - 3f, cz, 0f, ri, ChimSegs, m.Col(RInk.Slate, 0, x), true);
            // Ochre bands every ChimBandEvery metres
            var ochre = m.Col(RInk.Ochre, 2, x);
            for (float y = ChimBandEvery; y < ChimH - 2f; y += ChimBandEvery)
            {
                float r0 = ChimR(y) + 0.3f, r1 = ChimR(y + ChimBandH) + 0.3f;
                m.Lathe(cx, cz, new List<Vector2> { new Vector2(g + y, r0), new Vector2(g + y + ChimBandH, r1) }, ChimSegs, ochre, false);
                m.Annulus(cx, g + y + ChimBandH, cz, ChimR(y + ChimBandH), r1, ChimSegs, ochre, true);
            }
            // the ladder line on the face toward the city (east): an Ochre pair of rails, the scale cue
            foreach (float dz in new[] { -0.4f, 0.4f })
            {
                var p0 = new Vector3(cx + ChimR(0f) + 0.5f, g, cz + dz); var p1 = new Vector3(cx + ChimR(ChimH - 2f) + 0.5f, g + ChimH - 2f, cz + dz);
                m.Quad(p0 + Vector3.back * 0.12f, p0 + Vector3.forward * 0.12f, p1 + Vector3.forward * 0.12f, p1 + Vector3.back * 0.12f, Vector3.right, ochre);
            }
            // the plinth
            m.Box(cx - ChimPlinthHalf, g - Sink, cz - ChimPlinthHalf, cx + ChimPlinthHalf, g + 3f, cz + ChimPlinthHalf, m.Col(RInk.Stone, 0, x), false);
            // three Sodium lamps just under the mouth
            for (int k = 0; k < 3; k++) { float a = k * Mathf.PI * 2f / 3f; m.Lamp(new Vector3(cx + (rt + 0.5f) * Mathf.Cos(a), g + ChimH - 2.2f, cz + (rt + 0.5f) * Mathf.Sin(a))); }
        }
    }
}
