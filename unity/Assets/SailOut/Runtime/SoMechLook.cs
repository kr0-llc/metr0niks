using UnityEngine;

namespace SailOut
{
    // Bell-E wears the active look: Flat Kit toon materials in the toon look, the FRAME pack's own URP Lit materials in the lit look.
    // (SoLook swaps only shaders on tagged materials; the mech's toon copies carry different textures and colours, so it swaps whole sets.)
    public class SoMechLook : MonoBehaviour
    {
        [System.Serializable]
        public class Entry { public Renderer R; public Material[] Pack, Toon; }
        public Entry[] Entries;

        void OnEnable() { SoLook.OnLook += Apply; Apply(SoLook.IsToon); }
        void OnDisable() { SoLook.OnLook -= Apply; }

        public void Apply(bool toon)
        {
            if (Entries == null) return;
            foreach (var e in Entries)
            {
                if (e == null || !e.R) continue;
                var set = toon ? e.Toon : e.Pack;
                if (set != null && set.Length > 0 && set[0]) e.R.sharedMaterials = set;
            }
        }
    }
}
