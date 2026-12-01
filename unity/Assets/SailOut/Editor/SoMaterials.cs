// SailOut: makes the packs render in URP with the Flat Kit look.
// Daelonik's built-in ASE screen and hologram shaders go to SailOut/NeonScreen (same property names);
// Standard and plain Lit materials in the Neon packs go to Flat Kit's Stylized Surface.
// This edits the imported pack materials in place (they are not in git): re-run it after re-importing a pack.
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SailOut.EditorTools
{
    public static class SoMaterials
    {
        static readonly string[] PackRoots = { "Assets/_DLNK", "Assets/Protofactor/Sci Fi/Sci Fi Characters Mega Pack Vol 1/Sci Fi Robots Vol 1" };   // the robots: maintenance droids and Orb drones (2026-12-01)
        const string MechMats = SoSceneBuilder.Root + "/Materials";

        [MenuItem("Metr0niks/SailOut/Convert Pack Materials")]
        public static int ConvertPacks()
        {
            var neon = Shader.Find("SailOut/NeonScreen");
            var toon = Shader.Find("FlatKit/Stylized Surface");
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", PackRoots.Where(AssetDatabase.IsValidFolder).ToArray()))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!m || !m.shader) continue;
                string s = m.shader.name;
                if (s.Contains("WaterSimple"))
                {
                    // Daelonik's ASE water renders black in URP (visual critic 2026-11-30): dark wet URP Lit instead
                    var lit = Shader.Find("Universal Render Pipeline/Lit");
                    m.shader = lit; m.SetColor("_BaseColor", new Color(0.03f, 0.05f, 0.07f)); m.SetFloat("_Smoothness", 0.92f); m.SetFloat("_Metallic", 0.1f);
                    n++;
                }
                else if (s.StartsWith("DLNK Shaders/ASE/SciFi/Hologram") || s.StartsWith("DLNK Shaders/ASE/SciFi/ScreenGlitchy"))
                {
                    bool holo = s.Contains("Hologram");
                    m.shader = neon;
                    Transparent(m, holo);
                    n++;
                }
                else if (s == toon.name && !string.IsNullOrEmpty(m.GetTag(SailOut.SoLook.Tag, false)))
                {
                    Toon(m, m.GetTexture("_BaseMap"), m.GetColor("_BaseColor"));   // re-tone with the current recipe
                }
                else if ((s == "Standard" || s == "Universal Render Pipeline/Lit") && string.IsNullOrEmpty(m.GetTag(SailOut.SoLook.Tag, false)))
                {
                    // Everything goes toon, signs and ad frames too (kr0 2026-11-30: toon did not reach the ads): Stylized Surface
                    // has emission under the same property names as Lit, so a sign keeps its glow.
                    // The original shader is kept on the material, so L can swap the look back in play (SoLook).
                    var tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap") : m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    var lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (s == "Standard") { m.shader = lit; if (tex) m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", col); }
                    m.SetOverrideTag(SailOut.SoLook.Tag, "Universal Render Pipeline/Lit");
                    bool glow = Emissive(m);
                    m.shader = toon;
                    Toon(m, tex, col);
                    if (glow) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
                    n++;
                }
                EditorUtility.SetDirty(m);
            }
            var prof = Profile();
            prof.Materials = AssetDatabase.FindAssets("t:Material", PackRoots.Where(AssetDatabase.IsValidFolder).ToArray())
                .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(m => m && !string.IsNullOrEmpty(m.GetTag(SailOut.SoLook.Tag, false))).ToList();
            prof.Apply();
            EditorUtility.SetDirty(prof);
            AssetDatabase.SaveAssets();
            return n;
        }

        public const string ProfilePath = SoSceneBuilder.Root + "/Rendering/SoToonProfile.asset";   // not Resources: Hardlight builds would pull the packs in

        // The one toon profile (SoToonProfile): every toon material plus Flat Kit's outline and fog settings.
        public static SailOut.SoToonProfile Profile()
        {
            var p = AssetDatabase.LoadAssetAtPath<SailOut.SoToonProfile>(ProfilePath);
            if (!p)
            {
                p = ScriptableObject.CreateInstance<SailOut.SoToonProfile>(); AssetDatabase.CreateAsset(p, ProfilePath);
            }
            p.Presets = AssetDatabase.FindAssets("t:Material", new[] { "Assets/FlatKit/PresetsShared/Materials" })
                .Select(g => AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g))).Where(m => m && m.shader && m.shader.name == "FlatKit/Stylized Surface").ToArray();
            p.OutlineSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoSceneBuilder.Root + "/Rendering/SoToon-Outline.asset");
            p.FogSettings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SoSceneBuilder.Root + "/Rendering/SoToon-Fog.asset");
            return p;
        }

        // A sign or light strip: emission switched on, or an emission map with a colour (the keyword is lost
        // when a material spends time on a shader without it, so the map is the reliable mark).
        static bool Emissive(Material m) =>
            m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.02f &&
            (m.IsKeywordEnabled("_EMISSION") || (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap")));

        // Leaving Play mode puts every swapped material back on toon, so the look in the Editor is always the built one.
        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.EnteredEditMode) { RestoreToon(); var p = AssetDatabase.LoadAssetAtPath<SailOut.SoToonProfile>(ProfilePath); if (p) p.Revert(); } };   // an unsaved Look Lab tune ends with Play mode
        }

        public static int RestoreToon()
        {
            var toon = Shader.Find("FlatKit/Stylized Surface");
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", PackRoots.Where(AssetDatabase.IsValidFolder).ToArray()))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!m || string.IsNullOrEmpty(m.GetTag(SailOut.SoLook.Tag, false)) || m.shader == toon) continue;
                m.shader = toon; n++;
            }
            return n;
        }

        static void Transparent(Material m, bool on)
        {
            m.SetFloat("_SoTransparent", on ? 1 : 0);
            if (on) m.EnableKeyword("_SO_TRANSPARENT"); else m.DisableKeyword("_SO_TRANSPARENT");
            m.SetFloat("_SrcBlend", on ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : 1f);
            m.SetFloat("_DstBlend", on ? (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : 0f);
            m.SetFloat("_ZWrite", on ? 0 : 1);
            m.renderQueue = on ? 3000 : 2000;
            m.SetOverrideTag("RenderType", on ? "Transparent" : "Opaque");
        }

        static void Toon(Material m, Texture tex, Color col)
        {
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", col);
            m.SetFloat("_CelPrimaryMode", 1);            // single cel band
            m.EnableKeyword("_CELPRIMARYMODE_SINGLE");
            // Moody neon toon (kr0 2026-11-30: toon but still moody and cyberpunk), built from Flat Kit's own recipe (its CelWithRim
            // preset): the shadow side pushed to night violet, a second deeper band, a thin cyan rim like a sign behind every edge,
            // a small hard specular for wet metal, and the city's real lights still colouring the bands.
            m.SetColor("_ColorDim", Color.Lerp(col * 0.35f, new Color(0.07f, 0.05f, 0.16f), 0.55f));
            m.SetFloat("_SelfShadingSize", 0.55f);
            m.SetFloat("_ShadowEdgeSize", 0.04f);
            m.SetFloat("_Flatness", 0.75f);
            m.SetFloat("_CelExtraEnabled", 1); m.EnableKeyword("DR_CEL_EXTRA_ON");
            m.SetColor("_ColorDimExtra", new Color(0.03f, 0.02f, 0.08f));
            m.SetFloat("_SelfShadingSizeExtra", 0.8f);
            m.SetFloat("_ShadowEdgeSizeExtra", 0.03f);
            m.SetFloat("_FlatnessExtra", 1f);
            m.SetFloat("_RimEnabled", 1); m.SetFloat("_FlatRimEnabled", 1); m.EnableKeyword("DR_RIM_ON");
            m.SetColor("_FlatRimColor", new Color(0.2f, 0.85f, 1f) * 0.9f);
            m.SetFloat("_FlatRimSize", 0.18f);
            m.SetFloat("_FlatRimEdgeSmoothness", 0.02f);
            m.SetFloat("_FlatRimLightAlign", 0.4f);
            m.SetFloat("_SpecularEnabled", 1); m.SetFloat("_FlatSpecularEnabled", 1); m.EnableKeyword("DR_SPECULAR_ON");
            m.SetColor("_FlatSpecularColor", new Color(1f, 0.55f, 0.85f) * 0.8f);
            m.SetFloat("_FlatSpecularSize", 0.06f);
            m.SetFloat("_FlatSpecularEdgeSmoothness", 0.05f);
            m.SetFloat("_LightContribution", 0.7f);
            m.SetFloat("_UnityShadowMode", 1); m.EnableKeyword("_UNITYSHADOWMODE_MULTIPLY");
            m.SetFloat("_UnityShadowPower", 0.35f);
            m.SetFloat("_Cull", 2);
        }

        // Toon copies of the mech's materials (the pack's own stay as they are for FrameMech).
        public static void ToonMech(GameObject body)
        {
            var toon = Shader.Find("FlatKit/Stylized Surface");
            if (!AssetDatabase.IsValidFolder(MechMats)) AssetDatabase.CreateFolder(SoSceneBuilder.Root, "Materials");
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i]; if (!src) continue;
                    string path = $"{MechMats}/So_{src.name}.mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!m)
                    {
                        m = new Material(toon);
                        Toon(m, src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null, src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);
                        m.SetFloat("_RimEnabled", 1); m.EnableKeyword("DR_RIM_ON");
                        m.SetColor("_FlatRimColor", new Color(1f, 0.31f, 0.6f) * 1.5f);   // pink city light on the hull edge
                        m.SetFloat("_FlatRimSize", 0.35f);
                        AssetDatabase.CreateAsset(m, path);
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
        }
    }
}
