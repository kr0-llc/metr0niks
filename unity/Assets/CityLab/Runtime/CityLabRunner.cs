using System.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Debug = UnityEngine.Debug;

namespace Metr0niks.CityLab
{
    // City Lab: a scene for exploring procedurally generated levels. Pick a concept, a seed, a size and a voxel
    // resolution; the city is generated, greedy-meshed one 16 x 16 column chunk at a time, and drawn with the
    // Metr0niks/Voxel shader and the prototype's looks. Click to blast a hole and watch only the touched chunks remesh.
    //
    // Controls: right-drag orbit, middle-drag or WASD pan, scroll zoom, Q/E turn 45 degrees, P perspective,
    // R new random seed, 1-5 concept, Tab hide the panel, left-click blast.
    public sealed class CityLabRunner : MonoBehaviour
    {
        public Concept Concept = Concept.OverpassCanyon;
        public int Seed = 4;
        public bool Sandbox;                 // false: the GDD map, 216 x 48 x 8 m; true: 128 x 128 x 24 m
        public int Resolution = 1;           // index into VoxPerM
        public int LookIndex;
        public bool ShowQuads;
        public float BlastRadiusM = 1.5f;

        public static readonly float[] VoxPerM = { 1, 2, 4 };
        public static CityLabRunner Instance { get; private set; }

        // stats for the panel and for the verifier (read through unity command eval)
        public VoxelGrid Grid { get; private set; }
        public double GenerateMs, MeshAllMs, LastRemeshMs;
        public int Triangles, LastRemeshChunks, SolidCells;

        Camera cam; Light sun;
        Material voxelMat, groundMat;
        MeshFilter[] chunks;
        readonly MeshBuffers buffers = new MeshBuffers();
        Transform cityRoot;
        Vector3 focus; float yaw = 315, pitch = 30, zoom = 30;
        bool perspective, hidePanel;
        string seedText = "4";

        float savedShadowDistance = -1;
        void Awake() { Instance = this; }

        void OnDestroy()
        {
            // the URP asset is shared and saved with the project, so put its shadow distance back
            if (savedShadowDistance >= 0 && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = savedShadowDistance;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            Application.targetFrameRate = 120;
            var shader = Shader.Find("Metr0niks/Voxel");
            if (shader == null) { Debug.LogError("City Lab: shader Metr0niks/Voxel not found"); enabled = false; return; }
            voxelMat = new Material(shader) { name = "city lab voxel" };
            groundMat = new Material(shader) { name = "city lab ground" };
            Models.Mat = voxelMat;

            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.nearClipPlane = .3f; cam.farClipPlane = 1000;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            sun = FindFirstObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.shadows = LightShadows.Soft;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) { savedShadowDistance = urp.shadowDistance; urp.shadowDistance = 250; }

            cityRoot = new GameObject("city").transform;
            ApplyLook(LookIndex);
            Regenerate();
        }

        public CitySpec Spec()
        {
            float v = VoxPerM[Mathf.Clamp(Resolution, 0, VoxPerM.Length - 1)];
            return Sandbox ? CitySpec.Sandbox(Concept, Seed, v) : CitySpec.Gdd(Concept, Seed, v);
        }

        public void Regenerate()
        {
            var sw = Stopwatch.StartNew();
            Grid = CityGen.Generate(Spec());
            GenerateMs = sw.Elapsed.TotalMilliseconds;
            SolidCells = Grid.CountSolid();

            foreach (Transform c in cityRoot) { Destroy(c.GetComponent<MeshFilter>().sharedMesh); Destroy(c.gameObject); }
            chunks = new MeshFilter[Grid.ChunksX * Grid.ChunksZ];
            for (int i = 0; i < chunks.Length; i++)
            {
                var go = new GameObject("chunk " + (i % Grid.ChunksX) + "," + (i / Grid.ChunksX));
                go.transform.SetParent(cityRoot, false);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = voxelMat; mr.shadowCastingMode = ShadowCastingMode.On;
                mf.sharedMesh = new Mesh { name = go.name, indexFormat = IndexFormat.UInt32 };
                chunks[i] = mf;
            }
            sw.Restart();
            RemeshDirty();
            MeshAllMs = sw.Elapsed.TotalMilliseconds;

            var s = Spec();
            focus = new Vector3(s.LengthM * (Sandbox ? .5f : .25f), 0, s.WidthM * .5f);
            zoom = Sandbox ? 45 : 26;
            seedText = Seed.ToString();
        }

        // Remeshes every dirty chunk and recounts triangles. Returns how many chunks it rebuilt.
        int RemeshDirty()
        {
            int n = 0, tris = 0;
            for (int i = 0; i < chunks.Length; i++)
            {
                if (Grid.Dirty[i])
                {
                    GreedyMesher.MeshChunk(Grid, i % Grid.ChunksX, i / Grid.ChunksX, buffers);
                    Upload(chunks[i].sharedMesh, buffers);
                    Grid.Dirty[i] = false; n++;
                }
                tris += (int)chunks[i].sharedMesh.GetIndexCount(0) / 3;
            }
            Triangles = tris;
            return n;
        }

        static readonly System.Collections.Generic.List<Vector3> v = new System.Collections.Generic.List<Vector3>(), n = new System.Collections.Generic.List<Vector3>();
        static readonly System.Collections.Generic.List<Color32> c = new System.Collections.Generic.List<Color32>();
        static readonly System.Collections.Generic.List<Vector2> uv = new System.Collections.Generic.List<Vector2>();

        static void Upload(Mesh m, MeshBuffers b)
        {
            int nv = b.Vertices;
            v.Clear(); n.Clear(); c.Clear(); uv.Clear();
            for (int i = 0; i < nv; i++)
            {
                v.Add(new Vector3(b.Pos[i * 3], b.Pos[i * 3 + 1], b.Pos[i * 3 + 2]));
                n.Add(new Vector3(b.Nrm[i * 3], b.Nrm[i * 3 + 1], b.Nrm[i * 3 + 2]));
                uint k = b.Col[i];
                c.Add(new Color32((byte)(k >> 24), (byte)(k >> 16), (byte)(k >> 8), (byte)k));
                uv.Add(new Vector2(b.Uv[i * 2], b.Uv[i * 2 + 1]));
            }
            m.Clear();
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv);
            m.SetTriangles(b.Idx, 0, true);
        }

        public void ApplyLook(int i)
        {
            LookIndex = (i % Looks.All.Length + Looks.All.Length) % Looks.All.Length;
            lookDist = CameraDistance();
            Looks.Apply(Looks.All[LookIndex], voxelMat, groundMat, sun, cam, lookDist);
            ApplyQuadView();
        }

        void ApplyQuadView()
        {
            // Each greedy quad's UVs run 0..1, so the shader's edge lines outline the merged quads.
            var l = Looks.All[LookIndex];
            voxelMat.SetFloat("_EdgeAmount", ShowQuads ? .9f : 0);   // edges outline merged quads, not voxels, so they are off by default
            voxelMat.SetColor("_EdgeColor", ShowQuads ? new Color(1, .31f, .6f) : l.EdgeColor);
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            bool overPanel = !hidePanel && mouse != null && PanelRect().Contains(GuiMouse(mouse.position.ReadValue()));
            bool typing = GUIUtility.keyboardControl != 0;
            if (kb != null && !typing)
            {
                if (kb.tabKey.wasPressedThisFrame) hidePanel = !hidePanel;
                if (kb.pKey.wasPressedThisFrame) perspective = !perspective;
                if (kb.qKey.wasPressedThisFrame) yaw -= 45;
                if (kb.eKey.wasPressedThisFrame) yaw += 45;
                if (kb.rKey.wasPressedThisFrame) { Seed = Random.Range(1, 100000); Regenerate(); }
                for (int c = 0; c < 5; c++)
                    if (kb[(Key)((int)Key.Digit1 + c)].wasPressedThisFrame) { Concept = (Concept)c; Regenerate(); }
                Vector3 pan = Vector3.zero;
                if (kb.wKey.isPressed) pan += Vector3.forward;
                if (kb.sKey.isPressed) pan += Vector3.back;
                if (kb.aKey.isPressed) pan += Vector3.left;
                if (kb.dKey.isPressed) pan += Vector3.right;
                focus += Quaternion.Euler(0, yaw, 0) * pan * zoom * 1.2f * Time.unscaledDeltaTime;
            }
            if (mouse != null && !overPanel)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (mouse.rightButton.isPressed) { yaw += delta.x * .25f; pitch = Mathf.Clamp(pitch - delta.y * .2f, 10, 85); }
                if (mouse.middleButton.isPressed)
                    focus -= Quaternion.Euler(0, yaw, 0) * new Vector3(delta.x, 0, delta.y) * zoom * .0035f;
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > .01f) zoom = Mathf.Clamp(zoom * (scroll > 0 ? .9f : 1.1f), 4, 160);
                if (mouse.leftButton.wasPressedThisFrame) BlastAt(mouse.position.ReadValue());
            }
            var s = Spec();
            focus.x = Mathf.Clamp(focus.x, 0, s.LengthM); focus.z = Mathf.Clamp(focus.z, 0, s.WidthM);
            PlaceCamera();
        }

        // Close enough that shadows (250 m), fog and the tilt-shift band all work; far enough to clear the tallest city.
        float CameraDistance() => perspective ? zoom / Mathf.Tan(17.5f * Mathf.Deg2Rad) : 90;
        float lookDist = -1;

        void PlaceCamera()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0);
            cam.orthographic = !perspective;
            cam.orthographicSize = zoom;
            cam.fieldOfView = 35;
            float dist = CameraDistance();
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
            if (Mathf.Abs(dist - lookDist) > 1) ApplyLook(LookIndex);   // keeps the look's depth-of-field band on the city
        }

        public bool BlastAt(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            float v = Grid.VoxPerM;
            // march from where the ray enters the top of the grid, in voxel units
            Vector3 o = ray.origin * v, d = ray.direction;
            float top = Grid.H;
            if (d.y < 0 && o.y > top) o += d * ((o.y - top) / -d.y);
            if (!Grid.Raycast(o.x, o.y, o.z, d.x, d.y, d.z, 4000, out int x, out int y, out int z)) return false;
            var sw = Stopwatch.StartNew();
            SolidCells -= Grid.Blast(x + .5f, y + .5f, z + .5f, BlastRadiusM * v);
            LastRemeshChunks = RemeshDirty();
            LastRemeshMs = sw.Elapsed.TotalMilliseconds;
            return true;
        }

        // ---- panel ----

        float GuiScale => Mathf.Max(1, Screen.height / 900f);
        Rect PanelRect() => new Rect(10, 10, 330, 470);
        Vector2 GuiMouse(Vector2 p) => new Vector2(p.x, Screen.height - p.y) / GuiScale;

        static readonly string[] ConceptNames = { "A Overpass", "B Terraces", "C Glass grid", "D Ring ruins", "E Canals" };

        void OnGUI()
        {
            if (Grid == null) return;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * GuiScale);
            if (hidePanel) { GUI.Label(new Rect(10, 10, 300, 24), "Tab: show the City Lab panel"); return; }
            GUILayout.BeginArea(PanelRect(), GUI.skin.box);
            GUILayout.Label("<b>City Lab</b>  procedural level explorer", new GUIStyle(GUI.skin.label) { richText = true });

            int c = GUILayout.SelectionGrid((int)Concept, ConceptNames, 2);
            if (c != (int)Concept) { Concept = (Concept)c; Regenerate(); }

            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed", GUILayout.Width(40));
            seedText = GUILayout.TextField(seedText, GUILayout.Width(80));
            if (GUILayout.Button("Go") && int.TryParse(seedText, out int sd)) { Seed = sd; Regenerate(); }
            if (GUILayout.Button("<")) { Seed--; Regenerate(); }
            if (GUILayout.Button(">")) { Seed++; Regenerate(); }
            if (GUILayout.Button("Random")) { Seed = Random.Range(1, 100000); Regenerate(); }
            GUILayout.EndHorizontal();

            int size = GUILayout.Toolbar(Sandbox ? 1 : 0, new[] { "GDD 216x48x8 m", "Sandbox 128x128x24 m" });
            if ((size == 1) != Sandbox) { Sandbox = size == 1; Regenerate(); }
            int res = GUILayout.Toolbar(Resolution, new[] { "1 vox/m", "2 vox/m", "4 vox/m" });
            if (res != Resolution) { Resolution = res; Regenerate(); }
            int look = GUILayout.Toolbar(LookIndex, System.Array.ConvertAll(Looks.All, l => l.Name));
            if (look != LookIndex) ApplyLook(look);
            bool q = GUILayout.Toggle(ShowQuads, " Show greedy quads");
            if (q != ShowQuads) { ShowQuads = q; ApplyQuadView(); }
            GUILayout.BeginHorizontal();
            GUILayout.Label("Blast " + BlastRadiusM.ToString("0.0") + " m", GUILayout.Width(90));
            BlastRadiusM = GUILayout.HorizontalSlider(BlastRadiusM, .5f, 6);
            GUILayout.EndHorizontal();

            GUILayout.Space(6);
            GUILayout.Label($"Grid {Grid.W} x {Grid.H} x {Grid.D} voxels, {SolidCells:N0} solid");
            GUILayout.Label($"{chunks.Length} chunks, {Triangles:N0} triangles");
            GUILayout.Label($"Generate {GenerateMs:0.0} ms, mesh all {MeshAllMs:0.0} ms");
            GUILayout.Label(LastRemeshChunks > 0 ? $"Last blast: {LastRemeshChunks} chunks in {LastRemeshMs:0.00} ms" : "Click the city to blast a hole");
            GUILayout.Label($"{1f / Mathf.Max(Time.smoothDeltaTime, 1e-4f):0} fps");
            GUILayout.Space(4);
            GUILayout.Label("Right-drag orbit, middle-drag/WASD pan, scroll zoom, Q/E turn, P perspective, R random, 1-5 concept, Tab hide", new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 });
            GUILayout.EndArea();
        }
    }
}
