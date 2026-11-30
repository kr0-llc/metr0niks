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

        // Feel (ported from Hardlight's camera punch, in SailOut's own code): kicks decay on their own and never move the aim.
        Camera cam;
        float punchP, punchY, shakeAmt, shakeT, shakeLen = 0.2f, fovAdd, fovDecay = 3f, fovApplied;
        /// <summary>A pitch/yaw kick in degrees; positive pitch kicks the view up. It springs back in about 0.25 s.</summary>
        public void Punch(float pitch, float yaw) { punchP += pitch; punchY += yaw; }
        /// <summary>A positional shake (0 to 1 strength) for this long.</summary>
        public void Shake(float amount, float seconds) { if (amount >= shakeAmt * Mathf.Clamp01(shakeT / shakeLen)) { shakeAmt = amount; shakeT = shakeLen = Mathf.Max(0.01f, seconds); } }
        /// <summary>Widens the field of view by this many degrees, easing back over about this long.</summary>
        public void Fov(float add, float seconds) { fovAdd = Mathf.Max(fovAdd, add); fovDecay = 1f / Mathf.Max(0.05f, seconds); }

        void OnDisable() { if (cam && fovApplied != 0f) { cam.fieldOfView -= fovApplied; fovApplied = 0f; } }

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
            float dt = Time.unscaledDeltaTime;
            if (!cam) cam = GetComponent<Camera>();
            punchP = Mathf.Lerp(punchP, 0f, 1f - Mathf.Exp(-14f * dt)); punchY = Mathf.Lerp(punchY, 0f, 1f - Mathf.Exp(-14f * dt));
            fovAdd = Mathf.MoveTowards(fovAdd, 0f, fovAdd * fovDecay * dt + 0.5f * dt);
            if (cam) { cam.fieldOfView += fovAdd - fovApplied; fovApplied = fovAdd; }
            var pivot = Target.position + Vector3.up * Height;
            if (shakeT > 0f)
            {
                shakeT -= dt;
                float a = shakeAmt * Mathf.Clamp01(shakeT / shakeLen) * 0.35f;
                pivot += new Vector3(Random.Range(-a, a), Random.Range(-a, a), Random.Range(-a, a));
            }
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float dist = Distance;
            if (Physics.SphereCast(pivot, 0.5f, rot * Vector3.back, out var hit, Distance, Blockers, QueryTriggerInteraction.Ignore)
                && !hit.transform.IsChildOf(Target))
                dist = Mathf.Max(1.5f, hit.distance - 0.3f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist, rot * Quaternion.Euler(-punchP, punchY, 0f));
        }
    }
}
