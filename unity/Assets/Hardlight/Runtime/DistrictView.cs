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
    // Reads the sim only.
    public sealed class DistrictView : MonoBehaviour
    {
        District district;
        Material[] inkMats; Material crackMat;
        readonly Dictionary<uint, int> colourIndex = new Dictionary<uint, int>();
        readonly Dictionary<int, (GameObject go, Mesh mesh)> columns = new Dictionary<int, (GameObject, Mesh)>();
        readonly Dictionary<int, Transform> pieces = new Dictionary<int, Transform>();
        readonly Dictionary<int, (Transform root, int shown)> cracks = new Dictionary<int, (Transform, int)>();
        readonly MeshBuffers buffers = new MeshBuffers();
        public int Triangles { get; private set; }
        public int RemeshPerFrame = 6;
        public Material Override;                  // M3: when set, every column draws with it (the Netsight hologram)
        public void ApplyOverride() { foreach (var k in columns.Keys) ReMat(k); }
        void ReMat(int key)
        {
            var col = columns[key]; var mr = col.go.GetComponent<MeshRenderer>();
            if (Override == null) { var g = district.Grid; Remesh(key % g.ChunksX, key / g.ChunksX); return; }
            var mats = mr.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = Override; mr.sharedMaterials = mats;
        }

        public void Init(District d)
        {
            district = d;
            if (inkMats == null) BuildMaterials();
            foreach (var c in columns.Values) { Destroy(c.mesh); Destroy(c.go); }
            columns.Clear();
            foreach (var p in pieces.Values) if (p) Destroy(p.gameObject);
            pieces.Clear();
            foreach (var c in cracks.Values) if (c.root) Destroy(c.root.gameObject);
            cracks.Clear();
            var g = d.Grid; Triangles = 0;
            for (int cz = 0; cz < g.ChunksZ; cz++)
                for (int cx = 0; cx < g.ChunksX; cx++) Remesh(cx, cz);
            for (int i = 0; i < g.Dirty.Length; i++) g.Dirty[i] = false;
        }

        void BuildMaterials()
        {
            // juicer hook: the Hardlight ink shader (see-through stipple, grime) and the board palette (Runtime/Feel)
            var inkLit = Feel.HlPalette.Lit;
            inkMats = new Material[RInk.Rgb.Length];
            for (byte i = 1; i < RInk.Rgb.Length; i++)
            {
                uint k = RInk.Rgb[i];
                var col = Dressing.BoardPalette.District(i, new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f));
                var m = new Material(inkLit) { name = "hardlight ink " + i, enableInstancing = true };
                m.SetColor("_BaseColor", col);
                m.SetFloat("_Grime", 7f);
                if (RInk.Glows(i)) m.SetColor("_EmissionColor", col * Dressing.BoardPalette.Glow(i));
                m.SetColor("_NetColor", new Color(0.27f, 0.88f, 1f, 0f));
                inkMats[i] = m;
                colourIndex[(k << 8) | (RInk.Glows(i) ? 0u : 0xffu)] = i;
            }
            crackMat = new Material(inkLit) { name = "hardlight crack" };
            crackMat.SetColor("_BaseColor", new Color(0.09f, 0.08f, 0.14f));
        }

        void Update()
        {
            if (district == null) return;
            var g = district.Grid; int done = 0;
            for (int i = 0; i < g.Dirty.Length && done < RemeshPerFrame; i++)
            {
                if (!g.Dirty[i]) continue;
                g.Dirty[i] = false; done++;
                Remesh(i % g.ChunksX, i / g.ChunksX);
            }
        }

        void Remesh(int cx, int cz)
        {
            var g = district.Grid; int key = cz * g.ChunksX + cx;
            GreedyMesher.MeshChunk(g, cx, cz, buffers, RInk.Rgb, RInk.Glows);
            if (!columns.TryGetValue(key, out var col))
            {
                if (buffers.Quads == 0) return;
                var go = new GameObject($"column {cx},{cz}");
                go.transform.SetParent(transform, false);
                var mesh = new Mesh { name = go.name, indexFormat = IndexFormat.UInt32 };
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                col = (go, mesh); columns[key] = col;
            }
            Triangles -= col.mesh.vertexCount / 2;
            col.go.GetComponent<MeshRenderer>().sharedMaterials = Upload(col.mesh, buffers);
            if (Override != null) { var mats = col.go.GetComponent<MeshRenderer>().sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = Override; col.go.GetComponent<MeshRenderer>().sharedMaterials = mats; }
            Triangles += col.mesh.vertexCount / 2;
        }

        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        static readonly List<Color32> c = new List<Color32>();
        static readonly List<Vector2> uv = new List<Vector2>();
        readonly SortedDictionary<int, List<int>> groups = new SortedDictionary<int, List<int>>();

        Material[] Upload(Mesh m, MeshBuffers b)
        {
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
                mats[sm++] = inkMats[Mathf.Clamp(gk.Key, 1, inkMats.Length - 1)];
            }
            if (used == 0) mats[0] = inkMats[1];
            m.RecalculateBounds();
            return mats;
        }

        // ---- events from the sim

        public void OnEvent(in HlEvent e)
        {
            switch (e.Type)
            {
                case HlEv.ChunkFall: SpawnPiece(e.A); break;
                case HlEv.ChunkLanded: if (pieces.TryGetValue(e.A, out var p)) { if (p) Destroy(p.gameObject); pieces.Remove(e.A); } DropCracks(e.A); break;
                case HlEv.ChunkBroken: DropCracks(e.A); break;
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
                    mr.sharedMaterials = Upload(mesh, buffers);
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
            for (int k = cr.shown; k < want; k++)
                for (int s = 0; s < 3; s++)
                {
                    int face = rnd.Next(4);
                    var p = min + new Vector3((float)rnd.NextDouble() * size.x, (float)rnd.NextDouble() * size.y, (float)rnd.NextDouble() * size.z);
                    if (face == 0) p.x = min.x - 0.02f; else if (face == 1) p.x = min.x + size.x + 0.02f; else if (face == 2) p.z = min.z - 0.02f; else p.z = min.z + size.z + 0.02f;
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

        // ---- the extraction point (GDD-D101): a beacon column seen from anywhere once ExtractOpen fires, the zone ring lit on the floor, and a
        // fill arc that runs round the ring with Raid.Charge. Plain look (Hardlight/PodBeacon, the pods' inked column, plus an emissive InkLit arc);
        // the point's own model is H's. HlFeel calls TickExtract each frame; it reads the raid only.

        public const float BeaconHeight = 260f, BeaconWidth = 3.2f, BeaconWiden = 0.014f;   // metres; widened with distance so it reads across the district
        public const float FillInner = 10.6f, FillOuter = 11.8f; public const int FillSegments = 192;
        Transform beacon, zoneRing; MeshRenderer fillArc; Mesh fillMesh; Material beaconMat, beaconGhost, ringMat, ringGhost, fillMat; Material[] beaconMats;
        int fillShown = -1; Raid extractRaid;
        readonly List<Vector3> fv = new List<Vector3>(), fn = new List<Vector3>(); readonly List<Color32> fc = new List<Color32>(); readonly List<int> ft = new List<int>();
        public bool BeaconShown => beacon != null && beacon.gameObject.activeSelf;
        public float FillShown => fillShown < 0 ? 0f : fillShown / (float)FillSegments;

        /// The beacon stands from the point lighting (ExtractOpen, phase Approach) to the end of the raid.
        public static bool BeaconOn(Raid r) => r != null && r.State == RaidState.Playing && r.Phase != ExtractPhase.Waves;

        /// The floor ring's fill: the charge while it runs, full at the prompt and in Overtime, empty before.
        public static float RingFill(Raid r) => r == null ? 0f : r.Phase == ExtractPhase.Charge ? Mathf.Clamp01(r.Charge) : r.Phase >= ExtractPhase.Choose ? 1f : 0f;

        /// The beacon's width at a distance from the camera: thicker far away so it stays a few pixels wide.
        public static float WidthAt(float metres) => BeaconWidth + Mathf.Max(0f, metres) * BeaconWiden;

        /// Crew colours only (never State red): cyan while it waits and charges, white-hot cyan once it is ready.
        public static readonly Color ReadyColour = Color.Lerp(Hardlight.InkKit.Ink.Cyan, Color.white, 0.55f);
        public static Color BeaconColour(Raid r) => r != null && r.Phase >= ExtractPhase.Choose ? ReadyColour : Hardlight.InkKit.Ink.Cyan;

        public void TickExtract(Raid r, Camera cam, float t)
        {
            bool on = BeaconOn(r);
            if (!on) { if (beacon != null && beacon.gameObject.activeSelf) { beacon.gameObject.SetActive(false); zoneRing.gameObject.SetActive(false); fillArc.gameObject.SetActive(false); } fillShown = -1; extractRaid = r; return; }
            if (beacon == null) BuildExtract();
            if (!ReferenceEquals(r, extractRaid)) { extractRaid = r; fillShown = -1; }
            if (!beacon.gameObject.activeSelf) { beacon.gameObject.SetActive(true); zoneRing.gameObject.SetActive(true); fillArc.gameObject.SetActive(true); }
            var p = new Vector3(r.ExtractX, r.ExtractY, r.ExtractZ);
            float dist = cam != null ? Vector3.Distance(cam.transform.position, p) : 0f;
            float w = WidthAt(dist);
            beaconMat.SetFloat("_Base", p.y); beaconGhost.SetFloat("_Base", p.y);
            beacon.position = p + Vector3.up * (BeaconHeight * 0.5f); beacon.localScale = new Vector3(w, BeaconHeight * 0.5f, w);
            zoneRing.position = p + Vector3.up * 0.12f; zoneRing.localScale = Vector3.one * (2f * HlTune.ZoneRadius / 0.99f);
            fillArc.transform.position = p + Vector3.up * 0.08f;
            bool calm = Feel.FeelSettings.Reduced;
            bool paused = r.Phase == ExtractPhase.Charge && r.InsideCount() == 0;
            // a slow breath (0.6 Hz, never a strobe); still in reduced effects; dim while the charge is paused
            float pulse = calm ? 0.8f : 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * 0.6f);
            if (paused) pulse *= 0.5f;
            var col = BeaconColour(r);
            foreach (var m in beaconMats) { m.SetColor("_Colour", col); m.SetFloat("_Pulse", pulse); }
            fillMat.SetColor("_BaseColor", paused ? Color.Lerp(col, Color.grey, 0.6f) : col);
            fillMat.SetColor("_EmissionColor", (paused ? Color.grey : col) * (paused ? 0.6f : 2.2f));
            int want = Mathf.RoundToInt(RingFill(r) * FillSegments);
            if (want != fillShown) { fillShown = want; BuildFill(want); }
        }

        void BuildExtract()
        {
            var sh = Feel.HlPalette.PodBeacon;
            beaconMat = BeaconMat(sh, "extract column", false, false); beaconGhost = BeaconMat(sh, "extract column ghost", false, true);
            ringMat = BeaconMat(sh, "extract ring", true, false); ringGhost = BeaconMat(sh, "extract ring ghost", true, true);
            beaconMats = new[] { beaconMat, beaconGhost, ringMat, ringGhost };
            beaconMat.SetFloat("_Height", BeaconHeight); beaconGhost.SetFloat("_Height", BeaconHeight);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder); var cyl = c.GetComponent<MeshFilter>().sharedMesh; Gone(c);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); var quad = q.GetComponent<MeshFilter>().sharedMesh; Gone(q);
            beacon = Part("extract beacon", cyl, beaconMat, beaconGhost); zoneRing = Part("extract ring", quad, ringMat, ringGhost);
            zoneRing.rotation = Quaternion.Euler(90, 0, 0);
            fillMat = new Material(Feel.HlPalette.Lit) { name = "extract fill" }; fillMat.SetFloat("_Grime", 0f); fillMat.EnableKeyword("_EMISSION");
            fillMesh = new Mesh { name = "extract fill" };
            var go = new GameObject("extract fill", typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = fillMesh;
            fillArc = go.GetComponent<MeshRenderer>(); fillArc.sharedMaterial = fillMat; fillArc.shadowCastingMode = ShadowCastingMode.Off; fillArc.receiveShadows = false;
        }

        static void Gone(Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }   // EditMode tests build the beacon too

        // the pods' recipe (HlPodFx): an opaque cutout column that writes depth, a blended floor ring, and a ghost of each (ZTest Greater) seen through buildings
        static Material BeaconMat(Shader sh, string name, bool ring, bool ghost)
        {
            var m = new Material(sh) { name = name };
            m.SetFloat("_Ring", ring ? 1f : 0f); m.SetFloat("_Ghost", ghost ? 1f : 0f);
            bool opaque = !ring && !ghost;
            m.SetFloat("_Cutout", opaque ? 1f : 0f); m.SetFloat("_ZTest", ghost ? 5f : 4f); m.SetFloat("_ZWrite", opaque ? 1f : 0f);
            m.SetFloat("_Src", opaque ? 1f : 5f); m.SetFloat("_Dst", opaque ? 0f : 10f);
            m.renderQueue = opaque ? 2460 : ghost ? 3051 : 3050;
            return m;
        }

        Transform Part(string name, Mesh mesh, Material near, Material ghost)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterials = new[] { near, ghost };
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            return go.transform;
        }

        // The arc from north, clockwise, over `segs` of FillSegments; rebuilt only when the shown step changes (reused lists, no garbage).
        void BuildFill(int segs)
        {
            fillMesh.Clear(); fv.Clear(); fn.Clear(); fc.Clear(); ft.Clear();
            if (segs <= 0) return;
            for (int i = 0; i <= segs; i++)
            {
                float a = i / (float)FillSegments * 2f * Mathf.PI, sx = Mathf.Sin(a), cz = Mathf.Cos(a);
                fv.Add(new Vector3(sx * FillInner, 0, cz * FillInner)); fv.Add(new Vector3(sx * FillOuter, 0, cz * FillOuter));
                fn.Add(Vector3.up); fn.Add(Vector3.up); fc.Add(new Color32(255, 255, 255, 255)); fc.Add(new Color32(255, 255, 255, 255));
                if (i == 0) continue;
                int b = (i - 1) * 2;
                ft.Add(b); ft.Add(b + 1); ft.Add(b + 2); ft.Add(b + 1); ft.Add(b + 3); ft.Add(b + 2);
            }
            fillMesh.SetVertices(fv); fillMesh.SetNormals(fn); fillMesh.SetColors(fc); fillMesh.SetTriangles(ft, 0); fillMesh.RecalculateBounds();
        }

        // Falling pieces follow the sim's drop, smoothed between ticks.
        public void Render(float alpha)
        {
            if (district == null) return;
            foreach (var kv in pieces)
            {
                var ch = district.Chunks[kv.Key];
                if (!kv.Value) continue;
                float drop = ch.State == ChunkState.Falling ? ch.Drop + ch.DropV * FixedClock.Dt * alpha : ch.Drop;
                kv.Value.position = new Vector3(ch.MinX, ch.MinY - 1 - drop, ch.MinZ);
            }
        }
    }
}
