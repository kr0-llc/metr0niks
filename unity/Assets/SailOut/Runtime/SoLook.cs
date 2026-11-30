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

        void Start() { Set(Toon); }
        void OnDisable() { if (!Toon) Set(true); }   // the assets stay toon in the Editor (the builder's state)
    }
}
