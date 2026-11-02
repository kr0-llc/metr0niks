using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.MetroLab
{
    // Fly camera: WASD move, mouse look while the right button is held, Q/E down/up, Shift x4, scroll changes speed.
    // Keys 1 to 4: overview, avenue, plaza, interchange (MetroLabRunner sets the presets from the plan).
    public sealed class MetroCamera : MonoBehaviour
    {
        public float Speed = 40;
        public float Yaw, Pitch;
        Camera cam;

        void Awake() { cam = GetComponent<Camera>(); Debug.Assert(cam != null, nameof(cam), this); }

        public void LookFrom(Vector3 pos, Vector3 at)
        {
            var d = at - pos;
            Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(Pitch, Yaw, 0));
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    var d = mouse.delta.ReadValue();
                    Yaw += d.x * .15f; Pitch = Mathf.Clamp(Pitch - d.y * .15f, -89, 89);
                }
                float s = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(s) > .01f) Speed = Mathf.Clamp(Speed * (s > 0 ? 1.15f : 1 / 1.15f), 5, 400);
            }
            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            var move = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move += Vector3.forward; if (kb.sKey.isPressed) move += Vector3.back;
                if (kb.aKey.isPressed) move += Vector3.left; if (kb.dKey.isPressed) move += Vector3.right;
                move = rot * move;
                if (kb.eKey.isPressed) move += Vector3.up; if (kb.qKey.isPressed) move += Vector3.down;
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) move *= 4;
            }
            var pos = transform.position + move * Speed * dt;
            pos.y = Mathf.Max(pos.y, 1.5f);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
