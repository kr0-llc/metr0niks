using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    public class CfHud : MonoBehaviour
    {
        public CfPilot Pilot;
        public CfLooks Looks;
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
            GUI.Label(new Rect(16, 12, 900, 90),
                $"<b>{Pilot.ChassisName}</b> (Tab)   <b>{Looks.LookName}</b> (1-{Looks.Looks.Length})\n" +
                "WASD move, Shift run, Ctrl crouch, Space jump, click to grab the mouse (Esc frees it)\n" +
                "LMB melee chain, RMB cannon, Q shoulder battery, wheel zoom, F1 hides this", style);
        }
    }
}
