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
        static readonly string[] PackRoots = { "Assets/_DLNK" };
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
                if (!string.IsNullOrEmpty(m.GetTag(SailOut.SoLook.Tag, false)) && Emissive(m))
                {
                    // Turned toon by an earlier run before glow was spotted: back to its own Lit, glowing.
                    m.shader = Shader.Find(m.GetTag(SailOut.SoLook.Tag, false));
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    m.SetOverrideTag(SailOut.SoLook.Tag, "");
                    EditorUtility.SetDirty(m); n++;
                    continue;
                }
                if (s.StartsWith("DLNK Shaders/ASE/SciFi/Hologram") || s.StartsWith("DLNK Shaders/ASE/SciFi/ScreenGlitchy"))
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
                else if ((s == "Standard" || s == "Universal Render Pipeline/Lit") && !Emissive(m) && string.IsNullOrEmpty(m.GetTag(SailOut.SoLook.Tag, false)))
                {
                    // Glowing signs stay on URP Lit (Flat Kit has no emission); everything else goes toon.
                    // The original shader is kept on the material, so L can swap the look back in play (SoLook).
                    var tex = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap") : m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    var lit = Shader.Find("Universal Render Pipeline/Lit");
                    if (s == "Standard") { m.shader = lit; if (tex) m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", col); }
                    m.SetOverrideTag(SailOut.SoLook.Tag, "Universal Render Pipeline/Lit");
                    m.shader = toon;
                    Toon(m, tex, col);
                    n++;
                }
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            return n;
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
            EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.EnteredEditMode) RestoreToon(); };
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
            // Shadow side: the base darkened and pushed toward night violet, so lit faces keep their texture and dark ones read as night.
            m.SetColor("_ColorDim", Color.Lerp(col * 0.4f, new Color(0.09f, 0.06f, 0.18f), 0.45f));
            m.SetFloat("_SelfShadingSize", 0.5f);
            m.SetFloat("_ShadowEdgeSize", 0.05f);
            m.SetFloat("_Flatness", 0.6f);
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
