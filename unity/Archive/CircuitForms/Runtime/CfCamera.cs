using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuitForms
{
    // Orbit camera behind the mech. Click locks the mouse, Esc frees it.
    public class CfCamera : MonoBehaviour
    {
        public Transform Target;
        public float Height = 3f, Distance = 8f, Sensitivity = 0.12f, Radius = 0.3f;
        public float Yaw, Pitch = 12f;
        float kick;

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
                    Yaw += d.x; Pitch = Mathf.Clamp(Pitch - d.y, -25f, 70f);
                }
                Distance = Mathf.Clamp(Distance - m.scroll.ReadValue().y * 0.01f, 3f, 30f);
            }

            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            var pivot = Target.position + Vector3.up * Height;
            float dist = Distance;
            if (Physics.SphereCast(pivot, Radius, rot * Vector3.back, out var hit, Distance, ~(1 << 2), QueryTriggerInteraction.Ignore))
                dist = hit.distance;
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 2f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist + Random.insideUnitSphere * kick, rot);
        }
    }
}
