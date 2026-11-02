using Metr0niks.Micro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Metr0niks.ArtBoards
{
    // Builds one 1920 x 1080 art board in Play mode: a title band, the hero mech (10 m tall), a row of five enemies
    // (each with an inset at the Prototype game camera's angle, zoomed out for the 10 m mech), and a row of six
    // buildings with a 10 m mech silhouette for scale. Every panel is its own camera on its own diorama tile.
    // Set Style (0 = A, 1 = B, 2 = C, 3 = D) in the Inspector or call Build(i); capture with `unity command game_view`.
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
        // GameRunner.CameraSize is in sim metres (1.6 m mech). The boards show a 10 m mech, so the inset zooms out by 6.25:
        // the mech spans the same pixels it does in the game.
        public const float MechScale = BoardSubjects.MechScale;
        public static float InsetPxPerMetre => RefH / (2 * GameOrthoSize * MechScale);
        // the inset camera's orthographicSize for a panel this many pixels tall
        public static float InsetOrthoSize(float panelHeightPx) => panelHeightPx / 2f / InsetPxPerMetre;
        public const int MinText = 24;   // no label is smaller, so a board reads on a phone
        // The main panels look from yaw 215; the insets look from the game's 315, so the key and rim turn by the
        // difference while an inset camera renders, and every panel is lit from the same side of the camera.
        public const float MainYaw = 215;
        public readonly List<string> InsetReport = new List<string>();
        public readonly List<string> LabelReport = new List<string>();
        readonly List<(Text t, Rect r, bool wrap)> labels = new List<(Text, Rect, bool)>();
        const float RefW = 1920, RefH = 1080, Spacing = 600;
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
            if (!Application.isPlaying) { Debug.LogWarning("ArtBoardRunner.Build runs in Play mode only"); return; }
            Ready = false;
            // a board left from before a script reload has no owner any more: remove it
            foreach (var g in gameObject.scene.GetRootGameObjects()) if (g != null && g.name.StartsWith("board ") && (root == null || g.transform != root)) Destroy(g);
            Style = builtStyle = Mathf.Clamp(style, 0, BoardStyle.All.Length - 1);
            var s = BoardStyle.All[Style];
            if (root != null) Destroy(root.gameObject);
            foreach (var m in cache.Values) { Destroy(m.body); if (m.holo != null) Destroy(m.holo); }
            cache.Clear();
            foreach (var t in targets) { t.Release(); Destroy(t); }
            targets.Clear();
            Quads = 0; panelCount = 0;
            insetCams.Clear(); InsetReport.Clear(); LabelReport.Clear(); labels.Clear();
            root = new GameObject("board " + s.Letter).transform;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            foreach (var c in FindObjectsByType<Camera>()) if (c.transform.parent == null) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>()) if (l.transform.parent == null) l.gameObject.SetActive(false);

            Materials(s);
            Lights(s);
            Post(s);
            var canvas = Canvas(s);
            this.canvas = canvas;
            const float u = MechScale;
            string heroName = s.Proto ? "Brawler" : "Tim-o";

            Title(canvas, s);

            // hero
            var hero = BoardSubjects.Hero(s);
            var heroRect = new Rect(24, 104, 560, 476);
            var heroCam = Panel("hero", heroRect, s, out var heroPos);
            var heroObj = Place(hero, s, heroPos, 0);
            Tile(s, heroPos, 3.6f * u, 3.6f * u, 1);
            Lamp(s, heroPos + new Vector3(-1.6f, 2.6f, 2.2f) * u, 1, true);
            Frame(heroCam, Bounds(heroObj), s.Proto ? 205 : 210, 8, 22, heroRect, 1.3f);
            Label(canvas, "<b>" + heroName + "</b>  10 m, " + s.MechVoxels + " voxels tall", new Rect(28, 586, 556, 34), 30, s.Ink);
            Label(canvas, s.Proto
                ? "The prototype Brawler, not Tim-o. Minigun on the viewer's left, spike on the right."
                : "Canon hero-v1, 3/4. Minigun on the viewer's left, spike on the right.", new Rect(28, 622, 552, 66), 26, Dim(s.Ink), true);

            // enemies: a main view, then the game camera's view beside the hero
            var enemies = BoardSubjects.Enemies(s);
            float ex = 600, ew = (1896 - ex - 4 * 10) / 5f;
            var mainRight = Quaternion.Euler(0, MainYaw, 0) * Vector3.right;
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                float x = ex + i * (ew + 10);
                Label(canvas, "<b>" + e.Recast + "</b>", new Rect(x + 2, 104, ew + 8, 30), 24, s.Ink);
                Label(canvas, e.Sub, new Rect(x + 2, 135, ew, 34), 26, Dim(s.Ink));
                var mainRect = new Rect(x, 166, ew, 212);
                var cam = Panel(e.Id, mainRect, s, out var pos);
                // the sniper's upper view stands on a short whole roof, so nothing runs off the panel; the inset has the real 12.5 m roof
                float mp = e.Perch > 0 ? (s.Proto ? 4f : 3.75f) : 0;
                var obj = Place(e, s, pos + Vector3.up * mp, 0);
                var bounds = Bounds(obj);
                if (e.Perch > 0) bounds.Encapsulate(Bounds(Place(BoardSubjects.Roof(s, mp, true), s, pos, 0)));
                if (e.TwoUp)
                {
                    bounds.Encapsulate(Bounds(Place(e, s, pos + mainRight * (s.Proto ? 7.5f : 9.5f), 180)));
                    Label(canvas, "front", new Rect(x + 8, 344, 120, 30), 26, Dim(s.Ink));
                    Label(canvas, "back", new Rect(x + ew - 76, 344, 72, 30), 26, Dim(s.Ink));
                }
                Label(canvas, e.Nominal.ToString("0.0") + " m", new Rect(x + 8, 170, 120, 30), 26, Dim(s.Ink));
                Tile(s, new Vector3(bounds.center.x, 0, bounds.center.z), 4.4f * u, 4.4f * u, 10 + i);
                Lamp(s, pos + new Vector3(-1.5f * u, 2.6f * u + e.Perch, 2.0f * u));
                Frame(cam, bounds, MainYaw, 12, 24, mainRect, e.TwoUp ? 1.02f : 1.1f);

                var insetRect = new Rect(x, 384, ew, 240);
                Inset(e, hero, s, insetRect, i);
                Label(canvas, e.Line, new Rect(x + 2, 628, ew - 2, 62), 26, s.Ink, true);
            }

            Label(canvas, $"Top views: fit to the panel, not to scale.  Lower views: true size, game camera, {InsetPxPerMetre:0.0} px/m.  Buildings: one scale.",
                new Rect(26, 692, 1870, 32), 28, Dim(s.Ink));
            BuildingRow(s, BoardSubjects.Buildings(s), hero, new Rect(24, 726, 1872, 342));

            CheckLabels();
            Ready = true;
            Debug.Log($"Art board {s.Letter} ({s.Name}) built: {panelCount} panels, {Quads:N0} quads" + (LabelReport.Count > 0 ? ", label problems: " + string.Join("; ", LabelReport) : ""));
        }

        // A label that overflows its box would be cut off or run into the next one: report it.
        void CheckLabels()
        {
            foreach (var (t, r, wrap) in labels)
            {
                float w = t.preferredWidth, h = t.preferredHeight;
                if (wrap ? h > r.height + 1 : w > r.width + 1 || h > r.height + 1)
                    LabelReport.Add("\"" + t.text.Replace("\n", " / ") + "\" needs " + w.ToString("0") + "x" + h.ToString("0") + " in " + r.width.ToString("0") + "x" + r.height.ToString("0"));
            }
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
                m.SetColor("_FogColor", s.FogColor.linear); m.SetFloat("_FogAmount", s.FogAmount); m.SetFloat("_FogHeight", s.FogHeight * MechScale);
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
            l.type = LightType.Point; l.color = fill ? s.CrewFill : s.LampColor; l.intensity = intensity * scale * MechScale * MechScale; l.range = 7 * scale * MechScale; l.shadows = LightShadows.None;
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
            pos = Spot();
            return NewCamera("cam " + name, px, s.PanelBg, -100 + panelCount);
        }

        // A fresh spot in the world, far from every other panel's.
        Vector3 Spot()
        {
            var pos = new Vector3((panelCount % 6) * Spacing, 0, (panelCount / 6 + 1) * Spacing);
            panelCount++;
            return pos;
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

        void Tile(BoardStyle s, Vector3 center, float w, float d, int seed, bool street = false) => Place(BoardSubjects.Ground(s, w, d, seed, street), s, center, 0).name = "tile " + seed;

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

        // The enemy (or a pack of four) beside the hero mech, seen by the Prototype's game camera (yaw 315, pitch 30),
        // zoomed out by 6.25 for the 10 m mech so the mech spans the same pixels as in the game. Neutral poses: the
        // two face each other, turned 30 degrees toward the camera.
        void Inset(Subject e, Subject hero, BoardStyle s, Rect px, int i)
        {
            const float u = MechScale;
            var cam = Panel(e.Id + " inset", px, s, out var pos);
            insetCams.Add(cam);
            var rot = Quaternion.Euler(GamePitch, GameYaw, 0);
            Vector3 f = rot * Vector3.forward, r = rot * Vector3.right, uu = rot * Vector3.up;
            var right = r; right.y = 0; right.Normalize();
            var away = Vector3.Cross(right, Vector3.up);
            float toEnemy = YawOf(right), toHero = YawOf(-right), toCamera = YawOf(-away);
            float heroYaw = Mathf.MoveTowardsAngle(toEnemy, toCamera, 30), enemyYaw = Mathf.MoveTowardsAngle(toHero, toCamera, 30);

            var subjects = new List<GameObject>();
            var heroPos = pos - right * .8f * u + (e.Perch > 0 ? away * 1.6f * u : Vector3.zero);
            subjects.Add(Place(hero, s, heroPos, heroYaw));
            var c0 = pos + right * .68f * u + away * .45f * u;
            if (e.Perch > 0)
            {
                Place(BoardSubjects.Roof(s, e.Perch), s, c0, enemyYaw);   // the true-size roof
                subjects.Add(Place(e, s, c0 + Vector3.up * e.Perch, enemyYaw));
            }
            else if (e.InsetCount == 4)
            {
                var offs = new[] { new Vector2(-.25f, -.5f), new Vector2(.2f, -.2f), new Vector2(-.1f, .5f), new Vector2(.3f, .8f) };
                // board D's bodies are 3 voxels wide, so its pack is spread to keep four separate bodies in view
                var dOffs = new[] { new Vector2(-4.5f, -3f), new Vector2(1f, -1.5f), new Vector2(-3.5f, 3f), new Vector2(2.5f, 4.5f) };
                for (int k = 0; k < 4; k++)
                {
                    var off = s.Proto ? right * dOffs[k].x + away * dOffs[k].y : (right * (offs[k].x - .25f) + away * offs[k].y) * u;
                    subjects.Add(Place(e, s, c0 + off, enemyYaw + offs[k].x * 20));
                }
            }
            else subjects.Add(Place(e, s, c0, enemyYaw));

            // centre the view on what the subjects cover on screen, at the game's scale
            float minR = float.MaxValue, maxR = float.MinValue, minU = float.MaxValue, maxU = float.MinValue;
            foreach (var o in subjects)
                foreach (var mf in o.GetComponentsInChildren<MeshFilter>())
                {
                    var bb = mf.sharedMesh.bounds;   // tight in the subject's own frame, then turned into the world
                    for (int k = 0; k < 8; k++)
                    {
                        var c = mf.transform.TransformPoint(bb.center + Vector3.Scale(bb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1))) - pos;
                        float pr = Vector3.Dot(c, r), pu = Vector3.Dot(c, uu);
                        minR = Mathf.Min(minR, pr); maxR = Mathf.Max(maxR, pr); minU = Mathf.Min(minU, pu); maxU = Mathf.Max(maxU, pu);
                    }
                }
            float ppm = InsetPxPerMetre;
            float halfH = InsetOrthoSize(px.height), halfW = halfH * px.width / px.height;
            var centre = pos + r * ((minR + maxR) * .5f) + uu * ((minU + maxU) * .5f);
            float overR = (maxR - minR) * .5f - halfW, overU = (maxU - minU) * .5f - halfH;
            InsetReport.Add($"{e.Id}: spare {-overR:0.0} m wide, {-overU:0.0} m tall" + (overR > 0 || overU > 0 ? " (CUT OFF)" : ""));
            if (overR > 0 || overU > 0) Debug.LogWarning($"Art board inset {e.Id} is cut off by {Mathf.Max(overR, overU):0.0} m");

            var ground = new Vector3(centre.x, 0, centre.z) + away * 2 * u;
            Tile(s, ground, 10 * u, 10 * u, 20 + i);
            Lamp(s, c0 + new Vector3(0, 2.5f * u + e.Perch, 0) - away * 1.5f * u, .8f);
            Lamp(s, heroPos + new Vector3(0, 2.2f * u, 0) - away * 1.5f * u, .8f, true);
            cam.orthographic = true;
            cam.orthographicSize = halfH;
            cam.transform.SetPositionAndRotation(centre - f * 30, rot);
            cam.nearClipPlane = 1; cam.farClipPlane = 90;
        }

        static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        public const float RowGap = 10, RowPad = 8;

        // The one scale for the building row: as large as the widest need and the tallest building allow (spans are the
        // projected width and height of each building with its mech silhouette, in metres). Panel widths follow the
        // buildings but never fall below minW; any slack is shared out. Static so a test can check it.
        public static float RowScale(float[] spanW, float[] spanH, float[] minW, float areaW, float areaH, out float[] widths)
        {
            int n = spanW.Length;
            float avail = areaW - RowGap * (n - 1), sumSpan = 0, ppm = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                sumSpan += spanW[i];
                ppm = Mathf.Min(ppm, areaH * .85f / spanH[i]);
            }
            ppm = Mathf.Min(ppm, (avail - RowPad * n) / sumSpan);
            widths = new float[n];
            float total;
            do
            {
                total = 0;
                for (int i = 0; i < n; i++) total += widths[i] = Mathf.Max(spanW[i] * ppm + RowPad, minW[i]);
                if (total > avail) ppm *= .97f;
            } while (total > avail);
            float extra = (avail - total) / n;
            for (int i = 0; i < n; i++) widths[i] += extra;
            return ppm;
        }

        // Where the 10 m silhouette stands, from the building's bounds (relative to the panel spot, metres): in front of
        // the building (toward the camera) with its centre on the building's right edge, so it adds only half its width
        // to the panel and still stands clear of the facade's left part.
        public static Vector3 SilhouettePos(Bounds building)
        {
            var yaw = Quaternion.Euler(0, MainYaw, 0);
            Vector3 fh = yaw * Vector3.forward, rh = yaw * Vector3.right;
            var e = building.extents;
            float halfLat = Mathf.Abs(rh.x) * e.x + Mathf.Abs(rh.z) * e.z, halfDepth = Mathf.Abs(fh.x) * e.x + Mathf.Abs(fh.z) * e.z;
            var p = building.center + rh * (halfLat + 3f) - fh * (halfDepth + 4f);
            p.y = 0;
            return p;
        }

        // The projected width and height of a set of points seen by the row's camera (yaw 215, pitch 9), in metres
        public static Vector2 RowSpan(IEnumerable<Vector3> points)
        {
            var rot = Quaternion.Euler(9, MainYaw, 0);
            Vector3 r = rot * Vector3.right, uu = rot * Vector3.up;
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var c in points)
            {
                float pr = Vector3.Dot(c, r), pu = Vector3.Dot(c, uu);
                x0 = Mathf.Min(x0, pr); x1 = Mathf.Max(x1, pr); y0 = Mathf.Min(y0, pu); y1 = Mathf.Max(y1, pu);
            }
            return new Vector2(x1 - x0, y1 - y0);
        }

        // The six buildings at one shared scale (orthographic, the same px per metre in every panel), each beside a
        // 10 m mech silhouette, standing on a common baseline.
        void BuildingRow(BoardStyle s, Subject[] buildings, Subject hero, Rect area)
        {
            const float pitch = 9, u = MechScale;
            int n = buildings.Length;
            var rot = Quaternion.Euler(pitch, MainYaw, 0);
            Vector3 f = rot * Vector3.forward, r = rot * Vector3.right, uu = rot * Vector3.up;
            var spans = new Vector4[n];   // min r, max r, min u, max u, relative to the panel spot
            var depth = new Vector2[n];   // nearest and farthest along the view, relative to the panel spot
            var spots = new Vector3[n];
            var texts = new Text[n]; var textIdx = new int[n]; var minW = new float[n];
            for (int i = 0; i < n; i++)
            {
                var b = buildings[i];
                var pos = spots[i] = Spot();
                var bo = Place(b, s, pos, 0);
                var bounds = Bounds(bo);
                var sil = Place(hero, s, pos + SilhouettePos(new Bounds(bounds.center - pos, bounds.size)), 200, true);
                Tile(s, pos + new Vector3(bounds.center.x - pos.x, 0, bounds.center.z - pos.z), bounds.size.x + 3 * u, bounds.size.z + 3 * u, 30 + i, true);
                bounds.Encapsulate(Bounds(sil));
                Lamp(s, pos + new Vector3(bounds.min.x - pos.x - 1 * u, 4 * u, bounds.max.z - pos.z + 3 * u), 3.2f);
                // the span comes from the meshes' vertices, not their boxes: a box turned 35 degrees overstates the width
                var span = new Vector4(float.MaxValue, float.MinValue, float.MaxValue, float.MinValue);
                var dep = new Vector2(float.MaxValue, float.MinValue);
                foreach (var go in new[] { bo, sil })
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    {
                        foreach (var v in mf.sharedMesh.vertices)
                        {
                            var c = mf.transform.TransformPoint(v) - pos;
                            float pr = Vector3.Dot(c, r), pu = Vector3.Dot(c, uu), pf = Vector3.Dot(c, f);
                            span = new Vector4(Mathf.Min(span.x, pr), Mathf.Max(span.y, pr), Mathf.Min(span.z, pu), Mathf.Max(span.w, pu));
                            dep = new Vector2(Mathf.Min(dep.x, pf), Mathf.Max(dep.y, pf));
                        }
                    }
                spans[i] = span; depth[i] = dep;
                // the label states the building's authored height, the same on every board
                texts[i] = Label(canvas, "<b>" + b.Name + ", " + b.Nominal.ToString("0") + " m</b>", new Rect(0, 0, 400, 30), 24, s.Ink);
                textIdx[i] = labels.Count - 1;
                minW[i] = texts[i].preferredWidth + 22;
            }
            var sw = new float[n]; var sh = new float[n];
            for (int i = 0; i < n; i++) { sw[i] = spans[i].y - spans[i].x; sh[i] = spans[i].w - spans[i].z; }
            float ppm = RowScale(sw, sh, minW, area.width, area.height, out var widths);
            BuildingPxPerMetre = ppm;
            float halfH = area.height / 2f / ppm, x = area.x;
            for (int i = 0; i < n; i++)
            {
                float wi = widths[i];
                var rect = new Rect(x, area.y, wi, area.height);
                x += wi + RowGap;
                var cam = NewCamera("cam " + buildings[i].Id, rect, s.PanelBg, -100 + panelCount);
                var rt = (RectTransform)texts[i].transform;
                rt.anchoredPosition = new Vector2(rect.x + 8, -(rect.y + 4)); rt.sizeDelta = new Vector2(wi - 10, 30);
                labels[textIdx[i]] = (texts[i], new Rect(rect.x + 8, rect.y + 4, wi - 10, 30), false);
                var sp = spans[i];
                // the lowest point sits 6% above the bottom edge, so every panel shares a baseline
                var centre = spots[i] + r * ((sp.x + sp.y) * .5f) + uu * (sp.z + halfH * .9f);
                // an orthographic camera can sit just in front of the subject, which keeps it inside the shadow distance
                float back = -(depth[i].x - Vector3.Dot(centre - spots[i], f)) + 4;
                cam.orthographic = true; cam.orthographicSize = halfH;
                cam.transform.SetPositionAndRotation(centre - f * back, rot);
                cam.nearClipPlane = 1; cam.farClipPlane = back + (depth[i].y - depth[i].x) + 20;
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
            Label(canvas, "<b>Metr<color=#ff4f9a>0</color>niks</b>  <size=34>" + s.Letter + ": " + s.Name + "</size>", new Rect(26, 6, 1000, 58), 50, s.Ink);
            Label(canvas, s.Subtitle, new Rect(28, 64, 1100, 32), 24, Dim(s.Ink));
            Label(canvas, string.Join("\n", s.Notes), new Rect(1000, 8, 896, 92), 24, s.Ink, false, TextAnchor.UpperRight);
        }

        static Color Dim(Color c) => new Color(c.r * .88f, c.g * .88f, c.b * .9f, 1);   // secondary text: lighter than before, for contrast

        Text Label(Transform canvas, string text, Rect px, int size, Color colour, bool wrap = false, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            var go = new GameObject("label") { layer = UiLayer };
            go.transform.SetParent(canvas, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(px.x, -px.y); rt.sizeDelta = new Vector2(px.width, px.height);
            var t = go.AddComponent<Text>();
            size = Mathf.Max(size, MinText);
            t.text = text; t.font = font; t.fontSize = size; t.color = colour; t.supportRichText = true; t.alignment = anchor;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .8f); sh.effectDistance = new Vector2(1, -1);
            labels.Add((t, px, wrap));
            return t;
        }
    }
}
