using System;
using System.Collections.Generic;
using Hardlight.Netplay;
using Hardlight.Sim;
using Hardlight.InkKit;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Metr0niks.Core;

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
        // Net play (plan section 2): the runner steps only on frames from the feed; the solo path below is untouched.
        public INetFeed Feed { get; private set; }         // set while a networked raid is live
        public bool NetLive => Feed != null && netRaid;
        public int LocalIdx { get; private set; }          // which mech this machine drives (0 solo and host)
        public bool InputMuted;                            // pause menu open in net play: the sim cannot stop, the mech stands still
        // Dev tools hooks (Hardlight/Dev, Editor and development builds): Held stops the sim and the devices while the console is open;
        // StepRate scales the solo step rate (the sim keeps its 60 Hz tick, it just gets stepped more or less often); BeforeStep runs
        // between ticks, so a scripted command always lands on a tick boundary. All three stay at their defaults in a normal game.
        public bool Held;
        public float StepRate = 1f;
        public Action<Raid> BeforeStep;
        // Co-op dev (Hardlight/Dev): the host's console stamps its pending dev state and op into the host's own sampled input, so it lands
        // in the frame at tick n+D on every machine. Null outside the Editor and development builds; never called on a guest.
        public Func<Raid, PilotInput, PilotInput> DevStamp;
        public bool DevMuted;                      // the dev console is open in a net raid: my mech stands still (DevHost sets it every frame)
        public float SyncProgress { get; private set; } = 1f;
        bool netRaid, needsViewRebuild, netWasOpen;

        public Raid Raid { get; private set; }
        public InputLog Log { get; private set; }
        public HlMoveTune Tune;                       // the tune the next Restart builds with; null = default (the dev console's `tune`, TDD-D28)
        public RulesProfile Rules;                    // the rules the next Restart builds with; null = RulesProfile.Default (the dev console's `bosses`, GDD-D133's switch)
        public event Action<HlEvent> SimEvent;      // every sim event, after the plain views have seen it
        public float Alpha { get; private set; }
        public ChaseCamera Chase { get; private set; }
        public readonly MechLensHide LensHide = new MechLensHide();
        public DistrictView DistrictView { get; private set; }
        public ActorViews Actors { get; private set; }
        public HlHud Hud { get; private set; }
        public HlInput Input { get; private set; }
        public Camera Cam { get; private set; }
        public double BuildMs { get; private set; }
        public Feel.HlFeel FeelLayer { get; private set; }
        public NetsightView Net { get; private set; }
        /// The crew Flags (GDD-D91, middle mouse): fed every frame after the step, never written to the Raid (Runtime/Flags/FlagBoard).
        public FlagBoard Flags { get; } = new FlagBoard();

        HlAutopilot pilot;
        float acc;
        /// Diagnostics (perf overlay and log): solo sim ticks stepped this frame, and the frame time the sim dropped (over FrameClock.MaxFrame).
        public int TicksThisFrame { get; private set; }
        public float LostSeconds { get; private set; }
        readonly PilotInput[] inputs = new PilotInput[1];
        readonly List<HlEvent> drained = new List<HlEvent>();
        /// The events of the tick being handed out (the feel layer looks ahead in it: a Tandem replaces the Perfect cue of its own hit).
        public IReadOnlyList<HlEvent> TickEvents => drained;
        /// The mech the camera follows: mine, or my living partner while my mech is down (Spectate); back to mine once it is revived.
        public int CameraTarget => Raid != null ? Spectate.Target(Raid, LocalIdx) : LocalIdx;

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
            gameObject.AddComponent<Feel.VaultFx>().Init(this);   // GDD-D166: State vaults and cameras in the street, the hold prompt, the breach and the nudge (views only)
            gameObject.AddComponent<Feel.RelayFx>().Init(this);   // GDD-D167: Uplink relay masts, the splice prompt, the locked beacon and objective, the beats (views only)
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
            moon.shadows = Application.platform == RuntimePlatform.WebGLPlayer ? LightShadows.Hard : LightShadows.Soft; moon.shadowStrength = 1f;
            var camGo = new GameObject("HardlightCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            Cam = camGo.AddComponent<Camera>();
            Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color(0.2f, 0.2f, 0.36f);
            Cam.nearClipPlane = 0.5f; Cam.farClipPlane = 1300f;
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.None;
            camGo.AddComponent<AudioListener>();
            if (Feel.AudioGate.Muted) AudioListener.volume = 0f;   // automated runs are silent (HlGame keeps it so when it runs)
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
        // Internal so HlLook can re-run it when HlLook.InkV2 flips in Play (A/B); the v2 values sit at the end and override.
        internal void InkGrade()
        {
            // look 4: measured against the boards (tools in the look-4 note): a quiet slate. Median value 44, mean saturation 33,
            // near-black ink 11 percent, hue 200 to 240. Colours below are sRGB; the outline pass grades in perceptual space.
            RenderSettings.fogColor = new Color(0.43f, 0.47f, 0.63f);      // look 6: a deeper haze tint, so the far end of the street steps back instead of washing to white
            RenderSettings.fogStartDistance = 160f; RenderSettings.fogEndDistance = 680f;   // the district is 384 x 336 m (was 192 x 192)
            RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.55f);
            Cam.backgroundColor = new Color(0.5f, 0.52f, 0.68f);
            foreach (var l in GetComponentsInChildren<Light>())
                if (l.type == LightType.Directional) { l.color = new Color(1f, 0.94f, 0.86f); l.intensity = 1.2f; }
            Shader.SetGlobalVector("_HlGrade", new Vector4(0.36f, 1.34f, 0.95f, 0.075f));
            Shader.SetGlobalVector("_HlHatch", new Vector4(0.22f, 0.06f, 0.3f, 0f));
            var ink = FindAnyObjectByType<InkLook>();
            if (ink != null)
            {
                ink.hatch = 0.35f; ink.hatchPerMetre = 3f; ink.hatchColor = new Color(0.03f, 0.035f, 0.07f);
                ink.shadowTint = new Color(0.78f, 0.82f, 0.92f).linear;     // the shadow band is a cool blue-slate step of the same colour (InkLook colours are linear)
                ink.litThreshold = 0.46f; ink.midThreshold = 0.16f; ink.wash = 0.2f;
                ink.paperGrain = 0.07f; ink.paperTint = 0.04f; ink.paperFibre = 0.04f;
                ink.lineColor = new Color(0.003f, 0.0025f, 0.008f); ink.lineBoil = 0.5f; ink.lineDarkness = 1f;
                ink.depthSensitivity = 6f; ink.depthThreshold = 0.36f; ink.normalSensitivity = 1.7f; ink.normalThreshold = 0.7f;
                ink.skyTop = new Color(0.4f, 0.46f, 0.62f).linear; ink.skyBottom = new Color(0.64f, 0.67f, 0.79f).linear;
                ink.Apply();
            }
            var look = FeelLayer != null ? FeelLayer.Look : null;
            if (look != null)
            {
                look.Silhouette = 3.8f; look.Interior = 1.2f; look.InteriorDarkness = 1f; look.ThinFrom = 70f;
                look.SkyHaze = new Color(1f, 0.5f, 0.78f, 0.12f);
            }
            var vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.sharedProfile != null)
            {
                var p = vol.sharedProfile;
                if (p.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)) { bloom.threshold.Override(1.0f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.55f); bloom.tint.Override(new Color(1f, 0.82f, 0.95f)); }
                if (p.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments g)) { g.contrast.Override(6f); g.saturation.Override(-8f); g.colorFilter.Override(new Color(0.99f, 0.99f, 1f)); }
                if (p.TryGet(out UnityEngine.Rendering.Universal.Vignette vg)) { vg.intensity.Override(0.2f); vg.color.Override(new Color(0.05f, 0.05f, 0.14f)); }
                if (p.TryGet(out UnityEngine.Rendering.Universal.SplitToning sp)) { sp.shadows.Override(new Color(0.5f, 0.5f, 0.5f)); sp.highlights.Override(new Color(0.5f, 0.5f, 0.5f)); sp.balance.Override(0f); }   // neutral: toned darks lifted the ink off black (measured)
            }
            if (Feel.HlLook.InkV2)
            {
                // ink look v2 (tech-artist review 2026-11-04, findings 2, 6, 7): cream key light, a darker cooler ambient, no
                // desaturating grade (actors skip the slate push in the ink pass), warm black-brown ink, cream paper show-through,
                // a lighter world silhouette (the actors get the jump-flood line instead)
                RenderSettings.ambientLight = new Color(0.34f, 0.37f, 0.5f);
                foreach (var l in GetComponentsInChildren<Light>())
                    if (l.type == LightType.Directional) l.color = Feel.HlPalette.Hex("f4ecdc");
                if (ink != null)
                {
                    ink.lineColor = new Color(0.12f, 0.09f, 0.10f).linear;
                    ink.paperTint = 0.2f;
                    ink.Apply();
                }
                if (look != null) { look.Silhouette = 2.2f; look.ActorLine = 4.5f; }
                if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments g2)) g2.saturation.Override(0f);
            }
            // look 3: a street-level, over-the-shoulder lens like the board (buildings close on both sides) instead of one above the rooftops
            // (the numbers live on ChaseCamera.Play*, shared with the Foundry heroes' play-frame test)
            if (Chase != null) { Chase.Distance = ChaseCamera.PlayDistance; Chase.Height = ChaseCamera.PlayHeight;   // 9.5 put the mech's feet behind the hand cards (QA fix round 1)
             Chase.Shoulder = ChaseCamera.PlayShoulder; Chase.MinDistance = ChaseCamera.PlayMinDistance; Chase.Fov = ChaseCamera.PlayFov; Chase.FovUnderDeck = ChaseCamera.PlayFovUnderDeck; }
        }


        public void Restart() => Restart(null, 1, null);

        // The same, on a given raid seed (the garage's typed seed or this drop-in's roll). The HUD and the report show it.
        public void Restart(Loadout loadout, int level, LevelPlan plan, int seed) { Seed = seed; Restart(loadout, level, plan); }

        // A new raid with player 1's loadout, the level and its plan (M2), on the same district seed.
        /// The raid a solo Restart builds: a spec's raid (the dev console's `convoy`) at the level as its alert, else the plain Uplink / Undercity one.
        public static Raid BuildRaid(RaidSpec spec, int seed, Loadout loadout, int level, LevelPlan plan, RulesProfile rules, HlMoveTune tune)
        {
            var lo = loadout != null ? new[] { loadout } : null; var mv = tune != null ? tune.With(_ => { }) : null;
            return spec == null ? new Raid(seed, 1, true, HlTune.Seed, null, lo, level, plan, rules, mv)
                                : new Raid(spec.With(x => x.Alert = level), seed, 1, true, HlTune.Seed, null, lo, plan, rules, mv);
        }

        public RaidSpec Spec;                         // the spec the next raid builds with (the dev console's `convoy`); null = the plain one. One shot: TakeSpec
        public RaidSpec TakeSpec() { var s = Spec; Spec = null; return s; }

        public void Restart(Loadout loadout, int level, LevelPlan plan)
        {
            HlPhoto.Clear();   // photo mode ends with the raid it was set in
            var spec = TakeSpec();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Feed = null; netRaid = false; LocalIdx = 0; InputMuted = false; SyncProgress = 1f;
            Raid = BuildRaid(spec, Seed, loadout, level, plan, Rules, Tune);
            Log = new InputLog(Seed, 1, loadout != null ? new[] { loadout } : null, level, plan, Tune, Rules, spec == null ? null : spec.With(x => x.Alert = level));
            Raid.SetPropaganda(global::Hardlight.Runtime.Dressing.PropagandaTargets.For(Raid.District, Raid.Seed));   // GDD-D135: the boards the dressing draws (HlFeel builds it on runner.Seed)
            Flags.Clear(); Flags.Silent = false;
            pilot = new HlAutopilot(0);
            DistrictView.Init(Raid.District);
            Actors.Init(Raid); EnemyView.ResetLens(); Chase?.ResetLensState();   // no lens point or eased limit carried over from the last raid
            Net.Init(Raid, DistrictView);
            Net.Cursor = new Vector3(Raid.Mechs[0].X + 20, Raid.Mechs[0].Y, Raid.Mechs[0].Z);
            BuildMs = sw.Elapsed.TotalMilliseconds;
            var m = Raid.Mechs[0];
            Chase.Yaw = m.Aim * Mathf.Rad2Deg; Chase.Pitch = Chase.View == CameraView.TopDown ? HlInput.TopPitch : ChaseCamera.RestPitch; Input.ResetTopCursor();
            acc = 0; Hud.ShowEnd(null);
            FirstContact = -1; LongestGap = 0; lastSeen = 0; pacingLogged = false;
            if (!Hud.TitleShown) Paused = false;
        }

        /// Rebuilds the mech and enemy views from the raid (a loadout changed mid-raid). Sim state is untouched.
        public void RefreshMechViews() { if (Raid != null) Actors.Init(Raid); }

        public void StartRaid()
        {
            Paused = false;
            Hud.ShowTitle(false);
            if (!Application.isBatchMode) Cursor.lockState = CursorLockMode.Locked;
        }

        // Profiler markers (op 2 perf pass, 2026-11-21): the runner's frame in named parts, so a Profiler capture shows sim vs views.
        static readonly Unity.Profiling.ProfilerMarker MkStep = new Unity.Profiling.ProfilerMarker("Hl.SimStep"), MkDispatch = new Unity.Profiling.ProfilerMarker("Hl.Dispatch"),
            MkDistrict = new Unity.Profiling.ProfilerMarker("Hl.DistrictRender"), MkActors = new Unity.Profiling.ProfilerMarker("Hl.ActorsRender"), MkHud = new Unity.Profiling.ProfilerMarker("Hl.HudTick"),
            MkCam = new Unity.Profiling.ProfilerMarker("Hl.Camera"), MkSetLens = new Unity.Profiling.ProfilerMarker("Hl.SetLens"), MkLensHide = new Unity.Profiling.ProfilerMarker("Hl.LensHide"),
            MkNet = new Unity.Profiling.ProfilerMarker("Hl.NetsightRender"), MkPacing = new Unity.Profiling.ProfilerMarker("Hl.Pacing"), MkCapture = new Unity.Profiling.ProfilerMarker("Hl.Capture"), MkPoll = new Unity.Profiling.ProfilerMarker("Hl.InputPoll"),
            MkRead = new Unity.Profiling.ProfilerMarker("Hl.InputRead"), MkFlags = new Unity.Profiling.ProfilerMarker("Hl.FlagsFeed"),
            MkEvDistrict = new Unity.Profiling.ProfilerMarker("Hl.EvDistrict"), MkEvFeel = new Unity.Profiling.ProfilerMarker("Hl.EvFeel");

        // The distance cull's last run (slice5-webperf): see CullDue.
        public const float CullStep = 2f; public const int CullEvery = 15;
        Vector3 cullPos = new Vector3(float.MaxValue, 0f, 0f); float cullDistLast = -1f; bool cullOverview; int cullFrame;
        bool CullDue(Vector3 camPos, float dist, bool overview)
        {
            int f = Time.frameCount;
            if (!CullNeeded(camPos, cullPos, dist, cullDistLast, overview, cullOverview, f - cullFrame)) return false;
            cullPos = camPos; cullDistLast = dist; cullOverview = overview; cullFrame = f;
            return true;
        }
        /// The distance cull runs again when the lens moved CullStep m (in x and z), the distance or the overview changed, or CullEvery frames passed. Pure.
        public static bool CullNeeded(Vector3 cam, Vector3 last, float dist, float lastDist, bool overview, bool lastOverview, int framesSince)
        {
            if (dist != lastDist || overview != lastOverview || framesSince >= CullEvery) return true;
            float dx = cam.x - last.x, dz = cam.z - last.z;
            return dx * dx + dz * dz >= CullStep * CullStep;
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
            if (!Paused && !Held && !CameraFree && !InputMuted && !DevMuted) using (MkPoll.Auto()) Input.Poll();   // DevMuted: keys typed into the co-op dev console never reach the mech
            if (Input.TakeFlagEcho(out var flagPress))   // my Flag shows at once and its frame replaces it; a press the echo refuses is never sent
            {
                bool ok = !Autopilot && !ScriptedInput.HasValue && Raid.State == RaidState.Playing && !Raid.Mechs[LocalIdx].Dead && Flags.Echo(LocalIdx, flagPress, Raid);
                if (!ok) Input.DropFlag();
            }
            // M3: Tab toggles the overlay (or a script says so); the sim keeps full rate and the mech braces. It closes when the raid ends or the mech dies.
            if (Raid.State != RaidState.Playing || Raid.Mechs[LocalIdx].Dead) Input.CloseNetsight();
            bool open = !Paused && !CameraFree && (ScriptedInput.HasValue ? ScriptedInput.Value.Has(PilotInput.Netsight) : Input.NetsightHeld);
            // the frame the map opens, its cursor starts on my mech (kr0, 2026-11-07); the camera blend runs on unscaled time (0.12 s in, 0.08 s out)
            if (open && !netWasOpen) { Net.Cursor = NetsightBlend.CursorStart(Raid, LocalIdx); Chase.NetsightView_Reset(); Chase.NetZoom = NetsightBlend.OpenZoom(Raid, LocalIdx, Cam != null ? Cam.aspect : 16f / 9f); }   // QA U8: open framing the mech and the Uplink
            netWasOpen = open;
            Net.SetOpen(open);
            bool vision = !Paused && !CameraFree && !open && (ScriptedInput.HasValue ? ScriptedInput.Value.InVision : Input.VisionOn);   // GDD-D267: Netsight vision (Tab)
            Net.SetVision(vision);
            Net.VisionPlacing = vision && (ScriptedInput.HasValue || Input.Placing);   // kr0 2026-12-05: the cursor and footprints only while a power is armed
            TraceIntel.LibCamsObjective = Raid.FlOn && Raid.FlPhase == FlPhase.Hunt;
            if (vision) Net.Cursor = ScriptedInput.HasValue ? new Vector3(ScriptedInput.Value.Pxf, ScriptedInput.Value.Pyf, ScriptedInput.Value.Pzf) : Input.VisionCursor;   // the point the sim casts at (Read's)
            Chase.Netsight = NetsightBlend.Step(Chase.Netsight, open, Time.unscaledDeltaTime);
            TicksThisFrame = 0; LostSeconds = 0f;
            if (NetLive) StepFrames();
            else if (!Paused && !Held && Raid.State == RaidState.Playing)
            {
                int n = Diag.FrameClock.Advance(ref acc, Time.deltaTime, StepRate, out float lost);   // same stepping as before (Diag/FrameClock)
                LostSeconds = lost;
                for (int t = 0; t < n && Raid.State == RaidState.Playing; t++) { StepOnce(); TicksThisFrame++; }
            }
            Alpha = Mathf.Clamp01(acc / FixedClock.Dt);
            // spectate (G): while my mech is down the camera follows my living partner and swings round behind their aim, as the
            // autopilot path does; the frame I am revived it follows me again
            int follow = CameraTarget;
            var mv = Actors.Mechs[follow];
            // the autopilot has no mouse: the camera swings round behind the torso's aim, as a player's would
            if ((Autopilot || follow != LocalIdx) && !Paused) Chase.Yaw = Mathf.MoveTowardsAngle(Chase.Yaw, Raid.Mechs[follow].Aim * Mathf.Rad2Deg, 120f * Time.deltaTime);
            if (!CameraFree) { ChaseCamera.FillBlockers(Raid, Chase.Blockers); { var bv = BossView.Live; Chase.Boxes.Clear(); if (bv != null && bv.Reach > 0f) { ChaseCamera.WidenBoss(Chase.Blockers, bv.transform.position, bv.Reach, bv.Top); Chase.Boxes.AddRange(bv.Parts); } } using (MkCam.Auto()) Chase.Follow(Vector3.Lerp(mv.Prev, mv.Cur, Alpha), Raid.District, Time.deltaTime); }   // the boss and big enemies block the lens (QA-2)
            if (Chase != null && Chase.Cam != null) using (MkSetLens.Auto()) DistrictView.SetLens(Chase.Cam.transform.position, Chase.Pivot, !CameraFree && Chase.Netsight <= 0f);   // falling pieces on the lens line hide (release pass)
            if (Chase != null && Chase.Cam != null)
            {
                bool overview = ChaseCamera.OverviewShown(Chase.Netsight, false) || open;
                float rDist = Diag.DisplaySettings.RenderDistance;
                bool cullOn = rDist < Diag.DisplaySettings.Distances[0] - 1f;
                Chase.Cam.farClipPlane = overview ? 1300f : Mathf.Max(220f, rDist * 1.45f);
                var camPos = Chase.Cam.transform.position;
                float cullDist = cullOn ? rDist : 0f;
                // slice5-webperf: the walk over every column and dressing region runs when the lens has moved CullStep metres, the setting or the
                // overview changed, or every CullEvery frames (a column rebuilt meanwhile settles within a quarter second), not every frame
                if (CullDue(camPos, cullDist, overview))
                {
                    DistrictView.SetDistanceCull(camPos, cullDist, overview);
                    if (FeelLayer != null && FeelLayer.Dressing != null) FeelLayer.Dressing.SetDistanceCull(camPos, cullDist, overview);
                }
            }
            using (MkDistrict.Auto()) DistrictView.Render(Alpha);
            if (Chase != null && Chase.Cam != null) EnemyView.LensAt = Chase.Cam.transform.position;   // enemy parts round the lens skip drawing (QA-2)
            EnemyView.CoverGrid = EnemyView.CoverOn && Chase != null && Chase.Cam != null && !CameraFree && Chase.Netsight <= 0f && !open && Raid != null && Raid.District != null ? Raid.District.Grid : null;   // an enemy behind a block is not drawn (kr0 2026-11-29)
            using (MkActors.Auto()) Actors.Render(Alpha);
            if (Chase != null && Chase.Cam != null) using (MkLensHide.Auto()) LensHide.Tick(mv.Breaker ? mv.Breaker.transform : null, Chase.Cam.transform.position, !CameraFree && Chase.Netsight <= 0f && !HlPhoto.On);   // the lens never shows the inside of my mech (op 2 playthrough bug 1)
            using (MkNet.Auto()) Net.Render();
            Hud.MapView = open;   // the street HUD hides with the map on screen, not a tick later with the sim's InMap
            if (!CameraFree) { Hud.KeysLive = !Paused && !Held && !InputMuted && !DevMuted; using (MkHud.Auto()) Hud.CrosshairAtAim = Input.AimOffCentre && !Autopilot; Hud.VisionOn = Net.VisionOpen && !Net.Open && Net.VisionPlacing; Hud.VisionShown = Net.VisionOpen && !Net.Open; Hud.VisionScreen = Input.VisionScreen; Hud.DeniedShots = Input.DeniedShots; Hud.Tick(Raid, LocalIdx, Cam, Hud.CrosshairAtAim ? Input.FrameAim(Raid, LocalIdx) : Input.AimPoint, Autopilot, Alpha); }
            if (!Paused && Raid.State == RaidState.Playing && !CameraFree) using (MkPacing.Auto()) Pacing();
            if (Raid.State != RaidState.Playing)
            {
                if (!LoopMode) Hud.ShowEnd(Raid);
                if (Cursor.lockState == CursorLockMode.Locked) HlCursor.Free();   // the game's own release: not an Esc on the web
                if (!pacingLogged) { pacingLogged = true; Debug.Log($"Hardlight: {Raid.State} on wave {Raid.Wave} at {Raid.Clock:0} s; first contact {FirstContact:0.0} s, longest gap with no enemy in view {LongestGap:0.0} s"); }
            }
        }

        // ---- pacing (game-feel): seconds to the first enemy in view, and the longest stretch with none in view
        public float FirstContact { get; private set; } = -1;
        public float LongestGap { get; private set; }
        float lastSeen; bool pacingLogged;

        public const int PacingRays = 8;     // line-of-sight casts per frame; a round-robin cursor walks the rest on the next frames
        int pacingCursor;
        public static int LastPacingRaysForTests;    // casts made by the last Pacing frame (a test reads it)

        void Pacing()
        {
            bool any = PacingScan(Raid, Cam, ref pacingCursor, PacingRays, out int rays);
            LastPacingRaysForTests = rays;
            float t = Raid.Clock;
            if (any) { if (FirstContact < 0) FirstContact = t; lastSeen = t; }
            LongestGap = Mathf.Max(LongestGap, t - (FirstContact < 0 ? 0 : lastSeen));
        }

        /// One frame of the pacing scan: the cheap viewport test runs for every enemy, the line-of-sight cast for at most maxRays of those in view,
        /// resuming at the cursor (a frame can read 'not seen' for an enemy past the window, so LongestGap, a log-only figure, can read up to ceil(n / maxRays) frames long), so with n enemies in view every one is cast within ceil(n / maxRays) frames (it was n casts every frame). True if one is seen.
        public static bool PacingScan(Raid raid, Camera cam, ref int cursor, int maxRays, out int rays)
        {
            var o = cam.transform.position; var list = raid.Enemies; int n = list.Count; rays = 0;
            if (n == 0) { cursor = 0; return false; }
            if (cursor >= n) cursor = 0;
            for (int k = 0; k < n && rays < maxRays; k++)
            {
                int i = (cursor + k) % n; var e = list[i];
                if (!e.Alive || e.Dropping) continue;
                var vp = cam.WorldToViewportPoint(new Vector3(e.X, e.CentreY, e.Z));
                if (vp.z <= 0 || vp.z > 220 || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
                rays++;
                cursor = (i + 1) % n;
                if (raid.Los(o.x, o.y, o.z, e.X, e.CentreY, e.Z)) return true;
            }
            return false;
        }

        // One sim tick: the input (scripted, autopilot or devices), the step, the views' capture, the events.
        public void StepOnce()
        {
            BeforeStep?.Invoke(Raid);
            using (MkRead.Auto()) inputs[0] = ScriptedInput ?? (Autopilot ? pilot.Next(Raid) : Input.Read(Raid, 0));
            Log.Record(inputs);
            using (MkStep.Auto()) Raid.Step(inputs);
            using (MkFlags.Auto()) Flags.Feed(Raid.Tick, inputs, Raid);
            using (MkCapture.Auto()) Actors.Capture();
            using (MkDispatch.Auto()) Dispatch();
        }

        // Hands this tick's events to the views, then to SimEvent (the feel layer). The Perfect heavy that chains into a Tandem this tick
        // reaches the HUD without its grade line (the tips still read it): TANDEM (TandemFx) is its grade, never PERFECT.
        void Dispatch()
        {
            drained.Clear(); drained.AddRange(Raid.Events); Raid.Events.Clear();
            Hud.TipsFor(Raid, LocalIdx);
            foreach (var e in drained)
            {
                using (MkEvDistrict.Auto()) DistrictView.OnEvent(e);
                Actors.OnEvent(e);
                Net.OnEvent(e);
                TraceIntel.OnEvent(Raid, e);   // GDD-D267: Trace reveals, the indicators fade
                Input.CloseVisionOnCast(e, LocalIdx);   // kr0 report 775ea897: a hand power cast closes Netsight vision
                Hud.OnEvent(e, e.Type == HlEv.Heavy && Feel.TandemCues.Chained(drained, e), Raid);   // the raid its toasts read (S4 review minor 4)
                using (MkEvFeel.Auto()) SimEvent?.Invoke(e);
            }
        }

        // ---- net play (plan section 2). The host's clock decides when a tick happens; this machine steps only on a frame.

        // A networked raid from the host's setup; also the resync and rejoin path (a second Start rebuilds from the log).
        public void StartNetRaid(RaidSetup s, INetFeed feed)
        {
            HlPhoto.Clear();   // photo mode ends with the raid it was set in (as Restart)
            Feed = feed; LocalIdx = Mathf.Clamp(feed.LocalSlot, 0, s.Players - 1); Seed = s.Seed; netRaid = true; InputMuted = false;
            Raid = s.Build(); Log = s.NewLog(); Flags.Clear(); Flags.Silent = false;
            Raid.SetPropaganda(global::Hardlight.Runtime.Dressing.PropagandaTargets.For(Raid.District, Raid.Seed));   // GDD-D135: same list on every machine (same seeds)
            pilot = new HlAutopilot(LocalIdx);
            RebuildViews();
            var m = Raid.Mechs[LocalIdx];
            Net.Cursor = new Vector3(m.X + 20, m.Y, m.Z);
            Chase.Yaw = m.Aim * Mathf.Rad2Deg; Chase.Pitch = Chase.View == CameraView.TopDown ? HlInput.TopPitch : ChaseCamera.RestPitch; Input.ResetTopCursor();
            acc = 0; Hud.ShowEnd(null); Hud.SetLocalSlot(LocalIdx);
            FirstContact = -1; LongestGap = 0; lastSeen = 0; pacingLogged = false;
            SyncProgress = feed.SyncTarget > 0 ? 0f : 1f;
            feed.LocalSampler = SampleLocal;
            Paused = false;
        }

        public void EndNet() { if (Feed != null) Feed.LocalSampler = null; Feed = null; netRaid = false; LocalIdx = 0; InputMuted = false; SyncProgress = 1f; }

        void RebuildViews()
        {
            DistrictView.Init(Raid.District); Actors.Init(Raid); EnemyView.ResetLens(); Chase?.ResetLensState(); Net.Init(Raid, DistrictView); needsViewRebuild = false;
        }

        // The local pilot's input for the tick the host will close D ticks from now. A muted pilot (menu open) stands still.
        PilotInput SampleLocal()
        {
            if (Raid == null) return default;
            var p = SampleDevices();
            return DevStamp != null && Feed != null && Feed.IsHost && LocalIdx == 0 ? DevStamp(Raid, p) : p;   // the host's dev bytes, muted or not
        }

        PilotInput SampleDevices()
        {
            var m = Raid.Mechs[LocalIdx];
            if (ScriptedInput.HasValue) return ScriptedInput.Value;
            if (InputMuted || DevMuted || Raid.State != RaidState.Playing || m.Dead)
            {
                Input.DropFlag();   // a press from before the mute or the death never lands later (review R1-1)
                Raid.Forward(m.Aim, out float fx, out float fz);
                return PilotInput.Make(0, 0, m.X + fx * 40, m.Y + Raid.Move.EyeHeight, m.Z + fz * 40, 0);
            }
            return Autopilot ? pilot.Next(Raid) : Input.Read(Raid, LocalIdx);
        }

        // Every frame the feed has. A long queue (a rejoin, a resync) is fast-forwarded without drawing, in a 300 ms slice
        // a frame ("Syncing 63%"); the views are rebuilt once from the state it reaches.
        // A hitch of a few frames is stepped normally (with views); only a real gap (a rejoin, a resync, a whole second behind) is
        // fast-forwarded, because the views are rebuilt afterwards (about half a second) and a lower bar made that rebuild trigger itself.
        const int FastForwardBacklog = 90;

        void StepFrames()
        {
            acc = Mathf.Min(acc + Time.deltaTime, FixedClock.Dt * 2f);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (Raid.State == RaidState.Playing && Feed.TryNextFrame(out var f))
            {
                if (Feed.Backlog > FastForwardBacklog)
                {
                    FastStep(f);
                    if (sw.ElapsedMilliseconds > 300) break;
                    continue;
                }
                if (needsViewRebuild) RebuildViews();
                StepNet(f); acc = Mathf.Max(0f, acc - FixedClock.Dt);
            }
            if (Feed.SyncTarget > 0) SyncProgress = Raid.Tick >= Feed.SyncTarget ? 1f : Mathf.Clamp01((float)Raid.Tick / Feed.SyncTarget); else SyncProgress = 1f;
        }

        /// Called with the tick number straight after each networked sim step (the smoke test logs the state hash from it).
        public System.Action<int> AfterNetStep;

        void FastStep(PilotInput[] f)
        {
            Log.Record(f); Raid.Step(f); Raid.Events.Clear(); needsViewRebuild = true; AfterNetStep?.Invoke(Raid.Tick);
            Flags.Silent = true; Flags.Feed(Raid.Tick, f, Raid); Flags.Silent = false;   // the board keeps up quietly (no chirp while fast-forwarding)
            Feed.AfterStep(Raid.Tick, Raid.StateHash);
        }

        void StepNet(PilotInput[] f)
        {
            Log.Record(f);
            byte devBefore = DevOps.FlagsOf(Raid.Dev);
            Raid.Step(f);
            Flags.Feed(Raid.Tick, f, Raid);
            if (f.Length > 0 && (f[0].DevFlags & DevOps.Set) != 0) { var note = HlHud.HostDevNote(devBefore, f[0]); if (note != null) Hud.HostDev(note); }   // co-op dev: every machine is told
            AfterNetStep?.Invoke(Raid.Tick);
            Actors.Capture();
            Dispatch();
            Feed.AfterStep(Raid.Tick, Raid.StateHash);
        }

        // Runs n ticks now, whatever the frame rate (tests).
        public void StepTicks(int n) { for (int i = 0; i < n && Raid.State == RaidState.Playing; i++) StepOnce(); }
    }
}
