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
    //   Words  indices into the sign words (Resources/Undercity/sign-words.json, ASSET-101 r2: real English and traditional Chinese words by shop
    //          kind), one per face (three on a blade stack, one a blade); none on a State notice. Script: the English line, the Chinese line
    //          (top to bottom on a blade) or both (big roof frames, Chinese over English).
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

    /// The sign word kinds (the word list's, in its order): a shop kind's signs take words of one of these (UndercityPlan.WordKind).
    public enum UcWordKind : byte { Food, Repair, Bar, Clinic, Pawn, Hotel, Market, Crew }

    /// Which line of a word a sign shows: English, Chinese (top to bottom on a blade) or both (Chinese over English).
    public enum UcScript : byte { En, Zh, Both }

    public enum UcFlicker : byte { Steady, Hum, Stutter, DeadSegment }

    public struct UcPiece
    {
        public UcShape Shape; public UcBand Band;
        public Vector3 Pos, Size, End;
        public int Dir; public float Proud, Floor, Base, Sag;
        public UcColour Colour; public bool Lit, Big;
        public int[] Words; public UcScript Script;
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
        public const float StallLo = 2f, StallHi = 4f, BladeLo = 8f, BladeHi = 14f, RoofLo = 12f;   // C1 (kr0 2026-12-01): blade signs and ads start at 8 m, above the shopfront band
        public const float StallProud = 0.3f, BladeProud = 1.2f;
        /// C1: nothing on a wall below WallLow metres stands more than LowProud proud (it is a metre of a mech's width: a unit walks through the kerb), from WallLow up BladeProud.
        public const float WallLow = 8f, LowProud = 0.3f, AwningProud = 0.28f;
        public const float LineClear = 12f, LineGauge = 0.3f, SetBack = 2f;   // gauge 0.3 m (round 3, city-planner item 6: 0.15 m is under a pixel at the play camera)
        public const int Bay = 4;                          // shop bays along a ground floor
        public const int MouthShare = 50;                  // percent of street-facing shop bays that open (40 to 60)
        public const float VaultKeep = 8f, CameraKeep = 4f, PerchKeep = 6f;

        /// K3 (kr0 2026-12-01: the blank grey hanging cloth reads as a missing texture): laundry cloths, tarp strips and plaza sails are off. The wires, the string
        /// lights and the red State banner stay. Task A1 of design/plans/2026-12-01-undercity-visual-plan.md brings cloth back as textured pieces: set this true (and
        /// give UndercityDressing's cloth a texture) and the planner places laundry, tarp and sail spans again, the builder draws them. Tests may flip it.
        public static bool ClothOn = true;

        static readonly List<Vector2> laundrySpots = new List<Vector2>();   // A1: where a laundry line or tarp span hangs (one per 40 m: 1 to 2 a view)
        public const float LaundryGap = 14f;
        static bool LaundryFree(float x, float z) { foreach (var q in laundrySpots) if ((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z) < LaundryGap * LaundryGap) return false; return true; }

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };

        /// The hex of a colour role (no '#').
        public static string Hex(UcColour c)
        {
            switch (c)
            {
                case UcColour.Food: return "ffb03a";
                case UcColour.Repair: return "ff7a1f";   // S1 palette: sodium amber, orange, warm white, red; no cyan, lime or violet on a shop
                case UcColour.Salvage: return "e8452c";
                case UcColour.Bar: return "fff0d0";
                case UcColour.BarWhite: return "fff6e6";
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

        /// The district's Undercity pieces with the shipped sign words (Resources/Undercity/sign-words.json).
        public static List<UcPiece> Place(District d, int seed) => Place(d, seed, Font);

        public static List<UcPiece> Place(District d, int seed, UcSignFont font) => Place(d.Level, d.ChunkOf, seed, font);

        /// The same placement from a level alone (chunkOf null: every Chunk is 0), for seed sweeps that skip carving the district.
        public static List<UcPiece> Place(RaidLevel lv, ushort[] chunkOf, int seed, UcSignFont font)
        {
            var list = new List<UcPiece>();
            PlaceInto(lv, chunkOf, seed, font, list);
            return list;
        }

        /// Fills list and returns the number of 4 m shop bays it dressed (neon allowed, off the vault faces): what the sign density is counted against.
        public static int PlaceInto(RaidLevel lv, ushort[] chunkOf, int seed, UcSignFont font, List<UcPiece> list)
        {
            if (lv == null || lv.Grid == null || lv.Profile != ProfileId.Undercity) return 0;   // the Foundry and the Lab arena place none
            var c = new Ctx { Lv = lv, G = lv.Grid, ChunkOf = chunkOf, Seed = seed, Font = font ?? UcSignFont.Empty, MaxX = Mathf.Min(lv.AvA, lv.Grid.W - 1) };
            foreach (var m in lv.Marks)
            {
                if (m.Kind == MarkKind.Vault) c.Vaults.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
                else if (m.Kind == MarkKind.Camera) c.Cameras.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
                else if (m.Kind == MarkKind.Turret || m.Kind == MarkKind.Perch || m.Kind == MarkKind.SniperSpot || m.Kind == MarkKind.RoofEdge || m.Kind == MarkKind.Insert)
                    c.Perches.Add(new Vector2(m.X + 0.5f, m.Z + 0.5f));
            }
            foreach (var p in lv.Pockets) c.Perches.Add(new Vector2(p.X + 0.5f, p.Z + 0.5f));
            // Undercity pass C: a whole kit building is its own view; pass A's dressing skips its columns (1 m round it)
            if (lv.Under != null)
                foreach (var l in lv.Under.Lots)
                {
                    if (l.Kind != UcLotKind.Kit) continue;
                    if (c.Kit == null) c.Kit = new bool[c.G.W * c.G.D];
                    for (int z = Mathf.Max(0, l.KZ - 1); z < Mathf.Min(c.G.D, l.KZ + l.KD + 1); z++)
                        for (int x = Mathf.Max(0, l.KX - 1); x < Mathf.Min(c.G.W, l.KX + l.KW + 1); x++) c.Kit[z * c.G.W + x] = true;
                }
            int first = list.Count;
            laundrySpots.Clear();
            Street(c, list);
            Roofs(c, list);
            for (int i = first; i < list.Count; i++)
            {
                var p = list[i];
                p.Variant = (byte)(H(Mathf.FloorToInt(p.Pos.x * 4f), Mathf.FloorToInt(p.Pos.y * 4f), Mathf.FloorToInt(p.Pos.z * 4f), 900 + (int)p.Shape, seed) >> 24);
                list[i] = p;
            }
            TrimSigns(list, first, c.ShopBays);
            return c.ShopBays;
        }

        public const float SignsPer8Max = 2.5f;   // K2: was 2.95
        /// S1: shop signs (stalls and blades, not a corner stack's) stay at or under SignsPer8Max per 8 m of shop frontage (2 per bay); a map over
        /// it loses its least visible signs first: the smallest face, then the highest, ties by position. One rule, no list of places.
        static void TrimSigns(List<UcPiece> list, int first, int bays)
        {
            int max = Mathf.FloorToInt(SignsPer8Max * bays * 0.5f);
            var idx = new List<int>();
            for (int i = first; i < list.Count; i++) { var p = list[i]; if ((p.Band == UcBand.Stall || p.Band == UcBand.Blade) && !(p.Band == UcBand.Blade && p.Big)) idx.Add(i); }
            if (idx.Count <= max) return;
            idx.Sort((a, b) =>
            {
                var p = list[a]; var q = list[b];
                int k = (p.Size.x * p.Size.y).CompareTo(q.Size.x * q.Size.y); if (k != 0) return k;
                k = q.Pos.y.CompareTo(p.Pos.y); if (k != 0) return k;
                k = p.Pos.x.CompareTo(q.Pos.x); return k != 0 ? k : p.Pos.z.CompareTo(q.Pos.z);
            });
            var drop = new HashSet<int>();
            for (int i = 0; i < idx.Count - max; i++) drop.Add(idx[i]);
            var keep = new List<UcPiece>();
            for (int i = first; i < list.Count; i++) if (!drop.Contains(i)) keep.Add(list[i]);
            list.RemoveRange(first, list.Count - first); list.AddRange(keep);
        }

        sealed class Ctx
        {
            public RaidLevel Lv; public VoxelGrid G; public ushort[] ChunkOf; public int Seed, MaxX, ShopBays; public UcSignFont Font;
            public bool[] Kit;   // pass C: columns of whole kit buildings (and 1 m round them), which pass A leaves bare
            public bool InKit(int x, int z) => Kit != null && x >= 0 && z >= 0 && x < G.W && z < G.D && Kit[z * G.W + x];
            public readonly List<Vector2> Piles = new List<Vector2>();   // K2: where the kerb piles stand (one an 8 m)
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

        static UcSignFont font;
        /// The shipped sign words and their glyph outlines, read once from Resources/Undercity/sign-words.json (baked by
        /// art/hardlight/kit/kitbash/blender/sign_font.py from the word list); empty if missing.
        public static UcSignFont Font
        {
            get
            {
                if (font != null) return font;
                var t = Resources.Load<TextAsset>(FontResource);
                font = t == null ? UcSignFont.Empty : UcSignFont.Parse(t.text);
                return font;
            }
        }
        public const string FontResource = "Undercity/sign-words";
    }
}
