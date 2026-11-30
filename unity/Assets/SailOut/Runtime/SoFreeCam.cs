using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Fly-through camera: WASD moves along the view, Q/E down and up, mouse looks, Shift is fast, Ctrl is slow, the wheel sets the speed.
    public class SoFreeCam : MonoBehaviour
    {
        public float Speed = 12f, MinSpeed = 1f, MaxSpeed = 200f, Sensitivity = 0.12f;
        public float Yaw, Pitch;
        Vector3 vel;

        public void From(Transform t)
        {
            transform.SetPositionAndRotation(t.position, t.rotation);
            var e = t.rotation.eulerAngles;
            Yaw = e.y; Pitch = e.x > 180f ? e.x - 360f : e.x;
            vel = Vector3.zero;
        }

        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (k == null) return;
            if (SoInput.Blocked) { vel = Vector3.zero; return; }
            float dt = Time.unscaledDeltaTime;
            if (m != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked || m.rightButton.isPressed)
                {
                    var d = m.delta.ReadValue();
                    Yaw += d.x * Sensitivity; Pitch = Mathf.Clamp(Pitch - d.y * SoSettings.YSign * Sensitivity, -89f, 89f);
                }
                float wheel = m.scroll.ReadValue().y;
                if (wheel != 0f) Speed = Mathf.Clamp(Speed * (wheel > 0 ? 1.2f : 1f / 1.2f), MinSpeed, MaxSpeed);
            }
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            var move = new Vector3((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                                   (k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0),
                                   (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            float s = Speed * (k.leftShiftKey.isPressed ? 4f : 1f) * (k.leftCtrlKey.isPressed ? 0.25f : 1f);
            var target = (transform.right * move.x + Vector3.up * move.y + transform.forward * move.z) * s;
            vel = Vector3.Lerp(vel, target, 1f - Mathf.Exp(-10f * dt));
            transform.position += vel * dt;
        }
    }
}
