using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.MetroLab
{
    // Metro Lab's live controls (F2): every plan knob of MetroSettings as a slider or toggle, grouped as in
    // design/city-planning.md section 8. Plan knobs regenerate the plan and flush the chunks (debounced);
    // view knobs (layers, overlays) only redraw. Presets and a settings string to copy and paste.
    [RequireComponent(typeof(MetroLabRunner))]
    public sealed class MetroControlsPanel : MonoBehaviour
    {
        public bool Open;
        public float Debounce = .4f;

        MetroLabRunner runner;
        Vector2 scroll; string text = ""; float dirtyAt = -1; bool seedLock;
        readonly HashSet<string> shut = new HashSet<string> { "Zones", "Types", "Look", "Height", "Density" };

        void Awake() { runner = GetComponent<MetroLabRunner>(); Debug.Assert(runner != null, nameof(runner), this); }

        public bool SeedLocked => seedLock;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) { Open = !Open; text = runner.Settings.ToString(); }
            if (dirtyAt >= 0 && Time.unscaledTime - dirtyAt >= Debounce) { dirtyAt = -1; runner.Regenerate(); text = runner.Settings.ToString(); }
        }

        void Apply(MetroSettings s)
        {
            s = s.Clamped();
            runner.Seed = s.Seed; runner.Settings = s;
            dirtyAt = Time.unscaledTime;
        }

        void OnGUI()
        {
            if (!Open || runner.Plan == null) return;
            float k = Mathf.Max(1, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * k);
            float w = 340, h = Screen.height / k - 20;
            GUILayout.BeginArea(new Rect(Screen.width / k - w - 10, 10, w, h), GUI.skin.box);
            GUILayout.Label(dirtyAt >= 0 ? "Metro Lab controls (regenerating...)" : "Metro Lab controls  (F2 hide)");

            GUILayout.BeginHorizontal();
            for (int i = 0; i < MetroSettings.PresetNames.Length; i++)
                if (GUILayout.Button(MetroSettings.PresetNames[i], GUILayout.MinWidth(10))) Apply(MetroSettings.Preset(i, runner.Seed));
            GUILayout.EndHorizontal();

            text = GUILayout.TextField(text);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy")) { text = runner.Settings.ToString(); GUIUtility.systemCopyBuffer = text; }
            if (GUILayout.Button("Paste")) { text = GUIUtility.systemCopyBuffer; Apply(MetroSettings.Parse(text)); }
            if (GUILayout.Button("Apply text")) Apply(MetroSettings.Parse(text));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label($"Seed {runner.Seed}", GUILayout.Width(110));
            if (GUILayout.Button("-")) { var s = runner.Settings; s.Seed = runner.Seed - 1; Apply(s); }
            if (GUILayout.Button("+")) { var s = runner.Settings; s.Seed = runner.Seed + 1; Apply(s); }
            if (GUILayout.Button("Reroll") && !seedLock) { var s = runner.Settings; s.Seed = Random.Range(1, 100000); Apply(s); }
            seedLock = GUILayout.Toggle(seedLock, "lock");
            GUILayout.EndHorizontal();

            GUILayout.Label("View");
            GUILayout.BeginHorizontal();
            runner.ShowSkyline = GUILayout.Toggle(runner.ShowSkyline, "skyline");
            runner.ShowChunks = GUILayout.Toggle(runner.ShowChunks, "chunks");
            runner.ShowMetro = GUILayout.Toggle(runner.ShowMetro, "metro x-ray");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            runner.OverlayNetworks = GUILayout.Toggle(runner.OverlayNetworks, "networks");
            runner.OverlayZones = GUILayout.Toggle(runner.OverlayZones, "zones");
            runner.OverlayLabels = GUILayout.Toggle(runner.OverlayLabels, "labels");
            runner.OverlayGraph = GUILayout.Toggle(runner.OverlayGraph, "graph");
            GUILayout.EndHorizontal();

            scroll = GUILayout.BeginScrollView(scroll);
            var st = runner.Settings; bool changed = false; string group = null; bool open = true;
            for (int i = 1; i < MetroSettings.Fields.Length; i++)
            {
                var f = MetroSettings.Fields[i]; var knob = MetroSettings.KnobOf(f);
                if (knob.Group != group)
                {
                    group = knob.Group; open = !shut.Contains(group);
                    if (GUILayout.Button((open ? "- " : "+ ") + group, GUI.skin.label)) { if (open) shut.Add(group); else shut.Remove(group); open = !open; }
                }
                if (!open) continue;
                int v = st.Get(i), nv;
                GUILayout.BeginHorizontal();
                if (knob.Max == 1 && knob.Min == 0) nv = GUILayout.Toggle(v != 0, " " + f.Name) ? 1 : 0;
                else
                {
                    GUILayout.Label(f.Name, GUILayout.Width(100));
                    nv = Mathf.RoundToInt(GUILayout.HorizontalSlider(v, knob.Min, knob.Max, GUILayout.Width(150)));
                    GUILayout.Label(v.ToString(), GUILayout.Width(40));
                }
                GUILayout.EndHorizontal();
                if (nv != v) { st.Set(i, nv); changed = true; }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            if (changed) Apply(st);
        }
    }
}
