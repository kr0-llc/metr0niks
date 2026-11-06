using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    // Orbit camera behind the mech. Click locks the mouse, Esc frees it. Combat slides it over the shoulder.
    // It starts in front of the mech and, once the mech is up, swings round behind it; the mouse is held until then.
    public class FmCamera : MonoBehaviour
    {
        public Transform Target;
        public float Height = 7f, Distance = 19f, Sensitivity = 0.12f, Radius = 0.4f, Shoulder = 4f;
        public float Yaw, Pitch = 10f;
        public bool Aiming;
        public float SwingTime = 1.8f, StagePitch = 6f, PlayPitch = 10f;

        public bool Free { get; private set; }
        public bool Swinging { get; private set; }

        float kick, side, swingT, fromYaw, toYaw, fromPitch, toPitch;

        public void Kick(float amount) { kick = Mathf.Max(kick, amount); }

        // In front of the mech, mouse held: the powered-off pose.
        public void Stage(float mechYaw, bool swing)
        {
            Free = false;
            Begin(mechYaw + 180f, StagePitch, swing);
        }

        // Round behind the mech, then the mouse is yours.
        public void Follow(float mechYaw) { Begin(mechYaw, PlayPitch, true); Free = true; }

        void Begin(float yaw, float pitch, bool swing)
        {
            fromYaw = Yaw; fromPitch = Pitch;
            toYaw = fromYaw + Mathf.DeltaAngle(fromYaw, yaw);
            toPitch = pitch;
            swingT = swing ? 0f : 1f;
            Swinging = swing;
            if (!swing) { Yaw = toYaw; Pitch = toPitch; }
        }

        void LateUpdate()
        {
            var m = Mouse.current; var k = Keyboard.current;
            if (m != null && k != null)
            {
                if (m.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (Free && !Swinging && Cursor.lockState == CursorLockMode.Locked)
                {
                    var d = m.delta.ReadValue() * Sensitivity;
                    Yaw += d.x; Pitch = Mathf.Clamp(Pitch - d.y, -40f, 70f);
                }
                Distance = Mathf.Clamp(Distance - m.scroll.ReadValue().y * 0.02f, 8f, 60f);
            }
            if (Swinging)
            {
                swingT = Mathf.Min(1f, swingT + Time.deltaTime / SwingTime);
                float e = swingT * swingT * (3f - 2f * swingT);
                Yaw = Mathf.Lerp(fromYaw, toYaw, e); Pitch = Mathf.Lerp(fromPitch, toPitch, e);
                if (swingT >= 1f) Swinging = false;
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
