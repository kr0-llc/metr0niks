using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// The Flat Kit look (kr0 2026-12-02): while LookProfile.Shader is FlatKit, opaque world and actor renderers draw with copies of the
    /// Flat Kit asset's "FlatKit/Stylized Surface" (Dustyroom, Assets/FlatKit, gitignored). No compile-time reference: the shader is found by
    /// name, and when the pack is missing from the project or the build, Available is false and the look falls back to soft cel.
    /// View only. Originals are kept and put back when another look is picked. Emissive, transparent, neon, particles and UI stay as they are.
    public sealed class HlFlatKitSwap : MonoBehaviour
    {
        public const string ShaderName = "FlatKit/Stylized Surface";
        static Shader shader; static bool looked;
        /// The pack's shader is in this project or build.
        public static bool Available { get { if (!looked) { shader = Shader.Find(ShaderName); looked = shader != null; if (!looked) return false; } return shader != null; } }

        static readonly Color Violet = new Color(0.09f, 0.06f, 0.18f), Cyan = new Color(0.3f, 0.9f, 1f);
        const float ScanSeconds = 0.5f;

        readonly Dictionary<Renderer, Material[]> originals = new Dictionary<Renderer, Material[]>();
        readonly Dictionary<(Material, bool), Material> copies = new Dictionary<(Material, bool), Material>();
        readonly HashSet<Renderer> seen = new HashSet<Renderer>();
        readonly List<Renderer> dead = new List<Renderer>();
        float next;
        bool on;

        void OnEnable() { LookProfile.Changed -= OnLook; LookProfile.Changed += OnLook; Sync(true); }
        void OnDisable() { LookProfile.Changed -= OnLook; Restore(); on = false; HlFlatKitOutline.Sync(false); }
        void OnLook() => Sync(true);

        void Update()
        {
            if (!on || Time.unscaledTime < next) return;
            next = Time.unscaledTime + ScanSeconds;
            HlFlatKitOutline.Sync(true);   // the renderer can be rebuilt (quality or asset change): put the feature back
            Scan();
        }

        /// Re-runs the swap now (after a dressing or map build).
        public void Refresh() => Sync(true);

        void Sync(bool force)
        {
            bool want = LookProfile.Shader == ShaderLook.FlatKit && Available;
            if (!want) { if (on || originals.Count > 0) Restore(); on = false; HlFlatKitOutline.Sync(false); return; }
            if (on && !force) return;
            Restore(); on = true; next = 0f;
            HlFlatKitOutline.Apply(HlFlatKitOutline.Preset(LookProfile.Style)); HlFlatKitOutline.Sync(true);
            Scan();
        }

        void Scan()
        {
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                if (r == null || !seen.Add(r)) continue;
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                bool actor = r.gameObject.layer == 8 || r.gameObject.layer == 9 || (r.renderingLayerMask & 0x300u) != 0;
                var mats = r.sharedMaterials; Material[] orig = null;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (!Swappable(src, actor)) continue;
                    if (!copies.TryGetValue((src, actor), out var t)) { t = Make(src, actor, LookProfile.Style); copies[(src, actor)] = t; }
                    if (orig == null) orig = (Material[])mats.Clone();
                    mats[i] = t;
                }
                if (orig != null) { originals[r] = orig; r.sharedMaterials = mats; }
            }
            dead.Clear(); foreach (var kv in originals) if (kv.Key == null) dead.Add(kv.Key);
            foreach (var d in dead) originals.Remove(d);
        }

        void Restore()
        {
            foreach (var kv in originals) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value;
            originals.Clear(); seen.Clear();
            foreach (var c in copies.Values) if (c != null) Destroy(c);
            copies.Clear();
        }

        static bool Swappable(Material m, bool actor)
        {
            if (m == null || m.shader == null || m.renderQueue >= 2450) return false;
            var s = m.shader.name;
            if (s != "Hardlight/InkLit" && s != "Universal Render Pipeline/Lit" && s != "Universal Render Pipeline/Simple Lit") return false;
            // World InkLit stays on HlInkLit (soft cel does the lighting itself): its shader draws the facade windows, panels and grime on plain walls whatever the _FacadeKind (kind 0 is the old cell grid), so a swap blanked them
            if (s == "Hardlight/InkLit" && (!actor || Procedural(m))) return false;   // our albedo work (facades, kit palette and panels, vertex colour, ground paint) stays on HlInkLit, which does the soft cel lighting itself
            if (m.IsKeywordEnabled("_EMISSION")) return false;
            if (m.HasProperty("_EmissionFromVertex") && m.GetFloat("_EmissionFromVertex") > 0.5f) return false;
            return true;
        }

        /// An InkLit material whose colour is made in the shader (a plain Flat Kit material only has _BaseColor and _BaseMap).
        static bool Procedural(Material m)
        {
            bool F(string p) => m.HasProperty(p) && m.GetFloat(p) > 0.001f;
            if (F("_UseVertexColor") || F("_FacadeKind") || F("_KitPalette") || F("_KitGrime") || F("_KitStreaks") || F("_KitPanels")) return true;
            return m.HasProperty("_GroundParams") && m.GetVector("_GroundParams").x > 0.5f;
        }

        static void Kw(Material t, string prop, float v, string kw) { t.SetFloat(prop, v); if (kw != null) t.EnableKeyword(kw); }

        static Material Make(Material src, bool actor, FlatKitStyle style)
        {
            var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
            var col = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
            var t = new Material(shader) { name = src.name + " (flatkit)" };
            if (tex != null) t.SetTexture("_BaseMap", tex);
            t.SetColor("_BaseColor", col);
            t.SetFloat("_LightFalloffSize", 1f);   // soft point and spot light edges (no white discs at night)
            if (src.HasProperty("_UseVertexColor") && src.GetFloat("_UseVertexColor") > 0.5f) Kw(t, "_VertexColorsEnabled", 1, "DR_VERTEX_COLORS_ON");
            Kw(t, "_CelPrimaryMode", 1, "_CELPRIMARYMODE_SINGLE");
            if (!actor)
            {
                // world: one soft band, no rim, multiplied cast shadows, no per-material outline (the screen-space outline draws the lines); the style adds its recipe
                t.SetColor("_ColorDim", Color.Lerp(col * 0.65f, Violet, 0.25f));
                t.SetFloat("_SelfShadingSize", 0.45f); t.SetFloat("_ShadowEdgeSize", style == FlatKitStyle.CleanInk ? 0.08f : 0.25f); t.SetFloat("_Flatness", 0.4f);
                Kw(t, "_UnityShadowMode", 1, "_UNITYSHADOWMODE_MULTIPLY"); t.SetFloat("_UnityShadowPower", 0.45f); t.SetFloat("_UnityShadowSharpness", style == FlatKitStyle.CleanInk ? 6f : 1f);
                switch (style)
                {
                    case FlatKitStyle.Bold:   // height gradient: bases a darker violet, tops the lit colour, so buildings read as solid masses
                        Kw(t, "_GradientEnabled", 1, "DR_GRADIENT_ON"); Kw(t, "_GradientSpace", 0, "_GRADIENTSPACE_WORLD");
                        t.SetColor("_ColorGradient", Color.Lerp(col * 0.6f, Violet, 0.15f));
                        t.SetFloat("_GradientCenterY", 6f); t.SetFloat("_GradientSize", 26f); t.SetFloat("_GradientAngle", 0f);
                        t.SetFloat("_SelfShadingSize", 0.5f); t.SetFloat("_ShadowEdgeSize", 0.2f);
                        break;
                    case FlatKitStyle.TwoBand:   // Extra Cel layer: a second, deeper band, plus a small warm glint
                        t.SetColor("_ColorDim", Color.Lerp(col * 0.78f, Violet, 0.12f)); t.SetFloat("_ShadowEdgeSize", 0.12f);
                        Kw(t, "_CelExtraEnabled", 1, "DR_CEL_EXTRA_ON"); t.SetColor("_ColorDimExtra", Color.Lerp(col * 0.38f, Violet, 0.45f));
                        t.SetFloat("_SelfShadingSizeExtra", 0.62f); t.SetFloat("_ShadowEdgeSizeExtra", 0.08f); t.SetFloat("_FlatnessExtra", 0.6f);
                        Kw(t, "_SpecularEnabled", 1, "DR_SPECULAR_ON"); t.SetColor("_FlatSpecularColor", new Color(1f, 0.78f, 0.45f) * 0.55f); t.SetFloat("_FlatSpecularSize", 0.06f); t.SetFloat("_FlatSpecularEdgeSmoothness", 0.1f);
                        break;
                    case FlatKitStyle.Comic:   // one hard band, a cool blue shadow
                        t.SetColor("_ColorDim", Color.Lerp(col * 0.55f, new Color(0.1f, 0.16f, 0.45f), 0.5f));
                        t.SetFloat("_SelfShadingSize", 0.5f); t.SetFloat("_ShadowEdgeSize", 0f); t.SetFloat("_Flatness", 1f);
                        break;
                }
            }
            else
            {
                // mechs and enemies: a hard band, a cyan rim and Flat Kit's own thin dark outline
                t.SetColor("_ColorDim", Color.Lerp(col * 0.4f, Violet, 0.5f));
                t.SetFloat("_SelfShadingSize", 0.55f); t.SetFloat("_ShadowEdgeSize", 0f); t.SetFloat("_Flatness", 1f);
                Kw(t, "_RimEnabled", 1, "DR_RIM_ON"); t.SetColor("_FlatRimColor", Cyan * 0.9f); t.SetFloat("_FlatRimSize", 0.35f); t.SetFloat("_FlatRimEdgeSmoothness", 0.05f); t.SetFloat("_FlatRimLightAlign", 0f);
                Kw(t, "_OutlineEnabled", 1, "DR_OUTLINE_ON"); t.SetFloat("_OutlineWidth", 2f); t.SetColor("_OutlineColor", new Color(0.04f, 0.03f, 0.07f)); t.SetFloat("_OutlineScale", 1f);
                Kw(t, "_UnityShadowMode", 1, "_UNITYSHADOWMODE_MULTIPLY"); t.SetFloat("_UnityShadowPower", 0.45f);
            }
            return t;
        }
    }
}
