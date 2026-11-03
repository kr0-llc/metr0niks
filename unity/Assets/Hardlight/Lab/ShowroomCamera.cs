using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // The Showroom camera: orbit a target with a mouse drag (left or right), zoom with the wheel, pan with the middle button or WASD
    // (Q and E move it down and up), F refocuses, and an auto-rotate that circles the target slowly. The caller says when the pointer
    // is over the UI so a click there never moves the camera.
    public sealed class ShowroomCamera : MonoBehaviour
    {
        public Vector3 Target = new Vector3(0, 4f, 0);
        public float Yaw = 215f, Pitch = 14f, Distance = 26f;
        public bool AutoRotate = false; public float AutoSpeed = 14f;      // degrees a second
        public bool PointerOverUi, KeysBlocked;                           // set by the app each frame
        public float MinDistance = 2f, MaxDistance = 140f;

        Vector3 focusTarget; float focusDistance;

        void Awake() { focusTarget = Target; focusDistance = Distance; }

        // Remember what F returns to (the app sets it when an asset is picked).
        public void SetFocus(Vector3 target, float distance)
        {
            focusTarget = target; focusDistance = Mathf.Clamp(distance, MinDistance, MaxDistance);
            Target = focusTarget; Distance = focusDistance;
        }

        public void Refocus() { Target = focusTarget; Distance = focusDistance; Pitch = 14f; }

        void LateUpdate()
        {
            var mouse = Mouse.current; var k = Keyboard.current;
            float dt = Time.unscaledDeltaTime;
            if (mouse != null && !PointerOverUi)
            {
                var d = mouse.delta.ReadValue();
                if (mouse.leftButton.isPressed || mouse.rightButton.isPressed) { Yaw += d.x * 0.25f; Pitch = Mathf.Clamp(Pitch - d.y * 0.25f, -10f, 85f); }
                if (mouse.middleButton.isPressed) Pan(-d.x * 0.002f * Distance, -d.y * 0.002f * Distance);
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f) Distance = Mathf.Clamp(Distance * Mathf.Pow(0.9f, Mathf.Sign(wheel)), MinDistance, MaxDistance);
            }
            if (k != null && !KeysBlocked)
            {
                float sp = Distance * 0.6f * dt;
                float x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), y = (k.eKey.isPressed ? 1 : 0) - (k.qKey.isPressed ? 1 : 0), z = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
                if (x != 0 || y != 0 || z != 0) PanFlat(x * sp, y * sp, z * sp);
            }
            if (AutoRotate && !(mouse != null && !PointerOverUi && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))) Yaw += AutoSpeed * dt;
            Apply();
        }

        void Pan(float right, float up)
        {
            Target += transform.right * right + transform.up * up;
        }

        void PanFlat(float right, float up, float forward)
        {
            var f = transform.forward; f.y = 0; f.Normalize();
            Target += transform.right * right + Vector3.up * up + f * forward;
        }

        public void Apply()
        {
            transform.rotation = Quaternion.Euler(Pitch, Yaw, 0);
            transform.position = Target - transform.forward * Distance;
        }
    }
}
