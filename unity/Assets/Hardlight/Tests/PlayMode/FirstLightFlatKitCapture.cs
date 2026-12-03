#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Hardlight.Runtime;
using Hardlight.Runtime.Dressing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Hardlight.Tests
{
    // First Light under Flat Kit profiles (kr0 2026-12-02: "what would it take to use the Flat Kit look, show screenshots with several profiles").
    // A look study on a side branch, never on main: needs Assets/FlatKit (gitignored) and FLK_OUT. Shoots First Light under the shipping look,
    // then swaps every opaque InkLit / URP Lit material for a NEW Flat Kit Stylized Surface copy per profile (assets untouched; copies die with
    // play mode). Emissive and transparent materials (neon, halos, Netsight, fields, particles, UI) and the ink outline feature stay.
    [Explicit("capture harness: needs a GPU, the Flat Kit import and FLK_OUT")]
    public class FirstLightFlatKitCapture
    {
        static readonly string[] Profiles = { "current", "fk-ours", "fk-ours-soft", "fk-cel", "fk-soft", "fk-graphic", "pre-simplecel", "pre-celrim", "pre-psycho", "pre-bronze", "pre-metallic" };
        const string Pre = "Assets/FlatKit/PresetsShared/Materials/";
        static readonly Dictionary<string, string> Presets = new Dictionary<string, string>
        {
            { "pre-simplecel", Pre + "SimpleCel01_StylSurf_Single.mat" },
            { "pre-celrim", Pre + "CelWithRim02__StylSurf_Single_ExCel_Spec_Rim.mat" },
            { "pre-psycho", Pre + "SmoothPcycho02__StylSurf_Single_ExCel_Spec_Rim.mat" },
            { "pre-bronze", Pre + "MatteBronze__StylSurf_Single_Spec_Rim_HGrad.mat" },
            { "pre-metallic", Pre + "Metallic02__StylSurf_Single_ExtraC_Spec_Rim.mat" },
        };

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var toon = Shader.Find("FlatKit/Stylized Surface");
            if (toon == null) Assert.Ignore("Flat Kit is not imported in this checkout");
            var outDir = System.Environment.GetEnvironmentVariable("FLK_OUT"); Assert.IsNotEmpty(outDir); Directory.CreateDirectory(outDir);
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;   // a new campaign drops into First Light
            Debug.Log("FLK district " + run.Raid.District.Level.Profile);
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            LookProfile.SetShader(LookProfile.DefaultShader);
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            var log = new List<string>();
            var m0 = run.Raid.Mechs[0]; var s = new Vector3(m0.X, m0.Y, m0.Z); Debug.Log("FLK insertion " + s);
            float y = s.y;
            var views = new (string Name, Vector3 Mech, Vector3 Look, bool Night)[]
            {
                ("drop", s, s + Vector3.up * 2f, false),
                ("main-street", new Vector3(150, y, 118), new Vector3(165, y + 2, 118), false),
                ("north-lane", new Vector3(120, y, 224), new Vector3(135, y + 2, 224), false),
                ("enemies", new Vector3(110, y, 118), new Vector3(122, y + 2, 118), false),
                ("drop-night", s, s + Vector3.up * 2f, true),
                ("enemies-night", new Vector3(110, y, 118), new Vector3(122, y + 2, 118), true),
            };
            // a line-up of enemy kinds in front of the enemies view (sim stays paused; the views draw them)
            var lineup = new (Hardlight.Sim.EnemyKind K, bool Elite, float X, float Z)[]
            { (Hardlight.Sim.EnemyKind.Drone, false, 120, 112), (Hardlight.Sim.EnemyKind.Walker, false, 122, 122), (Hardlight.Sim.EnemyKind.Sniper, false, 128, 114),
              (Hardlight.Sim.EnemyKind.Bulwark, false, 130, 124), (Hardlight.Sim.EnemyKind.Walker, true, 136, 117), (Hardlight.Sim.EnemyKind.Tick, false, 117, 118) };
            run.Raid.Dev.Freeze = true; foreach (var e in lineup) { var en = run.Raid.SpawnAt(e.K, e.Elite, e.X, e.Z); en.Dropping = false; if (e.K != Hardlight.Sim.EnemyKind.Drone) en.Y = y; }
            run.StepTicks(30);
            for (int i = 0; i < 10; i++) yield return null;
            foreach (var en in run.Raid.Enemies) Debug.Log($"FLK enemy {en.Kind} {en.X:0},{en.Y:0},{en.Z:0} alive {en.Alive}");

            IEnumerator Shot(string name, Vector3 m, Vector3 look)
            {
                var mm = run.Raid.Mechs[0]; mm.X = m.x; mm.Y = m.y; mm.Z = m.z; mm.Grounded = true; run.Actors.Stand(0, m);
                var pos = m - Vector3.right * 21f + Vector3.up * 17f;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos)); cam.fieldOfView = 52f;
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(82)); Object.Destroy(tex);
                log.Add($"{name}: draws {dc} tris {tr}"); Debug.Log($"FLK shot {name} draws {dc} tris {tr}");
            }

            void Bench(string p)
            {
                // rough frame cost at the last view: 60 renders, then a readback so the GPU has finished; median of 3
                var prev = cam.targetTexture; cam.targetTexture = rt; var ms = new List<double>();
                var tex = new Texture2D(4, 4, TextureFormat.RGB24, false);
                for (int k = 0; k < 4; k++)
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 60; i++) cam.Render();
                    var old = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); tex.Apply(); RenderTexture.active = old;
                    if (k > 0) ms.Add(sw.Elapsed.TotalMilliseconds / 60.0);
                }
                cam.targetTexture = prev; Object.Destroy(tex); ms.Sort();
                log.Add($"perf {p}: {ms[1]:F2} ms/frame (1600x900, 4xMSAA, enemies view)"); Debug.Log($"FLK perf {p} {ms[1]:F2}");
            }

            foreach (bool night in new[] { false, true })
            {
                LookProfile.SetNight(night ? NightMode.On : NightMode.Off); LookProfile.Rain = false; LookProfile.RainSet = true;
                for (int i = 0; i < 30; i++) yield return null;
                var originals = new Dictionary<Renderer, Material[]>();
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)) originals[r] = r.sharedMaterials;
                foreach (var p in Profiles)
                {
                    foreach (var kv in originals) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
                    if (p != "current") { int n = Swap(toon, p); Debug.Log($"FLK profile {p} swapped {n} renderers"); }
                    for (int i = 0; i < 4; i++) yield return null;
                    foreach (var v in views)
                        if (v.Night == night) yield return Shot(v.Name + "--" + p, v.Mech, v.Look);
                    if (!night) Bench(p);
                }
                foreach (var kv in originals) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            }
            File.WriteAllLines(Path.Combine(outDir, "draws.txt"), log);
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
        }

        static bool Ours(string p) { return p == "fk-ours" || p == "fk-ours-soft"; }

        // our own shader with the Flat Kit Single cel shaping (HlInkLitFK): keeps windows, facades, cutaway, emissive
        static bool SwappableOurs(Material m)
        {
            return m != null && m.renderQueue < 2450 && m.shader != null && m.shader.name == "Hardlight/InkLit";
        }

        static Material MakeOurs(Material src, string profile)
        {
            var t = new Material(src) { name = src.name + " (" + profile + ")" };
            t.shader = Shader.Find("Hardlight/InkLitFK");
            if (profile == "fk-ours-soft") { t.SetFloat("_FkEdge", 0.25f); t.SetFloat("_FkFlatness", 0.4f); t.SetColor("_FkDim", new Color(0.62f, 0.58f, 0.72f)); }
            return t;
        }

        static bool Swappable(Material m)
        {
            if (m == null || m.renderQueue >= 2450) return false;
            var s = m.shader != null ? m.shader.name : "";
            if (s != "Hardlight/InkLit" && s != "Universal Render Pipeline/Lit" && s != "Universal Render Pipeline/Simple Lit") return false;
            if (m.IsKeywordEnabled("_EMISSION")) return false;
            if (m.HasProperty("_EmissionFromVertex") && m.GetFloat("_EmissionFromVertex") > 0.5f) return false;
            return true;
        }

        static readonly Color Violet = new Color(0.09f, 0.06f, 0.18f), Pink = new Color(1f, 0.31f, 0.6f), Cyan = new Color(0.3f, 0.9f, 1f);

        static int Swap(Shader toon, string profile)
        {
            var cache = new Dictionary<(Material, bool), Material>(); int n = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                bool actor = (r.gameObject.layer == 8 || r.gameObject.layer == 9) || (r.renderingLayerMask & 0x300u) != 0;
                var mats = r.sharedMaterials; bool any = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (Ours(profile) && src != null && src.shader != null && src.shader.name == "Hardlight/InkLit")
                    {
                        if (!SwappableOurs(src)) continue;
                        if (!cache.TryGetValue((src, false), out var o)) { o = MakeOurs(src, profile); cache[(src, false)] = o; }
                        mats[i] = o; any = true; continue;
                    }
                    if (!Swappable(src)) continue;
                    if (!cache.TryGetValue((src, actor), out var t)) { t = Make(toon, src, profile, actor); cache[(src, actor)] = t; }
                    mats[i] = t; any = true;
                }
                if (any) { r.sharedMaterials = mats; n++; }
            }
            return n;
        }

        static void Kw(Material t, string prop, float v, string kw) { t.SetFloat(prop, v); if (kw != null) t.EnableKeyword(kw); }

        static Material Make(Shader toon, Material src, string profile, bool actor)
        {
            var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
            var col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
            if (Presets.TryGetValue(profile, out var path)) return FromPreset(path, src, tex, col, actor);
            var t = new Material(toon) { name = src.name + " (" + profile + ")" };
            if (tex != null) t.SetTexture("_BaseMap", tex);
            t.SetColor("_BaseColor", col);
            t.SetFloat("_LightFalloffSize", 1f);   // tuned pass: soft point and spot light edges (no white discs at night)
            if (src.HasProperty("_UseVertexColor") && src.GetFloat("_UseVertexColor") > 0.5f) Kw(t, "_VertexColorsEnabled", 1, "DR_VERTEX_COLORS_ON");
            Kw(t, "_CelPrimaryMode", 1, "_CELPRIMARYMODE_SINGLE");
            switch (profile)
            {
                case "fk-cel":   // crisp: one hard band, violet shade, real cast shadows tinted violet
                    t.SetColor("_ColorDim", Color.Lerp(col * 0.45f, Violet, 0.45f));
                    t.SetFloat("_SelfShadingSize", 0.5f); t.SetFloat("_ShadowEdgeSize", 0.02f); t.SetFloat("_Flatness", 0.8f);
                    Kw(t, "_UnityShadowMode", 2, "_UNITYSHADOWMODE_COLOR"); t.SetColor("_UnityShadowColor", Color.Lerp(col * 0.35f, Violet, 0.6f)); t.SetFloat("_UnityShadowSharpness", 6f);
                    break;
                case "fk-soft":   // painterly: two soft bands, warm specular, pink rim, multiplied shadows
                    t.SetColor("_ColorDim", Color.Lerp(col * 0.7f, Violet, 0.25f));
                    t.SetFloat("_SelfShadingSize", 0.45f); t.SetFloat("_ShadowEdgeSize", 0.25f); t.SetFloat("_Flatness", 0.4f);
                    Kw(t, "_CelExtraEnabled", 1, "DR_CEL_EXTRA_ON"); t.SetColor("_ColorDimExtra", Color.Lerp(col * 0.4f, Violet, 0.5f));
                    t.SetFloat("_SelfShadingSizeExtra", 0.75f); t.SetFloat("_ShadowEdgeSizeExtra", 0.2f); t.SetFloat("_FlatnessExtra", 0.4f);
                    Kw(t, "_SpecularEnabled", 1, "DR_SPECULAR_ON"); t.SetColor("_FlatSpecularColor", new Color(1f, 0.92f, 0.8f) * 0.6f); t.SetFloat("_FlatSpecularSize", 0.06f); t.SetFloat("_FlatSpecularEdgeSmoothness", 0.4f);
                    Kw(t, "_RimEnabled", 1, "DR_RIM_ON"); t.SetColor("_FlatRimColor", Pink * 0.5f); t.SetFloat("_FlatRimSize", 0.35f); t.SetFloat("_FlatRimEdgeSmoothness", 0.5f); t.SetFloat("_FlatRimLightAlign", 0.3f);
                    Kw(t, "_UnityShadowMode", 1, "_UNITYSHADOWMODE_MULTIPLY"); t.SetFloat("_UnityShadowPower", 0.45f);
                    break;
                case "fk-graphic":   // comic: hard band, world height gradient to violet at street level, cyan rim, black Flat Kit outline
                    t.SetColor("_ColorDim", Color.Lerp(col * 0.3f, Violet, 0.5f));
                    t.SetFloat("_SelfShadingSize", 0.55f); t.SetFloat("_ShadowEdgeSize", 0.0f); t.SetFloat("_Flatness", 1f);
                    Kw(t, "_GradientEnabled", 1, "DR_GRADIENT_ON"); Kw(t, "_GradientSpace", 0, "_GRADIENTSPACE_WORLD");
                    t.SetColor("_ColorGradient", Color.Lerp(col, Violet, 0.55f)); t.SetFloat("_GradientCenterY", 4f); t.SetFloat("_GradientSize", 30f); t.SetFloat("_GradientAngle", 0f);
                    Kw(t, "_RimEnabled", 1, "DR_RIM_ON"); t.SetColor("_FlatRimColor", Cyan * 0.6f); t.SetFloat("_FlatRimSize", 0.25f); t.SetFloat("_FlatRimEdgeSmoothness", 0.05f); t.SetFloat("_FlatRimLightAlign", 0f);
                    Kw(t, "_OutlineEnabled", 1, "DR_OUTLINE_ON"); t.SetFloat("_OutlineWidth", 2f); t.SetColor("_OutlineColor", new Color(0.04f, 0.03f, 0.07f)); t.SetFloat("_OutlineScale", 1f);
                    Kw(t, "_UnityShadowMode", 2, "_UNITYSHADOWMODE_COLOR"); t.SetColor("_UnityShadowColor", Color.Lerp(col * 0.3f, Violet, 0.7f)); t.SetFloat("_UnityShadowSharpness", 10f);
                    break;
            }
            if (!actor) { t.SetFloat("_RimEnabled", 0); t.DisableKeyword("DR_RIM_ON"); }   // tuned pass: rim on mechs and enemies only, never on streets and walls
            return t;
        }

        // A Flat Kit preset as shipped (its bands, specular, rim, gradient), recoloured: each shade colour keeps the preset's ratio to its base colour.
        static Material FromPreset(string path, Material src, Texture tex, Color col, bool actor)
        {
            var pre = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path); Assert.IsNotNull(pre, path);
            var t = new Material(pre) { name = src.name + " (" + pre.name + ")" };
            var pb = pre.GetColor("_BaseColor");
            foreach (var prop in new[] { "_ColorDim", "_ColorDimExtra", "_ColorGradient" })
            {
                if (!t.HasProperty(prop)) continue; var c = pre.GetColor(prop);
                float k = Mathf.Clamp(c.grayscale / Mathf.Max(pb.grayscale, 0.05f), 0.15f, 1.3f);   // the preset's shade depth, our hue
                var d = col * k; d.a = 1f; t.SetColor(prop, Color.Lerp(d, Violet, prop == "_ColorGradient" ? 0.35f : 0.2f));
            }
            t.SetTexture("_BaseMap", tex); t.SetColor("_BaseColor", col); t.SetFloat("_LightFalloffSize", 1f);
            if (src.HasProperty("_UseVertexColor") && src.GetFloat("_UseVertexColor") > 0.5f) Kw(t, "_VertexColorsEnabled", 1, "DR_VERTEX_COLORS_ON");
            if (!actor) { t.SetFloat("_RimEnabled", 0); t.DisableKeyword("DR_RIM_ON"); }
            if (t.GetFloat("_UnityShadowMode") < 0.5f) Kw(t, "_UnityShadowMode", 1, "_UNITYSHADOWMODE_MULTIPLY");
            t.SetFloat("_UnityShadowPower", Mathf.Max(t.GetFloat("_UnityShadowPower"), 0.4f));
            return t;
        }
    }
}
#endif
