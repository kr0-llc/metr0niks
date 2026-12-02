namespace Metr0niks.Sandbox
{
    /// Which Sandbox keys may act: not while a Sandbox text field has focus and not while the shared feedback card owns the keyboard
    /// (HlGame and the Showroom gate the same way). One predicate for every Sandbox key, the free camera and LabPossess's P.
    public static class SandboxGate
    {
        public static bool KeysLive(bool textFocused, bool feedbackOwnsKeys) => !textFocused && !feedbackOwnsKeys;
    }

    /// The Sandbox's run-state hand-offs as one plain class, so they test without a scene: Watch (the AI plays, the chase camera follows), the F4 freeze
    /// (camera free), the manual free camera, and the Esc pause (a world freeze with the PAUSED card, the camera stays on the mech).
    public sealed class SandboxMode
    {
        public bool Watching, Frozen, FreeManual, EscPaused;

        /// The camera is free (WASD) while frozen or when asked; Watch and the Esc pause keep the chase camera.
        public bool WantFree => Frozen || FreeManual;
        /// The sim stands still: the F4 freeze or the Esc pause.
        public bool WantPaused => Frozen || EscPaused;

        public void Reset() { Watching = false; Frozen = false; FreeManual = false; EscPaused = false; }

        /// F9 is the game's own autopilot toggle. A Watch whose autopilot got switched off (F9) is over: the mech is the player's again, camera and all.
        /// Returns true when it ended Watch. Outside Watch F9 stays the game's.
        public bool Reconcile(bool autopilot)
        {
            if (!Watching || autopilot) return false;
            Watching = false; return true;
        }

        /// F10: starts Watch or hands the mech back. Returns the autopilot the runner should hold.
        public bool ToggleWatch() { Watching = !Watching; return Watching; }

        public bool ToggleEsc() { EscPaused = !EscPaused; return EscPaused; }
    }
}
