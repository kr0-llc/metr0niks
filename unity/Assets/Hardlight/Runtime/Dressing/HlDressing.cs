using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using RInk = Hardlight.Gen.Ink;
using CityLabGrid = Hardlight.Gen.VoxelGrid;
using Metr0niks.Core;

namespace Hardlight.Runtime.Dressing
{
    // Street dressing after art/boards-hardlight/ink-gameplay.jpg and ink-level.jpg: blade and fascia neon signs
    // (abstract glyphs, no words), roller shutters with graffiti, AC boxes and pipes, cables slung across streets,
    // crates and bins at the wall foot, and a few neon light pools. View only: placed from the district grid and the
    // district seed with a position hash (never the sim's RNG), no colliders, nothing the sim reads. Everything that
    // juts into a street sits above the nav's 11 m headroom (the mech needs 7 m). Pieces hang off a district chunk: they ride it
    // down when it falls and go when it lands or breaks (HlDressing.Ground.cs).
    public sealed partial class HlDressing : MonoBehaviour
    {
        public enum Kind : byte { Shutter, BladeSign, FasciaSign, AcUnit, Pipe, Crate, Cable, Graffiti, VerticalSign, Trim }

        public struct Item
        {
            public Kind Kind; public int Chunk, Chunk2; public Vector3 Pos; public Vector3 Size; public int Dir; public Color Colour; public int Glyph; public float Sag;
            public int Cx, Cy, Cz;                  // the wall cell it stands on (x, floor y, z)
            public BuildingKind Bld; public long Bkey;   // the kind of its building and which building it is (sign rule)
            public bool State, Ad;                  // State red dressing (stripe, stencil, banner, plates); a megacorp ad face
            public int Word;                        // LookProfile.SignWords: SignWords.All index + 1 (0 = the abstract glyphs)
            public bool Hidden;                     // the seat pass could not hold it on its wall (HlDressing.Seat.cs): drawn by nothing, throws no light
        }

        public readonly List<Item> Items = new List<Item>();
        // fix round W (b): the landmark columns of this build (kit on), the boards they cover (kept in Boards, not drawn) and how much went
        List<Hardlight.Gen.Rect2> landmarkCols; readonly HashSet<int> coveredBoards = new HashSet<int>();
        public int DroppedOnLandmarks { get; private set; }
        public bool BoardCovered(int place) => coveredBoards.Contains(place);
        public IReadOnlyList<Hardlight.Gen.Rect2> LandmarkColumns => landmarkCols;
        public const int MaxLights = 18, Region = 32;
        public const float Headroom = 11f;          // the mech's clearance; anything jutting into a street is above this

        District district;
        Material litMat, shutterMat, neonMat, cableMat, haloMat;
        Texture2D glyphs, stripes;
        SignAtlas words; bool atlasWords, builtWords, builtRoofs, builtKit, builtGround;   // the sign word atlas (LookProfile.SignWords) and what the last Build used
        bool UseWords => atlasWords && words != null;
        public SignAtlas Words => words;
        readonly Dictionary<int, GameObject> regions = new Dictionary<int, GameObject>();
        readonly List<Light> lights = new List<Light>();
        readonly List<int> lightChunks = new List<int>();         // the chunk of the sign each neon pool hangs off
        readonly HashSet<int> gone = new HashSet<int>();
        readonly HashSet<int> dirtyRegions = new HashSet<int>();
        // crates and bins stand at the wall foot, inside the mech's walk band: each is its own object, and the mech
        // tramples it (gone, with a puff of dust) as soon as the mech's foot reaches it, so feet never pass through
        readonly List<(Transform t, Item it)> crates = new List<(Transform, Item)>();
        public const float MechHalfFoot = 2.5f;
        public event System.Action<Vector3> Trampled;

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };
        static readonly Color NeonPink = HlPalette.Hex("ff4f9a"), NeonCyan = HlPalette.Hex("44e0ff"), NeonWarm = HlPalette.Hex("fff0d0"), NeonAmber = HlPalette.Hex("ffb03a"), NeonOrange = HlPalette.Hex("ff7a1f");

        // ---- placement (pure: the same district and seed always give the same list; EditMode tests read it)

        public static uint Hash(int a, int b, int c, int d, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)a * 0x85EBCA77u; h = (h << 13) | (h >> 19); h *= 5u; h += 0xE6546B64u;
                h ^= (uint)b * 0xC2B2AE3Du; h = (h << 13) | (h >> 19); h *= 5u; h += 0xE6546B64u;
                h ^= (uint)c * 0x27D4EB2Fu; h = (h << 13) | (h >> 19); h *= 5u; h += 0xE6546B64u;
                h ^= (uint)d * 0x165667B1u; h ^= h >> 16; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
                return h;
            }
        }

        // Clutter stays off the walking lanes (kr0, 2026-11-03: "they collide with things"): crates, bins and dumpsters stand at a wall
        // foot only where the street across from that wall is open for LaneWidth metres plus the prop, so a mech, a walker, a Bulwark
        // and the boss always have a clear corridor down every street. Counts are capped; the chance is low enough that the cap is a safety.
        public const float LaneWidth = 16f;
        public const int MaxStartRubble = 20;
        public const int CrateChance = 36, MaxCrates = 170;
        /// K2: the Undercity's slot thresholds (of 256) for the old wall items, thinned from 200 / 150 / 140 / 80 and 36 (the Foundry keeps them).
        public const int UcCorniceShare = 110, UcBandShare = 70, UcAcShare = 70, UcPipeShare = 40, UcCrateChance = 10;
        static int crateCount;

        // Free metres from the wall face across the street along direction dir, at the height of a crate (stops at the first solid cell).
        public static int FreeRun(CityLabGrid g, int x, int y, int z, int dir, int max = 40)
        {
            int s = 1;
            for (; s <= max; s++)
            {
                int px = x + DX[dir] * s, pz = z + DZ[dir] * s;
                if (!g.InBounds(px, y, pz) || g.Get(px, y, pz) != 0 || g.Get(px, y + 1, pz) != 0 || g.Get(px, y + 2, pz) != 0) break;
            }
            return s - 1;
        }

        // True when a wall (any solid cell from one to three metres up) stands within r metres of the cell: the edge of the street, not its lane.
        public static bool NearWall(CityLabGrid g, int x, int y, int z, int r)
        {
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                    if (g.Get(x + dx, y + 1, z + dz) != 0 || g.Get(x + dx, y + 2, z + dz) != 0) return true;
            return false;
        }

        // The context one Place run carries: building labels (one flood fill per floor slice), the one neon colour of each building,
        // the lit signs already on each wall run (spacing), the shutters that fascias may hang over, the ad faces so far.
        internal sealed class PlaceCtx
        {
            public Hardlight.Gen.RaidLevel Lv; public bool Rule, Kinds, Words; public int Seed;
            readonly Dictionary<int, int[]> labels = new Dictionary<int, int[]>();
            public readonly Dictionary<long, Color> Neon = new Dictionary<long, Color>();
            public readonly Dictionary<long, int> WordOf = new Dictionary<long, int>();
            public readonly Dictionary<long, List<Vector2>> Lit = new Dictionary<long, List<Vector2>>();   // per wall run: (along, half width) of each lit sign
            public readonly List<ShutterAt> Shutters = new List<ShutterAt>();
            public int Ads; public Vector3 LastAd = new Vector3(-9999f, 0f, -9999f);

            public struct ShutterAt { public Item It; public int Wall; public Band Band; public BuildingKind Bk; public long Bkey; public uint H; }

            // The connected solid area of the floor slice yy that holds (x, z): one building (two that touch are one, but bands stay apart).
            public long BuildingKey(CityLabGrid g, Band band, int yy, int x, int z)
            {
                if (!labels.TryGetValue(yy, out var lab))
                {
                    lab = new int[g.W * g.D]; int next = 0; var stack = new Stack<int>();
                    for (int i = 0; i < lab.Length; i++)
                    {
                        if (lab[i] != 0 || g.Get(i % g.W, yy, i / g.W) == 0) continue;
                        lab[i] = ++next; stack.Push(i);
                        while (stack.Count > 0)
                        {
                            int c = stack.Pop(), cx = c % g.W, cz = c / g.W;
                            for (int d = 0; d < 4; d++)
                            {
                                int px = cx + DX[d], pz = cz + DZ[d];
                                if (px < 0 || pz < 0 || px >= g.W || pz >= g.D) continue;
                                int n = pz * g.W + px;
                                if (lab[n] == 0 && g.Get(px, yy, pz) != 0) { lab[n] = next; stack.Push(n); }
                            }
                        }
                    }
                    labels[yy] = lab;
                }
                return ((long)band << 56) | ((long)yy << 40) | (long)lab[z * g.W + x];
            }

            public Color NeonOf(long bkey, Color pick) { if (!Neon.TryGetValue(bkey, out var c)) Neon[bkey] = c = EggBuilding(bkey) ? NeonPink : pick; return c; }
        }

        // Steps along the wall from (x, y, z) facing dir to where the wall face ends (a building corner), the nearer side; 1 means the
        // cell is the last of the run. A blade or vertical sign hangs within 2 steps (1.5 m of the corner).
        public static int CornerSteps(CityLabGrid g, int x, int y, int z, int dir)
        {
            int ax = DX[dir] != 0 ? 0 : 1, az = DX[dir] != 0 ? 1 : 0, best = 99;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 1; k <= 6; k++)
                {
                    int px = x + ax * s * k, pz = z + az * s * k;
                    bool face = g.Get(px, y + 2, pz) != 0 && g.Get(px + DX[dir], y + 2, pz + DZ[dir]) == 0;
                    if (!face) { best = Mathf.Min(best, k); break; }
                }
            return best;
        }

        static long RunKey(int dir, int x, int z, int y) => ((long)dir << 56) | ((long)(dir < 2 ? x : z) << 32) | (uint)y;
        static float Along(int dir, int x, int z) => (dir < 2 ? z : x) + 0.5f;
        // Clear of every lit sign already on the run: at least gap metres between centres and never closer than the two half widths plus half a metre
        // (a fascia is 7 to 10 m wide, so a blade or another fascia cannot overlap it in plan).
        static bool Spaced(Dictionary<long, List<Vector2>> lit, long run, float along, float half, float gap)
        {
            if (!lit.TryGetValue(run, out var l)) return true;
            foreach (var a in l) if (Mathf.Abs(a.x - along) < Mathf.Max(gap, a.y + half + 0.5f)) return false;
            return true;
        }
        static void AddLit(Dictionary<long, List<Vector2>> lit, long run, float along, float half)
        {
            if (!lit.TryGetValue(run, out var l)) lit[run] = l = new List<Vector2>();
            l.Add(new Vector2(along, half));
        }

        // Glyph sets (the atlas is 64 cells): shop signs 0..39, State plates 40..47, megacorp ads 48..63.
        public static int ShopGlyph(uint h) => (int)(h % 40u);
        public static int StateGlyph(uint h) => 40 + (int)(h % 8u);
        public static int AdGlyph(uint h) => 48 + (int)(h % 16u);

        // Sign words (LookProfile.SignWords): one shop name per building (its key), so every sign of a building says the same thing.
        static uint WordKey(long bkey, uint h, int seed) => bkey == 0 ? h : Hash((int)bkey, (int)(bkey >> 32), 17, 0, seed);
        static int ShopWord(PlaceCtx ctx, BuildingKind bk, long bkey, uint h, Color neon)
        {
            if (!ctx.Words) return 0;
            long wk = bkey ^ ((long)bk << 52);   // two touching buildings share a key; each wall kind is its own shop
            if (bkey != 0 && ctx.WordOf.TryGetValue(wk, out int w)) return w;
            uint key = WordKey(bkey, h, ctx.Seed);
            w = 1 + SignWords.Shop(bk, key);
            // kr0 Noodle only on a building whose neon is already brand pink (one neon colour per building, and the 0 is pink)
            // S1: the one pink building is the kr0 egg's: one building key in Kr0OneIn is the Krew's (its neon is pink, see NeonOf), and a noodle shack
            // of it carries the egg; every other building's neon is sodium (Pick has no pink or cyan), so the building keeps one colour
            if (EggBuilding(bkey) && bk == BuildingKind.Noodle) w = 1 + System.Array.FindIndex(SignWords.All, e => e.PinkZero);
            else if (SignWords.All[w - 1].PinkZero) w = 1 + SignWords.ShopNoEgg(bk, key);
            _ = neon;
            if (bkey != 0) ctx.WordOf[wk] = w;
            return w;
        }
        /// kr0 Noodle is brand pink whatever the building's neon (the 0 is pink); a megacorp face is its own cyan or magenta.
        public static Color WordColour(int word, Color c) { var w = SignWords.Of(word); return w.HasValue && w.Value.PinkZero ? SignWords.Kr0Pink : c; }

        public static List<Item> Place(District d, int seed)
        {
            var list = new List<Item>(); crateCount = 0;
            var g = d.Grid;
            var taken = new HashSet<long>();
            var ctx = new PlaceCtx { Lv = d.Level, Rule = LookProfile.SignRule, Kinds = LookProfile.Kinds, Words = LookProfile.SignWords, Seed = seed };
            for (int z = 2; z < g.D - 2; z += 2)
                for (int x = 2; x < g.W - 2; x += 2)
                    for (int dir = 0; dir < 4; dir++)
                    {
                        int nx = x + DX[dir], nz = z + DZ[dir];
                        // every floor in the neighbour column with full mech headroom over it (street, deck, plaza)
                        for (int y = 1; y < g.H - 12; y++)
                        {
                            if (g.Get(nx, y, nz) != 0 || g.Get(nx, y - 1, nz) == 0) continue;
                            bool clear = true;
                            for (int k = 0; k < (int)Headroom && clear; k++) if (g.Get(nx, y + k, nz) != 0) clear = false;
                            if (!clear) continue;
                            int wall = 0; while (y + wall < g.H && g.Get(x, y + wall, z) != 0) wall++;
                            if (wall < 5) continue;
                            Consider(d, seed, x, y, z, dir, wall, list, taken, ctx);
                        }
                    }
            if (ctx.Rule) Fascias(d, ctx, list);
            if (ctx.Rule) TrimLit(g, list);
            return list;
        }

        /// Lit signs a map may carry: the original rate, 60 over the old 480 x 336 m district (0.372 per 1,000 m2), scaled by the footprint.
        public static double LitCap(CityLabGrid g) => 60.0 / (480 * 336) * (g.W * g.D);
        public const int LitMargin = 2;

        /// S1 (kr0 2026-11-23, lead): a map over the lit-sign density cap loses its least visible lit signs until it is LitMargin under: the smallest
        /// face first, then the highest, ties by position (no list of places). Ad faces are not counted (they are the megacorp's, at most two).
        static void TrimLit(CityLabGrid g, List<Item> list)
        {
            int target = Mathf.FloorToInt((float)LitCap(g)) - LitMargin;
            var lit = new List<int>();
            for (int i = 0; i < list.Count; i++) { var it = list[i]; if (!it.Ad && (it.Kind == Kind.BladeSign || it.Kind == Kind.FasciaSign || it.Kind == Kind.VerticalSign)) lit.Add(i); }
            if (lit.Count <= target) return;
            lit.Sort((a, b) =>
            {
                var p = list[a]; var q = list[b];
                int c = (p.Size.x * p.Size.y).CompareTo(q.Size.x * q.Size.y); if (c != 0) return c;
                c = q.Pos.y.CompareTo(p.Pos.y); if (c != 0) return c;
                c = p.Pos.x.CompareTo(q.Pos.x); return c != 0 ? c : p.Pos.z.CompareTo(q.Pos.z);
            });
            var drop = new HashSet<int>();
            for (int i = 0; i < lit.Count - target; i++) drop.Add(lit[i]);
            var keep = new List<Item>(list.Count - drop.Count);
            for (int i = 0; i < list.Count; i++) if (!drop.Contains(i)) keep.Add(list[i]);
            list.Clear(); list.AddRange(keep);
        }

        // One chunk id for a piece at height py on the wall column (x, z) of a wall standing wall metres from floor y.
        static int ChunkAt(District d, int x, int y, int z, int wall, float py) => Chunk(d, x, Mathf.Min(Mathf.FloorToInt(py), y + wall - 1), z);

        static void Consider(District d, int seed, int x, int y, int z, int dir, int wall, List<Item> list, HashSet<long> taken, PlaceCtx ctx)
        {
            var g = d.Grid;
            uint h = Hash(x, y, z, dir, seed);
            // the wall face: half a metre out from the voxel centre, toward the street
            var n = new Vector3(DX[dir], 0, DZ[dir]);
            var face = new Vector3(x + 0.5f, y, z + 0.5f) + n * 0.5f;
            int anchor = Chunk(d, x, y + 1, z);
            // the wall chunk at an item's own height (clamped into the wall), so a piece breaking off higher up takes its signs with it
            int At(float py) => ChunkAt(d, x, y, z, wall, py);
            bool Slot(int kind, int cell) { long key = ((long)kind << 48) ^ ((long)(x / cell) << 32) ^ ((long)(z / cell) << 16) ^ ((long)dir << 8) ^ (y / 4); return taken.Add(key); }

            var band = BuildingKinds.BandOf(ctx.Lv, x);
            byte wb = BuildingKinds.WallByte(g, x, y, z, wall);
            bool vault = band == Band.Podium && BuildingKinds.IsVault(ctx.Lv, x, z);
            var bk = vault ? BuildingKind.None : BuildingKinds.Of(band, wb);
            // S1: the vault tower of the authored map stands in the civic band and is the State's annex (S8 clads it in State gunmetal); its walls
            // carry the annex's red stripe, and no shop neon (NeonAllowed is false for the annex)
            if (!vault && band == Band.Civic && wall >= 12 && BuildingKinds.IsVault(ctx.Lv, x, z)) bk = BuildingKind.StateAnnex;
            bool pillar = wb == RInk.Pillar;
            bool rule = ctx.Rule;
            bool uc = ctx.Lv != null && ctx.Lv.Profile == Hardlight.Gen.ProfileId.Undercity && LookProfile.Undercity;   // K2 (kr0 2026-12-01: fewer, better pieces): the Undercity's old shop-neon dressing is thinned; the Foundry's is not
            long bkey = rule ? ctx.BuildingKey(g, band, y + 2, x, z) : 0;
            Item Mk(Item it)
            {
                it.Cx = x; it.Cy = y; it.Cz = z; it.Bld = bk; it.Bkey = bkey;
                it = ShopInk(it);
                return it;
            }
            Color Trim1(uint hh) => ctx.Kinds ? BuildingKinds.TrimOf(bk) : TrimTone(hh);

            // look 5: cornice above the mech's headroom, and a trim band over the shutters (the boards' walls are never plain boxes)
            if (wall >= 12 && ((h >> 5) & 255) < (uc ? UcCorniceShare : 200) && Slot(8, 2))
                list.Add(Mk(new Item { Kind = Kind.Trim, Chunk = At(y + wall - 1), Pos = face + n * 0.3f + Vector3.up * (wall - 0.35f), Size = new Vector3(2.2f, 0.7f, 0.8f), Dir = dir, Colour = Trim1(h) }));
            if (wall >= 7 && ((h >> 7) & 255) < (uc ? UcBandShare : 150) && Slot(9, 2))
                list.Add(Mk(new Item { Kind = Kind.Trim, Chunk = At(y + 5.5f + ((h >> 20) & 1) * 4f), Pos = face + n * 0.08f + Vector3.up * (5.5f + ((h >> 20) & 1) * 4f), Size = new Vector3(2.1f, 0.3f, 0.3f), Dir = dir, Colour = Trim1(h >> 3) * 0.8f }));
            // the State annex: a red stripe two floors up and a cream stencil block now and then (government red lives here and nowhere else)
            // S1: the authored map's civic band has no Indigo walls; its State fabric (Slate and Stone) of 12 m and over is the annex quarter and carries the
            // stripe too (a stripe is the annex's, whatever the wall byte says), one per 4 m cell
            bool annexWall = bk == BuildingKind.StateAnnex || (band == Band.Civic && UndercityPlan.StateFabric(wb));
            if (ctx.Kinds && annexWall && wall >= 12)
            {
                if (Slot(10, bk == BuildingKind.StateAnnex ? 2 : 4))
                {
                    var stripe = Mk(new Item { Kind = Kind.Trim, State = true, Chunk = At(y + 8.5f), Pos = face + n * 0.1f + Vector3.up * 8.5f, Size = new Vector3(2.2f, 0.55f, 0.3f), Dir = dir, Colour = BuildingKinds.StateRed });
                    stripe.Bld = BuildingKind.StateAnnex; list.Add(stripe);
                }
                if (((h >> 12) & 255) < 60 && Slot(11, 16))
                    list.Add(Mk(new Item { Kind = Kind.Trim, State = true, Chunk = At(y + 11.5f), Pos = face + n * 0.1f + Vector3.up * 11.5f, Size = new Vector3(2.2f, 1.3f, 0.26f), Dir = dir, Colour = BuildingKinds.StateCream }));
            }
            // State plates (sign rule): a red banner every 24 m two floors up on civic walls; slogan plates on the podium and the vault;
            // lane-number plates on the deck pillars. Flat boxes, never lit.
            if (rule)
            {
                if (band == Band.Civic && bk != BuildingKind.None && wall >= 12 && ((h >> 14) & 255) < 150 && Slot(12, 24))
                    list.Add(Mk(new Item { Kind = Kind.Trim, State = true, Chunk = At(y + 9f), Pos = face + n * 0.12f + Vector3.up * 9f, Size = new Vector3(1.5f, 4.2f, 0.26f), Dir = dir, Colour = BuildingKinds.StateRed, Glyph = StateGlyph(h >> 5), Word = ctx.Words ? 1 + SignWords.State(bk, h >> 3) : 0 }));
                else if (band == Band.Podium && (wb == RInk.Podium || vault) && wall >= 8 && ((h >> 14) & 255) < 130 && Slot(13, 12))
                    list.Add(Mk(new Item { Kind = Kind.Trim, State = true, Chunk = At(y + 6.5f), Pos = face + n * 0.12f + Vector3.up * 6.5f, Size = new Vector3(3.6f, 1.1f, 0.26f), Dir = dir, Colour = ((h >> 9) & 1) == 0 ? BuildingKinds.StateRed : BuildingKinds.StateCream, Glyph = StateGlyph(h >> 5), Word = ctx.Words ? 1 + SignWords.State(vault ? BuildingKind.None : bk, h >> 3) : 0 }));
                else if (pillar && ((h >> 14) & 255) < 200 && Slot(14, 4))
                    list.Add(Mk(new Item { Kind = Kind.Trim, State = true, Chunk = At(y + 3.6f), Pos = face + n * 0.1f + Vector3.up * 3.6f, Size = new Vector3(1.1f, 0.7f, 0.2f), Dir = dir, Colour = BuildingKinds.StateCream, Glyph = StateGlyph(h >> 5) }));
            }
            // the lit sign on a shop's shutter (the neon the street camera sees most) names the shop; elsewhere it stays a crew tag
            int ShutterWord()
            {
                if (!BuildingKinds.NeonAllowed(band, bk) || pillar) return 0;
                // the egg needs the building's own neon to be pink already (rule on), or the tag's pink (rule off)
                Color neon = rule && bkey != 0 ? (ctx.Neon.TryGetValue(bkey, out var bc) ? bc : Color.clear) : (((h >> 14) & 1) == 0 ? NeonPink : NeonCyan);
                return ShopWord(ctx, bk, bkey, h, neon);
            }
            if (!(rule && pillar))
            {
                if ((h & 255) < 105 && Slot(0, 8))
                {
                    var sh = Mk(new Item { Kind = Kind.Shutter, Chunk = anchor, Pos = face + n * 0.18f + Vector3.up * 2.4f, Size = new Vector3(5.6f, 4.8f, 0.35f), Dir = dir, Colour = HlPalette.Hex(((h >> 8) & 3) == 0 ? "5f6688" : ((h >> 8) & 3) == 1 ? "7a7f9c" : "4b4e6c") });
                    list.Add(sh);
                    if (rule) ctx.Shutters.Add(new PlaceCtx.ShutterAt { It = sh, Wall = wall, Band = band, Bk = bk, Bkey = bkey, H = h });
                }
                if ((h & 255) < 105 && ((h >> 10) & 1) == 0 && Slot(7, 8))
                {
                    // S1: a shutter that names its shop is a shop sign (sodium palette: Pick); only a bare crew tag keeps the Krew's pink or cyan
                    int sw = ShutterWord();
                    list.Add(Mk(new Item { Kind = Kind.Graffiti, Chunk = anchor, Pos = face + n * 0.38f + Vector3.up * (1.6f + ((h >> 12) & 3) * 0.5f), Size = new Vector3(3.6f, 1.8f, 0), Dir = dir, Colour = WordColour(sw, sw != 0 ? Pick(h >> 14) : ((h >> 14) & 1) == 0 ? NeonPink : NeonCyan), Glyph = (int)(h >> 16) & 63, Word = sw }));
                }
            }
            long run = RunKey(dir, x, z, y); float along = Along(dir, x, z);
            bool neonOk = BuildingKinds.NeonAllowed(band, bk) && !pillar;
            if (!rule)
            {
                if (wall >= 16 && ((h >> 3) & 255) < 120 && Slot(1, 7))
                {
                    float tall = 5f + ((h >> 20) & 3) * 1.5f;
                    var pos = face + n * 1.7f + Vector3.up * (Headroom + 1.2f + tall * 0.5f + ((h >> 22) & 3));
                    if (ClearBelow(g, pos, n, pos.y - tall * 0.5f))
                        list.Add(Mk(new Item { Kind = Kind.BladeSign, Chunk = At(pos.y), Pos = pos, Size = new Vector3(0.7f, tall, 2.8f), Dir = dir, Colour = WordColour(ShopWord(ctx, bk, bkey, h, NeonPink), Pick(h >> 24)), Glyph = (int)(h >> 5) & 63, Word = ShopWord(ctx, bk, bkey, h, NeonPink) }));
                }
                if (wall >= 9 && ((h >> 2) & 255) < 95 && Slot(8, 6))
                {
                    float tall = 6f + ((h >> 21) & 3) * 1.4f;
                    float vy = 3.2f + tall * 0.5f + ((h >> 23) & 3) * 0.6f;
                    list.Add(Mk(new Item { Kind = Kind.VerticalSign, Chunk = At(y + vy), Pos = face + n * 0.35f + Vector3.up * vy, Size = new Vector3(1.7f, tall, 0.4f), Dir = dir, Colour = WordColour(ShopWord(ctx, bk, bkey, h, NeonPink), Pick(h >> 25)), Glyph = (int)(h >> 4) & 63, Word = ShopWord(ctx, bk, bkey, h, NeonPink) }));
                }
                if (wall >= 10 && ((h >> 6) & 255) < 100 && Slot(2, 8))
                    list.Add(Mk(new Item { Kind = Kind.FasciaSign, Chunk = At(y + 6.4f + ((h >> 18) & 1) * 1.2f), Pos = face + n * 0.32f + Vector3.up * (6.4f + ((h >> 18) & 1) * 1.2f), Size = new Vector3(7f + ((h >> 19) & 3), 1.9f, 0.5f), Dir = dir, Colour = WordColour(ShopWord(ctx, bk, bkey, h, NeonPink), Pick(h >> 27)), Glyph = (int)(h >> 9) & 63, Word = ShopWord(ctx, bk, bkey, h, NeonPink) }));
            }
            else
            {
                // a blade or a vertical only within 1.5 m of a building corner, 14 m from the last on this wall, one neon colour per building
                if (neonOk && wall >= 16 && ((h >> 3) & 255) < 110 && CornerSteps(g, x, y, z, dir) <= 2 && Spaced(ctx.Lit, run, along, 0.35f, 14f) && Slot(1, 7))
                {
                    float tall = 5f + ((h >> 20) & 3) * 1.5f;
                    var pos = face + n * 1.7f + Vector3.up * (Headroom + 1.2f + tall * 0.5f + ((h >> 22) & 3));
                    if (ClearBelow(g, pos, n, pos.y - tall * 0.5f))
                    {
                        list.Add(Mk(new Item { Kind = Kind.BladeSign, Chunk = At(pos.y), Pos = pos, Size = new Vector3(0.7f, tall, 2.8f), Dir = dir, Colour = ctx.NeonOf(bkey, Pick(h >> 24)), Glyph = ShopGlyph(h >> 5), Word = ShopWord(ctx, bk, bkey, h, ctx.NeonOf(bkey, Pick(h >> 24))) }));
                        AddLit(ctx.Lit, run, along, 0.35f);
                    }
                }
                if (neonOk && wall >= 9 && ((h >> 2) & 255) < 110 && CornerSteps(g, x, y, z, dir) <= 2 && Spaced(ctx.Lit, run, along, 0.85f, 14f) && Slot(8, 6))
                {
                    float tall = 6f + ((h >> 21) & 3) * 1.4f;
                    float vy = 3.2f + tall * 0.5f + ((h >> 23) & 3) * 0.6f;
                    list.Add(Mk(new Item { Kind = Kind.VerticalSign, Chunk = At(y + vy), Pos = face + n * 0.35f + Vector3.up * vy, Size = new Vector3(1.7f, tall, 0.4f), Dir = dir, Colour = ctx.NeonOf(bkey, Pick(h >> 25)), Glyph = ShopGlyph(h >> 4), Word = ShopWord(ctx, bk, bkey, h, ctx.NeonOf(bkey, Pick(h >> 25))) }));
                    AddLit(ctx.Lit, run, along, 0.85f);
                }
                // a megacorp ad face: at most two a map, high on a tower face that looks down the avenue (west), far apart
                if (ctx.Ads < 2 && bk == BuildingKind.Megacorp && band == Band.Podium && dir == 1 && wall >= 26 && ((h >> 15) & 255) < 24 && Slot(15, 20)
                    && (new Vector3(x, 0, z) - ctx.LastAd).sqrMagnitude > 80f * 80f)
                {
                    float tall = 12f, vy = 14f + ((h >> 21) & 3);
                    list.Add(Mk(new Item { Kind = Kind.VerticalSign, Ad = true, Chunk = At(y + vy), Pos = face + n * 0.4f + Vector3.up * vy, Size = new Vector3(6.5f, tall, 0.5f), Dir = dir, Colour = ctx.Words ? (((h >> 25) & 1) == 0 ? SignWords.MegaCyan : SignWords.MegaMagenta) : Pick(h >> 25), Glyph = AdGlyph(h >> 4), Word = ctx.Words ? 1 + SignWords.Megacorp(h >> 6) : 0 }));
                    ctx.Ads++; ctx.LastAd = new Vector3(x, 0, z);
                }
            }
            if (wall >= 13 && ((h >> 11) & 255) < (uc ? UcAcShare : 140) && Slot(3, 5))
            {
                var ac = Mk(new Item { Kind = Kind.AcUnit, Chunk = At(y + Headroom + 1f + ((h >> 15) & 7) * 1.1f), Pos = face + n * 0.6f + Vector3.up * (Headroom + 1f + ((h >> 15) & 7) * 1.1f), Size = new Vector3(1.8f, 1.3f, 1.2f), Dir = dir, Colour = HlPalette.Hex("8d90a8") });
                // S1 (lead 2026-11-24: an AC unit that cannot be seated is not drawn): on the stacked, stepped authored roofs most units hang over a lower
                // column and the seat pass could only hide them; one the seat pass would hide is not placed, so what hangs (and gets lowered) is what can be
                // seated. Pieces that hang over a lower roof but can come down stay, so Place alone still hangs units (the seat test's premise).
                if (Supported(g, ac) || CanSeatAc(g, ac)) list.Add(ac);
            }
            if (wall >= 12 && ((h >> 13) & 255) < (uc ? UcPipeShare : 80) && Slot(4, 7))
                list.Add(Mk(new Item { Kind = Kind.Pipe, Chunk = anchor, Chunk2 = At(y + wall - 1), Pos = face + n * 0.3f + Vector3.up * (wall * 0.5f), Size = new Vector3(0.45f, wall, 0.45f), Dir = dir, Colour = HlPalette.Hex("3a3c58") }));
            if (((h >> 17) & 255) < (uc ? UcCrateChance : CrateChance) && crateCount < MaxCrates && FreeRun(g, x, y, z, dir) >= LaneWidth + 2 && Slot(5, 6))
            {
                crateCount++;
                bool bin = ((h >> 25) & 1) == 0;
                var s = bin ? new Vector3(1.4f, 1.5f, 1.1f) : new Vector3(1.3f, 1.3f, 1.3f);
                // it stands on the floor in front of the wall, so it goes with that floor (a deck, a plaza), not the wall
                list.Add(Mk(new Item { Kind = Kind.Crate, Chunk = FloorChunk(d, x + DX[dir], y - 1, z + DZ[dir]), Pos = face + n * (s.z * 0.5f + 0.05f) + Vector3.up * (s.y * 0.5f), Size = s, Dir = dir, Colour = HlPalette.Hex(bin ? "3f6a6a" : "8a7a92") }));
            }
            // cables: across the street at 15 to 22 m to the facing wall
            if (wall >= 18 && ((h >> 19) & 255) < 110 && Slot(6, 8))
            {
                int cy = y + 15 + (int)((h >> 23) & 7);
                for (int s = 6; s <= 34; s++)
                {
                    int ox = x + DX[dir] * s, oz = z + DZ[dir] * s;
                    if (!g.InBounds(ox, cy, oz)) break;
                    if (g.Get(ox, cy, oz) == 0) continue;
                    if (s < 8) break;
                    var a = face + Vector3.up * (cy - y + 0.5f);
                    var b = new Vector3(ox + 0.5f, cy + 0.5f, oz + 0.5f) - n * 0.5f;
                    var side = new Vector3(-n.z, 0, n.x);
                    int strands = 1 + (int)((h >> 28) & 1);
                    for (int k = 0; k < strands; k++)
                        list.Add(Mk(new Item { Kind = Kind.Cable, Chunk = Chunk(d, x, cy, z), Chunk2 = Chunk(d, ox, cy, oz), Pos = a + side * k * 0.8f, Size = b + side * k * 0.8f + Vector3.up * k * 0.4f, Sag = 1.2f + s * 0.07f + k * 0.6f, Colour = HlPalette.Hex("15121e") }));
                    break;
                }
            }
        }

        // Fascias hang only over a shutter (the shutter's own cell, so within 2 m of it), one per shutter, 4 m clear of any other lit sign on
        // the wall, in the building's neon colour. Resolved after the whole map so every shutter and corner sign is known.
        static void Fascias(District d, PlaceCtx ctx, List<Item> list)
        {
            foreach (var s in ctx.Shutters)
            {
                uint h = s.H; var sh = s.It; int dir = sh.Dir;
                if (!BuildingKinds.NeonAllowed(s.Band, s.Bk) || s.Wall < 10 || ((h >> 6) & 255) >= 85) continue;
                long run = RunKey(dir, sh.Cx, sh.Cz, sh.Cy); float along = Along(dir, sh.Cx, sh.Cz);
                float width = 7f + ((h >> 19) & 3);
                if (!Spaced(ctx.Lit, run, along, width * 0.5f, 0f)) continue;
                var n = new Vector3(DX[dir], 0, DZ[dir]);
                var face = new Vector3(sh.Cx + 0.5f, sh.Cy, sh.Cz + 0.5f) + n * 0.5f;
                float fy = 6.4f + ((h >> 18) & 1) * 0.5f;
                list.Add(ShopInk(new Item
                {
                    Kind = Kind.FasciaSign, Chunk = ChunkAt(d, sh.Cx, sh.Cy, sh.Cz, s.Wall, sh.Cy + fy), Pos = face + n * 0.32f + Vector3.up * fy, Size = new Vector3(width, 1.9f, 0.5f), Dir = dir,
                    Colour = ctx.NeonOf(s.Bkey, Pick(h >> 27)), Glyph = ShopGlyph(h >> 9), Word = ShopWord(ctx, s.Bk, s.Bkey, h, ctx.NeonOf(s.Bkey, Pick(h >> 27))), Cx = sh.Cx, Cy = sh.Cy, Cz = sh.Cz, Bld = s.Bk, Bkey = s.Bkey
                }));
                AddLit(ctx.Lit, run, along, width * 0.5f);
            }
        }

        // nothing standable under a jutting sign closer than the mech's headroom (a lower roof or ledge would put
        // the sign in the mech's head)
        static bool ClearBelow(CityLabGrid g, Vector3 centre, Vector3 n, float bottom)
        {
            for (float s = -1.4f; s <= 1.4f; s += 0.7f)
            {
                var p = centre + n * s;
                int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.z), y = Mathf.FloorToInt(bottom);
                if (g.Get(x, y, z) != 0) return false;
                int k = 0; while (k < (int)Headroom + 1 && y - 1 - k >= 0 && g.Get(x, y - 1 - k, z) == 0) k++;
                if (k < (int)Headroom + 1 && y - 1 - k >= 0) return false;
            }
            return true;
        }

        static readonly string[] Trims = { "cfc4ad", "9a8fb0", "a8786f", "6f7da0", "c8a878" };
        static Color TrimTone(uint h) => HlPalette.Hex(Trims[(int)((h >> 9) % (uint)Trims.Length)]);

        // sodium amber, orange and warm white (kr0 2026-11-23: pink and cyan are the Krew's; the odd old pink keeps the kr0 egg possible)
        /// S1: a sign that names a shop is sodium amber, never the Krew's pink or cyan (only the kr0 egg is pink); State and megacorp words keep their own.
        /// One building key in SignWords.Kr0OneIn is the Krew's (kr0 Noodle's building): its neon is the Krew's pink. A pure function of the key.
        public static bool EggBuilding(long bkey) => bkey != 0 && Hash((int)(bkey & 0x7fffffff), (int)(bkey >> 32), 0, 55, 1) % (uint)SignWords.Kr0OneIn == 0u;

        static Item ShopInk(Item it)
        {
            if (EggBuilding(it.Bkey)) return it;   // the Krew's building keeps its pink
            bool lit = it.Kind == Kind.BladeSign || it.Kind == Kind.FasciaSign || it.Kind == Kind.VerticalSign;
            if (it.Ad || it.Kind == Kind.Trim || !(lit || it.Word > 0)) return it;
            bool krew = it.Colour == NeonPink || it.Colour == NeonCyan;
            var sw = it.Word > 0 ? SignWords.Of(it.Word) : null;
            if (sw.HasValue && sw.Value.PinkZero) { it.Colour = SignWords.Kr0Pink; return it; }
            if (krew && !(sw.HasValue && sw.Value.Faction != SignFaction.Shop)) it.Colour = NeonAmber;   // a lit sign with no word counts as a shop's, so a building keeps one neon colour
            return it;
        }
        static Color Pick(uint h) { int k = (int)(h % 9); return k < 4 ? NeonAmber : k < 8 ? NeonOrange : NeonWarm; }

        static int Chunk(District d, int x, int y, int z)
        {
            var g = d.Grid;
            if (!g.InBounds(x, y, z)) return 0;
            for (int k = 0; k < 4 && y - k >= 0; k++) { int id = d.ChunkOf[g.Index(x, y - k, z)]; if (id != 0) return id; }
            return 0;
        }

        // ---- views

        int builtSeed;
        public bool IsGone(int chunk) => gone.Contains(chunk);
        // Read-only views for the neon spill (Cyberpunk lighting round 1, HlNeonSpill): a sign's outward normal and the neon-pool lights.
        public static Vector3 Outward(int dir) => new Vector3(DX[dir], 0, DZ[dir]);
        public IReadOnlyList<Light> PoolLights => lights;
        /// Day to night (HlNeonSpill.SetBlend): the signs' glow as a share of their night glow (neon intensity 2.4) and the halo's intensity
        /// share (0.55), driven from the blend; the materials are shared, so one write dims every sign. No-op before the materials exist.
        public void SetSignLevel(float glow, float halo)
        {
            if (neonMat != null) neonMat.SetFloat("_Intensity", 2.4f * Mathf.Clamp01(glow));
            if (haloMat != null) haloMat.SetFloat("_Intensity", 0.55f * Mathf.Clamp01(halo));
            SetBoardGlow(halo);   // lit board faces follow the sign schedule (none in day); posters never glow
        }
        void OnEnable() { LookProfile.Changed -= OnLook; LookProfile.Changed += OnLook; }
        void OnDisable() => LookProfile.Changed -= OnLook;
        void OnLook() { if (district != null && (builtWords != LookProfile.SignWords || builtRoofs != LookProfile.Roofs || builtKit != LookProfile.Kit || builtGround != LookProfile.Ground || UndercityStale)) Rebuild(); }
        // `look undercity` flipped, or quality low flipped while the new layer draws (it drops the puddles, lines and flicker)
        bool UndercityStale => builtUc != UndercityDressing.On(district) || (builtUc && (builtUcLow != LookProfile.LowQuality || builtUcKit != LookProfile.UcKit || builtUcFloor != LookProfile.UcFloor || builtUcLook != LookProfile.UcBuildStamp || builtUcHousing != HousingWanted(district))) || builtUcBldg != UndercityKitView.Wanted(district);

        // Build again on the same district and seed (the look A/B flips a switch Place and the views read).
        // The chunks that already broke or landed stay bare: the dressing of a fallen chunk is not brought back.
        public void Rebuild()
        {
            if (district == null) return;
            var keep = new List<int>(gone);
            Build(district, builtSeed);
            foreach (var c in keep) { gone.Remove(c); Take(c, null); }
        }

        public void Build(District d, int seed)
        {
            district = d; builtSeed = seed;
            if (litMat == null) Materials();
            else if (atlasWords != LookProfile.SignWords) SetAtlas();
            builtWords = LookProfile.SignWords; builtRoofs = LookProfile.Roofs; builtKit = LookProfile.Kit; builtGround = LookProfile.Ground;
            foreach (var r in regions.Values) if (r) Kill(r);
            regions.Clear(); gone.Clear(); dirtyRegions.Clear();
            foreach (var l in lights) if (l) Kill(l.gameObject);
            lights.Clear(); lightChunks.Clear();
            foreach (var c in crates) if (c.t) Kill(c.t.gameObject);
            crates.Clear();
            ClearGround();
            FreeMeshes();
            Items.Clear(); Items.AddRange(Place(d, seed));
            PlaceBoards(d, seed);
            // `look kit`: wall dressing stands out past the Foundry kit's skins, so signs, neon and posters stay in front (KitCover)
            if (LookProfile.Kit) { var kit = KitCover.PlanFor(d); if (kit != null) { KitCover.Push(kit, Items); KitCover.Push(kit, Boards); } }
            // `look kit` with the landmarks mounted: nothing on a landmark's columns plus 2 m (fix round W, item b). Items go after the boards
            // were placed from them, and a board stays in Boards (its Place index is the sim's propaganda id) but is not drawn
            coveredBoards.Clear(); DroppedOnLandmarks = 0;
            landmarkCols = LookProfile.Kit ? KitCover.LandmarkColumns(d) : null;
            if (landmarkCols != null && landmarkCols.Count > 0)
            {
                DroppedOnLandmarks += KitCover.DropOnLandmarks(landmarkCols, Items);
                SpillItems.RemoveAll(it => KitCover.OnLandmark(landmarkCols, it));
                for (int i = 0; i < Boards.Count; i++) if (KitCover.OnLandmark(landmarkCols, Boards[i])) { coveredBoards.Add(i); DroppedOnLandmarks++; }
            }
            // V3: AC units and trim bands seated on their wall (HlDressing.Seat.cs): one over a lower roof comes down, or is not drawn. After
            // the boards (placed from Place's list as it was) and the kit's push, before the Undercity pass keys its hides by position
            SeatItems(d);
            // the Undercity visible pass (UndercityDressing): its pieces, and today's shop neon and roof props stepping aside (view only;
            // Items, Boards and Roofs stay as placed, so the boards' propaganda ids and the seed pins never move)
            PlaceUndercity(d, seed);
            SeatTags(d);   // S1: a tag whose shutter the Undercity pass hid goes onto the wall
            var keys = new HashSet<int>();
            foreach (var it in Items) keys.Add(RegionOf(it.Pos));
            UcRegionKeys(keys);
            foreach (var b in Boards) if (!b.Standalone) keys.Add(RegionOf(b.Pos));
            foreach (var k in keys) BuildRegion(k);
            lit.Trim(); shut.Trim(); neon.Trim(); halo.Trim(); kitNear.Trim(); kitFar.Trim();
            BuildProps(d, seed);
            HousingStepAsideProps();   // Undercity pass B: the Scenario AC meshes of the units that stepped aside for the housing
            KitStepAsideProps();       // Undercity pass C: the props standing on a whole kit building
            BuildStandaloneBoards();
            BuildCrates();
            BuildStreetProps(d, seed);
            BuildSkyline(d);   // Undercity pass C: the pack_02 skyline past the grid (UndercityKitView)
            BuildGround(d, seed);
            // neon pools: the biggest signs throw coloured light on the street (a few, spread out)
            var used = new HashSet<int>();
            foreach (var it in Items)
            {
                if (lights.Count >= MaxLights) break;
                if (it.Kind != Kind.BladeSign && it.Kind != Kind.FasciaSign) continue;
                if (UcHides(it)) continue;
                if (SeatHides(it)) continue;   // V3: its wall could not hold it
                var tc = DrawnColour(it);
                int cell = ((int)it.Pos.x / 40) * 100 + (int)it.Pos.z / 40;
                if (!used.Add(cell)) continue;
                var go = new GameObject("neon pool");
                go.transform.SetParent(transform, false);
                go.transform.position = it.Pos + new Vector3(DX[it.Dir], 0, DZ[it.Dir]) * 3f;
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = tc; l.range = 20f; l.intensity = 2.4f; l.shadows = LightShadows.None;
                l.enabled = false;   // day to night: HlNeonSpill switches the nearest few on as the blend brings them in (none in day)
                lights.Add(l); lightChunks.Add(it.Chunk);
            }
            UcPools(used);
            // the neon spill lights (SpillLayer only) colour every dressing piece, the Tripo props (AC units, dumpsters) and bridges too;
            // Emit adds the bit to region rebuilds; rubble piles that land later keep Default only
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) r.renderingLayerMask |= Feel.HlLook.SpillLayer;
        }


        // True when the mech's square foot (feet at mechFeet, MechHeight tall) overlaps a crate standing at the wall foot.
        public static bool Tramples(Vector3 mechFeet, in Item crate)
        {
            float half = Mathf.Max(crate.Size.x, crate.Size.z) * 0.5f;
            float reach = MechHalfFoot + half + 0.3f;
            if (Mathf.Abs(mechFeet.x - crate.Pos.x) > reach || Mathf.Abs(mechFeet.z - crate.Pos.z) > reach) return false;
            float bottom = crate.Pos.y - crate.Size.y * 0.5f, top = crate.Pos.y + crate.Size.y * 0.5f;
            return mechFeet.y < top && mechFeet.y + 10f > bottom;
        }

        // Called by the feel layer each frame with every mech's interpolated feet.
        public void Tick(Vector3 mechFeet)
        {
            TickBoards(mechFeet);
            TickStreetProps(mechFeet);
            TickUndercity(mechFeet);
            for (int i = 0; i < crates.Count; i++)
            {
                var (t, it) = crates[i];
                if (!Tramples(mechFeet, it) || t == null || !t.gameObject.activeSelf || gone.Contains(it.Chunk)) continue;   // the pure test first: no native call for a crate out of reach
                t.gameObject.SetActive(false);
                Trampled?.Invoke(it.Pos);
            }
        }

        readonly Dictionary<(Vector3, Color), Mesh> crateMeshes = new Dictionary<(Vector3, Color), Mesh>();

        void BuildCrates()
        {
            dumpsters = 0;
            var root = new GameObject("crates").transform;
            root.SetParent(transform, false);
            var b = new MeshB();
            foreach (var it in Items)
            {
                if (it.Kind != Kind.Crate || it.Hidden) continue;   // V3: a crate over an edge is not drawn (HlDressing.Seat.cs)
                if (!crateMeshes.TryGetValue((it.Size, it.Colour), out var mesh))
                {
                    b.Clear(); b.Box(Vector3.zero, Quaternion.identity, it.Size, it.Colour);
                    mesh = new Mesh { name = "hl crate" };
                    mesh.SetVertices(b.V); mesh.SetNormals(b.N); mesh.SetColors(b.C); mesh.SetUVs(0, b.U); mesh.SetTriangles(b.T, 0); mesh.RecalculateBounds();
                    crateMeshes[(it.Size, it.Colour)] = mesh;
                }
                var go = new GameObject("crate");
                go.transform.SetParent(root, false);
                var n = new Vector3(DX[it.Dir], 0, DZ[it.Dir]);
                if (TryDumpster(go, it, n, out var big)) { crates.Add((go.transform, big)); continue; }
                go.transform.SetPositionAndRotation(it.Pos, Quaternion.Euler(0, Quaternion.LookRotation(n, Vector3.up).eulerAngles.y + (it.Glyph % 9 - 4) * 3f, 0));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var cr = go.AddComponent<MeshRenderer>(); cr.sharedMaterial = litMat; cr.renderingLayerMask |= Feel.HlLook.SpillLayer;   // neon spill lights it
                crates.Add((go.transform, it));
            }
            regions[-1] = root.gameObject;
        }

        void LateUpdate()
        {
            KitPoll();   // Undercity pass C: a kit building's chunk took its first hit (UndercityKitView)
            if (dirtyRegions.Count == 0) return;
            foreach (var k in dirtyRegions) BuildRegion(k);
            dirtyRegions.Clear();
        }

        static int RegionOf(Vector3 p) => Mathf.Clamp((int)p.x / Region, 0, 99) * 100 + Mathf.Clamp((int)p.z / Region, 0, 99);

        readonly MeshB lit = new MeshB(), shut = new MeshB(), neon = new MeshB(), halo = new MeshB();
        static readonly Rect Unit = new Rect(0, 0, 1, 1);

        void BuildRegion(int key)
        {
            if (regions.TryGetValue(key, out var old) && old) Kill(old);
            var root = new GameObject("dressing " + key);
            root.transform.SetParent(transform, false);
            regions[key] = root;
            BuildItems(root, key, 0);
        }

        // The wall dressing of one region (chunk 0), or of one chunk that just let go (its piece falls with it; a cable or a pipe
        // tied to another chunk is left out, it snaps). Items of a gone chunk are never drawn.
        bool Draws(in Item it, int region, int chunk)
        {
            if (UcHides(it)) return false;   // stepped aside for the Undercity pass
            if (SeatHides(it)) return false;   // its wall cannot hold it (V3)
            if (chunk == 0) return RegionOf(it.Pos) == region && !gone.Contains(it.Chunk) && !gone.Contains(it.Chunk2);
            return it.Chunk == chunk && it.Kind != Kind.Cable && (it.Chunk2 == 0 || it.Chunk2 == chunk) && !gone.Contains(it.Chunk);
        }

        void BuildItems(GameObject root, int key, int chunk)
        {
            lit.Clear(); shut.Clear(); neon.Clear(); halo.Clear();
            DrawBoards(key, chunk);
            foreach (var it0 in Items)
            {
                if (!Draws(it0, key, chunk)) continue;
                var it = UcTint(it0);   // an old Undercity shop sign in its shop kind's colour (UndercityDressing, round 3; off: as placed)
                var n = new Vector3(DX[it.Dir], 0, DZ[it.Dir]);
                var rot = Quaternion.LookRotation(n, Vector3.up);       // local z points out of the wall
                switch (it.Kind)
                {
                    case Kind.Shutter:
                        shut.Box(it.Pos, rot, it.Size, it.Colour);
                        lit.Box(it.Pos + Vector3.up * (it.Size.y * 0.5f + 0.25f) + n * 0.15f, rot, new Vector3(it.Size.x + 0.4f, 0.5f, it.Size.z + 0.3f), HlPalette.Hex("2c2d42"));
                        break;
                    case Kind.Graffiti:
                        if (WordUv(it.Word, false, it.Size, out var gsz, out var guv)) neon.Quad(it.Pos, rot, gsz, it.Colour, guv, 0.2f, true);   // a shop's shutter sign
                        else neon.Quad(it.Pos, rot, it.Size, it.Colour * 0.55f, GUv(it.Glyph, 3, true), 0.2f);
                        break;
                    case Kind.BladeSign:
                        {
                            lit.Box(it.Pos, rot, it.Size + new Vector3(0, 0.3f, 0.3f), HlPalette.Hex("1d1b2c"));
                            lit.Box(it.Pos - n * (it.Size.z * 0.5f + 0.1f) + Vector3.up * (it.Size.y * 0.25f), rot, new Vector3(0.3f, 0.3f, 0.6f), HlPalette.Hex("2c2d42"));
                            int rows = Mathf.Clamp(Mathf.RoundToInt(it.Size.y / 1.6f), 2, 6);
                            var uv = GUv(it.Glyph, rows, false);
                            var side = rot * Vector3.right;
                            float phase = (it.Glyph % 17) / 17f;
                            var face = new Vector3(it.Size.z - 0.3f, it.Size.y - 0.3f, 0);
                            if (WordUv(it.Word, true, face, out var wsz, out var wuv)) { face = wsz; uv = wuv; }
                            neon.Quad(it.Pos + side * (it.Size.x * 0.5f + 0.03f), Quaternion.LookRotation(side, Vector3.up), face, it.Colour, uv, phase, true);
                            neon.Quad(it.Pos - side * (it.Size.x * 0.5f + 0.03f), Quaternion.LookRotation(-side, Vector3.up), face, it.Colour, uv, phase, true);
                            halo.Quad(it.Pos + side * (it.Size.x * 0.5f + 0.1f), Quaternion.LookRotation(side, Vector3.up), new Vector3(it.Size.z + 3.2f, it.Size.y + 3.2f, 0), it.Colour, Unit, phase);
                            halo.Quad(it.Pos - side * (it.Size.x * 0.5f + 0.1f), Quaternion.LookRotation(-side, Vector3.up), new Vector3(it.Size.z + 3.2f, it.Size.y + 3.2f, 0), it.Colour, Unit, phase);
                            break;
                        }
                    case Kind.FasciaSign:
                        lit.Box(it.Pos, rot, it.Size + new Vector3(0.3f, 0.3f, 0), HlPalette.Hex("1d1b2c"));
                        {
                            var face = new Vector3(it.Size.x - 0.4f, it.Size.y - 0.22f, 0); var uv = GUv(it.Glyph, Mathf.Clamp(Mathf.RoundToInt(it.Size.x / 1.5f), 3, 7), true);
                            if (WordUv(it.Word, false, face, out var wsz, out var wuv)) { face = wsz; uv = wuv; }
                            neon.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.03f), rot, face, it.Colour, uv, (it.Glyph % 13) / 13f, true);
                        }
                        halo.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.12f), rot, new Vector3(it.Size.x + 3.4f, it.Size.y + 3.4f, 0), it.Colour, Unit, (it.Glyph % 13) / 13f);
                        break;
                    case Kind.VerticalSign:
                        {
                            lit.Box(it.Pos, rot, it.Size + new Vector3(0.3f, 0.3f, 0), HlPalette.Hex("14121f"));
                            int rows = Mathf.Clamp(Mathf.RoundToInt(it.Size.y / 1.3f), 3, 7);
                            float ph = (it.Glyph % 11) / 11f;
                            var face = new Vector3(it.Size.x - 0.3f, it.Size.y - 0.3f, 0); var uv = GUv(it.Glyph, rows, false);
                            if (WordUv(it.Word, !it.Ad, face, out var wsz, out var wuv) || (it.Ad && WordUv(it.Word, false, face, out wsz, out wuv))) { face = wsz; uv = wuv; }
                            neon.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.03f), rot, face, it.Colour, uv, ph, true);
                            halo.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.12f), rot, new Vector3(it.Size.x + 3.2f, it.Size.y + 3.4f, 0), it.Colour, Unit, ph);
                            break;
                        }
                    case Kind.AcUnit:
                        if (tripoAc.Contains(it.Pos)) break;       // the Scenario mesh stands there instead (HlDressing.Props.cs)
                        lit.Box(it.Pos, rot, it.Size, it.Colour);
                        lit.Box(it.Pos + n * (it.Size.z * 0.5f + 0.02f), rot, new Vector3(it.Size.x * 0.7f, it.Size.y * 0.7f, 0.05f), HlPalette.Hex("2a2a40"));
                        break;
                    case Kind.Pipe: lit.Box(it.Pos, rot, it.Size, it.Colour); break;
                    case Kind.Trim:
                        var tc = it.Colour;      // State red must read red: vertex colours reach the shader raw (Linear project), so convert it as the walls' material colour is (the whole lit mesh under look kinds on)
                        lit.Box(it.Pos, rot, it.Size, tc);
                        // a State plate or banner: a darker inset block, the stencilled field (the wording is set in engine later)
                        if (it.State && it.Glyph >= 40) lit.Box(it.Pos + n * 0.05f, rot, new Vector3(it.Size.x * 0.72f, it.Size.y * 0.56f, it.Size.z), Color.Lerp(tc, Color.black, 0.45f));
                        if (it.State && StateTicker(it, out var tp, out var tsz, out var tuv))
                        {
                            // the plate's slogan: a red LED ticker under it, flush on the wall (government red, the State's own colour)
                            lit.Box(tp, rot, new Vector3(tsz.x + 0.24f, tsz.y + 0.24f, it.Size.z), HlPalette.Hex("14121f"));
                            neon.Quad(tp + n * (it.Size.z * 0.5f + 0.03f), rot, tsz, SignWords.StateTicker, tuv, (it.Glyph % 7) / 7f, true);
                        }
                        break;
                    case Kind.Crate: break;     // its own object (BuildCrates), so the mech can trample it
                    case Kind.Cable: break;
                }
            }
            DrawUndercity(key, chunk);
            Emit(root, "lit", lit, litMat, true);
            Emit(root, "shutters", shut, shutterMat, true);
            Emit(root, "neon", neon, neonMat, false);
            Emit(root, "halo", halo, haloMat, false);
            EmitKit(root);   // Undercity pass C: the kit buildings' near and far LOD (UndercityKitView)
            EmitBoards(root);
            foreach (var it in Items)
            {
                if (it.Kind != Kind.Cable || !Draws(it, key, chunk)) continue;
                var lr = new GameObject("cable").AddComponent<LineRenderer>();
                lr.transform.SetParent(root.transform, false);
                lr.sharedMaterial = cableMat; lr.useWorldSpace = true; lr.generateLightingData = true;
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.widthMultiplier = 0.16f;
                lr.startColor = lr.endColor = it.Colour.linear;
                const int seg = 12; lr.positionCount = seg + 1;
                for (int s = 0; s <= seg; s++)
                {
                    float t = s / (float)seg;
                    lr.SetPosition(s, Vector3.Lerp(it.Pos, it.Size, t) + Vector3.down * it.Sag * 4f * t * (1 - t));
                }
            }
        }

        GameObject Emit(GameObject root, string name, MeshB b, Material m, bool shadows)
        {
            if (b.V.Count == 0) return null;
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var mesh = new Mesh { name = root.name + " " + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(b.V); mesh.SetNormals(b.N); mesh.SetColors(b.C); mesh.SetUVs(0, b.U); if (b.U1.Count > 0) { while (b.U1.Count < b.V.Count) b.U1.Add(Vector3.zero); mesh.SetUVs(1, b.U1); } mesh.SetTriangles(b.T, 0);
            mesh.RecalculateBounds(); ownMeshes.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            // WebGL skips shadow casting on small dressing/kit geometry (structural district columns still cast shadows).
            bool cast = shadows && Application.platform != RuntimePlatform.WebGLPlayer;
            r.shadowCastingMode = cast ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.renderingLayerMask |= Feel.HlLook.SpillLayer;   // the neon spill lights (SpillLayer only) colour the dressing; enemies and mechs never carry it
            return go;
        }

        /// Culls distant 32 m dressing/kit regions beyond RenderDistance in street view (negatives are crates/decals/skyline).
        public void SetDistanceCull(Vector3 camPos, float maxDist, bool overview)
        {
            bool all = overview || maxDist <= 0f;
            float r = maxDist + 48f;
            float r2 = r * r;
            foreach (var kv in regions)
            {
                var go = kv.Value;
                if (!go) continue;
                bool show = all || kv.Key < 0;
                if (!show)
                {
                    float cx = (kv.Key / 100 + 0.5f) * Region - camPos.x;
                    float cz = (kv.Key % 100 + 0.5f) * Region - camPos.z;
                    show = cx * cx + cz * cz <= r2;
                }
                if (go.activeSelf != show) go.SetActive(show);
            }
        }

        // Destroy in play, DestroyImmediate in EditMode tests.
        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // The meshes Emit built (wall dressing, decal groups): destroyed with their object, so a long raid of falls and
        // rebuilds does not leak them. Shared meshes (Tripo props, the crate cache) are not in the set and are never destroyed.
        readonly HashSet<Mesh> ownMeshes = new HashSet<Mesh>();
        public int OwnMeshCount => ownMeshes.Count;

        void Kill(GameObject go)
        {
            if (!go) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && ownMeshes.Remove(mf.sharedMesh)) Kill((UnityEngine.Object)mf.sharedMesh);
            Kill((UnityEngine.Object)go);
        }

        void FreeMeshes() { foreach (var m in ownMeshes) if (m) Kill((UnityEngine.Object)m); ownMeshes.Clear(); }

        void OnDestroy() { FreeMeshes(); if (words != null && words.Tex) Kill((UnityEngine.Object)words.Tex); }

        // A glyph run on whichever atlas the neon material holds: the word atlas keeps one row of radicals (horizontal runs only).
        Rect GUv(int g, int n, bool horizontal) => UseWords ? words.Graffiti(g, horizontal ? Mathf.Min(n, 3) : 1) : Glyph(g, n, horizontal);

        /// A word panel: the entry's aspect fitted into the face (no stretch), centred; the uv mirrored in u because a quad facing out of a
        /// wall has its +u to the viewer's left (MeshB.Quad). False when words are off, the item has none or the atlas had no room for it.
        public bool WordUv(int word, bool vertical, Vector3 face, out Vector3 size, out Rect uv)
        {
            size = default; uv = default;
            if (!UseWords || word <= 0 || word > SignWords.All.Length) return false;
            int i = word - 1; var r = vertical ? words.VRect[i] : words.HRect[i]; float a = vertical ? words.VAspect[i] : words.HAspect[i];
            if (r.width <= 0f || a <= 0f) return false;
            size = FitPanel(a, face.x, face.y); uv = new Rect(r.xMax, r.y, -r.width, r.height);
            return true;
        }

        /// The largest panel of aspect a (width over height) inside w by h.
        public static Vector3 FitPanel(float a, float w, float h) { float ph = Mathf.Min(h, w / Mathf.Max(a, 1e-3f)); return new Vector3(ph * a, ph, 0f); }

        public const float TickerMinW = 4.4f, TickerMaxW = 6f, TickerMaxH = 1.4f;
        /// A State plate's ticker (plates 1.4 m and wider with a slogan): 4.4 to 6 m wide, at most 1.4 m tall, 0.3 m under the plate.
        public bool StateTicker(in Item it, out Vector3 pos, out Vector3 size, out Rect uv)
        {
            pos = default;
            if (it.Size.x < 1.4f || !WordUv(it.Word, false, new Vector3(Mathf.Clamp(it.Size.x + 3f, TickerMinW, TickerMaxW), TickerMaxH, 0f), out size, out uv)) { size = default; uv = default; return false; }
            pos = it.Pos - Vector3.up * (it.Size.y * 0.5f + 0.32f + size.y * 0.5f);
            return true;
        }

        // The word atlas when LookProfile.SignWords is on and an OS font could set it; the radical glyphs otherwise. Built once, kept.
        void SetAtlas()
        {
            atlasWords = LookProfile.SignWords;
            if (atlasWords && words == null) words = SignAtlas.Build(GlyphPixels(), 512);
            if (neonMat != null) neonMat.SetTexture("_MainTex", UseWords ? words.Tex : glyphs);
        }

        // the glyph atlas is 8 x 8 glyphs; a run of n glyphs from cell g, along a row (horizontal) or down a column
        static Rect Glyph(int g, int n, bool horizontal)
        {
            float c = 1f / 8f; int col = g % 8, row = g / 8 % 8;
            return horizontal ? new Rect(col * c, row * c, n * c, c) : new Rect(col * c, row * c, c, n * c);
        }

        void Materials()
        {
            glyphs = GlyphAtlas(); stripes = Stripes();
            litMat = new Material(HlPalette.Lit) { name = "hl dressing" };
            litMat.SetColor("_BaseColor", Color.white); litMat.SetFloat("_UseVertexColor", 1f); litMat.SetFloat("_WashScale", 0.6f);
            shutterMat = new Material(HlPalette.Lit) { name = "hl shutters" };
            shutterMat.SetColor("_BaseColor", Color.white); shutterMat.SetFloat("_UseVertexColor", 1f); shutterMat.SetTexture("_BaseMap", stripes);
            neonMat = new Material(HlPalette.Neon) { name = "hl neon" };
            neonMat.SetTexture("_MainTex", glyphs); neonMat.SetColor("_Back", HlPalette.Hex("120f1c")); neonMat.SetFloat("_Intensity", 2.4f); neonMat.SetFloat("_Hum", 0.1f);
            haloMat = new Material(HlShaderRefs.Find("Hardlight/NeonHalo")) { name = "hl halo" }; haloMat.SetFloat("_Intensity", 0.55f);
            cableMat = new Material(HlPalette.Neon) { name = "hl cable" };
            cableMat.SetColor("_Back", HlPalette.Hex("15121e")); cableMat.SetFloat("_Intensity", 1f); cableMat.SetFloat("_Hum", 0f);
            BoardMaterials();
            SetAtlas();
        }

        // Sign glyphs (look 6): kanji-like characters built from radicals (box, sun, cross, king, tree, water, roof, person, dots, three
        // bars, fire, field) laid out single, left-right or top-bottom, so signs read as signage without spelling a word. Drawn once into a
        // small R8 atlas at start (8 x 8 cells of 64 px) and cached; a run of cells is one sign.
        static Texture2D GlyphAtlas()
        {
            const int S = 512;
            var tex = new Texture2D(S, S, TextureFormat.R8, true) { name = "hl glyphs", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(GlyphPixels()); tex.Apply(true, true);
            return tex;
        }

        static Color32[] GlyphPixels()
        {
            const int S = 512, C = 64;
            var px = new Color32[S * S];
            uint h = 0xC0FFEEu;
            for (int gy = 0; gy < 8; gy++)
                for (int gx = 0; gx < 8; gx++)
                {
                    int layout = (int)(Next(ref h) % 4);               // 0 single, 1 left-right, 2 top-bottom, 3 single with a tick
                    float m = 9f, size = C - 2 * m;
                    float ox = gx * C + m, oy = gy * C + m;
                    if (layout == 0 || layout == 3) Radical(px, S, ox, oy, size, size, (int)(Next(ref h) % 12), 3.4f);
                    else if (layout == 1) { Radical(px, S, ox, oy, size * 0.46f, size, (int)(Next(ref h) % 12), 3.2f); Radical(px, S, ox + size * 0.52f, oy, size * 0.48f, size, (int)(Next(ref h) % 12), 3.2f); }
                    else { Radical(px, S, ox, oy + size * 0.5f, size, size * 0.5f, (int)(Next(ref h) % 12), 3.2f); Radical(px, S, ox, oy, size, size * 0.5f, (int)(Next(ref h) % 12), 3.2f); }
                    if (layout == 3) Line(px, S, Mathf.RoundToInt(ox + size * 0.9f), Mathf.RoundToInt(oy + size * 0.95f), Mathf.RoundToInt(ox + size * 0.96f), Mathf.RoundToInt(oy + size * 0.82f), 2.6f);
                }
            return px;
        }

        // One radical in the box (x, y, w, h) of the atlas; v runs top (0) to bottom (1) so the glyph is upright on screen.
        static void Radical(Color32[] px, int S, float x, float y, float w, float h, int kind, float t)
        {
            void L(float ax, float ay, float bx, float by) =>
                Line(px, S, Mathf.RoundToInt(x + ax * w), Mathf.RoundToInt(y + (1f - ay) * h), Mathf.RoundToInt(x + bx * w), Mathf.RoundToInt(y + (1f - by) * h), t);
            switch (kind)
            {
                case 0: L(0.1f, 0.15f, 0.9f, 0.15f); L(0.9f, 0.15f, 0.9f, 0.85f); L(0.9f, 0.85f, 0.1f, 0.85f); L(0.1f, 0.85f, 0.1f, 0.15f); break;                          // mouth
                case 1: L(0.15f, 0.1f, 0.85f, 0.1f); L(0.85f, 0.1f, 0.85f, 0.9f); L(0.85f, 0.9f, 0.15f, 0.9f); L(0.15f, 0.9f, 0.15f, 0.1f); L(0.15f, 0.5f, 0.85f, 0.5f); break;   // sun
                case 2: L(0.05f, 0.5f, 0.95f, 0.5f); L(0.5f, 0.05f, 0.5f, 0.95f); break;                                                                                  // ten
                case 3: L(0.15f, 0.12f, 0.85f, 0.12f); L(0.2f, 0.5f, 0.8f, 0.5f); L(0.1f, 0.88f, 0.9f, 0.88f); L(0.5f, 0.12f, 0.5f, 0.88f); break;                         // king
                case 4: L(0.08f, 0.38f, 0.92f, 0.38f); L(0.5f, 0.05f, 0.5f, 0.95f); L(0.5f, 0.45f, 0.1f, 0.9f); L(0.5f, 0.45f, 0.9f, 0.9f); break;                         // tree
                case 5: L(0.5f, 0.05f, 0.5f, 0.85f); L(0.5f, 0.85f, 0.35f, 0.75f); L(0.45f, 0.35f, 0.08f, 0.8f); L(0.55f, 0.35f, 0.92f, 0.8f); L(0.1f, 0.3f, 0.35f, 0.4f); break;   // water
                case 6: L(0.5f, 0.05f, 0.5f, 0.2f); L(0.08f, 0.3f, 0.92f, 0.3f); L(0.08f, 0.3f, 0.08f, 0.45f); L(0.92f, 0.3f, 0.92f, 0.45f); L(0.2f, 0.65f, 0.8f, 0.65f); L(0.5f, 0.55f, 0.5f, 0.95f); break;   // roof
                case 7: L(0.35f, 0.08f, 0.35f, 0.95f); L(0.35f, 0.1f, 0.1f, 0.4f); L(0.7f, 0.3f, 0.95f, 0.3f); L(0.7f, 0.6f, 0.95f, 0.6f); break;                          // person
                case 8: L(0.12f, 0.5f, 0.2f, 0.75f); L(0.36f, 0.5f, 0.4f, 0.85f); L(0.62f, 0.5f, 0.6f, 0.85f); L(0.88f, 0.5f, 0.8f, 0.75f); L(0.1f, 0.2f, 0.9f, 0.2f); break;   // fire dots
                case 9: L(0.25f, 0.15f, 0.75f, 0.15f); L(0.2f, 0.5f, 0.8f, 0.5f); L(0.08f, 0.88f, 0.92f, 0.88f); break;                                                    // three
                case 10: L(0.5f, 0.05f, 0.5f, 0.35f); L(0.2f, 0.3f, 0.1f, 0.5f); L(0.8f, 0.3f, 0.9f, 0.5f); L(0.5f, 0.45f, 0.1f, 0.95f); L(0.5f, 0.45f, 0.9f, 0.95f); break;   // fire
                default: L(0.12f, 0.12f, 0.88f, 0.12f); L(0.88f, 0.12f, 0.88f, 0.88f); L(0.88f, 0.88f, 0.12f, 0.88f); L(0.12f, 0.88f, 0.12f, 0.12f); L(0.12f, 0.5f, 0.88f, 0.5f); L(0.5f, 0.12f, 0.5f, 0.88f); break;   // field
            }
        }

        static uint Next(ref uint h) { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return h; }

        static void Line(Color32[] px, int S, int x0, int y0, int x1, int y1, float w)
        {
            int minX = Mathf.Min(x0, x1) - 5, maxX = Mathf.Max(x0, x1) + 5, minY = Mathf.Min(y0, y1) - 5, maxY = Mathf.Max(y0, y1) + 5;
            var a = new Vector2(x0, y0); var ab = new Vector2(x1 - x0, y1 - y0); float L2 = Mathf.Max(1e-3f, ab.sqrMagnitude);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    if (x < 0 || y < 0 || x >= S || y >= S) continue;
                    var p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / L2);
                    float d = Vector2.Distance(p, a + ab * t);
                    byte v = (byte)(255 * Mathf.Clamp01(w - d + 0.5f));
                    int i = y * S + x;
                    if (v > px[i].r) px[i] = new Color32(v, v, v, 255);
                }
        }

        // roller shutter slats: two dark grooves per metre
        static Texture2D Stripes()
        {
            var tex = new Texture2D(4, 64, TextureFormat.RGBA32, true) { name = "hl slats", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[4 * 64];
            for (int y = 0; y < 64; y++) { byte v = (byte)((y % 32) < 4 ? 120 : (y % 32) < 6 ? 200 : 255); for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color32(v, v, v, 255); }
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }

        // ---- a small mesh builder: boxes with metre UVs, glyph quads

        internal sealed class MeshB
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Vector3> U1 = new List<Vector3>();
            public readonly List<int> T = new List<int>();
            // One colour-space rule for all dressing: vertex colours reach HlInkLit and the neon shaders raw while _BaseColor is converted (Linear
            // project), so every colour given as sRGB hex is converted here on the way in (rgb only; alpha is data), whatever look switches are
            // on. The switches choose the palette, never the colour space.
            public void Clear() { V.Clear(); N.Clear(); C.Clear(); U.Clear(); U1.Clear(); T.Clear(); }
            public void Trim() { Clear(); V.TrimExcess(); N.TrimExcess(); C.TrimExcess(); U.TrimExcess(); U1.TrimExcess(); T.TrimExcess(); }
            static Color Lin(Color c) { float a = c.a; if (LookProfile.Foundry2) c = BoardPalette.Foundry2Warm(c); c = c.linear; c.a = a; return c; }
            void Pad() { while (U1.Count < V.Count) U1.Add(Vector3.zero); }

            public void Box(Vector3 centre, Quaternion rot, Vector3 size, Color c)
            {
                var h = size * 0.5f;
                Face(centre, rot, Vector3.forward, Vector3.right, Vector3.up, h, size.x, size.y, c);
                Face(centre, rot, Vector3.back, Vector3.left, Vector3.up, h, size.x, size.y, c);
                Face(centre, rot, Vector3.right, Vector3.back, Vector3.up, h, size.z, size.y, c);
                Face(centre, rot, Vector3.left, Vector3.forward, Vector3.up, h, size.z, size.y, c);
                Face(centre, rot, Vector3.up, Vector3.right, Vector3.back, h, size.x, size.z, c);
                Face(centre, rot, Vector3.down, Vector3.right, Vector3.forward, h, size.x, size.z, c);
            }

            void Face(Vector3 centre, Quaternion rot, Vector3 n, Vector3 u, Vector3 v, Vector3 h, float uLen, float vLen, Color c)
            {
                var o = Vector3.Scale(n, h); var du = Vector3.Scale(u, h); var dv = Vector3.Scale(v, h);
                int b = V.Count;
                V.Add(centre + rot * (o - du - dv)); V.Add(centre + rot * (o + du - dv)); V.Add(centre + rot * (o + du + dv)); V.Add(centre + rot * (o - du + dv));
                var wn = rot * n; c = Lin(c); for (int i = 0; i < 4; i++) { N.Add(wn); C.Add(c); }
                U.Add(new Vector2(0, 0)); U.Add(new Vector2(uLen, 0)); U.Add(new Vector2(uLen, vLen)); U.Add(new Vector2(0, vLen));
                T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
            }

            // a flat decal on the ground: w by d metres, turned by yaw degrees, facing up
            public void Flat(Vector3 centre, float yaw, float w, float d, Color c)
            {
                var rot = Quaternion.Euler(0, yaw, 0);
                var du = rot * Vector3.right * w * 0.5f; var dv = rot * Vector3.forward * d * 0.5f;
                int b = V.Count;
                V.Add(centre - du - dv); V.Add(centre - du + dv); V.Add(centre + du + dv); V.Add(centre + du - dv);
                c = Lin(c);
                for (int i = 0; i < 4; i++) { N.Add(Vector3.up); C.Add(c); }
                U.Add(new Vector2(0, 0)); U.Add(new Vector2(0, d)); U.Add(new Vector2(w, d)); U.Add(new Vector2(w, 0));
                T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
            }

            // A board sheet: w by h metres facing n, the picture the right way round for a viewer in front (u runs to the viewer's right,
            // Billboards.Tangent). cut 0..3 tears one corner off (bottom-left, top-left, top-right, bottom-right) by frac of each side:
            // a pentagon, geometry only, no alpha clip.
            public void Sheet(Vector3 centre, Vector3 n, float w, float h, Color c, Rect uv, int cut = -1, float frac = 0.3f)
            {
                Pad();
                var t = Vector3.Cross(n, Vector3.up) * (w * 0.5f); var up = Vector3.up * (h * 0.5f);
                c = Lin(c); c.a = 1f;
                int b = V.Count;
                void P(float qx, float qy)
                {
                    V.Add(centre + t * qx + up * qy); N.Add(n); C.Add(c); U1.Add(Vector3.zero);
                    U.Add(new Vector2(uv.xMin + (qx * 0.5f + 0.5f) * uv.width, uv.yMin + (qy * 0.5f + 0.5f) * uv.height));
                }
                if (cut < 0 || cut > 3)
                {
                    P(-1, -1); P(-1, 1); P(1, 1); P(1, -1);
                    T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
                    return;
                }
                // corners clockwise as seen from the front; the torn corner becomes two points on its sides
                float[] kx = { -1, -1, 1, 1 }, ky = { -1, 1, 1, -1 };
                int nx = (cut + 1) % 4, ox = (cut + 2) % 4, px = (cut + 3) % 4;
                P(Mathf.Lerp(kx[cut], kx[nx], frac), Mathf.Lerp(ky[cut], ky[nx], frac)); P(kx[nx], ky[nx]); P(kx[ox], ky[ox]); P(kx[px], ky[px]);
                P(Mathf.Lerp(kx[cut], kx[px], frac), Mathf.Lerp(ky[cut], ky[px], frac));
                for (int i = 1; i < 4; i++) { T.Add(b); T.Add(b + i); T.Add(b + i + 1); }
            }

            // a quad facing rot's forward; size.x wide, size.y tall; uv rect into the glyph atlas; alpha = hum phase
            public void Quad(Vector3 centre, Quaternion rot, Vector3 size, Color c, Rect uv, float phase, bool panel = false)
            {
                Pad();
                var du = rot * Vector3.right * size.x * 0.5f; var dv = rot * Vector3.up * size.y * 0.5f;
                int b = V.Count;
                V.Add(centre - du - dv); V.Add(centre + du - dv); V.Add(centre + du + dv); V.Add(centre - du + dv);
                var n = rot * Vector3.forward; { float a0 = phase; c = Lin(c); c.a = a0; }
                for (int i = 0; i < 4; i++) { N.Add(n); C.Add(c); }
                // vertical runs read top to bottom
                if (panel)
                {
                    // the glyph run sits in the middle 84 percent of the panel; the frame takes the rest (HlNeon.shader)
                    Vector2 At(float px, float py) => new Vector2(uv.xMin + ((px - 0.5f) / 0.84f + 0.5f) * uv.width, uv.yMin + ((py - 0.5f) / 0.84f + 0.5f) * uv.height);
                    U.Add(At(0, 0)); U.Add(At(1, 0)); U.Add(At(1, 1)); U.Add(At(0, 1));
                    float a = size.x / Mathf.Max(0.01f, size.y);
                    U1.Add(new Vector3(0, 0, a)); U1.Add(new Vector3(1, 0, a)); U1.Add(new Vector3(1, 1, a)); U1.Add(new Vector3(0, 1, a));
                }
                else
                {
                    U.Add(new Vector2(uv.xMin, uv.yMin)); U.Add(new Vector2(uv.xMax, uv.yMin)); U.Add(new Vector2(uv.xMax, uv.yMax)); U.Add(new Vector2(uv.xMin, uv.yMax));
                    for (int i = 0; i < 4; i++) U1.Add(Vector3.zero);
                }
                T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
            }
        }
    }
}
