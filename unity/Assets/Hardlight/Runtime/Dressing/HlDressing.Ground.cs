using System.Collections.Generic;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    // Look 5: the ground that reads (asphalt tone patches, grime, cracks, puddles, lane paint, kerb ink) and the rubble piles,
    // and what happens to all the dressing when the floor under it goes (kr0 2026-11-07: "floor debris stays suspended in air
    // when the floor collapses"). Every decal and pile belongs to the chunk it lies on. The ground's decals (and those on
    // chunks that never fall) are one merged mesh; each breakable chunk with decals gets its own small mesh. When a chunk
    // lets go, its decals, piles, crates, props, sign lights and wall dressing move under one root that follows the sim's
    // drop (Follow, smoothed like DistrictView's falling piece) and is destroyed when it lands. A chunk that breaks takes
    // its dressing with it at once.
    public sealed partial class HlDressing
    {
        public enum DecalKind : byte { Grime, Patch, Puddle, Crack, Paint, Kerb, Litter, Sidewalk, Cover }   // Sidewalk, Cover: the Undercity floor (UndercityFloor)
        public struct Decal { public Vector3 Pos; public float Yaw, W, D; public Color Colour; public int Chunk; public DecalKind Kind; }
        public struct Pile { public Vector3 Pos; public float Width, Yaw; public int Chunk; }

        public readonly List<Decal> Decals = new List<Decal>();
        public readonly List<Pile> StartRubble = new List<Pile>();
        static readonly int[] GX = { 1, -1, 0, 0 }, GZ = { 0, 0, 1, -1 };
        const byte InkStreet = 1, InkPave = 2, InkDeck = 13;
        public const int MaxRubble = 64;

        Material rubbleMat; Transform rubbleRoot; int rubbleCount;
        public int RubbleCount => rubbleCount;
        readonly Dictionary<int, GameObject> decalGroups = new Dictionary<int, GameObject>();   // 0: the merged static mesh; a chunk id once it has been split out of its regions
        // Decals on breakable chunks (roofs, decks, terraces) share one mesh per 32 m region (the authored map has ~850 such chunks: one mesh each was 846 draws). A chunk
        // gets its own mesh only when it has to move (DecalGroup, Take): it is cut out of its regions then, so it rides its fall as before.
        readonly Dictionary<int, GameObject> decalRegions = new Dictionary<int, GameObject>();
        readonly Dictionary<int, HashSet<int>> regionChunks = new Dictionary<int, HashSet<int>>();
        readonly Dictionary<int, List<int>> chunkRegions = new Dictionary<int, List<int>>();
        readonly HashSet<int> splitDecalChunks = new HashSet<int>();
        Transform decalRoot;
        readonly List<(Transform t, int chunk)> piles = new List<(Transform, int)>();
        readonly Dictionary<int, Transform> falling = new Dictionary<int, Transform>();

        // Decals on the ground (or on anything that never falls) share group 0; the rest group by their chunk.
        public static int GroupOf(int chunk) => chunk <= District.GroundId ? 0 : chunk;

        // The chunk a decal or pile lying on floor cell (x, y, z) belongs to.
        static int FloorChunk(District d, int x, int y, int z) => d.Grid.InBounds(x, y, z) ? d.ChunkOf[d.Grid.Index(x, y, z)] : 0;

        // ---- placement (pure: the same district and seed always give the same decals and piles; EditMode tests read them)

        // Grime pools in coarse 12 m cells (look 5, item 1): a patch or puddle may lie only where the cell's noise passes this.
        public const int PoolCell = 12; public const float PoolPass = 0.6f;
        public static float PoolNoise(int x, int z, int seed) => (Hash(x / PoolCell, z / PoolCell, 0, 55, seed) & 0xffff) / 65536f;

        // The surface colour moved a few value steps (1 step = 0.01 of HSV value): patches and puddles stay close to the road they lie on.
        public static Color Shift(Color c, float dv)
        {
            Color.RGBToHSV(c, out float hh, out float ss, out float vv);
            return Color.HSVToRGB(hh, ss, Mathf.Clamp01(vv + dv));
        }
        /// Half of HlInkLit's night tint of the Undercity street (1.0, 0.9, 1.15): the shader tints the street's own albedo only, never a decal's vertex colour, so a tonal decal drawn
        /// in the street's plain grey reads green-grey against the night street. This keeps it in the street's hue family by day and by night (uclook fix1).
        public static Color StreetCast(Color c) => new Color(c.r, c.g * 0.95f, c.b * 1.07f, c.a);
        public const float PatchSteps = 0.05f, PuddleSteps = 0.058f, GrimeSteps = -0.035f;   // GrimeSteps: a grime blot, steps off its surface (darker; three more steps of variation by hash)

        /// True when this district's Foundry floor really draws (DistrictView.GroundWantedFor: the look, GroundPlan.On, atlas G present, layout built):
        /// PlaceGround leaves the road marks off only then.
        public static bool FoundryFloor(District d) => DistrictView.GroundWantedFor(d);

        public static void PlaceGround(District d, int seed, List<Decal> decals, List<Pile> rubble)
        {
            decals.Clear(); rubble.Clear();
            var g = d.Grid;
            bool nu = LookProfile.Decals && !LookProfile.Foundry2;
            var litterCells = new HashSet<long>();
            // the Foundry's ground is street ink everywhere (lots, yards, aprons): its lane dashes go only on its streets and the Convoy lane
            // (fix round W, final-capture finding: dashes over every lot read as noise from 90 m)
            List<Hardlight.Gen.Rect2> paintOn = null;
            if (d.Level != null && d.Level.Profile == Hardlight.Gen.ProfileId.FoundryBelt)
            {
                var fp = d.Level.Foundry != null ? d.Level.Foundry.Profile : Hardlight.Gen.DistrictProfile.Foundry;
                paintOn = Hardlight.Gen.FoundryStructure.LaneBand(fp);
                foreach (var st in fp.Streets) paintOn.Add(st.Area);
            }
            bool Painted(int x, int z) { if (paintOn == null) return true; foreach (var q in paintOn) if (q.Contains(x, z)) return true; return false; }
            // the Foundry industrial floor (slice F1, `look ground`, DistrictView.Ground): the Undercity road marks are off on the Foundry (the grime
            // blots that read as blue rhombi, tone patches, crack strokes and the scattered lane dashes); the lane lines are the floor's own now.
            // Puddles at wall feet, kerb ink, litter and rubble stay. Off (or any other district): today's decals exactly.
            bool works = paintOn != null && FoundryFloor(d);
            // V3 floor (`look ucfloor`): the Undercity band's street is laid out by UndercityFloor (sidewalks, kerbs, centre lines, crossings,
            // covers, squared patches), so its scattered marks go there as on the Foundry floor; puddles, kerb ink, litter and rubble stay
            bool ucFloor = UndercityFloor.On(d);
            var grime = HlPalette.Hex("3d4866"); var patch = HlPalette.Hex("5a6e90"); var puddle = HlPalette.Hex("7f9fc2"); var crack = HlPalette.Hex("141425"); var kerb = HlPalette.Hex("1c1d33");
            var paint = HlPalette.Hex("e2d8bc");
            // Foundry 2 (night): the raw navy grime, blue patch and light-blue puddle read as light-blue specks over the whole floor; they become dark greys
            if (LookProfile.Foundry2) { grime = HlPalette.Hex("3a3b3e"); patch = HlPalette.Hex("4a4c4f"); puddle = HlPalette.Hex("45474a"); }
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
                        int chunk = FloorChunk(d, x, y, z);
                        void Flat(Vector3 at, float yaw, float w, float dd, Color col, DecalKind kind = DecalKind.Grime) => decals.Add(new Decal { Pos = at, Yaw = yaw, W = w, D = dd, Colour = col, Chunk = chunk, Kind = kind });
                        uint h = Hash(x, y, z, 77, seed);
                        var pos = new Vector3(x + 0.5f, y + 1f + 0.03f, z + 0.5f);
                        int r = (int)(h % 1000);
                        float jx = ((h >> 10) & 255) / 255f - 0.5f, jz = ((h >> 18) & 255) / 255f - 0.5f;
                        bool laid = works || (ucFloor && y == 0 && c == InkStreet && UndercityFloor.Owns(d, x));
                        if (c == InkStreet || c == InkDeck)
                        {
                            if (laid && (r < 40 || (r >= 47 && r < 58))) { }   // the works floor: no grime blot, tone patch or crack (the wall-foot puddles stay)
                            else if (r < 28)
                            {
                                // uclook fix1 (kr0 2026-11-24, "the ground texture doesn't seem right"): the grime blot's own navy (3d4866) went to the shader raw and read as blue camouflage on the
                                // avenues, the megablock and the podium. The new look draws it a few steps darker than the surface it lies on, as the patches are (the old look keeps the raw colour).
                                var gcol = nu ? StreetCast(Shift(BoardPalette.District(c, grime, Band.Avenue), GrimeSteps - ((h >> 12) & 3) * 0.012f)) : grime;
                                Flat(pos + new Vector3(jx, 0, jz), (h >> 4) % 180, 2.2f + (h >> 6) % 4, 1.6f + (h >> 8) % 3, gcol, DecalKind.Grime);
                            }
                            else if (r < 40)
                            {
                                // new: a patch only in a grime pool and near a wall, lane-aligned, within 5 value steps of the road
                                if (!nu) Flat(pos + new Vector3(jx, 0.005f, jz), ((h >> 4) & 1) * 90f, 3f, 2f, patch, DecalKind.Patch);
                                else if (PoolNoise(x, z, seed) > PoolPass && NearWall(g, x, y, z, 8))
                                    Flat(pos + new Vector3(jx, 0.005f, jz), ((h >> 4) & 1) * 90f, 3f, 2f, Shift(BoardPalette.District(c, patch, Band.Avenue), PatchSteps), DecalKind.Patch);
                            }
                            else if (r < 47)
                            {
                                // new: a puddle only in a pool and within 1.5 m of a wall foot, lane-aligned
                                if (!nu) Flat(pos + new Vector3(jx, 0.01f, jz), (h >> 4) % 90, 2.6f, 1.5f, puddle, DecalKind.Puddle);
                                else if (PoolNoise(x, z, seed) > PoolPass && NearWall(g, x, y, z, 1))
                                    Flat(pos + new Vector3(jx, 0.01f, jz), ((h >> 4) & 1) * 90f, 2.6f, 1.5f, Shift(BoardPalette.District(c, puddle, Band.Avenue), PuddleSteps), DecalKind.Puddle);
                            }
                            else if (r < 58)   // was 70: half the crack strokes (playtest 2026-11-18, road ink read as scribble)
                            {
                                // a crack: three or four strokes zigzagging across the road
                                float yaw = (h >> 5) % 180; var p = pos; int n = 3 + (int)((h >> 9) & 1);
                                for (int s = 0; s < n; s++)
                                {
                                    float len = 1.1f + ((h >> (11 + s)) & 3) * 0.4f;
                                    // S1 (float lint): a stroke lies only where there is road under its middle (it zigzags up to 6 m from its cell, over a roof edge)
                                    int sx = Mathf.FloorToInt(p.x), sz = Mathf.FloorToInt(p.z);
                                    if (g.Get(sx, y, sz) != 0 && g.Get(sx, y + 1, sz) == 0) Flat(p + new Vector3(0, 0.012f, 0), yaw, 0.11f, len, crack, DecalKind.Crack);
                                    p += Quaternion.Euler(0, yaw, 0) * Vector3.forward * len * 0.9f;
                                    yaw += (((h >> (3 + s * 2)) & 3) - 1.5f) * 40f;
                                }
                            }
                            else if (r < 78 && c == InkStreet) { if (!laid && Painted(x, z)) Flat(pos + new Vector3(jx, 0.015f, jz), 90f, 0.35f, 2.4f, paint, DecalKind.Paint); }   // a worn lane dash
                            else if (nu && r < 84 && NearWall(g, x, y, z, 3) && litterCells.Add(((long)(x / PoolCell) * 1000 + z / PoolCell) * 100 + y))
                            {
                                // drawn litter: one group a 12 m cell, 1 to 3 pieces, the surface's hue, at most 6 value steps off it
                                int pieces = 1 + (int)((h >> 6) % 3);
                                float x0 = x / PoolCell * PoolCell, z0 = z / PoolCell * PoolCell;
                                for (int k = 0; k < pieces; k++)
                                {
                                    var at = pos + new Vector3(jx * 0.2f + (k - 1) * 0.3f, 0.014f, jz * 0.2f + (((h >> (3 + k)) & 1) - 0.5f) * 0.3f);   // inside the cell it was drawn for
                                    at.x = Mathf.Clamp(at.x, x0 + 0.3f, x0 + PoolCell - 0.3f); at.z = Mathf.Clamp(at.z, z0 + 0.3f, z0 + PoolCell - 0.3f);
                                    Flat(at, (h >> (8 + k)) % 180, 0.5f, 0.35f, Shift(BoardPalette.District(c, patch, Band.Avenue), ((h >> (12 + k)) & 1) == 0 ? -0.05f : 0.05f), DecalKind.Litter);
                                }
                            }
                        }
                        // kerb and wall-foot ink: a dark line along the edge where the ground meets a wall or a step
                        for (int dr = 0; dr < 4; dr++)
                        {
                            if (g.Get(x + GX[dr], y + 1, z + GZ[dr]) == 0) continue;
                            var at = pos + new Vector3(GX[dr], 0, GZ[dr]) * 0.36f; at.y += 0.02f;
                            if (GX[dr] != 0) Flat(at, 0f, 0.3f, 1f, kerb, DecalKind.Kerb); else Flat(at, 0f, 1f, 0.3f, kerb, DecalKind.Kerb);
                        }
                        // a rubble pile at the kerb (never mid-street), every pile in its own 40 m cell, at most MaxStartRubble
                        if (r > 996 && rubble.Count < MaxStartRubble && c == InkStreet && NearWall(g, x, y, z, 3) && rubbleCells.Add((x / 40) * 1000 + z / 40))
                            rubble.Add(new Pile { Pos = new Vector3(x + 0.5f, y + 1f, z + 0.5f), Width = 3.2f + ((h >> 12) & 7) * 0.2f, Yaw = (h >> 3) % 360, Chunk = chunk });
                    }
        }

        // ---- views

        void ClearGround()
        {
            foreach (var kv in falling) if (kv.Value) Kill(kv.Value.gameObject);
            falling.Clear(); decalGroups.Clear(); decalRegions.Clear(); regionChunks.Clear(); chunkRegions.Clear(); splitDecalChunks.Clear(); piles.Clear();
        }

        void BuildGround(District d, int seed)
        {
            var root = new GameObject("ground decals"); root.transform.SetParent(transform, false);
            regions[-2] = root;
            rubbleRoot = new GameObject("rubble").transform; rubbleRoot.SetParent(transform, false); regions[-3] = rubbleRoot.gameObject; rubbleCount = 0;
            PlaceGround(d, seed, Decals, StartRubble);
            if (UndercityFloor.On(d)) UndercityFloor.Place(d, seed, Decals);   // V3 floor: merged into the same decal meshes (+0 draws)
            decalRoot = root.transform;
            var groups = new Dictionary<int, MeshB>();   // 0: the ground; regions are built below
            foreach (var dc in Decals)
            {
                int k = GroupOf(dc.Chunk);
                if (k != 0)
                {
                    int rg = DecalRegion(dc.Pos);
                    if (!regionChunks.TryGetValue(rg, out var set)) regionChunks[rg] = set = new HashSet<int>();
                    set.Add(k);
                    if (!chunkRegions.TryGetValue(k, out var rl)) chunkRegions[k] = rl = new List<int>();
                    if (!rl.Contains(rg)) rl.Add(rg);
                    continue;
                }
                if (!groups.TryGetValue(0, out var b)) groups[0] = b = new MeshB();
                // vertex colours reach the shader raw while the road's material colour is converted to linear (project colour space is Linear): a decal
                // drawn in the road's sRGB value came out far paler than the road (the pale sheets). The new look converts, so a patch reads 5 steps off.
                b.Flat(dc.Pos, dc.Yaw, dc.W, dc.D, dc.Colour);
            }
            foreach (var kv in groups)
            {
                var go = Emit(root, "decals", kv.Value, litMat, false);
                if (go != null) decalGroups[kv.Key] = go;
            }
            foreach (int rg in new List<int>(regionChunks.Keys)) BuildDecalRegion(rg);
            foreach (var p in StartRubble) AddRubble(p.Pos, p.Width, p.Yaw, GroupOf(p.Chunk));
        }

        // Decal meshes are static and small: 96 m cells (at most 8 x 6 on the 768 x 512 map), not the 32 m dressing regions.
        static int DecalRegion(Vector3 p) => Mathf.Clamp((int)p.x / 96, 0, 99) * 100 + Mathf.Clamp((int)p.z / 96, 0, 99);

        // One region's merged mesh of the decals on breakable chunks that have not been split out.
        void BuildDecalRegion(int rg)
        {
            if (decalRegions.TryGetValue(rg, out var old)) { if (old) Kill(old); decalRegions.Remove(rg); }
            var b = new MeshB();
            foreach (var dc in Decals)
            {
                int k = GroupOf(dc.Chunk);
                if (k == 0 || splitDecalChunks.Contains(k) || gone.Contains(k) || DecalRegion(dc.Pos) != rg) continue;
                b.Flat(dc.Pos, dc.Yaw, dc.W, dc.D, dc.Colour);
            }
            var go = Emit(decalRoot.gameObject, "decals region " + rg, b, litMat, false);
            if (go != null) decalRegions[rg] = go;
        }

        // Cuts a breakable chunk's decals out of the region meshes into a mesh of their own (so they can ride its fall); returns it, or null if the chunk has none.
        GameObject SplitDecals(int chunk)
        {
            if (decalGroups.TryGetValue(chunk, out var g)) return g;
            if (splitDecalChunks.Contains(chunk)) return null;   // already split out and moved with its chunk
            if (!chunkRegions.TryGetValue(chunk, out var rgs) || decalRoot == null) return null;
            splitDecalChunks.Add(chunk);
            var b = new MeshB();
            foreach (var dc in Decals) if (GroupOf(dc.Chunk) == chunk) b.Flat(dc.Pos, dc.Yaw, dc.W, dc.D, dc.Colour);
            var go = Emit(decalRoot.gameObject, "decals " + chunk, b, litMat, false);
            if (go != null) decalGroups[chunk] = go;
            foreach (int rg in rgs) BuildDecalRegion(rg);
            return go;
        }

        // How many decal meshes the ground has (1 merged static mesh, one per 32 m region of breakable-chunk decals, one per chunk split out to move).
        public int DecalMeshCount => decalGroups.Count + decalRegions.Count;
        public GameObject DecalGroup(int chunk) { int k = GroupOf(chunk); return k == 0 ? (decalGroups.TryGetValue(0, out var g) ? g : null) : SplitDecals(k); }

        void AddRubble(Vector3 at, float width, float yaw, int chunk)
        {
            var a = TripoKit.Get(TripoPart.Rubble);
            if (a == null || rubbleRoot == null) return;
            if (rubbleMat == null)
            {
                rubbleMat = TripoKit.MakeMaterial(a, Hardlight.InkKit.Ink.Orange);
                TripoKit.GradeRubble(rubbleMat);     // grey whatever the State skin says (BOARD, District ambience item 4)
            }
            var go = TripoKit.Mount(rubbleRoot, a, yaw, width, new Vector3(0.5f, 0f, 0.5f), at, rubbleMat, "rubble pile");
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) r.renderingLayerMask |= Feel.HlLook.SpillLayer;   // neon spill lights it like the rest of the dressing
            piles.Add((go.transform, chunk));
            rubbleCount++;
        }

        public IEnumerable<(Transform t, int chunk)> Piles => piles;

        // Piles that went with their chunk no longer count toward MaxRubble, so later landings still leave rubble.
        void DropPiles(int chunk)
        {
            for (int i = piles.Count - 1; i >= 0; i--)
                if (piles[i].chunk == chunk) { piles.RemoveAt(i); rubbleCount--; }
        }

        // A chunk that broke or landed leaves a pile where it came down (the nearest ground below it); the pile belongs to
        // whatever it lies on, so it goes if that goes later.
        public void RubbleAt(Vector3 centre, float size)
        {
            if (district == null || rubbleCount >= MaxRubble) return;
            var g = district.Grid; int x = Mathf.Clamp((int)centre.x, 0, g.W - 1), z = Mathf.Clamp((int)centre.z, 0, g.D - 1);
            int y = Mathf.Clamp((int)centre.y, 0, g.H - 1);
            while (y > 0 && g.Get(x, y, z) == 0) y--;
            AddRubble(new Vector3(centre.x, y + 1f, centre.z), Mathf.Clamp(size * 0.35f, 2.4f, 5.5f), (x * 37 + z * 11) % 360, GroupOf(FloorChunk(district, x, y, z)));
        }

        // ChunkFall: everything on the chunk rides its piece down.
        public void OnChunkFall(int chunk)
        {
            if (district == null || chunk <= District.GroundId || gone.Contains(chunk)) return;
            var root = new GameObject("falling dressing " + chunk);
            root.transform.SetParent(transform, false);
            falling[chunk] = root.transform;
            BuildItems(root, 0, chunk);                                        // its signs, shutters, pipes, trim
            Take(chunk, root.transform);
        }

        // ChunkLanded: the piece is rubble now (the sim's voxels and RubbleAt's pile); what rode it is gone.
        public void OnChunkLanded(int chunk)
        {
            if (falling.TryGetValue(chunk, out var root)) { if (root) Kill(root.gameObject); falling.Remove(chunk); DropPiles(chunk); }
        }

        // ChunkBroken: the chunk is gone at once, and so is what was on it. The sim only breaks a Standing chunk (District.Damage,
        // RaidBoss.doSlam), so a break never follows a fall; if one did, the riding dressing would go at once like a landing.
        public void OnChunkGone(int chunk)
        {
            if (district == null || chunk <= District.GroundId) return;
            if (falling.ContainsKey(chunk)) { OnChunkLanded(chunk); return; }
            if (gone.Contains(chunk)) return;
            Take(chunk, null);
        }

        // Moves (into != null) or hides everything of the chunk, and marks its wall dressing to be rebuilt without it.
        void Take(int chunk, Transform into)
        {
            gone.Add(chunk);
            void Move(GameObject go) { if (!go) return; if (into != null) go.transform.SetParent(into, true); else go.SetActive(false); }
            SplitDecals(chunk);
            if (decalGroups.TryGetValue(chunk, out var dg)) { Move(dg); decalGroups.Remove(chunk); }
            foreach (var p in piles) if (p.chunk == chunk && p.t) Move(p.t.gameObject);
            if (into == null) DropPiles(chunk);
            foreach (var c in crates) if (c.it.Chunk == chunk && c.t) Move(c.t.gameObject);
            for (int i = 0; i < lights.Count; i++) if (lightChunks[i] == chunk && lights[i]) Move(lights[i].gameObject);
            PropsOf(chunk, into);
            foreach (var it in Items) if (it.Chunk == chunk || it.Chunk2 == chunk) dirtyRegions.Add(RegionOf(it.Pos));
            foreach (var b in Boards) if (b.Chunk == chunk && !b.Standalone) dirtyRegions.Add(RegionOf(b.Pos));
        }

        // Each frame: the falling roots follow the sim's drop, smoothed between ticks like DistrictView.Render.
        public void Follow(float alpha)
        {
            if (district == null || falling.Count == 0) return;
            foreach (var kv in falling)
            {
                if (!kv.Value) continue;
                kv.Value.localPosition = new Vector3(0f, -DropOf(district.Chunks[kv.Key], alpha), 0f);
            }
        }

        public static float DropOf(Hardlight.Sim.Chunk c, float alpha) => c.State == ChunkState.Falling ? c.Drop + c.DropV * FixedClock.Dt * alpha : c.Drop;

        public Transform FallingRoot(int chunk) => falling.TryGetValue(chunk, out var t) ? t : null;
    }
}
