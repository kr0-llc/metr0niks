using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Diag
{
    // Settings > Display (Mac performance plan, kr0 2026-11-15): VSync and render scale. View-side, in PlayerPrefs like hl.camera and hl.tips.
    // hl.vsync = 1 or 0 (default 1: vSyncCount 1; 0 = uncapped, as builds were before); hl.renderScale = 1, 0.75 or 0.5 (default DefaultScaleFor), written
    // to the active URP asset's renderScale. In the Editor the asset's own value is put back on exit, so the asset file never dirties.
    // -hlpreflight forces VSync off (ForceVSyncOff), so preflight frame times stay comparable with the pinned budgets.
    public static class DisplaySettings
    {
        public const string VSyncKey = "hl.vsync", ScaleKey = "hl.renderScale", DistKey = "hl.renderDist";
        public static readonly float[] Scales = { 1f, 0.75f, 0.5f };
        public static readonly string[] ScaleNames = { "100%", "75%", "50%" };
        public static readonly float[] Distances = { 420f, 260f, 175f };
        public static readonly string[] DistanceNames = { "100%", "75%", "50%" };

        /// Set by the preflight probe before the first Apply: VSync stays off whatever the setting says.
        public static bool ForceVSyncOff;

        static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
        static float DefaultScale => DefaultScaleFor(Web, Screen.height);

        /// The render scale a player gets before they pick one (the saved setting always wins). Desktop: 1. Web (slice5-webperf, report
        /// 99c53e7c: an M3 Pro laptop ran an Undercity night raid at 16 fps and kr0 found 50% much better): 0.5 on a high-DPI canvas
        /// (screenHeight over 1200 device pixels: a retina laptop's browser window), else 0.75.
        public static float DefaultScaleFor(bool web, int screenHeight) => !web ? 1f : screenHeight > 1200 ? 0.5f : 0.75f;

        /// The render distance before the player picks one: 100% on desktop, 75% (260 m) on the web, where every draw call is dear.
        public static float DefaultDistanceFor(bool web) => web ? Distances[1] : Distances[0];

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(VSyncKey, 1) == 1;
            set { PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0); PlayerPrefs.Save(); Apply(); }
        }

        public static float RenderScale
        {
            get => Snap(PlayerPrefs.GetFloat(ScaleKey, DefaultScale));
            set { PlayerPrefs.SetFloat(ScaleKey, Snap(value)); PlayerPrefs.Save(); Apply(); }
        }

        public static float RenderDistance
        {
            get => SnapDistance(PlayerPrefs.GetFloat(DistKey, DefaultDistanceFor(Web)));
            set { PlayerPrefs.SetFloat(DistKey, SnapDistance(value)); PlayerPrefs.Save(); Apply(); }
        }

        /// The nearest of 1, 0.75 and 0.5 (anything odd in the prefs lands on a real step).
        public static float Snap(float v)
        {
            int best = 0;
            for (int i = 1; i < Scales.Length; i++) if (Mathf.Abs(v - Scales[i]) < Mathf.Abs(v - Scales[best])) best = i;
            return Scales[best];
        }

        public static int ScaleIndex(float v) { v = Snap(v); for (int i = 0; i < Scales.Length; i++) if (Scales[i] == v) return i; return 0; }

        /// The nearest distance preset in Distances (420, 260, 175 m).
        public static float SnapDistance(float v)
        {
            int best = 0;
            for (int i = 1; i < Distances.Length; i++) if (Mathf.Abs(v - Distances[i]) < Mathf.Abs(v - Distances[best])) best = i;
            return Distances[best];
        }

        public static int DistanceIndex(float v) { v = SnapDistance(v); for (int i = 0; i < Distances.Length; i++) if (Distances[i] == v) return i; return 0; }

        /// The vSyncCount a setting gives (the preflight's force wins).
        public static int VSyncCount(bool on, bool forceOff) => on && !forceOff ? 1 : 0;

        static bool hooked; static float editorScale = -1f; static UniversalRenderPipelineAsset touched;

        /// Puts the saved settings on the screen. Only in play: an EditMode test never writes the URP asset.
        public static void Apply()
        {
            if (!Application.isPlaying) return;
            QualitySettings.vSyncCount = VSyncCount(VSync, ForceVSyncOff);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            if (touched != urp) { if (touched != null && editorScale >= 0f) touched.renderScale = editorScale; touched = urp; editorScale = urp.renderScale; }
            urp.renderScale = RenderScale;
            if (!hooked) { hooked = true; Application.quitting += Restore; }
        }

        /// In the Editor, the URP asset gets its own render scale back when play stops (a player build never saves the asset).
        static void Restore()
        {
#if UNITY_EDITOR
            if (touched != null && editorScale >= 0f) touched.renderScale = editorScale;
#endif
            touched = null; editorScale = -1f; hooked = false; Application.quitting -= Restore;
        }

        /// For tests: back to the defaults.
        public static void ResetAll() { PlayerPrefs.DeleteKey(VSyncKey); PlayerPrefs.DeleteKey(ScaleKey); PlayerPrefs.DeleteKey(DistKey); }
    }

    // Settings > Diagnostics: the monitor overlay and the opt-in performance log, both off until the player turns them on.
    public static class DiagSettings
    {
        public const string OverlayKey = "hl.diag.overlay", LogKey = "hl.diag.log";
        public const string LogConsent = "Keep a performance log on this computer: frame times, settings and errors. Nothing is sent anywhere; you choose whether to share it.";

        public static bool Overlay
        {
            get => PlayerPrefs.GetInt(OverlayKey, 0) == 1;
            set { PlayerPrefs.SetInt(OverlayKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Log
        {
            get => PlayerPrefs.GetInt(LogKey, 0) == 1;
            set { PlayerPrefs.SetInt(LogKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static void ResetAll() { PlayerPrefs.DeleteKey(OverlayKey); PlayerPrefs.DeleteKey(LogKey); }
    }
}
