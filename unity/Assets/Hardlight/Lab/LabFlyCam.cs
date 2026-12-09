using UnityEngine;
using UnityEngine.InputSystem;

namespace Hardlight.Lab
{
    // kr0 report 37297ba7 (2026-12-09): "I should be able to fly around the KitbashPreview to see the assets". A fly camera as in the Scene view:
    // hold the right mouse button to look, WASD to fly, Q and E down and up, Shift for fast, the wheel sets the speed, Home goes back to the
    // overview. It turns an orthographic camera (the preview is saved as one top-down shot) into a perspective one and starts it above the near
    // edge of everything in the scene, looking in. Blocked (the panel is open): it does nothing.
    public sealed class LabFlyCam : MonoBehaviour
    {
        public float Speed = 20f;                       // m a second; the wheel steps it
        public const float MinSpeed = 1f, MaxSpeed = 400f, Fast = 4f, LookSens = 0.12f;
        public bool Blocked;
        /// Optional home (kr0 2026-12-09, Sandbox slice 2): where Home goes and where the camera starts, e.g. behind the mech. Null: the scene overview below. A camera that has one is left as the
        /// game set it (no field-of-view or clip change).
        public System.Func<Pose> HomePose;
        float yaw, pitch; Vector3 homePos; Quaternion homeRot;

        void Start()
        {
            var cam = GetComponent<Camera>();
            if (HomePose != null) { Home(); return; }
            if (cam != null) { cam.orthographic = false; cam.fieldOfView = 60f; cam.nearClipPlane = 0.3f; cam.farClipPlane = Mathf.Max(cam.farClipPlane, 6000f); }
            var b = SceneBounds();
            var at = b.center;
            homePos = new Vector3(at.x, b.max.y + Mathf.Max(20f, b.size.y * 0.5f), b.min.z - Mathf.Max(20f, b.size.z * 0.15f));
            homeRot = Quaternion.LookRotation(at - homePos, Vector3.up);
            Speed = Mathf.Clamp(b.size.magnitude * 0.04f, 10f, 120f);
            Home();
        }

        /// The pose 12 m behind and 8 m above a body looking along aimRad (the sim's yaw: forward is (sin, cos)), looking at it: never inside a building the way the chase spot can be.
        public static Pose BehindAbove(Vector3 body, float aimRad, float back = 12f, float up = 8f)
        {
            var fwd = new Vector3(Mathf.Sin(aimRad), 0f, Mathf.Cos(aimRad));
            var pos = body - fwd * back + Vector3.up * up;
            return new Pose(pos, Quaternion.LookRotation(body + Vector3.up * 1.5f - pos, Vector3.up));
        }

        public void Home()
        {
            if (HomePose != null) { var p = HomePose(); homePos = p.position; homeRot = p.rotation; }
            transform.SetPositionAndRotation(homePos, homeRot);
            var e = homeRot.eulerAngles; yaw = e.y; pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        // Everything with a renderer in the scene (the camera's own scene); a 100 m box at the origin when there is nothing.
        Bounds SceneBounds()
        {
            bool any = false; var all = new Bounds(Vector3.zero, Vector3.one * 100f);
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != gameObject.scene || !r.enabled) continue;
                if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
            }
            return all;
        }

        void LateUpdate()
        {
            var k = Keyboard.current; var m = Mouse.current;
            if (Blocked) { SetLook(false); return; }
            float dt = Time.unscaledDeltaTime;
            bool look = m != null && m.rightButton.isPressed;
            SetLook(look);
            if (look)
            {
                var d = m.delta.ReadValue();
                yaw += d.x * LookSens; pitch = Mathf.Clamp(pitch - d.y * LookSens, -89f, 89f);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            if (m != null)
            {
                float wheel = m.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > 0.01f) Speed = Mathf.Clamp(Speed * (wheel > 0 ? 1.25f : 0.8f), MinSpeed, MaxSpeed);
            }
            if (k == null) return;
            if (k.homeKey.wasPressedThisFrame) { Home(); return; }
            var move = Vector3.zero;
            if (k.wKey.isPressed) move += transform.forward;
            if (k.sKey.isPressed) move -= transform.forward;
            if (k.dKey.isPressed) move += transform.right;
            if (k.aKey.isPressed) move -= transform.right;
            if (k.eKey.isPressed) move += Vector3.up;
            if (k.qKey.isPressed) move -= Vector3.up;
            if (move.sqrMagnitude > 1e-4f) transform.position += move.normalized * Speed * (k.shiftKey.isPressed ? Fast : 1f) * dt;
        }

        bool looking;
        void SetLook(bool on)
        {
            if (on == looking) return;
            looking = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on;
        }

        void OnDisable() => SetLook(false);
    }
}
