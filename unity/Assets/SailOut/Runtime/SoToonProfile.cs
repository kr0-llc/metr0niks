using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SailOut
{
    // The toon look in one asset (kr0 2026-11-30: an easy way to adjust the shader, in the Inspector or in the scene).
    // Every pack material SailOut turned toon is listed here; editing a value re-tones all of them at once, plus Flat Kit's
    // outline and fog passes. Select Assets/SailOut/Rendering/SoToonProfile.asset and drag the sliders (Edit or Play mode),
    // or press K in play for the same sliders in game (SoLookLab). Values are saved in the asset, so a tune you like stays.
    [CreateAssetMenu(menuName = "Metr0niks/SailOut/Toon Profile")]
    public class SoToonProfile : ScriptableObject
    {
        [Header("Shade")]
        [Range(0, 1)] public float ShadowSize = 0.55f;
        [Range(0, 0.5f)] public float ShadowEdge = 0.04f;
        [Range(0, 1)] public float Flatness = 0.75f;
        [Tooltip("The shadow side: the base colour darkened and pushed toward this")] public Color ShadowTint = new Color(0.07f, 0.05f, 0.16f);
        [Range(0, 1)] public float ShadowTintAmount = 0.55f;
        [Range(0, 1)] public float ShadowDarken = 0.35f;
        public bool SecondBand = true;
        public Color SecondBandColor = new Color(0.03f, 0.02f, 0.08f);
        [Range(0, 1)] public float SecondBandSize = 0.8f;
        [Range(0, 1)] public float LightContribution = 0.7f;
        [Range(0, 1)] public float ShadowsFromLights = 0.35f;

        [Header("Rim and shine")]
        public bool Rim = true;
        [ColorUsage(false, true)] public Color RimColor = new Color(0.18f, 0.77f, 0.9f);
        [Range(0, 1)] public float RimSize = 0.18f;
        [Range(0, 1)] public float RimLightAlign = 0.4f;
        public bool Shine = true;
        [ColorUsage(false, true)] public Color ShineColor = new Color(0.8f, 0.44f, 0.68f);
        [Range(0, 1)] public float ShineSize = 0.06f;
        [Range(0, 4)] public float GlowBoost = 1f;

        [Header("Outline (Flat Kit screen pass)")]
        public bool Outline = true;
        public Color OutlineColor = new Color(0.02f, 0.01f, 0.05f, 1f);
        [Range(1, 6)] public int OutlineThickness = 1;
        [Range(0, 1)] public float OutlineDepth = 0.02f;
        [Range(0, 1)] public float OutlineNormals = 0.25f;
        public float OutlineFadeStart = 40f, OutlineFadeEnd = 160f;

        [Header("Fog (Flat Kit screen pass)")]
        public bool Fog = true;
        public Color FogNear = new Color(0.05f, 0.03f, 0.12f, 0f);
        public Color FogMid = new Color(0.16f, 0.05f, 0.26f, 0.45f);
        public Color FogFar = new Color(0.2f, 0.06f, 0.26f, 0.5f);
        public float FogStart = 25f, FogEnd = 420f;
        public Color GroundMist = new Color(0.08f, 0.14f, 0.26f, 0.4f);
        [Range(0, 1)] public float GroundMistAmount = 0.35f;

        [Header("Wiring (filled by the material converter)")]
        public List<Material> Materials = new List<Material>();
        public ScriptableObject OutlineSettings, FogSettings;
        public Material[] Presets;   // Flat Kit's shared presets, for the Look Lab
        [HideInInspector] public List<Material> GlowMats = new List<Material>();   // each sign's own glow, before GlowBoost
        [HideInInspector] public List<Color> GlowBase = new List<Color>();

        static readonly int[] none = { };

        void OnValidate() => Apply();

        public void Apply()
        {
            foreach (var m in Materials) if (m && m.shader && m.shader.name == "FlatKit/Stylized Surface") Tone(m);
            Passes();
        }

        public void Tone(Material m)
        {
            var col = m.GetColor("_BaseColor");
            m.SetColor("_ColorDim", Color.Lerp(col * ShadowDarken, ShadowTint, ShadowTintAmount));
            m.SetFloat("_SelfShadingSize", ShadowSize);
            m.SetFloat("_ShadowEdgeSize", ShadowEdge);
            m.SetFloat("_Flatness", Flatness);
            Key(m, "_CelExtraEnabled", "DR_CEL_EXTRA_ON", SecondBand);
            m.SetColor("_ColorDimExtra", SecondBandColor);
            m.SetFloat("_SelfShadingSizeExtra", SecondBandSize);
            m.SetFloat("_LightContribution", LightContribution);
            m.SetFloat("_UnityShadowPower", ShadowsFromLights);
            Key(m, "_RimEnabled", "DR_RIM_ON", Rim); m.SetFloat("_FlatRimEnabled", Rim ? 1 : 0);
            m.SetColor("_FlatRimColor", RimColor);
            m.SetFloat("_FlatRimSize", RimSize);
            m.SetFloat("_FlatRimLightAlign", RimLightAlign);
            Key(m, "_SpecularEnabled", "DR_SPECULAR_ON", Shine); m.SetFloat("_FlatSpecularEnabled", Shine ? 1 : 0);
            m.SetColor("_FlatSpecularColor", ShineColor);
            m.SetFloat("_FlatSpecularSize", ShineSize);
            if (m.IsKeywordEnabled("_EMISSION"))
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
                Set(OutlineSettings, "fadeRangeStart", OutlineFadeStart);
                Set(OutlineSettings, "fadeRangeEnd", OutlineFadeEnd);
                Changed(OutlineSettings);
            }
            if (FogSettings)
            {
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(FogNear, 0), new GradientColorKey(FogMid, 0.5f), new GradientColorKey(FogFar, 1) },
                          new[] { new GradientAlphaKey(FogNear.a, 0), new GradientAlphaKey(FogMid.a, 0.5f), new GradientAlphaKey(FogFar.a, 1) });
                Set(FogSettings, "distanceGradient", g);
                Set(FogSettings, "near", FogStart);
                Set(FogSettings, "far", FogEnd);
                var h = new Gradient();
                h.SetKeys(new[] { new GradientColorKey(GroundMist, 0), new GradientColorKey(GroundMist, 1) }, new[] { new GradientAlphaKey(GroundMist.a, 0), new GradientAlphaKey(0, 1) });
                Set(FogSettings, "heightGradient", h);
                Set(FogSettings, "heightFogIntensity", GroundMistAmount);
                Changed(FogSettings);
            }
            SoLook.ToonPasses(Outline, Fog);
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
