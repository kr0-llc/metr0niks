using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // The lab's one scene object: an IMGUI panel over the running Hardlight raid.
    // F3 panel (F1 is taken by ActorViews' Tripo toggle) · F2 note · F5 apply and rebuild · F6 slow-mo.
    // While the panel or the note box is open the sim stands still and the mouse is free.
    [DefaultExecutionOrder(-100)]
    public sealed class LabPanel : MonoBehaviour
    {
        public LabSession Session = new LabSession();
        public LabAnim Anim = new LabAnim();
        public LabSpawner Spawner = new LabSpawner();

        HlRunner runner;
        bool open, noteOpen, focusNote, hideGui, withShot = true, uiWas, godWas, pendingApply;
        Raid ours;                                      // the Raid this panel built; another one in the runner means the runner restarted on its own (R after an end)
        public string AppliedKey => appliedKey;
        string appliedKey = "";
        int tab; Vector2 scroll;
        string noteText = "", presetName = "my-preset", status = "";
        string[] presets = new string[0];
        float timeScale = 1f;
        readonly HashSet<string> folded = new HashSet<string>();
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f), Grey = new Color(1f, 1f, 1f, 0.45f);

        // Before HlRunner.Awake builds its first raid (this script runs at -100): that raid is the small arena, not the whole Undercity.
        void Awake() { var r = FindAnyObjectByType<HlRunner>(); if (r != null) r.Spec = Session.Spec(); }

        void Start()
        {
            runner = HlRunner.Instance != null ? HlRunner.Instance : FindAnyObjectByType<HlRunner>();
            Debug.Assert(runner != null, "LabPanel needs an HlRunner in the scene", this);
            RefreshPresets();
            Apply();                                   // the scene opens in the arena: no waves, god on, combat running (Lab redesign L1)
        }

        // What the running raid was built from: the sliders and the level (waves and god mode act live).
        string Key() => Session.RulesHash() + "|" + (Session.Arena ? "arena" : "undercity") + "|" + Session.Level;

        void OnDestroy() { Time.timeScale = 1f; Anim.Despawn(); }

        // ---- keys and state
        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            // HlRunner restarts with default rules on R after a win or a loss (and on every "r" typed in the note box): take the raid back
            if (runner.Raid != ours) { Apply(); status = "The raid restarted; lab rules put back"; }
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.f3Key.wasPressedThisFrame) { open = !open; if (!open) Anim.Despawn(); }
                if (k.f2Key.wasPressedThisFrame) { noteOpen = !noteOpen; focusNote = noteOpen; }
                if (!noteOpen && k.f5Key.wasPressedThisFrame) pendingApply = true;
                if (!noteOpen && k.f7Key.wasPressedThisFrame) DoSpawn();
                if (!noteOpen && k.f4Key.wasPressedThisFrame) DoClear();
                if (!noteOpen && k.f10Key.wasPressedThisFrame) { if (!LabScenes.Load(LabScenes.Showroom)) status = "The Showroom scene is missing: run the menu Hardlight > Build Showroom Scene"; }
                if (!noteOpen && k.f6Key.wasPressedThisFrame) SetTimeScale(timeScale < 1f ? 1f : 0.25f);
            }
            if (pendingApply) { pendingApply = false; Apply(); }
            bool ui = open || noteOpen;
            if (ui != uiWas)
            {
                uiWas = ui; runner.Paused = ui;
                runner.ScriptedInput = ui ? default(PilotInput) : (PilotInput?)null;      // nothing held carries over a pause
                bool free = ui || runner.Raid.State != RaidState.Playing;                  // after an end the runner had freed the cursor: keep it free
                Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = free;
            }
            if (open && tab == 1) { if (!Anim.Spawned) PlaceRig(); Anim.Tick(Time.deltaTime); }
            if (!Session.Arena) runner.Raid.WavesOn = Session.WavesOn;
            God();
        }

        // Armour tops up every frame through the public Mech fields; turning it off puts the loadout's armour back.
        void God()
        {
            foreach (var m in runner.Raid.Mechs)
            {
                if (Session.God) { m.MaxArmor = 1e6f; m.Armor = m.MaxArmor; }
                else if (godWas) { m.MaxArmor = m.Stats.MaxArmor; m.Armor = Mathf.Min(m.Armor, m.MaxArmor); }
            }
            godWas = Session.God;
        }

        void SetTimeScale(float s) { timeScale = s; Time.timeScale = s; }

        // Rebuild the raid with the lab's rules (F5, the Apply button, a level jump).
        public void Apply()
        {
            if (!LabRunnerLink.Rebuild(runner, Session)) { status = "Apply failed: the runner has no settable Raid (see the Console)"; ours = runner.Raid; return; }
            runner.Paused = open || noteOpen;
            appliedKey = Key(); ours = runner.Raid; godWas = false; Spawner.ResetCount();
            if (open && tab == 1) Anim.Despawn();
            status = "Applied · rules " + Session.RulesHash().Substring(0, 8);
        }

        void DoSpawn() { int n = Spawner.Spawn(runner.Raid); status = n == 0 ? "Nothing spawned (the raid is over, or no standable point)" : $"Spawned {n} {(Spawner.Elite && Spawner.Kind == EnemyKind.Walker ? "elite " : "")}{Spawner.Kind}(s)"; }
        void DoClear() { Spawner.Clear(runner.Raid); status = "Cleared all enemies"; }

        void RefreshPresets() => presets = LabSession.PresetNames(LabPaths.Presets);

        void PlaceRig()
        {
            var f = runner.Cam.transform.forward; f.y = 0; f.Normalize();
            var m = runner.Raid.Mechs[0];
            Anim.Spawn(runner.Raid, new Vector3(m.X, m.Y, m.Z) + f * 22f, runner.Cam);
        }

        // ---- notes
        IEnumerator SaveNote()
        {
            var r = runner.Raid; var now = DateTime.Now;
            var n = new LabNote
            {
                When = now, SceneTime = Time.timeSinceLevelLoad, Tick = r.Tick, Level = r.LevelNo, Wave = r.Wave, WavesOn = Session.WavesOn,
                Preset = Session.PresetName, RulesHash = Session.RulesHash(), Text = noteText.Trim(), Changed = ChangedList(),
            };
            n.TimeScale = timeScale; n.God = Session.God; n.TunePending = Key() != appliedKey;
            n.Spawned = Spawner.Total; n.SpawnedDrones = Spawner.Drones; n.SpawnedWalkers = Spawner.Walkers; n.SpawnedElites = Spawner.Elites;
            if (Anim.Spawned) n.Anim = $"{Anim.Kind} / {Anim.Clips[Mathf.Clamp(Anim.ClipIndex, 0, Anim.Clips.Length - 1)].Name} at {Anim.ClipTime:0.00} s, speed {Fmt(Anim.Speed)}, turn {Anim.Turn:0}" + (Anim.Playing ? "" : ", paused");
            foreach (var e in r.Enemies) if (e.Alive) n.EnemiesAlive++;
            Texture2D tex = null;
            if (withShot)
            {
                try { hideGui = true; yield return null; yield return new WaitForEndOfFrame(); tex = ScreenCapture.CaptureScreenshotAsTexture(); }
                finally { hideGui = false; }                     // the GUI comes back whatever happens
            }
            string err = Write(n, tex, now);
            if (tex != null) Destroy(tex);
            if (err == null) { status = "Note saved"; noteText = ""; noteOpen = false; }
            else status = "Note NOT saved (text kept): " + err;
        }

        // The file work, apart from the coroutine so a failure is caught and shown in the panel.
        static string Write(LabNote n, Texture2D tex, DateTime now)
        {
            try
            {
                if (tex != null)
                {
                    Directory.CreateDirectory(LabPaths.Shots);
                    string file = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png";
                    File.WriteAllBytes(Path.Combine(LabPaths.Shots, file), tex.EncodeToPNG());
                    n.Shot = "shots/" + file;
                }
                LabNotes.Append(LabPaths.LabDir, n);
                return null;
            }
            catch (Exception e) { Debug.LogError("Lab note failed: " + e); return e.Message; }
        }

        List<string> ChangedList()
        {
            var l = new List<string>();
            foreach (var k in Session.ChangedKnobs()) l.Add($"{k.Key} {Fmt(Session.Get(k))} (default {Fmt(k.Default)})");
            return l;
        }

        static string Fmt(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

        // ---- IMGUI
        void OnGUI()
        {
            if (runner == null || hideGui) return;
            LabUi.Begin(out float w, out float h);
            if (!open && !noteOpen) GUI.Label(new Rect(10, 6, 900, 30), "LAB  F3 panel · F2 note · F5 apply · F6 slow-mo · F7 spawn · F4 clear · F10 showroom" + (status.Length > 0 ? "   " + status : ""));
            if (open) DrawPanel(new Rect(8, 8, 430, h - 16));
            if (noteOpen) DrawNote(new Rect(w / 2 - 300, h - 270, 600, 250));
        }

        void DrawNote(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            GUILayout.Label($"Note · level {runner.Raid.LevelNo} · tick {runner.Raid.Tick} · {Session.ChangedKnobs().Count} sliders changed");
            GUI.SetNextControlName("note");
            noteText = GUILayout.TextArea(noteText, GUILayout.Height(140));
            if (focusNote) { GUI.FocusControl("note"); focusNote = false; }
            withShot = LabUi.Check(withShot, "Screenshot");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save to feedback/human/lab")) StartCoroutine(SaveNote());
            if (GUILayout.Button("Cancel (F2)")) noteOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void DrawPanel(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            tab = GUILayout.Toolbar(tab, new[] { "Tune", "Animations", "Spawn" });
            if (tab != 1 && Anim.Spawned) Anim.Despawn();
            scroll = GUILayout.BeginScrollView(scroll);
            if (tab == 0) DrawTune(); else if (tab == 1) DrawAnim(); else DrawSpawn();
            GUILayout.EndScrollView();
            if (status.Length > 0) GUILayout.Label(status);
            GUILayout.EndArea();
        }

        void DrawTune()
        {
            var raid = runner.Raid;
            GUI.contentColor = Orange;
            GUILayout.Label("Changes to sliders take effect on Apply (F5), which restarts the raid. Still fixed (shown read-only under Weapons and Enemies): "
                + "gun range, pile heat and cone, drone wind-up, walker tell and charge time, elite numbers.");
            GUI.contentColor = Color.white;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply (F5)")) pendingApply = true;
            if (GUILayout.Button("Reset sliders")) { Session.ResetAll(); pendingApply = true; }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            Session.WavesOn = LabUi.Check(Session.WavesOn, "Waves");
            Session.God = LabUi.Check(Session.God, "God mode");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Level {Session.Level} / {Session.Rules.MaxLevel}", GUILayout.Width(110));
            if (GUILayout.Button("-")) Session.Level = Mathf.Max(1, Session.Level - 1);
            if (GUILayout.Button("+")) Session.Level = Mathf.Min(Session.Rules.MaxLevel, Session.Level + 1);
            if (GUILayout.Button("Jump")) pendingApply = true;
            GUILayout.EndHorizontal();
            string hash = Session.RulesHash();
            GUILayout.Label($"{Session.ChangedKnobs().Count} sliders changed · rules {hash.Substring(0, 8)}" + (Key() != appliedKey ? "  (pending: F5)" : "  (live)")
                + $"\ntick {raid.Tick} · wave {raid.Wave} · armour {raid.Mechs[0].Armor:0}");

            if (Fold("Presets")) DrawPresets();
            foreach (var g in LabKnobs.Groups)
            {
                if (!Fold(g)) continue;
                foreach (var k in LabKnobs.All) if (k.Group == g) DrawKnob(k);
                foreach (var (group, names) in LabKnobs.ReadOnly)
                {
                    if (group != g) continue;
                    GUILayout.Label("Fixed numbers (not exposed yet, read-only):");
                    GUI.contentColor = Grey;
                    foreach (var n in names) GUILayout.Label($"   {n}  {Fmt(LabKnobs.TuneValue(n))}");
                    GUI.contentColor = Color.white;
                }
            }
        }

        bool Fold(string name)
        {
            bool shut = folded.Contains(name);
            if (GUILayout.Button((shut ? "▸ " : "▾ ") + name, GUI.skin.label)) { if (shut) folded.Remove(name); else folded.Add(name); }
            return !shut;
        }

        void DrawKnob(Knob k)
        {
            bool changed = Session.Changed(k);
            float v = Session.Get(k);
            GUI.contentColor = changed ? Orange : Color.white;
            GUILayout.BeginHorizontal();
            if (k.IsFlag) Session.Set(k, LabUi.Check(v >= 0.5f, k.Key) ? 1f : 0f);
            else
            {
                GUILayout.Label(k.Key, GUILayout.Width(140));
                float nv = GUILayout.HorizontalSlider(v, k.Min, k.Max);
                if (k.IsInt) nv = Mathf.Round(nv);
                if (!Mathf.Approximately(nv, v)) Session.Set(k, nv);
                GUILayout.Label(Fmt(Session.Get(k)), GUILayout.Width(46));
            }
            GUI.contentColor = Color.white;
            if (GUILayout.Button("r", GUILayout.Width(22))) Session.Set(k, k.Default);
            GUILayout.EndHorizontal();
        }

        void DrawPresets()
        {
            GUILayout.BeginHorizontal();
            presetName = GUILayout.TextField(presetName);
            if (GUILayout.Button("Save", GUILayout.Width(60))) { Session.Save(LabPaths.Presets, presetName); RefreshPresets(); status = "Saved preset " + presetName; }
            GUILayout.EndHorizontal();
            foreach (var n in presets)
                if (GUILayout.Button("Load " + n)) { Session.LoadFile(LabPaths.Presets, n); presetName = n; pendingApply = true; status = "Loaded preset " + n; }
        }

        void DrawSpawn()
        {
            var sp = Spawner;
            GUILayout.Label("Drops enemies in like a wave does. F7 spawns, F4 clears. They appear at once but hold in their drop until this panel closes (the sim is paused while it is open). "
                + "Turn Waves off on the Tune tab for a sandbox with only what you spawn. With waves on, Clear removes enemies without kills, which can end the current wave. "
                + "Spawned and cleared enemies are not in the input log, so a raid with them cannot replay.");
            int kind = GUILayout.Toolbar(sp.Kind == EnemyKind.Drone ? 0 : 1, new[] { "Drone", "Walker" });
            sp.Kind = kind == 0 ? EnemyKind.Drone : EnemyKind.Walker;
            GUI.enabled = sp.Kind == EnemyKind.Walker; sp.Elite = LabUi.Check(sp.Elite && sp.Kind == EnemyKind.Walker, "Elite (walkers only)"); GUI.enabled = true;
            sp.Count = Mathf.RoundToInt(Slider("Count", sp.Count, 1, 12));
            int place = GUILayout.Toolbar((int)sp.Place, new[] { "Ahead of the mech", "At the aim point" });
            sp.Place = (LabSpawner.Where)place;
            if (sp.Place == LabSpawner.Where.Ahead) sp.Distance = Slider("Distance (m)", sp.Distance, 30f, 60f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn (F7)")) DoSpawn();
            if (GUILayout.Button("Clear (F4)")) DoClear();
            GUILayout.EndHorizontal();
            int alive = 0; foreach (var e in runner.Raid.Enemies) if (e.Alive) alive++;
            GUILayout.Label($"Spawned this raid: {sp.Total} (drones {sp.Drones}, walkers {sp.Walkers}, elites {sp.Elites}) · alive now: {alive}");
        }

        void DrawAnim()
        {
            int kind = GUILayout.Toolbar((int)Anim.Kind, new[] { "Breaker", "Drone", "Walker", "Warden" });
            if (kind != (int)Anim.Kind) { Anim.Kind = (LabAnim.RigKind)kind; Anim.ClipIndex = 0; Anim.Despawn(); }
            if (Anim.Kind == LabAnim.RigKind.Walker) { bool e = LabUi.Check(Anim.Elite, "Elite"); if (e != Anim.Elite) { Anim.Elite = e; Anim.Despawn(); } }
            if (GUILayout.Button("Place in front of the camera")) PlaceRig();
            var clips = Anim.Clips;
            GUILayout.Label("Clips (named states; the rigs animate from state):");
            for (int i = 0; i < clips.Length; i++)
            {
                GUI.contentColor = i == Anim.ClipIndex ? Orange : Color.white;
                if (GUILayout.Button(clips[i].Name)) { Anim.ClipIndex = i; Anim.ClipTime = 0; }
            }
            GUI.contentColor = Color.white;
            var clip = clips[Mathf.Clamp(Anim.ClipIndex, 0, clips.Length - 1)];
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Anim.Playing ? "Pause" : "Play", GUILayout.Width(70))) Anim.Playing = !Anim.Playing;
            float t = GUILayout.HorizontalSlider(Anim.ClipTime, 0f, clip.Length - 0.001f);
            if (!Mathf.Approximately(t, Anim.ClipTime)) { Anim.ClipTime = t; Anim.Playing = false; }
            GUILayout.Label($"{Anim.ClipTime:0.00} s", GUILayout.Width(56));
            GUILayout.EndHorizontal();
            Anim.Speed = Slider("Clip speed", Anim.Speed, 0.1f, 2f);
            Anim.Turn = Slider("Turn", Anim.Turn, 0f, 360f);
            float ts = Slider("Time scale (whole game)", timeScale, 0.1f, 2f);
            if (!Mathf.Approximately(ts, timeScale)) SetTimeScale(ts);
        }

        static float Slider(string label, float v, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(150));
            v = GUILayout.HorizontalSlider(v, min, max);
            GUILayout.Label(Fmt(v), GUILayout.Width(46));
            GUILayout.EndHorizontal();
            return v;
        }
    }
}
