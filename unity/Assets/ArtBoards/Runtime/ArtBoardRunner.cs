using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Metr0niks.ArtBoards
{
    // Builds one 1920 x 1080 art board in Play mode: a title band, Tim-o as the hero, a row of five enemies (each
    // with an inset at the Prototype game camera's angle and scale), and a row of six buildings with a 1.6 m Tim-o
    // silhouette for scale. Every panel is its own camera on its own diorama tile, far from the others.
    // Set Style (0 = A, 1 = B, 2 = C) in the Inspector or call Build(i); capture with `unity command game_view`.
    public sealed class ArtBoardRunner : MonoBehaviour
    {
        public int Style;
        // found again after a script reload clears statics in Play mode
        public static ArtBoardRunner Instance { get => instance != null ? instance : (instance = FindFirstObjectByType<ArtBoardRunner>()); private set => instance = value; }
        static ArtBoardRunner instance;
        public bool Ready { get; private set; }
        public int Quads { get; private set; }

        // The Prototype's game camera. Its size is read from GameRunner.CameraSize (Metr0niks/Runtime/GameRunner.cs:16);
        // GameRunner sets the rotation inline (cam.transform.rotation = Quaternion.Euler(30, 315, 0), line 38), so pitch
        // and yaw are mirrored here and ArtBoardTests checks them against that line.
        public const float GamePitch = 30, GameYaw = 315;
        public static float GameOrthoSize => gameOrthoSize > 0 ? gameOrthoSize : (gameOrthoSize = ReadGameCameraSize());
        static float gameOrthoSize;
        // The main panels look from yaw 215; the insets look from the game's 315, so the key and rim turn by the
        // difference while an inset camera renders, and every panel is lit from the same side of the camera.
        public const float MainYaw = 215;
        public readonly List<string> InsetReport = new List<string>();
        const float RefW = 1920, RefH = 1080, Spacing = 400;
        const int UiLayer = 5;

        Transform root;
        Material body, ground, holo;
        Font font;
        int builtStyle = -1, panelCount;
        readonly Dictionary<string, (Mesh body, Mesh holo)> cache = new Dictionary<string, (Mesh, Mesh)>();
        readonly List<RenderTexture> targets = new List<RenderTexture>();
        Transform canvas;

        Light keyLight, rimLight;
        Quaternion keyRot, rimRot;
        readonly HashSet<Camera> insetCams = new HashSet<Camera>();

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnable() { RenderPipelineManager.beginCameraRendering += BeforeCamera; }
        void OnDisable() { RenderPipelineManager.beginCameraRendering -= BeforeCamera; }

        void BeforeCamera(ScriptableRenderContext context, Camera cam)
        {
            if (keyLight == null) return;
            var turn = Quaternion.Euler(0, insetCams.Contains(cam) ? GameYaw - MainYaw : 0, 0);
            keyLight.transform.rotation = turn * keyRot;
            rimLight.transform.rotation = turn * rimRot;
        }

        static float ReadGameCameraSize()
        {
            var go = new GameObject("read game camera") { hideFlags = HideFlags.HideAndDontSave };
            go.SetActive(false);   // inactive: GameRunner.Start never runs
            float size = go.AddComponent<GameRunner>().CameraSize;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
            return size;
        }
        void Start() { Build(Style); }
        void Update() { if (Style != builtStyle) Build(Style); }

        public void Build(int style)
        {
            Ready = false;
            Style = builtStyle = Mathf.Clamp(style, 0, BoardStyle.All.Length - 1);
            var s = BoardStyle.All[Style];
            if (root != null) Destroy(root.gameObject);
            foreach (var m in cache.Values) { Destroy(m.body); if (m.holo != null) Destroy(m.holo); }
            cache.Clear();
            foreach (var t in targets) { t.Release(); Destroy(t); }
            targets.Clear();
            Quads = 0; panelCount = 0;
            insetCams.Clear(); InsetReport.Clear();
            root = new GameObject("board " + s.Letter).transform;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            foreach (var c in FindObjectsByType<Camera>()) if (c.transform.parent == null) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>()) if (l.transform.parent == null) l.gameObject.SetActive(false);

            Materials(s);
            Lights(s);
            Post(s);
            var canvas = Canvas(s);
            this.canvas = canvas;

            Title(canvas, s);

            // hero
            var hero = BoardSubjects.TimO();
            var heroRect = new Rect(24, 104, 600, 652);
            var heroCam = Panel("hero", heroRect, s, out var heroPos);
            var heroObj = Place(hero, s, heroPos, 0);
            Tile(s, heroPos, 3.6f, 3.6f, 1);
            Lamp(s, heroPos + new Vector3(-1.6f, 2.6f, 2.2f), 1, true);
            Frame(heroCam, Bounds(heroObj), 210, 8, 22, heroRect, 1.3f);
            Label(canvas, "<b>Tim-o</b>", new Rect(heroRect.x + 14, heroRect.y + 8, 400, 36), 32, s.Ink);
            Label(canvas, "Canon hero-v1, 3/4\nMinigun: viewer's left. Spike: right.", new Rect(heroRect.x + 14, heroRect.y + 48, 580, 60), 22, Dim(s.Ink));

            // enemies: a main view, then the game camera's view beside Tim-o
            var enemies = BoardSubjects.Enemies();
            float ex = 640, ew = (1896 - ex - 4 * 10) / 5f;
            var mainRight = Quaternion.Euler(0, MainYaw, 0) * Vector3.right;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                float x = ex + i * (ew + 10);
                Label(canvas, "<b>" + e.Recast + "</b>", new Rect(x + 2, 104, ew + 8, 30), 25, s.Ink);
                Label(canvas, "GDD: " + e.Name, new Rect(x + 2, 135, ew, 24), 20, Dim(s.Ink));
                var mainRect = new Rect(x, 164, ew, 240);
                var cam = Panel(e.Id, mainRect, s, out var pos);
                var obj = Place(e, s, pos + Vector3.up * e.Perch, 0);
                var bounds = Bounds(obj);
                if (e.Perch > 0)
                {
                    Place(BoardSubjects.Roof(e.Perch), s, pos, 0);
                    bounds.Encapsulate(new Bounds(pos + new Vector3(0, e.Perch - .5f, -1), new Vector3(2.6f, 1, 2.4f)));
                }
                if (e.TwoUp)
                {
                    bounds.Encapsulate(Bounds(Place(e, s, pos + mainRight * 2.2f, 180)));
                    Label(canvas, "front", new Rect(x + 8, 372, 120, 26), 20, Dim(s.Ink));
                    Label(canvas, "back", new Rect(x + ew - 70, 372, 64, 26), 20, Dim(s.Ink));
                }
                Tile(s, new Vector3(bounds.center.x, 0, bounds.center.z), 4.4f, 4.4f, 10 + i);
                Lamp(s, pos + new Vector3(-1.5f, 2.6f + e.Perch, 2.0f));
                Frame(cam, bounds, MainYaw, 12, 24, mainRect, 1.1f);

                var insetRect = new Rect(x, 410, ew, 266);
                Inset(e, s, insetRect, i);
                Label(canvas, e.Line, new Rect(x + 2, 682, ew - 2, 74), 22, s.Ink, true);
            }

            Label(canvas, "Lower enemy views: the game camera (yaw 315, pitch 30, 72 px/m) beside Tim-o.   Buildings: one shared scale.", new Rect(26, 758, 1870, 28), 22, Dim(s.Ink));
            BuildingRow(s, BoardSubjects.Buildings(), new Rect(24, 790, 1872, 274));

            Ready = true;
            Debug.Log($"Art board {s.Letter} ({s.Name}) built: {panelCount} panels, {Quads:N0} quads");
        }

        // ---- scene pieces ----

        void Materials(BoardStyle s)
        {
            var sh = Shader.Find("Metr0niks/ArtBoards/BoardVoxel");
            var hs = Shader.Find("Metr0niks/ArtBoards/BoardHolo");
            body = new Material(sh) { name = "board body" };
            ground = new Material(sh) { name = "board ground" };
            holo = new Material(hs) { name = "board holo" };
            foreach (var m in new[] { body, ground })
            {
                m.SetColor("_AmbSky", s.AmbSky.linear); m.SetColor("_AmbGround", s.AmbGround.linear);
                m.SetFloat("_AOStrength", s.AOStrength); m.SetFloat("_GlowGain", s.GlowGain);
                m.SetColor("_FogColor", s.FogColor.linear); m.SetFloat("_FogAmount", s.FogAmount); m.SetFloat("_FogHeight", s.FogHeight);
            }
            body.SetFloat("_Gloss", s.Gloss * .25f); body.SetFloat("_GlossBase", 1);
            ground.SetFloat("_Gloss", s.Gloss * .9f); ground.SetFloat("_GlossBase", .25f); ground.SetFloat("_SpecPower", 160);
        }

        void Lights(BoardStyle s)
        {
            var key = new GameObject("sodium key").AddComponent<Light>();
            key.transform.SetParent(root, false);
            key.type = LightType.Directional; key.color = s.Key; key.intensity = s.KeyIntensity; key.shadows = LightShadows.Soft; key.shadowStrength = .85f;
            key.transform.rotation = keyRot = Quaternion.Euler(s.KeyAngles);
            RenderSettings.sun = key; keyLight = key;
            var rim = new GameObject("cyan rim").AddComponent<Light>();
            rim.transform.SetParent(root, false);
            rim.type = LightType.Directional; rim.color = s.Rim; rim.intensity = s.RimIntensity; rim.shadows = LightShadows.None;
            rim.transform.rotation = rimRot = Quaternion.Euler(s.RimAngles); rimLight = rim;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = s.AmbSky; RenderSettings.fog = false;
        }

        // A sodium point lamp; near the crew the style can use a cool fill instead, so Tim-o keeps his salmon and sage.
        void Lamp(BoardStyle s, Vector3 at, float scale = 1, bool crew = false)
        {
            bool fill = crew && s.CrewFillIntensity > 0;
            if (crew && !fill) return;   // no sodium wash on the crew
            float intensity = fill ? s.CrewFillIntensity : s.LampIntensity;
            if (intensity <= 0) return;
            var l = new GameObject(fill ? "crew fill" : "sodium lamp").AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.position = at;
            l.type = LightType.Point; l.color = fill ? s.CrewFill : s.LampColor; l.intensity = intensity * scale; l.range = 7 * scale; l.shadows = LightShadows.None;
        }

        void Post(BoardStyle s)
        {
            var go = new GameObject("board volume");
            go.transform.SetParent(root, false);
            var v = go.AddComponent<Volume>(); v.isGlobal = true; v.priority = 100;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var tone = p.Add<Tonemapping>(true); tone.mode.Override(s.Aces ? TonemappingMode.ACES : TonemappingMode.Neutral);
            var bloom = p.Add<Bloom>(true); bloom.intensity.Override(s.Bloom); bloom.threshold.Override(s.BloomThreshold); bloom.scatter.Override(.65f); bloom.active = s.Bloom > 0;
            var vig = p.Add<Vignette>(true); vig.intensity.Override(s.Vignette); vig.active = s.Vignette > 0;
            var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(s.Exposure);
            var dof = p.Add<DepthOfField>(true); dof.mode.Override(DepthOfFieldMode.Off);
            v.sharedProfile = p;
        }

        // Each panel camera renders into its own texture (with its own post), shown on the board canvas by a RawImage,
        // so the whole board is one camera's frame and a game_view capture holds every panel and label.
        Camera NewCamera(string name, Rect px, Color bg, float depth)
        {
            var c = new GameObject(name).AddComponent<Camera>();
            c.transform.SetParent(root, false);
            c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = bg; c.depth = depth; c.cullingMask = ~(1 << UiLayer);
            var rt = new RenderTexture(Mathf.RoundToInt(px.width), Mathf.RoundToInt(px.height), 24, RenderTextureFormat.ARGB32) { name = name, antiAliasing = 1 };
            rt.Create(); targets.Add(rt);
            c.targetTexture = rt;
            var d = c.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.High;
            d.renderShadows = true;
            var go = new GameObject("panel " + name) { layer = UiLayer };
            go.transform.SetParent(canvas, false);
            go.transform.SetAsFirstSibling();
            var rtf = go.AddComponent<RectTransform>();
            rtf.anchorMin = rtf.anchorMax = new Vector2(0, 1); rtf.pivot = new Vector2(0, 1);
            rtf.anchoredPosition = new Vector2(px.x, -px.y); rtf.sizeDelta = new Vector2(px.width, px.height);
            var img = go.AddComponent<RawImage>(); img.texture = rt; img.raycastTarget = false;
            return c;
        }

        // A panel camera and a fresh spot in the world for its subject.
        Camera Panel(string name, Rect px, BoardStyle s, out Vector3 pos)
        {
            pos = new Vector3((panelCount % 6) * Spacing, 0, (panelCount / 6 + 1) * Spacing);
            panelCount++;
            return NewCamera("cam " + name, px, s.PanelBg, -100 + panelCount);
        }

        GameObject Place(Subject subj, BoardStyle s, Vector3 pos, float yaw, bool silhouette = false)
        {
            var key = subj.Id + (silhouette ? "/sil" : "");
            if (!cache.TryGetValue(key, out var meshes))
            {
                meshes = BuildMeshes(subj, s, silhouette);
                cache[key] = meshes;
            }
            var go = new GameObject(key);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            AddRenderer(go, meshes.body, subj.Kind == SubjectKind.Ground ? ground : body, true);
            if (meshes.holo != null) AddRenderer(go, meshes.holo, holo, false);
            return go;
        }

        static void AddRenderer(GameObject parent, Mesh mesh, Material mat, bool shadows)
        {
            var go = new GameObject(mat.name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = true;
        }

        (Mesh, Mesh) BuildMeshes(Subject subj, BoardStyle s, bool silhouette)
        {
            bool tagOk(Part p) => s.Tags || (p.Flags & PartFlags.Tag) == 0;
            VoxelModel m;
            if (silhouette)
                m = Voxelizer.Build(subj.Parts, s.Voxel, null, s.Holo ? 0x2A9FC0u : 0x8FA3B8u, p => (p.Flags & PartFlags.Tag) == 0);
            else
            {
                m = Voxelizer.Build(subj.Parts, s.Voxel, null, null, p => tagOk(p) && (!s.Holo || (p.Flags & PartFlags.Holo) == 0));
                StyleFx.Apply(m, s, subj.Faction, subj.Kind == SubjectKind.Ground);
            }
            var bodyMesh = Upload(VoxelMesher.Mesh(m, s.AO && !silhouette), subj.Id);
            Mesh holoMesh = null;
            if (s.Holo && !silhouette)
            {
                bool anyHolo = false;
                foreach (var p in subj.Parts) if ((p.Flags & PartFlags.Holo) != 0 && p.UsedAt(s.Voxel)) { anyHolo = true; break; }
                if (anyHolo)
                {
                    var hm = Voxelizer.Build(subj.Parts, s.Voxel, null, null, p => (p.Flags & PartFlags.Holo) != 0);
                    holoMesh = Upload(VoxelMesher.Mesh(hm, false), subj.Id + " holo");
                }
            }
            return (bodyMesh, holoMesh);
        }

        Mesh Upload(MeshData d, string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(d.Pos); mesh.SetNormals(d.Nrm); mesh.SetColors(d.Col); mesh.SetUVs(0, d.Uv);
            mesh.SetTriangles(d.Idx, 0, true);
            Quads += d.Quads;
            return mesh;
        }

        void Tile(BoardStyle s, Vector3 center, float w, float d, int seed) => Place(BoardSubjects.Ground(Mathf.Round(w), Mathf.Round(d), seed), s, center, 0).name = "tile " + seed;

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Places a perspective camera at (pitch, yaw) so every corner of the bounds fits the panel, with a margin.
        static void Frame(Camera cam, Bounds b, float yaw, float pitch, float fov, Rect px, float margin)
        {
            cam.orthographic = false; cam.fieldOfView = fov;
            var rot = Quaternion.Euler(pitch, yaw, 0);
            var f = rot * Vector3.forward; var r = rot * Vector3.right; var u = rot * Vector3.up;
            float tanV = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), tanH = tanV * px.width / px.height;
            float dist = 0;
            for (int i = 0; i < 8; i++)
            {
                var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = c - b.center;
                float along = Vector3.Dot(p, f);
                dist = Mathf.Max(dist, Mathf.Abs(Vector3.Dot(p, r)) * margin / tanH - along, Mathf.Abs(Vector3.Dot(p, u)) * margin / tanV - along);
            }
            cam.transform.SetPositionAndRotation(b.center - f * dist, rot);
            cam.nearClipPlane = Mathf.Max(.1f, dist * .2f); cam.farClipPlane = dist + b.extents.magnitude * 2 + 10;
        }

        // The enemy (or a pack of four) beside Tim-o, seen by the Prototype's game camera: yaw 315, pitch 30, at its
        // 1080p scale. Neutral poses: the two face each other, turned 30 degrees toward the camera.
        void Inset(Subject e, BoardStyle s, Rect px, int i)
        {
            var cam = Panel(e.Id + " inset", px, s, out var pos);
            insetCams.Add(cam);
            var rot = Quaternion.Euler(GamePitch, GameYaw, 0);
            Vector3 f = rot * Vector3.forward, r = rot * Vector3.right, u = rot * Vector3.up;
            var right = r; right.y = 0; right.Normalize();
            var away = Vector3.Cross(right, Vector3.up);
            float toEnemy = YawOf(right), toTimo = YawOf(-right), toCamera = YawOf(-away);
            float timoYaw = Mathf.MoveTowardsAngle(toEnemy, toCamera, 30), enemyYaw = Mathf.MoveTowardsAngle(toTimo, toCamera, 30);

            var subjects = new List<GameObject>();
            var timoPos = pos - right * .8f + (e.Perch > 0 ? away * 1.6f : Vector3.zero);
            subjects.Add(Place(BoardSubjects.TimO(), s, timoPos, timoYaw));
            var c0 = pos + right * .68f + away * .45f;
            if (e.Perch > 0)
            {
                Place(BoardSubjects.Roof(e.Perch), s, c0, enemyYaw);
                subjects.Add(Place(e, s, c0 + Vector3.up * e.Perch, enemyYaw));
            }
            else if (e.InsetCount == 4)
            {
                var offs = new[] { new Vector2(-.25f, -.5f), new Vector2(.2f, -.2f), new Vector2(-.1f, .5f), new Vector2(.3f, .8f) };
                foreach (var o in offs) subjects.Add(Place(e, s, c0 + right * o.x + away * o.y - right * .25f, enemyYaw + o.x * 20));
            }
            else subjects.Add(Place(e, s, c0, enemyYaw));

            // centre the view on what the subjects cover on screen, at the game's scale
            float minR = float.MaxValue, maxR = float.MinValue, minU = float.MaxValue, maxU = float.MinValue;
            foreach (var o in subjects)
                foreach (var mf in o.GetComponentsInChildren<MeshFilter>())
                {
                var b = mf.sharedMesh.bounds;   // tight in the subject's own frame, then turned into the world
                for (int k = 0; k < 8; k++)
                {
                    var c = mf.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1))) - pos;
                    float pr = Vector3.Dot(c, r), pu = Vector3.Dot(c, u);
                    minR = Mathf.Min(minR, pr); maxR = Mathf.Max(maxR, pr); minU = Mathf.Min(minU, pu); maxU = Mathf.Max(maxU, pu);
                }
            }
            float ppm = RefH / (2 * GameOrthoSize);
            float halfH = px.height / 2f / ppm, halfW = px.width / 2f / ppm;
            var centre = pos + r * ((minR + maxR) * .5f) + u * ((minU + maxU) * .5f);
            float overR = (maxR - minR) * .5f - halfW, overU = (maxU - minU) * .5f - halfH;
            InsetReport.Add($"{e.Id}: spare {-overR:0.00} m wide, {-overU:0.00} m tall" + (overR > 0 || overU > 0 ? " (CUT OFF)" : ""));
            if (overR > 0 || overU > 0) Debug.LogWarning($"Art board inset {e.Id} is cut off by {Mathf.Max(overR, overU):0.00} m");

            var ground = new Vector3(centre.x, 0, centre.z) + away * 2;
            Tile(s, ground, 10, 10, 20 + i);
            Lamp(s, c0 + new Vector3(0, 2.5f + e.Perch, 0) - away * 1.5f, .8f);
            Lamp(s, timoPos + new Vector3(0, 2.2f, 0) - away * 1.5f, .8f, true);
            cam.orthographic = true;
            cam.orthographicSize = halfH;
            cam.transform.SetPositionAndRotation(centre - f * 25, rot);
            cam.nearClipPlane = 1; cam.farClipPlane = 60;
        }

        static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        // The six buildings at one shared scale (orthographic, the same px per metre in every panel), each beside a
        // 1.6 m Tim-o silhouette, standing on a common baseline.
        void BuildingRow(BoardStyle s, Subject[] buildings, Rect area)
        {
            const float gap = 10, pitch = 9;
            float w = (area.width - gap * (buildings.Length - 1)) / buildings.Length;
            var rot = Quaternion.Euler(pitch, MainYaw, 0);
            Vector3 f = rot * Vector3.forward, r = rot * Vector3.right, u = rot * Vector3.up;
            var cams = new Camera[buildings.Length];
            var spans = new Vector4[buildings.Length];   // min r, max r, min u, max u, relative to the panel spot
            var spots = new Vector3[buildings.Length];
            float ppm = float.MaxValue;
            for (int i = 0; i < buildings.Length; i++)
            {
                var b = buildings[i];
                var rect = new Rect(area.x + i * (w + gap), area.y, w, area.height);
                cams[i] = Panel(b.Id, rect, s, out var pos);
                spots[i] = pos;
                var bounds = Bounds(Place(b, s, pos, 0));
                var sil = Place(BoardSubjects.TimO(), s, pos + new Vector3(bounds.max.x - pos.x + .9f, 0, bounds.max.z - pos.z + .3f), 200, true);
                Tile(s, pos + new Vector3(bounds.center.x - pos.x, 0, bounds.center.z - pos.z), bounds.size.x + 3, bounds.size.z + 3, 30 + i);
                bounds.Encapsulate(Bounds(sil));
                Lamp(s, pos + new Vector3(bounds.min.x - pos.x - 1, 4, bounds.max.z - pos.z + 3), 2.2f);
                var span = new Vector4(float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
                for (int k = 0; k < 8; k++)
                {
                    var c = bounds.center + Vector3.Scale(bounds.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)) - pos;
                    float pr = Vector3.Dot(c, r), pu = Vector3.Dot(c, u);
                    span = new Vector4(Mathf.Min(span.x, pr), Mathf.Max(span.y, pr), Mathf.Min(span.z, pu), Mathf.Max(span.w, pu));
                }
                spans[i] = span;
                ppm = Mathf.Min(ppm, w * .94f / (span.y - span.x), area.height * .84f / (span.w - span.z));
                Label(canvas, "<b>" + b.Name + "</b>", new Rect(rect.x + 8, rect.y + 6, w - 10, 28), 22, s.Ink);
            }
            BuildingPxPerMetre = ppm;
            float halfH = area.height / 2f / ppm;
            for (int i = 0; i < buildings.Length; i++)
            {
                var sp = spans[i];
                // the lowest point sits 6% above the bottom edge, so every panel shares a baseline
                var centre = spots[i] + r * ((sp.x + sp.y) * .5f) + u * (sp.z + halfH * .9f);
                cams[i].orthographic = true; cams[i].orthographicSize = halfH;
                cams[i].transform.SetPositionAndRotation(centre - f * 35, rot);
                cams[i].nearClipPlane = 1; cams[i].farClipPlane = 90;
            }
        }

        public float BuildingPxPerMetre { get; private set; }

        // ---- labels ----

        // The board is a world-space canvas, 1920 x 1080 units, filling an orthographic camera: one unit is one pixel
        // at 1080p and the layout holds at any capture size.
        Transform Canvas(BoardStyle s)
        {
            var cam = new GameObject("board camera").AddComponent<Camera>();
            cam.transform.SetParent(root, false);
            cam.transform.position = new Vector3(0, -5000, 0);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = s.BoardBg; cam.cullingMask = 1 << UiLayer; cam.depth = 10;
            cam.orthographic = true; cam.orthographicSize = RefH / 2; cam.aspect = RefW / RefH; cam.nearClipPlane = 1; cam.farClipPlane = 50;
            var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = false; cd.antialiasing = AntialiasingMode.None; cd.renderShadows = false;
            var go = new GameObject("board canvas") { layer = UiLayer };
            go.transform.SetParent(root, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.worldCamera = cam;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(RefW, RefH); rt.pivot = new Vector2(.5f, .5f);
            rt.position = cam.transform.position + Vector3.forward * 10;
            var sc = go.AddComponent<CanvasScaler>(); sc.dynamicPixelsPerUnit = 2;
            return go.transform;
        }

        void Title(Transform canvas, BoardStyle s)
        {
            Label(canvas, "<b>Metr<color=#ff4f9a>0</color>niks</b>  <size=34>" + s.Letter + ": " + s.Name + "</size>", new Rect(26, 8, 1000, 58), 50, s.Ink);
            Label(canvas, "Hardlight Raid: wet night streets, sodium government, cyan and pink crew", new Rect(28, 66, 1000, 28), 22, Dim(s.Ink));
            Label(canvas, string.Join("\n", s.Notes), new Rect(1036, 10, 860, 90), 22, s.Ink, false, TextAnchor.UpperRight);
        }

        static Color Dim(Color c) => new Color(c.r * .72f, c.g * .72f, c.b * .74f, 1);

        Text Label(Transform canvas, string text, Rect px, int size, Color colour, bool wrap = false, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var go = new GameObject("label") { layer = UiLayer };
            go.transform.SetParent(canvas, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(px.x, -px.y); rt.sizeDelta = new Vector2(px.width, px.height);
            var t = go.AddComponent<Text>();
            t.text = text; t.font = font; t.fontSize = size; t.color = colour; t.supportRichText = true; t.alignment = anchor;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .8f); sh.effectDistance = new Vector2(1, -1);
            return t;
        }
    }
}
