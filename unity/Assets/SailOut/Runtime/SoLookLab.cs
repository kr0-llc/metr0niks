using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // K in play: the Look Lab, the toon profile's sliders in game (kr0 2026-11-30: play with Flat Kit and see the shader change
    // in the scene). Moves switch the look to toon. Flat Kit's own preset materials (FlatKit/PresetsShared) can be tried on the
    // whole city with one click: their shading, rim and shine settings go onto every toon material, the textures and glow stay.
    // Nothing saves by itself (kr0 2026-12-01): sliders and presets are a live preview; Save look keeps the sliders, Revert
    // goes back to the saved look, Reset to default to the built-in look. Leaving Play mode drops anything unsaved.
    public class SoLookLab : MonoBehaviour
    {
        public SoToonProfile Profile;
        public bool Open;
        Vector2 scroll;
        int preset = -1;
        GUIStyle body, head;

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && !SoInput.Blocked && k.kKey.wasPressedThisFrame) { Open = !Open; SoInput.Lab = Open; SoInput.Apply(); }
        }

        void OnDisable() { if (Open) { Open = false; SoInput.Lab = false; } }

        void OnGUI()
        {
            if (!Open || !Profile) return;
            if (body == null)
            {
                body = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13 };
                head = new GUIStyle(body) { fontSize = 15, fontStyle = FontStyle.Bold };
            }
            float s = Mathf.Max(1f, Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            var r = new Rect(20, 200, 400, Screen.height / s - 240);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0.04f, 0.03f, 0.08f, 0.88f), 0, 0);
            GUILayout.BeginArea(new Rect(r.x + 14, r.y + 10, r.width - 28, r.height - 20));
            GUILayout.Label("<color=#5cf2ff>LOOK LAB</color>  <color=#9aa3b8>K closes · mouse is free</color>", head);
            if (Profile.Looks != null && Profile.Looks.Length > 0)
            {
                GUILayout.Label("<color=#ff4f9a>Look</color> <color=#9aa3b8>· a profile each: toon, time of day, mobs, player</color>", body);
                var names = new string[Profile.Looks.Length];
                for (int i = 0; i < names.Length; i++) names[i] = Profile.Looks[i] ? Profile.Looks[i].Title : "?";
                int sel = GUILayout.SelectionGrid(Profile.ActiveLook, names, 3);
                if (sel != Profile.ActiveLook)
                {
                    preset = -1; Profile.SelectLook(sel);
                    var lk = FindAnyObjectByType<SoLook>(); if (lk && !lk.Toon) lk.Set(true);
                }
                if (Profile.Active) GUILayout.Label("<color=#9aa3b8>" + SoLookPresets.Note(Profile.Active.Title) + "</color>", body);
            }
            bool unsaved = Profile.Unsaved || preset >= 0;
            GUILayout.Label(unsaved ? "<color=#ffd84f>Unsaved changes</color> <color=#9aa3b8>· a preview until you save</color>" : "<color=#9aa3b8>Showing the saved look</color>", body);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Save look")) { if (preset >= 0) { preset = -1; Profile.Apply(); } Profile.Save(); }
            if (GUILayout.Button("Revert")) { preset = -1; Profile.Revert(); }
            if (GUILayout.Button("Reset to default")) { preset = -1; Profile.ResetToDefault(); }
            GUILayout.EndHorizontal();
            var look = FindAnyObjectByType<SoLook>();
            if (look && !look.Toon && GUILayout.Button("Switch to toon to see changes")) look.Set(true);
            scroll = GUILayout.BeginScrollView(scroll);
            var p = Profile;
            bool ch = false;
            Section("Shade");
            ch |= Slider("Shadow size", ref p.ShadowSize, 0, 1);
            ch |= Slider("Shadow edge", ref p.ShadowEdge, 0, 0.5f);
            ch |= Slider("Flatness", ref p.Flatness, 0, 1);
            ch |= Slider("Shadow tint", ref p.ShadowTintAmount, 0, 1);
            ch |= Slider("Shadow darken", ref p.ShadowDarken, 0, 1);
            ch |= Toggle("Second band", ref p.SecondBand);
            ch |= Slider("Second band size", ref p.SecondBandSize, 0, 1);
            ch |= Slider("Light colour", ref p.LightContribution, 0, 1);
            ch |= Slider("Light pools", ref p.LightFalloff, 0, 1);
            Section("Rim and shine");
            ch |= Toggle("Rim", ref p.Rim);
            ch |= Slider("Rim size", ref p.RimSize, 0, 1);
            ch |= Hue("Rim colour", ref p.RimColor);
            ch |= Toggle("Shine", ref p.Shine);
            ch |= Slider("Shine size", ref p.ShineSize, 0, 1);
            ch |= Slider("Sign glow", ref p.GlowBoost, 0, 4);
            ch |= Slider("Bloom from", ref p.BloomThreshold, 0.3f, 3);
            ch |= Slider("Bloom strength", ref p.BloomIntensity, 0, 5);
            ch |= Slider("Texture impact", ref p.TextureImpact, 0, 1);
            Section("Time of day");
            ch |= Toggle("Set the scene light", ref p.TimeOfDay);
            ch |= Hue("Sun colour", ref p.SunColor);
            ch |= Slider("Sun strength", ref p.SunIntensity, 0, 4);
            ch |= Slider("Sun turn", ref p.SunYaw, 0, 360);
            ch |= Slider("Sun height", ref p.SunPitch, -10, 90);
            ch |= Slider("Ambient", ref p.AmbientIntensity, 0, 3);
            ch |= Hue("Ambient hue", ref p.AmbientSky);
            ch |= Hue("Sky top hue", ref p.SkyTop);
            ch |= Hue("Horizon hue", ref p.SkyHorizon);
            ch |= Slider("Exposure", ref p.PostExposure, -2, 3);
            ch |= Slider("Saturation", ref p.PostSaturation, -50, 50);
            ch |= Slider("Contrast", ref p.PostContrast, -50, 50);
            Group("Mobs (drones, droids)", p.Mobs, ref ch);
            Group("Player (Bell-E)", p.Player, ref ch);
            Section("Outline");
            ch |= Toggle("Outline", ref p.Outline);
            float th = p.OutlineThickness; if (Slider("Thickness", ref th, 1, 6)) { p.OutlineThickness = Mathf.RoundToInt(th); ch = true; }
            ch |= Slider("Depth edges", ref p.OutlineDepth, 0, 1);
            ch |= Slider("Normal edges", ref p.OutlineNormals, 0, 1);
            ch |= Toggle("Fade ink with distance", ref p.OutlineFade);
            ch |= Slider("Fade from (m)", ref p.OutlineFadeStart, 0, 300);
            ch |= Slider("Fade to (m)", ref p.OutlineFadeEnd, 0, 600);
            Section("Fog");
            ch |= Toggle("Fog", ref p.Fog);
            ch |= Slider("Fog start (m)", ref p.FogStart, 0, 200);
            ch |= Slider("Fog end (m)", ref p.FogEnd, 50, 1000);
            float far = p.FogFar.a; if (Slider("Far haze", ref far, 0, 1)) { p.FogFar.a = far; ch = true; }
            ch |= Hue("Haze colour", ref p.FogFar);
            ch |= Slider("Ground mist", ref p.GroundMistAmount, 0, 1);
            if (ch) { preset = -1; p.Apply(); }
            var Presets = p.Presets;
            if (Presets != null && Presets.Length > 0)
            {
                Section("Flat Kit presets (preview only; Save keeps the sliders)");
                for (int i = 0; i < Presets.Length; i++)
                    if (Presets[i] && GUILayout.Button((i == preset ? "<color=#ff4f9a>> </color>" : "") + Presets[i].name.Split("__")[0].Split('_')[0], new GUIStyle(GUI.skin.button) { richText = true, alignment = TextAnchor.MiddleLeft }))
                    { preset = i; Try(Presets[i]); }
                if (GUILayout.Button("Back to the profile")) { preset = -1; p.Apply(); }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        void Group(string title, SoLookGroup g, ref bool ch)
        {
            Section(title);
            GUILayout.BeginHorizontal();
            foreach (SoLookShader m in System.Enum.GetValues(typeof(SoLookShader)))
            {
                string label = m == SoLookShader.FollowWorld ? "Follow world" : m == SoLookShader.OwnToon ? "Own toon" : "Lit";
                bool on = g.Mode == m;
                if (GUILayout.Toggle(on, label, GUI.skin.button) && !on) { g.Mode = m; ch = true; }
            }
            GUILayout.EndHorizontal();
            if (g.Mode == SoLookShader.Lit) return;
            if (g.Mode == SoLookShader.FollowWorld) { GUILayout.Label("<color=#9aa3b8>sliders apply under Own toon</color>", body); return; }
            ch |= Slider("Shade", ref g.Shade, 0, 1);
            ch |= Slider("Rim", ref g.Rim, 0, 1);
            ch |= Hue("Rim hue", ref g.RimColor);
            ch |= Slider("Outline", ref g.Outline, 0, 4);
            ch |= Slider("Glow", ref g.Glow, 0, 4);
        }

        void Section(string t) { GUILayout.Space(6); GUILayout.Label($"<color=#ff4f9a>{t}</color>", body); }

        bool Slider(string label, ref float v, float lo, float hi)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"<color=#d8e0f2>{label}</color>", body, GUILayout.Width(130));
            float n = GUILayout.HorizontalSlider(v, lo, hi, GUILayout.Width(170));
            GUILayout.Label($"<color=#9aa3b8>{n:0.00}</color>", body, GUILayout.Width(50));
            GUILayout.EndHorizontal();
            if (Mathf.Approximately(n, v)) return false;
            v = n; return true;
        }

        bool Toggle(string label, ref bool v)
        {
            bool n = GUILayout.Toggle(v, $" <color=#d8e0f2>{label}</color>", new GUIStyle(GUI.skin.toggle) { richText = true });
            if (n == v) return false;
            v = n; return true;
        }

        // colour by hue, keeping its brightness and alpha
        bool Hue(string label, ref Color c)
        {
            Color.RGBToHSV(c, out float h, out float sa, out float va);
            float h2 = h;
            if (!Slider(label + " hue", ref h2, 0, 1)) return false;
            var n = Color.HSVToRGB(h2, Mathf.Max(sa, 0.5f), va, true); n.a = c.a; c = n; return true;
        }

        // A Flat Kit preset on every toon material: its shading floats, colours (not base colour, texture or glow) and keywords.
        void Try(Material pre)
        {
            var keep = new[] { "_BaseColor", "_Color", "_EmissionColor" };
            foreach (var m in Profile.Materials)
            {
                if (!m || m.shader != pre.shader) continue;
                foreach (var name in pre.GetPropertyNames(MaterialPropertyType.Float)) if (m.HasFloat(name) && name != "_Cull" && name != "_Surface") m.SetFloat(name, pre.GetFloat(name));
                foreach (var name in pre.GetPropertyNames(MaterialPropertyType.Vector))
                    if (System.Array.IndexOf(keep, name) < 0 && m.HasColor(name)) m.SetColor(name, pre.GetColor(name));
                foreach (var kw in new[] { "DR_CEL_EXTRA_ON", "DR_RIM_ON", "DR_SPECULAR_ON", "DR_GRADIENT_ON", "_CELPRIMARYMODE_SINGLE", "_CELPRIMARYMODE_STEPS", "_CELPRIMARYMODE_CURVE" })
                    if (pre.IsKeywordEnabled(kw)) m.EnableKeyword(kw); else m.DisableKeyword(kw);
            }
        }
    }
}
