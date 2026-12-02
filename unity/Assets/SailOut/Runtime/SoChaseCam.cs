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
        readonly RaycastHit[] hits = new RaycastHit[16];
        public LayerMask Blockers = ~(1 << 2);   // the mech sits on Ignore Raycast

        // Feel (ported from Hardlight's camera punch, in SailOut's own code): kicks decay on their own and never move the aim.
        Camera cam;
        float punchP, punchY, shakeAmt, shakeT, shakeLen = 0.2f, fovP, fovV, fovApplied, roll, holdT, seed;
        /// <summary>Camera roll target in degrees (the mech leans the view into a strafe).</summary>
        public float Lean;
        public bool Holding => holdT > 0f;
        /// <summary>Hit-stop without touching Time.timeScale: the lens and the mech's animation freeze for this long (a menu that pauses stays paused).</summary>
        public void Hold(float seconds) { holdT = Mathf.Max(holdT, Mathf.Min(seconds, 0.12f)); }
        /// <summary>A pitch/yaw kick in degrees; positive pitch kicks the view up. It springs back in about 0.25 s.</summary>
        public void Punch(float pitch, float yaw) { if (capFrame == Time.frameCount) return; punchP += pitch; punchY += yaw; }
        /// <summary>A positional shake (0 to 1 strength) for this long.</summary>
        public void Shake(float amount, float seconds) { if (capFrame == Time.frameCount) amount = Mathf.Min(amount, capShake); if (amount >= shakeAmt * Mathf.Clamp01(shakeT / shakeLen)) { shakeAmt = amount; shakeT = shakeLen = Mathf.Max(0.01f, seconds); } }
        /// <summary>Widens the field of view by this many degrees, easing back over about this long.</summary>
        public void Fov(float add, float seconds) { if (capFrame == Time.frameCount) add = Mathf.Min(add, capFov * 2f); fovP = Mathf.Clamp(fovP + add * 0.5f, -9f, 12f); }

        // Breaker-style camera feel (HlCameraFx): a trauma shake (amount = trauma squared, drains 1.6 per second, offset and roll noise) and a
        // direct FOV punch in degrees on the same spring. Soften caps the older Shake/Fov/Punch calls SoMech makes in this same frame to the
        // Breaker's numbers (a dash is a 3 or 4.5 degree punch and a whisper of trauma, no pitch kick), so the mech's rules code is untouched.
        float trauma, capFov, capShake; int capFrame = -1;
        public void Trauma(float t, float scale = 1f) { trauma = Mathf.Min(1f, trauma + t * scale); }
        public void FovKick(float degrees) { fovP = Mathf.Clamp(fovP + degrees, -9f, 12f); }
        public void Soften(float maxFovDegrees, float maxShake) { capFrame = Time.frameCount; capFov = maxFovDegrees; capShake = maxShake; }

        void OnDisable() { if (cam && fovApplied != 0f) { cam.fieldOfView -= fovApplied; fovApplied = 0f; } }

        [Unity.Pipeline.MethodReload.MethodReload] public void LateUpdate()
        {
            if (!Target) return;
            var m = Mouse.current;
            if (m != null && !SoInput.Blocked)
            {
                if (Cursor.lockState == CursorLockMode.Locked || m.rightButton.isPressed)
                {
                    var d = m.delta.ReadValue();
                    Yaw += d.x * Sensitivity; Pitch = Mathf.Clamp(Pitch - d.y * SoSettings.YSign * Sensitivity, -25f, 70f);
                }
                float wheel = m.scroll.ReadValue().y;
                if (wheel != 0f) Distance = Mathf.Clamp(Distance * (wheel > 0 ? 1f / 1.15f : 1.15f), MinDistance, MaxDistance);
            }
            float dt = Time.unscaledDeltaTime; float shakeRoll;
            if (!cam) cam = GetComponent<Camera>();
            punchP = Mathf.Lerp(punchP, 0f, 1f - Mathf.Exp(-14f * dt)); punchY = Mathf.Lerp(punchY, 0f, 1f - Mathf.Exp(-14f * dt));
            // Hardlight's under-damped FOV spring (K 260, C 22), sub-stepped so a slow frame cannot blow it up.
            { float d = Mathf.Min(dt, 0.25f); while (d > 0f) { float h = Mathf.Min(d, 1f / 120f); d -= h; fovV += (-260f * fovP - 22f * fovV) * h; fovP += fovV * h; } fovP = Mathf.Clamp(fovP, -12f, 12f); if (float.IsNaN(fovP)) { fovP = fovV = 0f; } }
            if (cam) { cam.fieldOfView += fovP - fovApplied; fovApplied = fovP; }
            if (holdT > 0f) { holdT -= dt; return; }   // hit-stop: the lens holds still
            seed += dt;
            roll = Mathf.Lerp(roll, Lean, 1f - Mathf.Exp(-8f * dt));
            var pivot = Target.position + Vector3.up * Height;
            if (shakeT > 0f)
            {
                shakeT -= dt;
                float a = shakeAmt * Mathf.Clamp01(shakeT / shakeLen) * 0.35f;
                pivot += new Vector3(Random.Range(-a, a), Random.Range(-a, a), Random.Range(-a, a));
                shakeRoll = (Mathf.PerlinNoise(seed * 22f, 9.7f) * 2f - 1f) * a * 6f;
            }
            else shakeRoll = 0f;
            if (trauma > 0f)
            {
                trauma = Mathf.Max(0f, trauma - 1.6f * dt);
                float a = trauma * trauma, n = seed * 38f;
                pivot += new Vector3(Mathf.PerlinNoise(n, 1.3f) - 0.5f, Mathf.PerlinNoise(n, 5.1f) - 0.5f, Mathf.PerlinNoise(n, 9.9f) - 0.5f) * (2f * 0.8f * a);
                shakeRoll += (Mathf.PerlinNoise(n, 13.7f) - 0.5f) * 2f * 1.4f * a;
            }
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float dist = Distance;
            // The nearest solid in the way, not counting the mech, training dummies or drones: those stand in the street and must not pull the camera in.
            int nh = Physics.SphereCastNonAlloc(pivot, 0.5f, rot * Vector3.back, hits, Distance, Blockers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < nh; i++)
            {
                var h = hits[i];
                if (h.distance <= 0f || h.transform.IsChildOf(Target)) continue;   // a sweep that starts inside a collider reports distance 0: as before, not a blocker
                if (h.collider.GetComponentInParent<SoTarget>() || h.collider.GetComponentInParent<SoDrone>()) continue;
                if (h.distance < nearest) nearest = h.distance;
            }
            if (nearest < float.MaxValue) dist = Mathf.Max(1.5f, nearest - 0.3f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist, rot * Quaternion.Euler(-punchP, punchY, roll + shakeRoll));
        }
    }
}
