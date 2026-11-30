using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Switches between piloting the mech and the free cam (T), hides the controls (H), frees the mouse (Esc).
    public class SoDirector : MonoBehaviour
    {
        public SoMech Mech;
        public SoChaseCam Chase;
        public SoFreeCam Free;
        public SoLevels Levels;
        public bool FreeCam;
        public bool ShowHelp = true;

        void Start()
        {
            if (!Mech) FreeCam = true;
            Apply();
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k == null) return;
            if (k.tKey.wasPressedThisFrame && Mech)
            {
                FreeCam = !FreeCam;
                if (!FreeCam && Chase && Free) Chase.Yaw = Free.Yaw;   // back to the mech, looking the way the free cam looked
                Apply();
            }
            if (k.hKey.wasPressedThisFrame) ShowHelp = !ShowHelp;
            if (k.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            else if (m != null && m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        public void Apply()
        {
            if (FreeCam && Free) Free.From(Free.transform);
            if (Free) Free.enabled = FreeCam;
            if (Chase) Chase.enabled = !FreeCam;
            if (Mech) Mech.Controlled = !FreeCam;
        }
    }
}
