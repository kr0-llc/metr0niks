namespace Hardlight.Runtime
{
    // Photo mode (fix round W, item c; dev only, view only): `photo on` turns the HUD off and sets On, and every world guide reads it and stays
    // hidden while it holds: the Strike beacons, ghosts, site outlines, plant zones, charge and pickup column (StrikeView), the Convoy route,
    // stop rings, beams and pips (ConvoyView), the torso reticle and its pink tether (HlFeelHud, hidden with its canvas by the console), the
    // extract column (DistrictView.Extract) and the BuildStamp. Each view keeps its own state under it, so `photo off` shows exactly what was
    // there before. `hud off` stays HUD only. Nothing here touches a rule or the wire.
    public static class HlPhoto
    {
        /// True while photo mode hides the world guides.
        public static bool On;

        /// Raised by Clear when photo mode was on (the dev console puts the HUD back).
        public static event System.Action Cleared;

        /// Sets the mode; true when it changed.
        public static bool Set(bool on) { if (On == on) return false; On = on; return true; }

        /// Leaves photo mode when a raid (re)starts: the new raid never begins with its guides and HUD hidden. True when it was on.
        public static bool Clear() { if (!On) return false; On = false; Cleared?.Invoke(); return true; }

        // Domain and scene reload are off in the Editor: photo mode never outlives a play session.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetOnLoad() => On = false;
    }
}
