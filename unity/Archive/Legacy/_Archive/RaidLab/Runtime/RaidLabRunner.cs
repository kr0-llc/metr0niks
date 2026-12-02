using System.Collections.Generic;
using System.Diagnostics;
using Metr0niks.CityLab;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using InkPoc.Render;
using Debug = UnityEngine.Debug;

namespace Metr0niks.RaidLab
{
    // Raid Lab: an Ink-style Hardlight Raid district from a seed (RaidGen), greedy-meshed per 16 x 16 column chunk
    // with the ink palette, plus a Netsight toggle that redraws the same district as a cyan hologram with its marks.
    //
    // Look: the ink PoC's render stack (unity/Assets/InkPoc/InkRender/): one InkPoc/InkLit material per palette colour
    // (each chunk mesh has a submesh per colour), an InkLook for the outline pass and its knobs, and InkVolume on a
    // global Volume. Netsight turns InkLook.netsight on and gives every material a dark cyan _NetColor.
    // If InkLit is missing, it falls back to Metr0niks/Voxel with the prototype's Ink look.
    //
    // Controls: right-drag orbit, middle-drag or WASD pan, scroll zoom, R random seed, [ ] previous/next seed,
    // N Netsight, 1-4 camera (overview, street, deck, plaza), Tab hide the panel.
    public sealed class RaidLabRunner : MonoBehaviour
    {
        public int Seed = 4;
        public int VoxPerM = 1;
        public bool Netsight;
        public VolumeProfile InkVolume;   // InkRender/InkVolume.asset

        public static RaidLabRunner Instance { get; private set; }
        public RaidLevel Level { get; private set; }
        public double GenerateMs, MeshMs;
        public int Triangles;

        Camera cam; Light sun; Material mat, groundMat;
        Material[] inkMats; InkLook ink; Volume inkVol; Material netMat;
        readonly List<(MeshRenderer r, Material[] ink)> chunks = new List<(MeshRenderer, Material[])>();
        readonly Dictionary<uint, int> colourIndex = new Dictionary<uint, int>();
        Transform root, marks;
        readonly MeshBuffers buffers = new MeshBuffers();
        Vector3 focus; float yaw = 315, pitch = 35, dist = 220; bool hidePanel;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            var inkLit = Shader.Find("InkPoc/InkLit");
            if (inkLit != null)
            {
                inkMats = new Material[Ink.Rgb.Length];
                for (byte i = 1; i < Ink.Rgb.Length; i++)
                {
                    uint k = Ink.Rgb[i];
                    var col = new Color(((k >> 16) & 255) / 255f, ((k >> 8) & 255) / 255f, (k & 255) / 255f);
                    var m = new Material(inkLit) { name = "raid ink " + i };
                    m.SetColor("_BaseColor", col);
                    if (Ink.Glows(i)) m.SetColor("_EmissionColor", col * 2.2f);
                    inkMats[i] = m;
                    colourIndex[(k << 8) | (Ink.Glows(i) ? 0u : 0xffu)] = i;   // the mesher's vertex colour, back to a palette index
                }
                ink = gameObject.AddComponent<InkLook>();
                ink.injectPass = true;
                if (InkVolume != null)
                {
                    inkVol = new GameObject("ink volume").AddComponent<Volume>();
                    inkVol.isGlobal = true; inkVol.sharedProfile = InkVolume;
                }
            }
            var shader = Shader.Find("Metr0niks/Voxel");
            if (shader == null) { Debug.LogError("Raid Lab: no shader found"); enabled = false; return; }
            mat = new Material(shader) { name = "raid lab" };
            groundMat = new Material(shader) { name = "raid lab ground" };
            var net = Shader.Find("RaidLab/Netsight");
            if (net != null) netMat = new Material(net) { name = "raid lab netsight" };
            cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.nearClipPlane = .5f; cam.farClipPlane = 1500; cam.fieldOfView = 35;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            sun = FindAnyObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.shadows = LightShadows.Soft;
            root = new GameObject("district").transform;
            Regenerate();
            Shot(0);
        }

        public void Regenerate()
        {
            var sw = Stopwatch.StartNew();
            Level = RaidGen.Generate(Seed, VoxPerM);
            GenerateMs = sw.Elapsed.TotalMilliseconds;
            foreach (Transform c in root) { var mf = c.GetComponent<MeshFilter>(); if (mf) Destroy(mf.sharedMesh); Destroy(c.gameObject); }
            sw.Restart();
            var g = Level.Grid; Triangles = 0; chunks.Clear();
            for (int cz = 0; cz < g.ChunksZ; cz++)
                for (int cx = 0; cx < g.ChunksX; cx++)
                {
                    GreedyMesher.MeshChunk(g, cx, cz, buffers, Ink.Rgb, Ink.Glows);
                    if (buffers.Quads == 0) continue;
                    var go = new GameObject($"chunk {cx},{cz}");
                    go.transform.SetParent(root, false);
                    var mesh = new Mesh { name = go.name, indexFormat = IndexFormat.UInt32 };
                    var mats = Upload(mesh, buffers);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.On;
                    if (mats != null) mr.sharedMaterials = mats; else mr.sharedMaterial = mat;
                    chunks.Add((mr, mr.sharedMaterials));
                    Triangles += buffers.Idx.Count / 3;
                }
            MeshMs = sw.Elapsed.TotalMilliseconds;
            BuildMarks();
            ApplyView();
        }

        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        static readonly List<Color32> c = new List<Color32>();
        static readonly List<Vector2> uv = new List<Vector2>();
        // Uploads a chunk. With the ink materials, triangles are split into one submesh per palette colour,
        // and the matching materials are returned; otherwise one submesh and null.
        Material[] Upload(Mesh m, MeshBuffers b)
        {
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
            if (inkMats == null) { m.SetTriangles(b.Idx, 0, true); return null; }
            var groups = new SortedDictionary<int, List<int>>();
            for (int q = 0; q < b.Idx.Count; q += 6)   // six indices per quad, all four corners share one colour
            {
                colourIndex.TryGetValue(b.Col[b.Idx[q]], out int ci);
                if (!groups.TryGetValue(ci, out var list)) groups[ci] = list = new List<int>();
                for (int k = 0; k < 6; k++) list.Add(b.Idx[q + k]);
            }
            m.subMeshCount = groups.Count;
            var mats = new Material[groups.Count]; int sm = 0;
            foreach (var g in groups) { m.SetTriangles(g.Value, sm, false); mats[sm++] = inkMats[g.Key] ?? mat; }
            m.RecalculateBounds();
            return mats;
        }

        // Netsight marks: enemies as orange heat, uplinks cyan, the crew and the pad pink, amber load lines from each pillar.
        // They draw over the district (RaidLab/NetMark) and skip the ink grade, which is off in Netsight.
        void BuildMarks()
        {
            if (marks) Destroy(marks.gameObject);
            marks = new GameObject("netsight marks").transform;
            float street = 1f / Level.VoxPerM;
            var unlit = Shader.Find("RaidLab/NetMark");
            if (unlit == null) unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Material M(Color col) { var m = new Material(unlit); m.color = col; return m; }
            var pink = M(new Color(1, .31f, .6f)); var cyan = M(new Color(.27f, .88f, 1)); var orange = M(new Color(1, .54f, .23f)); var white = M(Color.white);
            var amber = M(new Color(1, .76f, .28f));
            foreach (var mk in Level.Marks)
            {
                if (mk.Kind == MarkKind.Pillar) continue;
                var prim = mk.Kind == MarkKind.Uplink ? PrimitiveType.Cube : mk.Kind == MarkKind.Vault || mk.Kind == MarkKind.Extract ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
                var go = GameObject.CreatePrimitive(prim);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(marks, false);
                go.transform.position = new Vector3(mk.X, mk.Y + street + 3, mk.Z);
                go.transform.localScale = prim == PrimitiveType.Cylinder ? new Vector3(8, .3f, 8) : Vector3.one * (mk.Kind == MarkKind.Camera || mk.Kind == MarkKind.Turret ? 2.5f : 4);
                if (prim == PrimitiveType.Cube) go.transform.rotation = Quaternion.Euler(45, 0, 45);
                go.GetComponent<Renderer>().sharedMaterial = mk.Kind switch
                {
                    MarkKind.Insert or MarkKind.Extract => pink, MarkKind.Uplink or MarkKind.Glass => cyan, MarkKind.Vault => white, _ => orange,
                };
            }
            var lines = new GameObject("load lines").AddComponent<LineRenderer>();
            lines.transform.SetParent(marks, false);
            var pts = new List<Vector3>();
            foreach (var mk in Level.Marks)
            {
                if (mk.Kind != MarkKind.Pillar) continue;
                foreach (int s in mk.Holds)
                {
                    var sp = Level.Spans[s];
                    pts.Add(new Vector3(mk.X, RaidGen.DeckY - 2, mk.Z)); pts.Add(new Vector3(sp.X + sp.W / 2f, sp.Y + street, (sp.Z0 + sp.Z1) / 2f)); pts.Add(new Vector3(mk.X, RaidGen.DeckY - 2, mk.Z));
                }
            }
            lines.positionCount = pts.Count; lines.SetPositions(pts.ToArray());
            lines.widthMultiplier = .5f; lines.sharedMaterial = amber;
            var route = new GameObject("route").AddComponent<LineRenderer>();
            route.transform.SetParent(marks, false);
            route.positionCount = Level.Route.Length;
            for (int i = 0; i < Level.Route.Length; i++) route.SetPosition(i, new Vector3(Level.Route[i][0], Level.Route[i][1] + street + 1.5f, Level.Route[i][2]));
            route.widthMultiplier = 1.2f; route.sharedMaterial = pink;
        }

        void ApplyView()
        {
            var look = Looks.All[Netsight ? 2 : 1];   // Neon night under the hologram, Ink otherwise
            Looks.Apply(look, mat, groundMat, sun, cam, dist);
            if (Netsight)
            {
                mat.SetColor("_Tint", new Color(.05f, .12f, .18f)); mat.SetFloat("_EdgeAmount", 1); mat.SetFloat("_EdgeWidth", .03f);
                mat.SetColor("_EdgeColor", new Color(.27f, .88f, 1)); mat.SetFloat("_Glow", 0);
                cam.backgroundColor = new Color(.02f, .03f, .07f); cam.clearFlags = CameraClearFlags.SolidColor;
            }
            else
            {
                mat.SetColor("_Tint", Color.white); mat.SetFloat("_EdgeAmount", .85f); mat.SetFloat("_EdgeWidth", .02f);
                mat.SetColor("_EdgeColor", new Color(.16f, .17f, .27f));
            }
            if (inkMats != null)
            {
                // InkLook.netsight blacks out the sky and turns the outlines cyan, but its lines fade out past
                // 175 m, so the chunks wear RaidLab/Netsight for the wireframe; the ink grade would dim it all.
                ink.netsight = Netsight ? 1 : 0;
                if (inkVol) inkVol.weight = Netsight ? 0 : 1;
                foreach (var (r, inkSet) in chunks)
                {
                    if (!Netsight || netMat == null) { r.sharedMaterials = inkSet; continue; }
                    var nets = new Material[inkSet.Length];
                    for (int i = 0; i < nets.Length; i++) nets[i] = netMat;
                    r.sharedMaterials = nets;
                }
            }
            if (marks) marks.gameObject.SetActive(Netsight);
        }

        // Camera presets, the same framing as the web lab's buttons.
        public void Shot(int i)
        {
            var lv = Level; var ins = lv.Route[0]; int pz = lv.Route[6][2];
            var vault = lv.Marks.Find(m => m.Kind == MarkKind.Vault);
            (Vector3 pos, Vector3 at) s = i switch
            {
                1 => (new Vector3(ins[0] - 6, 10, ins[2] + 2), new Vector3(lv.AvA + 40, 16, ins[2] - 1)),
                2 => (new Vector3(lv.DeckX + 12, RaidGen.DeckY + 11, pz + (pz > RaidGen.D / 2 ? -60 : 60)), new Vector3(lv.DeckX + 18, RaidGen.DeckY + 7, pz)),
                3 => (new Vector3(lv.PodX - 6, RaidGen.PodY + 18, vault.Z + 46), new Vector3(vault.X + 8, 36, vault.Z)),
                _ => (new Vector3(-80, 200, RaidGen.D + 95), new Vector3(RaidGen.L * .55f, 0, RaidGen.D * .45f)),
            };
            focus = s.at;
            var d = s.pos - s.at; dist = d.magnitude;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 180; pitch = Mathf.Asin(d.y / dist) * Mathf.Rad2Deg;
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame) hidePanel = !hidePanel;
                if (kb.nKey.wasPressedThisFrame) { Netsight = !Netsight; ApplyView(); }
                if (kb.rKey.wasPressedThisFrame) { Seed = Random.Range(1, 100000); Regenerate(); }
                if (kb.leftBracketKey.wasPressedThisFrame) { Seed--; Regenerate(); }
                if (kb.rightBracketKey.wasPressedThisFrame) { Seed++; Regenerate(); }
                for (int k = 0; k < 4; k++) if (kb[(Key)((int)Key.Digit1 + k)].wasPressedThisFrame) Shot(k);
                var pan = Vector3.zero;
                if (kb.wKey.isPressed) pan += Vector3.forward; if (kb.sKey.isPressed) pan += Vector3.back;
                if (kb.aKey.isPressed) pan += Vector3.left; if (kb.dKey.isPressed) pan += Vector3.right;
                focus += Quaternion.Euler(0, yaw, 0) * pan * dist * .5f * Time.unscaledDeltaTime;
            }
            if (mouse != null)
            {
                var delta = mouse.delta.ReadValue();
                if (mouse.rightButton.isPressed) { yaw += delta.x * .25f; pitch = Mathf.Clamp(pitch - delta.y * .2f, -5, 85); }
                if (mouse.middleButton.isPressed) focus -= Quaternion.Euler(0, yaw, 0) * new Vector3(delta.x, 0, delta.y) * dist * .002f;
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > .01f) dist = Mathf.Clamp(dist * (scroll > 0 ? .9f : 1.1f), 5, 600);
            }
            var rot = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * dist, rot);
        }

        void OnGUI()
        {
            if (Level == null) return;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Max(1, Screen.height / 900f));
            if (hidePanel) return;
            GUILayout.BeginArea(new Rect(10, 10, 320, 190), GUI.skin.box);
            GUILayout.Label($"Raid Lab  seed {Seed}  ({(Netsight ? "Netsight" : "Ink")})");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<")) { Seed--; Regenerate(); }
            if (GUILayout.Button(">")) { Seed++; Regenerate(); }
            if (GUILayout.Button("Random")) { Seed = Random.Range(1, 100000); Regenerate(); }
            if (GUILayout.Button(Netsight ? "Ink" : "Netsight")) { Netsight = !Netsight; ApplyView(); }
            GUILayout.EndHorizontal();
            GUILayout.Label($"Generate {GenerateMs:0.0} ms, mesh {MeshMs:0.0} ms, {Triangles:N0} triangles");
            GUILayout.Label("Right-drag orbit, middle/WASD pan, scroll zoom, [ ] seed, R random, N Netsight, 1-4 camera, Tab hide", new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 11 });
            GUILayout.EndArea();
        }
    }
}
