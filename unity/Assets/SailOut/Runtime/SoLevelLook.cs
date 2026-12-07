using UnityEngine;

namespace SailOut
{
    /// <summary>
    /// A level that keeps its own night (the Foundry v2: warm smog horizon, sodium, brown haze). While one is loaded the toon profile's time of day
    /// (sun, ambient, gradient sky) leaves the scene's own RenderSettings alone, and the Flat Kit fog pass takes this level's gradient instead of the
    /// profile's. Levels without one (the Undercity) keep the profile's look. Set by the level's builder.
    /// </summary>
    public class SoLevelLook : MonoBehaviour
    {
        public static SoLevelLook Active { get; private set; }
        public Color FogNear = new Color(0.16f, 0.12f, 0.08f, 0f), FogMid = new Color(0.29f, 0.21f, 0.14f, 0.45f), FogFar = new Color(0.33f, 0.24f, 0.15f, 0.6f);
        public float FogStart = 30f, FogEnd = 520f;
        public Color GroundMist = new Color(0.3f, 0.2f, 0.12f, 0.35f);

        void OnEnable() { Active = this; Retime(); }
        void OnDisable() { if (Active == this) { Active = null; Retime(); } }
        static void Retime() { var l = FindAnyObjectByType<SoLook>(); if (l && l.Profile) l.Profile.Retime(); }
    }
}
