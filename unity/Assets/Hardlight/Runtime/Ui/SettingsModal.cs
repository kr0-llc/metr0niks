using UnityEngine;

namespace Hardlight.Runtime.Ui
{
    // The in-raid Settings drawer (still IMGUI until the Settings B slice, ASSET-060) as a modal: centred over a dimmed screen, with the raid
    // HUD hidden while it is open, so it never draws over the armour, heat and heavy bars (UI review 2026-11-13, 23-pause-settings.jpg).
    public static class SettingsModal
    {
        public const float W = 380f, H = 440f;   // GUI units, before HlGame's Screen.height / 900 scale
        public static readonly Color Dim = new Color(0.04f, 0.03f, 0.1f, 0.7f);
        /// Co-op: the sim keeps running under the drawer, so the dim is light enough to see the raid through (round 2, must-fix 1).
        public static readonly Color DimCoop = new Color(0.04f, 0.03f, 0.1f, 0.3f);
        public static Color DimFor(bool netLive) => netLive ? DimCoop : Dim;

        /// The drawer's rect in the scaled GUI space (top-left origin), centred on the screen.
        public static Rect Area(float screenW, float screenH, float scale)
        {
            scale = Mathf.Max(1e-3f, scale);
            return new Rect((screenW / scale - W) * 0.5f, (screenH / scale - H) * 0.5f, W, H);
        }

        /// The raid HUD hides while the drawer is open in a paused solo raid. Never in co-op: the raid keeps running and the pilot can still be
        /// shot, so the vitals stay up (the drawer is centred, off them).
        public static bool HideHud(bool inRaid, bool paused, bool settingsOpen, bool ended, bool netLive) => inRaid && paused && settingsOpen && !ended && !netLive;
    }
}
