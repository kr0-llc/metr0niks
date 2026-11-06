using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    public class CfHud : MonoBehaviour
    {
        public CfPilot Pilot;
        public CfLooks Looks;
        public CfInteract Interact;
        bool hide;
        GUIStyle style;

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) hide = !hide;
        }

        void OnGUI()
        {
            if (hide) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            GUI.Label(new Rect(16, 12, 1400, 90),
                $"<b>{Pilot.ChassisName}</b> (Tab)   <b>{Looks.LookName}</b> (1-{Looks.Looks.Length})\n" +
                "WASD move, Shift run, Ctrl crouch, Space jump, click to grab the mouse (Esc frees it)\n" +
                "LMB melee chain, RMB cannon, R twin cannon, Q shoulder battery, E climb ladder or press button (W up, S down, Space hops off), G hops to the next ladder, F1 hides this", style);
            if (Interact != null && Interact.Prompt != null)
            {
                var big = new GUIStyle(style) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0, Screen.height * 0.72f, Screen.width, 40), "<b>" + Interact.Prompt + "</b>", big);
            }
        }
    }
}
