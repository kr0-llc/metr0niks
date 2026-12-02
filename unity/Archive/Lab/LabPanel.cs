using System.Collections.Generic;
using System.Globalization;
using Hardlight.Runtime;
using Hardlight.Runtime.Diag;
using Hardlight.Sim;
using Metr0niks.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // The Lab's one scene object (Lab redesign L1, L2): an IMGUI panel over a running raid that opens in the Arena district, god on, combat
    // running. Arena mode: spawn any unit, start and stop combat, refit the frame. Tuning mode: presets, the district and the sliders.
    // F3 sidebar · F4 mode · F5 combat · F6 spawn again at the aim point · F7 clear (LabKeys). While the sidebar is up the mouse is free and
    // the mech holds still (runner.InputMuted); the world keeps running unless combat is stopped. Rules stay in the sim: the panel calls
    // SpawnAt, SpawnWardenAt, DevSetLoadout and the Dev flags, never moves a body.
    [DefaultExecutionOrder(-100)]
    public sealed class LabPanel : MonoBehaviour
    {
        public LabSession Session = new LabSession();
        public LabSpawner Spawner = new LabSpawner();
        public LabMode Mode = LabMode.Arena;
        public LabPossess Possess { get; private set; }
        public bool SidebarOpen, CombatOn = true;
        /// One of the panel's own text fields (preset name, slider filter) has the keyboard: a typed ? there is text, not feedback.
        public bool TextFocused { get; private set; }
        const string PresetField = "lab.preset", FindField = "lab.find";
        public bool Modal;                              // the feedback form is up (LabFeedback): the mouse is free and the mech holds still, like the sidebar
        public LabFeedback Feedback { get; private set; }
        bool Ui => SidebarOpen || Modal;

        HlRunner runner;
        bool uiWas, pendingApply, godSet, onlyChanged; int devFrames, pushedRev;
        Raid ours;                                      // the Raid this panel built; another one in the runner means the runner restarted on its own (R after an end)
        public string AppliedKey => appliedKey;
        public string LastAction => status;
        string appliedKey = "", status = "", presetName = "my-preset", possessSeen = "", filter = "";
        string[] presets = new string[0];
        Vector2 scrollL, scrollR;
        readonly HashSet<string> folded = new HashSet<string>();
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f), Green = new Color(0.45f, 0.95f, 0.55f), Red = new Color(1f, 0.4f, 0.4f);

        // Before HlRunner.Awake builds its first raid (this script runs at -100): that raid is the small arena, not the whole Undercity.
        void Awake() { var r = FindAnyObjectByType<HlRunner>(); if (r != null) r.Spec = Session.Spec(); }

        void Start()
        {
            runner = HlRunner.Instance != null ? HlRunner.Instance : FindAnyObjectByType<HlRunner>();
            Debug.Assert(runner != null, "LabPanel needs an HlRunner in the scene", this);
            Possess = GetComponent<LabPossess>(); if (Possess == null) Possess = gameObject.AddComponent<LabPossess>();
            Possess.Panel = this;
            Feedback = GetComponent<LabFeedback>(); if (Feedback == null) Feedback = gameObject.AddComponent<LabFeedback>();
            Feedback.Panel = this;
            RefreshPresets();
            Apply();                                   // the scene opens in the arena: no waves, god on, combat running
            status = "Arena ready · F3 opens the panel";
        }

        // What the running raid was built from: the Restart sliders, the district and the level. The Live sliders, waves, god and combat act at once.
        string Key() => Session.RestartKey();

        void OnDestroy() { Time.timeScale = 1f; }

        public LabState State => new LabState
        {
            Mode = Mode, Sidebar = SidebarOpen, CombatOn = CombatOn, HasLast = Spawner.HasLast, Pick = LabSpawner.Name(Spawner.Unit),
            Playing = runner != null && runner.Raid != null && runner.Raid.State == RaidState.Playing,
            Puppet = Possess != null && Possess.Body != null ? LabPossess.Controls(Possess.Body, KeyMap.Current) : null,
        };

        // ---- keys and state
        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            // HlRunner restarts with default rules on R after a win or a loss: take the raid back
            if (runner.Raid != ours) { Apply(); status = "The raid restarted; lab rules put back"; }
            var k = Keyboard.current;
            if (k != null)
            {
                if (k[LabKeys.Sidebar].wasPressedThisFrame) SidebarOpen = !SidebarOpen;
                if (k[LabKeys.Mode].wasPressedThisFrame) { Mode = Mode == LabMode.Arena ? LabMode.Tuning : LabMode.Arena; SidebarOpen = true; status = Mode == LabMode.Arena ? "Arena mode" : "Tuning mode"; }
                if (k[LabKeys.Combat].wasPressedThisFrame) SetCombat(!CombatOn);
                if (k[LabKeys.Again].wasPressedThisFrame && Mode == LabMode.Arena && Spawner.HasLast) DoSpawn(Spawner.Unit, LabSpawner.Where.AimPoint);
                if (k[LabKeys.Clear].wasPressedThisFrame) DoClear();
            }
            if (pendingApply) { pendingApply = false; Apply(); }
            var raid = runner.Raid;
            if (Session.Rev != pushedRev) { pushedRev = Session.Rev; Session.PushLive(raid); }   // a Live slider moved: the fight keeps going with the new number
            if (Ui != uiWas)
            {
                uiWas = Ui; runner.InputMuted = Ui;
                if (!Ui) runner.ScriptedInput = null;
                bool free = Ui || raid.State != RaidState.Playing;               // after an end the runner had freed the cursor: keep it free
                Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free;
            }
            if (Possess != null && Possess.Status != possessSeen) { possessSeen = Possess.Status; if (possessSeen.Length > 0) status = possessSeen; }
            if (Ui && (Possess == null || !Possess.Active)) { var m = raid.Mechs[0]; runner.ScriptedInput = PilotInput.Make(0, 0, m.AimX, m.AimY, m.AimZ, 0); }   // the mech holds still and keeps its aim
            if (!Session.Arena) raid.WavesOn = Session.WavesOn;
            // God and Freeze on change only, so the dev console's god and freeze toggles stick. DevHost puts the console session's switches on every
            // new raid at its first frame, so for a few frames after a rebuild the Lab's own win.
            if (Session.God != godSet || devFrames > 0) { godSet = Session.God; raid.Dev.God = godSet; }
            if (devFrames > 0) { devFrames--; raid.Dev.Freeze = !CombatOn; }
        }

        public void SetCombat(bool on) { CombatOn = on; if (runner != null && runner.Raid != null) runner.Raid.Dev.Freeze = !on; status = on ? "Combat running" : "Combat stopped: enemies hold still (shots already in flight still land)"; }

        // Rebuild the raid with the lab's rules and district (Restart, a preset load, the district picker; and at Start).
        public void Apply()
        {
            if (!LabRunnerLink.Rebuild(runner, Session)) { status = "Rebuild failed: the runner has no settable Raid (see the Console)"; ours = runner.Raid; return; }
            runner.Paused = false;
            runner.Raid.Dev.Freeze = !CombatOn; runner.Raid.Dev.God = godSet = Session.God; devFrames = 3;
            appliedKey = Key(); pushedRev = Session.Rev; ours = runner.Raid; Spawner.ResetCount(); uiWas = !Ui;
            status = (Session.Arena ? "Arena" : "Undercity level " + Session.Level) + " built · rules " + Session.RulesHash().Substring(0, 8);
        }

        public int DoSpawn(LabUnit unit, LabSpawner.Where place)
        {
            int n = Spawner.Spawn(runner.Raid, unit, place);
            status = n == 0 ? "Nothing spawned (the raid is over, or no standable point there)" : $"Spawned {n} {LabSpawner.Name(unit)}" + (n > 1 ? "s" : "");
            if (n > 0 && unit == LabUnit.Warden) runner.RefreshMechViews();
            return n;
        }

        public void DoClear() { Spawner.Clear(runner.Raid); status = "Cleared all enemies"; }

        void RefreshPresets() => presets = LabSession.PresetNames(LabPaths.Presets);

        static string Fmt(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        // ---- IMGUI
        void OnGUI()
        {
            if (runner == null || runner.Raid == null || Metr0niks.Feedback.FeedbackModal.Capturing) { TextFocused = false; return; }   // the feedback screenshot is taken with the Lab's panel hidden
            if (Event.current.type == EventType.Repaint) { var f = GUI.GetNameOfFocusedControl(); TextFocused = f == PresetField || f == FindField; }
            LabUi.Begin(out float w, out float h);
            DrawTop(w);
            DrawStrip(w, h);
            if (!SidebarOpen || Modal) return;
            DrawSidebar(new Rect(8, 8, 340, h - 8 - 36 - 8));
            if (Mode == LabMode.Tuning) DrawSliders(new Rect(w - 428, 8, 420, h - 8 - 36 - 8));
        }

        void DrawTop(float w)
        {
            var body = Possess != null ? Possess.Body : null;
            string mode = body != null ? "POSSESSING " + LabPossess.KindName(body) : Mode == LabMode.Arena ? "ARENA" : "TUNING";
            string word = mode + (CombatOn ? "" : "  ·  COMBAT STOPPED") + (Session.God ? "  ·  GOD" : "");
            var r = new Rect(w / 2 - 320, 6, 640, 30);
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x + 10, r.y + 3, r.width - 20, 26), $"<b>{word}</b>   {status}", LabUi.Help);
        }

        void DrawStrip(float w, float h)
        {
            var r = new Rect(0, h - 36, w, 36);
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(8, h - 33, w - 16, 30), LabKeys.StripText(State, KeyMap.Current), LabUi.Help);
        }

        void DrawSidebar(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (LabUi.Select(Mode == LabMode.Arena, "Arena")) Mode = LabMode.Arena;
            if (LabUi.Select(Mode == LabMode.Tuning, "Tuning")) Mode = LabMode.Tuning;
            GUILayout.EndHorizontal();
            scrollL = GUILayout.BeginScrollView(scrollL);
            if (Mode == LabMode.Arena) DrawArena(); else DrawTuning();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void DrawArena()
        {
            var raid = runner.Raid; var sp = Spawner;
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
                        if (sp.Place == LabSpawner.Where.AimPoint) { sp.Pick(u); status = $"Picked {LabSpawner.Name(u)}: F3 closes the panel, aim, F6 spawns it there"; }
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
            if (LabUi.Select(sp.Place == LabSpawner.Where.AimPoint, "At the aim (pick, then F6)")) sp.Place = LabSpawner.Where.AimPoint;
            GUILayout.EndHorizontal();
            if (sp.Place == LabSpawner.Where.Ahead) sp.Distance = Slider("Distance (m)", sp.Distance, 30f, 60f);
            if (GUILayout.Button("Clear all enemies (F7)")) DoClear();
            int alive = 0; foreach (var e in raid.Enemies) if (e.Alive && e.Kind != EnemyKind.Part) alive++;
            GUILayout.Label($"Alive now: {alive} · spawned this raid: {sp.Total}", LabUi.Small);

            GUILayout.Label("COMBAT", LabUi.Heading);
            GUI.contentColor = CombatOn ? Green : Red;
            if (GUILayout.Button(CombatOn ? "Stop combat (F5)" : "Start combat (F5)", GUILayout.Height(34))) SetCombat(!CombatOn);
            GUI.contentColor = Color.white;
            Session.God = LabUi.Check(Session.God, "God mode (you take no damage)");

            GUILayout.Label("FRAME", LabUi.Heading);
            var m = raid.Mechs[0];
            for (int s = 0; s < LabFrame.SlotNames.Length; s++)
            {
                var slot = (Slot)s; var opts = LabFrame.Options(slot);
                int at = Mathf.Max(0, opts.IndexOf(m.Loadout.Fitted[s]));
                GUILayout.BeginHorizontal();
                GUILayout.Label(LabFrame.SlotNames[s], GUILayout.Width(90));
                int to = at;
                if (GUILayout.Button("<", GUILayout.Width(30))) to = (at + opts.Count - 1) % opts.Count;
                GUILayout.Label(LabFrame.Label(opts[at]), GUILayout.Width(150));
                if (GUILayout.Button(">", GUILayout.Width(30))) to = (at + 1) % opts.Count;
                GUILayout.EndHorizontal();
                if (to != at) { LabFrame.Refit(raid, 0, slot, opts[to]); runner.RefreshMechViews(); status = $"{LabFrame.SlotNames[s]}: {LabFrame.Label(opts[to])}"; }
            }
            GUILayout.Label($"Armour {m.Armor:0} / {m.MaxArmor:0}", LabUi.Small);

            GUILayout.Label("POSSESS", LabUi.Heading);
            var pb = Possess != null ? Possess.Body : null;
            if (pb != null)
            {
                GUILayout.Label("Driving the " + LabPossess.KindName(pb).ToLowerInvariant() + $" · armour {pb.Hp:0} / {pb.MaxHp:0}. Your mech fights it on autopilot.", LabUi.Small);
                if (GUILayout.Button("Back to the mech (P)", GUILayout.Height(30))) Possess.End("Back in your mech");
            }
            else
            {
                GUILayout.Label("Aim at an enemy and press P (or the nearest one in front of you is taken): you drive it, its controls show on the strip, " +
                    "your mech fights it on autopilot. P again, or its death, brings you back. Every unit but the Warden.", LabUi.Small);
                if (GUILayout.Button("Possess the aimed enemy (P)", GUILayout.Height(30))) Possess.TryPossess();
            }
        }

        void DrawTuning()
        {
            GUILayout.Label("DISTRICT", LabUi.Heading);
            GUILayout.BeginHorizontal();
            if (LabUi.Select(Session.Arena, "Arena district")) Session.Arena = true;
            if (LabUi.Select(!Session.Arena, "Undercity district")) Session.Arena = false;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Level {Session.Level} / {Session.Rules.MaxLevel}", GUILayout.Width(130));
            if (GUILayout.Button("-")) Session.Level = Mathf.Max(1, Session.Level - 1);
            if (GUILayout.Button("+")) Session.Level = Mathf.Min(Session.Rules.MaxLevel, Session.Level + 1);
            GUILayout.EndHorizontal();
            if (!Session.Arena) Session.WavesOn = LabUi.Check(Session.WavesOn, "Waves");
            bool pending = Key() != appliedKey;
            GUI.contentColor = pending ? Orange : Color.white;
            var wait = Session.PendingRestart();
            if (GUILayout.Button(pending ? "Restart (applies " + (wait.Count > 0 ? wait.Count + " restart slider" + (wait.Count > 1 ? "s" : "") : "the district") + ")" : "Restart", GUILayout.Height(34))) pendingApply = true;
            GUI.contentColor = Color.white;
            if (GUILayout.Button("Reset all")) { Session.ResetAll(); pendingApply = true; }
            GUILayout.Label($"{Session.ChangedKnobs().Count} sliders changed · rules {Session.RulesHash().Substring(0, 8)}" + (pending ? " · restart sliders not built yet" : " · everything built"), LabUi.Small);

            GUILayout.Label("PRESETS", LabUi.Heading);
            GUILayout.Label("Saving writes the preset and a row in tuning-runs/lab-presets.jsonl: the preset name and the note are committed to the repo.", LabUi.Small);
            GUILayout.BeginHorizontal();
            GUI.SetNextControlName(PresetField); presetName = GUILayout.TextField(presetName);
            if (GUILayout.Button("Save", GUILayout.Width(60)))
            {
                try { Session.Save(LabPaths.Presets, presetName, LabPaths.SweepFile); RefreshPresets(); status = "Saved preset " + presetName + " and added it to the sweep (tuning-runs/lab-presets.jsonl)"; }
                catch (System.Exception e) { status = "Not saved: " + e.Message; }
            }
            GUILayout.EndHorizontal();
            foreach (var n in presets)
                if (GUILayout.Button("Load " + n)) { Session.LoadFile(LabPaths.Presets, n); presetName = n; pendingApply = true; status = "Loaded preset " + n; }
        }

        void DrawSliders(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.Label("LIVE sliders act at once in the running raid (wave and level numbers on what spawns next). A restart slider would wait for Restart (left panel); the district and level do. Orange: changed. r: back to default.", LabUi.Small);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Find", GUILayout.Width(40)); GUI.SetNextControlName(FindField); filter = GUILayout.TextField(filter);
            if (GUILayout.Button("x", GUILayout.Width(26))) filter = "";
            onlyChanged = LabUi.Check(onlyChanged, "changed");
            GUILayout.EndHorizontal();
            bool searching = filter.Length > 0 || onlyChanged;
            scrollR = GUILayout.BeginScrollView(scrollR);
            foreach (var g in LabKnobs.Groups)
            {
                if (!searching && !Fold(g)) continue;
                foreach (var k in LabKnobs.All) if (k.Group == g && Shown(k)) DrawKnob(k);
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        bool Shown(Knob k) =>
            (filter.Length == 0 || k.Key.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0) && (!onlyChanged || Session.Changed(k));

        bool Fold(string name)
        {
            bool shut = folded.Contains(name);
            if (GUILayout.Button((shut ? "+ " : "- ") + name.ToUpperInvariant(), LabUi.Heading)) { if (shut) folded.Remove(name); else folded.Add(name); }
            return !shut;
        }

        void DrawKnob(Knob k)
        {
            bool changed = Session.Changed(k);
            float v = Session.Get(k);
            GUI.contentColor = changed ? Orange : Color.white;
            GUILayout.BeginHorizontal();
            GUI.contentColor = !k.Live ? Red : k.NewSpawns ? Orange : Green;
            GUILayout.Label(k.Tag, LabUi.Small, GUILayout.Width(54));
            GUI.contentColor = changed ? Orange : Color.white;
            if (k.IsFlag) { bool on = LabUi.Check(v >= 0.5f, k.Key); if (on != (v >= 0.5f)) Session.Set(k, on ? 1f : 0f); }
            else
            {
                GUILayout.Label(k.Key, GUILayout.Width(140));
                float nv = GUILayout.HorizontalSlider(v, k.Min, k.Max);
                if (k.IsInt) nv = Mathf.Round(nv);
                if (!Mathf.Approximately(nv, v)) Session.Set(k, nv);
                GUILayout.Label(Fmt(Session.Get(k)), GUILayout.Width(52));
            }
            GUI.contentColor = Color.white;
            if (GUILayout.Button("r", GUILayout.Width(26))) Session.Set(k, k.Default);
            GUILayout.EndHorizontal();
        }

        static float Slider(string label, float v, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(130));
            v = GUILayout.HorizontalSlider(v, min, max);
            GUILayout.Label(Fmt(v), GUILayout.Width(46));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
