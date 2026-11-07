using System;
using System.Collections.Generic;
using FrameMech;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProtofactorMech
{
    [Flags]
    public enum PfMount { None = 0, Gatlings = 1, Cannons = 2, Racks = 4, All = 7 }

    // LMB gatlings, RMB cannons, E missiles, each only when mounted. Tab swaps the loadout: the pack's armed prefab carries every weapon on the same two mounts.
    public class PfGuns : MonoBehaviour
    {
        public PfPilot Pilot;
        public FmCamera Cam;
        public Material Glow;
        public LineRenderer Tracer;
        public Transform Body;
        public float GunRate = 0.06f, CannonRate = 0.8f, MissileRate = 0.14f, MissileReload = 5f, AimHold = 3f;

        static readonly PfMount[] Loadouts = { PfMount.All, PfMount.Gatlings, PfMount.Cannons, PfMount.Racks, PfMount.Gatlings | PfMount.Racks, PfMount.None };
        static readonly Vector3 GunMuzzle = new Vector3(0f, -0.4f, 2.3f), CannonMuzzle = new Vector3(0.6f, -0.38f, 3.97f);

        public PfMount Mount => Loadouts[loadout];
        public bool Aiming => aimT > 0f;
        public int Missiles => missiles.Count - fired;

        readonly List<Transform> gatlings = new List<Transform>(), barrels = new List<Transform>(), cannons = new List<Transform>(), racks = new List<Transform>();
        readonly List<Renderer> missiles = new List<Renderer>();
        readonly List<Vector3> rest = new List<Vector3>();
        float[] recoil;
        int loadout, fired, side;
        float gunT, cannonT, missileT, reloadT, tracerT, aimT, spin;

        void Awake()
        {
            foreach (var t in Body.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("GatlinGun_")) gatlings.Add(t);
                else if (t.name == "GatlinGunBarrels") barrels.Add(t);
                else if (t.name.StartsWith("CannonLeft_") || t.name.StartsWith("CannonRight_")) { cannons.Add(t); rest.Add(t.localPosition); }
                else if (t.name.StartsWith("MissileRack")) racks.Add(t);
                else if (t.name.StartsWith("Missile_")) missiles.Add(t.GetComponent<Renderer>());
            }
            recoil = new float[cannons.Count];
            Apply();
        }

        void Apply()
        {
            foreach (var t in gatlings) t.gameObject.SetActive((Mount & PfMount.Gatlings) != 0);
            foreach (var t in cannons) t.gameObject.SetActive((Mount & PfMount.Cannons) != 0);
            foreach (var t in racks) t.gameObject.SetActive((Mount & PfMount.Racks) != 0);
        }

        void Update()
        {
            var m = Mouse.current; var k = Keyboard.current;
            float dt = Time.deltaTime;
            tracerT -= dt;
            if (tracerT <= 0f) Tracer.enabled = false;
            if (reloadT > 0f && (reloadT -= dt) <= 0f) { fired = 0; foreach (var r in missiles) r.enabled = true; }
            aimT -= dt; gunT -= dt; cannonT -= dt; missileT -= dt;
            Cam.Aiming = Aiming;
            if (m == null || k == null || Pilot.Browsing) return;
            if (k.tabKey.wasPressedThisFrame) { loadout = (loadout + 1) % Loadouts.Length; Apply(); }

            bool locked = Cursor.lockState == CursorLockMode.Locked && Pilot.CanFire;
            bool gun = locked && m.leftButton.isPressed && (Mount & PfMount.Gatlings) != 0;
            bool cannon = locked && m.rightButton.isPressed && (Mount & PfMount.Cannons) != 0;
            bool rack = Pilot.CanFire && k.eKey.isPressed && (Mount & PfMount.Racks) != 0;
            if (gun || cannon || rack) aimT = AimHold;
            if (gun && gunT <= 0f) { gunT = GunRate; Gatling(); }
            if (cannon && cannonT <= 0f) { cannonT = CannonRate; Cannon(); }
            if (rack && missileT <= 0f && fired < missiles.Count) { missileT = MissileRate; Missile(); }
            spin = Mathf.MoveTowards(spin, gun ? 1500f : 0f, dt * 1500f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (var b in barrels) b.Rotate(Vector3.right, spin * dt, Space.Self);
            for (int i = 0; i < cannons.Count; i++)
            {
                recoil[i] = Mathf.MoveTowards(recoil[i], 0f, dt * 2.5f);
                cannons[i].localPosition = rest[i] + cannons[i].localRotation * Vector3.back * recoil[i];
            }
        }

        Vector3 AimPoint(out RaycastHit hit, out bool got)
        {
            var ray = Cam.AimRay;
            got = Physics.Raycast(ray, out hit, 400f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            return got ? hit.point : ray.GetPoint(400f);
        }

        void Gatling()
        {
            side = 1 - side;
            var from = gatlings[side % gatlings.Count].TransformPoint(GunMuzzle);
            var p = AimPoint(out var hit, out bool got);
            Tracer.enabled = true; tracerT = 0.04f;
            Tracer.SetPosition(0, from); Tracer.SetPosition(1, p);
            Cam.Kick(0.05f);
            if (got && hit.collider.TryGetComponent<FmTarget>(out var t)) t.Hit(1, hit.point);
        }

        void Cannon()
        {
            side = 1 - side;
            int i = side % cannons.Count;
            var c = cannons[i];
            bool left = c.name.StartsWith("CannonLeft_");
            var from = c.TransformPoint(new Vector3(left ? -CannonMuzzle.x : CannonMuzzle.x, CannonMuzzle.y, CannonMuzzle.z));
            recoil[i] = 0.8f;
            FmBlast.At(from, 1.2f, Glow);
            var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(shell.GetComponent<Collider>());
            shell.transform.localScale = Vector3.one * 0.7f;
            shell.GetComponent<Renderer>().sharedMaterial = Glow;
            Launch(shell, from, AimPoint(out _, out _), 170f, 9f, 12);
            Cam.Kick(0.45f);
        }

        void Missile()
        {
            var r = missiles[fired++];
            r.enabled = false;
            if (fired == missiles.Count) reloadT = MissileReload;
            var go = Instantiate(r.gameObject);
            go.transform.localScale = Body.lossyScale;
            var shown = go.GetComponent<Renderer>();
            shown.enabled = true; shown.forceRenderingOff = false;   // the copy must show even with the hull hidden from the cockpit
            Launch(go, r.bounds.center, AimPoint(out _, out _), 95f, 6f, 5);
            Cam.Kick(0.12f);
        }

        void Launch(GameObject go, Vector3 from, Vector3 to, float speed, float radius, int damage)
        {
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation((to - from).normalized));
            var s = go.AddComponent<FmShell>();
            s.Speed = speed; s.Radius = radius; s.Damage = damage; s.Glow = Glow; s.Cam = Cam;
        }
    }
}
