using System.Collections.Generic;
using System.Linq;
using System.Text;
using Metr0niks.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Metr0niks
{
    // Boots a match and runs it: samples input, steps the sim at a fixed 60 Hz, feeds events to the
    // effects and HUD, and drives the dimetric camera. Drop it on an empty GameObject in any scene.
    public sealed class GameRunner : MonoBehaviour
    {
        public int Seed = 4;
        public int LookIndex;
        public ModelStyle Style = ModelStyle.Blocky;
        public float CameraSize = 7.5f, CameraDistance = 60;

        public Match Match { get; private set; }
        // when set (by tests or the CLI), replaces keyboard and mouse
        public MechInput? ScriptedInput;

        Camera cam; Light sun;
        WorldView worldView; EntityViews ents; Fx fx; Hud hud;
        Material voxelMat, groundMat;
        float acc; Vector3 camPos; bool paused;

        void Start()
        {
            Application.targetFrameRate = 120;
            var shader = Shader.Find("Metr0niks/Voxel");
            voxelMat = new Material(shader) { name = "voxel (look)" };
            groundMat = new Material(shader) { name = "street (look)" };
            Models.Mat = voxelMat;

            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); }
            cam.orthographic = true; cam.orthographicSize = CameraSize; cam.nearClipPlane = .3f; cam.farClipPlane = 200;
            cam.transform.rotation = Quaternion.Euler(30, 315, 0);
            var camData = cam.GetUniversalAdditionalCameraData(); camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            sun = FindFirstObjectByType<Light>();
            if (sun == null || sun.type != LightType.Directional) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.shadows = LightShadows.Soft;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = 110;

            worldView = new GameObject("world").AddComponent<WorldView>();
            ents = new GameObject("entities").AddComponent<EntityViews>();
            fx = new GameObject("fx").AddComponent<Fx>();
            hud = gameObject.AddComponent<Hud>();
            fx.Init(voxelMat);
            fx.Micro = new MicroDebris();
            NewMatch(Seed);
            ApplyLook(LookIndex);
        }

        public void NewMatch(int seed)
        {
            Seed = seed;
            Match = new Match(seed);
            worldView.VoxelScale = Looks.All[LookIndex].VoxelScale;
            worldView.Micro = Looks.All[LookIndex].Micro > 0;
            worldView.Init(Match.World, voxelMat, groundMat);
            ents.Style = Style; ents.Init();
            hud.Match = Match; hud.Cam = cam; hud.Clear(); hud.StyleName = Style.ToString();
            var p = Match.Players[0];
            camPos = Coords.U(p.X, p.Y, 0);
            acc = 0;
        }

        public void ApplyLook(int i)
        {
            LookIndex = (i % Looks.All.Length + Looks.All.Length) % Looks.All.Length;
            var l = Looks.All[LookIndex];
            Looks.Apply(l, voxelMat, groundMat, sun, cam, CameraDistance);
            fx.Amount = l.Particles;
            fx.MicroOn = l.Micro > 0; fx.Micro.SetAmbient(l.Ambient); if (!fx.MicroOn) fx.Micro.Clear();
            bool micro = l.Micro > 0;
            if (!Mathf.Approximately(worldView.VoxelScale, l.VoxelScale) || worldView.Micro != micro) { worldView.VoxelScale = l.VoxelScale; worldView.Micro = micro; worldView.MarkAllDirty(); }
            // a look can ask for a mech style (Grime Micro asks for Micro); leaving it puts the Micro style back to Blocky
            if (ents != null)
            {
                if (l.Style.HasValue && Style != l.Style.Value) SetStyle(l.Style.Value);
                else if (!l.Style.HasValue && Style == ModelStyle.Micro) SetStyle(ModelStyle.Blocky);
            }
            hud.LookName = l.Name;
        }

        public void SetStyle(ModelStyle s) { Style = s; ents.Restyle(s); hud.StyleName = s.ToString(); }

        MechInput SampleInput()
        {
            var inp = new MechInput();
            var kb = Keyboard.current; var mouse = Mouse.current;
            var p = Match.Players[0];
            inp.Ax = p.Ax; inp.Ay = p.Ay; inp.Az = p.Az;
            if (kb != null)
            {
                if (kb.wKey.isPressed) inp.Keys |= MechInput.W;
                if (kb.aKey.isPressed) inp.Keys |= MechInput.A;
                if (kb.sKey.isPressed) inp.Keys |= MechInput.S;
                if (kb.dKey.isPressed) inp.Keys |= MechInput.D;
                if (kb.spaceKey.isPressed) inp.Keys |= MechInput.Dash;
                if (kb.qKey.isPressed) inp.Keys |= MechInput.Q;
            }
            if (mouse != null)
            {
                inp.L = mouse.leftButton.isPressed; inp.R = mouse.rightButton.isPressed;
                Aim(mouse.position.ReadValue(), ref inp);
            }
            return inp;
        }

        // A scripted pilot for demos and captures (F9): closes on the nearest enemy, fires, lands Perfect
        // pile-bunker hits up close, lobs the mortar at range and backs off when hot. Like sim.js's pilot.js.
        public bool Autopilot;
        int autoHold;
        MechInput AutoInput()
        {
            var p = Match.Players[0]; var inp = new MechInput { Ax = p.Ax, Ay = p.Ay, Az = .6f };
            Enemy t = null; float bd = 1e9f;
            foreach (var b in Match.Bots) { if (b.Dropping) continue; float d = (b.X - p.X) * (b.X - p.X) + (b.Y - p.Y) * (b.Y - p.Y); if (d < bd) { bd = d; t = b; } }
            if (t == null)
            {
                Pod pod = null; foreach (var o in Match.Pods) if (o.Landed) pod = o;
                if (pod != null) Steer(ref inp, p, pod.X - p.X, pod.Y - p.Y);
                return inp;
            }
            float dist = Mathf.Sqrt(bd);
            inp.Ax = t.X; inp.Ay = t.Y; inp.Az = t.Z + t.H * .6f;
            bool full = p.Atb >= Match.T.AtbFill && p.Retract <= 0 && p.Over <= 0;
            if (p.Ring >= 0) inp.R = p.Ring < Match.T.RingDuration;   // hold until the ring meets the target
            else if (full && dist < 1.8f && t.Z < .5f) inp.R = true;
            if (full && dist > 2.5f && t.Z < .5f) Steer(ref inp, p, t.X - p.X, t.Y - p.Y);
            else if (dist > 7) Steer(ref inp, p, t.X - p.X, t.Y - p.Y);
            else if (dist < 3.5f && !full) Steer(ref inp, p, p.X - t.X, p.Y - t.Y);
            inp.L = p.Heat < 80 && p.Over <= 0 && dist < 12;
            if (p.Sq <= 0 && dist > 5 && dist < 13 && (autoHold++ % 30) == 0) inp.Keys |= MechInput.Q;
            return inp;
        }

        static void Steer(ref MechInput inp, Mech p, float dx, float dy)
        {
            // world direction to screen-relative keys: W is (-1,-1), D is (+1,-1)
            float up = -(dx + dy), right = dx - dy;
            if (up > .3f) inp.Keys |= MechInput.W; if (up < -.3f) inp.Keys |= MechInput.S;
            if (right > .3f) inp.Keys |= MechInput.D; if (right < -.3f) inp.Keys |= MechInput.A;
        }

        // Aim point under the cursor: snap to an enemy within 40 px, otherwise the first voxel the ray meets.
        void Aim(Vector2 screen, ref MechInput inp)
        {
            float best = 40 * Screen.height / 1080f;
            foreach (var b in Match.Bots)
            {
                if (b.Dropping) continue;
                var sp = cam.WorldToScreenPoint(Coords.U(b.X, b.Y, b.Z + b.H * .6f));
                float d = Vector2.Distance(sp, screen);
                if (d < best) { best = d; inp.Ax = b.X; inp.Ay = b.Y; inp.Az = b.Z + b.H * .6f; }
            }
            if (best < 40 * Screen.height / 1080f) return;
            var ray = cam.ScreenPointToRay(screen);
            var o = Coords.Sim(ray.origin); var d3 = Coords.Sim(ray.direction);
            if (Match.World.Raycast(o.x, o.y, o.z, d3.x, d3.y, d3.z, 400, out float hx, out float hy, out float hz))
            { inp.Ax = hx; inp.Ay = hy; inp.Az = hz < .05f ? .6f : hz; }
        }

        void Update()
        {
            if (Match == null) return;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) ApplyLook(0);
                if (kb.digit2Key.wasPressedThisFrame) ApplyLook(1);
                if (kb.digit3Key.wasPressedThisFrame) ApplyLook(2);
                if (kb.digit4Key.wasPressedThisFrame) ApplyLook(3);
                if (kb.digit5Key.wasPressedThisFrame) ApplyLook(4);
                if (kb.tabKey.wasPressedThisFrame) SetStyle((ModelStyle)(((int)Style + 1) % 4));
                if (kb.enterKey.wasPressedThisFrame) NewMatch(Seed + 1);
                if (kb.pKey.wasPressedThisFrame) paused = !paused;
                if (kb.hKey.wasPressedThisFrame) hud.ShowHelp = !hud.ShowHelp;
                if (kb.f9Key.wasPressedThisFrame) Autopilot = !Autopilot;
            }
            hud.Paused = paused;
            if (!paused)
            {
                acc += Mathf.Min(Time.deltaTime, .1f);
                int steps = 0;
                while (acc >= Match.Dt && steps < 6)
                {
                    Match.SetInput(0, ScriptedInput ?? (Autopilot ? AutoInput() : SampleInput()));
                    Match.Step(); acc -= Match.Dt; steps++;
                    Drain();
                }
            }
            worldView.Tick();
            ents.Tick(Match, acc / Match.Dt);
            Follow();
            Measuring();
        }

        // ---- measurement hook (eval / CLI): numbers for the Grime Micro budget ----
        public string MeasureResult = "";
        int measureLeft; readonly List<float> frameMs = new List<float>(); int measurePeakDebris; bool measureWasAuto; int measureVsync;

        // Puts a fresh match at the start of `wave` (the same hand-off BeginWave does), turns the autopilot on and
        // records `frames` frames of unscaled delta time (vsync off). MeasureResult is filled when done.
        public void BeginMeasure(int seed, int wave, int frames)
        {
            NewMatch(seed);
            for (int i = 0; i < 4000 && Match.State != MatchState.Play; i++) { Match.Step(); Match.Events.Clear(); }
            typeof(Match).GetMethod("BeginWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(Match, new object[] { wave });
            measureWasAuto = Autopilot; Autopilot = true;
            measureVsync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            frameMs.Clear(); worldView.RebuildMs.Clear(); worldView.Record = true; measurePeakDebris = 0;
            MeasureResult = ""; measureLeft = frames + 20;   // the first 20 frames warm up and are not counted
        }

        void Measuring()
        {
            if (measureLeft <= 0) return;
            if (fx.Micro != null) measurePeakDebris = Mathf.Max(measurePeakDebris, fx.Micro.Live);
            frameMs.Add(Time.unscaledDeltaTime * 1000f);
            if (--measureLeft > 0) return;
            frameMs.RemoveRange(0, Mathf.Min(20, frameMs.Count));
            worldView.Record = false; QualitySettings.vSyncCount = measureVsync; Application.targetFrameRate = 120; Autopilot = measureWasAuto;
            var sorted = frameMs.OrderBy(x => x).ToList();
            var rb = worldView.RebuildMs.OrderBy(x => x).ToList();
            var sb = new StringBuilder();
            sb.Append("look=" + Looks.All[LookIndex].Name + " wave=" + Match.Run.Wave + " seed=" + Match.Seed + " frames=" + frameMs.Count + " res=" + Screen.width + "x" + Screen.height);
            sb.Append(" fps=" + (1000f / frameMs.Average()).ToString("F1") + " ms_mean=" + frameMs.Average().ToString("F2") + " ms_median=" + sorted[sorted.Count / 2].ToString("F2") + " ms_p99=" + sorted[(int)(sorted.Count * .99f)].ToString("F2"));
            sb.Append(" rebuilds=" + rb.Count + (rb.Count > 0 ? " rebuild_ms_median=" + rb[rb.Count / 2].ToString("F3") + " rebuild_ms_max=" + rb[rb.Count - 1].ToString("F3") : ""));
            sb.Append(" debris_peak=" + measurePeakDebris + " bots=" + Match.Bots.Count);
            MeasureResult = sb.ToString();
            Debug.Log("[measure] " + MeasureResult);
        }

        // Triangles and vertices over every MeshFilter, split into the world (chunks, falling clusters, street) and the rigs.
        public string MeshReport()
        {
            int wt = 0, wv = 0, rt = 0, rv = 0, rigs = 0;
            foreach (var mf in worldView.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh != null) { wt += (int)(mf.sharedMesh.GetIndexCount(0) / 3); wv += mf.sharedMesh.vertexCount; }
            foreach (var mf in ents.GetComponentsInChildren<MeshFilter>()) if (mf.gameObject.activeInHierarchy && mf.sharedMesh != null && mf.sharedMesh != MeshKit.Cube) { rt += (int)(mf.sharedMesh.GetIndexCount(0) / 3); rv += mf.sharedMesh.vertexCount; }
            foreach (Transform c in ents.transform) if (c.name != "shots" && c.name != "scrap" && c.name != "line") rigs++;
            return "look=" + Looks.All[LookIndex].Name + " style=" + Style + " world_tris=" + wt + " world_verts=" + wv + " rig_tris=" + rt + " rig_verts=" + rv + " rig_roots=" + rigs;
        }

        void Drain()
        {
            foreach (var e in Match.Events)
            {
                var pos = Coords.U(e.X, e.Y, e.Z);
                switch (e.Kind)
                {
                    case Ev.Sparks: fx.Sparks(pos, e.A, Coords.C(e.Color)); break;
                    case Ev.Smoke: fx.Smoke(pos, e.A, Coords.C(e.Color)); break;
                    case Ev.Debris: fx.CellBreak(pos, e.A, Coords.C(e.Color)); break;
                    case Ev.ClusterLand: fx.CollapseLand(pos, new Color(.55f, .5f, .45f)); break;
                }
                hud.OnEvent(e);
            }
            Match.Events.Clear();
        }

        void Follow()
        {
            var p = Match.Players[0];
            var target = Coords.U(p.X, p.Y, 0);
            // lead the camera a little toward the aim point, as the browser prototype does
            var aim = Coords.U(p.Ax, p.Ay, 0);
            target = Vector3.Lerp(target, aim, .18f);
            camPos = Vector3.Lerp(camPos, target, 1 - Mathf.Exp(-6 * Time.deltaTime));
            Shader.SetGlobalVector("_CutCenter", Coords.U(p.X, p.Y, 1));
            Shader.SetGlobalFloat("_CutRadius", p.Alive ? 2.8f : 0);
            var shake = Random.insideUnitSphere * Match.Shake * .35f;
            cam.transform.position = camPos + shake - cam.transform.forward * CameraDistance;
        }
    }
}
