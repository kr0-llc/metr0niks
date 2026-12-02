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
    // FLAT vs Flat Kit (tech-artist 2026-11-30, kr0: "show me the effect of the Flat Kit toon shader from my Unity assets"; run by hand, never in a suite,
    // never on main defaults). Needs the Asset Store package imported into a scratch checkout (Assets/FlatKit is gitignored); without it the test
    // is ignored. Env: UCTOON_OUT (folder), UCTOON_NIGHT (1: night too), UCTOON_ACTORS (1: swap the mechs' and enemies' materials as well).
    // Shoots the five District 1 views (UndercityD1Capture.Views) under FLAT, then swaps every opaque Hardlight/InkLit, URP Lit or Simple Lit
    // material for a NEW Flat Kit Stylized Surface copy (cached per source; assets are never touched; the copies die with play mode) and shoots
    // again. Emissive and transparent materials (neon, halos, Netsight, zone fields, particles, UI) stay, so the night lights stay.
    [Explicit("capture harness: needs a GPU, the Flat Kit import and UCTOON_OUT")]
    public class UndercityToonCapture
    {
        public static int Swapped, VertexColourMats, MeanColourMats, Skipped;

        [UnityTest, Timeout(1800000)]
        public IEnumerator Capture()
        {
            var toon = Shader.Find("FlatKit/Stylized Surface");
            if (toon == null) Assert.Ignore("Flat Kit is not imported in this checkout");
            var outDir = System.Environment.GetEnvironmentVariable("UCTOON_OUT"); Assert.IsNotEmpty(outDir); Directory.CreateDirectory(outDir);
            bool night = System.Environment.GetEnvironmentVariable("UCTOON_NIGHT") == "1", actors = System.Environment.GetEnvironmentVariable("UCTOON_ACTORS") == "1";
            HlGame.SaveDirOverride = Path.Combine(Path.GetTempPath(), "hardlight-play-" + System.Guid.NewGuid().ToString("N"));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/Metr0niks - Latest Game.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var run = Object.FindFirstObjectByType<HlRunner>(); var game = HlGame.Instance;
            game.NewCampaign(); game.ShowGarage(); game.DropIn(); yield return null;
            run.Raid.WavesOn = false; run.Raid.Enemies.Clear(); run.Raid.Queue.Clear(); run.Paused = true; run.CameraFree = true; Time.timeScale = 0f;
            LookProfile.SetShader(ShaderLook.Flat);
            for (int i = 0; i < 20; i++) yield return null;
            var cam = run.Cam; var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            var log = new List<string>(); var views = UndercityD1Capture.ViewsFor(run.Raid);

            IEnumerator Shot(string name, Vector3 m, Vector3 look)
            {
                var m0 = run.Raid.Mechs[0]; m0.X = m.x; m0.Y = m.y; m0.Z = m.z; m0.Grounded = true; run.Actors.Stand(0, m);
                var pos = m - Vector3.right * 21f + Vector3.up * 17f;
                cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos)); cam.fieldOfView = 52f;
                { float t0 = Time.realtimeSinceStartup; int f = 0; while (f++ < 8 || Time.realtimeSinceStartup - t0 < 1.0f) yield return null; }   // the wet lobes fade in on real time (HlNightPools.FadeSecs)
                var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render();
                int dc = UnityEditor.UnityStats.drawCalls, tr = UnityEditor.UnityStats.triangles;
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = old;
                cam.targetTexture = prev;
                File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(78)); Object.Destroy(tex);
                log.Add($"{name}: draws {dc} tris {tr}"); Debug.Log($"UCTOON shot {name} draws {dc} tris {tr}");
            }

            IEnumerator All(string look)
            {
                foreach (bool n in night ? new[] { false, true } : new[] { false })
                {
                    LookProfile.SetNight(n ? NightMode.On : NightMode.Off); LookProfile.Rain = false; LookProfile.RainSet = true;
                    for (int i = 0; i < 30; i++) yield return null;
                    foreach (var v in views)
                    {
                        if ((!n && v.Name == "night-street") || v.Name == "slum-lane") continue;
                        yield return Shot(v.Name + "-" + look + (n ? "-night" : "-day"), v.Mech, v.Look);
                    }
                }
            }

            yield return All("flat");
            Swap(toon, actors);
            Debug.Log($"UCTOON swapped {Swapped} renderers' materials; vertex colour on {VertexColourMats}, mean colour {MeanColourMats}, skipped {Skipped}");
            yield return All("flatkit");
            File.WriteAllLines(Path.Combine(outDir, "draws.txt"), log);
            rt.Release(); Time.timeScale = 1f; HlGame.SaveDirOverride = null;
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

        // A new Flat Kit material per source (SailOut's recipe, SoMaterials.Toon: one cel band, a night-violet shadow side), the base map and colour carried over.
        static void Swap(Shader toon, bool actors)
        {
            var cache = new Dictionary<Material, Material>(); var mpb = new MaterialPropertyBlock();
            Swapped = VertexColourMats = MeanColourMats = Skipped = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                bool actor = (r.gameObject.layer == 8 || r.gameObject.layer == 9) || (r.renderingLayerMask & 0x300u) != 0;
                if (actor && !actors) { Skipped++; continue; }
                var mats = r.sharedMaterials; bool any = false; bool vc = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i]; if (!Swappable(src)) continue;
                    bool usesVc = src.HasProperty("_UseVertexColor") && src.GetFloat("_UseVertexColor") > 0.5f;
                    if (!cache.TryGetValue(src, out var t))
                    {
                        t = new Material(toon) { name = src.name + " (flatkit)" };
                        var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                        var col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
                        if (tex != null && t.HasProperty("_BaseMap")) t.SetTexture("_BaseMap", tex);
                        if (t.HasProperty("_BaseColor")) t.SetColor("_BaseColor", col);
                        t.SetFloat("_CelPrimaryMode", 1); t.EnableKeyword("_CELPRIMARYMODE_SINGLE");
                        t.SetColor("_ColorDim", Color.Lerp(col * 0.4f, new Color(0.09f, 0.06f, 0.18f), 0.45f));
                        t.SetFloat("_SelfShadingSize", 0.5f); t.SetFloat("_ShadowEdgeSize", 0.05f); t.SetFloat("_Flatness", 0.6f);
                        if (usesVc) VertexColour(t);
                        cache[src] = t;
                    }
                    mats[i] = t; any = true; vc |= usesVc;
                }
                if (!any) continue;
                r.sharedMaterials = mats; Swapped++;
                if (vc && !VertexColourSupported)
                {
                    // no vertex-colour path in the toon shader: the mesh's mean vertex colour as its base colour (notes.md says so)
                    var mf = r.GetComponent<MeshFilter>(); var mesh = mf != null ? mf.sharedMesh : null;
                    if (mesh != null && mesh.isReadable) { var cs = mesh.colors; if (cs.Length > 0) { var sum = Color.black; foreach (var c in cs) sum += c; sum /= cs.Length; sum.a = 1f; r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", sum); r.SetPropertyBlock(mpb); MeanColourMats++; } }
                }
            }
        }

        /// Set after import: true when the Stylized Surface shader has a vertex-colour switch (VertexColour turns it on).
        public static bool VertexColourSupported;
        static void VertexColour(Material t)
        {
            // Flat Kit's Stylized Surface has a vertex-colour switch: [Toggle(DR_VERTEX_COLORS_ON)] _VertexColorsEnabled (a shader_feature_local)
            if (t.HasProperty("_VertexColorsEnabled")) { t.SetFloat("_VertexColorsEnabled", 1f); t.EnableKeyword("DR_VERTEX_COLORS_ON"); VertexColourSupported = true; }
            if (VertexColourSupported) VertexColourMats++;
        }
    }
}
#endif
