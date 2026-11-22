using System.Collections.Generic;
using Hardlight.Gen;
using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // The Undercity visible pass, sub-slice A (BOARD.md "Undercity visible pass: plan", 2026-11-22; ASSET-100 canon fight street and sign kit):
    // where the Undercity's signs at three heights, its open shop mouths and stalls, its roof clutter and roof lines and its sign-lit puddles go.
    // Pure placement: the same district and seed always give the same list, read only from the grid, the level's band edges and marks and the
    // district's chunk ids; its own hash stream (Stream), never the sim's RNG; nothing here is a rule, nothing has a collider, nothing reads
    // LookProfile (the builder reads `look undercity`). The tech-artist's UndercityDressing meshes the pieces (one glow, one lit, one halo
    // material, HlDressing's 32 m regions) and hangs each on its Chunk like HlDressing's signs.
    //
    // Piece contract (UcPiece), all in grid metres (1 voxel = 1 m), y up:
    //   Pos    the centre of the piece's box. Lines: the first anchor (End is the second).
    //   Size   x = width along the wall (or along the roof edge the piece faces), y = height, z = depth out from the wall face (proud).
    //          Roof clusters: x and z are the footprint (x along world x, z along world z), y the height over the roof top.
    //          Lines: x = the gauge (0.15 m at least). Puddles: x along the wall, z out from it, y = 0.
    //   Dir    the outward facing, HlDressing's directions: 0 +x, 1 -x, 2 +z, 3 -z (HlDressing.Outward). -1 for roof clusters and lines.
    //   Proud  wall pieces: how far the piece's tip stands out from the wall face (metres; Size.z for flat pieces, arm plus panel for blades).
    //   Floor  the street floor y in front of a wall piece (Cy); for roof pieces the roof's top y + 1 (where clutter stands).
    //   Base   roof frames: the y the legs stand on (roof top + 1); the panel's bottom is Pos.y - Size.y / 2.
    //   Colour the role (UcColour); UndercityPlan.Hex gives its colour. Lit: drawn on the glow material (false: lit material, unlit State notices).
    //   Glyphs indices into the sign glyph set (Resources/Undercity/sign-glyphs.json, ASSET-101): read left to right, or top to bottom on a blade.
    //   Flicker steady, hum, stutter or a dead segment, by placement hash (HlNeon's _Hum); State notices and structure are Steady.
    //   Chunk  the district chunk the piece rides (falls with, goes when it lands or breaks); Chunk2 the second anchor of a line (0 = none).
    //   Cx, Cy, Cz  the wall cell it hangs on (x, floor y, z), or the roof cell under a roof piece (Cy = the roof's top y).
    //   Group  roof clusters and frames: the roof's id (pieces of one roof share it); lines: the first roof's. 0 for street pieces.
    //   Variant a stable 0..255 pick per piece, so a mesh kit (kr0's, later) or placeholder boxes (now) choose a variant without a new hash.
    //   No mesh, prefab or material is named here: Shape, Band, Size, Dir and Colour are all a mesh source needs.
    //   Shop   the shop kind a sign, mouth or puddle belongs to (its colour comes from it).
    public enum UcShape : byte
    {
        // signs (UcBand Stall, Blade, Roof)
        SignBox, SignPill, SignRound, StateNotice,          // stall 2 to 4 m, flat on the wall, at most 0.6 m proud
        SignBlade, SignBladeStack, SignArrow, SignGrille,   // blade 4 to 10 m, at most 1.2 m proud
        RoofFrame,                                          // roof 12 m and up over the street, on legs
        // shop mouths (UcBand Mouth)
        MouthGlow, Counter, Awning,
        // ground
        Puddle,
        // roof clutter (UcBand RoofClutter): one mesh each
        WaterTank, RoofShack, Antenna, Dish,
        // lines between neighbouring roofs (UcBand Line), above 12 m
        CableLine, LaundryLine
    }

    public enum UcBand : byte { Stall, Blade, Roof, Mouth, Ground, RoofClutter, Line }

    /// Colour roles (tech-artist look half s2 item 4 and the sign table): commerce is amber, cyan and lime, violet and white, and crew pink inside
    /// the shop-neon allowance; State notices white on red, unlit; red never on commerce; structure in the State greys.
    public enum UcColour : byte { Food, Repair, Salvage, Bar, BarWhite, Crew, StateRed, Warm, Structure, Canvas, Laundry }

    public enum UcShop : byte { Food, Repair, Bar, Crew }

    public enum UcFlicker : byte { Steady, Hum, Stutter, DeadSegment }

    public struct UcPiece
    {
        public UcShape Shape; public UcBand Band;
        public Vector3 Pos, Size, End;
        public int Dir; public float Proud, Floor, Base, Sag;
        public UcColour Colour; public bool Lit, Big;
        public int[] Glyphs;
        public UcFlicker Flicker;
        public int Chunk, Chunk2;
        public int Cx, Cy, Cz;
        public byte Variant;       // a placement-hash pick (0..255) for a kit with several meshes per shape: mesh = kit[Shape][Variant % count]
        public int Group;          // roof pieces: the roof they stand on (one id per roof, so a roof's clutter can merge into one mesh); 0 on the street
        public UcShop Shop;

        public bool IsSign => Band == UcBand.Stall || Band == UcBand.Blade || Band == UcBand.Roof;
        /// The outward unit normal of a wall piece (zero for roof clutter and lines).
        public Vector3 Normal => Dir < 0 ? Vector3.zero : HlDressing.Outward(Dir);
        public float Bottom => Pos.y - Size.y * 0.5f;
        public float Top => Pos.y + Size.y * 0.5f;
    }

    public static partial class UndercityPlan
    {
        public const int Stream = 0x5C17;                // its own hash stream: no other placement moves when this one changes
        public const float LaneWidth = HlDressing.LaneWidth;   // the fight lane down a street's middle (16 m)
        public const float StallLo = 2f, StallHi = 4f, BladeLo = 4f, BladeHi = 10f, RoofLo = 12f;
        public const float StallProud = 0.6f, BladeProud = 1.2f;
        public const float LineClear = 12f, LineGauge = 0.3f, SetBack = 2f;   // gauge 0.3 m (round 3, city-planner item 6: 0.15 m is under a pixel at the play camera)
        public const int Bay = 4;                          // shop bays along a ground floor
        public const int MouthShare = 50;                  // percent of street-facing shop bays that open (40 to 60)
        public const float VaultKeep = 8f, CameraKeep = 4f, PerchKeep = 6f;

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        /// The hex of a colour role (no '#').
        public static string Hex(UcColour c)
        {
            switch (c)
            {
                case UcColour.Food: return "ffb03a";
                case UcColour.Repair: return "38e1ff";
                case UcColour.Salvage: return "b6f23a";
                case UcColour.Bar: return "a46bff";
                case UcColour.BarWhite: return "f2eeff";
                case UcColour.Crew: return "ff4f9a";
                case UcColour.StateRed: return "b8283c";
                case UcColour.Warm: return "ffd08a";
                case UcColour.Canvas: return "6f5a4a";
                case UcColour.Laundry: return "cfc4ad";
                default: return "3b4048";
            }
        }
        public static Color ColourOf(UcColour c) => Feel.HlPalette.Hex(Hex(c));
        public static bool Commerce(UcColour c) => c == UcColour.Food || c == UcColour.Repair || c == UcColour.Salvage || c == UcColour.Bar || c == UcColour.BarWhite || c == UcColour.Crew;

        static uint H(int a, int b, int c, int d, int seed) => HlDressing.Hash(a, b, c, d, seed ^ Stream);

        /// The district's Undercity pieces with the shipped glyph set (Resources/Undercity/sign-glyphs.json).
        public static List<UcPiece> Place(District d, int seed) => Place(d, seed, Glyphs);

        public static List<UcPiece> Place(District d, int seed, UcGlyphSet glyphs) => Place(d.Level, d.ChunkOf, seed, glyphs);

        /// The same placement from a level alone (chunkOf null: every Chunk is 0), for seed sweeps that skip carving the district.
        public static List<UcPiece> Place(RaidLevel lv, ushort[] chunkOf, int seed, UcGlyphSet glyphs)
        {
            var list = new List<UcPiece>();
            PlaceInto(lv, chunkOf, seed, glyphs, list);
            return list;
        }

        /// Fills list and returns the number of 4 m shop bays it dressed (neon allowed, off the vault faces): what the sign density is counted against.
        public static int PlaceInto(RaidLevel lv, ushort[] chunkOf, int seed, UcGlyphSet glyphs, List<UcPiece> list)
        {
            if (lv == null || lv.Grid == null || lv.Profile != ProfileId.Undercity) return 0;   // the Foundry and the Lab arena place none
            var c = new Ctx { Lv = lv, G = lv.Grid, ChunkOf = chunkOf, Seed = seed, Glyphs = glyphs ?? UcGlyphSet.Empty, MaxX = Mathf.Min(lv.AvA, lv.Grid.W - 1) };
            foreach (var m in lv.Marks)
            {
                if (m.Kind == MarkKind.Vault) c.Vaults.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
                else if (m.Kind == MarkKind.Camera) c.Cameras.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
                else if (m.Kind == MarkKind.Turret || m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot || m.Kind == MarkKind.RoofEdge || m.Kind == MarkKind.Insert)
                    c.Perches.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
            }
            foreach (var p in lv.Pockets) c.Perches.Add(new Vector2(p.X + 0.5f, p.Z + 0.5f));
            int first = list.Count;
            Street(c, list);
            Roofs(c, list);
            for (int i = first; i < list.Count; i++)
            {
                var p = list[i];
                p.Variant = (byte)(H(Mathf.FloorToInt(p.Pos.x * 4f), Mathf.FloorToInt(p.Pos.y * 4f), Mathf.FloorToInt(p.Pos.z * 4f), 900 + (int)p.Shape, seed) >> 24);
                list[i] = p;
            }
            return c.ShopBays;
        }

        sealed class Ctx
        {
            public RaidLevel Lv; public VoxelGrid G; public ushort[] ChunkOf; public int Seed, MaxX, ShopBays; public UcGlyphSet Glyphs;
            public readonly List<Vector2> Vaults = new List<Vector2>(), Cameras = new List<Vector2>(), Perches = new List<Vector2>();
        }

        static bool Near(List<Vector2> pts, float x, float z, float r)
        {
            foreach (var p in pts) if ((p.x - x) * (p.x - x) + (p.y - z) * (p.y - z) < r * r) return true;
            return false;
        }

        // The chunk at a cell, looking down up to 3 cells (HlDressing.Chunk); 0 without chunk ids.
        static int ChunkAt(Ctx c, int x, int y, int z)
        {
            var g = c.G;
            if (c.ChunkOf == null || !g.InBounds(x, y, z)) return 0;
            for (int k = 0; k < 4 && y - k >= 0; k++) { int id = c.ChunkOf[g.Index(x, y - k, z)]; if (id != 0) return id; }
            return 0;
        }

        // ---- the glyph set (ASSET-101): [glyph][stroke][point][x, y] on a 3 x 3 grid

        public sealed class UcGlyphSet
        {
            public static readonly UcGlyphSet Empty = new UcGlyphSet(new List<int[][]>());
            readonly List<int[][]> glyphs;   // per glyph, per stroke: x0, y0, x1, y1, ... grid points
            public UcGlyphSet(List<int[][]> g) { glyphs = g; }
            public int Count => glyphs.Count;
            public int[][] Strokes(int i) => glyphs[i];

            /// Parses the ASSET-101 candidates.json shape: an array of glyphs, each an array of strokes, each an array of [x, y] points.
            public static UcGlyphSet Parse(string json)
            {
                var all = new List<int[][]>();
                if (string.IsNullOrEmpty(json)) return new UcGlyphSet(all);
                var strokes = new List<int[]>(); var pts = new List<int>();
                int depth = 0, num = 0; bool inNum = false, neg = false;
                foreach (char ch in json)
                {
                    if (ch >= '0' && ch <= '9') { num = num * 10 + (ch - '0'); inNum = true; continue; }
                    if (ch == '-') { neg = true; continue; }
                    if (inNum) { pts.Add(neg ? -num : num); num = 0; inNum = false; neg = false; }
                    if (ch == '[') depth++;
                    else if (ch == ']')
                    {
                        if (depth == 3) { strokes.Add(pts.ToArray()); pts.Clear(); }        // a stroke ends
                        else if (depth == 2) { all.Add(strokes.ToArray()); strokes.Clear(); }   // a glyph ends
                        depth--;
                    }
                }
                return new UcGlyphSet(all);
            }
        }

        static UcGlyphSet glyphs;
        /// The shipped glyph set, read once from Resources/Undercity/sign-glyphs.json (swap the script by replacing the file); empty if missing.
        public static UcGlyphSet Glyphs
        {
            get
            {
                if (glyphs != null) return glyphs;
                var t = Resources.Load<TextAsset>(GlyphResource);
                glyphs = t == null ? UcGlyphSet.Empty : UcGlyphSet.Parse(t.text);
                return glyphs;
            }
        }
        public const string GlyphResource = "Undercity/sign-glyphs";
    }
}
