using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    public enum FmView { Chase, Close, Cockpit, Side, Top, Isometric }

    // Orbit camera behind the mech. Click locks the mouse, Esc frees it. Combat slides it over the shoulder.
    // It starts in front of the mech and, once the mech is up, swings round behind it; the mouse is held until then.
    // T cycles the views. Side, Top and Isometric hold still: there WASD goes by the screen and the mouse swings the aim around the mech.
    public class FmCamera : MonoBehaviour
    {
        public Transform Target;
        public float Height = 7f, Distance = 19f, Sensitivity = 0.12f, Radius = 0.4f, Shoulder = 4f;
        public float Yaw, Pitch = 10f;
        public bool Aiming;
        public float SwingTime = 1.8f, StagePitch = 6f, PlayPitch = 10f;
        public float CloseHeight = 6f, CloseDistance = 9f, CloseSide = 3f, Eye = 6f, CockpitFov = 70f;
        public float SideYaw = -90f, SideDistance = 34f, TopYaw = 0f, TopPitch = 80f, TopDistance = 42f;
        public float IsoYaw = 45f, IsoPitch = 35.26f, IsoSize = 26f, IsoBack = 45f, FixedMinPitch = 5f;

        static readonly string[] Names = { "Chase", "Close", "Cockpit", "Side", "Top-down", "Isometric" };

        public bool Free { get; private set; }
        public bool Swinging { get; private set; }
        public FmView Shot { get; private set; }
        public string ShotName => Names[(int)Shot];
        public bool Fixed => Shot >= FmView.Side;
        // Flight goes where you look, except from a fixed view, which has no look to follow.
        public float FlyPitch => Fixed ? 0f : Shot == FmView.Cockpit ? Pitch : Pitch - 10f;
        // A fixed camera looks at the mech, so the shots leave the mech along Yaw and Pitch; Pitch sets how far out they land.
        public Ray AimRay => Fixed
            ? new Ray(Target.position + Vector3.up * Height, Quaternion.Euler(Pitch, Yaw, 0f) * Vector3.forward)
            : new Ray(transform.position, transform.forward);

        float FixedYaw => Shot == FmView.Side ? SideYaw : Shot == FmView.Top ? TopYaw : IsoYaw;

        readonly List<Renderer> hull = new List<Renderer>();
        Camera cam;
        Transform hidden;
        float fov, kick, side, swingT, fromYaw, toYaw, fromPitch, toPitch;

        void Awake()
        {
            cam = GetComponent<Camera>();
            fov = cam.fieldOfView;
        }

        public void Kick(float amount) { kick = Mathf.Max(kick, amount); }

        // WASD as the pilot reads it, relative to yaw. In a fixed view the keys mean the screen, wherever the mech is aiming.
        public Vector2 Steer(Vector2 keys, float yaw)
        {
            if (!Fixed) return keys;
            var d = Quaternion.Euler(0f, FixedYaw - yaw, 0f) * new Vector3(keys.x, 0f, keys.y);
            return new Vector2(d.x, d.z);
        }

        // Where the shots land, in GUI pixels: the middle of the screen unless the view is fixed.
        public Vector2 Reticle()
        {
            if (!Fixed) return new Vector2(Screen.width / 2f, Screen.height / 2f);
            var ray = AimRay;
            var s = cam.WorldToScreenPoint(Physics.Raycast(ray, out var hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point : ray.GetPoint(400f));
            if (s.z < 0f) s.y = 0f;   // landing behind a perspective camera: pin it to the bottom edge
            return new Vector2(Mathf.Clamp(s.x, 40f, Screen.width - 40f), Mathf.Clamp(Screen.height - s.y, 40f, Screen.height - 40f));
        }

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
            swing &= Shot <= FmView.Close;   // only the orbit views show the swing; the rest take the new heading at once
            fromYaw = Yaw; fromPitch = Pitch;
            toYaw = fromYaw + Mathf.DeltaAngle(fromYaw, yaw);
            toPitch = pitch;
            swingT = swing ? 0f : 1f;
            Swinging = swing;
            if (!swing) { Yaw = toYaw; Pitch = toPitch; }
        }

        void Cycle()
        {
            Shot = (FmView)(((int)Shot + 1) % Names.Length);
            cam.orthographic = Shot == FmView.Isometric;
            cam.fieldOfView = Shot == FmView.Cockpit ? CockpitFov : fov;
            if (Fixed) Pitch = Mathf.Max(Pitch, FixedMinPitch);
        }

        void Zoom(float wheel)
        {
            switch (Shot)
            {
                case FmView.Close: CloseDistance = Mathf.Clamp(CloseDistance - wheel * 0.5f, 5f, 16f); break;
                case FmView.Cockpit: cam.fieldOfView = CockpitFov = Mathf.Clamp(CockpitFov - wheel * 2f, 25f, 80f); break;
                case FmView.Side: SideDistance = Mathf.Clamp(SideDistance - wheel * 2f, 15f, 90f); break;
                case FmView.Top: TopDistance = Mathf.Clamp(TopDistance - wheel * 2f, 20f, 160f); break;
                case FmView.Isometric: IsoSize = Mathf.Clamp(IsoSize - wheel, 10f, 120f); break;
                default: Distance = Mathf.Clamp(Distance - wheel, 8f, 60f); break;
            }
        }

        // From the cockpit the hull would fill the view. Swapping the variant adds a new last child, which gets hidden too.
        void HideHull()
        {
            bool off = Shot == FmView.Cockpit;
            var body = off && Target.childCount > 0 ? Target.GetChild(Target.childCount - 1) : null;
            if (body == hidden) return;
            hidden = body;
            Target.GetComponentsInChildren(true, hull);
            foreach (var r in hull) r.forceRenderingOff = off;
        }

        void LateUpdate()
        {
            var m = Mouse.current; var k = Keyboard.current;
            if (m != null && k != null)
            {
                if (m.leftButton.wasPressedThisFrame) Cursor.lockState = CursorLockMode.Locked;
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
                if (k.tKey.wasPressedThisFrame) Cycle();
                if (Free && !Swinging && Cursor.lockState == CursorLockMode.Locked)
                {
                    var d = m.delta.ReadValue() * Sensitivity;
                    Yaw += d.x; Pitch = Mathf.Clamp(Pitch - d.y, Fixed ? FixedMinPitch : -40f, 70f);
                }
                Zoom(m.scroll.ReadValue().y * 0.02f);
            }
            if (Swinging)
            {
                swingT = Mathf.Min(1f, swingT + Time.deltaTime / SwingTime);
                float e = swingT * swingT * (3f - 2f * swingT);
                Yaw = Mathf.Lerp(fromYaw, toYaw, e); Pitch = Mathf.Lerp(fromPitch, toPitch, e);
                if (swingT >= 1f) Swinging = false;
            }

            side = Mathf.MoveTowards(side, Aiming ? Shoulder : 0f, Time.deltaTime * 10f);
            HideHull();
            var at = Target.position;
            var middle = at + Vector3.up * (Height * 0.5f);
            Quaternion rot; Vector3 pivot; float dist;
            switch (Shot)
            {
                case FmView.Close:
                    rot = Quaternion.Euler(Pitch, Yaw, 0f);
                    pivot = at + Vector3.up * CloseHeight + rot * Vector3.right * Mathf.Max(side, CloseSide);
                    dist = CloseDistance;
                    break;
                case FmView.Cockpit:
                    // Yaw is off in front of the mech until the mouse is yours: look out of the hull until then.
                    rot = Quaternion.Euler(Pitch, Free && !Swinging ? Yaw : Target.eulerAngles.y, 0f);
                    pivot = at + Vector3.up * Eye;
                    dist = 0f;
                    break;
                case FmView.Side: rot = Quaternion.Euler(0f, SideYaw, 0f); pivot = middle; dist = SideDistance; break;
                case FmView.Top: rot = Quaternion.Euler(TopPitch, TopYaw, 0f); pivot = middle; dist = TopDistance; break;
                case FmView.Isometric:
                    rot = Quaternion.Euler(IsoPitch, IsoYaw, 0f); pivot = middle; dist = IsoBack;
                    cam.orthographicSize = IsoSize;
                    break;
                default:
                    rot = Quaternion.Euler(Pitch, Yaw, 0f);
                    pivot = at + Vector3.up * Height + rot * Vector3.right * side;
                    dist = Distance;
                    break;
            }
            if (Shot != FmView.Cockpit && Shot != FmView.Isometric
                && Physics.SphereCast(pivot, Radius, rot * Vector3.back, out var hit, dist, ~(1 << 2), QueryTriggerInteraction.Ignore))
                dist = hit.distance;
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 2f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist + Random.insideUnitSphere * kick, rot);
        }
    }
}
