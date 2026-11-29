using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Third-person orbit behind the mech: the mouse orbits, the wheel zooms, the camera stops short of walls.
    public class SoChaseCam : MonoBehaviour
    {
        public Transform Target;
        public float Height = 7f, Distance = 15f, MinDistance = 6f, MaxDistance = 60f, Sensitivity = 0.12f;
        public float Yaw, Pitch = 12f;
        public LayerMask Blockers = ~(1 << 2);   // the mech sits on Ignore Raycast

        void LateUpdate()
        {
            if (!Target) return;
            var m = Mouse.current;
            if (m != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked || m.rightButton.isPressed)
                {
                    var d = m.delta.ReadValue();
                    Yaw += d.x * Sensitivity; Pitch = Mathf.Clamp(Pitch - d.y * Sensitivity, -25f, 70f);
                }
                float wheel = m.scroll.ReadValue().y;
                if (wheel != 0f) Distance = Mathf.Clamp(Distance * (wheel > 0 ? 1f / 1.15f : 1.15f), MinDistance, MaxDistance);
            }
            var pivot = Target.position + Vector3.up * Height;
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float dist = Distance;
            if (Physics.SphereCast(pivot, 0.5f, rot * Vector3.back, out var hit, Distance, Blockers, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(Target))
                dist = Mathf.Max(1.5f, hit.distance - 0.3f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist, rot);
        }
    }
}
