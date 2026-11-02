using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Metr0niks.CityLab;
using Metr0niks.RaidLab;
using InkPoc.Render;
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
    // Look: Raid Lab's ink stack (InkPoc/InkLit per Ink colour, InkLook for the outline pass, InkVolume on a
    // global Volume) at night: indigo sky and haze, neon accents. Controls: see MetroCamera; [ ] seed, R random,
    // M the 8 m scale marker, K skyline on/off, Tab hide the panel.
    public sealed class MetroLabRunner : MonoBehaviour
    {
        public int Seed = 4;
        public MetroSettings Settings = MetroSettings.Default();   // plan knobs (MetroControlsPanel edits them, F2)
        public bool ShowSkyline = true, ShowChunks = true, ShowMetro;   // view knobs: redraw only
        public bool OverlayNetworks, OverlayZones, OverlayLabels, OverlayGraph;
        public float LoadRadius = 320, UnloadRadius = 384;
        public VolumeProfile InkVolume;   // InkPoc/InkRender/InkVolume.asset

        public MetroPlan Plan { get; private set; }
        public double PlanMs, RegenMs;   // the plan alone; the plan plus the 512 m skyline tiles
        public int LiveChunks => live.Count;
        public float Fps => fpsAvg;
        public int Triangles;
        public double ChunkMedianMs, ChunkMaxMs;

        public static readonly Color Haze = new Color(.2f, .2f, .36f);

        Camera cam; MetroCamera fly; Light sun;
        Material[] inkMats; InkLook ink; Volume inkVol;
        Transform root, skyRoot; GameObject marker;
        readonly Dictionary<int, (GameObject go, Mesh mesh, int tris)> live = new Dictionary<int, (GameObject, Mesh, int)>();
        MeshRenderer[] sky = new MeshRenderer[0];
        int chunks, chunksZ;   // chunks along x and z of the current plan
        readonly HashSet<int> pending = new HashSet<int>(), failed = new HashSet<int>();
        readonly ConcurrentQueue<MeshData> done = new ConcurrentQueue<MeshData>();
        readonly List<double> chunkMs = new List<double>();
        Task worker; int generation; bool hidePanel; MetroControlsPanel panel;
        float fpsAvg = 60;

        void Start()
        {
            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.nearClipPlane = .5f; cam.farClipPlane = 4000; cam.fieldOfView = 50;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            fly = cam.GetComponent<MetroCamera>(); if (fly == null) fly = cam.gameObject.AddComponent<MetroCamera>();
            sun = FindAnyObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional) { sun = new GameObject("Moon").AddComponent<Light>(); sun.type = LightType.Directional; }
            if (GetComponent<MetroStreetLights>() == null) gameObject.AddComponent<MetroStreetLights>();
            panel = GetComponent<MetroControlsPanel>(); if (panel == null) panel = gameObject.AddComponent<MetroControlsPanel>();
            if (GetComponent<MetroOverlays>() == null) gameObject.AddComponent<MetroOverlays>();
            SetupLook();
            root = new GameObject("chunks").transform;
            skyRoot = new GameObject("skyline").transform;
            Regenerate();
            Shot(0);
        }

        // Raid Lab's ink setup, with a night grade: one InkLit material per Ink colour, InkLook, InkVolume.
        void SetupLook()
        {
            var inkLit = Shader.Find("InkPoc/InkLit");
            inkMats = new Material[MetroInk.Rgb.Length];
            var fallback = Shader.Find("Universal Render Pipeline/Lit");
            for (byte i = 1; i < MetroInk.Rgb.Length; i++)
            {
                uint k = MetroInk.Rgb[i];
                var col = new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);
                var m = new Material(inkLit != null ? inkLit : fallback) { name = "metro ink " + i };
                // glow colours: a darker base under the emission, so tonemapping keeps them saturated, not white
                bool neon = i == Ink.NeonPink || i == Ink.NeonCyan || i == Ink.Holo;   // the only saturated light
                m.SetColor("_BaseColor", MetroInk.Glows(i) ? col * (neon ? .6f : .4f) : col);
                if (MetroInk.Glows(i)) { m.SetColor("_EmissionColor", col * (neon ? 1.3f : 2.6f)); m.EnableKeyword("_EMISSION"); }   // neon just over 1: blooms, keeps its hue
                inkMats[i] = m;
            }
            if (inkLit == null) Debug.LogWarning("Metro Lab: InkPoc/InkLit not found, using URP Lit");
            ink = gameObject.AddComponent<InkLook>();
            ink.injectPass = true;
            // the ink pass (step C): heavy steady outlines (no boil), flat three-tone washes, hatching on shadow faces, paper grain
            ink.lineWidth = 3.0f; ink.lineBoil = 0f; ink.lineDarkness = 1f; ink.lineColor = new Color(.03f, .03f, .07f);
            ink.depthThreshold = .03f; ink.normalThreshold = .25f;
            ink.wash = 1f; ink.rampWobble = .03f; ink.litThreshold = .46f; ink.midThreshold = .16f;
            ink.hatch = .85f; ink.hatchPerMetre = 1.1f; ink.hatchColor = new Color(.1f, .1f, .24f);
            ink.paperGrain = .18f; ink.paperTint = .26f; ink.paperFibre = .08f;
            ink.skyTop = new Color(.07f, .07f, .17f);
            ink.skyBottom = new Color(.27f, .25f, .45f);
            ink.paperColor = new Color(.86f, .84f, .9f);
            ink.shadowTint = new Color(.3f, .3f, .55f);
            if (InkVolume != null)
            {
                inkVol = new GameObject("ink volume").AddComponent<Volume>();
                inkVol.isGlobal = true; inkVol.sharedProfile = InkVolume;
            }
            sun.color = new Color(.7f, .74f, 1f); sun.intensity = .8f; sun.shadows = LightShadows.None;   // city-scale walls: a shadow cut-off ring at the shadow distance reads worse than none
            sun.transform.rotation = Quaternion.Euler(38, 215, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.36f, .36f, .52f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Haze; RenderSettings.fogStartDistance = 120; RenderSettings.fogEndDistance = 1500;   // 3 km for bigger cities (Regenerate)
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Haze;
        }

        public Material Material(int colour) => inkMats[colour];

        public void Regenerate()
        {
            generation++;
            foreach (var c in live.Values) { Destroy(c.mesh); Destroy(c.go); }
            live.Clear(); pending.Clear(); chunkMs.Clear(); failed.Clear();
            while (done.TryDequeue(out _)) { }
            var sw = Stopwatch.StartNew();
            Settings.Seed = Seed;
            Plan = MetroPlan.Generate(Settings);
            PlanMs = sw.Elapsed.TotalMilliseconds;
            chunks = Plan.ChunksX; chunksZ = Plan.ChunksZ;
            BuildSkyline();
            RegenMs = sw.Elapsed.TotalMilliseconds;
            Debug.Log($"Metro Lab: {Plan.Settings} plan {PlanMs:0.0} ms, with the far skyline {RegenMs:0.0} ms, {Plan.Lots.Count - 1} lots, hash {Plan.PlanHash():x16}");
            RenderSettings.fogEndDistance = Mathf.Max(Plan.SizeX, Plan.SizeZ) > 3000 ? 2300 : 1500;   // indigo haze thickens with distance
            if (marker == null) marker = BuildMech();
        }

        // The 8 m scale proxy: an ink blockout of a crew mech (6 m wide, 8 m tall, 4 crew), pink accent. It stands on the
        // ground where the camera looks (M toggles it), so kr0 can judge streets, gaps and buildings against it.
        GameObject BuildMech()
        {
            var root = new GameObject("8 m mech proxy").transform;
            void Part(string n, float x, float y, float z, float sx, float sy, float sz, int ink)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = n; Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(root, false); c.transform.localPosition = new Vector3(x, y, z); c.transform.localScale = new Vector3(sx, sy, sz);
                var r = c.GetComponent<Renderer>(); r.sharedMaterial = inkMats[ink]; r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (float sx in new[] { -1.6f, 1.6f }) { Part("leg", sx, 1.6f, 0, 1.6f, 3.2f, 2.0f, Ink.Slate); Part("foot", sx, .3f, .5f, 2.0f, .6f, 3.0f, Ink.Stone); }
            Part("hip", 0, 3.4f, 0, 4.4f, .8f, 2.6f, Ink.Slate);
            Part("torso", 0, 5.2f, 0, 4.6f, 3.0f, 3.2f, Ink.Cream);
            Part("reactor", -1.1f, 5.6f, -2.2f, .9f, 3.2f, .9f, Ink.Stone); Part("reactor", 1.1f, 5.6f, -2.2f, .9f, 3.2f, .9f, Ink.Stone);
            Part("head", 0, 7.2f, .3f, 2.2f, 1.6f, 2.0f, Ink.Cream);
            Part("eye", 0, 7.2f, 1.35f, 1.0f, .7f, .2f, Ink.NeonPink);
            Part("stripe", 0, 5.2f, 1.65f, 4.7f, .5f, .2f, Ink.NeonPink);   // the crew colour
            foreach (float sx in new[] { -3.2f, 3.2f }) { Part("arm", sx, 5.0f, .4f, 1.4f, 2.8f, 1.6f, Ink.Slate); Part("hand", sx, 3.2f, .8f, 1.6f, 1.2f, 2.2f, Ink.Stone); }
            Part("shoulder", -3.2f, 6.9f, .4f, 2.0f, .9f, 2.2f, Ink.Indigo); Part("shoulder", 3.2f, 6.9f, .4f, 2.0f, .9f, 2.2f, Ink.NeonPink);
            return root.gameObject;
        }

        // Puts the proxy on the street under the screen centre (ground plane), kept inside the city.
        void PlaceMech()
        {
            if (marker == null || !marker.activeSelf || Plan == null) return;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            Vector3 at;
            if (ray.direction.y < -.02f) { float t = -ray.origin.y / ray.direction.y; at = ray.origin + ray.direction * Mathf.Min(t, 900); at.y = 0; }
            else { at = cam.transform.position + new Vector3(cam.transform.forward.x, 0, cam.transform.forward.z).normalized * 40; at.y = 0; }
            at.x = Mathf.Clamp(at.x, 4, Plan.SizeX - 4); at.z = Mathf.Clamp(at.z, 4, Plan.SizeZ - 4);
            marker.transform.position = at;
            marker.transform.rotation = Quaternion.Euler(0, cam.transform.eulerAngles.y + 180, 0);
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
            foreach (Transform t in skyRoot) { var mf = t.GetComponent<MeshFilter>(); if (mf) Destroy(mf.sharedMesh); Destroy(t.gameObject); }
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
                            if (sky[k] && far) { var mf = sky[k].GetComponent<MeshFilter>(); Destroy(mf.sharedMesh); Destroy(sky[k].gameObject); sky[k] = null; }   // out of range: free it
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
            mesh = new Mesh { name = name };
            d.Upload(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mats = new Material[d.Colours.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = inkMats[d.Colours[i]];
            mr.sharedMaterials = mats;
            return go;
        }

        public void Shot(int i)
        {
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
                for (int k = 0; k < 5; k++) if (kb[(Key)((int)Key.Digit1 + k)].wasPressedThisFrame) Shot(k);
                if (kb.tabKey.wasPressedThisFrame) hidePanel = !hidePanel;
                if (kb.mKey.wasPressedThisFrame && marker) marker.SetActive(!marker.activeSelf);
                if (kb.kKey.wasPressedThisFrame) ShowSkyline = !ShowSkyline;
                bool locked = panel != null && panel.SeedLocked;
                if (!locked && kb.rKey.wasPressedThisFrame) { Seed = Random.Range(1, 100000); Regenerate(); }
                if (!locked && kb.leftBracketKey.wasPressedThisFrame) { Seed--; Regenerate(); }
                if (!locked && kb.rightBracketKey.wasPressedThisFrame) { Seed++; Regenerate(); }
            }
            PlaceMech();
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
            if (drop != null) foreach (int k in drop) { Destroy(live[k].mesh); Destroy(live[k].go); live.Remove(k); }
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
            if (Plan == null || hidePanel) return;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Max(1, Screen.height / 900f));
            GUILayout.BeginArea(new Rect(10, 10, 380, 150), GUI.skin.box);
            GUILayout.Label($"Metro Lab  seed {Seed}  {Plan.SizeX} x {Plan.SizeZ} m   {fpsAvg:0} fps");
            GUILayout.Label($"plan {PlanMs:0} ms   chunk {ChunkMedianMs:0.0} ms median, {ChunkMaxMs:0.0} max");
            GUILayout.Label($"{live.Count} live chunks ({pending.Count} queued)   {Triangles:N0} chunk triangles");
            GUILayout.Label("WASD fly, right-drag look, Q/E down/up, Shift x4, scroll speed. 1 overview, 2 avenue, 3 plaza, 4 interchange, 5 street. [ ] seed, R random, M 8 m marker, K skyline, F2 controls, Tab hide",
                new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 });
            GUILayout.EndArea();
        }

        void OnDestroy() { generation++; }
    }
}
