using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.Rendering;
using CityLabGrid = Hardlight.Gen.VoxelGrid;
using Metr0niks.Core;

namespace Hardlight.Runtime.Dressing
{
    // Street dressing after art/boards-hardlight/ink-gameplay.jpg and ink-level.jpg: blade and fascia neon signs
    // (abstract glyphs, no words), roller shutters with graffiti, AC boxes and pipes, cables slung across streets,
    // crates and bins at the wall foot, and a few neon light pools. View only: placed from the district grid and the
    // district seed with a position hash (never the sim's RNG), no colliders, nothing the sim reads. Everything that
    // juts into a street sits above the nav's 11 m headroom (the mech needs 7 m). Pieces hang off a district chunk and vanish with it.
    public sealed partial class HlDressing : MonoBehaviour
    {
        public enum Kind : byte { Shutter, BladeSign, FasciaSign, AcUnit, Pipe, Crate, Cable, Graffiti, VerticalSign, Trim }

        public struct Item
        {
            public Kind Kind; public int Chunk, Chunk2; public Vector3 Pos; public Vector3 Size; public int Dir; public Color Colour; public int Glyph; public float Sag;
        }

        public readonly List<Item> Items = new List<Item>();
        public const int MaxLights = 18, Region = 32;
        public const float Headroom = 11f;          // the mech's clearance; anything jutting into a street is above this

        District district;
        Material litMat, shutterMat, neonMat, cableMat, haloMat;
        Texture2D glyphs, stripes;
        readonly Dictionary<int, GameObject> regions = new Dictionary<int, GameObject>();
        readonly List<Light> lights = new List<Light>();
        readonly HashSet<int> gone = new HashSet<int>();
        readonly HashSet<int> dirtyRegions = new HashSet<int>();
        // crates and bins stand at the wall foot, inside the mech's walk band: each is its own object, and the mech
        // tramples it (gone, with a puff of dust) as soon as the mech's foot reaches it, so feet never pass through
        readonly List<(Transform t, Item it)> crates = new List<(Transform, Item)>();
        public const float MechHalfFoot = 2.5f;
        public event System.Action<Vector3> Trampled;

        static readonly int[] DX = { 1, -1, 0, 0 }, DZ = { 0, 0, 1, -1 };
        static readonly Color NeonPink = HlPalette.Hex("ff4f9a"), NeonCyan = HlPalette.Hex("44e0ff"), NeonWarm = HlPalette.Hex("fff0d0");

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

        public static List<Item> Place(District d, int seed)
        {
            var list = new List<Item>(); crateCount = 0;
            var g = d.Grid;
            var taken = new HashSet<long>();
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
                            Consider(d, seed, x, y, z, dir, wall, list, taken);
                        }
                    }
            return list;
        }

        static void Consider(District d, int seed, int x, int y, int z, int dir, int wall, List<Item> list, HashSet<long> taken)
        {
            var g = d.Grid;
            uint h = Hash(x, y, z, dir, seed);
            // the wall face: half a metre out from the voxel centre, toward the street
            var n = new Vector3(DX[dir], 0, DZ[dir]);
            var face = new Vector3(x + 0.5f, y, z + 0.5f) + n * 0.5f;
            int anchor = Chunk(d, x, y + 1, z);
            bool Slot(int kind, int cell) { long key = ((long)kind << 48) ^ ((long)(x / cell) << 32) ^ ((long)(z / cell) << 16) ^ ((long)dir << 8) ^ (y / 4); return taken.Add(key); }

            // look 5: cornice above the mech's headroom, and a trim band over the shutters (the boards' walls are never plain boxes)
            if (wall >= 12 && ((h >> 5) & 255) < 200 && Slot(8, 2))
                list.Add(new Item { Kind = Kind.Trim, Chunk = anchor, Pos = face + n * 0.3f + Vector3.up * (wall - 0.35f), Size = new Vector3(2.2f, 0.7f, 0.8f), Dir = dir, Colour = TrimTone(h) });
            if (wall >= 7 && ((h >> 7) & 255) < 150 && Slot(9, 2))
                list.Add(new Item { Kind = Kind.Trim, Chunk = anchor, Pos = face + n * 0.08f + Vector3.up * (5.5f + ((h >> 20) & 1) * 4f), Size = new Vector3(2.1f, 0.3f, 0.3f), Dir = dir, Colour = TrimTone(h >> 3) * 0.8f });
            if ((h & 255) < 105 && Slot(0, 8))
                list.Add(new Item { Kind = Kind.Shutter, Chunk = anchor, Pos = face + n * 0.18f + Vector3.up * 2.4f, Size = new Vector3(5.6f, 4.8f, 0.35f), Dir = dir, Colour = HlPalette.Hex(((h >> 8) & 3) == 0 ? "5f6688" : ((h >> 8) & 3) == 1 ? "7a7f9c" : "4b4e6c") });
            if ((h & 255) < 105 && ((h >> 10) & 1) == 0 && Slot(7, 8))
                list.Add(new Item { Kind = Kind.Graffiti, Chunk = anchor, Pos = face + n * 0.38f + Vector3.up * (1.6f + ((h >> 12) & 3) * 0.5f), Size = new Vector3(3.6f, 1.8f, 0), Dir = dir, Colour = ((h >> 14) & 1) == 0 ? NeonPink : NeonCyan, Glyph = (int)(h >> 16) & 63 });
            if (wall >= 16 && ((h >> 3) & 255) < 120 && Slot(1, 7))
            {
                float tall = 5f + ((h >> 20) & 3) * 1.5f;
                var pos = face + n * 1.7f + Vector3.up * (Headroom + 1.2f + tall * 0.5f + ((h >> 22) & 3));
                if (ClearBelow(g, pos, n, pos.y - tall * 0.5f))
                    list.Add(new Item { Kind = Kind.BladeSign, Chunk = Chunk(d, x, y + 12, z), Pos = pos, Size = new Vector3(0.7f, tall, 2.8f), Dir = dir, Colour = Pick(h >> 24), Glyph = (int)(h >> 5) & 63 });
            }
            if (wall >= 9 && ((h >> 2) & 255) < 95 && Slot(8, 6))
            {
                float tall = 6f + ((h >> 21) & 3) * 1.4f;
                list.Add(new Item { Kind = Kind.VerticalSign, Chunk = Chunk(d, x, y + 5, z), Pos = face + n * 0.35f + Vector3.up * (3.2f + tall * 0.5f + ((h >> 23) & 3) * 0.6f), Size = new Vector3(1.7f, tall, 0.4f), Dir = dir, Colour = Pick(h >> 25), Glyph = (int)(h >> 4) & 63 });
            }
            if (wall >= 10 && ((h >> 6) & 255) < 100 && Slot(2, 8))
                list.Add(new Item { Kind = Kind.FasciaSign, Chunk = Chunk(d, x, y + 6, z), Pos = face + n * 0.32f + Vector3.up * (6.4f + ((h >> 18) & 1) * 1.2f), Size = new Vector3(7f + ((h >> 19) & 3), 1.9f, 0.5f), Dir = dir, Colour = Pick(h >> 27), Glyph = (int)(h >> 9) & 63 });
            if (wall >= 13 && ((h >> 11) & 255) < 140 && Slot(3, 5))
                list.Add(new Item { Kind = Kind.AcUnit, Chunk = Chunk(d, x, y + 12, z), Pos = face + n * 0.6f + Vector3.up * (Headroom + 1f + ((h >> 15) & 7) * 1.1f), Size = new Vector3(1.8f, 1.3f, 1.2f), Dir = dir, Colour = HlPalette.Hex("8d90a8") });
            if (wall >= 12 && ((h >> 13) & 255) < 80 && Slot(4, 7))
                list.Add(new Item { Kind = Kind.Pipe, Chunk = anchor, Pos = face + n * 0.3f + Vector3.up * (wall * 0.5f), Size = new Vector3(0.45f, wall, 0.45f), Dir = dir, Colour = HlPalette.Hex("3a3c58") });
            if (((h >> 17) & 255) < CrateChance && crateCount < MaxCrates && FreeRun(g, x, y, z, dir) >= LaneWidth + 2 && Slot(5, 6))
            {
                crateCount++;
                bool bin = ((h >> 25) & 1) == 0;
                var s = bin ? new Vector3(1.4f, 1.5f, 1.1f) : new Vector3(1.3f, 1.3f, 1.3f);
                list.Add(new Item { Kind = Kind.Crate, Chunk = anchor, Pos = face + n * (s.z * 0.5f + 0.05f) + Vector3.up * (s.y * 0.5f), Size = s, Dir = dir, Colour = HlPalette.Hex(bin ? "3f6a6a" : "8a7a92") });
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
                        list.Add(new Item { Kind = Kind.Cable, Chunk = Chunk(d, x, cy, z), Chunk2 = Chunk(d, ox, cy, oz), Pos = a + side * k * 0.8f, Size = b + side * k * 0.8f + Vector3.up * k * 0.4f, Sag = 1.2f + s * 0.07f + k * 0.6f, Colour = HlPalette.Hex("15121e") });
                    break;
                }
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

        static Color Pick(uint h) { int k = (int)(h % 9); return k < 4 ? NeonPink : k < 8 ? NeonCyan : NeonWarm; }

        static int Chunk(District d, int x, int y, int z)
        {
            var g = d.Grid;
            if (!g.InBounds(x, y, z)) return 0;
            for (int k = 0; k < 4 && y - k >= 0; k++) { int id = d.ChunkOf[g.Index(x, y - k, z)]; if (id != 0) return id; }
            return 0;
        }

        // ---- views

        public void Build(District d, int seed)
        {
            district = d;
            if (litMat == null) Materials();
            foreach (var r in regions.Values) if (r) Destroy(r);
            regions.Clear(); gone.Clear();
            foreach (var l in lights) if (l) Destroy(l.gameObject);
            lights.Clear();
            foreach (var c in crates) if (c.t) Destroy(c.t.gameObject);
            crates.Clear();
            Items.Clear(); Items.AddRange(Place(d, seed));
            var keys = new HashSet<int>();
            foreach (var it in Items) keys.Add(RegionOf(it.Pos));
            foreach (var k in keys) BuildRegion(k);
            BuildProps(d, seed);
            BuildCrates();
            BuildGround(d, seed);
            // neon pools: the biggest signs throw coloured light on the street (a few, spread out)
            var used = new HashSet<int>();
            foreach (var it in Items)
            {
                if (lights.Count >= MaxLights) break;
                if (it.Kind != Kind.BladeSign && it.Kind != Kind.FasciaSign) continue;
                int cell = ((int)it.Pos.x / 40) * 100 + (int)it.Pos.z / 40;
                if (!used.Add(cell)) continue;
                var go = new GameObject("neon pool");
                go.transform.SetParent(transform, false);
                go.transform.position = it.Pos + new Vector3(DX[it.Dir], 0, DZ[it.Dir]) * 3f;
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = it.Colour; l.range = 20f; l.intensity = 2.4f; l.shadows = LightShadows.None;
                lights.Add(l);
            }
        }


        // ---- look 5: the ground that reads (asphalt tone patches, grime, cracks, puddles, kerb ink) and the rubble piles
        static readonly int[] GX = { 1, -1, 0, 0 }, GZ = { 0, 0, 1, -1 };
        Material rubbleMat; Transform rubbleRoot; int rubbleCount;
        public int RubbleCount => rubbleCount;
        const byte InkStreet = 1, InkPave = 2, InkDeck = 13;

        void BuildGround(District d, int seed)
        {
            var g = d.Grid;
            var root = new GameObject("ground decals").transform; root.SetParent(transform, false);
            regions[-2] = root.gameObject;
            var b = new MeshB();
            var grime = HlPalette.Hex("3d4866"); var patch = HlPalette.Hex("5a6e90"); var puddle = HlPalette.Hex("7f9fc2"); var crack = HlPalette.Hex("141425"); var kerb = HlPalette.Hex("1c1d33");
            var paint = HlPalette.Hex("e2d8bc");
            rubbleRoot = new GameObject("rubble").transform; rubbleRoot.SetParent(transform, false); regions[-3] = rubbleRoot.gameObject; rubbleCount = 0;
            var rubbleCells = new HashSet<int>();
            int maxY = Mathf.Min(g.H - 12, 60);
            for (int z = 1; z < g.D - 1; z++)
                for (int x = 1; x < g.W - 1; x++)
                    for (int y = 0; y < maxY; y++)
                    {
                        byte c = g.Get(x, y, z);
                        if (c == 0 || g.Get(x, y + 1, z) != 0) continue;
                        if (c != InkStreet && c != InkPave && c != InkDeck) continue;
                        bool open = true; for (int k = 1; k < 12 && open; k++) if (g.Get(x, y + 1 + k, z) != 0) open = false;
                        if (!open) continue;
                        uint h = Hash(x, y, z, 77, seed);
                        var pos = new Vector3(x + 0.5f, y + 1f + 0.03f, z + 0.5f);
                        int r = (int)(h % 1000);
                        float jx = ((h >> 10) & 255) / 255f - 0.5f, jz = ((h >> 18) & 255) / 255f - 0.5f;
                        if (c == InkStreet || c == InkDeck)
                        {
                            if (r < 28) b.Flat(pos + new Vector3(jx, 0, jz), (h >> 4) % 180, 2.2f + (h >> 6) % 4, 1.6f + (h >> 8) % 3, grime);
                            else if (r < 40) b.Flat(pos + new Vector3(jx, 0.005f, jz), ((h >> 4) & 1) * 90f, 3f, 2f, patch);
                            else if (r < 47) b.Flat(pos + new Vector3(jx, 0.01f, jz), (h >> 4) % 90, 2.6f, 1.5f, puddle);
                            else if (r < 70)
                            {
                                // a crack: three or four strokes zigzagging across the road
                                float yaw = (h >> 5) % 180; var p = pos; int n = 3 + (int)((h >> 9) & 1);
                                for (int s = 0; s < n; s++)
                                {
                                    float len = 1.1f + ((h >> (11 + s)) & 3) * 0.4f;
                                    b.Flat(p + new Vector3(0, 0.012f, 0), yaw, 0.11f, len, crack);
                                    p += Quaternion.Euler(0, yaw, 0) * Vector3.forward * len * 0.9f;
                                    yaw += (((h >> (3 + s * 2)) & 3) - 1.5f) * 40f;
                                }
                            }
                            else if (r < 78 && c == InkStreet) b.Flat(pos + new Vector3(jx, 0.015f, jz), 90f, 0.35f, 2.4f, paint);   // a worn lane dash
                        }
                        // kerb and wall-foot ink: a dark line along the edge where the ground meets a wall or a step
                        for (int dr = 0; dr < 4; dr++)
                        {
                            if (g.Get(x + GX[dr], y + 1, z + GZ[dr]) == 0) continue;
                            var at = pos + new Vector3(GX[dr], 0, GZ[dr]) * 0.36f; at.y += 0.02f;
                            if (GX[dr] != 0) b.Flat(at, 0f, 0.3f, 1f, kerb); else b.Flat(at, 0f, 1f, 0.3f, kerb);
                        }
                        // a rubble pile at the kerb (never mid-street), every pile in its own 40 m cell, at most MaxStartRubble
                        if (r > 996 && rubbleCount < MaxStartRubble && c == InkStreet && NearWall(g, x, y, z, 3) && rubbleCells.Add((x / 40) * 1000 + z / 40)) AddRubble(new Vector3(x + 0.5f, y + 1f, z + 0.5f), 3.2f + ((h >> 12) & 7) * 0.2f, (h >> 3) % 360);
                    }
            Emit(root.gameObject, "decals", b, litMat, false);
        }

        void AddRubble(Vector3 at, float width, float yaw)
        {
            var a = TripoKit.Get(TripoPart.Rubble);
            if (a == null || rubbleRoot == null) return;
            if (rubbleMat == null)
            {
                rubbleMat = TripoKit.MakeMaterial(a, Hardlight.InkKit.Ink.Orange);
                TripoKit.GradeGov(rubbleMat);
                rubbleMat.SetFloat("_GradeAmount", 0.8f);
            }
            TripoKit.Mount(rubbleRoot, a, yaw, width, new Vector3(0.5f, 0f, 0.5f), at, rubbleMat, "rubble pile");
            rubbleCount++;
        }

        // A chunk that broke or landed leaves a pile where it came down (the nearest ground below it).
        public void RubbleAt(Vector3 centre, float size)
        {
            if (district == null || rubbleCount >= 64) return;
            var g = district.Grid; int x = Mathf.Clamp((int)centre.x, 0, g.W - 1), z = Mathf.Clamp((int)centre.z, 0, g.D - 1);
            int y = Mathf.Clamp((int)centre.y, 0, g.H - 1);
            while (y > 0 && g.Get(x, y, z) == 0) y--;
            AddRubble(new Vector3(centre.x, y + 1f, centre.z), Mathf.Clamp(size * 0.35f, 2.4f, 5.5f), (x * 37 + z * 11) % 360);
        }

        public void OnChunkGone(int chunk)
        {
            if (district == null || chunk <= 0 || !gone.Add(chunk)) return;
            foreach (var it in Items) if (it.Chunk == chunk || it.Chunk2 == chunk) dirtyRegions.Add(RegionOf(it.Pos));
            foreach (var l in lights) if (l && Chunk(district, (int)l.transform.position.x, (int)l.transform.position.y, (int)l.transform.position.z) == chunk) l.enabled = false;
            foreach (var c in crates) if (c.it.Chunk == chunk && c.t) c.t.gameObject.SetActive(false);
            HidePropsOf(chunk);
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
            for (int i = 0; i < crates.Count; i++)
            {
                var (t, it) = crates[i];
                if (t == null || !t.gameObject.activeSelf || !Tramples(mechFeet, it)) continue;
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
                if (it.Kind != Kind.Crate) continue;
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
                go.AddComponent<MeshRenderer>().sharedMaterial = litMat;
                crates.Add((go.transform, it));
            }
            regions[-1] = root.gameObject;
        }

        void LateUpdate()
        {
            if (dirtyRegions.Count == 0) return;
            foreach (var k in dirtyRegions) BuildRegion(k);
            dirtyRegions.Clear();
        }

        static int RegionOf(Vector3 p) => Mathf.Clamp((int)p.x / Region, 0, 99) * 100 + Mathf.Clamp((int)p.z / Region, 0, 99);

        readonly MeshB lit = new MeshB(), shut = new MeshB(), neon = new MeshB(), halo = new MeshB();
        static readonly Rect Unit = new Rect(0, 0, 1, 1);

        void BuildRegion(int key)
        {
            if (regions.TryGetValue(key, out var old) && old) Destroy(old);
            lit.Clear(); shut.Clear(); neon.Clear(); halo.Clear();
            var root = new GameObject("dressing " + key);
            root.transform.SetParent(transform, false);
            regions[key] = root;
            foreach (var it in Items)
            {
                if (RegionOf(it.Pos) != key || gone.Contains(it.Chunk) || (it.Chunk2 != 0 && gone.Contains(it.Chunk2))) continue;
                var n = new Vector3(DX[it.Dir], 0, DZ[it.Dir]);
                var rot = Quaternion.LookRotation(n, Vector3.up);       // local z points out of the wall
                switch (it.Kind)
                {
                    case Kind.Shutter:
                        shut.Box(it.Pos, rot, it.Size, it.Colour);
                        lit.Box(it.Pos + Vector3.up * (it.Size.y * 0.5f + 0.25f) + n * 0.15f, rot, new Vector3(it.Size.x + 0.4f, 0.5f, it.Size.z + 0.3f), HlPalette.Hex("2c2d42"));
                        break;
                    case Kind.Graffiti: neon.Quad(it.Pos, rot, it.Size, it.Colour * 0.55f, Glyph(it.Glyph, 3, true), 0.2f); break;
                    case Kind.BladeSign:
                        {
                            lit.Box(it.Pos, rot, it.Size + new Vector3(0, 0.3f, 0.3f), HlPalette.Hex("1d1b2c"));
                            lit.Box(it.Pos - n * (it.Size.z * 0.5f + 0.1f) + Vector3.up * (it.Size.y * 0.25f), rot, new Vector3(0.3f, 0.3f, 0.6f), HlPalette.Hex("2c2d42"));
                            int rows = Mathf.Clamp(Mathf.RoundToInt(it.Size.y / 1.6f), 2, 6);
                            var uv = Glyph(it.Glyph, rows, false);
                            var side = rot * Vector3.right;
                            float phase = (it.Glyph % 17) / 17f;
                            neon.Quad(it.Pos + side * (it.Size.x * 0.5f + 0.03f), Quaternion.LookRotation(side, Vector3.up), new Vector3(it.Size.z - 0.3f, it.Size.y - 0.3f, 0), it.Colour, uv, phase, true);
                            neon.Quad(it.Pos - side * (it.Size.x * 0.5f + 0.03f), Quaternion.LookRotation(-side, Vector3.up), new Vector3(it.Size.z - 0.3f, it.Size.y - 0.3f, 0), it.Colour, uv, phase, true);
                            halo.Quad(it.Pos + side * (it.Size.x * 0.5f + 0.1f), Quaternion.LookRotation(side, Vector3.up), new Vector3(it.Size.z + 3.2f, it.Size.y + 3.2f, 0), it.Colour, Unit, phase);
                            halo.Quad(it.Pos - side * (it.Size.x * 0.5f + 0.1f), Quaternion.LookRotation(-side, Vector3.up), new Vector3(it.Size.z + 3.2f, it.Size.y + 3.2f, 0), it.Colour, Unit, phase);
                            break;
                        }
                    case Kind.FasciaSign:
                        lit.Box(it.Pos, rot, it.Size + new Vector3(0.3f, 0.3f, 0), HlPalette.Hex("1d1b2c"));
                        neon.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.03f), rot, new Vector3(it.Size.x - 0.4f, it.Size.y - 0.35f, 0), it.Colour, Glyph(it.Glyph, Mathf.Clamp(Mathf.RoundToInt(it.Size.x / 1.5f), 3, 7), true), (it.Glyph % 13) / 13f, true);
                        halo.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.12f), rot, new Vector3(it.Size.x + 3.4f, it.Size.y + 3.4f, 0), it.Colour, Unit, (it.Glyph % 13) / 13f);
                        break;
                    case Kind.VerticalSign:
                        {
                            lit.Box(it.Pos, rot, it.Size + new Vector3(0.3f, 0.3f, 0), HlPalette.Hex("14121f"));
                            int rows = Mathf.Clamp(Mathf.RoundToInt(it.Size.y / 1.3f), 3, 7);
                            float ph = (it.Glyph % 11) / 11f;
                            neon.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.03f), rot, new Vector3(it.Size.x - 0.3f, it.Size.y - 0.3f, 0), it.Colour, Glyph(it.Glyph, rows, false), ph, true);
                            halo.Quad(it.Pos + n * (it.Size.z * 0.5f + 0.12f), rot, new Vector3(it.Size.x + 3.2f, it.Size.y + 3.4f, 0), it.Colour, Unit, ph);
                            break;
                        }
                    case Kind.AcUnit:
                        if (tripoAc.Contains(it.Pos)) break;       // the Scenario mesh stands there instead (HlDressing.Props.cs)
                        lit.Box(it.Pos, rot, it.Size, it.Colour);
                        lit.Box(it.Pos + n * (it.Size.z * 0.5f + 0.02f), rot, new Vector3(it.Size.x * 0.7f, it.Size.y * 0.7f, 0.05f), HlPalette.Hex("2a2a40"));
                        break;
                    case Kind.Pipe: lit.Box(it.Pos, rot, it.Size, it.Colour); break;
                    case Kind.Trim: lit.Box(it.Pos, rot, it.Size, it.Colour); break;
                    case Kind.Crate: break;     // its own object (BuildCrates), so the mech can trample it
                    case Kind.Cable: break;
                }
            }
            Emit(root, "lit", lit, litMat, true);
            Emit(root, "shutters", shut, shutterMat, true);
            Emit(root, "neon", neon, neonMat, false);
            Emit(root, "halo", halo, haloMat, false);
            foreach (var it in Items)
            {
                if (it.Kind != Kind.Cable || RegionOf(it.Pos) != key || gone.Contains(it.Chunk) || gone.Contains(it.Chunk2)) continue;
                var lr = new GameObject("cable").AddComponent<LineRenderer>();
                lr.transform.SetParent(root.transform, false);
                lr.sharedMaterial = cableMat; lr.useWorldSpace = true; lr.generateLightingData = true;
                lr.shadowCastingMode = ShadowCastingMode.Off; lr.widthMultiplier = 0.16f;
                lr.startColor = lr.endColor = it.Colour;
                const int seg = 12; lr.positionCount = seg + 1;
                for (int s = 0; s <= seg; s++)
                {
                    float t = s / (float)seg;
                    lr.SetPosition(s, Vector3.Lerp(it.Pos, it.Size, t) + Vector3.down * it.Sag * 4f * t * (1 - t));
                }
            }
        }

        static void Emit(GameObject root, string name, MeshB b, Material m, bool shadows)
        {
            if (b.V.Count == 0) return;
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var mesh = new Mesh { name = root.name + " " + name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(b.V); mesh.SetNormals(b.N); mesh.SetColors(b.C); mesh.SetUVs(0, b.U); if (b.U1.Count > 0) { while (b.U1.Count < b.V.Count) b.U1.Add(Vector3.zero); mesh.SetUVs(1, b.U1); } mesh.SetTriangles(b.T, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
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
        }

        // Sign glyphs (look 6): kanji-like characters built from radicals (box, sun, cross, king, tree, water, roof, person, dots, three
        // bars, fire, field) laid out single, left-right or top-bottom, so signs read as signage without spelling a word. Drawn once into a
        // small R8 atlas at start (8 x 8 cells of 64 px) and cached; a run of cells is one sign.
        static Texture2D GlyphAtlas()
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
            var tex = new Texture2D(S, S, TextureFormat.R8, true) { name = "hl glyphs", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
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

        sealed class MeshB
        {
            public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
            public readonly List<Color> C = new List<Color>();
            public readonly List<Vector2> U = new List<Vector2>();
            public readonly List<Vector3> U1 = new List<Vector3>();
            public readonly List<int> T = new List<int>();
            public void Clear() { V.Clear(); N.Clear(); C.Clear(); U.Clear(); U1.Clear(); T.Clear(); }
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
                var wn = rot * n; for (int i = 0; i < 4; i++) { N.Add(wn); C.Add(c); }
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
                for (int i = 0; i < 4; i++) { N.Add(Vector3.up); C.Add(c); }
                U.Add(new Vector2(0, 0)); U.Add(new Vector2(0, d)); U.Add(new Vector2(w, d)); U.Add(new Vector2(w, 0));
                T.Add(b); T.Add(b + 1); T.Add(b + 2); T.Add(b); T.Add(b + 2); T.Add(b + 3);
            }

            // a quad facing rot's forward; size.x wide, size.y tall; uv rect into the glyph atlas; alpha = hum phase
            public void Quad(Vector3 centre, Quaternion rot, Vector3 size, Color c, Rect uv, float phase, bool panel = false)
            {
                Pad();
                var du = rot * Vector3.right * size.x * 0.5f; var dv = rot * Vector3.up * size.y * 0.5f;
                int b = V.Count;
                V.Add(centre - du - dv); V.Add(centre + du - dv); V.Add(centre + du + dv); V.Add(centre - du + dv);
                var n = rot * Vector3.forward; c.a = phase;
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
