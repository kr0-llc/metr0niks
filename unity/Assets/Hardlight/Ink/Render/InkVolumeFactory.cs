using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.InkKit
{
    /// Builds the ink post stack and InkLit materials. The saved InkVolume.asset and Materials/*.mat are made from
    /// these same functions (the editor menu that rebuilt assets from them is retired), so code and assets can't drift apart.
    public static class InkVolumeFactory
    {
        /// Bloom only above 1.1 (so only HDR neon emissives glow), a soft indigo vignette, and paper-tinted grading.
        /// No tonemapping: flat washes should keep their painted colours.
        public static VolumeProfile CreateProfile()
        {
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            p.name = "InkVolume";
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.55f);
            var vig = p.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(new Color(0.09f, 0.07f, 0.18f));
            var grade = p.Add<ColorAdjustments>(true);
            grade.contrast.Override(12f);
            grade.saturation.Override(10f);
            grade.colorFilter.Override(new Color(1f, 0.97f, 0.93f));
            var split = p.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.42f, 0.4f, 0.62f));
            split.highlights.Override(new Color(0.58f, 0.54f, 0.5f));
            split.balance.Override(-15f);
            var tone = p.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.None);
            return p;
        }

        static readonly Dictionary<(Color, Color, Color), Material> cache = new Dictionary<(Color, Color, Color), Material>();

        /// One InkLit material per colour set, cached. emission is HDR (values above 1 bloom); net is the Netsight fill.
        public static Material Lit(Color baseColor, Color emission = default, Color net = default)
        {
            var key = (baseColor, emission, net);
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Hardlight/Kit/InkLit")) { name = "InkLit " + ColorUtility.ToHtmlStringRGB(baseColor) };
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_EmissionColor", emission);
            m.SetColor("_NetColor", net);
            m.enableInstancing = true;
            cache[key] = m;
            return m;
        }

        /// An InkBlob material for particles (mode 0) or tracer strokes (mode 1).
        public static Material Blob(Color tint, float mode = 0f, float rim = 0.18f)
        {
            var m = new Material(Shader.Find("Hardlight/Kit/InkBlob")) { name = "InkBlob" };
            m.SetColor("_Tint", tint);
            m.SetFloat("_Mode", mode);
            m.SetFloat("_Rim", rim);
            return m;
        }
    }
}
