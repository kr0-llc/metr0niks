using UnityEngine;
using UnityEngine.InputSystem;

namespace Voxel2
{
    // Orbit camera: RMB drag, wheel zoom, F reframes.
    public class ViewerCamera : MonoBehaviour
    {
        public Vector3 Pivot = new Vector3(0f, 3f, 0f);
        public float Distance = 18f, Yaw = 200f, Pitch = 18f;
        Vector3 pivotGoal; float distGoal; Vector3 frameCenter; float frameRadius = 6f;

        void Awake() { pivotGoal = Pivot; distGoal = Distance; }   // later enables keep the goals set by Frame()

        public void Frame(Vector3 center, float radius)
        {
            frameCenter = center; frameRadius = Mathf.Max(0.5f, radius);
            pivotGoal = center; distGoal = frameRadius * 2.6f;
        }

        void LateUpdate()
        {
            var mouse = Mouse.current; var kb = Keyboard.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    var d = mouse.delta.ReadValue();
                    Yaw += d.x * 0.25f; Pitch = Mathf.Clamp(Pitch - d.y * 0.25f, -5f, 85f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) distGoal = Mathf.Clamp(distGoal * (1f - Mathf.Sign(scroll) * 0.1f), frameRadius * 0.6f, 120f);
            }
            if (kb != null && kb.fKey.wasPressedThisFrame) { Frame(frameCenter, frameRadius); Yaw = 200f; Pitch = 18f; }
            float k = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
            Pivot = Vector3.Lerp(Pivot, pivotGoal, k);
            Distance = Mathf.Lerp(Distance, distGoal, k);
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            transform.position = Pivot - transform.forward * Distance;
        }
    }
}
