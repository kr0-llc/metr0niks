using Hardlight.Netplay;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The local side of the co-op pause (GDD-D139) as plain decisions HlGame and the feedback modal's pause (HardlightFeedback) act on, so EditMode tests can read them.
    public static class CoopPauseRules
    {
        /// Closing my pause menu asks the room to resume only while the room is Paused (my pause, or my partner's that my pause screen
        /// shows). A menu opened on a running room (a refused pause) or during the countdown sends nothing (exploit EX-5).
        public static bool SendsResume(PauseState room) => room == PauseState.Paused;

        /// Only a pilot still fighting in a live raid can stop the room (EX-6): not after the raid ended, not dead, not extracted.
        public static bool MayPauseRoom(bool ended, bool playing, bool dead) => !ended && playing && !dead;

        public enum FormClose { Resume, CloseLocal, KeepPauseScreen }

        /// The feedback form closed and it had opened my pause: solo resumes; co-op resumes only a pause this pilot made and still holds
        /// (review 7). A partner's pause keeps my pause screen up; a running room or a countdown just closes my menu.
        public static FormClose OnFormClosed(bool net, PauseState room, int pausedBy, int me)
        {
            if (!net) return FormClose.Resume;
            if (room == PauseState.Paused) return pausedBy == me ? FormClose.Resume : FormClose.KeepPauseScreen;
            return FormClose.CloseLocal;
        }

        public struct Edge { public bool OpenMenu, CloseMenu, ClearLatched; }

        /// The room went from last to now. A pause opens my pause screen; the countdown (or a pause that ended straight to running) closes
        /// it; leaving Paused clears latched input, and so does the countdown's end (EX-3: presses made during the countdown never land).
        public static Edge OnRoom(PauseState last, PauseState now, bool menuOpen)
        {
            var e = new Edge();
            if (last == now) return e;
            e.OpenMenu = now == PauseState.Paused && !menuOpen;
            e.ClearLatched = now != PauseState.Paused;
            e.CloseMenu = menuOpen && (now == PauseState.Resuming || (now == PauseState.Running && last == PauseState.Paused));
            return e;
        }
    }

    /// The game freeing the cursor on its own (dev console, raid end, a menu it opens): tells the web bridge first, so the pointer-lock
    /// loss the browser reports is not taken for an Esc (review 2).
    public static class HlCursor
    {
        public static void Free()
        {
            if (Cursor.lockState != CursorLockMode.None) Hardlight.Web.HlWeb.GameReleasedPointer();
            Cursor.lockState = CursorLockMode.None;
        }
    }
}
