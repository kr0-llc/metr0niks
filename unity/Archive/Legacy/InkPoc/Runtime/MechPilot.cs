using UnityEngine;
using UnityEngine.InputSystem;

namespace InkPoc
{
    /// What the pilot asks for this frame; filled from keyboard and mouse, or by the demo autopilot.
    public struct PilotInput
    {
        public Vector2 move, look;
        public bool fire, ads, charge, jet;
    }

    /// Drives the Breaker: legs move with WASD, the torso aims where the mouse points, LMB fires the minigun,
    /// RMB aims down sights, E winds up the pile bunker (release when the timing ring meets the crosshair),
    /// Space fires the jump-jets. Owns the over-the-shoulder camera and blends it to the Netsight overview.
    public class MechPilot : MonoBehaviour
    {
        public Breaker Mech;
        public Camera Cam;
        public CharacterController Body;

        // HUD state
        public float Armor = 0.82f, Heat;
        public int Combo;
        public float ComboTimer, ComboPop, PerfectPop;
        public bool Overheated;
        public float Ads;              // 0..1 blend
        public float Netsight;         // 0..1 blend
        public bool NetsightOn;
        public float ChargeTime = -1f; // seconds since the wind-up started, -1 when not charging

        public const float PerfectAt = 0.62f, PerfectWindow = 0.08f, ChargeFull = 1.05f;
        /// Timing ring scale relative to the crosshair ring: shrinks from 2.4 to 0.4; it meets it (1.0) at PerfectAt.
        public static float RingScale(float t) => Mathf.Lerp(2.4f, 0.4f, Mathf.Clamp01(t / ChargeFull)) / Mathf.Lerp(2.4f, 0.4f, PerfectAt / ChargeFull);
        public static bool IsPerfect(float t) => Mathf.Abs(t - PerfectAt) <= PerfectWindow;

        public float CamYaw, CamPitch = 8f;
        public bool InputOverride, FreeCam;
        public PilotInput Override;
        public Vector3 AimPoint { get; private set; }

        const int Mask = ~(1 << 2); // everything but Ignore Raycast, where the mech lives
        Vector3 velocity;
        float vy, fireCd, jetTime, jetCd, strikeT, shake, hitStreak;
        ParticleSystem[] fumes;

        public static MechPilot Create(Breaker mech, Camera cam)
        {
            var p = mech.gameObject.AddComponent<MechPilot>();
            p.Mech = mech;
            p.Cam = cam;
            p.Body = mech.gameObject.AddComponent<CharacterController>();
            p.Body.center = new Vector3(0, 1.75f, 0);
            p.Body.height = 3.4f;
            p.Body.radius = 0.95f;
            p.Body.stepOffset = 0.5f;
            mech.gameObject.layer = 2;
            p.fumes = new[] { InkFx.Fumes(mech.Nozzles[0]), InkFx.Fumes(mech.Nozzles[1]) };
            return p;
        }

        PilotInput ReadInput()
        {
            if (InputOverride) return Override;
            var i = new PilotInput();
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k != null)
            {
                i.move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                i.charge = k.eKey.isPressed;
                i.jet = k.spaceKey.wasPressedThisFrame;
                if (k.tabKey.wasPressedThisFrame) NetsightOn = !NetsightOn;
                if (k.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            }
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
                i.look = Cursor.lockState == CursorLockMode.Locked ? m.delta.ReadValue() : Vector2.zero;
                i.fire = m.leftButton.isPressed;
                i.ads = m.rightButton.isPressed;
            }
            return i;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var input = ReadInput();

            Netsight = Mathf.MoveTowards(Netsight, NetsightOn ? 1f : 0f, 2.5f * dt);
            Ads = Mathf.MoveTowards(Ads, input.ads && !NetsightOn ? 1f : 0f, 6f * dt);
            if (!NetsightOn)
            {
                float sens = Mathf.Lerp(0.12f, 0.06f, Ads);
                CamYaw += input.look.x * sens;
                CamPitch = Mathf.Clamp(CamPitch - input.look.y * sens, -30f, 40f);
            }

            // legs: move relative to the camera's heading
            var heading = Quaternion.Euler(0, CamYaw, 0);
            var wish = heading * new Vector3(input.move.x, 0, input.move.y);
            if (wish.sqrMagnitude > 1) wish.Normalize();
            float topSpeed = Mathf.Lerp(6.5f, 3.5f, Ads) * (ChargeTime >= 0 ? 0.6f : 1f);
            var flat = new Vector3(velocity.x, 0, velocity.z);
            float accel = Body.isGrounded ? 18f : 5f;
            flat = Vector3.MoveTowards(flat, wish * topSpeed, accel * dt);

            // jump-jets: an upward kick and a dash along the move direction (or the aim), with fumes
            jetCd -= dt;
            if (input.jet && jetCd <= 0f)
            {
                var dir = wish.sqrMagnitude > 0.01f ? wish.normalized : heading * Vector3.forward;
                vy = 10.5f;
                flat += dir * 9f;
                jetTime = 0.6f;
                jetCd = 1.2f;
                Heat = Mathf.Min(1f, Heat + 0.12f);
                shake = Mathf.Max(shake, 0.25f);
            }
            jetTime -= dt;
            bool jetting = jetTime > 0f;
            foreach (var f in fumes) { var em = f.emission; em.rateOverTime = jetting ? 140f : (Body.isGrounded ? 0f : 12f); }

            vy -= (jetting ? 9f : 26f) * dt;
            if (Body.isGrounded && vy < 0) vy = -2f;
            velocity = new Vector3(flat.x, vy, flat.z);
            Body.Move(velocity * dt);
            if (Body.isGrounded && flat.magnitude > topSpeed + 0.1f) flat = Vector3.MoveTowards(flat, wish * topSpeed, 30f * dt);
            velocity.x = flat.x; velocity.z = flat.z;

            if (!FreeCam) UpdateCamera(dt);
            if (!FreeCam) Aim();
            Weapons(input, dt);

            Mech.velocity = velocity;
            Mech.grounded = Body.isGrounded;
            Mech.jetting = jetting;

            ComboTimer -= dt;
            if (ComboTimer <= 0f) Combo = 0;
            ComboPop = Mathf.MoveTowards(ComboPop, 0f, 3f * dt);
            PerfectPop = Mathf.MoveTowards(PerfectPop, 0f, 1.4f * dt);
        }

        void UpdateCamera(float dt)
        {
            shake = Mathf.MoveTowards(shake, 0f, 2f * dt);
            var pivot = transform.position + Vector3.up * 3.1f;
            var rot = Quaternion.Euler(CamPitch, CamYaw, 0);
            var shoulder = Vector3.Lerp(new Vector3(2.7f, 0.5f, -5.9f), new Vector3(2.9f, 0.55f, -3.9f), Ads);
            var pos = pivot + rot * shoulder;
            // pull in if a wall is between the mech and the camera
            var dir = pos - pivot;
            if (Physics.SphereCast(pivot, 0.3f, dir.normalized, out var hit, dir.magnitude, Mask, QueryTriggerInteraction.Ignore) && hit.transform != transform)
                pos = pivot + dir.normalized * Mathf.Max(1.5f, hit.distance - 0.2f);
            float fov = Mathf.Lerp(58f, 36f, Ads);

            // Netsight: a high, near-isometric overview
            float n = Mathf.SmoothStep(0f, 1f, Netsight);
            var netRot = Quaternion.Euler(58f, CamYaw + 35f, 0);
            var netPos = transform.position + new Vector3(0, 0, 14f) - netRot * Vector3.forward * 150f;
            pos = Vector3.Lerp(pos, netPos, n);
            rot = Quaternion.Slerp(rot, netRot, n);
            fov = Mathf.Lerp(fov, 30f, n);

            pos += Random.insideUnitSphere * shake * 0.25f;
            Cam.transform.SetPositionAndRotation(pos, rot);
            Cam.fieldOfView = fov;
        }

        void Aim()
        {
            var ray = new Ray(Cam.transform.position, Cam.transform.forward);
            if (Netsight > 0.5f) ray = new Ray(transform.position + Vector3.up * 3f, Quaternion.Euler(0, CamYaw, 0) * Vector3.forward);
            float best = 220f;
            if (Physics.Raycast(ray, out var hit, best, Mask, QueryTriggerInteraction.Ignore) && hit.distance > 2f) best = hit.distance;
            foreach (var d in Dummy.All)
                if (RaySphere(ray, d.Centre, d.Radius, out float dist) && dist < best && dist > 2f) best = dist;
            AimPoint = ray.GetPoint(best);
            var from = Mech.TorsoPitch.position;
            var to = AimPoint - from;
            Mech.aimYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            Mech.aimPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        }

        public static bool RaySphere(Ray r, Vector3 c, float radius, out float dist)
        {
            var oc = r.origin - c;
            float b = Vector3.Dot(oc, r.direction);
            float disc = b * b - (oc.sqrMagnitude - radius * radius);
            dist = disc < 0 ? 0 : -b - Mathf.Sqrt(disc);
            return disc >= 0 && dist > 0;
        }

        void Weapons(PilotInput input, float dt)
        {
            // minigun
            fireCd -= dt;
            if (Heat >= 1f) Overheated = true;
            if (Overheated && Heat < 0.4f) Overheated = false;
            bool firing = input.fire && !Overheated && Netsight < 0.5f;
            Mech.firing = firing;
            if (firing && fireCd <= 0f)
            {
                fireCd = 0.065f;
                Heat = Mathf.Min(1f, Heat + 0.011f);
                Shoot();
            }
            if (!firing) Heat = Mathf.Max(0f, Heat - (Overheated ? 0.35f : 0.22f) * dt);

            // pile bunker: hold to wind up, release on the ring
            if (input.charge && Netsight < 0.5f)
            {
                if (ChargeTime < 0f) ChargeTime = 0f;
                ChargeTime += dt;
                if (ChargeTime > ChargeFull + 0.5f) ChargeTime = -1f; // held too long: the charge vents
            }
            else if (ChargeTime >= 0f)
            {
                Strike(IsPerfect(ChargeTime));
                ChargeTime = -1f;
            }
            Mech.charge = ChargeTime >= 0f ? Mathf.Clamp01(ChargeTime / ChargeFull) : Mathf.MoveTowards(Mech.charge, 0f, 6f * dt);
            strikeT = Mathf.MoveTowards(strikeT, 0f, dt / 0.4f);
            Mech.strike = strikeT;
        }

        void Shoot()
        {
            var from = Mech.Muzzle.position;
            var dir = (AimPoint - from).normalized;
            dir = Quaternion.Euler(Random.Range(-1f, 1f), Random.Range(-1.2f, 1.2f), 0) * dir;
            var ray = new Ray(from, dir);
            float best = 200f;
            Vector3 normal = -dir;
            Dummy hitDummy = null;
            if (Physics.Raycast(ray, out var hit, best, Mask, QueryTriggerInteraction.Ignore)) { best = hit.distance; normal = hit.normal; }
            foreach (var d in Dummy.All)
                if (RaySphere(ray, d.Centre, d.Radius, out float dist) && dist < best) { best = dist; hitDummy = d; normal = (ray.GetPoint(dist) - d.Centre).normalized; }
            var end = ray.GetPoint(best);
            InkFx.I.Tracer(from + dir * 0.3f, end, Ink.Hex("ffd9a8"));
            InkFx.I.Burst(from + dir * 0.2f, dir, Ink.Hex("ffe6b0"), 2, 0.5f, 2f);
            InkFx.I.Burst(end, normal, hitDummy != null ? Ink.Pink : Ink.Hex("f2e8d0"), hitDummy != null ? 3 : 2, 0.35f, 4f);
            Mech.Kick();
            if (hitDummy != null)
            {
                hitDummy.Hit(dir, 0.35f);
                hitStreak += 1f;
                if (hitStreak >= 14f) { hitStreak = 0f; AddCombo(1); }
            }
        }

        void Strike(bool perfect)
        {
            strikeT = 1f;
            shake = Mathf.Max(shake, perfect ? 0.9f : 0.5f);
            var tip = Mech.LanceTip.position + Mech.TorsoYaw.forward * 1.2f;
            InkFx.I.Burst(tip, Mech.TorsoYaw.forward, Ink.Pink, perfect ? 26 : 12, perfect ? 1.0f : 0.7f, perfect ? 9f : 6f);
            InkFx.I.Burst(tip, Vector3.up, Ink.Cream, perfect ? 14 : 6, 0.8f, 6f);
            bool any = false;
            var fwd = Mech.TorsoYaw.forward;
            foreach (var d in Dummy.All)
            {
                var to = d.Centre - Mech.TorsoYaw.position;
                if (to.magnitude < 6.5f && Vector3.Dot(to.normalized, fwd) > 0.4f)
                {
                    d.Hit(to, perfect ? 7f : 3.5f);
                    any = true;
                }
            }
            if (perfect) PerfectPop = 1f;
            if (any || perfect) AddCombo(perfect ? 2 : 1);
        }

        public void AddCombo(int n)
        {
            Combo += n;
            ComboTimer = 4f;
            ComboPop = 1f;
        }

        public void Teleport(Vector3 pos, float yaw)
        {
            Body.enabled = false;
            transform.position = pos;
            Body.enabled = true;
            CamYaw = yaw;
            velocity = Vector3.zero;
            vy = 0f;
        }

        /// Demo hook: fire the jets immediately (for captures).
        public void ForceJet(Vector3 dir)
        {
            vy = 10.5f;
            velocity += dir * 9f;
            jetTime = 0.6f;
            jetCd = 1.2f;
        }
    }
}
