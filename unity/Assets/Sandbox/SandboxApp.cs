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
    // panel (kr0 2026-12-09: one start state, Inspect = combat frozen and god on, Playtest = the game's own; top bar with map, mission, alert and state chips): World (every map, SailOut levels), Mission (any mission the loaded map can host), Spawn (any unit, possess), Tuning (the Lab's live
    // sliders), Tools. It only calls the game's own entry points: RaidSpec, HlRunner.Restart and Spec, the Dev flags, Raid.SpawnAt and DevTeleport,
    // runner.Paused and StepOnce, runner.Autopilot and CameraFree. It holds no rule and never moves a body (except Raid.DevTeleport). Editor and
    // dev builds only: the scene is not in Build Settings, and no game assembly references this one.
    [DefaultExecutionOrder(-100)]
    public sealed class SandboxApp : MonoBehaviour
    {
        enum Tab { World, Mission, Spawn, Review, Tuning, Tools }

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
        public SandboxReview Review { get; private set; }   // the Review tab (mobs and animations); SandboxFeedback reads what is on show

        HlRunner runner;
        LabPossess possess; SandboxFeedback feedback;
        readonly LabSpawner spawner = new LabSpawner();
        readonly LabSession session = new LabSession();
        List<WorldEntry> worlds; List<MissionEntry> missions;
        WorldEntry world; MissionEntry mission;
        Tab tab = Tab.World;
        readonly SandboxMode mode = new SandboxMode();
        int level = 1, pushedRev;   // 1: HlRunner.Awake builds the first raid at level 1, and the Sandbox adopts it instead of building again
        bool panel = true, god = true, combatOn = false, playtest, freeNow, cover = true, uiWas, heldStill;
        Raid ours;
        float yaw, pitch;
        string status = "Sandbox ready", filter = "", presetName = "my-preset";
        string[] presets = new string[0];
        Vector2 scrollL, scrollR;
        readonly HashSet<string> folded = new HashSet<string>();
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f), Green = new Color(0.45f, 0.95f, 0.55f), Red = new Color(1f, 0.4f, 0.4f), Grey = new Color(0.5f, 0.52f, 0.58f);
        const string FilterField = "sb.find", PresetField = "sb.preset";

        bool Ui => panel || mode.EscPaused || (feedback != null && feedback.Busy);

        // The world flags are statics read inside a Raid constructor (ArenaGen.Open): clear them on every Play start, also with domain reload off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ArenaGen.Open = false; ArenaGen.OpenCover = true; District.FoundryMapName = "foundry"; }

        // before HlRunner.Awake builds its first raid: that raid is the open arena, not the whole Undercity
        void Awake()
        {
            worlds = SandboxCatalogue.Worlds(); missions = SandboxCatalogue.Missions();
            world = worlds.Find(w => w.Kind == WorldKind.OpenArena); mission = missions[0];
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
            Review = new SandboxReview(runner, possess, SetCombat, s => status = s);
            possess.TextBlocked = () => TextFocused;
            presets = LabSession.PresetNames(LabPaths.Presets);
            Adopt(world, mission);   // the raid HlRunner.Awake built from our Spec is the one we want: no second build
        }

        void OnDestroy()
        {
            Review?.Dispose();
            ArenaGen.Open = false; ArenaGen.OpenCover = true;
            District.FoundryMapName = "foundry";   // the shipped map is the default everywhere else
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
            var m = mission;
            if (SandboxCatalogue.MissionBlock(w, m) != null) m = missions[0];   // the new map cannot host it: fall back to Walk
            Begin(w, m);
        }

        void OpenSailOut(WorldEntry w)
        {
#if UNITY_EDITOR
            if (w.Kind == WorldKind.SailOutLevel) UnityEditor.SessionState.SetString(SandboxCatalogue.SailOutLevelKey, w.Label);
#endif
            status = LabScenes.Load(w.Scene) ? "Loading " + w.Label : "Could not load " + w.Scene;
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
            combatOn = !st.CombatFrozen; god = st.God;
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
            status = w.Label + " " + SandboxBar.Sep.Trim() + " " + m.Label + " " + SandboxBar.Sep.Trim() + " Alert " + level + (moved ? " · the mech starts 40 m from the extract (Warden)" : "") + (combatOn ? "" : " · combat frozen: F5 starts it");
        }

        // Inspect (look, combat frozen, god on) or Playtest (the game's state: combat on, god off, panel closed). Same map and raid, no restart (kr0 2026-12-09).
        void SetPlaytest(bool on)
        {
            playtest = on;
            var st = SandboxStart.For(world.Kind, mission, on);
            combatOn = !st.CombatFrozen; god = st.God; panel = st.PanelOpen;
            if (runner.Raid != null) runner.Raid.Dev.Freeze = !combatOn;
            status = on ? "PLAYTEST: combat running, god off. Restart or the top bar goes back to Inspect." : "INSPECT: combat frozen, god on";
        }

        // ---- free cam and Watch
        void SetFree(bool on)
        {
            if (possess != null && possess.Active) return;     // possess owns the camera
            if (on == freeNow && runner.CameraFree == on) return;
            freeNow = on; runner.CameraFree = on;
            var cam = runner.Cam != null ? runner.Cam : Camera.main;
            if (on && cam != null) { var e = cam.transform.eulerAngles; yaw = e.y; pitch = e.x > 180 ? e.x - 360 : e.x; }
            if (!on && runner.Raid != null) { var m = runner.Raid.Mechs[0]; runner.Chase.Yaw = m.Aim * Mathf.Rad2Deg; runner.Chase.Pitch = ChaseCamera.RestPitch; }
            UpdateCursor(true);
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
            bool free = Ui || !playing;
            if (!force && Ui == uiWas) return;
            uiWas = Ui;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free;
        }

        // ---- frame
        void Update()
        {
            if (runner == null || runner.Raid == null) return;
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
            Review.Frame(panel && tab == Tab.Review && !mode.EscPaused && !freeNow && !mode.Watching, raid, TextFocused);
            if (!Review.Orbiting) SetFree(mode.WantFree && !(possess != null && possess.Active));   // the Review orbit camera holds runner.CameraFree itself
            // the panel, the Esc card or the feedback card is up: the mouse is free and the mech holds still (not while the AI plays: that is the point of Watch)
            bool watching = mode.Watching;
            bool hold = Ui && !watching && (possess == null || !possess.Active);
            runner.InputMuted = Ui && !watching;
            if (hold) { var m = raid.Mechs[0]; runner.ScriptedInput = PilotInput.Make(0, 0, m.AimX, m.AimY, m.AimZ, 0); heldStill = true; }
            else if (heldStill) { runner.ScriptedInput = null; heldStill = false; }
            UpdateCursor(false);
            if (possess != null && possess.Status.Length > 0 && possess.Status != lastPossess) { lastPossess = possess.Status; status = lastPossess; }
            raid.Dev.God = god;
            AudioListener.volume = AudioGate.Listener(1f);   // the scene has no HlGame to own the listener: the Sandbox's sound switch does
            FlyCamera(k, keys);
        }
        string lastPossess = "";
        LabSession Session => session;

        void FlyCamera(Keyboard k, bool keys)
        {
            if (!freeNow || k == null || runner.Cam == null) return;
            var t = runner.Cam.transform; var mo = Mouse.current;
            if (!Ui && mo != null && Cursor.lockState == CursorLockMode.Locked)
            { var d = mo.delta.ReadValue(); yaw += d.x * 0.15f; pitch = Mathf.Clamp(pitch - d.y * 0.15f, -89f, 89f); }
            t.rotation = Quaternion.Euler(pitch, yaw, 0f);
            if (!keys) return;
            float sp = (k.leftShiftKey.isPressed ? 120f : 30f) * Time.unscaledDeltaTime;
            var mv = Vector3.zero;
            if (k.wKey.isPressed) mv += Vector3.forward; if (k.sKey.isPressed) mv += Vector3.back;
            if (k.dKey.isPressed) mv += Vector3.right; if (k.aKey.isPressed) mv += Vector3.left;
            if (k.eKey.isPressed) mv += Vector3.up; if (k.qKey.isPressed) mv += Vector3.down;
            t.position += t.rotation * mv * sp;
        }

        int DoSpawn(LabUnit unit, LabSpawner.Where place)
        {
            int n = spawner.Spawn(runner.Raid, unit, place);
            status = n == 0 ? "Nothing spawned (the raid is over, or no standable point there)" : $"Spawned {n} {LabSpawner.Name(unit)}" + (n > 1 ? "s" : "");
            if (n > 0 && unit == LabUnit.Warden) runner.RefreshMechViews();
            return n;
        }

        void DoClear() { spawner.Clear(runner.Raid); status = "Cleared all enemies"; }

        SandboxState State => new SandboxState
        {
            Panel = panel, Playing = runner.Raid != null && runner.Raid.State == RaidState.Playing, Paused = mode.EscPaused, Frozen = mode.Frozen, Watching = mode.Watching, FreeCam = freeNow,
            CombatOn = combatOn, HasLast = spawner.HasLast, Muted = AudioGate.UserMuted, Pick = LabSpawner.Name(spawner.Unit), Possessing = possess != null && possess.Active,
            Puppet = possess != null && possess.Body != null ? LabPossess.Controls(possess.Body, KeyMap.Current) : null,
        };

        // ---- IMGUI
        void OnGUI()
        {
            if (runner == null || runner.Raid == null || FeedbackModal.Capturing) { TextFocused = false; return; }   // the feedback screenshot is taken with the panel hidden
            if (Event.current.type == EventType.Repaint) { var f = GUI.GetNameOfFocusedControl(); TextFocused = f == FilterField || f == PresetField; }
            LabUi.Begin(out float w, out float h);
            DrawTopBar(w);
            var strip = new Rect(0, h - 36, w, 36);
            GUI.Box(strip, GUIContent.none);
            GUI.Label(new Rect(8, h - 33, w - 16, 30), SandboxKeys.StripText(State, KeyMap.Current), LabUi.Help);
            if (feedback != null && feedback.Busy) return;
            if (mode.EscPaused) DrawPauseCard(w, h);
            if (!panel) return;
            DrawPanel(new Rect(8, 8, 380, h - 8 - 36 - 8));
            if (tab == Tab.Tuning) DrawSliders(new Rect(w - 428, 8, 420, h - 8 - 36 - 8));
        }

        // Top bar (kr0 2026-12-09): where you are (map, mission, alert), the state chips, the three switches that matter (Inspect/Playtest, God, Restart), the last action under it.
        void DrawTopBar(float w)
        {
            float left = panel ? 396 : 8, right = panel && tab == Tab.Tuning ? w - 436 : w - 8;   // between the panel and the slider column, so neither hides it
            float bw = Mathf.Clamp(right - left, 560, 860), x = Mathf.Max(8, left + (right - left - bw) / 2);
            GUI.Box(new Rect(x, 6, bw, 62), GUIContent.none);
            GUI.Label(new Rect(x + 10, 8, bw - 20, 26), "<b>" + SandboxBar.Title(WorldName, MissionName, level) + "</b>", LabUi.Help);
            string chips = string.Join("  ·  ", SandboxBar.Chips(playtest, mode.EscPaused, combatOn, god, mode.Frozen, mode.Watching, AudioGate.UserMuted));
            GUI.Label(new Rect(x + 10, 30, bw - 360, 22), "<color=#ffb36a>" + chips + "</color>", LabUi.Help);
            var bx = x + bw - 350;
            if (GUI.Button(new Rect(bx, 8, 100, 26), "Restart")) Begin(world, mission);
            if (GUI.Button(new Rect(bx + 104, 8, 130, 26), playtest ? "Go Inspect" : "Go Playtest")) SetPlaytest(!playtest);
            if (GUI.Button(new Rect(bx + 238, 8, 104, 26), god ? "God: on" : "God: off")) god = !god;
            GUI.Label(new Rect(x + 10, 46, bw - 20, 20), status, LabUi.Small);
        }

        // The Sandbox's own Esc pause: the scene has no HlGame, so no game pause menu. The world is frozen (runner.Paused), the camera stays on the mech.
        void DrawPauseCard(float w, float h)
        {
            var r = new Rect(w / 2 - 130, h / 2 - 140, 260, 280);
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.Label("<b>PAUSED</b>", LabUi.Heading);
            if (GUILayout.Button("Resume (Esc)", GUILayout.Height(36))) SetEscPause(false);
            if (GUILayout.Button("Restart mission", GUILayout.Height(36))) Begin(world, mission);
            if (GUILayout.Button("Open panel (F6)", GUILayout.Height(36))) { SetEscPause(false); panel = true; }
            if (GUILayout.Button(AudioGate.UserMuted ? "Sound on (F12)" : "Sound off (F12)", GUILayout.Height(36))) SetSound(AudioGate.UserMuted);
            if (GUILayout.Button(Application.isEditor ? "Quit Play" : "Quit", GUILayout.Height(36))) QuitPlay();
            GUILayout.EndArea();
        }

        void DrawPanel(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.BeginHorizontal();
            foreach (Tab t in System.Enum.GetValues(typeof(Tab))) if (LabUi.Select(tab == t, t.ToString())) tab = t;
            GUILayout.EndHorizontal();
            scrollL = GUILayout.BeginScrollView(scrollL);
            switch (tab)
            {
                case Tab.World: DrawWorld(); break;
                case Tab.Mission: DrawMission(); break;
                case Tab.Spawn: DrawSpawn(); break;
                case Tab.Review: Review.Draw(); break;
                case Tab.Tuning: DrawTuningTab(); break;
                default: DrawTools(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawWorld()
        {
            GUILayout.Label("Loaded: <b>" + WorldName + "</b> · " + MissionName, LabUi.Small);
            string group = null;
            foreach (var w in worlds)
            {
                if (w.Group != group) { group = w.Group; GUILayout.Label(group.ToUpperInvariant(), LabUi.Heading); }
                bool loaded = w == world;
                GUI.enabled = w.Pickable;
                if (LabUi.Select(loaded, w.Label + (w.Note != null && w.Pickable ? "   · " + w.Note : ""))) Pick(w);
                GUI.enabled = true;
                if (!w.Pickable) GUILayout.Label("   greyed: " + w.Disabled, LabUi.Small);
            }
            GUILayout.Label("SAILOUT levels and scenes open their own scene (Play stays on). F6 there comes back to the Sandbox.", LabUi.Small);
            if (world != null && world.Kind == WorldKind.OpenArena)
            {
                GUILayout.Label("OPEN ARENA", LabUi.Heading);
                bool c = LabUi.Check(cover, "Cover props (breakable, clear of the route)");
                if (c != cover) { cover = c; Begin(world, mission); }
            }
        }

        void DrawMission()
        {
            GUILayout.Label("START A MISSION ON " + WorldName.ToUpperInvariant(), LabUi.Heading);
            foreach (var m in missions)
            {
                string block = SandboxCatalogue.MissionBlock(world, m);
                GUI.enabled = block == null;
                if (LabUi.Select(m == mission, m.Label)) Begin(world, m);
                GUI.enabled = true;
                if (block != null) GUILayout.Label("   greyed: " + block, LabUi.Small);
            }
            if (GUILayout.Button("Restart this mission", GUILayout.Height(32))) Begin(world, mission);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Alert {level} / 5", GUILayout.Width(130));
            if (GUILayout.Button("-")) level = Mathf.Max(1, level - 1);
            if (GUILayout.Button("+")) level = Mathf.Min(5, level + 1);
            GUILayout.EndHorizontal();
            GUILayout.Label("A new alert applies at the next start or restart.", LabUi.Small);
            GUILayout.Label("RUN CONTROL (God mode and Inspect/Playtest are in the top bar)", LabUi.Heading);
            GUI.contentColor = combatOn ? Green : Red;
            if (GUILayout.Button(combatOn ? "Stop combat (F5)" : "Start combat (F5)", GUILayout.Height(30))) SetCombat(!combatOn);
            GUI.contentColor = Color.white;
            if (GUILayout.Button(mode.Frozen ? "Unfreeze the world (F4)" : "Freeze the world (F4)", GUILayout.Height(30))) SetFrozen(!mode.Frozen);
            if (GUILayout.Button(mode.Watching ? "Take the mech back (F10)" : "Watch the AI play (F10)", GUILayout.Height(30))) SetWatch(!mode.Watching);
            mode.FreeManual = LabUi.Check(mode.FreeManual, "Free camera (WASD, Q/E, Shift, mouse)");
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
                    if (GUILayout.Button((picked ? "> " : "") + LabSpawner.Name(u) + (sp.ByUnit[j] > 0 ? $"  ({sp.ByUnit[j]})" : ""), GUILayout.Height(30)))
                    {
                        if (sp.Place == LabSpawner.Where.AimPoint) { sp.Pick(u); status = $"Picked {LabSpawner.Name(u)}: F6 closes the panel, aim, F3 spawns it there"; }
                        else DoSpawn(u, sp.Place);
                    }
                    GUI.contentColor = Color.white;
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label($"How many: {sp.Count}", GUILayout.Width(130));
            if (GUILayout.Button("-")) sp.Count = Mathf.Max(1, sp.Count - 1);
            if (GUILayout.Button("+")) sp.Count = Mathf.Min(12, sp.Count + 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (LabUi.Select(sp.Place == LabSpawner.Where.Ahead, $"{sp.Distance:0} m ahead")) sp.Place = LabSpawner.Where.Ahead;
            if (LabUi.Select(sp.Place == LabSpawner.Where.AimPoint, "At the aim (pick, then F3)")) sp.Place = LabSpawner.Where.AimPoint;
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Clear all enemies (F7)")) DoClear();
            int alive = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Kind != EnemyKind.Part) alive++;
            GUILayout.Label($"Alive now: {alive} · spawned this raid: {sp.Total}", LabUi.Small);
            GUILayout.Label("POSSESS", LabUi.Heading);
            var pb = possess != null ? possess.Body : null;
            if (pb != null)
            {
                GUILayout.Label("Driving the " + LabPossess.KindName(pb).ToLowerInvariant() + $" · armour {pb.Hp:0} / {pb.MaxHp:0}. Your mech fights on autopilot.", LabUi.Small);
                if (GUILayout.Button("Back to the mech (P)", GUILayout.Height(30))) possess.End("Back in your mech");
            }
            else
            {
                GUILayout.Label("Aim at an enemy and press P (or the nearest in front is taken): you drive it, your mech fights on autopilot.", LabUi.Small);
                if (GUILayout.Button("Possess the aimed enemy (P)", GUILayout.Height(30))) possess.TryPossess();
            }
        }

        void DrawTuningTab()
        {
            GUILayout.Label("LIVE TUNING", LabUi.Heading);
            GUILayout.Label(LabKnobs.RestartKeys.Count == 0
                ? "The sliders on the right push into the running raid and into every new raid. Tags: LIVE changes the fight now; SPAWNS only changes units and waves spawned after the move."
                : "The sliders on the right push into the running raid and every new raid (LIVE now, SPAWNS for later spawns). A value the raid caches at build is not here: " + string.Join(", ", LabKnobs.RestartKeys) + ".", LabUi.Small);
            GUILayout.Label($"{session.ChangedKnobs().Count} sliders changed · rules {session.RulesHash().Substring(0, 8)}", LabUi.Small);
            if (GUILayout.Button("Reset all sliders")) { session.ResetAll(); }
            GUILayout.Label("PRESETS", LabUi.Heading);
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName(PresetField); presetName = GUILayout.TextField(presetName);
            if (GUILayout.Button("Save", GUILayout.Width(60)))
            {
                try { session.Save(LabPaths.Presets, presetName, LabPaths.SweepFile); presets = LabSession.PresetNames(LabPaths.Presets); status = "Saved preset " + presetName; }
                catch (System.Exception e) { status = "Not saved: " + e.Message; }
            }
            GUILayout.EndHorizontal();
            foreach (var n in presets)
                if (GUILayout.Button("Load " + n)) { session.LoadFile(LabPaths.Presets, n); presetName = n; status = "Loaded preset " + n + " (the values are pushed into the running raid and into every new raid until you reset them)"; }
        }

        void DrawSliders(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Find", GUILayout.Width(40)); GUI.SetNextControlName(FilterField); filter = GUILayout.TextField(filter);
            if (GUILayout.Button("x", GUILayout.Width(26))) filter = "";
            GUILayout.EndHorizontal();
            scrollR = GUILayout.BeginScrollView(scrollR);
            foreach (var g in LabKnobs.Groups)
            {
                bool any = false; foreach (var kn in LabKnobs.All) if (kn.Group == g && kn.Live && Shown(kn)) { any = true; break; }
                if (!any) continue;
                bool shut = folded.Contains(g) && filter.Length == 0;
                if (GUILayout.Button((shut ? "+ " : "- ") + g.ToUpperInvariant(), LabUi.Heading)) { if (shut) folded.Remove(g); else folded.Add(g); }
                if (shut) continue;
                foreach (var kn in LabKnobs.All) if (kn.Group == g && kn.Live && Shown(kn)) DrawKnob(kn);
            }
            GUILayout.EndScrollView();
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
                GUILayout.Label(k.Key, GUILayout.Width(130));
                float nv = GUILayout.HorizontalSlider(v, k.Min, k.Max);
                if (k.IsInt) nv = Mathf.Round(nv);
                if (!Mathf.Approximately(nv, v)) session.Set(k, nv);
                GUILayout.Label(Fmt(session.Get(k)), GUILayout.Width(52));
            }
            GUI.contentColor = k.NewSpawns ? Grey : Green;
            GUILayout.Label(k.NewSpawns ? "SPAWNS" : "LIVE", LabUi.Small, GUILayout.Width(64));   // LIVE: the running fight changes; SPAWNS: new spawns and waves only (Knob.Tag)
            GUI.contentColor = Color.white;
            if (GUILayout.Button("r", GUILayout.Width(26))) session.Set(k, k.Default);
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
            GUILayout.Label("These replace the Sandbox scene while you use them (the Sandbox state is not kept). F6 there opens a panel with Back to Sandbox; the Showroom has its own Sandbox button (F10).", LabUi.Small);
            foreach (var (label, paths) in ToolScenes)
            {
                string p = First(paths); GUI.enabled = p != null;
                if (GUILayout.Button(label, GUILayout.Height(30))) status = LabScenes.Load(p) ? "Loading " + label : "Could not load " + p;
                GUI.enabled = true;
                if (p == null) GUILayout.Label("   greyed: scene not found", LabUi.Small);
            }
            GUILayout.Label("GARAGE", LabUi.Heading);
            GUILayout.Label("There is no garage in the Sandbox yet: it runs without the game's title and map flow. The button leaves the Sandbox for the Latest Game scene, where the real garage is (the Sandbox state is not kept).", LabUi.Small);
            string g = File.Exists(LatestGame) ? LatestGame : null; GUI.enabled = g != null;
            if (GUILayout.Button("Open Metr0niks - Latest Game (garage)", GUILayout.Height(30))) status = LabScenes.Load(g) ? "Loading Latest Game" : "Could not load the game scene";
            GUI.enabled = true;
        }
    }
}
