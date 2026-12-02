using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SailOut
{
    // Bell-E's weapons: the FRAME model's own saw gun (left mouse), its rocket pods and its shoulder artillery (right mouse,
    // X switches between the two). Muzzles come from the model's bones and pods, shots fly from the pack's own projectile
    // prefabs, hit the level by sweep casts, explode in pooled flashes and push or damage SoTarget dummies.
    // Also draws Bell-E's controls panel (bottom right), a crosshair and floating damage numbers.
    public class SoBellE : MonoBehaviour
    {
        public SoMech Mech;
        public Transform View;
        public GameObject BulletPrefab, RocketPrefab, ShellPrefab;   // the pack's BW_Saw_Bullet, BW_MRL_Roket, BW_Arty_Shell

        // ---- tuning (m, s). Saw: a fast stream. Rockets: a salvo off the pods. Arty: one heavy lob.
        public float SawRate = 12f, SawSpeed = 150f, SawSpread = 0.6f, SawDamage = 6f;
        public float RocketCooldown = 2.4f, RocketSalvo = 4, RocketGap = 0.09f, RocketStart = 28f, RocketTop = 85f, RocketAccel = 90f, RocketRadius = 5.5f, RocketDamage = 35f;
        public float ArtyCooldown = 3.2f, ArtyRadius = 10f, ArtyDamage = 90f, ArtyGravity = 30f;
        // The back gun (G, kr0 F2 2026-11-30): the FRAME's shoulder artillery as its own ability, a barrage of 3 lobs scattered round the aim point.
        public float BackCooldown = 9f, BackShells = 3, BackGap = 0.4f, BackScatter = 5f, BackRadius = 7f, BackDamage = 70f;
        public bool ShowPanel = true;
        public bool Dummies = true;   // the training target row (B, and after a warp); off in the Uplink game scene (kr0 2026-12-02: no test dummies there)
        [System.NonSerialized] public bool TestSaw, TestHeavy, TestSwitch, TestTargets, TestBack;   // test seam, see SoMech

        enum Kind { Bullet, Rocket, Shell }
        class Shot
        {
            public GameObject Go; public TrailRenderer Trail; public Kind Kind;
            public Vector3 Pos, Dir; public float Speed, Life, Radius, BlastR, BlastD; public Vector3 Vel; public bool Live;
            public SoMob Home; public float Age;          // B-1: a Perfect lock's rocket steers at its mob
        }
        class Fx
        {
            public GameObject Go; public ParticleSystem Fire, Sparks; public Light Light;
            public float T, Life, Peak;
        }
        struct Num { public Vector3 At; public float T; public float Amount; }

        const int PoolShots = 160, PoolFx = 24;
        static readonly int Mask = ~((1 << 2));   // everything but Ignore Raycast, where the mech sits

        readonly List<Shot> shots = new List<Shot>();
        readonly Stack<Shot>[] free = { new Stack<Shot>(), new Stack<Shot>(), new Stack<Shot>() };
        readonly List<Fx> fxs = new List<Fx>();
        readonly List<SoTarget> targets = new List<SoTarget>();
        readonly Num[] nums = new Num[10];
        int numAt, fxAt;
        Transform sawBarrel, artyBarrel;
        readonly Renderer[] pods = new Renderer[16];
        readonly float[] podBack = new float[16];
        int podIdx;
        float sawCd, sawAnim, rocketCd, artyCd, salvoLeft, salvoT, hitMark, backCd, backT, reloadAt = -1f;
        int backLeft;
        bool arty, wasLocked;
        // B-1: the rocket lock (RMB): hover picks the mob nearest the aim ray; a press on one starts the ring; the release grades it
        public SoMob Hover, LockMob;
        public bool Locking { get; private set; }
        public float LockT { get; private set; }
        public SoGrade LastGrade { get; private set; }
        public float GradeT { get; private set; }           // seconds since the last release (the stamp)
        public Vector3 GradeAt { get; private set; }
        public int LockSeq { get; private set; }            // counts presses, releases and cancels; views key their cues on it
        public event System.Action<SoGrade, SoMob> OnRelease;   // hook for the juice (J-4)
        public event System.Action<SoMob> OnLockStart;
        public event System.Action<Vector3, bool> OnRocketHit;  // where a rocket exploded, and whether it was a homed Perfect one
        SoGrade salvoGrade; SoMob salvoMob; Vector3 salvoPoint;
        [System.NonSerialized] public bool TestLockPress, TestLockHold; [System.NonSerialized] public float TestReleaseAt;   // test seam for the lock: press for one frame, hold while true
        Vector3 lastPos; float rebuildAt = -1f;
        Material fxMat; Material targetMat;
        Transform root;
        GUIStyle title, body, key;

        public bool UsingArty => arty;
        public bool HitMarkOn => hitMark > 0f;
        public float RocketLeft => Mathf.Max(0f, rocketCd);
        public float ArtyLeft => Mathf.Max(0f, artyCd);
        public float BackLeft => Mathf.Max(0f, backCd);
        public int BackShellsLeft => backLeft;
        public int ShotsLive { get { int n = 0; foreach (var s in shots) if (s.Live) n++; return n; } }
        public int TargetsDown { get { int n = 0; foreach (var t in targets) if (t && t.Down) n++; return n; } }
        public int TargetCount => targets.Count;
        public int LastExplosions { get; private set; }

        void Start()
        {
            if (!Mech) Mech = GetComponent<SoMech>();
            if (!View && Mech) View = Mech.View;
            root = new GameObject("Bell-E fx").transform;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Saw_barrel") sawBarrel = t;
                else if (t.name == "Arty_barrel") artyBarrel = t;
            }
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("BW_MRL_Rockets_") && int.TryParse(r.name.Substring(15), out int n) && n >= 1 && n <= 16) pods[n - 1] = r;
            fxMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = SoftDot() };
            if (!GetComponent<SoLockFx>()) gameObject.AddComponent<SoLockFx>().Bell = this;   // J-4: the lock's tones, punch and shockwave
            lastPos = transform.position;
            BuildFx();
        }

        void OnDestroy() { if (root) Destroy(root.gameObject); }

        public static Texture2D SoftDot()
        {
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f)) / 16f;
                float a = Mathf.Clamp01(1f - d); a *= a * (3f - 2f * a);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ input and firing

        [Unity.Pipeline.MethodReload.MethodReload] public void Update()
        {
            float dt = Time.deltaTime;
            var k = Keyboard.current; var m = Mouse.current;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool down = SoHealth.Player && SoHealth.Player.Down;
            bool armed = !Mech || Mech.Armed;   // P-1: the other frames carry no weapons
            bool can = armed && !down && Mech && Mech.Controlled && ((locked && wasLocked && m != null) || TestSaw || TestHeavy || TestLockHold || TestLockPress);
            wasLocked = locked;
            sawCd -= dt; sawAnim -= dt; rocketCd -= dt; artyCd -= dt; hitMark -= dt; backCd -= dt; backT -= dt;
            for (int i = 0; i < 16; i++) if (pods[i] && !pods[i].enabled && Time.time >= podBack[i]) pods[i].enabled = true;

            if (Mech && Mech.Controlled && armed)
            {
                if ((k != null && k.xKey.wasPressedThisFrame) || TestSwitch) { arty = !arty; TestSwitch = false; }
                if ((k != null && k.bKey.wasPressedThisFrame) || TestTargets) { TestTargets = false; RebuildTargets(); }
            }
            if (can)
            {
                if ((TestSaw || m != null && m.leftButton.isPressed) && sawCd <= 0f) FireSaw();
                bool press = TestLockPress || (m != null && m.rightButton.wasPressedThisFrame);
                bool held = (TestLockHold && !(TestReleaseAt > 0f && LockT >= TestReleaseAt)) || (m != null && m.rightButton.isPressed);
                TestLockPress = false;
                if (arty) { if (TestHeavy || (m != null && m.rightButton.isPressed)) { if (artyCd <= 0f) FireArty(); } }
                else
                {
                    bool ready = rocketCd <= 0f && salvoLeft <= 0f && !Locking;
                    if (TestHeavy && ready) StartSalvo(SoGrade.None, default);
                    else if (press && ready)
                    {
                        if (Hover.Valid && Hover.Alive) BeginLock(Hover);
                        else StartSalvo(SoGrade.None, default);    // nothing hovered: the blind salvo, as before
                    }
                }
                if (Locking)
                {
                    LockT += dt;
                    if (!LockMob.Alive) EndLock(true);             // the mob died under the ring: a Miss fires
                    else if (!held || LockT >= SoLockRules.AutoFire) EndLock(true);
                }
            }
            else if (Locking) EndLock(false);                      // the pause menu, a down pilot or a frame switch cancels the ring
            GradeT += dt;
            Hover = armed && !arty && !down && Mech && Mech.Controlled && View ? SoMob.Pick(View.position, View.forward, 300f, Mask) : default;
            if (armed && !down && Mech && Mech.Controlled && backCd <= 0f && backLeft <= 0 && (TestBack || (locked && wasLocked && k != null && !SoInput.Blocked && k.gKey.wasPressedThisFrame)))
            {
                TestBack = false;
                backLeft = Mathf.RoundToInt(BackShells); backT = 0f; backCd = BackCooldown / SoOverdrive.FireRate; reloadAt = Time.time + 1.4f;
                PlayPose("Arty_Shot_F");
            }
            if (backLeft > 0 && backT <= 0f) { FireBack(backLeft == Mathf.RoundToInt(BackShells)); backLeft--; backT = BackGap; }
            if (reloadAt > 0f && Time.time >= reloadAt) { reloadAt = -1f; if (Mech.Standing) Mech.Drive.Once("Arty_Reload", "Idle_1", 0.15f, true); }
            if (salvoLeft > 0f)
            {
                salvoT -= dt;
                if (salvoT <= 0f) { FireRocket(); salvoLeft--; salvoT = RocketGap; }
            }

            // A warp (a new level) drops the target row at the new spot; B does it on demand.
            if ((transform.position - lastPos).sqrMagnitude > 400f && !Mech.Dashing) rebuildAt = Time.time + 1.2f;
            lastPos = transform.position;
            if (rebuildAt > 0f && Time.time >= rebuildAt) { rebuildAt = -1f; RebuildTargets(); }

            Step(dt);
            TickFx(dt);
        }

        void BeginLock(SoMob m)
        {
            Locking = true; LockT = 0f; LockMob = m; LockSeq++;
            OnLockStart?.Invoke(m);
        }

        void EndLock(bool fire)
        {
            if (!Locking) return;
            Locking = false; LockSeq++;
            if (!fire) return;
            var g = SoLockRules.Grade(TestReleaseAt > 0f ? TestReleaseAt : LockT);   // the test seam grades the exact time it asks for, whatever the frame rate
            LastGrade = g; GradeT = 0f; GradeAt = LockMob.Alive ? LockMob.Point : AimPoint();
            StartSalvo(g, LockMob);
            OnRelease?.Invoke(g, LockMob);
        }

        void StartSalvo(SoGrade g, SoMob mob)
        {
            salvoLeft = RocketSalvo; salvoT = 0f; salvoGrade = g; salvoMob = mob; salvoPoint = mob.Valid ? mob.Point : default;
            rocketCd = RocketCooldown / SoOverdrive.FireRate; PlayPose("Arty_Shot_U");
        }

        Vector3 AimPoint()
        {
            var o = View.position;
            var f = View.forward;
            float ahead = Mathf.Max(0f, Vector3.Dot(transform.position + Vector3.up * 2f - o, f));
            o += f * ahead;
            return Physics.Raycast(o, f, out var h, 600f, Mask, QueryTriggerInteraction.Ignore) ? h.point : o + f * 400f;
        }

        void PlayPose(string clip)
        {
            if (Mech.Standing) Mech.Drive.Once(clip, "Idle_1", 0.1f, true);
        }

        Vector3 Spread(Vector3 d, float deg)
        {
            if (deg <= 0f) return d;
            return Quaternion.AngleAxis(Random.Range(0f, 360f), d) * Quaternion.AngleAxis(Random.Range(0f, deg), Vector3.Cross(d, Vector3.up).sqrMagnitude > 0.01f ? Vector3.Cross(d, Vector3.up) : Vector3.right) * d;
        }

        void FireSaw()
        {
            sawCd = 1f / (SawRate * SoOverdrive.FireRate);
            Mech.FaceUntil = Time.time + 0.5f;
            if (sawAnim <= 0f) { sawAnim = 1.4f; PlayPose("SAW_Shot"); }
            var from = sawBarrel ? sawBarrel.position : transform.position + Vector3.up * 2f;
            var aim = AimPoint();
            var d = (aim - from); d = d.sqrMagnitude < 9f ? View.forward : d.normalized;
            from += d * 0.6f;
            Launch(Kind.Bullet, from, Spread(d, SawSpread), SawSpeed, 1.3f);
            Flash(from, new Color(1f, 0.85f, 0.4f), 0.25f, 3f, 0.06f);
            var ch = View ? View.GetComponent<SoChaseCam>() : null;
            if (ch) { ch.Punch(0.25f, Random.Range(-0.15f, 0.15f)); ch.Shake(0.07f, 0.06f); }
        }

        void FireRocket()
        {
            Mech.FaceUntil = Time.time + 0.6f;
            int i = podIdx; podIdx = (podIdx + 1) % 16;
            Vector3 from = pods[i] ? pods[i].bounds.center : transform.position + Vector3.up * 3f;
            if (pods[i]) { pods[i].enabled = false; podBack[i] = Time.time + RocketCooldown; }
            // Perfect: at the locked mob (and the rockets steer on); Good: at where it stood at the release, unhomed; else blind
            var aim = salvoGrade == SoGrade.Perfect && salvoMob.Alive ? salvoMob.Point : salvoGrade == SoGrade.Good ? salvoPoint : AimPoint();
            var d = aim - from; d = d.sqrMagnitude < 16f ? View.forward : d.normalized;
            from += d * 0.9f;
            var rk = Launch(Kind.Rocket, from, Spread(d, salvoGrade == SoGrade.None ? 2.2f : 1.6f), RocketStart, 4f);
            if (rk != null && salvoGrade != SoGrade.None)
            {
                rk.BlastD = RocketDamage * SoLockRules.Damage(salvoGrade);
                if (salvoGrade == SoGrade.Perfect) rk.Home = salvoMob;
            }
            if (rk != null && rk.Trail)
            {
                rk.Trail.colorGradient = rk.Home.Valid ? SoLockFx.PerfectTrail : SoLockFx.RocketTrail;   // J-4: a Perfect rocket's trail runs cyan and bends in
                rk.Trail.widthMultiplier = rk.Home.Valid ? 0.7f : 0.5f;
            }
            Flash(from, new Color(1f, 0.6f, 0.2f), 0.6f, 5f, 0.12f);
            var ch = View ? View.GetComponent<SoChaseCam>() : null;
            if (ch) { ch.Punch(0.8f, Random.Range(-0.3f, 0.3f)); ch.Shake(0.18f, 0.12f); ch.Fov(2f, 0.2f); }
        }

        void FireArty()
        {
            artyCd = ArtyCooldown / SoOverdrive.FireRate;
            Mech.FaceUntil = Time.time + 0.9f;
            PlayPose("Arty_Shot_F");
            var from = artyBarrel ? artyBarrel.position : transform.position + Vector3.up * 3f;
            var aim = AimPoint();
            var to = aim - from;
            float flat = new Vector3(to.x, 0f, to.z).magnitude;
            float t = Mathf.Clamp(flat / 70f, 0.5f, 2.4f);
            // Ballistic lob that lands on the aim point after t seconds under ArtyGravity.
            var v = new Vector3(to.x / t, to.y / t + 0.5f * ArtyGravity * t, to.z / t);
            Launch(Kind.Shell, from + v.normalized * 1.5f, v.normalized, v.magnitude, 6f);
            Flash(from + v.normalized * 1.5f, new Color(1f, 0.7f, 0.3f), 2.4f, 10f, 0.25f);
            var ch = View ? View.GetComponent<SoChaseCam>() : null;
            if (ch) { ch.Punch(3.2f, 0f); ch.Shake(0.55f, 0.35f); ch.Fov(7f, 0.4f); }
        }

        // One shell of the back gun's barrage: the first lands on the aim point, the rest scatter round it.
        void FireBack(bool first)
        {
            Mech.FaceUntil = Time.time + 1.2f;
            var from = artyBarrel ? artyBarrel.position : transform.position + Vector3.up * 3f;
            var aim = AimPoint();
            if (!first) { var r = Random.insideUnitCircle * BackScatter; aim += new Vector3(r.x, 0f, r.y); }
            var to = aim - from;
            float flat = new Vector3(to.x, 0f, to.z).magnitude;
            float t = Mathf.Clamp(flat / 70f, 0.5f, 2.4f);
            var v = new Vector3(to.x / t, to.y / t + 0.5f * ArtyGravity * t, to.z / t);
            var s = Launch(Kind.Shell, from + v.normalized * 1.5f, v.normalized, v.magnitude, 6f);
            if (s != null) { s.BlastR = BackRadius; s.BlastD = BackDamage; }
            Flash(from + v.normalized * 1.5f, new Color(1f, 0.7f, 0.3f), 1.6f, 8f, 0.2f);
            var ch = View ? View.GetComponent<SoChaseCam>() : null;
            if (ch) { ch.Punch(2.2f, 0f); ch.Shake(0.4f, 0.3f); }
        }

        // ------------------------------------------------------------------ projectiles

        Shot Launch(Kind kind, Vector3 pos, Vector3 dir, float speed, float life)
        {
            var s = free[(int)kind].Count > 0 ? free[(int)kind].Pop() : MakeShot(kind);
            if (s == null) return null;
            s.BlastR = s.BlastD = 0f; s.Home = default; s.Age = 0f; s.Pos = pos; s.Dir = dir.normalized; s.Speed = speed; s.Vel = s.Dir * speed; s.Life = life; s.Live = true;
            s.Go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(s.Dir));
            s.Go.SetActive(true);
            if (s.Trail) s.Trail.Clear();
            return s;
        }

        Shot MakeShot(Kind kind)
        {
            if (shots.Count >= PoolShots) return null;
            var prefab = kind == Kind.Bullet ? BulletPrefab : kind == Kind.Rocket ? RocketPrefab : ShellPrefab;
            var go = new GameObject(kind + " shot");
            go.transform.SetParent(root, false);
            go.layer = 2;
            if (prefab)
            {
                var v = Instantiate(prefab, go.transform);
                v.transform.localPosition = Vector3.zero;
                v.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // the pack's meshes point up their local Y
                v.transform.localScale = Vector3.one * (kind == Kind.Bullet ? 4f : kind == Kind.Rocket ? 0.8f : 1.2f);
                foreach (var c in v.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var t in v.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            }
            var tr = go.AddComponent<TrailRenderer>();
            tr.material = fxMat;
            tr.time = kind == Kind.Bullet ? 0.12f : kind == Kind.Rocket ? 0.6f : 0.9f;
            tr.widthMultiplier = kind == Kind.Bullet ? 0.18f : kind == Kind.Rocket ? 0.5f : 0.7f;
            var g = new Gradient();
            var c0 = kind == Kind.Bullet ? new Color(1f, 0.9f, 0.5f) : new Color(1f, 0.55f, 0.2f);
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c0, 0.25f), new GradientColorKey(c0 * 0.4f, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var s = new Shot { Go = go, Trail = tr, Kind = kind, Radius = kind == Kind.Bullet ? 0.12f : kind == Kind.Rocket ? 0.35f : 0.5f };
            go.SetActive(false);
            shots.Add(s);
            return s;
        }

        void Step(float dt)
        {
            for (int i = 0; i < shots.Count; i++)
            {
                var s = shots[i];
                if (!s.Live) continue;
                s.Age += dt;
                if (s.Kind == Kind.Rocket && s.Home.Valid && s.Home.Alive && s.Age > 0.12f)
                {
                    float rate = Mathf.Lerp(120f, SoLockRules.TurnRate * 1.4f, Mathf.Clamp01((s.Age - 0.12f) / 0.5f));
                    s.Dir = SoLockRules.Steer(s.Dir, (s.Home.Point - s.Pos).normalized, rate * dt);
                }
                if (s.Kind == Kind.Rocket) { s.Speed = Mathf.Min(RocketTop, s.Speed + RocketAccel * dt); s.Vel = s.Dir * s.Speed; }
                else if (s.Kind == Kind.Shell) s.Vel += Vector3.down * ArtyGravity * dt;
                var step = s.Vel * dt;
                float len = step.magnitude;
                s.Life -= dt;
                if (len > 0f && Physics.SphereCast(s.Pos, s.Radius, step / len, out var h, len, Mask, QueryTriggerInteraction.Ignore))
                {
                    s.Pos = h.point + h.normal * 0.1f;
                    Impact(s, h.point, h.normal, h.collider);
                    continue;
                }
                s.Pos += step;
                if (s.Life <= 0f) { Impact(s, s.Pos, Vector3.up, null); continue; }
                var t = s.Go.transform;
                t.position = s.Pos;
                if (s.Vel.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(s.Vel);
            }
        }

        void Impact(Shot s, Vector3 at, Vector3 n, Collider col)
        {
            Recycle(s);
            switch (s.Kind)
            {
                case Kind.Bullet:
                    if (col == null) return;   // timed out in the air
                    Spark(at + n * 0.1f, 0.5f);
                    Hurt(col, SawDamage * SoOverdrive.Damage, at, s.Vel.normalized * 4f);
                    break;
                case Kind.Rocket:
                    Explode(at + n * 0.3f, RocketRadius, (s.BlastD > 0f ? s.BlastD : RocketDamage) * SoOverdrive.Damage, s.Home.Valid ? 0.6f : 0.35f);
                    OnRocketHit?.Invoke(at, s.Home.Valid);
                    break;
                case Kind.Shell: Explode(at + n * 0.3f, s.BlastR > 0f ? s.BlastR : ArtyRadius, (s.BlastD > 0f ? s.BlastD : ArtyDamage) * SoOverdrive.Damage, 0.9f); break;
            }
        }

        void Recycle(Shot s) { s.Live = false; s.Go.SetActive(false); free[(int)s.Kind].Push(s); }

        void Hurt(Collider col, float dmg, Vector3 at, Vector3 push)
        {
            var dr = col.GetComponentInParent<SoDrone>();
            if (dr)
            {
                dr.Hit(dmg, at, push);
                hitMark = 0.18f;
                nums[numAt++ % nums.Length] = new Num { At = at, T = Time.time, Amount = dmg };
                return;
            }
            var t = col.GetComponentInParent<SoTarget>();
            if (t)
            {
                t.Hit(dmg, at, push, true);   // the saw is a light gun (U-1: half against the Juggernaut's armour)
                hitMark = 0.18f;
                nums[numAt++ % nums.Length] = new Num { At = at, T = Time.time, Amount = dmg };
            }
            else if (col.attachedRigidbody) col.attachedRigidbody.AddForceAtPosition(push * 4f, at, ForceMode.Impulse);
        }

        readonly Collider[] overlap = new Collider[64];
        readonly HashSet<SoTarget> hitOnce = new HashSet<SoTarget>();
        readonly HashSet<SoDrone> hitDrones = new HashSet<SoDrone>();

        void Explode(Vector3 at, float radius, float dmg, float shake)
        {
            LastExplosions++;
            Flash(at, new Color(1f, 0.55f, 0.15f), radius, radius * 3f, 0.45f, true);
            hitOnce.Clear(); hitDrones.Clear();
            int n = Physics.OverlapSphereNonAlloc(at, radius, overlap, Mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = overlap[i];
                var dr = c.GetComponentInParent<SoDrone>();
                if (dr)
                {
                    if (hitDrones.Add(dr))
                    {
                        float fd = 1f - Mathf.Clamp01(Vector3.Distance(c.ClosestPoint(at), at) / radius) * 0.6f;
                        dr.Hit(dmg * fd, c.ClosestPoint(at), (c.bounds.center - at).normalized * 14f * fd + Vector3.up * 5f * fd);
                        hitMark = 0.25f; nums[numAt++ % nums.Length] = new Num { At = dr.transform.position + Vector3.up * 1.5f, T = Time.time, Amount = dmg * fd };
                    }
                    continue;
                }
                var t = c.GetComponentInParent<SoTarget>();
                var p = c.ClosestPoint(at);
                float f = 1f - Mathf.Clamp01(Vector3.Distance(p, at) / radius) * 0.6f;
                var dir = (c.bounds.center - at).normalized;
                if (t) { if (hitOnce.Add(t)) { if (View) { var hc = View.GetComponent<SoChaseCam>(); if (hc) hc.Hold(dmg > 60f ? 0.06f : 0.03f); } t.Hit(dmg * f, p, dir * 14f * f + Vector3.up * 5f * f); hitMark = 0.25f; nums[numAt++ % nums.Length] = new Num { At = t.transform.position + Vector3.up * 3f, T = Time.time, Amount = dmg * f }; } }
                else if (c.attachedRigidbody) c.attachedRigidbody.AddExplosionForce(900f * f, at, radius, 0.5f, ForceMode.Impulse);
            }
            var ch = View ? View.GetComponent<SoChaseCam>() : null;
            if (ch)
            {
                float d = Vector3.Distance(View.position, at);
                float k = Mathf.Clamp01(1f - d / (radius * 8f));
                if (k > 0f) { ch.Shake(shake * k * 1.4f, 0.35f); ch.Punch(shake * k * 1.5f, 0f); }
            }
        }

        // ------------------------------------------------------------------ pooled flashes and particles

        void BuildFx()
        {
            for (int i = 0; i < PoolFx; i++)
            {
                var go = new GameObject("fx"); go.SetActive(false);
                go.transform.SetParent(root, false);
                var fx = new Fx { Go = go };
                fx.Fire = MakePs(go.transform, "fire", false);
                fx.Sparks = MakePs(go.transform, "sparks", true);
                var lg = new GameObject("light"); lg.transform.SetParent(go.transform, false);
                fx.Light = lg.AddComponent<Light>(); fx.Light.type = LightType.Point; fx.Light.shadows = LightShadows.None;
                fxs.Add(fx);
            }
        }

        ParticleSystem MakePs(Transform parent, string name, bool sparks)
        {
            var go = new GameObject(name); go.SetActive(false);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 64;
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(sparks ? 28 : 18)) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = sparks ? 0.2f : 0.5f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            if (sparks)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(8f, 26f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
                main.gravityModifier = 1.6f;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.5f, 0.15f));
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            }
            else
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 6f);
                main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.4f);
                main.gravityModifier = -0.15f;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.45f), new Color(1f, 0.35f, 0.1f));
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(0.6f, 0.15f, 0.05f), 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.7f, 0.4f), new GradientAlphaKey(0f, 1f) });
                var sz = ps.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.7f)));
            }
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = fxMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (sparks) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 2f; }
            return ps;
        }

        void Spark(Vector3 at, float size) => Flash(at, new Color(1f, 0.8f, 0.4f), size, 2.5f, 0.07f, false);

        // size: radius-ish in metres; reach: light range; life: how long the light holds.
        void Flash(Vector3 at, Color c, float size, float reach, float life, bool big = false)
        {
            if (fxs.Count == 0) { if (!root) root = new GameObject("Bell-E fx").transform; BuildFx(); }   // fired before Start built the pool (2026-12-01: 1,986 divide-by-zero errors)
            var fx = fxs[fxAt++ % fxs.Count];
            fx.Go.transform.position = at; fx.Go.transform.localScale = Vector3.one * Mathf.Max(0.15f, size * (big ? 0.55f : 0.5f));
            fx.Go.SetActive(true);
            fx.Fire.gameObject.SetActive(big || size > 0.3f); fx.Sparks.gameObject.SetActive(true);
            if (fx.Fire.gameObject.activeSelf) { fx.Fire.Clear(); fx.Fire.Play(); }
            fx.Sparks.Clear(); fx.Sparks.Play();
            fx.Light.color = c; fx.Light.range = reach * 1.6f; fx.Peak = big ? 10f : 4f; fx.Light.intensity = fx.Peak;
            fx.T = 0f; fx.Life = Mathf.Max(life, big ? 0.6f : 0.25f);
        }

        void TickFx(float dt)
        {
            foreach (var fx in fxs)
            {
                if (!fx.Go.activeSelf) continue;
                fx.T += dt;
                float k = 1f - fx.T / 0.28f;
                fx.Light.intensity = fx.Peak * Mathf.Clamp01(k) * Mathf.Clamp01(k);
                if (fx.T >= fx.Life + 0.5f) fx.Go.SetActive(false);
            }
        }

        // ------------------------------------------------------------------ target dummies

        void RebuildTargets()
        {
            foreach (var t in targets) if (t) Destroy(t.gameObject);
            targets.Clear();
            if (!Dummies || Mech.Move == SoMove.Fly) return;
            float yaw = View ? View.eulerAngles.y : transform.eulerAngles.y;
            var basis = Quaternion.Euler(0f, yaw, 0f);
            if (!targetMat)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                targetMat = new Material(sh ? sh : Shader.Find("Sprites/Default")) { color = new Color(0.9f, 0.25f, 0.3f) };
            }
            float[] dist = { 24f, 34f, 34f, 46f, 46f, 60f };
            float[] side = { 0f, -9f, 9f, -18f, 18f, 0f };
            for (int i = 0; i < dist.Length; i++)
            {
                var p = transform.position + basis * new Vector3(side[i], 0f, dist[i]);
                if (!Physics.Raycast(p + Vector3.up * 40f, Vector3.down, out var h, 120f, Mask, QueryTriggerInteraction.Ignore)) continue;
                var go = new GameObject("Target");
                go.transform.position = h.point; go.transform.rotation = Quaternion.Euler(0f, yaw + 180f, 0f);
                var t = go.AddComponent<SoTarget>(); t.Build(targetMat, i == 5 ? 2.0f : 1f);
                targets.Add(t);
            }
        }

        // ------------------------------------------------------------------ panel

        static readonly Color Back = new Color(0.04f, 0.05f, 0.09f, 0.82f);

        void OnGUI()
        {
            if (!Mech) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 20, richText = true, fontStyle = FontStyle.Bold };
                body = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
                key = new GUIStyle(body) { fontStyle = FontStyle.Bold };
            }
            float s = Mathf.Max(1f, Screen.height / 1080f);
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float sw = Screen.width / s, sh = Screen.height / s;

            bool armed = Mech.Armed;
            // B-1: Bell-E's reticle, the hover brackets, the lock ring and the grade stamp (SoLockView)
            if (armed) SoLockView.Draw(this, sw, sh, s);

            // damage numbers
            var cam = Camera.main;
            if (cam)
                for (int i = 0; i < nums.Length; i++)
                {
                    float a = Time.time - nums[i].T;
                    if (nums[i].T <= 0f || a > 0.9f) continue;
                    var sp = cam.WorldToScreenPoint(nums[i].At + Vector3.up * a * 2f);
                    if (sp.z <= 0f) continue;
                    var col = new Color(1f, 0.31f, 0.6f, 1f - a / 0.9f);
                    var old = GUI.color; GUI.color = col;
                    GUI.Label(new Rect(sp.x / s - 30f, (Screen.height - sp.y) / s - 10f, 60f, 24f), Mathf.RoundToInt(nums[i].Amount).ToString(), key);
                    GUI.color = old;
                }

            if (ShowPanel && (!Mech || Mech.Controlled))
            {
                const float w = 330f;
                float h = armed ? 382f : 262f;
                var r = new Rect(sw - w - 20f, sh - h - 20f, w, h);
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Back, 0, 0);
                GUILayout.BeginArea(new Rect(r.x + 12f, r.y + 8f, w - 24f, h - 16f));
                GUILayout.Label("<color=#ff4f9a>" + SoFrames.Title + "</color>  <size=13><color=#9aa3b8>" + SoFrames.Sub + "</color></size>", title);
                if (armed)
                {
                    Line("Mouse L", "Saw gun (hold)");
                    Line("Mouse R", arty ? "Artillery lob" : "Rocket salvo (hold)");
                    Line("X", "Switch: <color=#ffffff>" + (arty ? "ARTILLERY" : "ROCKETS") + "</color>");
                }
                else Line("Mouse, X, G, V", "<color=#9aa3b8>no weapons on this frame</color>");
                Line("Q / Ctrl", "Ground dash");
                Line("Space", "Jump; again: jet");
                Line("Shift", "Run; in air: air dash");
                if (armed)
                {
                    Line("G", "Back gun: shell barrage");
                    Line(Dummies ? "V / B" : "V", Dummies ? "Melee / new targets" : "Melee");
                }
                Line("F5", "Frame: Bell-E / Basic / Breaker");
                GUILayout.Space(4);
                Meter("DASH", Mech.DashLeft, Mech.DashCooldown);
                Meter("JET", Mech.JetLeft, Mech.JetCooldown);
                if (armed)
                {
                    Meter(arty ? "ARTY" : "RKTS", arty ? ArtyLeft : RocketLeft, arty ? ArtyCooldown : RocketCooldown);
                    Meter("BACK", BackLeft, BackCooldown);
                }
                GUILayout.EndArea();
            }
            GUI.matrix = saved;
        }

        static void Bar(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = o; }

        void Line(string k, string v)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("<color=#5cf2ff>" + k + "</color>", key, GUILayout.Width(86));
            GUILayout.Label("<color=#d8e0f2>" + v + "</color>", body);
            GUILayout.EndHorizontal();
        }

        void Meter(string label, float left, float total)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("<color=#9aa3b8>" + label + "</color>", body, GUILayout.Width(50));
            var r = GUILayoutUtility.GetRect(200f, 10f);
            r.y += 5f; r.height = 8f;
            Bar(r, new Color(1f, 1f, 1f, 0.12f));
            float f = total <= 0f ? 1f : 1f - Mathf.Clamp01(left / total);
            r.width *= f;
            Bar(r, f >= 1f ? new Color(0.36f, 0.95f, 1f, 1f) : new Color(1f, 0.31f, 0.6f, 1f));
            GUILayout.EndHorizontal();
        }
    }

    // A shootable dummy: a post with a bullseye. It flashes when hit, shoves back, falls over when its health runs out and stands up again.
    public class SoTarget : MonoBehaviour
    {
        public float Health = 150f, Max = 150f;
        public bool Down { get; private set; }
        public static readonly List<SoTarget> All = new List<SoTarget>();   // B-1: what Bell-E's hover can pick
        Collider[] cols;
        void Awake() { All.Add(this); }
        void OnDestroy() { All.Remove(this); }
        void Cache() { if (cols == null) cols = GetComponentsInChildren<Collider>(true); }
        public Bounds LockBounds
        {
            get
            {
                Cache(); bool any = false; var b = new Bounds(transform.position + Vector3.up * 2f, Vector3.one * 2f);
                foreach (var c in cols) if (c && c.enabled) { if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
                if (!any) { foreach (var r in GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); } }
                return b;
            }
        }
        public Vector3 LockPoint => LockBounds.center;       // B-1: where a lock aims
        public float LockRadius => Mathf.Max(0.8f, LockBounds.extents.magnitude * 0.7f);
        Renderer[] rends;
        float flash, downT;
        Vector3 vel; float tilt;
        Quaternion upRot;
        Vector3 home;

        // A training stand rather than a pill: a base plate, a thin post and a round board with a bullseye facing Bell-E.
        // Slim and low in the middle so it no longer fills the chase camera's lens (visual critic 2026-12-02, N3).
        public void Build(Material m, float size)
        {
            Part(PrimitiveType.Cylinder, new Vector3(0f, 0.12f * size, 0f), new Vector3(2.4f * size, 0.12f * size, 2.4f * size), Quaternion.identity, false);
            Part(PrimitiveType.Cylinder, new Vector3(0f, 1.9f * size, 0f), new Vector3(0.28f * size, 1.8f * size, 0.28f * size), Quaternion.identity, true);
            Part(PrimitiveType.Cylinder, new Vector3(0f, 4.0f * size, 0f), new Vector3(2.6f * size, 0.12f * size, 2.6f * size), Quaternion.Euler(90f, 0f, 0f), true);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.sharedMaterial = m;
            rends = GetComponentsInChildren<Renderer>();
            // the bullseye: two light rings on the face, outside the red tint
            var mark = new Material(m) { color = new Color(1f, 0.92f, 0.85f) };
            foreach (float k in new[] { 0.62f, 0.26f })
            {
                var ring = Part(PrimitiveType.Cylinder, new Vector3(0f, 4.0f * size, 0.1f * size * (k > 0.5f ? 1f : 1.6f)), new Vector3(2.6f * size * k, 0.1f * size, 2.6f * size * k), Quaternion.Euler(90f, 0f, 0f), false);
                ring.sharedMaterial = mark;
            }
            Max = Health = 150f * size;
            home = transform.position; upRot = transform.rotation;
        }

        Renderer Part(PrimitiveType t, Vector3 pos, Vector3 scale, Quaternion rot, bool keepCollider)
        {
            var g = GameObject.CreatePrimitive(t);
            if (!keepCollider) Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(transform, false); g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = rot;
            return g.GetComponent<Renderer>();
        }

        // U-1: a boss rewrites each hit (raw damage, where, push, from a light gun) before it lands; 0 or less and the hit does nothing.
        public System.Func<float, Vector3, Vector3, bool, float> Armour;

        public void Hit(float dmg, Vector3 at, Vector3 push, bool light = false)
        {
            if (Down) return;
            if (Armour != null) { dmg = Armour(dmg, at, push, light); if (dmg <= 0f) return; }
            Health -= dmg; flash = 0.12f;
            vel += new Vector3(push.x, 0f, push.z) * 0.15f;
            if (Health <= 0f) { Down = true; downT = 3.5f; vel = new Vector3(push.x, 0f, push.z).normalized * 3f; }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (flash > 0f) flash -= dt;
            var c = Down ? new Color(0.25f, 0.25f, 0.3f) : flash > 0f ? Color.white : Color.Lerp(new Color(0.9f, 0.25f, 0.3f), new Color(1f, 0.5f, 0.2f), 1f - Health / Max);
            if (rends != null) foreach (var r in rends) if (r) r.material.color = c;
            if (Down)
            {
                tilt = Mathf.MoveTowards(tilt, 85f, 260f * dt);
                downT -= dt;
                if (downT <= 0f) { Down = false; Health = Max; tilt = 0f; vel = Vector3.zero; transform.position = home; }
            }
            var axis = vel.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, vel.normalized) : Vector3.right;
            transform.position += Vector3.ClampMagnitude(vel, 6f) * dt * (Down ? 0.4f : 0.6f);
            vel = Vector3.Lerp(vel, Vector3.zero, 1f - Mathf.Exp(-3f * dt));
            transform.rotation = Quaternion.AngleAxis(tilt, axis) * upRot;
            if (!Down) transform.position = Vector3.MoveTowards(transform.position, home, 2f * dt);
        }
    }
}
