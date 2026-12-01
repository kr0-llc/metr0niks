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

        public struct Edge { public bool OpenMenu, CloseMenu, CloseLater, ClearLatched; }

        /// The room went from last to now. A pause opens my pause screen; the countdown (or a pause that ended straight to running) closes
        /// it; leaving Paused clears latched input, and so does the countdown's end (EX-3: presses made during the countdown never land).
        /// While Settings or the feedback card holds the keys (keysTaken) the close waits (CloseLater): my mech stays muted and the cursor
        /// free while I type, so a partner's resume never drives my mech with the note's keys.
        public static Edge OnRoom(PauseState last, PauseState now, bool menuOpen, bool keysTaken = false)
        {
            var e = new Edge();
            if (last == now) return e;
            e.OpenMenu = now == PauseState.Paused && !menuOpen;
            e.ClearLatched = now != PauseState.Paused;
            bool close = menuOpen && (now == PauseState.Resuming || (now == PauseState.Running && last == PauseState.Paused));
            e.CloseMenu = close && !keysTaken;
            e.CloseLater = close && keysTaken;
            return e;
        }

        /// A close the room asked for while the feedback card was up happens once the card lets the keys go, if my menu is still open and
        /// the room has not paused again.
        public static bool CloseAfterCard(bool deferred, bool keysTaken, bool menuOpen, PauseState room) =>
            deferred && !keysTaken && menuOpen && room != PauseState.Paused;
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
