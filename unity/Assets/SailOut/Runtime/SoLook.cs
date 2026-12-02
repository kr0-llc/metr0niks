using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SailOut
{
    // L swaps the look of every loaded material SailOut turned toon: Flat Kit toon <-> the pack's own URP Lit.
    // The materials are the packs' assets, so the Editor keeps whichever look was on when Play stops;
    // leaving Play mode puts toon back so a rebuild never sees a mix.
    public class SoLook : MonoBehaviour
    {
        public const string Tag = "SailOutOriginal";
        /// <summary>Fires whenever the look changes (true: toon). Things that own their own materials (Bell-E) follow it.</summary>
        public static event System.Action<bool> OnLook;
        public static bool IsToon;
        public bool Toon = true;
        public SoToonProfile Profile;   // kr0 2026-12-02: starts in toon (Current bright); L shows the packs lit look
        readonly Dictionary<Material, Color> toonTint = new Dictionary<Material, Color>();
        readonly Dictionary<Material, Shader> toonShader = new Dictionary<Material, Shader>();

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && !SoInput.Blocked && k.lKey.wasPressedThisFrame) Set(!Toon);
        }

        public void Set(bool toon)
        {
            Toon = toon; IsToon = toon;
            Features(toon);
            if (Profile) SoLookWorld.Apply(Profile, toon);   // time of day in the toon look; the lit look gets a fair light too (ApplyLit), so L compares like with like
            OnLook?.Invoke(toon);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (!sc.isLoaded) continue;
                foreach (var root in sc.GetRootGameObjects())
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in r.sharedMaterials) Swap(m, toon);
            }
            SoLookActors.Dirty = true;   // Mobs and Player re-apply their own shader after the swap
        }

        /// <summary>The pause menu's LOOK button: lit, then each named look in turn, then lit again. Returns the label.</summary>
        public string Cycle()
        {
            if (!Profile || Profile.Looks == null || Profile.Looks.Length == 0) { Set(!Toon); return Label; }
            if (!Toon) { Profile.SelectLook(0); Set(true); }
            else if (Profile.ActiveLook + 1 >= Profile.Looks.Length) Set(false);
            else Profile.SelectLook(Profile.ActiveLook + 1);
            return Label;
        }

        public string Label => !Toon ? "LIT" : Profile ? Profile.ActiveTitle.ToUpperInvariant() : "TOON";

        void Swap(Material m, bool toon)
        {
            if (!m) return;
            string orig = m.GetTag(Tag, false);
            if (string.IsNullOrEmpty(orig)) return;
            if (!toonShader.ContainsKey(m)) toonShader[m] = m.shader.name.StartsWith("FlatKit") ? m.shader : Shader.Find("FlatKit/Stylized Surface");
            // The far city floor's tint (0.3) is tuned for the toon shader; under URP Lit it multiplies a dark dirt texture and reads black
            // (visual critic r2, B2/N1). The lit look gets a lighter tint for it; toon puts the tuned value back.
            if (m.name == "SoCityFloor" && m.HasProperty("_BaseColor"))
            {
                if (!toon && !toonTint.ContainsKey(m)) { toonTint[m] = m.GetColor("_BaseColor"); m.SetColor("_BaseColor", new Color(1.1f, 1.1f, 1.2f)); }
                else if (toon && toonTint.TryGetValue(m, out var tc)) { m.SetColor("_BaseColor", tc); toonTint.Remove(m); }
            }
            var want = toon ? toonShader[m] : Shader.Find(orig);
            if (want && m.shader != want) m.shader = want;
            // Changing the shader resets the render queue to the shader's own (2000): the blended posters (HoloAds*, Ads*b, _Surface 1) then
            // draw with the opaque queue and ZWrite off, so the wall behind paints over them and the picture vanishes. Keep them transparent.
            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f && m.renderQueue < 3000) m.renderQueue = 3000;
        }

        // Flat Kit's screen passes (ink outline, neon gradient fog) sit on SailOut's renderer and run only in the toon look.
        // Found by type name, so SailOut needs no reference to Flat Kit's assembly (the pack is not in git).
        static bool toonOn, wantOutline = true, wantFog = true;

        // The toon profile turns either pass off (SoToonProfile.Outline / Fog); they still only run in the toon look.
        public static void ToonPasses(bool outline, bool fog) { wantOutline = outline; wantFog = fog; Features(toonOn); }

        // Neon needs a lower bloom threshold under toon than under the packs' lit look (SoToonProfile.BloomThreshold, Intensity).
        // Works on the scene volume's runtime copy (Volume.profile), so the shared post asset never changes.
        static float toonThr = 1.1f, toonInt = 1.6f, packThr = -1, packInt;
        public static void ToonBloom(float threshold, float intensity) { toonThr = threshold; toonInt = intensity; Bloom(toonOn); }
        static void Bloom(bool toon)
        {
            if (!Application.isPlaying) return;
            var v = FindAnyObjectByType<UnityEngine.Rendering.Volume>();
            if (!v || !v.sharedProfile || !v.profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var b)) return;
            if (packThr < 0) { packThr = b.threshold.value; packInt = b.intensity.value; }
            b.threshold.value = toon ? toonThr : packThr;
            b.intensity.value = toon ? toonInt : packInt;
        }

        static void Features(bool on)
        {
            toonOn = on;
            Bloom(on);
            var rp = QualitySettings.renderPipeline ?? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            if (!rp) return;
            var f = rp.GetType().GetField("m_RendererDataList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f?.GetValue(rp) is not ScriptableObject[] list) return;
            foreach (var data in list)
            {
                if (!data) continue;
                var ff = data.GetType().GetProperty("rendererFeatures");
                if (ff?.GetValue(data) is not System.Collections.IEnumerable feats) continue;
                foreach (var o in feats)
                    if (o is ScriptableObject so && so && so.GetType().Name.StartsWith("FlatKit") && so.name.StartsWith("SoToon"))
                        so.GetType().GetMethod("SetActive")?.Invoke(so, new object[] { on && (so.name.Contains("Outline") ? wantOutline : wantFog) });
            }
        }

        void Start()
        {
            // the toon profile (Assets/SailOut/Rendering/SoToonProfile.asset, set by the scene builder) and its in-game sliders, K
            if (Profile) Profile.SelectStartLook();   // every run starts from the saved copy of the look kr0 last picked (PlayerPrefs)
            if (Profile && !GetComponent<SoLookLab>()) gameObject.AddComponent<SoLookLab>().Profile = Profile;
            if (Profile && !GetComponent<SoLookActors>()) gameObject.AddComponent<SoLookActors>().Profile = Profile;
            Set(Toon);
        }
        void OnDisable() { bool keep = Toon; if (!Toon) Set(true); Toon = keep; Features(false); packThr = -1; SoLookWorld.Restore(); }   // the field keeps the scene's choice   // the assets stay toon in the Editor (the builder's state)
    }
}
