using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NetPoc
{
    /// One player's mech. The owner moves it and aims it (an owner-authority NetworkTransform carries the body);
    /// shots go to the host, which decides hits and plays the tracer on every screen.
    [RequireComponent(typeof(CharacterController))]
    public class NetMech : NetworkBehaviour
    {
        public static NetMech Local { get; private set; }
        public static readonly System.Collections.Generic.List<NetMech> All = new System.Collections.Generic.List<NetMech>();

        readonly NetworkVariable<float> turretYaw = new NetworkVariable<float>(0f,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public int Slot => OwnerClientId == NetworkManager.ServerClientId ? 0 : 1;
        public Vector3 Velocity { get; private set; }
        public const float RigScale = 1.6f;
        public Transform Turret, Muzzle;
        Transform rig, hull, legL, legR;
        Renderer[] painted;
        CharacterController cc;
        float cooldown, stride, autoT;
        Vector3 lastPos, aimPoint;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            // Mechs sit on Ignore Raycast: shots pass through partners (no friendly fire, GDD co-op) and never
            // depend on whether this copy has the other mech's controller enabled.
            gameObject.layer = 2;
            cc.height = 3.2f * RigScale;
            cc.radius = 1.1f * RigScale;
            cc.center = new Vector3(0f, 1.6f * RigScale, 0f);
            BuildBody();
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            name = "Mech " + NetPocRules.SlotName(Slot);
            var (r, g, b) = NetPocRules.SlotColour(Slot);
            foreach (var rend in painted) rend.material.color = new Color(r, g, b);
            cc.enabled = IsOwner;
            if (IsOwner)
            {
                Local = this;
                var (x, z) = NetPocRules.SpawnPoint(Slot);
                cc.enabled = false;
                transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.identity);
                cc.enabled = true;
            }
            lastPos = transform.position;
            Debug.Log($"NETPOC mech spawned slot={Slot} owner={OwnerClientId} local={IsOwner}");
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            if (Local == this) Local = null;
        }

        void BuildBody()
        {
            var boot = NetPocBoot.I;
            Transform Part(string n, PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, bool paint)
            {
                var go = GameObject.CreatePrimitive(t);
                go.name = n;
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.localPosition = pos;
                go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = paint ? boot.Paint : boot.Gunmetal;
                return go.transform;
            }

            rig = new GameObject("Rig").transform;
            rig.SetParent(transform, false);
            rig.localScale = Vector3.one * RigScale;
            hull = new GameObject("Hull").transform;
            hull.SetParent(rig, false);
            hull.localPosition = new Vector3(0f, 2.1f, 0f);
            var paint = new System.Collections.Generic.List<Renderer>();
            paint.Add(Part("Body", PrimitiveType.Cube, hull, Vector3.zero, new Vector3(2.2f, 1.2f, 1.8f), true).GetComponent<Renderer>());
            Part("Belly", PrimitiveType.Cube, hull, new Vector3(0f, -0.55f, 0f), new Vector3(1.6f, 0.3f, 1.3f), false);
            Part("Pack", PrimitiveType.Cube, hull, new Vector3(0f, 0.2f, -1.05f), new Vector3(1.4f, 0.9f, 0.4f), false);
            legL = Part("LegL", PrimitiveType.Cube, rig, new Vector3(-0.8f, 0.8f, 0f), new Vector3(0.5f, 1.6f, 0.7f), false);
            legR = Part("LegR", PrimitiveType.Cube, rig, new Vector3(0.8f, 0.8f, 0f), new Vector3(0.5f, 1.6f, 0.7f), false);
            paint.Add(Part("FootL", PrimitiveType.Cube, legL, new Vector3(0f, -0.48f, 0.25f), new Vector3(1.3f, 0.12f, 1.6f), true).GetComponent<Renderer>());
            paint.Add(Part("FootR", PrimitiveType.Cube, legR, new Vector3(0f, -0.48f, 0.25f), new Vector3(1.3f, 0.12f, 1.6f), true).GetComponent<Renderer>());

            Turret = new GameObject("Turret").transform;
            Turret.SetParent(hull, false);
            Turret.localPosition = new Vector3(0f, 1.0f, 0f);
            Part("Cab", PrimitiveType.Cube, Turret, Vector3.zero, new Vector3(1.3f, 0.7f, 1.3f), false);
            paint.Add(Part("Visor", PrimitiveType.Cube, Turret, new Vector3(0f, 0.08f, 0.62f), new Vector3(1.0f, 0.22f, 0.12f), true).GetComponent<Renderer>());
            var gun = Part("Gun", PrimitiveType.Cylinder, Turret, new Vector3(0.75f, -0.1f, 1.0f), new Vector3(0.32f, 0.9f, 0.32f), false);
            gun.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(Turret, false);
            Muzzle.localPosition = new Vector3(0.75f, -0.1f, 1.95f);
            painted = paint.ToArray();
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) OwnerUpdate();
            Turret.rotation = Quaternion.Euler(0f, turretYaw.Value, 0f);

            // Walk cycle from how far the body moved this frame, so it plays the same on both screens.
            var step = transform.position - lastPos;
            step.y = 0f;
            Velocity = Time.deltaTime > 0f ? step / Time.deltaTime : Vector3.zero;
            lastPos = transform.position;
            var speed = Velocity.magnitude;
            stride += speed * Time.deltaTime * 1.4f;
            var swing = Mathf.Sin(stride) * Mathf.Clamp01(speed / NetPocRules.MechSpeed) * 28f;
            legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
            legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            hull.localPosition = new Vector3(0f, 2.1f + Mathf.Abs(Mathf.Cos(stride)) * 0.12f * Mathf.Clamp01(speed / 3f), 0f);
        }

        void OwnerUpdate()
        {
            var boot = NetPocBoot.I;
            Vector2 move = Vector2.zero;
            Vector3? aimAt = null;
            var fire = false;

            if (boot.Autopilot)
            {
                autoT += Time.deltaTime;
                var phase = autoT * 0.6f + Slot * Mathf.PI;
                move = new Vector2(Mathf.Cos(phase), Mathf.Sin(phase * 2f) * 0.6f);
                var target = boot.NearestPylon(transform.position);
                if (target.HasValue) { aimAt = target.Value; fire = true; }
            }
            else if (!boot.Hud.TypingInMenu)
            {
                var kb = Keyboard.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed) move.y += 1f;
                    if (kb.sKey.isPressed) move.y -= 1f;
                    if (kb.dKey.isPressed) move.x += 1f;
                    if (kb.aKey.isPressed) move.x -= 1f;
                }
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    // A pylon under the cursor is the target; otherwise aim where the cursor meets gun height, so a
                    // click beside a tall pylon doesn't land on the ground behind it.
                    var ray = boot.Cam.ScreenPointToRay(mouse.position.ReadValue());
                    if (Physics.Raycast(ray, out var under, 400f) && under.collider.GetComponentInParent<PylonTag>() != null)
                        aimAt = under.collider.transform.position + Vector3.up * NetPocBoot.PylonHalf;
                    else if (new Plane(Vector3.up, new Vector3(0f, Muzzle.position.y, 0f)).Raycast(ray, out var t)) aimAt = ray.GetPoint(t);
                    fire |= mouse.leftButton.isPressed && !boot.Hud.MouseOverPanel;
                }
                var pad = Gamepad.current;
                if (pad != null)
                {
                    var ls = pad.leftStick.ReadValue();
                    if (ls.sqrMagnitude > 0.04f) move = ls;
                    var rs = pad.rightStick.ReadValue();
                    if (rs.sqrMagnitude > 0.1f) aimAt = transform.position + boot.CamRelative(rs) * 10f;
                    fire |= pad.rightTrigger.isPressed;
                }
            }

            var dir = boot.CamRelative(Vector2.ClampMagnitude(move, 1f));
            cc.Move((dir * NetPocRules.MechSpeed + Vector3.down * 9.8f) * Time.deltaTime);
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 360f * Time.deltaTime);
            var p = transform.position;
            if (Mathf.Abs(p.y) > 0.01f) { cc.enabled = false; transform.position = new Vector3(p.x, 0f, p.z); cc.enabled = true; }

            if (aimAt.HasValue)
            {
                var flat = aimAt.Value - transform.position;
                flat.y = 0f;
                if (flat.sqrMagnitude > 0.25f)
                {
                    turretYaw.Value = Quaternion.LookRotation(flat).eulerAngles.y;
                    aimPoint = aimAt.Value;
                }
            }

            cooldown -= Time.deltaTime;
            if (fire && cooldown <= 0f)
            {
                cooldown = NetPocRules.FireCooldown;
                // The gun sits off the turret's centre line, so the shot converges on the aim point instead of
                // flying parallel to the turret (which missed thin targets by the gun's offset).
                var fwd = Quaternion.Euler(0f, turretYaw.Value, 0f) * Vector3.forward;
                var toAim = aimPoint - Muzzle.position;
                toAim.y = 0f;
                if (toAim.sqrMagnitude > 4f && Vector3.Dot(toAim.normalized, fwd) > 0.7f) fwd = toAim.normalized;
                FireRpc(Muzzle.position, fwd);
            }
        }

        [Rpc(SendTo.Server)]
        void FireRpc(Vector3 from, Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            dir.Normalize();
            var to = from + dir * NetPocRules.ShotRange;
            var hitPylon = -1;
            if (Physics.Raycast(from, dir, out var hit, NetPocRules.ShotRange))
            {
                to = hit.point;
                var tag = hit.collider.GetComponentInParent<PylonTag>();
                if (tag != null && NetMatch.I.Hp(tag.Index) > 0) hitPylon = tag.Index;
            }
            if (hitPylon >= 0) NetMatch.I.ServerHit(hitPylon, NetPocRules.ShotDamage);
            ShotRpc(from, to, hitPylon >= 0);
        }

        [Rpc(SendTo.Everyone)]
        void ShotRpc(Vector3 from, Vector3 to, bool hitPylon)
        {
            var (r, g, b) = NetPocRules.SlotColour(Slot);
            NetPocBoot.I.Tracer(from, to, new Color(r, g, b), hitPylon);
        }
    }

    /// Marks a pylon's collider so the host can tell which pylon a shot hit.
    public class PylonTag : MonoBehaviour
    {
        public int Index;
    }
}
