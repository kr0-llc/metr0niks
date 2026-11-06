using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FrameMech
{
    // LMB left arm rockets, RMB right arm SAW, E shoulder cannon. Combat raises the arms for a second first and drops after five quiet seconds.
    public class FmGuns : MonoBehaviour
    {
        public FmPilot Pilot;
        public FmCamera Cam;
        public GameObject Rocket, CannonShell;
        public Material Glow;
        public LineRenderer Tracer;
        public float RaiseTime = 1f, CoolTime = 5f, SawRate = 0.08f, RocketRate = 0.3f, RocketReload = 5f;

        public bool Combat { get; private set; }
        public bool Armed { get; private set; }
        public int Rockets => rockets.Count - fired;
        public bool Raised => Combat && raiseT <= 0f;

        Animator anim;
        Transform sawBarrel, cannon;
        readonly List<Renderer> rockets = new List<Renderer>();
        int fired;
        float raiseT, coolT, sawT, rocketT, reloadT, tracerT;
        bool sawOn;

        public void Bind(GameObject body, Animator a)
        {
            anim = a; rockets.Clear(); fired = 0; sawBarrel = cannon = null; sawOn = false;
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Saw_barrel") sawBarrel = t;
                else if (t.name == "Arty_barrel") cannon = t;
                else if (t.name.StartsWith("BW_MRL_Rockets_")) rockets.Add(t.GetComponent<Renderer>());
            }
            // Bones exist on every variant; only the armed body has the rockets.
            Armed = rockets.Count > 0;
            Stand();
        }

        public void Stand() { Combat = false; Cam.Aiming = false; SetSaw(false); }

        void Engage()
        {
            if (!Combat) { Combat = true; raiseT = RaiseTime; }
            coolT = CoolTime;
            Cam.Aiming = true;
        }

        void SetSaw(bool on)
        {
            if (on == sawOn || anim == null) return;
            sawOn = on;
            anim.SetLayerWeight(1, on ? 1f : 0f);
        }

        void Update()
        {
            var m = Mouse.current;
            float dt = Time.deltaTime;
            tracerT -= dt;
            if (tracerT <= 0f) Tracer.enabled = false;
            if (m == null || anim == null || Pilot.Browsing) return;
            if (reloadT > 0f && (reloadT -= dt) <= 0f) { fired = 0; foreach (var r in rockets) r.enabled = true; }

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool left = locked && m.leftButton.isPressed, right = locked && m.rightButton.isPressed;
            if (Combat && (coolT -= dt) <= 0f) Stand();
            if (!Pilot.CanFire || !Armed) { SetSaw(false); return; }
            if (left || right) Engage();
            raiseT -= dt; sawT -= dt; rocketT -= dt;
            SetSaw(right && Raised);
            if (!Raised) return;
            if (right && sawT <= 0f) { sawT = SawRate; Saw(); }
            if (left && rocketT <= 0f && fired < rockets.Count) { rocketT = RocketRate; Fire(); }
        }

        Vector3 AimPoint(out RaycastHit hit, out bool got)
        {
            var ray = new Ray(Cam.transform.position, Cam.transform.forward);
            got = Physics.Raycast(ray, out hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            return got ? hit.point : ray.GetPoint(400f);
        }

        void Saw()
        {
            var p = AimPoint(out var hit, out bool got);
            anim.Play("SAW_Shot", 1, 0f);
            Tracer.enabled = true; tracerT = 0.04f;
            Tracer.SetPosition(0, sawBarrel.position); Tracer.SetPosition(1, p);
            Cam.Kick(0.06f);
            if (got && hit.collider.TryGetComponent<FmTarget>(out var t)) t.Hit(1, hit.point);
        }

        void Fire()
        {
            var r = rockets[fired++];
            r.enabled = false;
            if (fired == rockets.Count) reloadT = RocketReload;
            Launch(Rocket, r.bounds.center, AimPoint(out _, out _), 110f, 7f, 4);
            Cam.Kick(0.15f);
        }

        public void Shell()
        {
            Launch(CannonShell, cannon.position, AimPoint(out _, out _), 160f, 12f, 12);
            Cam.Kick(0.5f);
        }

        public void Melee()
        {
            var p = transform.position + transform.forward * 5f + Vector3.up * 5f;
            foreach (var c in Physics.OverlapSphere(p, 5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                if (c.TryGetComponent<FmTarget>(out var t)) t.Hit(6, c.ClosestPoint(p));
        }

        void Launch(GameObject prefab, Vector3 from, Vector3 to, float speed, float radius, int damage)
        {
            var go = Instantiate(prefab, from, Quaternion.LookRotation((to - from).normalized));
            var s = go.AddComponent<FmShell>();
            s.Speed = speed; s.Radius = radius; s.Damage = damage; s.Glow = Glow; s.Cam = Cam;
        }
    }
}
