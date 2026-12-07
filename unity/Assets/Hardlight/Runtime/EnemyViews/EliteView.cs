using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Elite walker's motion (ASSET-075, the Riot Captain): EliteRig posed from the sim's Enemy every frame, on twos like the walker.
    //   Walk and run: diagonal gait on the four legs (thigh swings, knee folds on the lift), the base bobs and rolls, the torso counter-sways
    //   and the arms swing against the front legs. Ram (GDD-D138: an Elite rams again after half the cooldown, so the beats come twice):
    //   Tell, the torso rears back, fists come up and the rear legs dig in; Charge, the torso pitches into the plow with both fists driven
    //   forward and the legs at full stride; Recover, it slumps forward and rises. Hit: a jolt back on each new flash. Stagger: reels back
    //   and wobbles. Blackout: sags, arms limp. Death: EliteWreck, a copy of the body that buckles and sinks where it fell.
    //   GDD-D142 kit: Spear, the left arm winds back over the shoulder and whips through on the release; Lock, the legs splay and dig, the
    //   torso hunkers behind raised forearms (and stays low while the lock is up); Surge, the spear is planted with both fists down; the gun
    //   arm comes up and the torso turns toward the mech while a burst runs (EliteKitView: the spear, its aim line, the surge rings).
    // Read from the sim; changes no rule.
    public struct ElitePose
    {
        public float Drop, BasePitch, BaseRoll, TorsoPitch, TorsoYaw, ArmRaise, ElbowBend, Dig, GaitMul;   // drop as a share of the height; angles in degrees
        public float ArmR, ArmL;                                                                             // GDD-D142: per-arm raise on top of ArmRaise (degrees)
        public float ElbowR, ElbowL;                                                                         // kr0 2026-11-22: per-arm elbow on top of ElbowBend (negative: the forearm comes forward)
        public const float GunArm = -40f, GunElbow = 38f, GunYawMax = 50f;                                   // firing: the upper arm comes up, the elbow opens, so the minigun points at the mech
        // kr0 2026-11-22 ("clumsy ... needs elbows"): at a walk the Elite carries the minigun forward at the hip, elbow bent, and the spear arm crooked.
        public const float CarryArmR = -20f, CarryElbowR = -72f, CarryArmL = -6f, CarryElbowL = -38f;

        /// Every field blended: a + (b - a) * k (the view eases from one pose to the next instead of snapping).
        public static ElitePose Lerp(in ElitePose a, in ElitePose b, float k)
        {
            ElitePose p;
            p.Drop = a.Drop + (b.Drop - a.Drop) * k; p.BasePitch = a.BasePitch + (b.BasePitch - a.BasePitch) * k; p.BaseRoll = a.BaseRoll + (b.BaseRoll - a.BaseRoll) * k;
            p.TorsoPitch = a.TorsoPitch + (b.TorsoPitch - a.TorsoPitch) * k; p.TorsoYaw = a.TorsoYaw + (b.TorsoYaw - a.TorsoYaw) * k; p.ArmRaise = a.ArmRaise + (b.ArmRaise - a.ArmRaise) * k;
            p.ElbowBend = a.ElbowBend + (b.ElbowBend - a.ElbowBend) * k; p.Dig = a.Dig + (b.Dig - a.Dig) * k; p.GaitMul = a.GaitMul + (b.GaitMul - a.GaitMul) * k;
            p.ArmR = a.ArmR + (b.ArmR - a.ArmR) * k; p.ArmL = a.ArmL + (b.ArmL - a.ArmL) * k; p.ElbowR = a.ElbowR + (b.ElbowR - a.ElbowR) * k; p.ElbowL = a.ElbowL + (b.ElbowL - a.ElbowL) * k;
            return p;
        }

        /// Overwrites p's arm fields with a + (b - a) * k (the arms ease slower than the body).
        public static void BlendArms(ref ElitePose p, in ElitePose a, in ElitePose b, float k)
        {
            p.ArmRaise = a.ArmRaise + (b.ArmRaise - a.ArmRaise) * k; p.ElbowBend = a.ElbowBend + (b.ElbowBend - a.ElbowBend) * k;
            p.ArmR = a.ArmR + (b.ArmR - a.ArmR) * k; p.ArmL = a.ArmL + (b.ArmL - a.ArmL) * k; p.ElbowR = a.ElbowR + (b.ElbowR - a.ElbowR) * k; p.ElbowL = a.ElbowL + (b.ElbowL - a.ElbowL) * k;
        }

        public static ElitePose Of(EState state, float tLeft, float stag, float off, bool locked = false)
        {
            ElitePose p;
            switch (state)
            {
                case EState.Tell:
                {
                    float k = Mathf.Clamp01(1f - tLeft / HlTune.WalkerTell); k = k * k * (3f - 2f * k);
                    p = new ElitePose { Drop = 0.06f * k, BasePitch = -8f * k, TorsoPitch = -22f * k, ArmRaise = -95f * k, ElbowBend = -55f * k, Dig = 28f * k, GaitMul = 0f };
                    break;
                }
                case EState.Charge: p = new ElitePose { Drop = 0.05f, BasePitch = 10f, TorsoPitch = 28f, ArmRaise = -80f, ElbowBend = -5f, Dig = 6f, GaitMul = 1.6f }; break;
                case EState.Sprint:
                    if (tLeft > HlTune.SprintTime)
                    {   // GDD-D146, the sprint's tell: it drops, rocks back and draws both fists in, the rear legs digging
                        float k = Mathf.Clamp01(1f - (tLeft - HlTune.SprintTime) / HlTune.SprintTell); k = k * k * (3f - 2f * k);
                        p = new ElitePose { Drop = 0.07f * k, BasePitch = -6f * k, TorsoPitch = -14f * k, ArmRaise = -40f * k, ElbowBend = -60f * k, Dig = 24f * k, GaitMul = 0f };
                    }
                    else p = new ElitePose { Drop = 0.04f, BasePitch = 8f, TorsoPitch = 26f, ArmRaise = -70f, ElbowBend = -12f, Dig = 4f, GaitMul = 1.5f };   // the run: pitched into it, fists forward
                    break;
                case EState.Stomp:
                {   // GDD-D146, the stomp: the torso rears back and both fists go overhead, held for the blow
                    float k = Mathf.Clamp01(1f - tLeft / HlTune.StompTell); k = k * k * (3f - 2f * k);
                    p = new ElitePose { Drop = -0.03f * k, BasePitch = -10f * k, TorsoPitch = -24f * k, ArmRaise = -125f * k, ElbowBend = -20f * k, Dig = 26f * k, GaitMul = 0f };
                    break;
                }
                case EState.Recover:
                {
                    float r = Mathf.Clamp01(tLeft / HlTune.WalkerRecover);
                    p = new ElitePose { Drop = 0.04f * r, BasePitch = 6f * r, TorsoPitch = 18f * r, ArmRaise = -25f * r, ElbowBend = -20f * r, Dig = 10f * r, GaitMul = 0f };
                    break;
                }
                case EState.Spear:
                {   // GDD-D142: wind back until the lock, then whip through on the release
                    float k = Mathf.Clamp01(1f - tLeft / HlElite.SpearTell), back = Mathf.Clamp01(k / (1f - HlElite.SpearLock / HlElite.SpearTell));
                    float arm = k < 1f - HlElite.SpearLock / HlElite.SpearTell ? -150f * back : -150f + 110f * Mathf.Clamp01((k - (1f - HlElite.SpearLock / HlElite.SpearTell)) / (HlElite.SpearLock / HlElite.SpearTell));
                    p = new ElitePose { Drop = 0.02f, TorsoPitch = -8f * back, TorsoYaw = 22f * back, ArmL = arm, ElbowBend = -20f * back, Dig = 12f * back, GaitMul = 0f };
                    break;
                }
                case EState.Lock:
                {   // GDD-D142: the riot lock's tell: legs splay, it hunkers behind its forearms
                    float k = Mathf.Clamp01(1f - tLeft / HlElite.LockTell); k = k * k * (3f - 2f * k);
                    p = new ElitePose { Drop = 0.08f * k, TorsoPitch = 10f * k, ArmRaise = -55f * k, ElbowBend = -70f * k, Dig = 22f * k, BaseRoll = 0f, GaitMul = 0f };
                    break;
                }
                case EState.Surge: p = new ElitePose { Drop = 0.09f, BasePitch = 6f, TorsoPitch = 26f, ArmRaise = -15f, ElbowBend = -8f, Dig = 18f, GaitMul = 0f }; break;   // GDD-D142: the spear planted, both fists down
                default: p = new ElitePose { GaitMul = 1f }; break;
            }
            // the carry: the gun held forward and the spear arm crooked, faded out as the ram and kit poses raise both fists
            float carry = Mathf.Clamp01(1f + p.ArmRaise / 60f);
            p.ArmR += CarryArmR * carry; p.ElbowR += CarryElbowR * carry; p.ArmL += CarryArmL * carry; p.ElbowL += CarryElbowL * carry;
            if (locked && state != EState.Lock) { p.Drop += 0.03f; p.Dig += 8f; p.ElbowBend -= 25f; }   // the lock is up: lower and braced
            if (stag > 0f) { p.TorsoPitch -= 20f; p.ArmRaise += 25f; p.GaitMul = 0f; }
            if (off > 0f) { p = new ElitePose { Drop = 0.05f, BasePitch = 4f, TorsoPitch = 32f, ArmRaise = 12f, ElbowBend = -10f, GaitMul = 0f }; }
            return p;
        }
    }

    public sealed class EliteView
    {
        // kr0 2026-11-22 ("clumsy"): a slower, longer stride (the same ground speed, so the hooves still plant), the body dropping onto each
        // footfall and nodding with it, the arms lagging the legs, and every pose change eased (BlendRate) instead of snapped.
        public const float SwingDeg = 32f, KneeDeg = 46f, ArmSwingDeg = 8f, HitKickDeg = 7f, Cadence = 0.65f, ArmLag = 0.55f, FootDip = 0.032f, BlendRate = 9f;
        // kr0 2026-12-07 (report a7cfcb5d, "his arms are flailing"): heavy arms. They ease on a slower blend than the body, a hit jolts
        // them at most every KickGap seconds and only a few degrees (sustained fire used to re-kick them every frame), the gun stays up
        // GunHold seconds after a burst so a stuttering burst does not pump it, and the walk swing is smaller and never sprint-boosted.
        public const float ArmBlendRate = 4.5f, KickGap = 0.4f, ArmKickDeg = 3f, ElbowKickDeg = 4f, GunHold = 0.7f;
        public const float SpinMax = 1440f, SpinUp = 2400f, SpinDown = 700f, Recoil = 0.014f;   // the minigun: barrel deg/s, its spin-up and run-down (deg/s per s), recoil (rig units)
        readonly EliteRig rig; readonly float h; readonly EliteKitView kit;
        float phase, heldPhase, nextTick, kick, lastFlash, lastKick = -1f, gunUntil = -1f, spinSpeed, spinAngle;
        ElitePose held, cur; bool blended;
        public EliteRig Rig => rig;
        /// GDD-D142: the kit's pieces (muzzle, held and thrown spear, aim line, surge rings).
        public EliteKitView Kit => kit;

        EliteView(EliteRig rig, float h, EliteKitView kit) { this.rig = rig; this.h = h; this.kit = kit; }

        /// Builds the rig under parent at the Elite's height h (the sim's H); null without the part meshes.
        public static EliteView Build(Transform parent, float h, System.Func<TripoAsset, Material> material)
        {
            var rig = EliteRig.Build(parent, h, material);
            return rig == null ? null : new EliteView(rig, h, EliteKitView.Build(parent, rig));
        }

        public void Reset() { phase = heldPhase = 0f; nextTick = 0f; kick = 0f; lastFlash = 0f; lastKick = gunUntil = -1f; held = cur = default; blended = false; spinSpeed = spinAngle = 0f; rig.ResetPose(); }

        /// One frame: e is the sim's enemy, t a per-enemy clock, now Time.time.
        public void Animate(Enemy e, float t, float now, float dt)
        {
            float speed = new Vector2(e.Vx, e.Vz).magnitude;
            if (e.State == EState.Charge) speed = HlTune.WalkerChargeSpeed;
            phase += speed * dt * Cadence;
            if (e.Flash > lastFlash + 0.01f && now - lastKick >= KickGap) { kick = 1f; lastKick = now; }   // a new hit: jolt back (not on every bullet)
            lastFlash = e.Flash; kick = Mathf.MoveTowards(kick, 0f, dt * 6f);
            bool tick = now >= nextTick;
            var raid = HlRunner.Instance != null ? HlRunner.Instance.Raid : null;
            var want = ElitePose.Of(e.State, e.T, e.Stag, e.Off, e.RiotLocked);
            bool firing = e.GunFiring && e.Off <= 0f;
            if (firing) gunUntil = now + GunHold;
            bool gunUp = e.Off <= 0f && now < gunUntil;
            if (gunUp) { want.ArmR += ElitePose.GunArm; want.ElbowR += ElitePose.GunElbow; want.TorsoYaw += GunYaw(e, raid); }   // GDD-D142: the gun up and toward the mech
            if (!blended) { cur = want; blended = true; }
            else
            {
                var arms = cur; cur = ElitePose.Lerp(cur, want, 1f - Mathf.Exp(-BlendRate * dt));
                ElitePose.BlendArms(ref cur, arms, want, 1f - Mathf.Exp(-ArmBlendRate * dt));   // the arms carry weight: they lag the body
            }
            if (e.Stag > 0f) cur = ElitePose.Lerp(cur, want, 0.6f);   // a stagger lands at once (most of the way)
            if (tick) { nextTick = now + EnemyView.Twos; heldPhase = phase; held = cur; }
            Apply(held, heldPhase, Mathf.Clamp01(speed / 2f), t, e.Stag > 0f, kick);
            PoseGun(firing, dt);
            kit.Tick(e, raid, dt);
        }

        /// GDD-D142: degrees the torso turns from the heading toward the nearest living mech, clamped to GunYawMax (0 without a raid).
        public static float GunYaw(Enemy e, Raid raid)
        {
            if (raid == null) return 0f;
            Mech best = null; float bd = float.MaxValue;
            foreach (var m in raid.Mechs) { if (m.Dead) continue; float d = (m.X - e.X) * (m.X - e.X) + (m.Z - e.Z) * (m.Z - e.Z); if (d < bd) { bd = d; best = m; } }
            if (best == null) return 0f;
            float yaw = Mathf.DeltaAngle(e.Head * Mathf.Rad2Deg, Mathf.Atan2(best.X - e.X, best.Z - e.Z) * Mathf.Rad2Deg);
            return Mathf.Clamp(yaw, -ElitePose.GunYawMax, ElitePose.GunYawMax);
        }

        /// The minigun's barrels and recoil (the probe and tests; Animate drives it in play).
        public void PoseGun(bool firing, float dt)
        {
            spinSpeed = Mathf.MoveTowards(spinSpeed, firing ? SpinMax : 0f, (firing ? SpinUp : SpinDown) * dt);
            spinAngle = (spinAngle + spinSpeed * dt) % 360f;
            if (rig.Gun == null) return;
            rig.Barrels.localRotation = Quaternion.AngleAxis(spinAngle, Vector3.forward);
            float kickBack = firing ? (0.5f + 0.5f * Mathf.Sin(Time.time * 70f)) * Recoil * rig.Mpu : 0f;
            rig.Gun.localPosition = rig.GunRest + Vector3.up * kickBack;   // up the forearm: back toward the elbow
        }
        /// The barrels' spin now, degrees a second (tests read it).
        public float BarrelSpin => spinSpeed;

        /// Writes a pose onto the rig (tests call it).
        public void Apply(in ElitePose p, float ph, float walk, float t, bool stag, float hit)
        {
            var P = rig.Pivots; var R = rig.Rest; var RP = rig.RestPos;
            float g = walk * p.GaitMul;
            // base: drop, bob on each footfall, pitch and roll
            // the weight: the body drops onto each footfall (a diagonal pair lands twice a cycle) and lifts between, sharp down and slow up
            float contact = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(ph * 1.6f)), 3f) * g;
            float bob = (Mathf.Abs(Mathf.Sin(ph * 1.6f)) * 0.012f - contact * FootDip) * h;
            P[EliteRigData.Base].localPosition = RP[EliteRigData.Base] + Vector3.up * (bob - p.Drop * h);
            P[EliteRigData.Base].localRotation = Quaternion.Euler(p.BasePitch + Mathf.Cos(ph * 3.2f) * 1.5f * g, 0f, Mathf.Sin(ph * 1.6f) * 2.5f * g + p.BaseRoll) * R[EliteRigData.Base];
            // legs: diagonal pairs; a negative angle about the body's right axis swings the foot forward
            for (int i = 0; i < 4; i++)
            {
                float lp = ph * 1.6f + (i < 2 ? 0f : Mathf.PI);
                bool rear = EliteRigData.Thighs[i] == EliteRigData.ThighRl || EliteRigData.Thighs[i] == EliteRigData.ThighRr;
                float sw = -Mathf.Sin(lp) * SwingDeg * g + (rear ? p.Dig : -p.Dig * 0.5f);
                float knee = Mathf.Max(0f, Mathf.Cos(lp)) * KneeDeg * g + (rear ? p.Dig * 0.6f : 0f);
                int th = EliteRigData.Thighs[i], sh = EliteRigData.Shins[i];
                P[th].localRotation = Quaternion.AngleAxis(sw, Vector3.right) * R[th];
                P[sh].localRotation = Quaternion.AngleAxis(knee, Quaternion.Inverse(R[th]) * Vector3.right) * R[sh];   // the shin folds back about the body's right axis
            }
            // torso: lean, counter-sway, a hit jolt and a stagger wobble
            float wob = stag ? Mathf.Sin(t * 9f) * 6f : 0f;
            P[EliteRigData.Torso].localRotation = Quaternion.Euler(p.TorsoPitch + contact * 3f - hit * HitKickDeg + wob, Mathf.Sin(ph * 1.6f - ArmLag) * 5f * g + p.TorsoYaw, -Mathf.Sin(ph * 1.6f - ArmLag) * 2.5f * g) * R[EliteRigData.Torso];
            // arms: swing against the front legs, raised for the ram; elbows bend
            for (int a = 0; a < 2; a++)
            {
                float side = a == 0 ? 1f : -1f;
                float ga = Mathf.Min(g, walk);                                                                // a run does not swing the arms harder
                float swing = Mathf.Sin(ph * 1.6f - ArmLag) * ArmSwingDeg * ga * side * (a == 0 ? 0.5f : 1f);   // the gun arm swings half as far: it is carrying weight
                float follow = Mathf.Sin(ph * 1.6f - ArmLag * 2f) * ArmSwingDeg * 0.35f * ga * side;         // the forearm trails the upper arm
                int ua = EliteRigData.Arms[a], fa = EliteRigData.Forearms[a];
                P[ua].localRotation = Quaternion.AngleAxis(p.ArmRaise + (a == 0 ? p.ArmR : p.ArmL) + swing + hit * ArmKickDeg, Vector3.right) * R[ua];
                P[fa].localRotation = Quaternion.AngleAxis(p.ElbowBend + (a == 0 ? p.ElbowR : p.ElbowL) - Mathf.Abs(follow) - hit * ElbowKickDeg, Quaternion.Inverse(R[ua]) * Vector3.right) * R[fa];
            }
        }
    }

    // A dead Elite's body: a copy of the rig in its last pose that buckles (front legs fold, torso slumps forward, arms drop), then sinks into
    // the street and goes. The sim has already removed the enemy; this is a view of its death only.
    public sealed class EliteWreck : MonoBehaviour
    {
        public const float Buckle = 0.7f, Hold = 1.4f, Sink = 0.9f;
        Transform[] pivots; Quaternion[] from; float age, h; Vector3 base0;

        public static EliteWreck Spawn(EliteRig rig, float h)
        {
            if (rig == null || rig.Root == null) return null;
            var copy = Instantiate(rig.Root.gameObject, rig.Root.position, rig.Root.rotation);
            copy.name = "elite wreck";
            var w = copy.AddComponent<EliteWreck>(); w.h = h;
            w.pivots = new Transform[rig.Pivots.Length]; w.from = new Quaternion[rig.Pivots.Length];
            for (int i = 0; i < rig.Pivots.Length; i++)
            {
                var path = PathOf(rig.Pivots[i], rig.Root);
                w.pivots[i] = path.Length == 0 ? copy.transform : copy.transform.Find(path);
                w.from[i] = w.pivots[i] != null ? w.pivots[i].localRotation : Quaternion.identity;
            }
            foreach (var tn in copy.GetComponentsInChildren<Transform>(true)) if (tn.name == "carried crate" || tn.name == "tell") tn.gameObject.SetActive(false);   // the crate drops in the sim; the lamp is out
            if (w.pivots[EliteRigData.Base] != null) w.base0 = w.pivots[EliteRigData.Base].localPosition;
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null);
            return w;
        }

        static string PathOf(Transform t, Transform root)
        {
            var s = t.name;
            for (var p = t.parent; p != null && p != root; p = p.parent) s = p.name + "/" + s;
            return t == root ? "" : s;
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / Buckle); k = k * k * (3f - 2f * k);
            Bend(EliteRigData.Torso, 40f * k, Vector3.right);
            Bend(EliteRigData.Base, 14f * k, Vector3.right);
            foreach (int a in EliteRigData.Arms) Bend(a, 30f * k, Vector3.right);
            Bend(EliteRigData.ThighFr, -35f * k, Vector3.right); Bend(EliteRigData.ThighFl, -35f * k, Vector3.right);
            Bend(EliteRigData.ShinFr, 70f * k, Vector3.right); Bend(EliteRigData.ShinFl, 70f * k, Vector3.right);
            var b = pivots[EliteRigData.Base];
            if (b != null) b.localPosition = base0 + Vector3.down * h * 0.16f * k;
            float sink = Mathf.Clamp01((age - Buckle - Hold) / Sink);
            transform.position += Vector3.down * sink * h * Time.deltaTime * 0.9f;
            if (age > Buckle + Hold + Sink) Destroy(gameObject);
        }

        void Bend(int i, float deg, Vector3 axis)
        {
            var p = pivots[i]; if (p == null) return;
            p.localRotation = Quaternion.AngleAxis(deg, axis) * from[i];
        }

        /// The red chest lamp the walker's tell ball becomes on the Elite (shown in Tell and Charge by EnemyView).
        public static Transform ChestLamp(EliteRig rig, Material glow)
        {
            var t = PInk.Pivot(rig.Torso, "tell", EliteRigData.ChestLamp * rig.Mpu);
            PInk.Ball(t, Vector3.zero, Vector3.one * rig.Mpu * 0.07f, glow);
            t.gameObject.SetActive(false);
            return t;
        }
    }
}
