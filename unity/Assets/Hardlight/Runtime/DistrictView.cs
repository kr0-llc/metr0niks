using System.Collections.Generic;
using Hardlight.Sim;
using Hardlight.Gen;
using UnityEngine;
using UnityEngine.Rendering;
using RInk = Hardlight.Gen.Ink;
using Metr0niks.Core;

namespace Hardlight.Runtime
{
    // Draws the district: one greedy mesh per 16 m grid column with a submesh per ink colour (Hardlight/Kit/InkLit), remeshed
    // when the sim marks a column dirty; falling pieces as their own meshes; ink cracks on damaged chunks.
    // Reads the sim only. The extraction point's beacon, zone wall and floor rings are in DistrictView.Extract.cs.
    public sealed partial class DistrictView : MonoBehaviour
    {
        District district;
        Material[][] inkMats; Material crackMat;      // one material set per band (undercity, avenue, civic, podium): the building kinds' colour blocks
        const int Bands = 4;
        readonly Dictionary<uint, int> colourIndex = new Dictionary<uint, int>();
        readonly Dictionary<int, (GameObject go, Mesh mesh)> columns = new Dictionary<int, (GameObject, Mesh)>();
        readonly Dictionary<int, Transform> pieces = new Dictionary<int, Transform>();
        readonly Dictionary<int, (Transform root, int shown)> cracks = new Dictionary<int, (Transform, int)>();
        readonly MeshBuffers buffers = new MeshBuffers();
        public int Triangles { get; private set; }
        public int RemeshPerFrame = 6;
        // Op 2 perf pass (2026-11-21): a charge blowing Site 3 dirtied about 11 chunks at once and their remesh (about 1.4 ms each) took
        // 8.4 ms and 6.7 ms on the two frames after the blow, on top of the sim's own collapse. The remesh now also stops once a frame has
        // spent RemeshBudgetMs (at least one chunk a frame, so nothing starves); the rest follow on the next frames, while the piece is
        // still in its first few centimetres of fall. 0 turns the budget off (the old count-only rule).
        public float RemeshBudgetMs = 2.5f;
        public static bool RemeshMore(int done, int perFrame, double spentMs, float budgetMs) => done < perFrame && (done == 0 || budgetMs <= 0f || spentMs < budgetMs);
        public Material Override;                  // M3: when set, every column draws with it (the Netsight hologram)
        public void ApplyOverride() { foreach (var k in columns.Keys) ReMat(k); }

        /// Culls distant 16 m columns in street view when RenderDistance is reduced; Netsight overview keeps all columns visible.
        public void SetDistanceCull(Vector3 camPos, float maxDist, bool overview)
        {
            if (district == null) return;
            int w = district.Grid.ChunksX;
            bool all = overview || maxDist <= 0f;
            float r = maxDist + 24f;
            float r2 = r * r;
            foreach (var kv in columns)
            {
                var go = kv.Value.go;
                if (!go) continue;
                bool show = all;
                if (!show)
                {
                    float cx = (kv.Key % w + 0.5f) * VoxelGrid.Chunk - camPos.x;
                    float cz = (kv.Key / w + 0.5f) * VoxelGrid.Chunk - camPos.z;
                    show = cx * cx + cz * cz <= r2;
                }
                if (go.activeSelf != show) go.SetActive(show);
            }
        }
        void ReMat(int key)
        {
            var col = columns[key]; var mr = col.go.GetComponent<MeshRenderer>();
            if (Override == null) { var g = district.Grid; Remesh(key % g.ChunksX, key / g.ChunksX); return; }
            var mats = mr.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = Override; mr.sharedMaterials = mats;
        }

        public void Init(District d)
        {
            district = d;
            GroundFlag();                          // the Foundry floor's concrete street colour (DistrictView.Ground.cs), before the materials are built
            // the Undercity's colour override (BoardPalette.UndercityRole) follows the level; materials built for another level are re-read
            bool ucLevel = d.Level != null && d.Level.Profile == ProfileId.Undercity, ucChanged = Dressing.BoardPalette.UndercityLevel != ucLevel;
            Dressing.BoardPalette.UndercityLevel = ucLevel;
            // Foundry 2's table, facades and window cells follow the map (FoundryLabApp's panel flips it between raids; the materials outlive a raid)
            bool f2 = Dressing.LookProfile.Foundry2, f2Changed = f2 != foundry2Built;
            foundry2Built = f2;
            Shader.SetGlobalFloat(NoWindowsId, f2 ? 1f : 0f);   // HlInkLit: no old day window cells on Foundry 2's plain walls
            if (inkMats == null) BuildMaterials(); else if (ucChanged || f2Changed) Recolour();
            foreach (var c in columns.Values) { Destroy(c.mesh); Destroy(c.go); }
            columns.Clear();
            foreach (var p in pieces.Values) if (p) Destroy(p.gameObject);
            pieces.Clear();
            foreach (var c in cracks.Values) if (c.root) Destroy(c.root.gameObject);
            cracks.Clear();
            MountPlazaKit();                       // the uplink area's street-kit meshes (DistrictView.PlazaKit.cs), before the columns are meshed
            var g = d.Grid; Triangles = 0;
            for (int cz = 0; cz < g.ChunksZ; cz++)
                for (int cx = 0; cx < g.ChunksX; cx++) Remesh(cx, cz);
            for (int i = 0; i < g.Dirty.Length; i++) g.Dirty[i] = false;
            MountGround();                         // the Foundry industrial floor (DistrictView.Ground.cs): before the kit, whose chunks take its pieces
            MountFoundryKit();                     // the Foundry Belt kit skins (DistrictView.Kit.cs), after the columns: `look kit`, off by default
        }

        bool foundry2Built;
        static readonly int NoWindowsId = Shader.PropertyToID("_HlNoWin");

        /// The colour an ink draws in a band: BoardPalette.District over the raw ink (BuildMaterials, Recolour and the tests read it).
        public static Color InkColour(byte i, Dressing.Band band) => Dressing.BoardPalette.District(i, Raw(RInk.Rgb[i]), band);

        void BuildMaterials()
        {
            // juicer hook: the Hardlight ink shader (see-through stipple, grime) and the board palette (Runtime/Feel)
            var inkLit = Feel.HlPalette.Lit;
            inkMats = new Material[Bands][];
            for (int b = 0; b < Bands; b++)
            {
                inkMats[b] = new Material[RInk.Rgb.Length];
                for (byte i = 1; i < RInk.Rgb.Length; i++)
                {
                    uint k = RInk.Rgb[i];
                    var col = InkColour(i, (Dressing.Band)b);
                    var m = new Material(inkLit) { name = "hardlight ink " + i + " " + (Dressing.Band)b, enableInstancing = true };
                    m.SetColor("_BaseColor", col);
                    m.SetFloat("_Grime", 7f);
                    if (RInk.Glows(i)) m.SetColor("_EmissionColor", col * Dressing.BoardPalette.Glow(i));
                    m.SetColor("_NetColor", new Color(0.27f, 0.88f, 1f, 0f));
                    Facade(m, (Dressing.Band)b, i);
                    m.SetFloat("_KitGround", Dressing.BoardPalette.UndercityLevel ? Dressing.HlDressing.KitShadeGround : 0f);
                    inkMats[b][i] = m;
                    if (b == 0) colourIndex[(k << 8) | (RInk.Glows(i) ? 0u : 0xffu)] = i;
                }
            }
            crackMat = new Material(inkLit) { name = "hardlight crack" };
            crackMat.SetColor("_BaseColor", new Color(0.09f, 0.08f, 0.14f));
        }

        static readonly int FacadeKindId = Shader.PropertyToID("_FacadeKind"), FacadeParamsId = Shader.PropertyToID("_FacadeParams");

        /// The facade a material draws (buildings pass, LookProfile.Facade): its building kind, one per (band, wall byte) like the colour
        /// block, so the kinds cost no new material and no new draw call; 0 is the old cell. Pure: tests read it.
        public static int FacadeKindOf(Dressing.Band band, byte wall) => Dressing.LookProfile.Facade && !Dressing.LookProfile.Foundry2 ? (int)Dressing.BuildingKinds.Of(band, wall) : 0;

        static void Facade(Material m, Dressing.Band band, byte i)
        {
            m.SetFloat(FacadeKindId, FacadeKindOf(band, i));
            m.SetVector(FacadeParamsId, new Vector4(Dressing.LookProfile.FacadeFade, Dressing.LookProfile.Sodium, Dressing.LookProfile.Grime, 0f));
        }

        /// <summary>The street's colour in a band, as its ink material draws it (HlOutskirts' skirt matches it at the grid edge).</summary>
        public static Color StreetColour(Dressing.Band band) => Dressing.BoardPalette.District(RInk.Street, Raw(RInk.Rgb[RInk.Street]), band);

        static Color Raw(uint k) => new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);

        /// Re-reads every material's colour from BoardPalette (a `look kinds` flip); no remesh, the submeshes keep their materials.
        public void Recolour()
        {
            if (inkMats == null) return;
            for (int b = 0; b < Bands; b++)
                for (byte i = 1; i < RInk.Rgb.Length; i++)
                {
                    var col = InkColour(i, (Dressing.Band)b);
                    inkMats[b][i].SetColor("_BaseColor", col);
                    if (RInk.Glows(i)) inkMats[b][i].SetColor("_EmissionColor", col * Dressing.BoardPalette.Glow(i));
                    Facade(inkMats[b][i], (Dressing.Band)b, i);
                    inkMats[b][i].SetFloat("_KitGround", Dressing.BoardPalette.UndercityLevel ? Dressing.HlDressing.KitShadeGround : 0f);
                }
            KitFacade();   // the Foundry hall kind while the kit stands (DistrictView.Kit)
            padHidden = false; ApplyPhotoPad();   // a recolour while photo mode holds keeps the ring hidden
        }

        // ---- photo mode (fix round W): the pink PadPaint ring painted on the ground around the uplink terminal is a world guide, so it goes
        // with the rest. Its material takes the street's colour with no emission while HlPhoto.On, and Recolour-s back after (Clear included:
        // polled every TickExtract). A view-only colour change; no voxel, no rule.
        bool padHidden;
        /// <summary>True while photo mode holds the terminal's pink ground ring hidden.</summary>
        public bool PadPaintHidden => padHidden;
        /// <summary>The PadPaint material's base colour in a band (tests read it).</summary>
        public Color PadPaintColour(Dressing.Band band) => inkMats != null ? inkMats[(int)band][RInk.PadPaint].GetColor("_BaseColor") : default;

        void ApplyPhotoPad()
        {
            if (inkMats == null || padHidden == HlPhoto.On) return;
            padHidden = HlPhoto.On;
            for (int b = 0; b < Bands; b++)
            {
                var m = inkMats[b][RInk.PadPaint]; if (m == null) continue;
                var band = (Dressing.Band)b;
                var col = Dressing.BoardPalette.District(RInk.PadPaint, Raw(RInk.Rgb[RInk.PadPaint]), band);
                if (padHidden)
                {
                    var street = Dressing.BoardPalette.District(RInk.Street, Raw(RInk.Rgb[RInk.Street]), band); street.a = col.a;
                    m.SetColor("_BaseColor", street); m.SetColor("_EmissionColor", Color.black);
                }
                else
                {
                    m.SetColor("_BaseColor", col); m.SetColor("_EmissionColor", col * Dressing.BoardPalette.Glow(RInk.PadPaint));
                }
            }
        }

        // The band of a world x (a column's centre or a piece's origin); the avenue set when there is no level to ask.
        Dressing.Band BandAt(int x) => district != null && district.Level != null ? Dressing.BuildingKinds.BandOf(district.Level, x) : Dressing.Band.Avenue;

        static readonly Unity.Profiling.ProfilerMarker MkRemesh = new Unity.Profiling.ProfilerMarker("Hl.Remesh"), MkKit = new Unity.Profiling.ProfilerMarker("Hl.KitTick");

        void Update()
        {
            if (district == null) return;
            UcKitPoll();   // Undercity pass C: a kit chunk's first hit shows its voxels (DistrictView.UcKit.cs)
            var g = district.Grid; int done = 0; long t0 = 0;
            using (MkRemesh.Auto())
                for (int i = 0; i < g.Dirty.Length && done < RemeshPerFrame; i++)
                {
                    if (!g.Dirty[i]) continue;
                    if (done > 0 && !RemeshMore(done, RemeshPerFrame, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency, RemeshBudgetMs)) break;   // the clock is read only between remeshes
                    if (done == 0) t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    g.Dirty[i] = false; done++;
                    Remesh(i % g.ChunksX, i / g.ChunksX);
                }
            using (MkKit.Auto()) KitTick(false);
        }

        public static int RemeshCalls;   // diagnostics: chunks remeshed since the app started (perf checks read the difference)
        void Remesh(int cx, int cz)
        {
            RemeshCalls++;
            var g = district.Grid; int key = cz * g.ChunksX + cx;
            PlazaHide(cx, cz);
            UcKitHide(cx, cz);   // Undercity pass C: the whole kit buildings' chunks (DistrictView.UcKit.cs; PlazaRestore puts them back)
            try { GreedyMesher.MeshChunk(g, cx, cz, buffers, RInk.Rgb, RInk.Glows); } finally { PlazaRestore(); }
            AppendCutFloors(g, cx, cz, buffers);   // slice F2: a ground cut's bottom, in the street ink's own submesh (DistrictView.Ground.cs)
            if (!columns.TryGetValue(key, out var col))
            {
                if (buffers.Quads == 0) return;
                var go = new GameObject($"column {cx},{cz}");
                go.transform.SetParent(transform, false);
                var mesh = new Mesh { name = go.name, indexFormat = IndexFormat.UInt32 };
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var cmr = go.AddComponent<MeshRenderer>(); cmr.shadowCastingMode = ShadowCastingMode.On;
                cmr.renderingLayerMask |= Feel.HlLook.SpillLayer;   // neon spill lights colour the walls (Cyberpunk lighting round 1)
                col = (go, mesh); columns[key] = col;
            }
            Triangles -= col.mesh.vertexCount / 2;
            col.go.GetComponent<MeshRenderer>().sharedMaterials = Upload(col.mesh, buffers, BandAt(cx * VoxelGrid.Chunk + VoxelGrid.Chunk / 2));
            if (Override != null) { var mats = col.go.GetComponent<MeshRenderer>().sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = Override; col.go.GetComponent<MeshRenderer>().sharedMaterials = mats; }
            Triangles += col.mesh.vertexCount / 2;
        }

        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        static readonly List<Color32> c = new List<Color32>();
        static readonly List<Vector2> uv = new List<Vector2>();
        readonly SortedDictionary<int, List<int>> groups = new SortedDictionary<int, List<int>>();

        Material[] Upload(Mesh m, MeshBuffers b, Dressing.Band band)
        {
            var set = inkMats[(int)band];
            m.Clear();
            v.Clear(); n.Clear(); c.Clear(); uv.Clear();
            for (int i = 0; i < b.Vertices; i++)
            {
                v.Add(new Vector3(b.Pos[i * 3], b.Pos[i * 3 + 1], b.Pos[i * 3 + 2]));
                n.Add(new Vector3(b.Nrm[i * 3], b.Nrm[i * 3 + 1], b.Nrm[i * 3 + 2]));
                uint k = b.Col[i];
                c.Add(new Color32((byte)(k >> 24), (byte)(k >> 16), (byte)(k >> 8), (byte)k));
                uv.Add(new Vector2(b.Uv[i * 2], b.Uv[i * 2 + 1]));
            }
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv);
            foreach (var l in groups.Values) l.Clear();
            for (int q = 0; q < b.Idx.Count; q += 6)
            {
                colourIndex.TryGetValue(b.Col[b.Idx[q]], out int ci);
                if (!groups.TryGetValue(ci, out var list)) groups[ci] = list = new List<int>();
                for (int k = 0; k < 6; k++) list.Add(b.Idx[q + k]);
            }
            int used = 0; foreach (var l in groups.Values) if (l.Count > 0) used++;
            m.subMeshCount = Mathf.Max(1, used);
            var mats = new Material[Mathf.Max(1, used)]; int sm = 0;
            foreach (var gk in groups)
            {
                if (gk.Value.Count == 0) continue;
                m.SetTriangles(gk.Value, sm, false);
                mats[sm++] = set[Mathf.Clamp(gk.Key, 1, set.Length - 1)];
            }
            if (used == 0) mats[0] = set[1];
            m.RecalculateBounds();
            return mats;
        }

        // ---- events from the sim

        public void OnEvent(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.ChunkFall: PlazaChunkGone(e.A); KitChunkGone(e.A); SpawnPiece(e.A); break;
                case HlEv.ChunkLanded: if (pieces.TryGetValue(e.A, out var p)) { if (p) Destroy(p.gameObject); pieces.Remove(e.A); } DropCracks(e.A); break;
                case HlEv.ChunkBroken: PlazaChunkGone(e.A); KitChunkGone(e.A); DropCracks(e.A); break;
                case HlEv.ChunkDamaged: Crack(e.A); break;
            }
        }

        void SpawnPiece(int id)
        {
            var ch = district.Chunks[id];
            if (ch.PieceX == null || ch.PieceX.Length == 0) return;
            int x0 = ch.MinX, y0 = ch.MinY, z0 = ch.MinZ;
            var tmp = new VoxelGrid(ch.MaxX - x0 + 1, ch.MaxY - y0 + 2, ch.MaxZ - z0 + 1, 1);
            for (int k = 0; k < ch.PieceX.Length; k++) tmp.Set(ch.PieceX[k] - x0, ch.PieceY[k] - y0 + 1, ch.PieceZ[k] - z0, ch.PieceC[k]);
            var root = new GameObject($"falling {id}").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(x0, y0 - 1, z0);
            for (int cz = 0; cz < tmp.ChunksZ; cz++)
                for (int cx = 0; cx < tmp.ChunksX; cx++)
                {
                    GreedyMesher.MeshChunk(tmp, cx, cz, buffers, RInk.Rgb, RInk.Glows);
                    if (buffers.Quads == 0) continue;
                    var go = new GameObject("part");
                    go.transform.SetParent(root, false);
                    var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.renderingLayerMask |= Feel.HlLook.SpillLayer;
                    mr.sharedMaterials = Upload(mesh, buffers, BandAt(x0 + cx * VoxelGrid.Chunk + VoxelGrid.Chunk / 2));
                }
            pieces[id] = root;
            DropCracks(id);
        }

        // Ink cracks: thin dark strokes on a damaged chunk's faces, one more per sixth of its health lost.
        void Crack(int id)
        {
            var ch = district.Chunks[id];
            if (ch.State != ChunkState.Standing) return;
            int want = ch.Stage * 2;   // the sim's damage stages: two groups of strokes at 66% health, four at 33%
            cracks.TryGetValue(id, out var cr);
            if (want <= cr.shown) return;
            if (cr.root == null) { cr.root = new GameObject($"cracks {id}").transform; cr.root.SetParent(transform, false); }
            var rnd = new System.Random(id * 31 + cr.shown);
            Vector3 min = new Vector3(ch.MinX, ch.MinY, ch.MinZ), size = new Vector3(ch.MaxX - ch.MinX + 1, ch.MaxY - ch.MinY + 1, ch.MaxZ - ch.MinZ + 1);
            float lift = KitLift(id);   // a kit skin stands off the face: the cracks go on top of it (DistrictView.Kit.cs)
            for (int k = cr.shown; k < want; k++)
                for (int s = 0; s < 3; s++)
                {
                    int face = rnd.Next(4);
                    var p = min + new Vector3((float)rnd.NextDouble() * size.x, (float)rnd.NextDouble() * size.y, (float)rnd.NextDouble() * size.z);
                    if (face == 0) p.x = min.x - 0.02f - lift; else if (face == 1) p.x = min.x + size.x + 0.02f + lift; else if (face == 2) p.z = min.z - 0.02f - lift; else p.z = min.z + size.z + 0.02f + lift;
                    float len = Mathf.Min(4f, 1f + (float)rnd.NextDouble() * Mathf.Max(size.x, size.y) * 0.35f);
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(go.GetComponent<Collider>());
                    go.transform.SetParent(cr.root, false);
                    go.transform.position = p;
                    go.transform.rotation = Quaternion.Euler(0, face < 2 ? 90 : 0, (float)rnd.NextDouble() * 180f);
                    go.transform.localScale = new Vector3(len, 0.18f, 0.1f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = crackMat;
                }
            cr.shown = want; cracks[id] = cr;
        }

        void DropCracks(int id)
        {
            if (cracks.TryGetValue(id, out var cr)) { if (cr.root) Destroy(cr.root.gameObject); cracks.Remove(id); }
        }

        // The lens line (release pass 2026-11-18, playtester finding 3): a falling piece between the chase camera and the pilot's mech
        // hides until it falls clear, so a death under a collapse still shows the mech and what hit it. View only.
        public const float LensRadius = 1.5f;
        Vector3 lensCam, lensMech; bool lensOn;
        /// The camera and the mech it follows, this frame (HlRunner, before Render); on false nothing hides.
        public void SetLens(Vector3 cam, Vector3 mech, bool on) { lensCam = cam; lensMech = mech; lensOn = on; SetKitEye(cam); }

        /// True when the segment a..b passes within r of the box min..max (the box grown by r, then a slab test). No allocation.
        public static bool SegmentNearBox(Vector3 a, Vector3 b, Vector3 min, Vector3 max, float r)
        {
            min -= new Vector3(r, r, r); max += new Vector3(r, r, r);
            float t0 = 0f, t1 = 1f; var d = b - a;
            for (int i = 0; i < 3; i++)
            {
                float o = a[i], v = d[i], lo = min[i], hi = max[i];
                if (Mathf.Abs(v) < 1e-6f) { if (o < lo || o > hi) return false; continue; }
                float u0 = (lo - o) / v, u1 = (hi - o) / v; if (u0 > u1) { float t = u0; u0 = u1; u1 = t; }
                t0 = Mathf.Max(t0, u0); t1 = Mathf.Min(t1, u1);
                if (t0 > t1) return false;
            }
            return true;
        }

        // Falling pieces follow the sim's drop, smoothed between ticks; one on the lens line hides (SetLens).
        public void Render(float alpha)
        {
            if (district == null) return;
            foreach (var kv in pieces)
            {
                var ch = district.Chunks[kv.Key];
                if (!kv.Value) continue;
                bool falling = ch.State == ChunkState.Falling;
                float drop = falling ? ch.Drop + ch.DropV * FixedClock.Dt * alpha : ch.Drop;
                var at = new Vector3(ch.MinX, ch.MinY - 1 - drop, ch.MinZ);
                kv.Value.position = at;
                bool hide = lensOn && falling && SegmentNearBox(lensCam, lensMech, at, at + new Vector3(ch.MaxX - ch.MinX + 1, ch.MaxY - ch.MinY + 2, ch.MaxZ - ch.MinZ + 1), LensRadius);
                var go = kv.Value.gameObject; if (go.activeSelf == hide) go.SetActive(!hide);
            }
        }
    }
}
