using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // One Orb_01 riot drone (GDD: Enemies, the Riot drone; First shots): hovers about 8 m over Bell-E, keeps 18 to 26 m off, strafes,
    // holds still for a 0.45 s tell, then fires one orb (SoDrones.Fire) every 1.7 s while it sees her within 40 m.
    // Health 60. Keeps 2.5 m from other drones. Holds fire for 4 s after it arrives. Hit by Bell-E's weapons through Hit().
    public class SoDrone : MonoBehaviour
    {
        public const int Layer = 30;                 // its own layer: Bell-E's shots hit it, its line of sight and sweeps pass it, the mech ignores it
        public static readonly List<SoDrone> All = new List<SoDrone>();
        static float lastTell = -9f;                  // squad rule: no two wind-ups closer than 0.2 s

        public float Health = 60f, Max = 60f;
        public float Hover = 8f, Speed = 11f, Engage = 40f, Near = 18f, Far = 26f, Tell = 0.45f, FireEvery = 1.7f, Keep = 2.5f, HoldFire = 4f;
        public bool Response;                          // from a splice's burst: not counted by the stream's cap
        // Relay guards (R-4): asleep on its post until SoDrones wakes it, then it hunts like any drone; it flies home when SoDrones puts it back to sleep.
        public bool Guard, Asleep, Marked;
        public Vector3 Post;
        public float FarT;                             // seconds more than 120 m from the pilot (a response unit drops in again after 10 s)
        public bool Dead { get; private set; }
        public Vector3 LockPoint { get { var c = GetComponentInChildren<Collider>(); return c ? c.bounds.center : transform.position + Vector3.up; } }   // B-1: where a lock aims
        public bool Lifting { get; private set; }      // the stream stopped: flying up, paying nothing, gone in 2 s
        float liftT;
        public Animator Anim;
        public float ModelYaw;

        Renderer[] rends;
        MaterialPropertyBlock mpb;
        Vector3 vel;
        float wobT, wobAmp, humT;
        Vector3 wobAxis;
        Transform model;
        float orbit = 1f, orbitT, holdUntil, fireCd, tellT = -1f, flash, hitT, groundT, groundY = float.NaN, losT, glow;
        bool los, combat;
        float deathT, toIdleAt = -1f, combatT, spin;
        // Orb_01 clips (the pack has 12, no death, attack or separate idle clip): IdleFlyNormal (hover and fly, 2 s loop), IdleFlyCombat (hover with
        // guns up), FlyNormalToFlyCombat and IdleFlyCombatToFlyNormal (2 s one-shots), GetHit{Front,Back,Left,Right}{Normal,Combat} (0.67 s, picked by
        // the side the hit came from and the stance). The 0.45 s fire tell has no clip: it is the pink glow and the stance. The death is the combat
        // hit clip plus a 0.5 s tumble and fall, then the pop.
        void StanceUp() { if (combat) return; combat = true; combatT = Time.time; Play("FlyNormalToFlyCombat", 0.15f); toIdleAt = Time.time + 2f; }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Setup(Animator anim, float modelYaw)
        {
            Anim = anim; ModelYaw = modelYaw; model = anim ? anim.transform : null;
            rends = GetComponentsInChildren<Renderer>(true);
            mpb = new MaterialPropertyBlock();
            holdUntil = Time.time + HoldFire;
            fireCd = Random.Range(0.3f, FireEvery);
            orbit = Random.value < 0.5f ? -1f : 1f; orbitT = Random.Range(1f, 3f);
            groundY = float.NaN;
            Play("IdleFlyNormal", 0f);
        }

        void Play(string state, float fade)
        {
            if (!Anim || !Anim.isActiveAndEnabled) return;
            int h = Animator.StringToHash(state);
            if (Anim.HasState(0, h)) Anim.CrossFadeInFixedTime(h, fade, 0);
        }

        // Called by Bell-E's saw, rockets and artillery. Returns true when this hit killed it.
        public bool Hit(float dmg, Vector3 at, Vector3 push)
        {
            if (Dead) return false;
            Wake();
            Health -= dmg; flash = 0.14f;
            // knockback: the push Bell-E's weapon gave, at least 3 m/s away from the hit, at most 10; the hit side tips it over for 0.45 s
            var kick = new Vector3(push.x, push.y * 0.3f, push.z) * 0.5f;
            var away = transform.position - at; away.y = 0f;
            if (kick.sqrMagnitude < 9f) kick = (away.sqrMagnitude > 0.01f ? away.normalized : transform.forward) * 3f + Vector3.up * 0.5f;
            vel += Vector3.ClampMagnitude(kick, 10f);
            wobAxis = Vector3.Cross(Vector3.up, new Vector3(kick.x, 0f, kick.z)).normalized; wobAmp = Mathf.Clamp(8f + dmg * 0.3f, 8f, 22f); wobT = 0.45f;
            var fx = SoDroneFx.Get(); fx.Hit(at, kick, dmg); SoDroneFx.Hum(this, -1f);
            var l = transform.InverseTransformPoint(at); l.y = 0f;
            string side = Mathf.Abs(l.z) > Mathf.Abs(l.x) ? (l.z >= 0f ? "Front" : "Back") : (l.x >= 0f ? "Right" : "Left");
            Play("GetHit" + side + (combat ? "Combat" : "Normal"), 0.05f);
            hitT = 0.7f; toIdleAt = -1f;
            if (Health <= 0f) { Die(); SoDroneFx.HitStop(0.05f); return true; }
            return false;
        }

        public void Wake() { if (!Asleep) return; Asleep = false; holdUntil = Time.time + 0.8f; }

        public void LiftOff()
        {
            if (Dead || Lifting) return;
            Lifting = true; liftT = 2f; All.Remove(this);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
        }

        public void Die()
        {
            if (Dead) return;
            Dead = true; deathT = 0.5f; spin = Random.Range(-540f, 540f); flash = 0.5f;
            All.Remove(this);
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            Play("GetHitFrontCombat", 0.03f);
            vel.y = Mathf.Max(vel.y, 2f);
        }

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            float dt = Time.deltaTime;
            if (Dead)
            {
                deathT -= dt; vel.y -= 25f * dt; flash -= dt; ApplyLook(); TickWobble(dt);
                transform.position += vel * dt; transform.Rotate(0f, spin * dt, 300f * dt, Space.Self);
                if (deathT <= 0f) { SoDrones.Instance?.Pop(transform.position, false); SoDroneFx.Get().Death(transform.position, vel); Destroy(gameObject); }
                return;
            }
            if (Lifting) { liftT -= dt; transform.position += Vector3.up * 30f * dt; if (liftT <= 0f) Destroy(gameObject); return; }
            var d = SoDrones.Instance;
            var mech = d ? d.Mech : null;
            if (!mech) return;
            if (Asleep)
            {
                // on its post: hover and bob, turn slowly toward the mech, no fire; flies home when put back to sleep
                var home = Post + Vector3.up * Mathf.Sin(Time.time * 1.3f + GetHashCode()) * 0.35f;
                var toHome = home - transform.position;
                vel = Vector3.Lerp(vel, Vector3.ClampMagnitude(toHome * 1.5f, Speed * 2f), 1f - Mathf.Exp(-3f * dt));
                transform.position += vel * dt;
                var look = mech.transform.position - transform.position; look.y = 0f;
                if (look.sqrMagnitude > 1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look) * Quaternion.Euler(0f, ModelYaw, 0f), 1f - Mathf.Exp(-1.5f * dt));
                tellT = -1f; glow = 0f;
                return;
            }
            var tgt = mech.transform.position + Vector3.up * 2.2f;
            var to = tgt - transform.position;
            var flat = new Vector3(to.x, 0f, to.z);
            float dist = flat.magnitude;
            var dir = dist > 0.01f ? flat / dist : transform.forward;
            bool playerDown = SoHealth.Player && SoHealth.Player.Down;
            var tellStarted = tellT >= 0f;

            // line of sight, a few times a second
            losT -= dt;
            if (losT <= 0f) { losT = 0.15f; los = !Physics.Linecast(transform.position, tgt, SoDrones.LevelMask, QueryTriggerInteraction.Ignore); }

            // ground under it, to clear roofs
            groundT -= dt;
            if (groundT <= 0f)
            {
                groundT = 0.25f;
                groundY = Physics.Raycast(transform.position + Vector3.up * 60f, Vector3.down, out var gh, 200f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore) ? gh.point.y : float.NaN;
            }

            // horizontal wish
            orbitT -= dt;
            if (orbitT <= 0f) { orbitT = Random.Range(2.5f, 5f); orbit = -orbit; }
            Vector3 wish = Vector3.zero;
            float speed = Speed * (dist > 40f ? 2f : 1f);   // catch-up: a stray more than 40 m off moves at double speed
            if (!playerDown)
            {
                var side = Vector3.Cross(Vector3.up, dir) * orbit;
                if (dist > Far || !los) wish = dir * speed + side * 0.25f * Speed;
                else if (dist < Near) wish = -dir * Speed * 0.8f + side * 0.5f * Speed;
                else wish = side * 0.6f * Speed;
            }
            else wish = transform.right * Speed * 0.2f;
            // keep 2.5 m from the others
            foreach (var o in All)
            {
                if (o == this || !o) continue;
                var away = transform.position - o.transform.position; away.y = 0f;
                float m = away.magnitude;
                if (m < Keep) wish += (m > 0.05f ? away / m : Vector3.right) * Speed * (1f - m / Keep) * 1.5f;
            }
            if (tellStarted) wish *= 0.1f;
            vel.x = Mathf.Lerp(vel.x, wish.x, 1f - Mathf.Exp(-3f * dt));
            vel.z = Mathf.Lerp(vel.z, wish.z, 1f - Mathf.Exp(-3f * dt));

            // altitude: about 8 m over Bell-E, never lower than 5 m over what is under it, and over any wall in its way
            float want = mech.transform.position.y + Hover;
            if (!float.IsNaN(groundY)) want = Mathf.Max(want, groundY + 5f);
            var hv = new Vector3(vel.x, 0f, vel.z);
            if (hv.sqrMagnitude > 1f && Physics.SphereCast(transform.position, 1f, hv.normalized, out var wall, hv.magnitude * 0.6f + 2f, SoDrones.LevelMask, QueryTriggerInteraction.Ignore))
            {
                want = Mathf.Max(want, wall.collider.bounds.max.y + 3f);
                if (transform.position.y < wall.collider.bounds.max.y) { var n = wall.normal; n.y = 0f; if (n.sqrMagnitude > 0.01f) hv -= Vector3.Project(hv, n.normalized) * 0.9f; vel.x = hv.x; vel.z = hv.z; }
            }
            vel.y = Mathf.Lerp(vel.y, Mathf.Clamp((want - transform.position.y) * 1.6f, -7f, 12f) + Mathf.Sin(Time.time * 2f + GetHashCode()) * 0.4f, 1f - Mathf.Exp(-3f * dt));
            transform.position += vel * dt;

            // face Bell-E
            if (dist > 0.1f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir) * Quaternion.Euler(0f, ModelYaw, 0f), 1f - Mathf.Exp(-6f * dt));

            // firing: wind-up, orb, repeat
            fireCd -= dt;
            if (tellStarted)
            {
                tellT += dt; glow = Mathf.Clamp01(tellT / Tell); glow *= glow;   // ramps late: the last 0.2 s is the readable part
                SoDroneFx.Get().Charge(transform.position + dir * 0.8f, glow, dt); SoDroneFx.Hum(this, glow);
                if (tellT >= Tell)
                {
                    tellT = -1f; glow = 0f; fireCd = FireEvery;
                    if (!playerDown) d.Fire(this, transform.position + dir * 0.8f, mech.transform.position + Vector3.up * 2.2f, mech.Velocity);
                }
            }
            else if (!playerDown && los && dist <= Engage && Time.time >= holdUntil && fireCd <= 0f && Time.time - lastTell >= 0.2f)
            {
                lastTell = Time.time; tellT = 0f;
                StanceUp();
            }
            if (combat && tellT < 0f && Time.time - combatT > 3f && (dist > Engage + 5f || playerDown)) { combat = false; Play("IdleFlyCombatToFlyNormal", 0.2f); toIdleAt = Time.time + 2f; }
            if (hitT > 0f)
            {
                hitT -= dt;
                if (hitT <= 0f) { if (!combat) StanceUp(); else Play("IdleFlyCombat", 0.15f); }   // shot at: weapons up
            }
            else if (toIdleAt > 0f && Time.time >= toIdleAt) { toIdleAt = -1f; Play(combat ? "IdleFlyCombat" : "IdleFlyNormal", 0.15f); }

            flash -= dt;
            ApplyLook(); TickWobble(dt);
        }

        // hit flash (white-pink pulse that fades) over the tell glow, by property block: no material copies
        void ApplyLook()
        {
            if (rends == null) return;
            float f = Mathf.Clamp01(flash / 0.14f); f *= f;
            var em = Color.Lerp(new Color(1f, 0.2f, 0.55f) * (1.5f + 4.5f * glow) * glow, Color.Lerp(new Color(1f, 0.35f, 0.7f), Color.white, f) * 3.5f, f);
            mpb.SetColor("_EmissionColor", em);
            // the pack's emission map only lights its lenses, so the whole-body pulse rides on an over-bright base colour (HDR, > 1)
            mpb.SetColor("_BaseColor", Color.Lerp(Color.Lerp(Color.white, new Color(1.6f, 0.6f, 1f), glow), new Color(3.2f, 2.6f, 3f), f));
            foreach (var r in rends) if (r) r.SetPropertyBlock(mpb);
        }

        // a damped tip over from the hit side, on the model so it does not fight the facing slerp
        void TickWobble(float dt)
        {
            if (!model) return;
            if (wobT > 0f)
            {
                wobT = Mathf.Max(0f, wobT - dt);
                float t = 0.45f - wobT;
                float a = wobAmp * Mathf.Exp(-7f * t) * Mathf.Sin(t * 30f);
                model.localRotation = Quaternion.AngleAxis(a, transform.InverseTransformDirection(wobAxis));
            }
            else if (model.localRotation != Quaternion.identity) model.localRotation = Quaternion.identity;
        }
    }
}
