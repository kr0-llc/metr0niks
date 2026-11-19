using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;

namespace Hardlight.Runtime
{
    // The Tripo ink look of the police walker and the riot drone (art/hardlight/meshes): one rigid mesh each on the same
    // footprint and pivot as the primitive build, which stays underneath (hidden) so F1 can flip back. Government red is in
    // the baked texture. The mesh cannot swing legs or spin rotors, so the walker bobs, rolls and leans with the sim's state
    // and the drone hovers and tilts.
    public sealed partial class EnemyView
    {
        public static float WalkerLength = 1.0f, DroneSpan = 4.0f;    // multiples of the sim's height (walker) and radius (drone)

        public static float WalkerBodyScale = 1.0f, WalkerLegScale = 0.62f, WalkerHipDrop = 0.55f, GaitSwing = 24f;
        public const float Twos = 1f / 12f;           // ink motion: poses are held, so enemies animate on twos
        static readonly Vector3 WalkerSeat = new Vector3(0.5f, 0.30f, 0.40f), LegHip = new Vector3(0.28f, 0.92f, 0.19f);
        static readonly Vector3[] WalkerSockets = { new Vector3(0.20f, 0.30f, 0.65f), new Vector3(0.80f, 0.30f, 0.65f), new Vector3(0.20f, 0.30f, 0.15f), new Vector3(0.80f, 0.30f, 0.15f) };
        Transform tripoRoot, tBody, tTell;
        readonly Transform[] tLegs = new Transform[4]; readonly Vector3[] tLegAt = new Vector3[4];
        bool walkerSplit; float nextTick, heldPhase, heldClock; Vector3 heldPos; Quaternion heldRot = Quaternion.identity;
        bool tripoOn, tripoBuilt;
        float tH;
        EliteView eliteView;                 // ASSET-075: the Elite's own body (the Riot Captain), when its part meshes are in HlMeshRefs
        public EliteView EliteBody => eliteView;

        void TripoInit(Enemy e)
        {
            TripoKit.Register(this);
            tH = Kind == EnemyKind.Drone ? e.R : e.H;
            BuildTripo();
            ApplyTripo(TripoKit.Enabled);
        }

        void OnDestroy() { TripoKit.Unregister(this); }

        void BuildTripo()
        {
            if (Kind == EnemyKind.Walker && Elite && EliteRig.Ready) { BuildEliteBody(); return; }
            var a = TripoKit.Get(Kind == EnemyKind.Drone ? TripoPart.Drone : TripoPart.Walker);
            if (a == null) return;
            var mat = TripoKit.MakeMaterial(a, PInk.Orange);
            TripoKit.GradeGov(mat, Kind == EnemyKind.Drone ? StateRole.Drone : StateRole.Walker);
            if (Elite) EliteSkin.ApplyGrade(mat);    // an Elite walker: darker State-red plates (never the crew's tan), on top of its 1.3 size
            mats.Add(mat);
            tripoRoot = new GameObject("tripo").transform;
            tripoRoot.SetParent(transform, false);
            float yaw = TripoKit.Yaw[(int)(Kind == EnemyKind.Drone ? TripoPart.Drone : TripoPart.Walker)];
            if (Kind == EnemyKind.Drone)
            {
                tBody = PInk.Pivot(tripoRoot, "Body", Vector3.zero);
                TripoKit.Mount(tBody, a, yaw, tH * DroneSpan, new Vector3(0.5f, 0.5f, 0.5f), Vector3.zero, mat, "tripo drone");
                { float ls = tH * DroneSpan * 0.085f; BuildLensBall(tBody, LensAnchor(a, yaw, tH * DroneSpan, new Vector3(0.5f, 0.5f, 0.5f), 0.5f, 0.5f, ls * 0.6f), ls); }   // on the face, proud of the socket (captures 2026-11-16)   // the sensor lens (K)
            }
            else
            {
                var wb = TripoKit.Get(TripoPart.WalkerBody); var wl = TripoKit.Get(TripoPart.WalkerLeg);
                if (wb != null && wl != null)
                {
                    // v2: hull and four legs (ASSET-033). The hull rides on its hips; each leg hangs from a socket and swings in a diagonal gait.
                    var mb = TripoKit.MakeMaterial(wb, PInk.Orange); var ml = TripoKit.MakeMaterial(wl, PInk.Orange);
                    TripoKit.GradeGov(mb, StateRole.Walker); TripoKit.GradeGov(ml, StateRole.WalkerLeg);   // keep: 0.08 / 0.05 under the old fleets (StatePalette.LegacyKeep), the family's own at StateFleet 2
                    if (Elite) { EliteSkin.ApplyGrade(mb); EliteSkin.ApplyGrade(ml); }
                    mats.Add(mb); mats.Add(ml);
                    float yb = TripoKit.Yaw[(int)TripoPart.WalkerBody], yl = TripoKit.Yaw[(int)TripoPart.WalkerLeg];
                    float sB = tH * WalkerBodyScale, sL = tH * WalkerLegScale;
                    tBody = PInk.Pivot(tripoRoot, "Body", new Vector3(0, tH * WalkerHipDrop, 0));
                    TripoKit.Mount(tBody, wb, yb, sB, WalkerSeat, Vector3.zero, mb, "tripo walker body");
                    for (int i = 0; i < 4; i++)
                    {
                        var at = TripoKit.Point(wb, yb, sB, WalkerSeat, Vector3.zero, WalkerSockets[i]);
                        var piv = PInk.Pivot(tBody, "leg" + i, at);
                        if (i % 2 == 0) piv.localScale = new Vector3(-1, 1, 1);        // left-hand legs are the mirror
                        TripoKit.Mount(piv, wl, yl, sL, LegHip, Vector3.zero, ml, "tripo walker leg");
                        tLegs[i] = piv; tLegAt[i] = at;
                    }
                    walkerSplit = true;
                    BuildLensBall(tBody, LensAnchor(wb, yb, sB, WalkerSeat, 0.5f, 0.6f, sB * 0.07f * 0.6f), sB * 0.07f);   // in the eye socket, proud of it (a ball sunk in the socket hid, captures 2026-11-16)   // the sensor lens (K)
                    if (Elite) BuildEliteParts(tBody, EliteHullBounds(tBody));
                }
                else
                {
                    // v1: one rigid mesh; pivot a little above the middle, so a lean tips the nose, not the whole walker about its feet
                    tBody = PInk.Pivot(tripoRoot, "Body", new Vector3(0, tH * 0.4f, 0));
                    var one = TripoKit.Mount(tBody, a, yaw, tH * WalkerLength, new Vector3(0.5f, 0f, 0.5f), new Vector3(0, -tH * 0.4f, 0), mat, "tripo walker");
                    if (Elite) BuildEliteParts(tBody, EliteHullBounds(tBody));
                }
                tTell = PInk.Pivot(tBody, "tell", new Vector3(0, tH * (walkerSplit ? 0.35f : 0.62f), 0));
                PInk.Ball(tTell, Vector3.zero, Vector3.one * tH * 0.16f, M(Feel.HlPalette.GovGlow, true));
                tTell.gameObject.SetActive(false);
            }
            tripoBuilt = true;
        }

        // ASSET-075 (kr0 2026-11-18): the Elite is its own unit, not a recoloured walker: the Riot Captain rig, posed by EliteView.
        void BuildEliteBody()
        {
            tripoRoot = new GameObject("tripo").transform;
            tripoRoot.SetParent(transform, false);
            eliteView = EliteView.Build(tripoRoot, tH, a => { var m = TripoKit.MakeMaterial(a, PInk.Orange); mats.Add(m); return m; });
            if (eliteView == null) { if (Application.isPlaying) Destroy(tripoRoot.gameObject); else DestroyImmediate(tripoRoot.gameObject); tripoRoot = null; return; }
            tBody = eliteView.Rig.Base;
            tTell = EliteWreck.ChestLamp(eliteView.Rig, M(Feel.HlPalette.GovGlow, true));
            tripoBuilt = true;
        }

        /// A killed Elite leaves a body that buckles and sinks (EliteWreck); other kinds burst as before.
        public void SpawnWreck() { if (eliteView != null && tripoOn && isActiveAndEnabled) EliteWreck.Spawn(eliteView.Rig, tH); }

        public void ApplyTripo(bool show)
        {
            tripoOn = show && tripoBuilt;
            if (!tripoOn) EnsurePrimitive();   // the primitive twin is built on first use, so hiding the Tripo look never leaves nothing showing
            if (primRoot != null) primRoot.gameObject.SetActive(!tripoOn);
            if (tripoRoot != null) tripoRoot.gameObject.SetActive(tripoOn);
        }

        void RenderTripo(Enemy e, float t, float stag)
        {
            // animate on twos: the pose is recomputed twelve times a second and held between (a hit snaps to its pose and holds)
            bool tick = Time.time >= nextTick;
            if (tick) nextTick = Time.time + Twos;
            if (Kind == EnemyKind.Drone)
            {
                if (tick)
                {
                    heldPos = new Vector3(0, Mathf.Sin(t * 2.1f) * tH * 0.12f, 0);
                    heldRot = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6f + stag * 25f + (e.KnockT > 0 ? 30 : 0), 0, Mathf.Cos(t * 1.1f) * 6f);
                }
                tBody.localPosition = heldPos; tBody.localRotation = heldRot;
                return;
            }
            if (eliteView != null)
            {
                eliteView.Animate(e, t, Time.time, Time.deltaTime);
                tTell.gameObject.SetActive(e.State == EState.Tell || e.State == EState.Charge || e.State == EState.Sprint || e.State == EState.Stomp);   // GDD-D146: the chest lamp burns through the sprint and the stomp too
                return;
            }
            float speed = new Vector2(e.Vx, e.Vz).magnitude;
            if (e.State == EState.Charge) speed = HlTune.WalkerChargeSpeed;
            phase += speed * Time.deltaTime * 0.9f;
            float walk = Mathf.Clamp01(speed / 2f);
            var ram = RamPose.Of(e.State, e.T);                 // the ram's drawn beats: crouch and dig, plow low, recover (QA-2)
            float lean = ram.Pitch;
            float baseY = tH * ((walkerSplit ? WalkerHipDrop : 0.4f) - ram.Drop);
            if (tick)
            {
                heldPhase = phase; heldClock = t;
                heldPos = new Vector3(0, baseY + Mathf.Abs(Mathf.Sin(phase)) * tH * 0.035f * walk, 0);
                heldRot = Quaternion.Euler(lean - stag * 22f + Mathf.Sin(t * 9f) * stag * 6f + Mathf.Cos(phase * 2f) * 2f * walk, 0, Mathf.Sin(phase) * 3.5f * walk);
            }
            tBody.localPosition = heldPos; tBody.localRotation = heldRot;
            if (walkerSplit)
            {
                // diagonal gait: front-left with rear-right, front-right with rear-left; a leg swings about its hip and lifts on the forward half
                for (int i = 0; i < 4; i++)
                {
                    float ph = heldPhase * 1.6f + (i == 0 || i == 3 ? 0f : Mathf.PI);
                    float sw = Mathf.Sin(ph) * GaitSwing * walk * ram.GaitMul;
                    bool rear = i >= 2;                                                          // sockets 2 and 3 are the rear pair
                    // GDD-D146: before a sprint the forelegs paw the road in turn (a negative angle swings the foot forward and up); a stomp lifts both
                    float paw = !rear && ram.Paw > 0f ? -ram.Paw * Mathf.Max(0f, Mathf.Sin(heldClock * 16f + (i == 0 ? 0f : Mathf.PI))) : 0f;
                    tLegs[i].localRotation = Quaternion.Euler(sw + (rear ? ram.Dig : -ram.Dig * 0.6f) + paw - (rear ? 0f : ram.Lift), 0, 0);   // the rear legs dig in, the front pair braces
                    tLegs[i].localPosition = tLegAt[i] + Vector3.up * Mathf.Max(0f, Mathf.Cos(ph)) * tH * 0.05f * walk;
                }
            }
            bool lit = e.State == EState.Tell || e.State == EState.Charge || e.State == EState.Sprint || e.State == EState.Stomp;
            tTell.gameObject.SetActive(lit);
            if (lit)
            {   // the back strip flares (GDD-D146): the tell lamp grows through a sprint's tell and a stomp's rear-up and flickers (twice a beat at most, never under reduced effects)
                float lamp = ram.Lamp > 0f ? ram.Lamp : 1f;
                bool wild = e.State == EState.Sprint && e.T > HlTune.SprintTime && !Feel.FeelSettings.Reduced;
                tTell.localScale = Vector3.one * (lamp * (wild ? 1f + 0.25f * Mathf.Sin(heldClock * 24f) : 1f));
            }
        }
    }

    // The police walker's ram as drawn poses, a pure function of the sim's state and its timer (tested in HardlightThreatTellTests).
    //   Tell (WalkerTell, 0.5 s): crouches and rocks back on its heels while the rear legs dig in, deepening to the strike.
    //   Charge: plow low, nose down, legs at full stride. Recover (WalkerRecover): slumps forward and rises, legs still splayed.
    public struct RamPose
    {
        public float Drop, Pitch, Dig, GaitMul;       // hull drop as a share of its height, hull pitch and leg dig in degrees, gait multiplier
        public float Paw, Lift, Lamp;                 // GDD-D146: the forelegs' pawing stroke and the forelegs' lift in degrees; the tell lamp's scale (0 means 1)
        public static RamPose Of(EState state, float tLeft)
        {
            switch (state)
            {
                case EState.Tell:
                {
                    float p = Mathf.Clamp01(1f - tLeft / HlTune.WalkerTell); p = p * p * (3f - 2f * p);
                    return new RamPose { Drop = 0.16f * p, Pitch = -16f * p, Dig = 30f * p, GaitMul = 0f };
                }
                case EState.Charge: return new RamPose { Drop = 0.10f, Pitch = 22f, Dig = 8f, GaitMul = 1.6f };
                case EState.Sprint:
                {
                    if (tLeft > HlTune.SprintTime)
                    {   // the tell: onto its haunches, rocked back, the forelegs pawing the road in turn, the back strip flaring
                        float k = Mathf.Clamp01(1f - (tLeft - HlTune.SprintTime) / HlTune.SprintTell); k = k * k * (3f - 2f * k);
                        return new RamPose { Drop = 0.12f * k, Pitch = -12f * k, Dig = 26f * k, GaitMul = 0f, Paw = 34f * k, Lamp = 1f + 0.5f * k };
                    }
                    return new RamPose { Drop = 0.05f, Pitch = 16f, Dig = 6f, GaitMul = 1.5f, Lamp = 1.4f };   // the run: nose down, the legs at full stride, the strip lit
                }
                case EState.Stomp:
                {   // it rears up on the hind legs, the forelegs lifted, held at the top for the blow (the Recover after it slumps the hull down)
                    float k = Mathf.Clamp01(1f - tLeft / HlTune.StompTell); k = k * k * (3f - 2f * k);
                    return new RamPose { Drop = -0.05f * k, Pitch = -30f * k, Dig = 10f * k, GaitMul = 0f, Lift = 55f * k, Lamp = 1f + 0.4f * k };
                }
                case EState.Recover:
                {
                    float r = Mathf.Clamp01(tLeft / HlTune.WalkerRecover);
                    return new RamPose { Drop = 0.08f * r, Pitch = 12f * r, Dig = 14f * r, GaitMul = 0f };
                }
                default: return new RamPose { GaitMul = 1f };
            }
        }
    }
}
