using UnityEngine;
using UnityEngine.InputSystem;

namespace Metr0niks.MetroLab
{
    // Fly camera: WASD move, mouse look while the right button is held, Q/E down/up, Shift x4, scroll changes speed.
    // Keys 1 to 4: overview, avenue, plaza, interchange (MetroLabRunner sets the presets from the plan).
    public sealed class MetroCamera : MonoBehaviour
    {
        public float Speed = 40;
        public float Yaw, Pitch;
        public System.Func<Vector3, Vector3, Vector3> WalkStep;   // set: on foot (Showcase Street's V). Given the position and the wished move, it returns the new position, eye height included
        public float WalkSpeed = 8f;
        Camera cam;

        void Awake() { cam = GetComponent<Camera>(); Debug.Assert(cam != null, nameof(cam), this); }

        public void LookFrom(Vector3 pos, Vector3 at)
        {
            var d = at - pos;
            Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(Pitch, Yaw, 0));
        }

        void Update()
        {
            var kb = Keyboard.current; var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    var d = mouse.delta.ReadValue();
                    Yaw += d.x * .15f; Pitch = Mathf.Clamp(Pitch - d.y * .15f, -89, 89);
                }
                float s = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(s) > .01f) Speed = Mathf.Clamp(Speed * (s > 0 ? 1.15f : 1 / 1.15f), 5, 400);
            }
            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            if (WalkStep != null)
            {
                dt = Mathf.Min(dt, .1f);   // a hitch (a chunk upload) must not carry the walker through a wall in one step
                var wish = Vector3.zero;
                if (kb != null)
                {
                    if (kb.wKey.isPressed) wish += Vector3.forward; if (kb.sKey.isPressed) wish += Vector3.back;
                    if (kb.aKey.isPressed) wish += Vector3.left; if (kb.dKey.isPressed) wish += Vector3.right;
                }
                wish = Quaternion.Euler(0, Yaw, 0) * wish.normalized * WalkSpeed * dt;
                transform.SetPositionAndRotation(WalkStep(transform.position, wish), rot);
                return;
            }
            var move = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move += Vector3.forward; if (kb.sKey.isPressed) move += Vector3.back;
                if (kb.aKey.isPressed) move += Vector3.left; if (kb.dKey.isPressed) move += Vector3.right;
                move = rot * move;
                if (kb.eKey.isPressed) move += Vector3.up; if (kb.qKey.isPressed) move += Vector3.down;
                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) move *= 4;
            }
            var pos = transform.position + move * Speed * dt;
            pos.y = Mathf.Max(pos.y, 1.5f);
            transform.SetPositionAndRotation(pos, rot);
        }
    }
}
