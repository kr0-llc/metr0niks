using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    // Orbit camera behind the mech. Click locks the mouse, Esc frees it. Combat slides it over the shoulder.
    public class FmCamera : MonoBehaviour
    {
        public Transform Target;
        public float Height = 7f, Distance = 19f, Sensitivity = 0.12f, Radius = 0.4f, Shoulder = 4f;
        public float Yaw, Pitch = 10f;
        public bool Aiming;
        float kick, side;

        public void Kick(float amount) { kick = Mathf.Max(kick, amount); }

        void LateUpdate()
        {
            var m = Mouse.current; var k = Keyboard.current;
            if (m != null && k != null)
            {
                if (m.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    var d = m.delta.ReadValue() * Sensitivity;
                    Yaw += d.x; Pitch = Mathf.Clamp(Pitch - d.y, -40f, 70f);
                }
                Distance = Mathf.Clamp(Distance - m.scroll.ReadValue().y * 0.02f, 8f, 60f);
            }

            side = Mathf.MoveTowards(side, Aiming ? Shoulder : 0f, Time.deltaTime * 10f);
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var pivot = Target.position + Vector3.up * Height + rot * Vector3.right * side;
            float dist = Distance;
            if (Physics.SphereCast(pivot, Radius, rot * Vector3.back, out var hit, Distance, ~(1 << 2), QueryTriggerInteraction.Ignore))
                dist = hit.distance;
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 2f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist + Random.insideUnitSphere * kick, rot);
        }
    }
}
