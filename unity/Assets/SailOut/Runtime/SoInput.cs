using UnityEngine;

namespace SailOut
{
    // One flag for "a UI layer owns the keyboard and mouse": the pause menu, the feedback panel and the console set theirs.
    // Game scripts that read input check SoInput.Blocked and skip their reading while it is true.
    // Apply() turns the flags into the cursor state and Time.timeScale (the menu and the feedback panel pause the game; the console does not).
    public static class SoInput
    {
        public static bool Menu, Feedback, Console;
        public static bool Intro;   // P-2: the pilot walk-out (SoPilotIntro) holds the mech's controls; the cursor and the clock are untouched
        public static bool Lab;   // the Look Lab (K): frees the mouse for its sliders, but the keys still drive the mech
        public static bool Blocked => Menu || Feedback || Console;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Menu = Feedback = Console = HideUi = Lab = Intro = false; TimeScale = 1f; EscFrame = -1; }
        public static bool HideUi;               // the screenshot grab hides SailOut's tool overlays for a frame
        public static float TimeScale = 1f;      // what the game runs at when nothing pauses it (the console's timescale command sets it)
        public static int EscFrame = -1;         // the frame an Esc was already used by a tool layer

        public static bool EscPressed()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame && EscFrame != Time.frameCount;
        }
        public static void UseEsc() { EscFrame = Time.frameCount; }

        public static void Apply()
        {
            Time.timeScale = Menu || Feedback ? 0f : TimeScale;
            if (Blocked || Lab) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }
    }
}
