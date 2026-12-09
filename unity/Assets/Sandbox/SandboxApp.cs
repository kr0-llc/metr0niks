using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hardlight.Gen;
using Hardlight.Lab;
using Hardlight.Runtime;
using Hardlight.Runtime.Feel;
using Hardlight.Sim;
using Metr0niks.Feedback;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.Sandbox
{
    // The Metr0niks Sandbox (kr0 2026-12-02, design/plans/2026-12-02-unity-scenes-sandbox.html): one object over a running HlRunner. F6 opens the
    // panel (kr0 2026-12-09: one start state, Inspect = combat frozen and god on, Playtest = the game's own; top bar with map, mission, alert and state chips): Play (every Hardlight map, the missions the loaded map hosts, alert, Restart, Inspect/Playtest, run switches; the SailOut scenes last, marked as leaving), Spawn (any unit, possess), Tune (the Lab's live
    // sliders), Tools. It only calls the game's own entry points: RaidSpec, HlRunner.Restart and Spec, the Dev flags, Raid.SpawnAt and DevTeleport,
    // runner.Paused and StepOnce, runner.Autopilot and CameraFree. It holds no rule and never moves a body (except Raid.DevTeleport). Editor and
    // dev builds only: the scene is not in Build Settings, and no game assembly references this one.
    [DefaultExecutionOrder(-100)]
    public sealed class SandboxApp : MonoBehaviour
    {
        enum Tab { Play, Spawn, Review, Look, Tune, Tools }

        // ---- state read by SandboxFeedback and the tests
        public string WorldName => world != null ? world.Label : "";
        public string MissionName => mission != null ? mission.Label : "";
        public int Alert => level;     // the mission's alert level 1 to 5 (kr0 2026-12-09: was "tuning", which is also the slider tab)
        public bool Playtest => playtest;
        public bool Frozen => mode.Frozen;
        public bool Watching => mode.Watching;
        public bool EscPaused => mode.EscPaused;
        public bool CombatOn => combatOn;
        public bool God => god;
        public bool FreeCam => freeNow;
        public string PresetName => session.PresetName ?? "";
        public bool TextFocused { get; private set; }
        public SandboxLook Look { get; private set; }       // the Look tab (shader looks, tunables, A/B, look profiles)
        public SandboxReview Review { get; private set; }   // the Review tab (mobs and animations); SandboxFeedback reads what is on show

        HlRunner runner;
        LabPossess possess; SandboxFeedback feedback;
        readonly LabSpawner spawner = new LabSpawner();
        readonly LabSession session = new LabSession();
        List<WorldEntry> worlds; List<MissionEntry> missions;
        WorldEntry world; MissionEntry mission;
        Tab tab = Tab.Play;
        readonly SandboxMode mode = new SandboxMode();
        int level = 1, pushedRev;   // 1: HlRunner.Awake builds the first raid at level 1, and the Sandbox adopts it instead of building again
        bool panel = true, god = true, combatOn = false, playtest, freeNow, cover = true, uiWas, heldStill;
        Raid ours;
        LabFlyCam fly;   // the one fly camera (kr0 2026-12-09): LabFlyCam on the runner's camera while the camera is free
        // a world switch or scene load draws its "Loading" card for a frame first (playtest finding 11), then runs
        string loadingLabel = ""; System.Action loadAction; bool loadDrawn; int loadWait;
        string status = "Sandbox ready", filter = "";
        SandboxTune Tune;       // the Tune tab (Numbers, Profiles, Garage, Powers)
        Vector2 scrollR;
        readonly Vector2[] scrollTab = new Vector2[System.Enum.GetValues(typeof(Tab)).Length + 4];   // one scroll offset per tab, and per Tune sub-tab (kr0 2026-12-09, QA: Look opened mid-list after Review was scrolled)
        float barBottom = 74f;   // the top bar's foot in units, from the last draw (Review keeps the mouse out of it)
        readonly HashSet<string> folded = new HashSet<string>();
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f), Green = new Color(0.45f, 0.95f, 0.55f), Red = new Color(1f, 0.4f, 0.4f), Grey = new Color(0.5f, 0.52f, 0.58f);
        const string FilterField = "sb.find";

        bool Ui => panel || mode.EscPaused || (feedback != null && feedback.Busy);

        // The world flags are statics read inside a Raid constructor (ArenaGen.Open): clear them on every Play start, also with domain reload off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ArenaGen.Open = false; ArenaGen.OpenCover = true; District.FoundryMapName = "foundry"; SandboxSetup.Saved = null; }

        // before HlRunner.Awake builds its first raid: that raid is the open arena, not the whole Undercity
        void Awake()
        {
            worlds = SandboxCatalogue.Worlds(); missions = SandboxCatalogue.Missions();
            world = worlds.Find(w => w.Kind == WorldKind.OpenArena); mission = missions[0];
            Restore(SandboxSetup.Take());   // back from a tool scene, SailOut or the game: the setup you left (playtest finding 1)
            runner = FindAnyObjectByType<HlRunner>();
            ApplyWorldFlags(world);
            if (runner != null) runner.Spec = SandboxCatalogue.SpecFor(world, mission, level);
        }

        void Start()
        {
            if (runner == null) { Debug.LogError("SandboxApp needs an HlRunner in the scene"); return; }
            possess = GetComponent<LabPossess>(); if (possess == null) possess = gameObject.AddComponent<LabPossess>();
            feedback = GetComponent<SandboxFeedback>(); if (feedback == null) feedback = gameObject.AddComponent<SandboxFeedback>();
            feedback.App = this;
            Look = new SandboxLook(s => status = s);
            Look.DistrictMap = () => world != null && world.Kind != WorldKind.OpenArena && world.Kind != WorldKind.Arena;   // facade walls need a district map (the arenas have none)
            Look.OnLookTest = LookTest;
            Review = new SandboxReview(runner, possess, SetCombat, s => status = s);
            possess.TextBlocked = () => TextFocused;
            Tune = new SandboxTune(session, s => status = s, () => level, () => playtest, () => runner != null ? runner.Raid : null);
            Adopt(world, mission);   // the raid HlRunner.Awake built from our Spec is the one we want: no second build
        }

        void OnDestroy()
        {
            Review?.Dispose();
            ArenaGen.Open = false; ArenaGen.OpenCover = true;
            District.FoundryMapName = "foundry";   // the shipped map is the default everywhere else
        }

        // The setup saved when the Sandbox was left (SandboxSetup): world, mission, alert, Inspect or Playtest, the tab and the changed sliders. A world or mission that is gone or no longer fits falls back.
        void Restore(SandboxSetup st)
        {
            if (st == null) return;
            var w = worlds.Find(x => x.Id == st.world);
            if (w != null && w.Pickable && w.Kind != WorldKind.SailOutScene && w.Kind != WorldKind.SailOutLevel) world = w;
            var m = missions.Find(x => x.Label == st.mission);
            if (m != null && SandboxCatalogue.MissionBlock(world, m) == null) mission = m;
            level = st.alert; playtest = st.playtest; panel = !playtest;
            if (st.tab == "Tuning") tab = Tab.Tune;   // the tab was called Tuning before slice 6
            else foreach (Tab t in System.Enum.GetValues(typeof(Tab))) if (t.ToString() == st.tab) tab = t;
            if (tab == Tab.Review) tab = Tab.Play;
            session.Load(st.tuning);
            if (!string.IsNullOrEmpty(st.tuning.name)) session.PresetName = st.tuning.name;
        }

        void SaveSetup()
        {
            var st = new SandboxSetup { world = world.Id, mission = mission.Label, alert = level, playtest = playtest, tab = tab.ToString(), tuning = session.ToPreset(session.PresetName) };
            SandboxSetup.Saved = st.ToJson();
        }

        // A card for at least one drawn frame, then the load (a map takes up to 5 s and blocks).
        void RequestLoad(string label, System.Action load)
        {
            if (loadAction != null) return;
            loadingLabel = label; loadAction = load; loadDrawn = false; loadWait = 0; status = "Loading " + label + "...";
        }

        void ApplyWorldFlags(WorldEntry w)
        {
            ArenaGen.Open = w.Kind == WorldKind.OpenArena; ArenaGen.OpenCover = cover;
            if (w.Kind == WorldKind.Authored) District.FoundryMapName = w.Map;
        }

        // ---- loading
        void Pick(WorldEntry w)
        {
            if (!w.Pickable) return;
            if (w.Kind == WorldKind.SailOutScene || w.Kind == WorldKind.SailOutLevel) { OpenSailOut(w); return; }
            var m = SandboxCatalogue.MissionForNewMap(missions);   // a new map starts as Walk: no silent Foundry Warden to Undercity Warden (playtest finding 1)
            RequestLoad(w.Label, () => Begin(w, m));
        }

        void StartMission(MissionEntry m) => RequestLoad(world.Label + SandboxBar.Sep + m.Label, () => Begin(world, m));

        // The Look tab's "Look test": the Undercity as Walk with night held at 0.8, so the facade, sodium and grime tunables have walls and a night to act on.
        void LookTest()
        {
            var w = worlds.Find(x => x.Kind == WorldKind.Undercity && x.Pickable);
            if (w == null) { status = "Look test needs the Undercity map (not loadable here)"; return; }
            RequestLoad("Look test: " + w.Label, () =>
            {
                Begin(w, missions[0]);
                Hardlight.Runtime.Dressing.LookProfile.SetNight(Hardlight.Runtime.Dressing.NightMode.Fixed, 0.8f);
                status = "Look test: " + w.Label + ", Walk, night held at 0.8 (Look tab, night)";
            });
        }

        void PickMap(int dir) { var w = SandboxCatalogue.Step(worlds, world, dir); if (w != null && w != world) Pick(w); }

        void OpenSailOut(WorldEntry w)
        {
            RequestLoad(w.Label, () =>
            {
#if UNITY_EDITOR
                if (w.Kind == WorldKind.SailOutLevel) UnityEditor.SessionState.SetString(SandboxCatalogue.SailOutLevelKey, w.Label);
#endif
                SaveSetup();
                status = LabScenes.Load(w.Scene) ? "Loading " + w.Label : "Could not load " + w.Scene;
            });
        }

        // A tool scene or the game: the setup is saved first, so F6 Back to Sandbox there comes back to it.
        void OpenScene(string label, string path)
        {
            RequestLoad(label, () => { SaveSetup(); status = LabScenes.Load(path) ? "Loading " + label : "Could not load " + path; });
        }

        void Begin(WorldEntry w, MissionEntry m)
        {
            if (possess != null && possess.Active) possess.End("");   // the puppet goes first: its Drop would put the old autopilot back after ours
            ApplyWorldFlags(w);
            runner.Spec = SandboxCatalogue.SpecFor(w, m, level);
            runner.Restart(null, level, null);
            Adopt(w, m);
        }

        // The settings a freshly built raid gets (also the first one, which HlRunner.Awake built from our Spec).
        void Adopt(WorldEntry w, MissionEntry m)
        {
            world = w; mission = m;
            mode.Reset();
            runner.Autopilot = false; runner.ScriptedInput = null; heldStill = false;
            runner.Paused = false;
            var r = runner.Raid; ours = r; spawner.ResetCount();
            // one start state for every world and mission (kr0 2026-12-09, G1): SandboxStart is the single source (Inspect: combat frozen, god on; Playtest: the game's own)
            var st = SandboxStart.For(w.Kind, m, playtest);
            combatOn = !st.CombatFrozen; god = st.God; panel = st.PanelOpen;
            r.Dev.God = god; r.Dev.Freeze = !combatOn;
            if (st.WavesOff) r.WavesOn = false;
            bool moved = m.Warden && w.Kind == WorldKind.Authored;
            if (moved)
            {
                r.DevSplice(-1);
                r.DevTeleport(r.Mechs[0], r.ExtractX - 40f, r.ExtractZ);   // Warden starts at the extract end of an authored map: the status says so
            }
            pushedRev = session.Rev; if (session.ChangedKnobs().Count > 0) session.PushLive(r);
            SetFree(false);
            status = w.Label + " " + SandboxBar.Sep.Trim() + " " + m.Label + " " + SandboxBar.Sep.Trim() + " Alert " + level + (SandboxCatalogue.WardenNote(w, m).Length > 0 ? " · " + SandboxCatalogue.WardenNote(w, m) : "") + (combatOn ? "" : " · combat frozen: F5 starts it");
        }

        // Inspect (look, combat frozen, god on) or Playtest (the game's state: combat on, god off, panel closed). Same map and raid, no restart (kr0 2026-12-09).
        void SetPlaytest(bool on)
        {
            playtest = on;
            var st = SandboxStart.For(world.Kind, mission, on);
            combatOn = !st.CombatFrozen; god = st.God; panel = st.PanelOpen;
            if (runner.Raid != null) runner.Raid.Dev.Freeze = !combatOn;
            status = on ? "PLAYTEST: combat running, god off. Go Inspect on the top bar goes back." : "INSPECT: combat frozen, god on";
        }

        // ---- free cam and Watch
        void SetFree(bool on)
        {
            if (possess != null && possess.Active)   // possess owns the camera: the fly camera goes off so two scripts never write it
            {
                if (freeNow || (fly != null && fly.enabled)) { freeNow = false; if (fly != null) fly.enabled = false; }
                return;
            }
            if (on == freeNow && runner.CameraFree == on) return;
            freeNow = on; runner.CameraFree = on;
            var cam = runner.Cam != null ? runner.Cam : Camera.main;
            if (on && cam != null)
            {
                // the one fly camera (LabFlyCam: hold RMB look, WASD, Q/E, Shift fast, wheel speed, Home back to the mech); it starts 12 m behind and 8 m above the mech, never inside a building
                if (fly == null) { fly = cam.GetComponent<LabFlyCam>(); if (fly == null) { fly = cam.gameObject.AddComponent<LabFlyCam>(); fly.HomePose = MechPose; } }
                fly.HomePose = MechPose; fly.enabled = true; fly.Home();
            }
            if (!on && fly != null) fly.enabled = false;
            if (!on && runner.Raid != null) { var m = runner.Raid.Mechs[0]; runner.Chase.Yaw = m.Aim * Mathf.Rad2Deg; runner.Chase.Pitch = ChaseCamera.RestPitch; }
            UpdateCursor(true);
        }

        Pose MechPose()
        {
            var m = runner.Raid != null ? runner.Raid.Mechs[0] : null;
            return m == null ? new Pose(Vector3.up * 20f, Quaternion.identity) : LabFlyCam.BehindAbove(new Vector3(m.X, m.Y, m.Z), m.Aim);
        }

        void SetWatch(bool on)
        {
            mode.Watching = on; runner.Autopilot = on; runner.ScriptedInput = null; heldStill = false;
            if (on) panel = false;
            status = on ? "Watching: the AI plays and the camera follows it. F10 takes the mech back." : "You have the mech again where it stands";
        }

        void SetFrozen(bool on)
        {
            mode.Frozen = on; runner.Paused = mode.WantPaused;
            status = on ? "World frozen: the camera is free, . steps one tick, F4 resumes" : "World running";
        }

        void SetEscPause(bool on)
        {
            mode.EscPaused = on; runner.Paused = mode.WantPaused;
            if (on) panel = false;
            UpdateCursor(true);
        }

        static void QuitPlay()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // F12 and the Esc card's Sound button (kr0 2026-12-03; the panel's sound row left 2026-12-09). The mute is the game-wide one (AudioGate.UserMuted): it holds in SailOut scenes and the game too.
        void SetSound(bool on)
        {
            AudioGate.UserMuted = !on;
            if (!on) AudioGate.StopAll();
            AudioListener.volume = AudioGate.Listener(1f);
            status = on ? "Sound on" : "Sound off (also in SailOut and the game until you turn it on: F12)";
        }

        void SetCombat(bool on) { combatOn = on; if (runner.Raid != null) runner.Raid.Dev.Freeze = !on; status = on ? "Combat running" : "Combat FROZEN: enemies hold still, F5 starts it"; }

        void UpdateCursor(bool force)
        {
            if (Application.isBatchMode) return;
            bool playing = runner.Raid != null && runner.Raid.State == RaidState.Playing;
            bool free = Ui || !playing || freeNow;   // the fly camera takes the cursor back (it locks it only while the right mouse button is held)
            if (!force && Ui == uiWas) return;
            uiWas = Ui;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free;
        }

        // ---- frame
        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            if (loadAction != null)
            {
                if (loadDrawn || ++loadWait > 3) { var go = loadAction; loadAction = null; loadDrawn = false; go(); }
                return;
            }
            var k = Keyboard.current;
            bool keys = k != null && SandboxGate.KeysLive(TextFocused, FeedbackModal.OwnsKeys);
            // R after an end: build the Sandbox's raid here (we run before HlRunner, whose own R then finds a live raid and does nothing)
            if (keys && k.rKey.wasPressedThisFrame && runner.Raid.State != RaidState.Playing) { Begin(world, mission); status = "Restarted: " + status; }
            else if (runner.Raid != ours) { Begin(world, mission); status = "The raid restarted: " + status; }   // the end card's own button built a plain raid: put the Sandbox's back
            var raid = runner.Raid;
            if (mode.Reconcile(runner.Autopilot)) status = "Autopilot off (F9): you have the mech again";   // F9 ends Watch
            if (keys)
            {
                if (k[SandboxKeys.Panel].wasPressedThisFrame) panel = !panel;
                if (k[SandboxKeys.Sound].wasPressedThisFrame) SetSound(AudioGate.UserMuted);
                bool playing = raid.State == RaidState.Playing && !(possess != null && possess.Active);
                if (raid.State == RaidState.Playing && k[SandboxKeys.Pause].wasPressedThisFrame) SetEscPause(!mode.EscPaused);
                if (playing && !mode.EscPaused)
                {
                    if (k[SandboxKeys.Again].wasPressedThisFrame && spawner.HasLast) DoSpawn(spawner.Unit, LabSpawner.Where.AimPoint);
                    if (k[SandboxKeys.Freeze].wasPressedThisFrame) SetFrozen(!mode.Frozen);
                    if (k[SandboxKeys.Step].wasPressedThisFrame && mode.Frozen) { runner.StepOnce(); status = "Stepped to tick " + raid.Tick; }
                    if (k[SandboxKeys.Combat].wasPressedThisFrame) SetCombat(!combatOn);
                    if (k[SandboxKeys.Clear].wasPressedThisFrame) DoClear();
                    if (k[SandboxKeys.Watch].wasPressedThisFrame) SetWatch(!mode.Watching);
                }
            }
            if (mode.WantPaused) runner.Paused = true;
            if (Session.Rev != pushedRev) { pushedRev = Session.Rev; Session.PushLive(raid); }   // a Live slider moved: the fight keeps going with the new number
            Review.Frame(panel && tab == Tab.Review && !mode.EscPaused && !freeNow && !mode.Watching, raid, TextFocused, panel ? SandboxLayout.PanelX + SandboxLayout.PanelW + 8f : 0f, barBottom, uiStripH);
            if (!Review.Orbiting) SetFree(mode.WantFree && !(possess != null && possess.Active));   // the Review orbit camera holds runner.CameraFree itself
            // the panel, the Esc card or the feedback card is up: the mouse is free and the mech holds still (not while the AI plays: that is the point of Watch)
            bool watching = mode.Watching;
            bool hold = Ui && !watching && (possess == null || !possess.Active);
            runner.InputMuted = Ui && !watching;
            if (hold)
            {
                var m = raid.Mechs[0]; var held = PilotInput.Make(0, 0, m.AimX, m.AimY, m.AimZ, 0);
                if (Tune.Powers.TraceHeld(raid)) held = held.WithSlot(HlTune.PingSlot, m.X, m.Y, m.Z);   // Tune > Powers "Cast Trace (R)": R rides the held input for one tick (slice 9)
                runner.ScriptedInput = held; heldStill = true;
            }
            else if (heldStill) { runner.ScriptedInput = null; heldStill = false; }
            UpdateCursor(false);
            if (possess != null && possess.Status.Length > 0 && possess.Status != lastPossess) { lastPossess = possess.Status; status = lastPossess; }
            raid.Dev.God = god; raid.Dev.Freeze = !combatOn;   // every frame: DevHost.ApplySession resets Dev to the console session on each new raid, after Adopt
            AudioListener.volume = AudioGate.Listener(1f);   // the scene has no HlGame to own the listener: the Sandbox's sound switch does
            if (fly != null) fly.Blocked = mode.EscPaused || !keys || (possess != null && possess.Active) || (feedback != null && feedback.Busy);
        }
        string lastPossess = "";
        float uiStripH = 30f;   // the key strip's height in IMGUI units, from the last draw
        LabSession Session => session;

        // Spawn (kr0 2026-12-09, playtest finding 8): a spawn at the aim that would land within 4 m of the mech goes ahead instead, and the camera turns to the new mob; the status names it and its distance.
        public const float MinAimSpawnM = 4f;

        int DoSpawn(LabUnit unit, LabSpawner.Where place)
        {
            var raid = runner.Raid; var me = raid.Mechs[0];
            if (place == LabSpawner.Where.AimPoint)
            {
                float dx = me.AimX - me.X, dz = me.AimZ - me.Z;
                if (dx * dx + dz * dz < MinAimSpawnM * MinAimSpawnM) place = LabSpawner.Where.Ahead;
            }
            int before = raid.Enemies.Count;
            int n = spawner.Spawn(raid, unit, place);
            if (n == 0) { status = "Nothing spawned (the raid is over, or no standable point there)"; return 0; }
            if (unit == LabUnit.Warden) runner.RefreshMechViews();
            Enemy last = null;
            for (int i = raid.Enemies.Count - 1; i >= before; i--) if (raid.Enemies[i].Alive) { last = raid.Enemies[i]; break; }
            string what = LabSpawner.Name(unit) + (n > 1 ? "s" : "");
            if (last == null) { status = $"Spawned {n} {what}"; return n; }
            float ex = last.X - me.X, ez = last.Z - me.Z;
            status = $"Spawned {n} {what}: " + (n > 1 ? "the last is " : "") + $"{Mathf.Sqrt(ex * ex + ez * ez):0} m away" + (place == LabSpawner.Where.Ahead && spawner.Place == LabSpawner.Where.AimPoint ? " (the aim was under 4 m, so ahead)" : "") + ", the camera turned to it." + (unit == LabUnit.Juggernaut || unit == LabUnit.Warden ? " The boss name card is the game's HUD." : "");
            if (!freeNow && !mode.Watching && possess != null && !possess.Active && runner.Chase != null)
                runner.Chase.Yaw = Mathf.Atan2(ex, ez) * Mathf.Rad2Deg;   // the sim's forward is (sin a, cos a): the chase camera looks along it
            return n;
        }

        void DoClear() { spawner.Clear(runner.Raid); status = "Cleared all enemies"; }

        SandboxState State => new SandboxState
        {
            Panel = panel, Playing = runner.Raid != null && runner.Raid.State == RaidState.Playing, Paused = mode.EscPaused, Frozen = mode.Frozen, Watching = mode.Watching, FreeCam = freeNow,
            CombatOn = combatOn, HasLast = spawner.HasLast, Muted = AudioGate.UserMuted, Pick = LabSpawner.Name(spawner.Unit), Possessing = possess != null && possess.Active,
            Puppet = possess != null && possess.Body != null ? LabPossess.Controls(possess.Body, KeyMap.Current) : null,
        };

        /// <summary>Every Sandbox text field is named with the sb. prefix, so one test covers them all.</summary>
        public static bool IsSandboxField(string focused) => focused != null && focused.StartsWith("sb.", System.StringComparison.Ordinal);

        // ---- IMGUI
        void OnGUI()
        {
            if (runner == null || runner.Raid == null || FeedbackModal.Capturing) { TextFocused = false; return; }   // the feedback screenshot is taken with the panel hidden
            if (Event.current.type == EventType.Repaint) { var f = GUI.GetNameOfFocusedControl(); TextFocused = IsSandboxField(f); }
            LabUi.Begin(out float w, out float h);
            DrawMain(w, h);
            if (loadAction != null) DrawLoading(w, h);   // last, so it is on top of the panel
        }

        void DrawLoading(float w, float h)
        {
            var r = new Rect(w / 2 - 190, h / 2 - 50, 380, 100);
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x + 12, r.y + 14, r.width - 24, 34), "<b>Loading " + loadingLabel + "...</b>", LabUi.Heading);
            GUI.Label(new Rect(r.x + 12, r.y + 54, r.width - 24, 36), "The screen holds still for a few seconds while it builds.", LabUi.Small);
            if (Event.current.type == EventType.Repaint) loadDrawn = true;
        }

        void DrawMain(float w, float h)
        {
            DrawTopBar(w, h);
            // the key strip wraps onto lines of whole entries (1920 px holds about 190 characters a line)
            var lines = SandboxKeys.StripLines(State, KeyMap.Current);
            float stripH = 8 + 22 * Mathf.Max(1, lines.Count);
            uiStripH = stripH;
            GUI.Box(new Rect(0, h - stripH, w, stripH), GUIContent.none);
            for (int i = 0; i < lines.Count; i++) GUI.Label(new Rect(8, h - stripH + 4 + 22 * i, w - 16, 22), lines[i], LabUi.Help);
            if (feedback != null && feedback.Busy) return;
            if (mode.EscPaused) DrawPauseCard(w, h);
            if (!panel) return;
            // the left panel ends above the HUD's bottom-left bars and power tiles; the slider column starts below the top-right alert and objectives
            float k = LabUi.Scale(Screen.height);
            DrawPanel(new Rect(SandboxLayout.PanelX, 8, SandboxLayout.PanelW, SandboxLayout.LeftPanelHeight(h, stripH, Screen.height, k)));
            if (tab == Tab.Tune && Tune.NumbersOpen && Tune.SlidersOpen)
            {
                // below the OBJECTIVES box and above the minimap radar (kr0 2026-12-09, QA: it covered both)
                DrawSliders(new Rect(w - 428, SandboxLayout.SliderTop(Screen.height, k), 420, SandboxLayout.SliderHeight(Screen.height, k)));
            }
        }

        // Top bar (kr0 2026-12-09): where you are (map, mission, alert), previous and next map, the state chips, the three switches that matter (Inspect/Playtest, God, Restart), the last action under it.
        // It sits between the panel (or the scrap counter when the panel is hidden) and the HUD's top-right column (SandboxLayout.TopBarSpan); a long title is cut with "...".
        GUIStyle barBold;
        void DrawTopBar(float w, float h)
        {
            float k = LabUi.Scale(Screen.height);
            SandboxLayout.TopBarSpan(w, panel, Screen.height, k, out float left, out float right);
            float bw = right - left, x = left, bh = SandboxLayout.TopBarHeight(bw); barBottom = 6f + bh + 2f;
            bool stacked = SandboxLayout.TopBarStacked(bw);
            if (barBold == null) { barBold = new GUIStyle(LabUi.Help) { fontStyle = FontStyle.Bold }; }
            GUI.Box(new Rect(x, 6, bw, bh), GUIContent.none);
            if (GUI.Button(new Rect(x + 8, 8, 32, 26), "<", LabUi.Mini)) PickMap(-1);
            if (GUI.Button(new Rect(x + 42, 8, 32, 26), ">", LabUi.Mini)) PickMap(1);
            string chips = string.Join("  ·  ", SandboxBar.Chips(playtest, mode.EscPaused, combatOn, god, mode.Frozen, mode.Watching, AudioGate.UserMuted));
            string title = SandboxBar.Title(WorldName, MissionName, level);
            float bx, titleW, chipsW, chipsY, statusY;
            if (stacked)
            {
                titleW = bw - 78 - 8; bx = x + 8; chipsW = bw - 20; chipsY = 66; statusY = 88;
                float bwid = (bw - 16 - 8) / 3f;
                if (GUI.Button(new Rect(bx, 36, bwid, 26), "Restart")) StartMission(mission);
                if (GUI.Button(new Rect(bx + bwid + 4, 36, bwid, 26), playtest ? "Go Inspect" : "Go Playtest")) SetPlaytest(!playtest);
                if (GUI.Button(new Rect(bx + 2 * (bwid + 4), 36, bwid, 26), god ? "God: on" : "God: off")) god = !god;
            }
            else
            {
                titleW = bw - 78 - 356; bx = x + bw - 350; chipsW = bw - 360; chipsY = 30; statusY = 46;
                if (GUI.Button(new Rect(bx, 8, 100, 26), "Restart")) StartMission(mission);
                if (GUI.Button(new Rect(bx + 104, 8, 130, 26), playtest ? "Go Inspect" : "Go Playtest")) SetPlaytest(!playtest);
                if (GUI.Button(new Rect(bx + 238, 8, 104, 26), god ? "God: on" : "God: off")) god = !god;
            }
            GUI.Label(new Rect(x + 78, 8, titleW, 26), LabUi.Ellipsize(title, barBold, titleW - 24f), barBold);
            GUI.Label(new Rect(x + 10, chipsY, chipsW, 22), "<color=#ffb36a>" + LabUi.Ellipsize(chips, LabUi.Help, chipsW - 24f) + "</color>", LabUi.Help);
            GUI.Label(new Rect(x + 10, statusY, bw - 20, 20), LabUi.Ellipsize(status, LabUi.Small, bw - 24f), LabUi.Small);
        }

        // The Sandbox's own Esc pause: the scene has no HlGame, so no game pause menu. The world is frozen (runner.Paused), the camera stays on the mech.
        void DrawPauseCard(float w, float h)
        {
            var r = new Rect(w / 2 - 130, h / 2 - 140, 260, 280);
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.Label("<b>PAUSED</b>", LabUi.Heading);
            if (LabUi.Btn("Resume (Esc)", GUILayout.Height(36))) SetEscPause(false);
            if (LabUi.Btn("Restart mission", GUILayout.Height(36))) { SetEscPause(false); StartMission(mission); }
            if (LabUi.Btn("Open panel (F6)", GUILayout.Height(36))) { SetEscPause(false); panel = true; }
            if (LabUi.Btn(AudioGate.UserMuted ? "Sound on (F12)" : "Sound off (F12)", GUILayout.Height(36))) SetSound(AudioGate.UserMuted);
            if (LabUi.Btn(Application.isEditor ? "Quit Play" : "Quit", GUILayout.Height(36))) QuitPlay();
            GUILayout.EndArea();
        }

        void DrawPanel(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            // six tabs in two rows of three: one row of six does not fit a 380 unit panel
            var tabs = (Tab[])System.Enum.GetValues(typeof(Tab));
            for (int row = 0; row < tabs.Length; row += 3)
            {
                GUILayout.BeginHorizontal();
                for (int i = row; i < row + 3 && i < tabs.Length; i++) if (LabUi.Select(tab == tabs[i], tabs[i].ToString())) tab = tabs[i];
                GUILayout.EndHorizontal();
            }
            if (tab == Tab.Tune) Tune.DrawHead();   // the sub-tab buttons stay put: outside the scroll view
            int si = tab == Tab.Tune ? tabs.Length + (int)Tune.Current : (int)tab;
            scrollTab[si] = LabUi.BeginScroll(scrollTab[si], SandboxLayout.PanelInner(r.width));
            switch (tab)
            {
                case Tab.Play: DrawPlay(); break;
                case Tab.Spawn: DrawSpawn(); break;
                case Tab.Review: Review.Draw(); break;
                case Tab.Look: Look.Draw(); break;
                case Tab.Tune: Tune.Draw(); break;
                default: DrawTools(); break;
            }
            LabUi.EndScroll();
            GUILayout.EndArea();
        }

        // Play: where and what in one tab (kr0 2026-12-09): the Hardlight maps, the missions the loaded map hosts, the alert, Restart and Inspect/Playtest, the run switches, and last the SailOut scenes that leave the Sandbox.
        void DrawPlay()
        {
            GUILayout.Label("Loaded: <b>" + WorldName + "</b> · " + MissionName + " · Alert " + level + "\n< > in the top bar step through the maps.", LabUi.Small, LabUi.Fit);
            GUILayout.Label("MAPS", LabUi.Heading);
            foreach (var w in worlds)
            {
                if (w.Group != SandboxCatalogue.GroupHardlight) continue;
                GUI.enabled = w.Pickable;
                if (LabUi.Select(w == world, w.Label + (w.Note != null && w.Pickable ? "   · " + w.Note : ""))) Pick(w);
                GUI.enabled = true;
                if (!w.Pickable) GUILayout.Label("   greyed: " + w.Disabled, LabUi.Small, LabUi.Fit);
            }
            GUILayout.Label("A new map starts as Walk: pick a mission to run one.", LabUi.Small, LabUi.Fit);
            if (world != null && world.Kind == WorldKind.OpenArena)
            {
                bool c = LabUi.Check(cover, "Open Arena cover props");
                if (c != cover) { cover = c; StartMission(mission); }
            }

            GUILayout.Label("MISSIONS ON " + WorldName.ToUpperInvariant(), LabUi.Heading);
            bool arena = SandboxStart.IsArena(world.Kind);
            if (arena) GUILayout.Label(world.Label + " hosts Walk only (it has no mission sites): use the Spawn tab for fights.", LabUi.Small, LabUi.Fit);
            foreach (var m in missions)
            {
                string block = SandboxCatalogue.MissionBlock(world, m);
                if (arena && !m.Walk) continue;   // the line above says it once instead of five greyed rows
                GUI.enabled = block == null;
                if (LabUi.Select(m == mission, m.Label)) StartMission(m);
                GUI.enabled = true;
                if (block != null) GUILayout.Label("   greyed: " + block, LabUi.Small, LabUi.Fit);
                else if (m == mission) GUILayout.Label("   " + SandboxCatalogue.MissionNote(world, m), LabUi.Small, LabUi.Fit);
            }
            GUILayout.BeginHorizontal();
            if (LabUi.Btn("Restart", GUILayout.Height(30))) StartMission(mission);
            if (LabUi.Btn(playtest ? "Go Inspect" : "Go Playtest", GUILayout.Height(30))) SetPlaytest(!playtest);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Alert {level} / 5", GUILayout.Width(120));
            if (LabUi.Btn("-", LabUi.Mini, GUILayout.Width(34))) level = Mathf.Max(1, level - 1);
            if (LabUi.Btn("+", LabUi.Mini, GUILayout.Width(34))) level = Mathf.Min(5, level + 1);
            GUILayout.EndHorizontal();
            GUILayout.Label("A new alert applies at the next start or restart.", LabUi.Small, LabUi.Fit);

            GUILayout.Label("RUN CONTROL", LabUi.Heading);
            GUI.contentColor = combatOn ? Green : Red;
            if (LabUi.Btn(combatOn ? "Stop combat (F5)" : "Start combat (F5)", GUILayout.Height(30))) SetCombat(!combatOn);
            GUI.contentColor = Color.white;
            if (LabUi.Btn(mode.Frozen ? "Unfreeze the world (F4)" : "Freeze the world (F4)", GUILayout.Height(30))) SetFrozen(!mode.Frozen);
            if (LabUi.Btn(mode.Watching ? "Take the mech back (F10)" : "Watch the AI play (F10)", GUILayout.Height(30))) SetWatch(!mode.Watching);
            mode.FreeManual = LabUi.Check(mode.FreeManual, "Free camera");
            GUILayout.Label("Hold RMB to look, WASD to fly, Q/E up and down, Shift fast, wheel speed, Home back to the mech.", LabUi.Small, LabUi.Fit);

            GUILayout.Label("OTHER SCENES (leave the Sandbox)", LabUi.Heading);
            GUILayout.Label("These open their own scene and replace the Sandbox (Play stays on). Your map, mission, alert and sliders are kept; F6 there comes back.", LabUi.Small, LabUi.Fit);
            foreach (var w in worlds)
            {
                if (w.Group == SandboxCatalogue.GroupHardlight) continue;
                GUI.enabled = w.Pickable;
                if (LabUi.Select(false, w.Label + (w.Note != null && w.Pickable ? "   · " + w.Note : ""))) Pick(w);
                GUI.enabled = true;
                if (!w.Pickable) GUILayout.Label("   greyed: " + w.Disabled, LabUi.Small, LabUi.Fit);
            }
        }

        void DrawSpawn()
        {
            var raid = runner.Raid; var sp = spawner;
            GUILayout.Label("SPAWN", LabUi.Heading);
            for (int i = 0; i < LabSpawner.Units.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + 2 && j < LabSpawner.Units.Length; j++)
                {
                    var u = LabSpawner.Units[j];
                    bool picked = sp.Place == LabSpawner.Where.AimPoint && sp.HasLast && sp.Unit == u;
                    GUI.contentColor = picked ? Orange : Color.white;
                    if (LabUi.Btn((picked ? "> " : "") + LabSpawner.Name(u) + (sp.ByUnit[j] > 0 ? $"  ({sp.ByUnit[j]})" : ""), GUILayout.Height(30)))
                    {
                        if (sp.Place == LabSpawner.Where.AimPoint) { sp.Pick(u); status = $"Picked {LabSpawner.Name(u)}: F6 closes the panel, aim, F3 spawns it there"; }
                        else DoSpawn(u, sp.Place);
                    }
                    GUI.contentColor = Color.white;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label($"How many: {sp.Count}", GUILayout.Width(120));
            if (LabUi.Btn("-", LabUi.Mini, GUILayout.Width(34))) sp.Count = Mathf.Max(1, sp.Count - 1);
            if (LabUi.Btn("+", LabUi.Mini, GUILayout.Width(34))) sp.Count = Mathf.Min(24, sp.Count + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (LabUi.Select(sp.Place == LabSpawner.Where.Ahead, $"{sp.Distance:0} m ahead")) sp.Place = LabSpawner.Where.Ahead;
            if (LabUi.Select(sp.Place == LabSpawner.Where.AimPoint, "At the aim (F3)")) sp.Place = LabSpawner.Where.AimPoint;
            GUILayout.EndHorizontal();
            if (LabUi.Btn("Clear all enemies (F7)")) DoClear();
            int alive = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Kind != EnemyKind.Part) alive++;
            GUILayout.Label($"Alive now: {alive} · spawned this raid: {sp.Total}", LabUi.Small, LabUi.Fit);
            GUILayout.Label("POSSESS", LabUi.Heading);
            var pb = possess != null ? possess.Body : null;
            if (pb != null)
            {
                GUILayout.Label("Driving the " + LabPossess.KindName(pb).ToLowerInvariant() + $" · armour {pb.Hp:0} / {pb.MaxHp:0}. Your mech fights on autopilot.", LabUi.Small, LabUi.Fit);
                if (LabUi.Btn("Back to the mech (P)", GUILayout.Height(30))) possess.End("Back in your mech");
            }
            else
            {
                GUILayout.Label("Aim at an enemy and press P (or the nearest in front is taken): you drive it, your mech fights on autopilot.", LabUi.Small, LabUi.Fit);
                if (LabUi.Btn("Possess the aimed enemy (P)", GUILayout.Height(30))) possess.TryPossess();
            }
        }

        void DrawSliders(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Find", GUILayout.Width(40)); GUI.SetNextControlName(FilterField); filter = LabUi.Field(filter);
            if (LabUi.Btn("x", LabUi.Mini, GUILayout.Width(26))) filter = "";
            if (LabUi.Btn("Hide", GUILayout.Width(52))) { Tune.SlidersOpen = false; status = "Slider column hidden: the Tune tab's check box brings it back"; }
            GUILayout.EndHorizontal();
            scrollR = LabUi.BeginScroll(scrollR, r.width - SandboxLayout.PanelInnerPad);
            foreach (var g in LabKnobs.Groups)
            {
                bool any = false; foreach (var kn in LabKnobs.All) if (kn.Group == g && kn.Live && Shown(kn)) { any = true; break; }
                if (!any) continue;
                bool shut = folded.Contains(g) && filter.Length == 0;
                if (LabUi.Btn((shut ? "+ " : "- ") + g.ToUpperInvariant(), LabUi.Heading)) { if (shut) folded.Remove(g); else folded.Add(g); }
                if (shut) continue;
                foreach (var kn in LabKnobs.All) if (kn.Group == g && kn.Live && Shown(kn)) DrawKnob(kn);
            }
            LabUi.EndScroll();
            GUILayout.EndArea();
        }

        bool Shown(Knob k) => filter.Length == 0 || k.Key.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0;

        static string Fmt(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        void DrawKnob(Knob k)
        {
            bool changed = session.Changed(k); float v = session.Get(k);
            GUI.contentColor = changed ? Orange : Color.white;
            GUILayout.BeginHorizontal();
            if (k.IsFlag) { bool on = LabUi.Check(v >= 0.5f, k.Key); if (on != (v >= 0.5f)) session.Set(k, on ? 1f : 0f); }
            else
            {
                GUILayout.Label(k.Key, GUILayout.Width(118));
                float nv = GUILayout.HorizontalSlider(v, k.Min, k.Max);
                if (k.IsInt) nv = Mathf.Round(nv);
                if (!Mathf.Approximately(nv, v)) session.Set(k, nv);
                GUILayout.Label(Fmt(session.Get(k)), GUILayout.Width(52));
            }
            GUI.contentColor = k.NewSpawns ? Grey : Green;
            GUILayout.Label(k.NewSpawns ? "SPAWNS" : "LIVE", LabUi.Small, GUILayout.Width(58));   // LIVE: the running fight changes; SPAWNS: new spawns and waves only (Knob.Tag)
            GUI.contentColor = Color.white;
            if (LabUi.Btn("r", LabUi.Mini, GUILayout.Width(26))) session.Set(k, k.Default);
            GUILayout.EndHorizontal();
        }

        // Tool scenes by name, wherever the scene reorganisation has put them (the first path that exists).
        static readonly (string label, string[] paths)[] ToolScenes =
        {
            ("Showroom (assets and animations)", new[] { "Assets/Scenes/Tools/HardlightShowroom.unity", "Assets/Scenes/HardlightShowroom.unity" }),
            ("Kitbash Preview (kit pieces)", new[] { "Assets/Scenes/Tools/KitbashPreview.unity", "Assets/Hardlight/Lab/KitbashPreview.unity" }),
        };
        const string LatestGame = "Assets/Scenes/Metr0niks - Latest Game.unity";

        static string First(string[] paths) { foreach (var p in paths) if (File.Exists(p)) return p; return null; }

        void DrawTools()
        {
            GUILayout.Label("TOOL SCENES", LabUi.Heading);
            GUILayout.Label("These replace the Sandbox scene while you use them. Your map, mission, alert and slider changes are kept: F6 there opens a panel with Back to Sandbox (the Showroom: F6 or F10).", LabUi.Small, LabUi.Fit);
            foreach (var (label, paths) in ToolScenes)
            {
                string p = First(paths); GUI.enabled = p != null;
                if (LabUi.Btn(label, GUILayout.Height(30))) OpenScene(label, p);
                GUI.enabled = true;
                if (p == null) GUILayout.Label("   greyed: scene not found", LabUi.Small, LabUi.Fit);
            }
            GUILayout.Label("GARAGE", LabUi.Heading);
            GUILayout.Label("There is no garage in the Sandbox yet: it runs without the game's title and map flow. The button leaves the Sandbox for the Latest Game scene, where the real garage is (your setup is kept for the way back).", LabUi.Small, LabUi.Fit);
            string g = File.Exists(LatestGame) ? LatestGame : null; GUI.enabled = g != null;
            if (LabUi.Btn("Open Metr0niks - Latest Game (garage)", GUILayout.Height(30))) OpenScene("Latest Game", g);
            GUI.enabled = true;
        }
    }
}
