using System.Collections.Generic;
using Hardlight.Runtime;
using Hardlight.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // The FoundryLab scene's one app object (TDD-D58, design/plans/2026-12-01-foundry-overhaul.md, tasks S1 to S3). Open Assets/Scenes/FoundryLab.unity
    // (Hardlight > Play FoundryLab), press Play, and the Foundry Belt loads with the Breaker standing at the insertion, god on and the State asleep.
    // F3 opens the panel: pick a mission (Convoy, Sabotage, Uplink raid, Warden now), the tuning (1 to 5), walk or free cam, teleport to a named
    // spot. Missions start through RaidSpec and HlRunner.Restart, as the dev console's convoy and strike commands do; nothing here moves a body
    // except Raid.DevTeleport. Editor tool: the scene is not in Build Settings.
    [DefaultExecutionOrder(-100)]
    public sealed class FoundryLabApp : MonoBehaviour
    {
        public enum Mission { Walk, Convoy, Sabotage, Uplink, Warden }

        HlRunner runner;
        Mission mission = Mission.Walk;
        int level = 2;
        bool panel = true, god = true, calm = true, freeCam, map2 = true;
        string status = "Foundry 2 grey box · F3 hides this panel and starts play · F free cam";
        Vector2 scroll;
        float yaw, pitch;
        readonly List<(string name, float x, float z)> spots = new List<(string, float, float)>();

        static RaidSpec SpecFor(Mission m, int lvl)
        {
            switch (m)
            {
                case Mission.Sabotage: return RaidSpec.Strike(lvl);
                case Mission.Uplink: case Mission.Warden: return OpFlow.FoundryUplink(lvl);
                default: return RaidSpec.Convoy(lvl);     // Walk: the same map, asleep
            }
        }

        // read by FoundryLabFeedback
        public string MapName => map2 ? "foundry2" : "foundry";
        public string MissionName => mission.ToString();
        public int Tuning => level;
        public bool God => god;
        public bool FreeCam => freeCam;
        FoundryLabFeedback feedback;
        bool muted;
        public void SetMuted(bool on) { muted = on; if (runner != null) runner.InputMuted = on; }

        void Awake()
        {
            Hardlight.Sim.District.FoundryMapName = map2 ? "foundry2" : "foundry";   // before the first raid is built
            runner = FindAnyObjectByType<HlRunner>();
            if (runner != null) runner.Spec = SpecFor(mission, level);   // the first raid HlRunner builds is the Foundry, not the Undercity
        }

        void OnDestroy() { Hardlight.Sim.District.FoundryMapName = "foundry"; }   // the shipped map is the default everywhere else

        void Start()
        {
            if (runner == null) { Debug.LogError("FoundryLabApp needs an HlRunner in the scene"); return; }
            feedback = GetComponent<FoundryLabFeedback>(); if (feedback == null) feedback = gameObject.AddComponent<FoundryLabFeedback>();
            feedback.App = this;
            Begin(mission);
        }

        void Begin(Mission m)
        {
            mission = m;
            Hardlight.Sim.District.FoundryMapName = map2 ? "foundry2" : "foundry";
            runner.Spec = SpecFor(m, level);
            runner.Restart(null, level, null);
            runner.Paused = false;
            var r = runner.Raid;
            r.Dev.God = god; r.Dev.Freeze = calm && m == Mission.Walk;
            Spots();
            if (m == Mission.Warden)
            {
                r.DevSplice(-1);
                var mech = r.Mechs[0]; r.DevTeleport(mech, r.ExtractX - 40f, r.ExtractZ);
                status = "Warden now: relays spliced, at the Uplink. Hold E at the terminal.";
            }
            else status = m + " · tuning " + level + " · " + (god ? "god on" : "god off");
            SetFree(false);
        }

        void Spots()
        {
            spots.Clear();
            var r = runner.Raid; var m = r.Mechs[0];
            spots.Add(("Insertion", m.X, m.Z));
            for (int i = 0; i < r.Relays.Count; i++) spots.Add(("Relay " + (i + 1), r.Relays[i].X, r.Relays[i].Z));
            spots.Add(("Terminal", r.ExtractX, r.ExtractZ));
        }

        void SetFree(bool on)
        {
            freeCam = on; runner.CameraFree = on;
            if (on && Camera.main != null) { var e = Camera.main.transform.eulerAngles; yaw = e.y; pitch = e.x > 180 ? e.x - 360 : e.x; }
        }

        void Update()
        {
            if (runner == null || runner.Raid == null) return;
            // the panel or the feedback card is up: the mouse is free and the mech holds still (as the Lab's sidebar); hidden: the mouse is locked and you play
            bool ui = panel || (feedback != null && feedback.Busy);
            if (!Application.isBatchMode) { Cursor.lockState = ui ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = ui; }
            runner.InputMuted = ui;
            var k = Keyboard.current; if (k == null || muted) return;
            if (k.f3Key.wasPressedThisFrame) panel = !panel;
            if (k.fKey.wasPressedThisFrame && !panel) SetFree(!freeCam);
            runner.Raid.Dev.God = god;
            if (!freeCam || Camera.main == null) return;
            var mo = Mouse.current; var t = Camera.main.transform;
            if (mo != null && mo.rightButton.isPressed)
            {
                var d = mo.delta.ReadValue(); yaw += d.x * 0.15f; pitch = Mathf.Clamp(pitch - d.y * 0.15f, -89f, 89f);
            }
            t.rotation = Quaternion.Euler(pitch, yaw, 0f);
            float sp = (k.leftShiftKey.isPressed ? 120f : 30f) * Time.unscaledDeltaTime;
            var mv = Vector3.zero;
            if (k.wKey.isPressed) mv += Vector3.forward; if (k.sKey.isPressed) mv += Vector3.back;
            if (k.dKey.isPressed) mv += Vector3.right; if (k.aKey.isPressed) mv += Vector3.left;
            if (k.eKey.isPressed) mv += Vector3.up; if (k.qKey.isPressed) mv += Vector3.down;
            t.position += t.rotation * mv * sp;
        }

        void OnGUI()
        {
            if (!panel || runner == null || runner.Raid == null || (feedback != null && feedback.Busy)) return;
            LabUi.Begin(out float w, out float h);
            GUI.Box(new Rect(8, 8, 330, h - 16), GUIContent.none);
            GUILayout.BeginArea(new Rect(16, 14, 314, h - 28));
            GUILayout.Label("<b>FOUNDRY LAB</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(!map2, "Foundry 1", "Button") && map2) { map2 = false; Begin(mission); }
            if (GUILayout.Toggle(map2, "Foundry 2", "Button") && !map2) { map2 = true; Begin(mission); }
            GUILayout.EndHorizontal();
            GUILayout.Label(status);
            GUILayout.Space(6);
            GUILayout.Label("Start a mission");
            foreach (Mission m in new[] { Mission.Walk, Mission.Convoy, Mission.Sabotage, Mission.Uplink, Mission.Warden })
                if (GUILayout.Button(m == Mission.Walk ? "Walk (no enemies)" : m == Mission.Warden ? "Warden now" : m == Mission.Uplink ? "Uplink raid" : m.ToString())) Begin(m);
            if (GUILayout.Button("Restart this mission")) Begin(mission);
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Tuning " + level, GUILayout.Width(90));
            if (GUILayout.Button("-")) level = Mathf.Max(1, level - 1);
            if (GUILayout.Button("+")) level = Mathf.Min(5, level + 1);
            GUILayout.EndHorizontal();
            god = GUILayout.Toggle(god, "God mode");
            calm = GUILayout.Toggle(calm, "Walk keeps the State asleep");
            bool f = GUILayout.Toggle(freeCam, "Free cam (WASD, Q/E, right mouse, Shift fast)");
            if (f != freeCam) SetFree(f);
            GUILayout.Space(6);
            GUILayout.Label("Teleport");
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var s in spots)
                if (GUILayout.Button(s.name)) { runner.Raid.DevTeleport(runner.Raid.Mechs[0], s.x, s.z); status = "At " + s.name; }
            GUILayout.EndScrollView();
            GUILayout.Label("F3 hides this panel. With it hidden, F toggles free cam. F2 sends feedback with a screenshot.");
            GUILayout.EndArea();
        }
    }
}
