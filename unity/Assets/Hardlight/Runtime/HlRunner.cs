using System;
using System.Collections.Generic;
using Hardlight.Sim;
using InkPoc.Render;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime
{
    // Hardlight Raid's one scene object. Builds the night ink look (InkPoc's InkLook and Volume), the district, the
    // mech and enemy views, the chase camera and the HUD; runs the sim at a fixed 60 Hz with interpolation; drains its
    // events to the views (and to SimEvent, for the juicer's feel layer); shows the title card, then the end panel
    // with Restart. F9 autopilot; ScriptedInput drives player 1 from tests.
    public sealed class HlRunner : MonoBehaviour
    {
        public static HlRunner Instance { get; private set; }
        public int Seed = HlTune.Seed;
        public bool Autopilot;
        public bool SkipTitle;                     // tests and captures start straight in the raid
        public PilotInput? ScriptedInput;          // overrides the devices for player 1 while set
        public bool Paused;                        // the sim stands still (the title card, a menu, pause, or a test)
        public bool LoopMode = true;               // M2: HlGame runs title, garage, raid, report; off = M1's title card and end panel
        public bool CameraFree;                    // the chase camera stands down (title and garage cameras)
        public HlGame Game { get; private set; }

        public Raid Raid { get; private set; }
        public InputLog Log { get; private set; }
        public event Action<HlEvent> SimEvent;      // every sim event, after the plain views have seen it
        public float Alpha { get; private set; }
        public ChaseCamera Chase { get; private set; }
        public DistrictView DistrictView { get; private set; }
        public ActorViews Actors { get; private set; }
        public HlHud Hud { get; private set; }
        public HlInput Input { get; private set; }
        public Camera Cam { get; private set; }
        public double BuildMs { get; private set; }
        public Feel.HlFeel FeelLayer { get; private set; }
        public NetsightView Net { get; private set; }

        HlAutopilot pilot;
        float acc;
        readonly PilotInput[] inputs = new PilotInput[1];
        readonly List<HlEvent> drained = new List<HlEvent>();

        void Awake()
        {
            Instance = this;
            BuildLook();
            DistrictView = new GameObject("district").AddComponent<DistrictView>();
            DistrictView.transform.SetParent(transform, false);
            Actors = new GameObject("actors").AddComponent<ActorViews>();
            Actors.transform.SetParent(transform, false);
            Chase = gameObject.AddComponent<ChaseCamera>(); Chase.Cam = Cam;
            Net = new GameObject("netsight").AddComponent<NetsightView>();
            Net.transform.SetParent(transform, false);
            Input = new HlInput { Chase = Chase, Net = Net };
            Hud = HlHud.Create(); Hud.transform.SetParent(transform, false);
            Hud.OnRestart = Restart; Hud.OnStart = StartRaid;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                // Built inactive so the UI module gets its actions before it enables: a module made in code may have none,
                // and swapping actions on an enabled module corrupts its action state (Input System errors on Mouse/position).
                var es = new GameObject("EventSystem");
                es.SetActive(false);
                es.AddComponent<EventSystem>();
                var ui = es.AddComponent<InputSystemUIInputModule>();
                if (ui.actionsAsset == null || ui.point == null || ui.point.action == null) ui.AssignDefaultActions();
                es.transform.SetParent(transform, false);
                es.SetActive(true);
            }
            FeelLayer = gameObject.AddComponent<Feel.HlFeel>();   // juicer hook: the feel layer (Runtime/Feel) subscribes to SimEvent
            InkGrade();
            if (LoopMode)
            {
                Restart();
                Paused = true; Hud.ShowTitle(false);
                Game = gameObject.AddComponent<HlGame>();
                return;
            }
            Restart();
            if (SkipTitle || Application.isBatchMode) StartRaid(); else { Paused = true; Hud.ShowTitle(true); }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void BuildLook()
        {
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.3f, 0.29f, 0.48f);
            RenderSettings.fogStartDistance = 90f; RenderSettings.fogEndDistance = 360f;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.32f, 0.32f, 0.47f);
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.transform.rotation = Quaternion.Euler(50f, -38f, 0f);
            moon.type = LightType.Directional; moon.color = new Color(0.86f, 0.86f, 1f); moon.intensity = 1.1f;
            moon.shadows = LightShadows.Soft; moon.shadowStrength = 1f;
            var camGo = new GameObject("HardlightCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color(0.2f, 0.2f, 0.36f);
            Cam.nearClipPlane = 0.5f; Cam.farClipPlane = 900f;
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();
            var look = new GameObject("InkLook").AddComponent<InkLook>();
            look.transform.SetParent(transform, false);
            look.injectPass = true;
            var vol = new GameObject("InkVolume").AddComponent<Volume>();
            vol.transform.SetParent(transform, false);
            vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = InkVolumeFactory.CreateProfile();
        }

        // The ink pass over the feel layer's defaults (it runs after HlLook.Init): the boards' palette is deep indigo
        // darks with magenta haze in the distance, cream light, saturated pink and cyan pools, hatching in the shadow and
        // a heavier brush on the silhouettes. Look only; the sim never reads any of it.
        void InkGrade()
        {
            // look 2 (kr0, 2026-11-02): the boards are a muted overcast day, not night neon. Grey-lavender and slate concrete,
            // cream paper, flat cel shading, heavy black line, neon only as small pastel accents. Fog and sky are a soft haze.
            RenderSettings.fogColor = new Color(0.74f, 0.75f, 0.82f);
            RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 300f;
            RenderSettings.ambientLight = new Color(0.66f, 0.67f, 0.74f);
            Cam.backgroundColor = new Color(0.76f, 0.75f, 0.86f);
            foreach (var l in GetComponentsInChildren<Light>())
                if (l.type == LightType.Directional) { l.color = new Color(1f, 0.95f, 0.86f); l.intensity = 1.2f; }
            var ink = FindAnyObjectByType<InkLook>();
            if (ink != null)
            {
                ink.hatch = 0.4f; ink.hatchPerMetre = 2.8f; ink.hatchColor = new Color(0.34f, 0.33f, 0.46f);
                ink.shadowTint = new Color(0.82f, 0.82f, 0.93f);          // the shadow band is a slightly cooler step of the same colour
                ink.litThreshold = 0.46f; ink.midThreshold = 0.14f; ink.wash = 0.22f;
                ink.paperGrain = 0.1f; ink.paperTint = 0.08f; ink.paperFibre = 0.06f;
                ink.lineColor = new Color(0.05f, 0.04f, 0.09f); ink.lineBoil = 0.55f;
                ink.skyTop = new Color(0.56f, 0.62f, 0.8f); ink.skyBottom = new Color(0.86f, 0.82f, 0.9f);
                ink.Apply();
            }
            var look = FeelLayer != null ? FeelLayer.Look : null;
            if (look != null)
            {
                look.Silhouette = 5.2f; look.Interior = 1.5f; look.InteriorDarkness = 0.92f; look.ThinFrom = 55f;
                look.SkyHaze = new Color(1f, 0.74f, 0.86f, 0.12f);
            }
            var vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.sharedProfile != null)
            {
                var p = vol.sharedProfile;
                if (p.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)) { bloom.threshold.Override(1.5f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.45f); bloom.tint.Override(new Color(1f, 0.88f, 0.95f)); }
                if (p.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments g)) { g.contrast.Override(8f); g.saturation.Override(-8f); g.colorFilter.Override(new Color(1f, 0.99f, 0.98f)); }
                if (p.TryGet(out UnityEngine.Rendering.Universal.Vignette vg)) { vg.intensity.Override(0.2f); vg.color.Override(new Color(0.18f, 0.16f, 0.28f)); }
                if (p.TryGet(out UnityEngine.Rendering.Universal.SplitToning sp)) { sp.shadows.Override(new Color(0.55f, 0.55f, 0.66f)); sp.highlights.Override(new Color(0.62f, 0.6f, 0.56f)); sp.balance.Override(0f); }
            }
        }



        public void Restart() => Restart(null, 1, null);

        // The same, on a given raid seed (the garage's typed seed or this drop-in's roll). The HUD and the report show it.
        public void Restart(Loadout loadout, int level, LevelPlan plan, int seed) { Seed = seed; Restart(loadout, level, plan); }

        // A new raid with player 1's loadout, the level and its plan (M2), on the same district seed.
        public void Restart(Loadout loadout, int level, LevelPlan plan)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Raid = new Raid(Seed, 1, true, HlTune.Seed, HlTune.MechSpeed, loadout != null ? new[] { loadout } : null, level, plan);
            Log = new InputLog(Seed, 1, loadout != null ? new[] { loadout } : null, level, plan);
            pilot = new HlAutopilot(0);
            DistrictView.Init(Raid.District);
            Actors.Init(Raid);
            Net.Init(Raid, DistrictView);
            Net.Cursor = new Vector3(Raid.Mechs[0].X + 20, Raid.Mechs[0].Y, Raid.Mechs[0].Z);
            BuildMs = sw.Elapsed.TotalMilliseconds;
            var m = Raid.Mechs[0];
            Chase.Yaw = m.Aim * Mathf.Rad2Deg; Chase.Pitch = 12f;
            acc = 0; Hud.ShowEnd(null);
            FirstContact = -1; LongestGap = 0; lastSeen = 0; pacingLogged = false;
            if (!Hud.TitleShown) Paused = false;
        }

        public void StartRaid()
        {
            Paused = false;
            Hud.ShowTitle(false);
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
        }

        void Update()
        {
            // A script reload during Play wipes the runner's non-serialized state (the verifier's NullReferenceException at
            // Input.Poll): stop cleanly instead of throwing every frame.
            if (Input == null || Raid == null || Hud == null)
            {
                Debug.LogWarning("Hardlight: scripts reloaded during Play; stop and press Play again.");
                enabled = false; return;
            }
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.f9Key.wasPressedThisFrame) Autopilot = !Autopilot;
                if (!LoopMode && k.rKey.wasPressedThisFrame && Raid.State != RaidState.Playing) Restart();
                if (!LoopMode && Hud.TitleShown && (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)) StartRaid();
            }
            // devices drive the mech only in a live raid: in a menu a click must reach the UI, not lock the cursor
            if (!Paused && !CameraFree) Input.Poll();
            // M3: the overlay is open while player 1 holds Tab (or a script says so); the sim keeps full rate and the mech braces
            bool open = !Paused && !CameraFree && (ScriptedInput.HasValue ? ScriptedInput.Value.Has(PilotInput.Netsight) : Input.NetsightHeld);
            Net.SetOpen(open);
            Chase.Netsight = Mathf.MoveTowards(Chase.Netsight, open ? 1f : 0f, Time.deltaTime / 0.4f);
            if (!Paused && Raid.State == RaidState.Playing)
            {
                acc += Mathf.Min(Time.deltaTime, 0.25f);
                while (acc >= HlTune.Dt && Raid.State == RaidState.Playing) { StepOnce(); acc -= HlTune.Dt; }
            }
            Alpha = Mathf.Clamp01(acc / HlTune.Dt);
            var mv = Actors.Mechs[0];
            // the autopilot has no mouse: the camera swings round behind the torso's aim, as a player's would
            if (Autopilot && !Paused) Chase.Yaw = Mathf.MoveTowardsAngle(Chase.Yaw, Raid.Mechs[0].Aim * Mathf.Rad2Deg, 120f * Time.deltaTime);
            if (!CameraFree) Chase.Follow(Vector3.Lerp(mv.Prev, mv.Cur, Alpha), Raid.District, Time.deltaTime);
            DistrictView.Render(Alpha);
            Actors.Render(Alpha);
            Net.Render();
            if (!CameraFree) Hud.Tick(Raid, 0, Cam, Input.AimPoint, Autopilot, Alpha);
            if (!Paused && Raid.State == RaidState.Playing && !CameraFree) Pacing();
            if (Raid.State != RaidState.Playing)
            {
                if (!LoopMode) Hud.ShowEnd(Raid);
                if (Cursor.lockState == CursorLockMode.Locked) Cursor.lockState = CursorLockMode.None;
                if (!pacingLogged) { pacingLogged = true; Debug.Log($"Hardlight: {Raid.State} on wave {Raid.Wave} at {Raid.Clock:0} s; first contact {FirstContact:0.0} s, longest gap with no enemy in view {LongestGap:0.0} s"); }
            }
        }

        // ---- pacing (game-feel): seconds to the first enemy in view, and the longest stretch with none in view
        public float FirstContact { get; private set; } = -1;
        public float LongestGap { get; private set; }
        float lastSeen; bool pacingLogged;

        void Pacing()
        {
            var o = Cam.transform.position; bool any = false;
            foreach (var e in Raid.Enemies)
            {
                if (!e.Alive || e.Dropping) continue;
                var vp = Cam.WorldToViewportPoint(new Vector3(e.X, e.CentreY, e.Z));
                if (vp.z <= 0 || vp.z > 220 || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
                if (Raid.Los(o.x, o.y, o.z, e.X, e.CentreY, e.Z)) { any = true; break; }
            }
            float t = Raid.Clock;
            if (any) { if (FirstContact < 0) FirstContact = t; lastSeen = t; }
            LongestGap = Mathf.Max(LongestGap, t - (FirstContact < 0 ? 0 : lastSeen));
        }

        // One sim tick: the input (scripted, autopilot or devices), the step, the views' capture, the events.
        public void StepOnce()
        {
            inputs[0] = ScriptedInput ?? (Autopilot ? pilot.Next(Raid) : Input.Read(Raid, 0));
            Log.Record(inputs);
            Raid.Step(inputs);
            Actors.Capture();
            drained.Clear(); drained.AddRange(Raid.Events); Raid.Events.Clear();
            foreach (var e in drained)
            {
                DistrictView.OnEvent(e);
                Actors.OnEvent(e);
                Net.OnEvent(e);
                Hud.OnEvent(e);
                SimEvent?.Invoke(e);
            }
        }

        // Runs n ticks now, whatever the frame rate (tests).
        public void StepTicks(int n) { for (int i = 0; i < n && Raid.State == RaidState.Playing; i++) StepOnce(); }
    }
}
