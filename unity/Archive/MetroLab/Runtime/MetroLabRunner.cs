using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Metr0niks.MetroLab.GenBase;
using Metr0niks.MetroLab.Rendering;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace Metr0niks.MetroLab
{
    // Metro Lab: the whole generated megacity from a seed. The plan (MetroPlan) is built once; vm 2 voxel chunks
    // stream around the camera (a worker Task generates and meshes, at most two uploads a frame), and a skyline of
    // plain boxes from the plan stands in for every chunk that is not loaded, so the city runs to the edge.
    //
    // Look: Metro Lab's own ink stack (one material per Ink colour, MetroInkLook for the outline pass, InkVolume on a
    // global Volume) at night: indigo sky and haze, neon accents. Controls: see MetroCamera; K skyline on/off, Tab hide
    // the panel. Slice 2: this is the city level (CityLevel makes it under the level root); the host owns 1 to 5, M, [ ], R and P.
    public sealed class MetroLabRunner : MonoBehaviour
    {
        public int Seed = 4;
        public MetroSettings Settings = MetroSettings.Default();   // plan knobs (MetroControlsPanel edits them, F3)
        public bool ShowSkyline = true, ShowChunks = true, ShowMetro;   // view knobs: redraw only
        public bool OverlayNetworks, OverlayZones, OverlayLabels, OverlayGraph;
        public float LoadRadius = 320, UnloadRadius = 384;
        public VolumeProfile InkVolume;   // Rendering/InkVolume.asset
        public Camera Cam;                // Slice 2: set by CityLevel before Start; empty = Camera.main (the scene run on its own)
        public Light Sun;                 // likewise; empty = any directional light, or a new Moon
        public System.Func<MetroPlan> PlanSource;   // a hand-laid plan (Showcase Street); empty = the generator on Settings and Seed
        public bool NoPanel;              // no F3 controls and no status box (the level draws its own)

        public MetroPlan Plan { get; private set; }
        public double PlanMs, RegenMs;   // the plan alone; the plan plus the 512 m skyline tiles
        public int LiveChunks => live.Count;
        public float Fps => fpsAvg;
        public int Triangles;
        public double ChunkMedianMs, ChunkMaxMs;

        public static readonly Color Haze = new Color(.2f, .2f, .36f);

        Camera cam; MetroCamera fly; Light sun;
        Material[] inkMats; MetroInkLook ink; Volume inkVol;
        Transform root, skyRoot;
        readonly Dictionary<int, (GameObject go, Mesh mesh, int tris)> live = new Dictionary<int, (GameObject, Mesh, int)>();
        MeshRenderer[] sky = new MeshRenderer[0];
        int chunks, chunksZ;   // chunks along x and z of the current plan
        readonly HashSet<int> pending = new HashSet<int>(), failed = new HashSet<int>();
        readonly ConcurrentQueue<MeshData> done = new ConcurrentQueue<MeshData>();
        readonly List<double> chunkMs = new List<double>();
        // One worker for every runner: MetroMesh.Build (GreedyMesher) shares static scratch arrays, so two meshers must never overlap.
        // A runner made right after another was destroyed (a swap) waits for the old one's last chunk here.
        static Task worker;
        public static bool WorkerBusy => worker != null && !worker.IsCompleted;
        readonly HashSet<Mesh> owned = new HashSet<Mesh>();   // every runtime mesh this runner created (Spawn)
        void Free(Mesh m) { if (m == null) return; owned.Remove(m); Destroy(m); }
        static GUIStyle hint;
        int generation; bool hidePanel; MetroControlsPanel panel;
        float fpsAvg = 60;

        void Start()
        {
            cam = Cam != null ? Cam : Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.nearClipPlane = .5f; cam.farClipPlane = 4000; cam.fieldOfView = 50;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            fly = cam.GetComponent<MetroCamera>(); if (fly == null) fly = cam.gameObject.AddComponent<MetroCamera>();
            sun = Sun != null ? Sun : FindAnyObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional) { sun = new GameObject("Moon").AddComponent<Light>(); sun.type = LightType.Directional; }
            if (GetComponent<MetroStreetLights>() == null) gameObject.AddComponent<MetroStreetLights>();
            if (!NoPanel) { panel = GetComponent<MetroControlsPanel>(); if (panel == null) panel = gameObject.AddComponent<MetroControlsPanel>(); }
            if (GetComponent<MetroOverlays>() == null) gameObject.AddComponent<MetroOverlays>();
            MetroLabFeedback.Ensure(gameObject, this);   // F2: the shared feedback modal
            SetupLook();
            root = new GameObject("chunks").transform; root.SetParent(transform, false);   // under the runner, so a level swap is one destroy
            skyRoot = new GameObject("skyline").transform; skyRoot.SetParent(transform, false);
            Regenerate();
            Shot(0);
        }

        // Metro Lab's ink setup (pass 2): MetroLab/InkLit per Ink colour, MetroInkLook for the Sobel outline, haze and
        // paper (script-enqueued, the shared renderer asset is untouched), InkVolume for bloom on the neon only.
        void SetupLook()
        {
            var inkLit = Shader.Find("MetroLab/InkLit");
            inkMats = new Material[MetroInk.Rgb.Length];
            var fallback = Shader.Find("Universal Render Pipeline/Lit");
            for (byte i = 1; i < MetroInk.Rgb.Length; i++)
            {
                uint k = MetroInk.Rgb[i];
                var col = new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);
                var m = new Material(inkLit != null ? inkLit : fallback) { name = "metro ink " + i };
                bool neon = i == Ink.NeonPink || i == Ink.NeonCyan || i == Ink.Holo || i == MetroInk.CorpAccent;   // the only saturated light
                bool window = i == Ink.Glass || i == Ink.WinWarm || i == Ink.WinCyan;
                if (window) { m.SetFloat("_WindowMode", i == Ink.Glass ? 1 : i == Ink.WinWarm ? 2 : 3); m.SetColor("_BaseColor", col); }   // the shader draws panes, frames and the lit subset
                else if (MetroInk.Glows(i))
                {
                    m.SetColor("_BaseColor", col * (neon ? .6f : .5f));
                    m.SetColor("_EmissionColor", col * (neon ? 1.3f : 1.1f)); m.EnableKeyword("_EMISSION");   // neon just over 1: blooms, keeps its hue
                }
                else m.SetColor("_BaseColor", Wash(col));
                inkMats[i] = m;
            }
            if (inkLit == null) Debug.LogWarning("Metro Lab: MetroLab/InkLit not found, using URP Lit");
            ink = gameObject.GetComponent<MetroInkLook>(); if (ink == null) ink = gameObject.AddComponent<MetroInkLook>();
            ink.injectPass = true;
            if (InkVolume != null)
            {
                inkVol = new GameObject("ink volume").AddComponent<Volume>(); inkVol.transform.SetParent(transform, false);
                inkVol.isGlobal = true; inkVol.sharedProfile = InkVolume;
            }
            sun.color = new Color(.7f, .74f, 1f); sun.intensity = .8f; sun.shadows = LightShadows.None;   // city-scale walls: a shadow cut-off ring at the shadow distance reads worse than none
            sun.transform.rotation = Quaternion.Euler(38, 215, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.36f, .36f, .52f);
            RenderSettings.fog = false;   // the indigo haze is drawn by the ink pass from depth and height
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Haze;
        }

        // Watercolour grade for the facade colours: pulled toward the canon's muted indigo, slate and lilac.
        static Color Wash(Color c)
        {
            float lum = c.r * .3f + c.g * .59f + c.b * .11f;
            var grey = new Color(lum * .92f, lum * .92f, lum * 1.08f);
            return Color.Lerp(c, grey, .5f) * .9f;
        }

        public Material Material(int colour) => inkMats[colour];

        public void Regenerate()
        {
            generation++;
            foreach (var c in live.Values) { Free(c.mesh); Destroy(c.go); }
            live.Clear(); pending.Clear(); chunkMs.Clear(); failed.Clear();
            while (done.TryDequeue(out _)) { }
            var sw = Stopwatch.StartNew();
            Settings.Seed = Seed;
            Plan = PlanSource != null ? PlanSource() : MetroPlan.Generate(Settings);
            PlanMs = sw.Elapsed.TotalMilliseconds;
            chunks = Plan.ChunksX; chunksZ = Plan.ChunksZ;
            BuildSkyline();
            var kit = GetComponent<MetroKitLayer>();   // Showcase Street only: the canon sign, poster and trim cards (the generated city has none)
            if (Plan.Gallery != null) { if (kit == null) kit = gameObject.AddComponent<MetroKitLayer>(); kit.Build(Plan); }
            else if (kit != null) kit.Clear();
            RegenMs = sw.Elapsed.TotalMilliseconds;
            Debug.Log($"Metro Lab: {Plan.Settings} plan {PlanMs:0.0} ms, with the far skyline {RegenMs:0.0} ms, {Plan.Lots.Count - 1} lots, hash {Plan.PlanHash():x16}");
            if (ink != null) ink.hazePerMetre = Mathf.Max(Plan.SizeX, Plan.SizeZ) > 3000 ? 1f / 3200f : 1f / 2400f;   // indigo haze thickens with distance (thinner per metre in a bigger city)
        }

        // The skyline: one merged mesh per 512 m tile (no window lights) far away; near the camera, per-chunk
        // skylines with lights, built lazily, stand in for chunks that are not live. Keeps a Manhattan city in budget.
        public const int Tile = 512; public float NearSky = 1100;
        public float SkyBudgetMs = 3;   // main-thread milliseconds a frame may spend building chunk skylines
        public int SkyChunksBuilt;
        MeshRenderer[] tiles = new MeshRenderer[0]; int tilesX, tilesZ; int[] tileTri = new int[0], skyTri = new int[0];
        public int SkyTriangles;

        void BuildSkyline()
        {
            foreach (Transform t in skyRoot) { var mf = t.GetComponent<MeshFilter>(); if (mf) Free(mf.sharedMesh); Destroy(t.gameObject); }
            sky = new MeshRenderer[chunks * chunksZ];
            tilesX = (Plan.SizeX + Tile - 1) / Tile; tilesZ = (Plan.SizeZ + Tile - 1) / Tile;
            tiles = new MeshRenderer[tilesX * tilesZ]; tileTri = new int[tilesX * tilesZ]; skyTri = new int[chunks * chunksZ];
            for (int tz = 0; tz < tilesZ; tz++)
                for (int tx = 0; tx < tilesX; tx++)
                {
                    var d = MetroMesh.Skyline(Plan, tx * Tile, tz * Tile, Tile, Tile, false);
                    var go = Spawn($"sky tile {tx},{tz}", skyRoot, d, Vector3.zero, out _);
                    var r = go.GetComponent<MeshRenderer>();
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    tiles[tz * tilesX + tx] = r; tileTri[tz * tilesX + tx] = d.Triangles;
                }
        }

        MeshRenderer SkyChunk(int k)
        {
            if (sky[k]) return sky[k];
            int cx = k % chunks, cz = k / chunks;
            var sd = MetroMesh.Skyline(Plan, cx, cz); skyTri[k] = sd.Triangles;
            var go = Spawn($"sky {cx},{cz}", skyRoot, sd, Vector3.zero, out _);
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            return sky[k] = r;
        }

        void Skyline(Vector3 cp)
        {
            var budget = Stopwatch.StartNew(); SkyTriangles = 0; SkyChunksBuilt = 0;
            for (int tz = 0; tz < tilesZ; tz++)
                for (int tx = 0; tx < tilesX; tx++)
                {
                    float dx = (tx + .5f) * Tile - cp.x, dz = (tz + .5f) * Tile - cp.z;
                    bool near = dx * dx + dz * dz < NearSky * NearSky, far = dx * dx + dz * dz > (NearSky + Tile) * (NearSky + Tile);
                    var tr = tiles[tz * tilesX + tx];
                    bool ready = true;   // every chunk of the tile has its own skyline or is live: only then may the tile turn off
                    for (int cz = tz * Tile / MetroPlan.ChunkM; cz < System.Math.Min(chunksZ, (tz + 1) * Tile / MetroPlan.ChunkM); cz++)
                        for (int cx = tx * Tile / MetroPlan.ChunkM; cx < System.Math.Min(chunks, (tx + 1) * Tile / MetroPlan.ChunkM); cx++)
                        {
                            int k = cz * chunks + cx;
                            bool on = near && ShowSkyline && !(ShowChunks && live.ContainsKey(k));
                            if (on && !sky[k] && budget.Elapsed.TotalMilliseconds < SkyBudgetMs) { SkyChunk(k); SkyChunksBuilt++; }
                            if (near && !sky[k] && !(ShowChunks && live.ContainsKey(k))) ready = false;
                            if (sky[k] && sky[k].enabled != on) sky[k].enabled = on;
                            if (sky[k] && on) SkyTriangles += skyTri[k];
                            if (sky[k] && far) { var mf = sky[k].GetComponent<MeshFilter>(); Free(mf.sharedMesh); Destroy(sky[k].gameObject); sky[k] = null; }   // out of range: free it
                        }
                    bool tileOn = ShowSkyline && (!near || !ready);
                    if (tr.enabled != tileOn) tr.enabled = tileOn;
                    if (tileOn) SkyTriangles += tileTri[tz * tilesX + tx];
                }
        }

        GameObject Spawn(string name, Transform parent, MeshData d, Vector3 pos, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            mesh = new Mesh { name = name }; owned.Add(mesh);
            d.Upload(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mats = new Material[d.Colours.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = inkMats[d.Colours[i]];
            mr.sharedMaterials = mats;
            return go;
        }

        // The host (MetroLevelHost) owns the keys 1 to 5, M, [ ] and R in every level; the city answers through these.
        public bool SeedLocked => panel != null && panel.SeedLocked;
        public void StepSeed(int d) { if (SeedLocked) return; Seed += d; Regenerate(); }
        public void Reroll() { if (SeedLocked) return; Seed = Random.Range(1, 100000); Regenerate(); }

        public void Shot(int i)
        {
            if (Plan == null) return;
            var p = Plan; var av = p.Avenue; var pz = p.Plaza; var ic = p.Interchange;
            float S = p.SizeX, SZ = p.SizeZ;
            switch (i)
            {
                case 1: fly.LookFrom(new Vector3(av.FarX + av.Dir * 30, 22, av.CentreZ - 30), new Vector3(av.NearX, 70, av.CentreZ)); break;
                case 2: fly.LookFrom(new Vector3(pz.CX - av.Dir * 104, 34, pz.CZ - 84), new Vector3(pz.CX + av.Dir * 40, 22, pz.CZ + 30)); break;
                case 3:
                    float sx = ic.X0 - 70 < 0 ? ic.X1 + 70 : ic.X0 - 70;
                    fly.LookFrom(new Vector3(sx, 150, ic.Z0 - 60), new Vector3(ic.XM, 40, (ic.ZB + ic.ZT) / 2f)); break;
                case 4:   // street level beside the insertion crossing, looking along the street (the 8 m proxy stands ahead)
                    fly.LookFrom(new Vector3(p.InsertX - 110, 11, p.InsertZ), new Vector3(p.InsertX + 60, 12, p.InsertZ)); break;
                default: fly.LookFrom(new Vector3(S / 2, 760, -420), new Vector3(S / 2, 0, S * .55f)); break;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && GUIUtility.keyboardControl == 0)   // not while typing in the controls panel
            {
                if (kb.tabKey.wasPressedThisFrame) hidePanel = !hidePanel;
                if (kb.kKey.wasPressedThisFrame) ShowSkyline = !ShowSkyline;
            }
            fpsAvg = Mathf.Lerp(fpsAvg, 1 / Mathf.Max(1e-4f, Time.unscaledDeltaTime), .05f);
            Stream();
        }

        void Stream()
        {
            var cp = cam.transform.position;
            // upload finished chunks, at most two a frame
            for (int n = 0; n < 2 && done.TryDequeue(out var d); n++)
            {
                if (d.Gen != generation) continue;   // made for an older seed
                int key = d.CZ * chunks + d.CX;
                pending.Remove(key);
                if (d.Failed) { failed.Add(key); continue; }   // logged once by the worker; not retried until Regenerate
                if (live.ContainsKey(key) || Dist(d.CX, d.CZ, cp) > UnloadRadius) continue;
                chunkMs.Add(d.Ms);
                var go = Spawn($"chunk {d.CX},{d.CZ}", root, d, new Vector3(d.CX * MetroPlan.ChunkM, -2, d.CZ * MetroPlan.ChunkM), out var mesh);
                go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                live[key] = (go, mesh, d.Triangles);
            }
            // unload far chunks
            List<int> drop = null;
            foreach (var kv in live)
                if (Dist(kv.Key % chunks, kv.Key / chunks, cp) > UnloadRadius) (drop ??= new List<int>()).Add(kv.Key);
            if (drop != null) foreach (int k in drop) { Free(live[k].mesh); Destroy(live[k].go); live.Remove(k); }
            // skyline stands in wherever a chunk is not live
            Triangles = 0;
            Skyline(cp);
            foreach (var c in live.Values) { Triangles += c.tris; if (c.go.activeSelf != ShowChunks) c.go.SetActive(ShowChunks); }
            // queue the nearest missing chunks to the worker
            if (worker == null || worker.IsCompleted)
            {
                var want = new List<(float d, int cx, int cz)>();
                for (int cz = 0; cz < chunksZ; cz++)
                    for (int cx = 0; cx < chunks; cx++)
                    {
                        int key = cz * chunks + cx; float dd = Dist(cx, cz, cp);
                        if (dd <= LoadRadius && !live.ContainsKey(key) && !pending.Contains(key) && !failed.Contains(key)) want.Add((dd, cx, cz));
                    }
                if (want.Count == 0) { UpdateStats(); return; }
                want.Sort((a, b) => a.d.CompareTo(b.d));
                var batch = new List<(int, int)>();
                for (int k = 0; k < want.Count && k < 6; k++) { batch.Add((want[k].cx, want[k].cz)); pending.Add(want[k].cz * chunks + want[k].cx); }
                var plan = Plan; int gen = generation;
                worker = Task.Run(() =>
                {
                    var buf = new MeshBuffers();
                    foreach (var (cx, cz) in batch)
                    {
                        if (gen != generation) return;
                        try
                        {
                            var sw = Stopwatch.StartNew();
                            var g = MetroChunks.Chunk(plan, cx, cz, 2);
                            double genMs = sw.Elapsed.TotalMilliseconds;
                            var d = MetroMesh.Build(g, buf);
                            d.CX = cx; d.CZ = cz; d.Ms = genMs; d.Gen = gen;
                            done.Enqueue(d);
                        }
                        catch (System.Exception e)
                        {
                            Debug.LogException(e);
                            done.Enqueue(new MeshData { CX = cx, CZ = cz, Gen = gen, Failed = true });
                        }
                    }
                });
            }
            UpdateStats();
        }

        void UpdateStats()
        {
            if (chunkMs.Count == 0) return;
            var s = new List<double>(chunkMs); s.Sort();
            ChunkMedianMs = s[s.Count / 2]; ChunkMaxMs = s[s.Count - 1];
        }

        static float Dist(int cx, int cz, Vector3 p)
        {
            float x = (cx + .5f) * MetroPlan.ChunkM - p.x, z = (cz + .5f) * MetroPlan.ChunkM - p.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        void OnGUI()
        {
            if (Plan == null || hidePanel || NoPanel) return;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Max(1, Screen.height / 900f));
            GUILayout.BeginArea(new Rect(10, 10, 380, 150), GUI.skin.box);
            GUILayout.Label($"Metro Lab  seed {Seed}  {Plan.SizeX} x {Plan.SizeZ} m   {fpsAvg:0} fps");
            GUILayout.Label($"plan {PlanMs:0} ms   chunk {ChunkMedianMs:0.0} ms median, {ChunkMaxMs:0.0} max");
            GUILayout.Label($"{live.Count} live chunks ({pending.Count} queued)   {Triangles:N0} chunk triangles");
            GUILayout.Label("WASD fly, right-drag look, Q/E down/up, Shift x4, scroll speed. 1 overview, 2 avenue, 3 plaza, 4 interchange, 5 street. [ ] seed, R random, M drop 6.5 m marker (Shift+M hide), P levels, K skyline, F3 controls, F2 feedback, Tab hide",
                hint ?? (hint = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 }));
            GUILayout.EndArea();
        }

        // Destroying the GameObjects frees no runtime assets: free this runner's meshes and materials with it.
        void OnDestroy()
        {
            generation++;
            foreach (var m in owned) if (m != null) Destroy(m);   // the meshes this runner made, and only those
            owned.Clear(); live.Clear();
            if (inkMats != null) foreach (var m in inkMats) if (m != null) Destroy(m);
        }
    }
}
