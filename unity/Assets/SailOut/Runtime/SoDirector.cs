using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Switches between piloting the mech and the free cam (T), hides the controls (H), the menu (Esc, SoMenu) frees the mouse and pauses.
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
            SoInput.Apply();
        }

        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k == null) return;
            if (SoInput.Blocked) { if (Mech) Mech.Controlled = false; return; }   // a menu, the feedback panel or the console owns the keys
            if (Mech) Mech.Controlled = !FreeCam && !SoInput.Intro && !(SoHealth.Player && SoHealth.Player.Down);   // down: no walking until R
            if (k.tKey.wasPressedThisFrame && Mech)
            {
                FreeCam = !FreeCam;
                if (!FreeCam && Chase && Free) Chase.Yaw = Free.Yaw;   // back to the mech, looking the way the free cam looked
                Apply();
            }
            if (k.hKey.wasPressedThisFrame) ShowHelp = !ShowHelp;
        }

        public void Apply()
        {
            if (FreeCam && Free) Free.From(Free.transform);
            if (Free) Free.enabled = FreeCam;
            if (Chase) Chase.enabled = !FreeCam;
            if (Mech) Mech.Controlled = !FreeCam && !SoInput.Intro && !(SoHealth.Player && SoHealth.Player.Down);   // down: no walking until R
        }
    }
}
