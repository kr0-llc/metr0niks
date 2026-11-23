using System;
using System.Collections.Generic;
using Hardlight.Gen;

namespace Hardlight.Runtime.Dressing
{
    // The Foundry Belt's industrial floor (slice F1, view only; design/plans/2026-11-22-foundry-industrial-floor-look.md, the zones paper
    // 2026-11-22-foundry-industrial-floor-zones.md, ASSET-094 atlas G). One record per 8 m world cell on the lattice anchored at the grid
    // origin, so every slab joint lies on x and z multiples of 8: which atlas tile (and turn) the cell draws, at most one overlay (a hazard
    // edge, a lane or bay line, a two-digit bay number, a stain quarter), the cell's tone step and paint wear, which joints it drops (at a
    // wall foot, where the kerb ink already draws one) and up to two strips (a rail track or a service trench) drawn along exact world lines
    // through the cell. DistrictView packs it into a small map texture the street materials read (HlGround.hlsl): 0 new materials, 0 draw calls.
    // It also lists the few raised ground pieces (plinths, bollards, pump stubs, trench-end housings, a buffer stop) DistrictView merges into
    // the kit's existing chunk meshes. Pure and engine-free: it reads the layout FoundryGen drew and its grid, writes nothing, draws from its
    // own hash (never the sim's stream), so the floor on or off gives the same sim hash. Every number is a T.
    public enum GroundZone : byte { None, Street, Convoy, WorksYard, FurnaceApron, PlantEdge, Quay, RailYard, Assembly, StateApron, Housing, Water }
    public enum GroundOverlay : byte { None = 0, Hazard = 1, BayLine = 2, Digits = 3, Stain = 4 }   // Digits: F1's cell numbers, unused since F1b (Numeral strips)
    public enum GroundStripKind : byte { None = 0, AlongX = 1, AlongZ = 2, Arc = 3, Numeral = 4 }
    public enum GroundPieceKind : byte { Plinth, Bollard, PumpStub, TrenchEnd, BufferStop, TrenchOpen, Dock }

    public struct GroundStrip
    {
        public GroundStripKind Kind; public bool Trench;
        public float Line;                 // AlongX: the line's world z; AlongZ: its world x
        public float Lo, Hi;               // the along range (world metres) the strip draws over
        public float Cx, Cz, R; public int Quad;   // Arc: centre (world), radius, quadrant (0 +x+z, 1 -x+z, 2 -x-z, 3 +x-z)
                                                   // Numeral (F1b): centre (world), R the glyph height (NumeralH or NumeralHSmall), Quad the turn, Num the bay
        public byte Num;
    }

    public struct GroundCell
    {
        public GroundZone Zone;
        public byte Base, Rot; public bool Mirror, Recolour;
        public GroundOverlay Overlay; public byte OvRot, Sub; public bool Gov;
        public sbyte Tone;                 // value steps off the Foundry street colour (1 step = 0.01 of HSV value)
        public byte Wear;                  // paint strength 0..255 (the shader scales it by GroundPlan.PaintMax)
        public byte DropJoints;            // world sides whose joint is not drawn: 1 east, 2 west, 4 north, 8 south (a wall foot)
        public byte Land;                  // water cells: the sides that meet the quay (same bits)
        public bool Clear;                 // a gameplay mark is within reach: plain slab, no overlay, no paint
        public GroundStrip S0, S1;
        public bool Painted => Overlay == GroundOverlay.Hazard || Overlay == GroundOverlay.BayLine || Overlay == GroundOverlay.Digits;
    }

    public struct GroundPiece { public GroundPieceKind Kind; public float X, Z; public int Quarter; public string Name; public float Len; }   // Len: the along length when the skin stretches to it (a trench-open span), else 0: PieceSize's

    public struct GroundTrench { public bool AlongX; public float Line, A0, A1; public int Hall; public List<int[]> Open; }   // Open: a copy of Gen's cut spans (slice F2); Hall: FoundryGround.TrenchRects' index (halls, shed, smelter)

    /// A bay number painted before a loading door (F1b): two stencil glyphs of H x 0.4 H on a soot-dark panel, its world rect (the panel's
    /// glyph box, not the panel margin), the turn whose +V edge faces the approach, the building and the zone that counts it.
    public struct GroundNumeral { public float X0, Z0, X1, Z1, Cx, Cz, H; public byte Rot, Num; public int Building; public GroundZone Zone; public bool WallAlongX; }   // WallAlongX: its door's wall runs along x

    public sealed class GroundPlanResult
    {
        public int W, D;                   // cells
        public GroundCell[] Cells;
        public readonly List<GroundPiece> Pieces = new List<GroundPiece>();
        public readonly List<GroundTrench> Trenches = new List<GroundTrench>();
        public readonly List<GroundStrip> Rails = new List<GroundStrip>();
        public readonly List<GroundNumeral> Numerals = new List<GroundNumeral>();
        public int Doors, Numbers;
        public ref GroundCell At(int cx, int cz) => ref Cells[cz * W + cx];
        public bool In(int cx, int cz) => cx >= 0 && cz >= 0 && cx < W && cz < D;

        // FNV-1a over every cell and piece: two plans with the same hash are the same floor.
        public ulong Hash()
        {
            ulong h = 1469598103934665603UL;
            void U(long v) { h ^= (ulong)v; h *= 1099511628211UL; }
            void F(float v) => U(BitConverter.SingleToInt32Bits(v));
            foreach (var c in Cells)
            {
                U((int)c.Zone); U(c.Base); U(c.Rot); U(c.Mirror ? 1 : 0); U(c.Recolour ? 1 : 0); U((int)c.Overlay); U(c.OvRot); U(c.Sub); U(c.Gov ? 1 : 0);
                U(c.Tone); U(c.Wear); U(c.DropJoints); U(c.Land); U(c.Clear ? 1 : 0);
                foreach (var s in new[] { c.S0, c.S1 }) { U((int)s.Kind); U(s.Trench ? 1 : 0); F(s.Line); F(s.Lo); F(s.Hi); F(s.Cx); F(s.Cz); F(s.R); U(s.Quad); U(s.Num); }
            }
            foreach (var p in Pieces) { U((int)p.Kind); F(p.X); F(p.Z); U(p.Quarter); }
            return h;
        }
    }

    public static partial class GroundPlan
    {
        public const int Cell = 8;                       // the slab: one mech unit, the world lattice
        // atlas G cells (art/hardlight/kit/foundry/blender/ground/trim_layout_g.json): row * 4 + col
        public const byte SlabA = 0, SlabB = 1, SlabCross = 2, Tarmac = 3, TrenchRun = 4, TrenchCorner = 5, TrenchT = 6, Hatch = 7,
            Chequer = 8, RailBand = 9, Scorched = 10, Drain = 11, OvHazard = 12, OvBayWalk = 13, OvDigits = 14, OvStains = 15;
        public const byte Water = 15;                    // a base of 15 is the water mode (overlay cells are never a base)
        public const int Texels = 4;                     // map texels a cell: the cell, its paint and joints, two strips
        public const float PaintMax = 0.6f;              // floor paint is worn: never more than 60 % of the key colour (trim_layout_g paint_strength)
        public const float RailHalf = 1.95f, TrenchHalf = 1.35f, Gauge = 1.5f, RailR = 6f;
        public const float TrenchOff = 4f;               // a wall trench runs this far off the hall face (zones paper: 3-5 m)
        public const int TrenchMin = 10;                 // shorter runs are not drawn (F1b: 10, so a face broken by a numbered door keeps both runs)
        public const float NumeralH = 6f, NumeralHSmall = 4f;   // F1b: a bay number's glyph height (the glyph is 0.4 H wide, two glyphs a number)
        public const float NumeralIn = 1.5f;             // the glyph box starts this far off the wall (the door's ramp apron), its top toward the door
        public const float NumeralPad = 0.35f;           // the soot-dark stencil panel round the glyphs (HlGround.hlsl HlGroundNumeral)
        public const float NumeralOut = 5.9f;            // slice F2: past the wall trench (TrenchOff + TrenchHalf + NumeralPad + a 0.2 m gap)
        public const float NumeralDock = 4.5f;           // slice F2: a dock door's number on the dock's apron (DockD 4 m deep, then 0.5 m)
        public const float NumeralClear = 1.2f;          // a trench keeps this far off a numeral's panel (so the run ends in a housing before the number)
        public const float LaneLineIn = 1f;              // the bay-line overlay's walk line: 1 m in from the cell edge (atlas cell 3,1)
        public const int ToneLow = 6, ToneHigh = 3;      // FG3: a slab's tone lies in zone base -6 .. +3 (the roll is +-3; a repour takes 2-4 more steps; the neighbour bump is clamped)
        public const int DrainStep = 16;                 // a drain slab every 16 m along each kerb row
        public static readonly Rect2 TestYard = new Rect2(436, 136, 504, 168);   // D5 (city-planning s13): the assembly test yard

        /// The A/B static (`look ground` is the player's switch; this one is for tests and captures): false = today's floor.
        public static bool On = true;

        // Stain coverage targets per zone (share of the zone's cells with a stain quarter), and the share placed near a cause.
        static int StainPct(GroundZone z) => z switch
        {
            GroundZone.Street => 3, GroundZone.Convoy => 5, GroundZone.WorksYard => 7, GroundZone.FurnaceApron => 4, GroundZone.PlantEdge => 4,
            GroundZone.Quay => 8, GroundZone.RailYard => 12, GroundZone.Assembly => 6, GroundZone.StateApron => 2, GroundZone.Housing => 4, _ => 0,
        };
        /// The upper band of each zone's stain coverage (the zones paper's table, the largest kind plus slack) that FG11 checks.
        public static int StainCap(GroundZone z) => StainPct(z) * 2 + 4;
        /// Paint caps per zone in percent of the zone's area (zones paper s3; no zone over 12).
        public static int PaintCap(GroundZone z) => z switch
        {
            GroundZone.Street => 6, GroundZone.Convoy => 12, GroundZone.WorksYard => 10, GroundZone.FurnaceApron => 4, GroundZone.PlantEdge => 5,
            GroundZone.Quay => 12, GroundZone.RailYard => 5, GroundZone.Assembly => 8, GroundZone.StateApron => 8, GroundZone.Housing => 6, _ => 0,
        };
        /// Square metres of paint an overlay lays in its 64 m2 cell (worn: the drawn coverage, not the box).
        public static float PaintArea(in GroundCell c) => c.Overlay switch
        {
            GroundOverlay.Hazard => 8f * 0.5f,            // a 1 m band, half of it hazard stripes
            GroundOverlay.BayLine => c.Sub == 0 ? 0.3f * 8f : c.Sub == 1 ? 0.3f * 6f : 0.3f * 14f,
            GroundOverlay.Digits => 2f * 1.6f * 4f * 0.45f,   // two stencil glyphs, about 45 % ink each
            _ => 0f,
        };
        /// Square metres of paint a bay number lays (F1b): two 0.4 H x H glyphs, about 45 % ink each (the dark panel is soot, not paint).
        public static float NumeralPaint(in GroundNumeral n) => 2f * 0.4f * n.H * n.H * 0.45f;
        /// Zone tone offsets in value steps off the Foundry street colour (trim_layout_g zones, inside the look paper's band).
        public static int ZoneTone(GroundZone z) => z switch
        {
            GroundZone.Street => -1, GroundZone.Convoy => -1, GroundZone.WorksYard => 1, GroundZone.FurnaceApron => 1, GroundZone.PlantEdge => 3,
            GroundZone.Quay => -3, GroundZone.RailYard => -2, GroundZone.Assembly => 1, GroundZone.StateApron => 4, GroundZone.Housing => -3, _ => 0,
        };
        static int RepourIn(GroundZone z) => z == GroundZone.WorksYard ? 4 : z == GroundZone.PlantEdge || z == GroundZone.StateApron ? 10 : 6;

        public static uint H(int a, int b, int c, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B9u ^ 0x47A0F1u;
                h ^= (uint)a * 0x85EBCA6Bu; h = (h << 13) | (h >> 19); h *= 5u; h += 0xE6546B64u;
                h ^= (uint)b * 0xC2B2AE35u; h = (h << 13) | (h >> 19); h *= 5u; h += 0xE6546B64u;
                h ^= (uint)c * 0x27D4EB2Fu; h ^= h >> 16; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
                return h;
            }
        }

        static bool InAny(List<Rect2> rs, int x, int z) { foreach (var r in rs) if (r.Contains(x, z)) return true; return false; }

        /// The zone a world point belongs to, by the zones paper's priority (truck lane and plazas, streets, the rail band, the s12 rects, margins).
        public static GroundZone ZoneAt(FoundryLevel f, List<Rect2> lane, List<Rect2> rail, int x, int z)
        {
            var p = f.Profile; var g = f.Level.Grid;
            if (x < 0 || z < 0 || x >= p.L || z >= p.D) return GroundZone.None;
            if (g.Get(x, 0, z) == Hardlight.Gen.Ink.Indigo) return GroundZone.Water;
            if (InAny(lane, x, z)) return GroundZone.Convoy;
            foreach (var pl in p.StopPlaza) if (pl.Contains(x, z)) return GroundZone.Convoy;
            foreach (var s in p.Streets) if (s.Area.Contains(x, z)) return GroundZone.Street;
            if (InAny(rail, x, z)) return GroundZone.RailYard;
            if (p.HousingAt != null) foreach (var h in p.HousingAt) if (h.Contains(x, z)) return GroundZone.Housing;
            if (TestYard.Contains(x, z)) return GroundZone.Assembly;
            if (p.EastHalls != null) foreach (var e in p.EastHalls) if (e.Grow(8).Contains(x, z)) return GroundZone.Assembly;
            foreach (var zn in p.Zones)
            {
                if (!zn.Area.Contains(x, z)) continue;
                switch (zn.Name)
                {
                    case "smelter yard": case "slag run": return GroundZone.FurnaceApron;
                    case "cooling towers": return GroundZone.PlantEdge;
                    case "quay": return GroundZone.Quay;
                    case "control spire": return GroundZone.StateApron;
                    default: return GroundZone.WorksYard;   // scrap yard, furnace canyons, east margin
                }
            }
            return GroundZone.WorksYard;
        }

        /// The tile's +V edge (image bottom) faces this world side for a turn r: 0 south, 1 east, 2 north, 3 west (HlGround.hlsl HlTileOf).
        public static int SideOfRot(int r) => r & 3;
        public const int East = 1, West = 2, North = 4, South = 8;
        /// The turn whose +V edge faces a world side bit.
        public static byte RotFacing(int side) => (byte)(side == South ? 0 : side == East ? 1 : side == North ? 2 : 3);

        /// Tile metres (image axes: u right, v down) of cell-local metres l (x east, z north) under turn r and mirror: the twin of HlTileOf.
        public static void TileOf(float lx, float lz, int r, bool mirror, out float tu, out float tv)
        {
            float px = lx - 4f, pz = lz - 4f, qx, qz;
            switch (r & 3) { case 0: qx = px; qz = pz; break; case 1: qx = pz; qz = -px; break; case 2: qx = -px; qz = -pz; break; default: qx = -pz; qz = px; break; }
            tu = (mirror ? -qx : qx) + 4f; tv = 4f - qz;
        }

        public static GroundPlanResult Build(FoundryLevel f, int seed, KitPlanResult kit = null)
        {
            var p = f.Profile; var g = f.Level.Grid;
            var res = new GroundPlanResult { W = (p.L + Cell - 1) / Cell, D = (p.D + Cell - 1) / Cell };
            res.Cells = new GroundCell[res.W * res.D];
            var lane = FoundryStructure.LaneBand(p); var rail = FoundryGen.RailBand(p);
            int W = res.W, D = res.D;

            // ---- zones, gameplay-mark clearance, recolour (the Pave and Rail floor take the concrete on the dock, depot and rail band)
            var reach = Reach(f);
            for (int cz = 0; cz < D; cz++)
                for (int cx = 0; cx < W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    int x = cx * Cell + Cell / 2, z = cz * Cell + Cell / 2;
                    c.Zone = ZoneAt(f, lane, rail, Math.Min(x, p.L - 1), Math.Min(z, p.D - 1));
                    c.Clear = Near(reach, cx * Cell, cz * Cell);
                    var cellR = new Rect2(cx * Cell, cz * Cell, cx * Cell + Cell, cz * Cell + Cell);
                    c.Recolour = p.Dock.Overlaps(cellR) || p.Depot.Overlaps(cellR);
                    foreach (var r in rail) if (r.Overlaps(cellR)) c.Recolour = true;
                }

            // ---- base tiles, tone and wear
            var smelter = p.Smelter.Grow(24);
            for (int cz = 0; cz < D; cz++)
                for (int cx = 0; cx < W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    uint h = H(cx, cz, 1, seed), h2 = H(cx, cz, 2, seed);
                    c.Rot = (byte)(h & 3); c.Mirror = ((h >> 2) & 1) != 0;
                    c.Base = ((h >> 3) & 1) == 0 ? SlabA : SlabB;
                    c.Wear = (byte)(150 + (h2 & 63));
                    if (c.Zone == GroundZone.Water) { c.Base = Water; c.Rot = 0; c.Mirror = false; continue; }
                    int roll = (int)((h >> 8) % 100);
                    if (!c.Clear)
                        switch (c.Zone)
                        {
                            case GroundZone.Housing: c.Base = Tarmac; break;
                            case GroundZone.WorksYard: if (roll < 8) c.Base = Hatch; break;
                            case GroundZone.PlantEdge: if (roll < 16) c.Base = Hatch; break;
                            case GroundZone.FurnaceApron:
                                if (smelter.Contains(cx * Cell + 4, cz * Cell + 4)) c.Base = roll < 40 ? Chequer : roll < 70 ? Scorched : c.Base;
                                else if (roll < 15) c.Base = Scorched;
                                break;
                            case GroundZone.Assembly: if (roll < 45) c.Base = Chequer; break;
                            case GroundZone.StateApron: if (roll < 25) c.Base = SlabCross; break;
                            case GroundZone.Quay: if (roll < 10) c.Base = Drain; break;
                        }
                    int t = ZoneTone(c.Zone) + (int)((h2 >> 8) % 7) - 3;
                    if ((int)((h2 >> 12) % (uint)RepourIn(c.Zone)) == 0) t -= 2 + (int)((h2 >> 16) % 3);   // a repour: whole slab, 2-4 steps darker
                    t = Math.Max(ZoneTone(c.Zone) - ToneLow, Math.Min(ZoneTone(c.Zone) + ToneHigh, t));   // FG3: the zone band
                    c.Tone = (sbyte)t;
                }
            // neighbours differ by at least one step (FG3): bump a slab that matches its west or south neighbour
            for (int cz = 0; cz < D; cz++)
                for (int cx = 0; cx < W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    for (int k = 0; k < 3; k++)
                    {
                        bool same = (cx > 0 && res.At(cx - 1, cz).Tone == c.Tone) || (cz > 0 && res.At(cx, cz - 1).Tone == c.Tone);
                        if (!same) break;
                        c.Tone = (sbyte)Math.Max(ZoneTone(c.Zone) - ToneLow, Math.Min(ZoneTone(c.Zone) + ToneHigh, c.Tone + (k == 1 ? -2 : 1)));
                    }
                }

            // ---- water: the sides that meet the quay; the quay edge cells: plate, a hazard band over the water
            for (int cz = 0; cz < D; cz++)
                for (int cx = 0; cx < W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    if (c.Zone != GroundZone.Water) continue;
                    for (int s = 0; s < 4; s++)
                    {
                        int nx = cx + (s == 0 ? 1 : s == 1 ? -1 : 0), nz = cz + (s == 2 ? 1 : s == 3 ? -1 : 0);
                        if (!res.In(nx, nz)) continue;
                        ref var o = ref res.At(nx, nz);
                        if (o.Zone == GroundZone.Water) continue;
                        int side = 1 << s;   // E W N S
                        c.Land |= (byte)side;
                        int back = s == 0 ? West : s == 1 ? East : s == 2 ? South : North;
                        o.Base = Chequer;
                        if (!o.Clear) Overlay(ref o, GroundOverlay.Hazard, RotFacing(back), 0);
                    }
                }
            // the east grid edge is the quay over the past-edge water (FoundryHeroes.Water, x 600-640): plate and a hazard band, unbroken
            for (int cz = 0; cz < D; cz++)
            {
                int cx = W - 1; ref var c = ref res.At(cx, cz);
                if (c.Zone == GroundZone.Water || c.Zone == GroundZone.None) continue;
                int x = p.L - 1, z = Math.Min(cz * Cell + 4, p.D - 1);
                if (g.Get(x, 1, z) != 0) continue;   // a wall stands on the edge
                c.Base = Chequer;
                if (!c.Clear && c.Overlay == GroundOverlay.None) Overlay(ref c, GroundOverlay.Hazard, RotFacing(East), 0);
            }

            // ---- joints: none at a wall foot (the kerb ink draws that line already)
            for (int cz = 0; cz < D; cz++)
                for (int cx = 0; cx < W; cx++)
                {
                    ref var c = ref res.At(cx, cz);
                    if (c.Zone == GroundZone.Water) continue;
                    int x0 = cx * Cell, z0 = cz * Cell;
                    if (WallNear(g, x0 + Cell, z0, true)) c.DropJoints |= East;
                    if (WallNear(g, x0, z0, true)) c.DropJoints |= West;
                    if (WallNear(g, x0, z0 + Cell, false)) c.DropJoints |= North;
                    if (WallNear(g, x0, z0, false)) c.DropJoints |= South;
                }

            Rails(f, res, seed);
            Lines(f, res, lane);
            Trenches(f, res);   // slice F2: Gen's trenches are voxel truth, so they go before the door numbers, which keep off them
            Doors(f, res, kit, seed);
            BayCorners(res, seed);
            Hazards(f, res);
            Stains(f, res, seed);
            Pieces(f, res, seed);
            ReliefPieces(f, res);
            return res;
        }

        static void Overlay(ref GroundCell c, GroundOverlay o, byte rot, byte sub) { c.Overlay = o; c.OvRot = rot; c.Sub = sub; }

        // True when a wall stands within 1.5 m of the cell border at (bx, bz) (a vertical border at x = bx if vertical, else a horizontal one
        // at z = bz) on two of three samples along it.
        static bool WallNear(VoxelGrid g, int bx, int bz, bool vertical)
        {
            int hits = 0;
            for (int k = 1; k <= 3; k++)
            {
                bool hit = false;
                for (int d = -2; d <= 1 && !hit; d++)
                {
                    int x = vertical ? bx + d : bx + k * 2, z = vertical ? bz + k * 2 : bz + d;
                    if (x < 0 || z < 0 || x >= g.W || z >= g.D) continue;
                    if (g.Get(x, 1, z) != 0) hit = true;
                }
                if (hit) hits++;
            }
            return hits >= 2;
        }

        // ---- gameplay marks: where the floor stays quiet (look paper rule 1)
        struct Disc { public float X, Z, R; }
        static List<Disc> Reach(FoundryLevel f)
        {
            var p = f.Profile; var o = new List<Disc>();
            foreach (var t in p.TruckAt) o.Add(new Disc { X = t[0], Z = t[1], R = 8 });
            foreach (var cs in p.ControlAt) foreach (var c in cs) o.Add(new Disc { X = c[0], Z = c[1], R = Math.Max(4, c[2] + 2) });
            foreach (var r in new[] { p.PodPad, p.PodPadB, p.InsertPad, p.Pickup, p.Cache })
                o.Add(new Disc { X = (r.X0 + r.X1) * 0.5f, Z = (r.Z0 + r.Z1) * 0.5f, R = Math.Max(r.W, r.D) * 0.75f + 2 });
            o.Add(new Disc { X = p.T[0], Z = p.T[1], R = p.ExtractR + p.DiscMargin + 2 });
            foreach (var m in f.Level.Marks)
                if (m.Kind == MarkKind.Site || m.Kind == MarkKind.Support || m.Kind == MarkKind.Valve || m.Kind == MarkKind.Gate || m.Kind == MarkKind.Pit)
                    o.Add(new Disc { X = m.X + 0.5f, Z = m.Z + 0.5f, R = 4 });
            return o;
        }

        static bool Near(List<Disc> reach, int x0, int z0)
        {
            foreach (var d in reach)
            {
                float dx = Math.Max(Math.Max(x0 - d.X, 0f), d.X - (x0 + Cell)), dz = Math.Max(Math.Max(z0 - d.Z, 0f), d.Z - (z0 + Cell));
                if (dx * dx + dz * dz < d.R * d.R) return true;
            }
            return false;
        }

        // True when the cell may take paint (a yard-like or street zone, not a quiet one, no strip in it).
        static bool Paintable(in GroundCell c) => !c.Clear && c.Zone != GroundZone.Water && c.Zone != GroundZone.None && c.S0.Kind == GroundStripKind.None;
    }
}
