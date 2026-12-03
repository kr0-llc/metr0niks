using UnityEngine;

namespace SailOut
{
    // Player settings, kept in PlayerPrefs ("so.*") and applied to the rig: mouse sensitivity (a multiplier on each camera's own base),
    // invert Y, field of view, volume, VSync. Fullscreen and resolution are the player's own Screen state.
    public static class SoSettings
    {
        public const float MouseMin = 0.3f, MouseMax = 3f, FovMin = 50f, FovMax = 100f;
        public static float Mouse { get => Get("so.mouse", 1f); set { Set("so.mouse", Mathf.Clamp(value, MouseMin, MouseMax)); Apply(); } }
        public static bool InvertY { get => Get("so.invertY", 0f) > 0.5f; set { Set("so.invertY", value ? 1f : 0f); } }
        public static float Fov { get => Get("so.fov", 0f); set { Set("so.fov", Mathf.Clamp(value, FovMin, FovMax)); Apply(); } }   // 0: the camera's own
        public static float Volume { get => Get("so.volume", 1f); set { Set("so.volume", Mathf.Clamp01(value)); Apply(); } }
        public static bool VSync { get => Get("so.vsync", 1f) > 0.5f; set { Set("so.vsync", value ? 1f : 0f); Apply(); } }

        // The sign the cameras multiply the vertical mouse by: 1, or -1 with invert Y.
        public static float YSign => InvertY ? -1f : 1f;

        static float Get(string k, float d) { try { return PlayerPrefs.GetFloat(k, d); } catch { return d; } }
        static void Set(string k, float v) { try { PlayerPrefs.SetFloat(k, v); } catch { } }

        static float baseChase = -1f, baseFree = -1f, baseFov = -1f;

        // Pushes the stored values onto the director's cameras. Safe to call any time.
        public static void Apply(SoDirector d = null)
        {
            d = d ? d : Object.FindFirstObjectByType<SoDirector>();
            AudioListener.volume = Hardlight.Runtime.Feel.AudioGate.Listener(Volume);   // the Metr0niks mute (Sandbox) holds here too
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            if (!d) return;
            if (d.Chase) { if (baseChase < 0) baseChase = d.Chase.Sensitivity; d.Chase.Sensitivity = baseChase * Mouse; }
            if (d.Free) { if (baseFree < 0) baseFree = d.Free.Sensitivity; d.Free.Sensitivity = baseFree * Mouse; }
            var cam = d.Chase ? d.Chase.GetComponent<Camera>() : Camera.main;
            if (cam)
            {
                if (baseFov < 0) baseFov = cam.fieldOfView;
                if (Fov > 0f) cam.fieldOfView = Fov;
            }
        }
        public static float FovNow() { var c = Camera.main; return c ? c.fieldOfView : 60f; }
    }
}
