using UnityEngine.InputSystem;

namespace Metr0niks.Feedback
{
    // The hotkeys' guards (GDD-D139, kr0 2026-12-01). F2 on any keyboard opens the modal on every screen: only a scene's Blocked hook (a dev
    // console that takes every key) holds it back; a focused text field never does (F2 types nothing). A typed ? opens it unless the player is
    // typing (a uGUI InputField or the scene's own field has focus), the scene is blocked, or the modal is already open.
    public static class FeedbackHotkey
    {
        public static bool Wants(char ch, bool textFieldFocused, bool blocked, bool open) => ch == '?' && !textFieldFocused && !blocked && !open;
        public static bool WantsF2(bool f2Pressed, bool blocked) => f2Pressed && !blocked;

        /// An open that never reached the modal (its coroutine was stopped) for longer than StuckAfter seconds: F2 lets go of it.
        public static bool Stuck(bool opening, bool capturing, bool open, bool watching, float since) => opening && !capturing && !open && !watching && since > StuckAfter;
        public const float StuckAfter = 3f;

        /// F2 on any keyboard this frame (a second keyboard device, such as a gaming keyboard's macro pad, can be Keyboard.current).
        public static bool AnyF2()
        {
            var cur = Keyboard.current;
            if (cur != null && cur.f2Key.wasPressedThisFrame) return true;
            var all = InputSystem.devices;
            for (int i = 0; i < all.Count; i++) if (all[i] is Keyboard kb && kb != cur && kb.f2Key.wasPressedThisFrame) return true;
            return false;
        }

        /// A uGUI InputField holds the keyboard, or the scene's TextFocus hook says one of its own fields does.
        public static bool TextFieldFocused()
        {
            if (FeedbackSource.HasTextFocus) return true;
            var es = UnityEngine.EventSystems.EventSystem.current;
            var go = es != null ? es.currentSelectedGameObject : null;
            if (go == null) return false;
            var f = go.GetComponent<UnityEngine.UI.InputField>();
            return f != null && f.isFocused;
        }
    }
}
