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
                if (s.StartsWith("DLNK Shaders/ASE/SciFi/Hologram") || s.StartsWith("DLNK Shaders/ASE/SciFi/ScreenGlitchy"))
                {
                    bool holo = s.Contains("Hologram");
                    m.shader = neon;
                    Transparent(m, holo);
                    n++;
                }
                else if (s == "Standard" || s == "Universal Render Pipeline/Lit")
                {
                    var tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap")) tex = m.GetTexture("_BaseMap");
                    var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                    var emis = m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                    m.shader = toon;
                    Toon(m, tex, col);
                    if (emis.maxColorComponent > 0.01f) { m.SetColor("_FlatRimColor", emis); }
                    n++;
                }
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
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
            m.SetColor("_ColorDim", Color.Lerp(col, new Color(0.18f, 0.12f, 0.35f), 0.55f));
            m.SetFloat("_SelfShadingSize", 0.45f);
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
