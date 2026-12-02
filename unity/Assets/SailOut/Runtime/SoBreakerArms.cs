using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Anything the Breaker's arms can hurt that is not a SoDrone or a SoTarget (the boss implements this; SoDrone and SoTarget are handled directly).
    public interface ISoHittable
    {
        bool HitAlive { get; }
        // dmg is final damage (grade and combo already applied); push is a world velocity for the knockback; stagger seconds (a Perfect heavy).
        void HitBy(float dmg, Vector3 at, Vector3 push, float stagger);
    }

    // U-2: the Breaker's GDD starter kit on SailOut's mech: the minigun (LMB, real time, 3.2 heat a shot at 11 shots a second, 20 heat a second drain,
    // overheat at 100 locks the mech 3 s) and the pile-bunker on the timing ring (RMB; ATB 6 s; Perfect 1.0 +- 0.086 x2, Good +- 0.31 x1, Miss x0.5, auto Miss
    // at 1.31 s; knockback 19 / 6 / 0 m; a Miss retracts it 1.5 s; Perfect staggers 1.5 s; 28 heat). Combo x1..x4. Only active while the frame is the Breaker.
    // Views (SoGameHud) read the public state; this owns no UI.
    public class SoBreakerArms : MonoBehaviour
    {
        public static SoBreakerArms Instance { get; private set; }

        // ---- GDD numbers (Hardlight HlTune; heat in 0..100 inside, 0..1 outside)
        public const float GunRate = 11f, GunDmg = 4f, GunSpread = 0.045f, GunHeat = 3.2f, GunRange = 220f;
        public const float HeatDrain = 20f, OverheatLock = 3f;
        public const float PileDmg = 45f, PileHeat = 28f, PileReach = 8f, PileCone = 0.55f, PileRetract = 1.5f, PileStun = 1.5f, AtbTime = 6f;
        public const float KnockPerfect = 19f, KnockGood = 6f, KnockTime = 0.3f;
        public const float ComboDecay = 16f, ComboStill = 2f;
        public static readonly int Mask = ~(1 << 2);   // everything but Ignore Raycast, where the mech sits

        public SoMech Mech;
        public string LightName => "Minigun";
        public string HeavyName => "Pile-bunker";
        public bool Active => SoFrames.Instance && SoFrames.Instance.Current == SoFrame.Breaker;

        public float Heat => heat / 100f;                     // 0..1
        public bool Overheated => lockout > 0f;
        public float LockoutLeft => Mathf.Max(0f, lockout);
        public float Atb => atb;                              // 0..1
        public bool RingActive { get; private set; }
        public float RingT { get; private set; }              // seconds since the press
        public SoGrade LastGrade { get; private set; }
        public float GradeT { get; private set; } = 99f;      // seconds since the last release (the stamp)
        public float RetractLeft => Mathf.Max(0f, retract);
        public int Combo { get; private set; } = 1;
        public bool Firing { get; private set; }              // the light gun fired this frame
        public float Strike => Mathf.Clamp01(strikeT / 0.4f); // 1 at the strike, decays (the Breaker view's lance)
        public int Seq { get; private set; }                  // counts presses, releases and cancels
        public event System.Action<SoGrade, int> OnRelease;   // grade, targets hit

        // test seam (see SoBellE): TestLight holds the minigun; TestPress is one frame; TestHold holds RMB until RingT reaches TestReleaseAt
        [System.NonSerialized] public bool TestLight, TestPress, TestHold; [System.NonSerialized] public float TestReleaseAt;
        [System.NonSerialized] public string LastRay; [System.NonSerialized] public int LastHits, LastOverlap; [System.NonSerialized] public float LastDamage;

        float heat, lockout, atb, retract, shotCd, strikeT, comboT;
        bool wasLocked, wasActive;
        readonly Vector3[] trail = new Vector3[12]; float trailT; int trailAt;
        AudioSource src; AudioClip shot, lockOn, tick, chime, thunk, overheat, ready;
        readonly List<Tracer> tracers = new List<Tracer>(); Material tracerMat; int tracerAt;
        class Tracer { public LineRenderer L; public float T; }
        readonly Collider[] overlap = new Collider[512];
        readonly HashSet<object> hitOnce = new HashSet<object>();
        bool atbWasFull;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            if (!Mech) Mech = GetComponent<SoMech>();
            src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0f; src.playOnAwake = false;
            shot = Tone(0.05f, 260f, 180f, 0.35f, 30f); lockOn = Tone(0.18f, 880f, 1320f, 0.35f, 14f); tick = Tone(0.07f, 1500f, 1500f, 0.2f, 40f);
            chime = Tone(0.5f, 1320f, 1980f, 0.5f, 5f); thunk = Tone(0.16f, 110f, 55f, 0.6f, 14f); overheat = Tone(0.5f, 700f, 120f, 0.5f, 5f); ready = Tone(0.1f, 1000f, 1400f, 0.2f, 20f);
            tracerMat = new Material(Shader.Find("Sprites/Default"));
            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject("breaker tracer"); go.SetActive(false);
                var l = go.AddComponent<LineRenderer>(); l.positionCount = 2; l.widthMultiplier = 0.12f; l.sharedMaterial = tracerMat; l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.startColor = new Color(1f, 0.9f, 0.5f, 0.9f); l.endColor = new Color(1f, 0.5f, 0.2f, 0f);
                tracers.Add(new Tracer { L = l });
            }
        }

        static AudioClip Tone(float len, float a, float b, float vol, float decay)
        {
            int n = (int)(44100 * len); var d = new float[n]; float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, hz = Mathf.Lerp(a, b, t);
                ph += hz * 6.2832f / 44100f;
                d[i] = (Mathf.Sin(ph) + 0.3f * Mathf.Sin(ph * 2f)) * vol * Mathf.Exp(-t * len * decay) * Mathf.Clamp01(i / 120f);
            }
            var c = AudioClip.Create("breakerfx", n, 1, 44100, false); c.SetData(d, 0); return c;
        }

        void Play(AudioClip c, float vol, float pitch = 1f) { if (src && c) { src.pitch = pitch; src.PlayOneShot(c, vol * 0.5f); } }
        SoChaseCam Cam => Mech && Mech.View ? Mech.View.GetComponent<SoChaseCam>() : null;
        Vector3 Chest => transform.position + Vector3.up * 2.4f;

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < tracers.Count; i++) { var t = tracers[i]; if (t.T > 0f) { t.T -= dt; if (t.T <= 0f) t.L.gameObject.SetActive(false); } }
            GradeT += dt; strikeT -= dt; Firing = false;
            bool active = Active;
            if (!active)
            {
                if (wasActive) Cancel();
                wasActive = false; heat = Mathf.Max(0f, heat - HeatDrain * dt); lockout = Mathf.Max(0f, lockout - dt); return;
            }
            wasActive = true;
            var m = Mouse.current; bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool down = SoHealth.Player && SoHealth.Player.Down;
            bool can = !down && Mech && Mech.Controlled && !SoInput.Blocked && ((locked && wasLocked && m != null) || TestLight || TestHold || TestPress);
            wasLocked = locked;

            // heat drains always; a lockout counts down and ends with the meter at 0
            if (lockout > 0f) { lockout -= dt; heat = 0f; } else heat = Mathf.Max(0f, heat - HeatDrain * dt);
            shotCd -= dt; retract -= dt;

            // the ATB bar: 6 s, 25% faster at x4
            if (!RingActive) { atb = Mathf.Min(1f, atb + dt / (AtbTime / (Combo >= 4 ? 1.25f : 1f))); if (atb >= 1f && !atbWasFull) Play(ready, 0.5f); atbWasFull = atb >= 1f; }
            TickCombo(dt);

            if (Overheated) { if (RingActive) Finish(SoGrade.Miss, true); }
            else if (can)
            {
                if (TestLight || (m != null && m.leftButton.isPressed)) { if (shotCd <= 0f) FireLight(); }
                bool press = TestPress || (m != null && m.rightButton.wasPressedThisFrame);
                bool held = (TestHold && !(TestReleaseAt > 0f && RingT >= TestReleaseAt)) || (m != null && m.rightButton.isPressed);
                TestPress = false;
                if (!RingActive && press && atb >= 1f && retract <= 0f) { RingActive = true; RingT = 0f; Seq++; Play(lockOn, 0.9f); var c = Cam; if (c) c.Punch(0.25f, 0f); }
                if (RingActive)
                {
                    RingT += dt;
                    if (!held || RingT >= SoLockRules.AutoFire) Finish(SoLockRules.Grade(RingT), false);
                }
            }
            else if (RingActive) Cancel();
        }

        void Cancel() { if (RingActive) { RingActive = false; RingT = 0f; Seq++; } }

        void TickCombo(float dt)
        {
            trailT += dt;
            if (trailT >= 0.25f) { trailT = 0f; trail[trailAt++ % trail.Length] = transform.position; }
            var old = trail[trailAt % trail.Length];
            bool still = old != Vector3.zero && (transform.position - old).magnitude < 6f;
            if (Combo > 1) { comboT += dt * (still ? ComboStill : 1f); if (comboT >= ComboDecay) Combo = 1; }
        }

        void FireLight()
        {
            shotCd = 1f / GunRate; Firing = true;
            heat += GunHeat; Play(shot, 0.5f, Random.Range(0.9f, 1.1f));
            Mech.FaceUntil = Time.time + 0.5f;
            var origin = Chest + transform.right * 1.2f; var dir = AimDir(origin);
            dir = (dir + Random.insideUnitSphere * GunSpread).normalized;
            Vector3 end = origin + dir * GunRange;
            if (Physics.Raycast(origin + dir * 0.6f, dir, out var h, GunRange, Mask, QueryTriggerInteraction.Ignore))
            {
                end = h.point; LastRay = h.collider.name + "@" + h.distance.ToString("F1") + " from " + origin + " dir " + dir;
                Damage(h.collider, GunDmg * SoOverdrive.Damage, h.point, dir * 6f, 0f, true);
            }
            DrawTracer(origin, end);
            if (heat >= 100f) { heat = 100f; lockout = OverheatLock; Play(overheat, 0.9f); var c = Cam; if (c) c.Shake(0.2f, 0.25f); if (RingActive) Finish(SoGrade.Miss, true); }
        }

        // The point under the crosshair (the camera ray, started past the mech so its body is not in the way), as SoBellE aims.
        public Vector3 AimPoint()
        {
            var v = Mech && Mech.View ? Mech.View : null; if (!v) return Chest + transform.forward * 50f;
            var o = v.position; var f = v.forward;
            o += f * Mathf.Max(0f, Vector3.Dot(Chest - o, f));
            return Physics.Raycast(o, f, out var h, 600f, Mask, QueryTriggerInteraction.Ignore) ? h.point : o + f * 400f;
        }
        public Vector3 AimDir(Vector3 from) { var d = AimPoint() - from; return d.sqrMagnitude < 9f ? (Mech.View ? Mech.View.forward : transform.forward) : d.normalized; }

        void DrawTracer(Vector3 a, Vector3 b)
        {
            var t = tracers[tracerAt++ % tracers.Count]; t.T = 0.06f;
            t.L.SetPosition(0, a); t.L.SetPosition(1, b); t.L.gameObject.SetActive(true);
        }

        // Returns true when it landed on something we hurt.
        bool Damage(Collider col, float dmg, Vector3 at, Vector3 push, float stagger, bool light = false)
        {
            var dr = col.GetComponentInParent<SoDrone>();
            if (dr) { if (dr.Dead || dr.Lifting) return false; dr.Hit(dmg, at, push); LastDamage = dmg; return true; }
            var t = col.GetComponentInParent<SoTarget>();
            if (t) { if (t.Down) return false; t.Hit(dmg, at, push, light); LastDamage = dmg; if (stagger > 0f && SoJuggernaut.Instance && SoJuggernaut.Instance.Target == t) SoJuggernaut.Instance.Stagger(); return true; }
            var hb = col.GetComponentInParent<ISoHittable>();
            if (hb != null && hb.HitAlive) { hb.HitBy(dmg, at, push, stagger); LastDamage = dmg; return true; }
            return false;
        }

        // The release: grade the ring and strike. cancelled = overheated under the ring (nothing fires, a Miss stamp).
        void Finish(SoGrade g, bool cancelled)
        {
            RingActive = false; Seq++; LastGrade = g; GradeT = 0f; atb = 0f; atbWasFull = false; LastHits = 0;
            if (cancelled) { OnRelease?.Invoke(SoGrade.Miss, 0); Play(thunk, 0.9f); return; }
            float mult = SoLockRules.Damage(g); float knock = g == SoGrade.Perfect ? KnockPerfect : g == SoGrade.Good ? KnockGood : 0f;
            heat += PileHeat; strikeT = 0.4f;
            if (heat >= 100f) { heat = 100f; lockout = OverheatLock; Play(overheat, 0.9f); }
            var origin = Chest; var aim = AimDir(origin); Mech.FaceUntil = Time.time + 0.6f;
            hitOnce.Clear();
            int n = Physics.OverlapSphereNonAlloc(origin + aim * 2f, PileReach, overlap, Mask, QueryTriggerInteraction.Ignore);
            LastOverlap = n;
            for (int i = 0; i < n; i++)
            {
                var c = overlap[i]; var p = c.ClosestPoint(origin);
                var to = c.bounds.center - origin; if (to.magnitude > 3f && Vector3.Dot(to.normalized, aim) < PileCone) continue;
                if (Vector3.Distance(p, origin) > PileReach) continue;
                object key = c.GetComponentInParent<SoDrone>(); if (key == null) key = c.GetComponentInParent<SoTarget>(); if (key == null) key = c.GetComponentInParent<ISoHittable>();
                if (key == null || !hitOnce.Add(key)) continue;
                var flat = new Vector3(to.x, 0f, to.z); flat = flat.sqrMagnitude > 0.01f ? flat.normalized : aim;
                if (Damage(c, PileDmg * mult * SoOverdrive.Damage * (Combo > 1 ? 1f : 1f), p, flat * (knock / KnockTime) + Vector3.up * (knock > 0f ? 4f : 0f), g == SoGrade.Perfect ? PileStun : 0f)) LastHits++;
            }
            if (g == SoGrade.Perfect) Combo = Mathf.Min(4, Combo + 1); else if (g == SoGrade.Miss) { Combo = 1; retract = PileRetract; }
            comboT = 0f;
            var cam = Cam;
            if (g == SoGrade.Perfect) { Play(chime, 1f); Play(tick, 0.8f, 1.4f); if (!SoDroneFx.Reduced) { SoDroneFx.HitStop(0.05f); if (cam) { cam.Punch(1.4f, 0f); cam.Shake(0.25f, 0.2f); cam.Fov(4f, 0.25f); } } }
            else if (g == SoGrade.Good) { Play(tick, 0.9f); if (cam && !SoDroneFx.Reduced) cam.Punch(0.5f, 0f); }
            else Play(thunk, 0.9f);
            OnRelease?.Invoke(g, LastHits);
        }
    }
}
