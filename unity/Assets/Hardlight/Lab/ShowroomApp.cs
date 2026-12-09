using Metr0niks.Feedback;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hardlight.InkKit;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Hardlight.Lab
{
    // The Showroom: a plain stage (no district, no raid, no runner) for looking at the game's assets and their animations in
    // the game's own ink look. It builds everything itself on Awake, like HlRunner does; the scene file holds just this object.
    public sealed class ShowroomApp : MonoBehaviour
    {
        public static ShowroomApp Instance { get; private set; }
        public static string Draft = "";                 // an unsaved note survives a scene change (F6)
        public const float FrontYaw = 215f;              // camera yaw that sees a +Z-facing asset from its front, 35 degrees round

        public List<ShowEntry> Entries { get; private set; }
        public int Selected { get; private set; }
        public readonly LabAnim Anim = new LabAnim();
        public ShowroomCamera Cam { get; private set; }
        public Camera Camera { get; private set; }
        public ShowroomUi Ui { get; private set; }
        public ShowStats Stats { get; private set; }
        public ShowStats Native { get; private set; }
        public bool PanelShown = true, WithShot = true, ShowGrid = true, ShowScale = true;
        public string Status = "";
        public bool Busy { get; private set; }
        public const float PedestalTop = 0.15f;

        bool noteOpen, focusNote;
        public bool NoteOpen { get => noteOpen; set { if (value && !noteOpen) focusNote = true; noteOpen = value; } }

        GameObject partGo, gridRoot, scaleRoot;
        Material outlineMat; HlInkPass pass;
        bool uiOwnsPointer; float leaveArmedUntil;

        // ---- build
        void Awake()
        {
            Instance = this;
            BuildLook();
            BuildStage();
            Entries = ShowroomCatalogue.Build();
            Anim.DrawPedestal = false;
            Ui = new ShowroomUi(this);
            Ui.RebuildAssets(Entries);
            Select(0);
            if (!string.IsNullOrEmpty(Draft)) { NoteOpen = true; Status = "Your unsaved note draft is back."; }
            // kr0 2026-12-01: F2 and the Note button open the shared feedback modal (unity/Assets/Feedback), game "hardlight-showroom"; the local note box stays for a kept draft only
            FeedbackSource.Register("hardlight-showroom", build: () => Hardlight.Netplay.HlBuild.Id, level: () => Entries != null && Selected >= 0 && Selected < Entries.Count ? Entries[Selected].Name : "",
                context: () => new FeedbackJson().Obj().Prop("asset", Entries[Selected].Name).Prop("anim", AnimText()).Prop("camera", CameraText()).EndObj().ToString(),
                cameraFor: () => Cam != null ? Cam.GetComponent<Camera>() : Camera.main, systemText: Hardlight.Runtime.Diag.BugReport.SystemText);
            FeedbackSource.Uid = () => Hardlight.Web.HlWeb.Uid;
            FeedbackModal.Ensure();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (FeedbackSource.Game == "hardlight-showroom") FeedbackSource.Reset();
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            if (outlineMat != null) CoreUtils.Destroy(outlineMat);
            Anim.Despawn();
            Ui?.Dispose();
        }

        // The look the raid builds (HlRunner.BuildLook and InkGrade, then HlLook's outline pass), on a plain dark-grey backdrop.
        void BuildLook()
        {
            var back = new Color(0.17f, 0.17f, 0.19f);
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.43f, 0.52f);
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            moon.type = LightType.Directional; moon.color = new Color(1f, 0.94f, 0.86f); moon.intensity = 1.2f;
            moon.shadows = LightShadows.Soft; moon.shadowStrength = 1f;

            var camGo = new GameObject("ShowroomCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            Camera = camGo.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = back;
            Camera.nearClipPlane = 0.3f; Camera.farClipPlane = 700f; Camera.fieldOfView = 35f;
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();
            Cam = camGo.AddComponent<ShowroomCamera>();

            var ink = new GameObject("InkLook").AddComponent<InkLook>();
            ink.transform.SetParent(transform, false);
            var vol = new GameObject("InkVolume").AddComponent<Volume>();
            vol.transform.SetParent(transform, false);
            vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = InkVolumeFactory.CreateProfile();

            Shader.SetGlobalVector("_HlGrade", new Vector4(0.25f, 1.05f, 1.0f, 0.09f));
            Shader.SetGlobalVector("_HlHatch", new Vector4(0.14f, 0.05f, 0.22f, 0f));
            Shader.SetGlobalVector("_HlFade", Vector4.zero);                      // no see-through stipple here
            Shader.SetGlobalVector("_HlSky", new Vector4(0, 0, 0, 0));
            ink.injectPass = false;                                               // Hardlight's weighted outline pass draws the lines, as in the raid
            ink.hatch = 0.35f; ink.hatchPerMetre = 3f; ink.hatchColor = new Color(0.03f, 0.035f, 0.07f);
            ink.shadowTint = new Color(0.78f, 0.82f, 0.92f).linear;
            ink.litThreshold = 0.46f; ink.midThreshold = 0.16f; ink.wash = 0.2f;
            ink.paperGrain = 0.07f; ink.paperTint = 0.04f; ink.paperFibre = 0.04f;
            ink.lineColor = new Color(0.003f, 0.0025f, 0.008f); ink.lineBoil = 0f; ink.lineDarkness = 1f;      // still lines: this is for looking
            ink.depthSensitivity = 7f; ink.depthThreshold = 0.2f; ink.normalSensitivity = 1.3f; ink.normalThreshold = 0.5f;
            ink.skyTop = ink.skyBottom = back.linear;
            ink.Apply();
            if (vol.sharedProfile.TryGet(out Bloom bloom)) { bloom.threshold.Override(1.0f); bloom.intensity.Override(0.5f); bloom.scatter.Override(0.5f); }
            if (vol.sharedProfile.TryGet(out Vignette vg)) vg.intensity.Override(0.12f);

            float k = Screen.height / 1080f;
            Shader.SetGlobalVector("_HlLine", new Vector4(3.8f * Mathf.Max(0.6f, k), 1.2f * Mathf.Max(0.6f, k), 1f, 70f));
            outlineMat = CoreUtils.CreateEngineMaterial(HlPalette.Outline);
            pass = new HlInkPass(outlineMat);
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (outlineMat == null || InkOutlineFeature.FeatureActive) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        // A flat neutral floor with a faint grid and rings, one pedestal and a scale pole.
        void BuildStage()
        {
            var stage = new GameObject("stage").transform; stage.SetParent(transform, false);
            var floorMat = Ink.Mat(new Color(0.33f, 0.33f, 0.35f));
            Disc(stage, "floor", 560f, 0.1f, -0.05f, floorMat);
            Dome(stage, 290f, Ink.Mat(new Color(0.2f, 0.2f, 0.22f)));            // a plain dark-grey backdrop: sky pixels would draw the raid's skyline
            var pedMat = Ink.Mat(new Color(0.5f, 0.5f, 0.56f));
            Disc(stage, "pedestal", 14f, 0.3f, PedestalTop - 0.15f, pedMat);

            gridRoot = new GameObject("grid").transform.gameObject; gridRoot.transform.SetParent(stage, false);
            var line = Ink.Glow(new Color(0.55f, 0.58f, 0.7f), 0.3f);
            for (int i = -6; i <= 6; i++)
            {
                if (i == 0) continue;
                Line(gridRoot.transform, line, 0.06f, new Vector3(i * 5f, 0.02f, -30f), new Vector3(i * 5f, 0.02f, 30f));
                Line(gridRoot.transform, line, 0.06f, new Vector3(-30f, 0.02f, i * 5f), new Vector3(30f, 0.02f, i * 5f));
            }
            foreach (float r in new[] { 12f, 20f, 30f })
            {
                var pts = new Vector3[97];
                for (int i = 0; i < pts.Length; i++) { float a = i * Mathf.PI * 2f / 96f; pts[i] = new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r); }
                Line(gridRoot.transform, line, 0.1f, pts);
            }

            // a pole 8 m tall (the mech's height) with a tick every metre, next to the pedestal
            scaleRoot = new GameObject("scale pole"); scaleRoot.transform.SetParent(stage, false);
            scaleRoot.transform.position = new Vector3(PolePos.x, 0, PolePos.z);
            var pole = Ink.Mat(new Color(0.8f, 0.82f, 0.9f)); var tickA = Ink.Glow(Ink.Orange, 1f); var tickB = Ink.Glow(Ink.Cyan, 1f);
            Ink.Box(scaleRoot.transform, new Vector3(0, 4f, 0), new Vector3(0.18f, 8f, 0.18f), pole);
            for (int m = 1; m <= 8; m++) Ink.Box(scaleRoot.transform, new Vector3(0, m - 0.03f, 0), new Vector3(m % 4 == 0 ? 1.4f : 0.8f, 0.07f, 0.8f), m % 2 == 0 ? tickA : tickB);
        }

        public static readonly Vector3 PolePos = new Vector3(11f, 0f, 0f);

        // A sphere seen from inside, so it covers the sky: the ink pass draws its night skyline only where nothing is drawn.
        static void Dome(Transform parent, float radius, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "backdrop"; go.transform.SetParent(parent, false); go.transform.localScale = Vector3.one * radius * 2f;
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            var mesh = Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            var tris = mesh.triangles; for (int i = 0; i < tris.Length; i += 3) { int t = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = t; }
            var nrm = mesh.normals; for (int i = 0; i < nrm.Length; i++) nrm[i] = -nrm[i];
            mesh.triangles = tris; mesh.normals = nrm;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }

        static GameObject Disc(Transform parent, string name, float diameter, float height, float centreY, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            go.transform.localPosition = new Vector3(0, centreY, 0);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
            return go;
        }

        static void Line(Transform parent, Material m, float width, params Vector3[] pts)
        {
            var lr = new GameObject("line").AddComponent<LineRenderer>();
            lr.transform.SetParent(parent, false);
            lr.sharedMaterial = m; lr.useWorldSpace = false; lr.positionCount = pts.Length; lr.SetPositions(pts);
            lr.widthMultiplier = width; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
        }

        // ---- selection
        void ClearShown()
        {
            Anim.Despawn();
            if (partGo != null) Destroy(partGo);
            partGo = null; Stats = default; Native = default;
        }

        // Show an asset. The camera is put on its front 3/4 and the rig starts facing +Z with its legs and torso already there, so
        // nothing turns round. The current clip carries over when the new rig has one of the same name.
        public void Select(int i)
        {
            string keep = Entries != null && Anim.Spawned ? Anim.CurrentClip.Name : null;
            Selected = (i % Entries.Count + Entries.Count) % Entries.Count;
            ClearShown();
            var e = Entries[Selected];
            Transform root = null;
            if (e.Assembled)
            {
                Anim.Kind = e.Rig; Anim.Elite = e.Elite; Anim.ClipIndex = 0;
                Anim.Spawn(Vector3.zero, Camera);
                Anim.Turn = 0f;
                if (keep != null) { var cl = Anim.Clips; for (int c = 0; c < cl.Length; c++) if (cl[c].Name == keep) { Anim.ClipIndex = c; break; } }
                Anim.Tick(0f);
                root = Anim.Root.transform;
            }
            else
            {
                partGo = ShowroomCatalogue.MakePart(e, PedestalTop, out var asset);
                if (asset != null) Native = ShowroomCatalogue.MeasureNative(asset);
                if (partGo != null) root = partGo.transform;
            }
            if (root != null) Stats = ShowroomCatalogue.Measure(root.gameObject);
            Frame();
            Cam.Yaw = FrontYaw;
            Ui?.RebuildClips(Anim.Clips, e.Animated);
            Status = e.Name;
            if (Ui != null && Ui.AssetRows.Count > Selected) Ui.Assets.ScrollTo(Ui.AssetRows[Selected]);
        }

        void Frame()
        {
            var b = Stats.Ok ? Stats.Bounds : new Bounds(new Vector3(0, 4, 0), Vector3.one * 8f);
            // the Warden walks a 40 m circle round the pedestal: frame the whole walk, not where it stands at t = 0
            var e = Entries[Selected];
            if (e.Assembled && e.Rig == LabAnim.RigKind.Warden) { float w = 2f * (LabAnim.WardenCircleR + 14f); b.Encapsulate(new Bounds(new Vector3(0f, b.center.y, 0f), new Vector3(w, b.size.y, w))); }
            float d = Mathf.Max(10f, b.size.magnitude / (2f * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1.15f);
            Cam.SetFocus(b.center, d);
        }

        public void SelectClip(int i)
        {
            if (!Entries[Selected].Animated) return;
            int n = Anim.Clips.Length;
            Anim.ClipIndex = (i % n + n) % n; Anim.ClipTime = 0;
            Ui.Clips.ScrollTo(Ui.ClipRows[Anim.ClipIndex]);
        }

        public void TogglePlay() { if (Anim.Playing) Anim.Playing = false; else Anim.Play(); }

        // Tripo meshes on or off is for the assembled rigs; a single mesh part is the same either way.
        public void ToggleTripo() { if (Entries[Selected].Animated) SetTripo(!TripoKit.Enabled); }

        public void SetTripo(bool on)
        {
            TripoKit.Set(on);
            if (Entries[Selected].Animated && Anim.Root != null) Stats = ShowroomCatalogue.Measure(Anim.Root);
        }

        public void ToggleNote() { if (NoteOpen) NoteOpen = false; else FeedbackModal.Begin(); }   // the Note button: the shared card (F2 opens it too)

        // ---- per frame
        void Update()
        {
            var k = Keyboard.current; var mouse = Mouse.current;
            if (mouse != null)
            {
                var pos = mouse.position.ReadValue();
                bool down = mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
                bool held = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
                if (down || !held) uiOwnsPointer = Ui.OverUi(pos);        // a drag belongs to whoever it started on
            }
            bool typing = Ui.Typing;
            if (!Busy) { var want = FeedbackModal.Capturing ? DisplayStyle.None : DisplayStyle.Flex; if (Ui.Root.style.display != want) Ui.Root.style.display = want; }   // the shared card's screenshot is of the asset, not the menu
            Cam.PointerOverUi = uiOwnsPointer; Cam.KeysBlocked = typing || NoteOpen || FeedbackModal.OwnsKeys;
            if (k != null)
            {
                if (WantsShot(k)) RequestShot();   // F11 (F12 is the Sandbox's sound key: one key table, kr0 2026-12-09)
                if (WantsSandbox(k)) OpenSandbox();   // F6 like every tool scene; F10 still works
                if (NoteOpen && k.escapeKey.wasPressedThisFrame && !FeedbackModal.OwnsKeys) NoteOpen = false;
                if (!typing && !NoteOpen && !FeedbackModal.OwnsKeys)
                {
                    if (k.upArrowKey.wasPressedThisFrame) Select(Selected - 1);
                    if (k.downArrowKey.wasPressedThisFrame) Select(Selected + 1);
                    if (k.leftArrowKey.wasPressedThisFrame) SelectClip(Anim.ClipIndex - 1);
                    if (k.rightArrowKey.wasPressedThisFrame) SelectClip(Anim.ClipIndex + 1);
                    if (k.spaceKey.wasPressedThisFrame) TogglePlay();
                    if (k.leftBracketKey.wasPressedThisFrame) Anim.Speed = Mathf.Clamp(Anim.Speed / 1.25f, 0.1f, 2f);
                    if (k.rightBracketKey.wasPressedThisFrame) Anim.Speed = Mathf.Clamp(Anim.Speed * 1.25f, 0.1f, 2f);
                    if (k.commaKey.wasPressedThisFrame) Anim.Step(-1);
                    if (k.periodKey.wasPressedThisFrame) Anim.Step(1);
                    if (k.tabKey.wasPressedThisFrame) PanelShown = !PanelShown;
                    if (k.fKey.wasPressedThisFrame) Cam.Refocus();
                    if (k.rKey.wasPressedThisFrame) Cam.AutoRotate = !Cam.AutoRotate;
                    if (k.tKey.wasPressedThisFrame) ToggleTripo();
                }
            }
            if (focusNote && NoteOpen) { Ui.FocusNote(); focusNote = false; }
            gridRoot.SetActive(ShowGrid); scaleRoot.SetActive(ShowScale);
            ApplyRect();
            Anim.Tick(Time.deltaTime);
            Ui.Refresh();
        }

        // The 3D view takes what the panel and the key bar leave: the asset is centred there, not behind the panel.
        void ApplyRect()
        {
            float bar = Ui.PanelScale * ShowroomUi.HelpH / Ui.TargetHeight;
            float left = PanelShown ? ShowroomUi.ColumnFraction : 0f;
            Camera.rect = new Rect(left, bar, 1f - left, 1f - bar);
        }

        /// The Showroom's own keys (kr0 2026-12-09, one key table): screenshot F11, back to the Sandbox F6 (F10 too).
        public const Key ShotKey = Key.F11, BackKey = Key.F6, BackKeyAlt = Key.F10;
        static bool WantsShot(Keyboard k) => k[ShotKey].wasPressedThisFrame;
        static bool WantsSandbox(Keyboard k) => k[BackKey].wasPressedThisFrame || k[BackKeyAlt].wasPressedThisFrame;

        // Leaving for the sandbox: an unsaved note stays as a draft, and asks for a second press first.
        public void OpenSandbox()
        {
            if (!string.IsNullOrEmpty(Draft) && Time.unscaledTime > leaveArmedUntil)
            {
                leaveArmedUntil = Time.unscaledTime + 5f;
                Status = "You have an unsaved note. It is kept as a draft. Press F6 again to leave.";
                return;
            }
            if (!LabScenes.Load(LabScenes.Sandbox)) Status = "The Sandbox scene is missing: run the menu Metr0niks > Build Sandbox Scene, or add it to the build";
        }

        // ---- text for the notes and the panel
        public string InfoText()
        {
            var e = Entries[Selected];
            var files = new System.Collections.Generic.List<string>(); foreach (var f in e.SourceFiles) files.Add(Path.GetFileName(f));
            string s = "Source: " + string.Join(" + ", files);
            if (Stats.Ok) s += $"\n{Stats.Tris:N0} tris, {Stats.Verts:N0} verts, {Size(Stats.Bounds.size)}";
            if (!e.Assembled && Native.Ok) s += $"\nNative {Size(Native.Bounds.size)}, shown at {ShowroomCatalogue.PartFitMetres:0} m";
            return s;
        }

        static string Size(Vector3 s) => string.Format(CultureInfo.InvariantCulture, "{0:0.0} x {1:0.0} x {2:0.0} m", s.x, s.y, s.z);

        public string AnimText()
        {
            var e = Entries[Selected];
            if (!e.Animated || !Anim.Spawned) return "";
            var c = Anim.CurrentClip;
            return $"{Anim.Kind}{(Anim.Elite ? " (elite)" : "")} / {c.Name} at {Anim.ClipTime.ToString("0.00", CultureInfo.InvariantCulture)} s of {c.Length.ToString("0.#", CultureInfo.InvariantCulture)}, "
                + $"speed {Anim.Speed.ToString("0.##", CultureInfo.InvariantCulture)}, turn {Anim.Turn:0}, {(Anim.Playing ? "playing" : "held")}, {(Anim.Loop ? "loop" : "once")}"
                + (!Anim.Playing && !c.Exact ? " (held pose approximate)" : "");
        }

        public string CameraText() => string.Format(CultureInfo.InvariantCulture, "yaw {0:0}, pitch {1:0}, zoom {2:0.0} m, target ({3:0.0}, {4:0.0}, {5:0.0})",
            Mathf.Repeat(Cam.Yaw, 360f), Cam.Pitch, Cam.Distance, Cam.Target.x, Cam.Target.y, Cam.Target.z);

        public LabNote MakeNote(string text)
        {
            var e = Entries[Selected];
            return new LabNote
            {
                When = DateTime.Now, SceneTime = Time.timeSinceLevelLoad, TimeScale = Time.timeScale, Text = text,
                Asset = $"{e.Name} [{e.Source}]", Anim = AnimText(), Camera = CameraText(),
            };
        }

        // ---- screenshots and notes
        public void RequestShot() { if (!Busy) StartCoroutine(Shoot(null)); }

        IEnumerator Shoot(LabNote note)
        {
            Busy = true;
            string file = "showroom-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png";
            Texture2D tex = null;
            Ui.Root.style.display = DisplayStyle.None;                   // the picture is of the asset, not the menu
            try { yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            finally { Ui.Root.style.display = DisplayStyle.Flex; }
            string err = null;
            try
            {
                Directory.CreateDirectory(LabPaths.Shots);
                File.WriteAllBytes(Path.Combine(LabPaths.Shots, file), tex.EncodeToPNG());
                if (note != null) { note.Shot = "shots/" + file; LabNotes.Append(LabPaths.LabDir, note); }
            }
            catch (Exception ex) { Debug.LogError("Showroom capture failed: " + ex); err = ex.Message; }
            if (tex != null) Destroy(tex);
            Busy = false;
            if (err != null) Status = (note != null ? "Note NOT saved (text kept): " : "Screenshot failed: ") + err;
            else { Status = note != null ? "Note saved with a screenshot" : "Saved shots/" + file; if (note != null) { Draft = ""; Ui.SetNote(""); NoteOpen = false; } }
        }

        public void SaveNote()
        {
            var n = MakeNote((Draft ?? "").Trim());
            if (WithShot) { if (!Busy) StartCoroutine(Shoot(n)); return; }
            try { LabNotes.Append(LabPaths.LabDir, n); Status = "Note saved"; Draft = ""; Ui.SetNote(""); NoteOpen = false; }
            catch (Exception ex) { Debug.LogError("Showroom note failed: " + ex); Status = "Note NOT saved (text kept): " + ex.Message; }
        }

        // The whole menu drawn over the 3D view at a given size, saved as a PNG (for review and tests): the panel is drawn to its own
        // RenderTexture, the camera to another, and the two are laid together here.
        public IEnumerator CaptureComposite(int w, int h, string path)
        {
            var camRt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); var uiRt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
            var ps = Ui.Settings;
            ps.targetTexture = uiRt; ps.clearColor = true; ps.colorClearValue = new Color(0, 0, 0, 0);
            Camera.targetTexture = camRt;
            for (int i = 0; i < 6; i++) yield return null;
            var prev = RenderTexture.active;
            var cam = Read(camRt, w, h); var ui = Read(uiRt, w, h);
            RenderTexture.active = prev;
            var cp = cam.GetPixels32(); var up = ui.GetPixels32();
            for (int i = 0; i < cp.Length; i++)
            {
                var u = up[i]; float a = u.a / 255f;
                cp[i] = new Color32((byte)Mathf.Min(255, u.r + cp[i].r * (1f - a)), (byte)Mathf.Min(255, u.g + cp[i].g * (1f - a)), (byte)Mathf.Min(255, u.b + cp[i].b * (1f - a)), 255);
            }
            cam.SetPixels32(cp); cam.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, cam.EncodeToPNG());
            Destroy(cam); Destroy(ui);
            ps.targetTexture = null; ps.clearColor = false; Camera.targetTexture = null;
            camRt.Release(); uiRt.Release(); Destroy(camRt); Destroy(uiRt);
            yield return null;
        }

        static Texture2D Read(RenderTexture rt, int w, int h)
        {
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            return t;
        }
    }
}
