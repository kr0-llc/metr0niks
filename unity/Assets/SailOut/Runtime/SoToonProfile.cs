using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SailOut
{
    // The toon look in one asset (kr0 2026-11-30: an easy way to adjust the shader, in the Inspector or in the scene).
    // Every pack material SailOut turned toon is listed here; editing a value re-tones all of them at once, plus Flat Kit's
    // outline and fog passes. Select Assets/SailOut/Rendering/SoToonProfile.asset and drag the sliders (Edit or Play mode),
    // or press K in play for the same sliders in game (SoLookLab).
    // Nothing saves by itself (kr0 2026-12-01): the sliders are a live preview, Save look keeps them (SavedLook), Revert goes
    // back to the saved look, Reset to default goes back to the field defaults below. Every Play start and every return to
    // Edit mode loads the saved look, so an unsaved tweak never sticks.
    [CreateAssetMenu(menuName = "Metr0niks/SailOut/Toon Profile")]
    public class SoToonProfile : ScriptableObject
    {
        [Header("Shade")]
        [Range(0, 1)] public float ShadowSize = 0.55f;
        [Range(0, 0.5f)] public float ShadowEdge = 0.04f;
        [Range(0, 1)] public float Flatness = 0.75f;
        [Tooltip("The shadow side: the base colour darkened and pushed toward this")] public Color ShadowTint = new Color(0.07f, 0.05f, 0.16f);
        [Range(0, 1)] public float ShadowTintAmount = 0.45f;
        [Range(0, 1)] public float ShadowDarken = 0.5f;
        public bool SecondBand = true;
        public Color SecondBandColor = new Color(0.03f, 0.02f, 0.08f);
        [Range(0, 1)] public float SecondBandSize = 0.8f;
        [Tooltip("How much the street lights tint the bands with their own colour (0 = white light)")]
        [Range(0, 1)] public float LightContribution = 1f;
        [Tooltip("Street light pools: 0 floods a light's whole range at full strength, higher fades it toward its edge")]
        [Range(0, 1)] public float LightFalloff = 0.15f;
        [Range(0, 1)] public float ShadowsFromLights = 0.35f;

        [Header("Rim and shine")]
        public bool Rim = true;
        [ColorUsage(false, true)] public Color RimColor = new Color(0.18f, 0.77f, 0.9f);
        [Range(0, 1)] public float RimSize = 0.25f;
        [Range(0, 1)] public float RimLightAlign = 0.4f;
        public bool Shine = true;
        [ColorUsage(false, true)] public Color ShineColor = new Color(0.8f, 0.44f, 0.68f);
        [Range(0, 1)] public float ShineSize = 0.06f;
        [Range(0, 4)] public float GlowBoost = 2.5f;
        [Tooltip("Bloom under toon: lower threshold = more signs bloom")] [Range(0.3f, 3)] public float BloomThreshold = 1.1f;
        [Range(0, 5)] public float BloomIntensity = 1.6f;

        [Header("Outline (Flat Kit screen pass)")]
        public bool Outline = true;
        public Color OutlineColor = new Color(0.02f, 0.01f, 0.05f, 1f);
        [Range(1, 6)] public int OutlineThickness = 1;
        [Range(0, 1)] public float OutlineDepth = 0.02f;
        [Range(0, 1)] public float OutlineNormals = 0.25f;
        [Tooltip("Flat Kit only fades the ink with distance when this is on; off, far buildings turn to a black mass of lines (the dark corridors)")]
        public bool OutlineFade = false;
        public float OutlineFadeStart = 40f, OutlineFadeEnd = 160f;

        [Header("Fog (Flat Kit screen pass)")]
        public bool Fog = true;
        public Color FogNear = new Color(0.05f, 0.03f, 0.12f, 0f);
        public Color FogMid = new Color(0.16f, 0.05f, 0.26f, 0.45f);
        public Color FogFar = new Color(0.2f, 0.06f, 0.26f, 0.5f);
        public float FogStart = 25f, FogEnd = 420f;
        public Color GroundMist = new Color(0.08f, 0.14f, 0.26f, 0.4f);
        [Range(0, 1)] public float GroundMistAmount = 0.35f;

        [Header("Cartoon (textures)")]
        [Tooltip("Flat Kit's texture impact: lower pulls every texture toward its flat base colour (brighter, less grit, more cartoon)")]
        [Range(0, 1)] public float TextureImpact = 1f;

        [Header("Time of day (applies only when on; the Current look leaves the scene's own light alone)")]
        public bool TimeOfDay = false;
        [ColorUsage(false, true)] public Color SunColor = new Color(0.62f, 0.66f, 1f);
        [Range(0, 4)] public float SunIntensity = 1.2f;
        [Range(0, 360)] public float SunYaw = 200f;
        [Range(-10, 90)] public float SunPitch = 35f;
        public Color AmbientSky = new Color(0.34f, 0.34f, 0.62f);
        public Color AmbientEquator = new Color(0.26f, 0.24f, 0.46f);
        public Color AmbientGround = new Color(0.14f, 0.1f, 0.22f);
        [Range(0, 3)] public float AmbientIntensity = 1f;
        public Color SkyTop = new Color(0.03f, 0.02f, 0.12f);
        public Color SkyHorizon = new Color(0.25f, 0.1f, 0.4f);
        [Range(0.1f, 3)] public float SkyExponent = 0.7f;
        [Range(-2, 3)] public float PostExposure = 0.5f;
        [Range(-50, 50)] public float PostSaturation = 10f;
        [Range(-50, 50)] public float PostContrast = 0f;

        [Header("Mobs (drones and droids): their own shader and sliders")]
        public SoLookGroup Mobs = new SoLookGroup();
        [Header("Player (Bell-E)")]
        public SoLookGroup Player = new SoLookGroup();

        [HideInInspector] public string SavedLook;   // the tuning fields as JSON, written only by Save()

        [Header("Wiring (filled by the material converter)")]
        public List<Material> Materials = new List<Material>();
        public ScriptableObject OutlineSettings, FogSettings;
        public Material[] Presets;   // Flat Kit's shared presets, for the Look Lab
        [Tooltip("The named looks (Rendering/SoLook-*.asset); the first is the one the profile started as")] public SoLookPreset[] Looks;
        [HideInInspector] public int ActiveLook;
        [HideInInspector] public List<Material> GlowMats = new List<Material>();   // each sign's own glow, before GlowBoost
        [HideInInspector] public List<Color> GlowBase = new List<Color>();

        static readonly int[] none = { };

        void OnValidate() { if (Materials != null && Materials.Count > 0) Apply(); }

        // ---- save, revert, reset (the wiring below Materials is never part of a look) ----
        static readonly string[] wiring = { "Materials", "OutlineSettings", "FogSettings", "Presets", "GlowMats", "GlowBase", "SavedLook", "Looks", "ActiveLook" };

        static IEnumerable<FieldInfo> Tuning() { foreach (var f in typeof(SoToonProfile).GetFields(BindingFlags.Public | BindingFlags.Instance)) if (System.Array.IndexOf(wiring, f.Name) < 0) yield return f; }

        // a copy of this profile with only the tuning fields, for JSON
        string Json()
        {
            var t = CreateInstance<SoToonProfile>();
            foreach (var f in Tuning()) f.SetValue(t, f.GetValue(this));
            t.Materials = null; t.GlowMats = null; t.GlowBase = null; t.Presets = null; t.Looks = null;
            var j = Strip(JsonUtility.ToJson(t)); DestroyImmediate(t); return j;
        }

        void Load(SoToonProfile from)
        {
            foreach (var f in Tuning()) { var v = f.GetValue(from); f.SetValue(this, v is SoLookGroup g ? g.Clone() : v); }
        }

        public bool Unsaved => Json() != SavedLook;
        static string Strip(string j) { int i = j.IndexOf(",\"Materials\""); return i < 0 ? j : j.Substring(0, i) + "}"; }

        public void Save()
        {
            SavedLook = Json();
            var a = Active; if (a) { a.Saved = SavedLook; }
#if UNITY_EDITOR
            if (a) { UnityEditor.EditorUtility.SetDirty(a); UnityEditor.AssetDatabase.SaveAssetIfDirty(a); }
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(this);
#endif
        }

        public void Revert()
        {
            var a = Active;
            if (a) SavedLook = a.Saved;   // the active look's own saved copy
            if (string.IsNullOrEmpty(SavedLook)) { ResetToDefault(); SavedLook = Json(); return; }
            var t = CreateInstance<SoToonProfile>();
            JsonUtility.FromJsonOverwrite(SavedLook, t);
            Load(t); DestroyImmediate(t);
            Apply();
        }

        // the active look's factory values (the code in SoLookPresets); with no looks wired, the field defaults
        public void ResetToDefault()
        {
            var t = CreateInstance<SoToonProfile>();
            var a = Active;
            if (a) SoLookPresets.Fill(t, a.Title);
            Load(t); DestroyImmediate(t);
            Apply();
        }

        public SoLookPreset Active => Looks != null && ActiveLook >= 0 && ActiveLook < Looks.Length ? Looks[ActiveLook] : null;
        public string ActiveTitle => Active ? Active.Title : "Current";

        /// <summary>Switches the whole profile to another named look (its saved copy, or its factory values) and remembers the choice.</summary>
        public void SelectLook(int i, bool remember = true)
        {
            if (Looks == null || Looks.Length == 0) return;
            ActiveLook = Mathf.Clamp(i, 0, Looks.Length - 1);
            var a = Active; SavedLook = a ? a.Saved : "";
            if (remember && a) PlayerPrefs.SetString(PrefKey, a.Title);
            Revert();
        }

        public const string PrefKey = "SailOut.Look";
        public int IndexOf(string title) { if (Looks != null) for (int i = 0; i < Looks.Length; i++) if (Looks[i] && string.Equals(Looks[i].Title, title, System.StringComparison.OrdinalIgnoreCase)) return i; return -1; }

        /// <summary>The look a Play starts with: the one kr0 last picked (PlayerPrefs), else the profile's default look.</summary>
        public void SelectStartLook()
        {
            if (Looks == null || Looks.Length == 0) { Revert(); return; }
            int i = IndexOf(PlayerPrefs.GetString(PrefKey, ""));
            if (i < 0) i = IndexOf(SoLookPresets.Default);
            SelectLook(Mathf.Max(0, i), false);
        }

        public void Apply()
        {
            foreach (var m in Materials) if (m && m.shader && m.shader.name == "FlatKit/Stylized Surface") Tone(m);
            Passes();
        }

        // The whole recipe, so a Flat Kit preset tried in the Look Lab is undone by the next Apply (Revert, Reset).
        public void Tone(Material m, SoLookGroup g = null)
        {
            bool own = g != null;   // a Mobs or Player material: its own shade, rim, outline and glow
            float darken = own ? g.Shade : ShadowDarken, tintAmt = own ? g.ShadeTint : ShadowTintAmount;
            bool rim = own ? g.Rim > 0.001f : Rim;
            var col = m.GetColor("_BaseColor");
            m.SetFloat("_CelPrimaryMode", 1);
            m.EnableKeyword("_CELPRIMARYMODE_SINGLE"); m.DisableKeyword("_CELPRIMARYMODE_STEPS"); m.DisableKeyword("_CELPRIMARYMODE_CURVE");
            m.SetFloat("_GradientEnabled", 0); m.DisableKeyword("DR_GRADIENT_ON");
            m.SetFloat("_ShadowEdgeSizeExtra", 0.03f);
            m.SetFloat("_FlatnessExtra", 1f);
            m.SetFloat("_FlatRimEdgeSmoothness", 0.02f);
            m.SetFloat("_FlatSpecularEdgeSmoothness", 0.05f);
            m.SetFloat("_UnityShadowMode", 1); m.EnableKeyword("_UNITYSHADOWMODE_MULTIPLY"); m.DisableKeyword("_UNITYSHADOWMODE_NONE"); m.DisableKeyword("_UNITYSHADOWMODE_COLOR");
            m.SetFloat("_OutlineEnabled", 0); m.DisableKeyword("DR_OUTLINE_ON");   // the screen pass draws the outline
            m.SetColor("_ColorDim", Color.Lerp(col * darken, ShadowTint, tintAmt));
            m.SetFloat("_SelfShadingSize", ShadowSize);
            m.SetFloat("_ShadowEdgeSize", ShadowEdge);
            m.SetFloat("_Flatness", Flatness);
            Key(m, "_CelExtraEnabled", "DR_CEL_EXTRA_ON", SecondBand);
            m.SetColor("_ColorDimExtra", SecondBandColor);
            m.SetFloat("_SelfShadingSizeExtra", SecondBandSize);
            m.SetFloat("_LightContribution", LightContribution);
            m.SetFloat("_LightFalloffSize", LightFalloff);
            m.SetFloat("_UnityShadowPower", ShadowsFromLights);
            Key(m, "_RimEnabled", "DR_RIM_ON", rim); m.SetFloat("_FlatRimEnabled", rim ? 1 : 0);
            m.SetColor("_FlatRimColor", own ? g.RimColor : RimColor);
            m.SetFloat("_FlatRimSize", own ? g.Rim : RimSize);
            m.SetFloat("_TextureImpact", TextureImpact);
            m.SetFloat("_FlatRimLightAlign", RimLightAlign);
            Key(m, "_SpecularEnabled", "DR_SPECULAR_ON", Shine); m.SetFloat("_FlatSpecularEnabled", Shine ? 1 : 0);
            m.SetColor("_FlatSpecularColor", ShineColor);
            m.SetFloat("_FlatSpecularSize", ShineSize);
            if (own)
            {
                bool ol = g.Outline > 0.001f;   // the pack's per-material ink hull, on top of the screen pass
                Key(m, "_OutlineEnabled", "DR_OUTLINE_ON", ol);
                m.SetFloat("_OutlineWidth", g.Outline); m.SetColor("_OutlineColor", g.OutlineColor);
            }
            else if (m.IsKeywordEnabled("_EMISSION"))
            {
                // the sign's own glow, kept from the pack, scaled by GlowBoost against the value it came with
                int gi = GlowMats.IndexOf(m);
                if (gi < 0) { GlowMats.Add(m); GlowBase.Add(m.GetColor("_EmissionColor")); gi = GlowMats.Count - 1; }
                var baseGlow = GlowBase[gi];
                m.SetColor("_EmissionColor", (Color)baseGlow * GlowBoost);
            }
        }

        static void Key(Material m, string prop, string kw, bool on)
        {
            m.SetFloat(prop, on ? 1 : 0);
            if (on) m.EnableKeyword(kw); else m.DisableKeyword(kw);
        }

        // Flat Kit's settings objects, by reflection (the pack is not in SailOut's assembly references).
        void Passes()
        {
            if (OutlineSettings)
            {
                Set(OutlineSettings, "edgeColor", OutlineColor);
                Set(OutlineSettings, "thickness", OutlineThickness);
                Set(OutlineSettings, "minDepthThreshold", OutlineDepth);
                Set(OutlineSettings, "maxDepthThreshold", OutlineDepth + 0.18f);
                Set(OutlineSettings, "minNormalsThreshold", OutlineNormals);
                Set(OutlineSettings, "maxNormalsThreshold", OutlineNormals + 0.35f);
                Set(OutlineSettings, "fadeWithDistance", OutlineFade);
                Set(OutlineSettings, "fadeRangeStart", OutlineFadeStart);
                Set(OutlineSettings, "fadeRangeEnd", OutlineFadeEnd);
                Changed(OutlineSettings);
            }
            FogPass();
            SoLook.ToonPasses(Outline, Fog);
            SoLook.ToonBloom(BloomThreshold, BloomIntensity);
            SoLookWorld.Apply(this, SoLook.IsToon);
            SoLookActors.Dirty = true;
        }

        /// <summary>Time of day only (a level change swapped the scene's light): no material is re-toned. A level with its own look (SoLevelLook) keeps its fog too.</summary>
        public void Retime() { FogPass(); SoLookWorld.Apply(this, SoLook.IsToon); }

        // the Flat Kit fog pass: this profile's gradient, or the loaded level's own (SoLevelLook, the Foundry's brown smog) while one is loaded
        void FogPass()
        {
            if (!FogSettings) return;
            var lv = Application.isPlaying ? SoLevelLook.Active : null;   // only in play: in the Editor the profile asset keeps its own fog
            Color n = lv ? lv.FogNear : FogNear, m = lv ? lv.FogMid : FogMid, f = lv ? lv.FogFar : FogFar, mist = lv ? lv.GroundMist : GroundMist;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(n, 0), new GradientColorKey(m, 0.5f), new GradientColorKey(f, 1) },
                      new[] { new GradientAlphaKey(n.a, 0), new GradientAlphaKey(m.a, 0.5f), new GradientAlphaKey(f.a, 1) });
            Set(FogSettings, "distanceGradient", g);
            Set(FogSettings, "near", lv ? lv.FogStart : FogStart);
            Set(FogSettings, "far", lv ? lv.FogEnd : FogEnd);
            var h = new Gradient();
            h.SetKeys(new[] { new GradientColorKey(mist, 0), new GradientColorKey(mist, 1) }, new[] { new GradientAlphaKey(mist.a, 0), new GradientAlphaKey(0, 1) });
            Set(FogSettings, "heightGradient", h);
            Set(FogSettings, "heightFogIntensity", GroundMistAmount);
            Changed(FogSettings);
        }

        static void Set(object o, string field, object v) => o.GetType().GetField(field, BindingFlags.Public | BindingFlags.Instance)?.SetValue(o, v);

        // Flat Kit's settings raise onSettingsChanged from their own OnValidate; call it so the passes pick the values up now.
        static void Changed(ScriptableObject so)
        {
            var mi = so.GetType().GetMethod("OnValidate", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            mi?.Invoke(so, null);
        }
    }
}
