using UnityEngine;

namespace Hardlight.Runtime.Dressing
{
    /// The look of Netsight vision (kr0 2026-12-03, the "Wire" mock): the whole world as a navy wireframe, with every kind of thing in its own colour.
    ///
    /// HOW TO HOOK (the vision thread):
    ///  - Call `HlNetsightVision.Set(true)` when the vision skill turns on and `Set(false)` when it ends (or when bandwidth runs out). Optional second argument:
    ///    fade seconds (default 0.25, unscaled time). It is idempotent: calling it every frame with the same value is fine and does nothing.
    ///  - Read `HlNetsightVision.On` for the wanted state (true from the moment Set(true) ran) and `Active` for "the swap is done" (true between the two glitch wipes).
    ///  - The look works under every ShaderLook (Flat, Soft cel, Flat Kit): it swaps materials at run time, remembers whatever was there, and gives exactly that back on Set(false).
    ///    New actors and rebuilt dressing are picked up by a cheap scan every 0.5 s (and at once after a LookProfile change), so the caller never re-applies.
    ///  - Colours: `HlNetsightVision.Palette` (NsPalette). Assign `NsPalette.Default` or `NsPalette.ColourBlind` (or your own) at any time, also while on; the
    ///    materials repaint at the next scan. Categories also differ by pattern (mechs solid, mobs dashed and flickering, cameras dashed with a hatched scan fan, hazards hatched, pods and vaults pulsing),
    ///    so the colour is never the only cue.
    ///  - State mobs and cameras keep their own red State look, and the Netsight marks (NetMark) are never swapped (kr0 reports 3450d579, 9dabf98f).
    ///  - Categories are found from the views that make them (names of the view roots, the actor render layers, the PodBeacon shader), see HlNetsightVisionDriver.Classify.
    ///  - Cost: one extra full-screen pass (a blit plus 4 depth taps and 4 normal taps) and one cheap shader per surface (no textures, no lights, derivatives only); the rest is
    ///    a renderer scan every 0.5 s (about what HlFlatKitSwap does). Off: nothing runs, the driver object is gone. It never touches input, the sim or HlRunner.
    public static class HlNetsightVision
    {
        /// The wanted state: true from Set(true), false from Set(false).
        public static bool On { get; private set; }
        /// The materials are swapped (the screen has finished the in-wipe and has not started the out-wipe).
        public static bool Active => driver != null && driver.Applied;
        /// Bumped when Palette changes, so the driver can repaint.
        public static int PaletteVersion { get; private set; }

        static NsPalette palette = NsPalette.Default;
        public static NsPalette Palette { get => palette; set { palette = value; PaletteVersion++; } }

        internal static HlNetsightVisionDriver driver;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { On = false; driver = null; palette = NsPalette.Default; PaletteVersion = 0; }

        /// Turns the vision look on or off, easing over `fade` seconds (unscaled time; 0 = at once). Idempotent.
        public static void Set(bool on, float fade = 0.25f)
        {
            On = on;
            if (!Application.isPlaying) return;   // edit mode tests only see the flag
            if (driver == null)
            {
                if (!on) return;
                var go = new GameObject("netsight vision") { hideFlags = HideFlags.DontSave };
                Object.DontDestroyOnLoad(go);
                driver = go.AddComponent<HlNetsightVisionDriver>();
            }
            driver.Want(on, fade);
        }
    }

    /// The colours of the vision look. Value type: copy, change, assign back to HlNetsightVision.Palette.
    public struct NsPalette
    {
        public Color WorldLine, WorldFill, Mech, Mob, Camera, CameraPath, Vault, Hazard, Pod;

        /// Navy world with cyan lines; mechs solid teal, mobs magenta, camera bodies yellow with their scan path a hatched orange fan, vaults lime-green, hazards red hatched, pods white.
        /// Lit windows are a dim tan in the shader, so amber and orange belong to the cameras alone.
        public static NsPalette Default => new NsPalette
        {
            WorldLine = new Color(0.27f, 0.88f, 1f), WorldFill = new Color(0.015f, 0.03f, 0.075f),
            Mech = new Color(0.1f, 1f, 0.7f), Mob = new Color(0.95f, 0.15f, 0.95f), Camera = new Color(1f, 0.85f, 0.08f), CameraPath = new Color(1f, 0.45f, 0.02f),
            Vault = new Color(0.45f, 1f, 0.12f), Hazard = new Color(1f, 0.06f, 0.12f), Pod = new Color(1f, 1f, 1f),
        };

        /// Okabe-Ito based: blue world, white mechs, vermillion mobs, yellow cameras, bluish-green vaults, orange hazards, reddish-purple pods.
        public static NsPalette ColourBlind => new NsPalette
        {
            WorldLine = new Color(0.35f, 0.7f, 0.95f), WorldFill = new Color(0.015f, 0.03f, 0.075f),
            Mech = new Color(1f, 1f, 1f), Mob = new Color(0.9f, 0.3f, 0f), Camera = new Color(0.95f, 0.9f, 0.25f), CameraPath = new Color(1f, 0.75f, 0.4f),
            Vault = new Color(0.1f, 0.8f, 0.6f), Hazard = new Color(0.9f, 0.6f, 0f), Pod = new Color(0.9f, 0.5f, 0.75f),
        };
    }
}
