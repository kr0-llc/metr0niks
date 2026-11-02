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

        HlRunner runner;
        bool open, noteOpen, focusNote, hideGui, withShot = true, uiWas, godWas;
        int tab; Vector2 scroll;
        string noteText = "", presetName = "my-preset", appliedHash = "", status = "";
        string[] presets = new string[0];
        float timeScale = 1f;
        readonly HashSet<string> folded = new HashSet<string>();
        static readonly Color Orange = new Color(1f, 0.62f, 0.2f), Grey = new Color(1f, 1f, 1f, 0.45f);

        void Start()
        {
            runner = HlRunner.Instance != null ? HlRunner.Instance : FindAnyObjectByType<HlRunner>();
            Debug.Assert(runner != null, "LabPanel needs an HlRunner in the scene", this);
            appliedHash = Session.RulesHash();
            RefreshPresets();
        }

        void OnDestroy() { Time.timeScale = 1f; Anim.Despawn(); }

        // ---- keys and state
        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.f3Key.wasPressedThisFrame) { open = !open; if (!open) Anim.Despawn(); }
                if (k.f2Key.wasPressedThisFrame) { noteOpen = !noteOpen; focusNote = noteOpen; }
                if (k.f5Key.wasPressedThisFrame) Apply();
                if (k.f6Key.wasPressedThisFrame) SetTimeScale(timeScale < 1f ? 1f : 0.25f);
            }
            bool ui = open || noteOpen;
            if (ui != uiWas)
            {
                uiWas = ui; runner.Paused = ui;
                Cursor.lockState = ui ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = ui;
            }
            if (open && tab == 1) { if (!Anim.Spawned) PlaceRig(); Anim.Tick(Time.deltaTime); }
            runner.Raid.WavesOn = Session.WavesOn;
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
            LabRunnerLink.Rebuild(runner, Session);
            runner.Paused = open || noteOpen;
            appliedHash = Session.RulesHash(); godWas = false;
            if (open && tab == 1) Anim.Despawn();
            status = "Applied · rules " + appliedHash.Substring(0, 8);
        }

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
            foreach (var e in r.Enemies) if (e.Alive) n.EnemiesAlive++;
            if (withShot)
            {
                hideGui = true; yield return null; yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                Directory.CreateDirectory(LabPaths.Shots);
                string file = now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".png";
                File.WriteAllBytes(Path.Combine(LabPaths.Shots, file), tex.EncodeToPNG());
                Destroy(tex); hideGui = false; n.Shot = "shots/" + file;
            }
            string path = LabNotes.Append(LabPaths.LabDir, n);
            status = "Note saved: " + Path.GetFileName(path);
            noteText = ""; noteOpen = false;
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
            float k = Mathf.Max(1f, Screen.height / 1000f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            float w = Screen.width / k, h = Screen.height / k;
            if (!open && !noteOpen) GUI.Label(new Rect(10, 6, 700, 22), "LAB  F3 panel · F2 note · F5 apply · F6 slow-mo" + (status.Length > 0 ? "   " + status : ""));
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
            withShot = GUILayout.Toggle(withShot, "Screenshot");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save to feedback/human/lab")) StartCoroutine(SaveNote());
            if (GUILayout.Button("Cancel (F2)")) noteOpen = false;
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void DrawPanel(Rect r)
        {
            GUILayout.BeginArea(r, GUI.skin.box);
            tab = GUILayout.Toolbar(tab, new[] { "Tune", "Animations" });
            if (tab != 1 && Anim.Spawned) Anim.Despawn();
            scroll = GUILayout.BeginScrollView(scroll);
            if (tab == 0) DrawTune(); else DrawAnim();
            GUILayout.EndScrollView();
            if (status.Length > 0) GUILayout.Label(status);
            GUILayout.EndArea();
        }

        void DrawTune()
        {
            var raid = runner.Raid;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply (F5)")) Apply();
            if (GUILayout.Button("Reset sliders")) { Session.ResetAll(); Apply(); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            Session.WavesOn = GUILayout.Toggle(Session.WavesOn, "Waves");
            Session.God = GUILayout.Toggle(Session.God, "God mode");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Level {Session.Level} / {Session.Rules.MaxLevel}", GUILayout.Width(110));
            if (GUILayout.Button("-")) Session.Level = Mathf.Max(1, Session.Level - 1);
            if (GUILayout.Button("+")) Session.Level = Mathf.Min(Session.Rules.MaxLevel, Session.Level + 1);
            if (GUILayout.Button("Jump")) Apply();
            GUILayout.EndHorizontal();
            string hash = Session.RulesHash();
            GUILayout.Label($"{Session.ChangedKnobs().Count} sliders changed · rules {hash.Substring(0, 8)}" + (hash != appliedHash ? "  (pending: F5)" : "  (live)")
                + $"\ntick {raid.Tick} · wave {raid.Wave} · armour {raid.Mechs[0].Armor:0}");

            if (Fold("Presets")) DrawPresets();
            foreach (var g in LabKnobs.Groups)
            {
                if (!Fold(g)) continue;
                foreach (var k in LabKnobs.All) if (k.Group == g) DrawKnob(k);
                foreach (var (group, names) in LabKnobs.ReadOnly)
                {
                    if (group != g) continue;
                    GUILayout.Label("Needs lead's tune knob (step 2); read-only for now:");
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
            if (k.IsFlag) Session.Set(k, GUILayout.Toggle(v >= 0.5f, k.Key) ? 1f : 0f);
            else
            {
                GUILayout.Label(k.Key, GUILayout.Width(120));
                float nv = GUILayout.HorizontalSlider(v, k.Min, k.Max);
                if (k.IsInt) nv = Mathf.Round(nv);
                if (!Mathf.Approximately(nv, v)) Session.Set(k, nv);
                GUILayout.Label(Fmt(Session.Get(k)), GUILayout.Width(46));
            }
            GUI.contentColor = Color.white;
            if (GUILayout.Button("r", GUILayout.Width(22))) k.Set(Session.Rules, k.Default);
            GUILayout.EndHorizontal();
        }

        void DrawPresets()
        {
            GUILayout.BeginHorizontal();
            presetName = GUILayout.TextField(presetName);
            if (GUILayout.Button("Save", GUILayout.Width(60))) { Session.Save(LabPaths.Presets, presetName); RefreshPresets(); status = "Saved preset " + presetName; }
            GUILayout.EndHorizontal();
            foreach (var n in presets)
                if (GUILayout.Button("Load " + n)) { Session.LoadFile(LabPaths.Presets, n); presetName = n; Apply(); status = "Loaded preset " + n; }
        }

        void DrawAnim()
        {
            int kind = GUILayout.Toolbar((int)Anim.Kind, new[] { "Breaker", "Drone", "Walker" });
            if (kind != (int)Anim.Kind) { Anim.Kind = (LabAnim.RigKind)kind; Anim.ClipIndex = 0; Anim.Despawn(); }
            if (Anim.Kind == LabAnim.RigKind.Walker) { bool e = GUILayout.Toggle(Anim.Elite, "Elite"); if (e != Anim.Elite) { Anim.Elite = e; Anim.Despawn(); } }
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
