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

namespace Hardlight.Lab
{
    // The Showroom: a plain stage (no district, no raid, no runner) for looking at the game's assets and their animations in
    // the game's own ink look. It builds everything itself on Awake, like HlRunner does; the scene file holds just this object.
    public sealed class ShowroomApp : MonoBehaviour
    {
        public static ShowroomApp Instance { get; private set; }

        public List<ShowEntry> Entries { get; private set; }
        public int Selected { get; private set; }
        public readonly LabAnim Anim = new LabAnim();
        public ShowroomCamera Cam { get; private set; }
        public Camera Camera { get; private set; }
        public ShowStats Stats { get; private set; }
        public ShowStats Native { get; private set; }
        public bool PanelShown = true, NoteOpen, FullHelp, WithShot = true, ShowGrid = true, ShowScale = true;
        public string Status = ""; public int OnGuiCalls;
        public const float PanelW = 400f, BarH = 30f, PedestalTop = 0.15f;

        GameObject partGo, gridRoot, scaleRoot;
        Material outlineMat; HlInkPass pass;
        bool hideGui;
        string noteText = "";
        Vector2 scroll;
        float focusNote;

        // ---- build
        void Awake()
        {
            Instance = this;
            BuildLook();
            BuildStage();
            Entries = ShowroomCatalogue.Build();
            Anim.DrawPedestal = false;
            Select(0);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            if (outlineMat != null) CoreUtils.Destroy(outlineMat);
            Anim.Despawn();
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

        public void Select(int i)
        {
            Selected = (i % Entries.Count + Entries.Count) % Entries.Count;
            ClearShown();
            var e = Entries[Selected];
            Transform root = null;
            if (e.Assembled)
            {
                Anim.Kind = e.Rig; Anim.Elite = e.Elite; Anim.ClipIndex = 0;
                Anim.Spawn(Vector3.zero, Camera);
                Anim.Turn = 180f;                                  // facing the camera's start side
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
            Status = e.Name;
        }

        void Frame()
        {
            var b = Stats.Ok ? Stats.Bounds : new Bounds(new Vector3(0, 4, 0), Vector3.one * 8f);
            float d = Mathf.Max(10f, b.size.magnitude / (2f * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1.15f);
            Cam.SetFocus(b.center, d);
        }

        public void SelectClip(int i)
        {
            if (!Entries[Selected].Animated) return;
            int n = Anim.Clips.Length;
            Anim.ClipIndex = (i % n + n) % n; Anim.ClipTime = 0; Anim.Playing = true;
        }

        public void SetTripo(bool on)
        {
            TripoKit.Set(on);
            if (Entries[Selected].Animated && Anim.Root != null) Stats = ShowroomCatalogue.Measure(Anim.Root);
        }

        // ---- per frame
        void Update()
        {
            var k = Keyboard.current; var mouse = Mouse.current;
            float sc = LabUi.Scale(Screen.height);
            bool overUi = false;
            if (mouse != null)
            {
                var p = mouse.position.ReadValue();
                overUi = (PanelShown && p.x < PanelW * sc) || p.y < BarH * sc || NoteOpen;
            }
            Cam.PointerOverUi = overUi; Cam.KeysBlocked = NoteOpen;
            if (k != null)
            {
                if (k.f2Key.wasPressedThisFrame) { NoteOpen = !NoteOpen; focusNote = NoteOpen ? 1 : 0; }
                if (k.f12Key.wasPressedThisFrame && !hideGui) StartCoroutine(Shoot(null));
                if (k.f10Key.wasPressedThisFrame) OpenSandbox();
                if (!NoteOpen)
                {
                    if (k.upArrowKey.wasPressedThisFrame) Select(Selected - 1);
                    if (k.downArrowKey.wasPressedThisFrame) Select(Selected + 1);
                    if (k.leftArrowKey.wasPressedThisFrame) SelectClip(Anim.ClipIndex - 1);
                    if (k.rightArrowKey.wasPressedThisFrame) SelectClip(Anim.ClipIndex + 1);
                    if (k.spaceKey.wasPressedThisFrame) { if (Anim.Playing) Anim.Playing = false; else Anim.Playing = true; }
                    if (k.leftBracketKey.wasPressedThisFrame) Anim.Speed = Mathf.Clamp(Anim.Speed / 1.25f, 0.1f, 2f);
                    if (k.rightBracketKey.wasPressedThisFrame) Anim.Speed = Mathf.Clamp(Anim.Speed * 1.25f, 0.1f, 2f);
                    if (k.commaKey.wasPressedThisFrame) Anim.Step(-1);
                    if (k.periodKey.wasPressedThisFrame) Anim.Step(1);
                    if (k.tabKey.wasPressedThisFrame) PanelShown = !PanelShown;
                    if (k.hKey.wasPressedThisFrame) FullHelp = !FullHelp;
                    if (k.fKey.wasPressedThisFrame) Cam.Refocus();
                    if (k.rKey.wasPressedThisFrame) Cam.AutoRotate = !Cam.AutoRotate;
                    if (k.tKey.wasPressedThisFrame) SetTripo(!TripoKit.Enabled);
                }
                else if (k.escapeKey.wasPressedThisFrame) NoteOpen = false;
            }
            gridRoot.SetActive(ShowGrid); scaleRoot.SetActive(ShowScale);
            Anim.Tick(Time.deltaTime);
        }

        public void OpenSandbox()
        {
            if (!LabScenes.Load(LabScenes.Sandbox)) Status = "The combat sandbox scene is missing: run the menu Hardlight > Build Lab Scene, or add it to the build";
        }

        // ---- text for the notes and the panel
        public string AnimText()
        {
            var e = Entries[Selected];
            if (!e.Animated || !Anim.Spawned) return "";
            var c = Anim.CurrentClip;
            return $"{Anim.Kind}{(Anim.Elite ? " (elite)" : "")} / {c.Name} at {Anim.ClipTime.ToString("0.00", CultureInfo.InvariantCulture)} s of {c.Length.ToString("0.#", CultureInfo.InvariantCulture)}, "
                + $"speed {Anim.Speed.ToString("0.##", CultureInfo.InvariantCulture)}, turn {Anim.Turn:0}, {(Anim.Playing ? "playing" : "held")}, {(Anim.Loop ? "loop" : "once")}";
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
        IEnumerator Shoot(LabNote note)
        {
            string file = "showroom-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png";
            Texture2D tex = null;
            try { hideGui = true; yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture(); }
            finally { hideGui = false; }
            string err = null;
            try
            {
                Directory.CreateDirectory(LabPaths.Shots);
                File.WriteAllBytes(Path.Combine(LabPaths.Shots, file), tex.EncodeToPNG());
                if (note != null) { note.Shot = "shots/" + file; LabNotes.Append(LabPaths.LabDir, note); }
            }
            catch (Exception ex) { Debug.LogError("Showroom capture failed: " + ex); err = ex.Message; }
            if (tex != null) Destroy(tex);
            if (err != null) Status = (note != null ? "Note NOT saved (text kept): " : "Screenshot failed: ") + err;
            else { Status = note != null ? "Note saved with a screenshot" : "Saved shots/" + file; if (note != null) { noteText = ""; NoteOpen = false; } }
        }

        void SaveNote()
        {
            var n = MakeNote(noteText.Trim());
            if (WithShot) { StartCoroutine(Shoot(n)); return; }
            try { LabNotes.Append(LabPaths.LabDir, n); Status = "Note saved"; noteText = ""; NoteOpen = false; }
            catch (Exception ex) { Debug.LogError("Showroom note failed: " + ex); Status = "Note NOT saved (text kept): " + ex.Message; }
        }

        // ---- IMGUI
        void OnGUI()
        {
            OnGuiCalls++;
            if (hideGui || Entries == null) return;
            LabUi.Begin(out float w, out float h);
            if (PanelShown) DrawPanel(new Rect(0, 0, PanelW, h - BarH));
            if (ShowScale) DrawScaleLabels(h);
            if (FullHelp) DrawFullHelp(w, h);
            if (NoteOpen) DrawNote(new Rect(Mathf.Max(PanelShown ? PanelW + 10 : 10, w / 2 - 320), h - BarH - 290, 640, 280));
            GUI.Box(new Rect(0, h - BarH, w, BarH), GUIContent.none, LabUi.Bar);
            GUI.Label(new Rect(0, h - BarH, w, BarH), "H help · Up/Down asset · Left/Right animation · Space play · , . frame · [ ] speed · drag orbit · wheel zoom · F focus · R spin · Tab panel · F2 note · F12 shot · F10 sandbox", LabUi.Help);
        }

        void DrawPanel(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("Metr<color=#ff4f9a>0</color>niks Showroom", LabUi.Heading);
            GUILayout.Label("Hardlight assets, as the game draws them. No raid, no enemies.", LabUi.Small);

            GUILayout.Label("ASSETS", LabUi.Heading);
            for (int i = 0; i < Entries.Count; i++) if (LabUi.Select(i == Selected, Entries[i].Name)) Select(i);
            var e = Entries[Selected];
            GUILayout.Space(6);
            GUILayout.Label("<b>" + e.Name + "</b>", GUI.skin.label);
            GUILayout.Label("Source: " + e.Source, LabUi.Small);
            if (Stats.Ok)
                GUILayout.Label($"Visible: {Stats.Tris:N0} triangles, {Stats.Verts:N0} vertices\nSize shown: {Size(Stats.Bounds.size)}", LabUi.Small);
            if (!e.Assembled && Native.Ok)
                GUILayout.Label($"Native mesh: {Native.Tris:N0} triangles, {Native.Verts:N0} vertices, {Size(Native.Bounds.size)} (shown scaled to {ShowroomCatalogue.PartFitMetres:0} m)", LabUi.Small);

            GUILayout.Label("ANIMATIONS", LabUi.Heading);
            if (!e.Animated) GUILayout.Label("This is one static mesh. Pick one of the first four entries to see animation.", LabUi.Small);
            else DrawAnim();

            GUILayout.Label("VIEW", LabUi.Heading);
            Cam.AutoRotate = LabUi.Check(Cam.AutoRotate, "Auto-rotate (R)");
            bool tripo = LabUi.Check(TripoKit.Enabled, "Tripo meshes (T); off shows the primitive rigs");
            if (tripo != TripoKit.Enabled) SetTripo(tripo);
            ShowGrid = LabUi.Check(ShowGrid, "Grid and rings");
            ShowScale = LabUi.Check(ShowScale, "Scale pole (8 m, a tick a metre)");
            if (GUILayout.Button("Refocus (F)")) Cam.Refocus();
            GUILayout.Label(CameraText(), LabUi.Small);

            GUILayout.Label("NOTES", LabUi.Heading);
            if (GUILayout.Button("Write a note (F2)")) { NoteOpen = true; focusNote = 1; }
            if (GUILayout.Button("Screenshot (F12)") && !hideGui) StartCoroutine(Shoot(null));
            if (GUILayout.Button("Combat sandbox (F10)")) OpenSandbox();
            if (Status.Length > 0) GUILayout.Label(Status, LabUi.Small);
            GUILayout.Space(12);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawAnim()
        {
            var clips = Anim.Clips;
            for (int i = 0; i < clips.Length; i++) if (LabUi.Select(i == Anim.ClipIndex, clips[i].Name)) SelectClip(i);
            GUILayout.Space(4);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Anim.Playing ? "Pause (Space)" : "Play (Space)")) Anim.Playing = !Anim.Playing;
            if (GUILayout.Button("< frame")) Anim.Step(-1);
            if (GUILayout.Button("frame >")) Anim.Step(1);
            GUILayout.EndHorizontal();
            Anim.Loop = LabUi.Check(Anim.Loop, "Loop");
            var c = Anim.CurrentClip;
            GUILayout.Label($"Time {Anim.ClipTime:0.00} / {c.Length:0.#} s" + (Anim.Playing ? "" : "   (held)"), GUI.skin.label);
            float t = GUILayout.HorizontalSlider(Anim.ClipTime, 0f, c.Length - 0.001f);
            if (!Mathf.Approximately(t, Anim.ClipTime)) Anim.Hold(t);
            GUILayout.Label($"Speed {Anim.Speed:0.##}x   ([ ] to change)", GUI.skin.label);
            Anim.Speed = GUILayout.HorizontalSlider(Anim.Speed, 0.1f, 2f);
            GUILayout.Label($"Turn {Anim.Turn:0} degrees", GUI.skin.label);
            Anim.Turn = GUILayout.HorizontalSlider(Anim.Turn, 0f, 360f);
        }

        static string Size(Vector3 s) => string.Format(CultureInfo.InvariantCulture, "{0:0.0} x {1:0.0} x {2:0.0} m", s.x, s.y, s.z);

        void DrawNote(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.Label($"Note on <b>{Entries[Selected].Name}</b>\n{AnimText()}", LabUi.Small);
            GUI.SetNextControlName("note");
            noteText = GUILayout.TextArea(noteText, GUILayout.Height(120));
            if (focusNote > 0) { GUI.FocusControl("note"); focusNote = 0; }
            WithShot = LabUi.Check(WithShot, "Include a screenshot");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save to feedback/human/lab")) SaveNote();
            if (GUILayout.Button("Cancel (Esc)")) NoteOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void DrawFullHelp(float w, float h)
        {
            var r = new Rect(PanelShown ? PanelW + 20 : 20, 20, 520, 340);
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.Label("Showroom keys", LabUi.Heading);
            GUILayout.Label("Mouse: drag (left or right) orbits, wheel zooms, middle drag pans.\nW A S D move the view, Q and E down and up, F refocuses on the asset.\n"
                + "Up and Down pick the asset. Left and Right pick the animation. Space plays or holds. Comma and period step one frame (1/30 s). [ and ] change speed.\n"
                + "R toggles auto-rotate, T toggles Tripo meshes, Tab hides the panel, H closes this.\nF2 writes a note, F12 saves a screenshot, F10 opens the combat sandbox.", GUI.skin.label);
            GUILayout.EndArea();
        }

        // 1, 2, 4 and 8 m on the pole
        void DrawScaleLabels(float h)
        {
            float k = LabUi.Scale(Screen.height);
            foreach (int m in new[] { 1, 2, 4, 8 })
            {
                var sp = Camera.WorldToScreenPoint(PolePos + new Vector3(0.9f, m, 0));
                if (sp.z <= 0) continue;
                GUI.Label(new Rect(sp.x / k, h - sp.y / k - 12, 140, 26), m + " m", LabUi.Small);
            }
        }
    }
}
