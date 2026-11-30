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
        public bool Toon = false;   // kr0 2026-11-30: the packs' own look by default; L shows Flat Kit toon
        readonly Dictionary<Material, Shader> toonShader = new Dictionary<Material, Shader>();

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.lKey.wasPressedThisFrame) Set(!Toon);
        }

        public void Set(bool toon)
        {
            Toon = toon;
            Features(toon);
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (!sc.isLoaded) continue;
                foreach (var root in sc.GetRootGameObjects())
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in r.sharedMaterials) Swap(m, toon);
            }
        }

        void Swap(Material m, bool toon)
        {
            if (!m) return;
            string orig = m.GetTag(Tag, false);
            if (string.IsNullOrEmpty(orig)) return;
            if (!toonShader.ContainsKey(m)) toonShader[m] = m.shader.name.StartsWith("FlatKit") ? m.shader : Shader.Find("FlatKit/Stylized Surface");
            var want = toon ? toonShader[m] : Shader.Find(orig);
            if (want && m.shader != want) m.shader = want;
        }

        // Flat Kit's screen passes (ink outline, neon gradient fog) sit on SailOut's renderer and run only in the toon look.
        // Found by type name, so SailOut needs no reference to Flat Kit's assembly (the pack is not in git).
        static void Features(bool on)
        {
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
                        so.GetType().GetMethod("SetActive")?.Invoke(so, new object[] { on });
            }
        }

        void Start() { Set(Toon); }
        void OnDisable() { bool keep = Toon; if (!Toon) Set(true); Toon = keep; Features(false); }   // the field keeps the scene's choice   // the assets stay toon in the Editor (the builder's state)
    }
}
