using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The Juggernaut's six Tripo parts (ASSET-048 v2, art/hardlight/meshes/juggernaut) seated by juggernaut.rig.json: every limb pivots at
    // its ball centre, and the A-pose (scale, ball position and rotation in torso units, torso height 1) is copied here from the rig file.
    // The rig's numbers are in glTF's scene frame (right-handed, +Y up, front +Z); glTFast flips X, so a point (x, y, z) reads (-x, y, z)
    // here and a rotation (x, y, z, w) reads (x, -y, -z, w). Each mesh hangs under a node turned and scaled exactly like the GLB's two
    // scene nodes (TripoKit.Yaw and NodeScale), so the mesh lands in the frame the rig was measured in.
    // Chain (the parent nearer the body): torso -> super upper arm -> super forearm; torso -> small arm; torso -> thigh -> shin (x2, the
    // left side mirrored). View only: BossView poses the pivots from the sim's Enemy.
    public sealed class JuggernautBody
    {
        public enum Part { Torso, SuperUpperArm, SuperForearm, SmallArm, ThighR, ShinR, ThighL, ShinL }
        public const int PartCount = 8;

        static Vector3 G(float x, float y, float z) => new Vector3(-x, y, z);
        static Quaternion Q(float x, float y, float z, float w) => new Quaternion(x, -y, -z, w);

        // per part: its mesh, the GLB mesh node's uniform scale, the ball centre (scene frame), the A-pose (scale, ball_at, rotation), mirror
        public struct Seat { public TripoPart Mesh; public float Node; public Vector3 Ball; public float Scale; public Vector3 At; public Quaternion Rot; public bool Mirror; public Part Parent; }

        // the GLB mesh node's scale (its matrix is a uniform scale times a small yaw); the yaw is TripoKit.Yaw
        public static float NodeScale(TripoPart p)
        {
            switch (p)
            {
                case TripoPart.JugTorso: return 1.00049f;
                case TripoPart.JugUpperArm: return 0.30015f;
                case TripoPart.JugForearm: return 0.30015f;   // r9
                case TripoPart.JugSmallArm: return 0.50024f;
                case TripoPart.JugThigh: return 0.20010f;
                case TripoPart.JugShin: return 0.60029f;      // r9
                case TripoPart.TickHull: return 0.50024f;
                case TripoPart.TickLeg: return 0.25012f;
                case TripoPart.TickLegLod1: return 0.25012f;  // decimated in place: the same node
                default: return 1f;
            }
        }

        public static readonly Seat[] Seats =
        {
            new Seat { Mesh = TripoPart.JugTorso, Node = NodeScale(TripoPart.JugTorso), Ball = Vector3.zero, Scale = 1f, At = Vector3.zero, Rot = Quaternion.identity, Parent = Part.Torso },
            // r9 (2026-11-13): super upper arm, super forearm and shin remeshed; their joints and assembly rows re-measured (fit shoulder 1.00, elbow 0.84, knee 0.83)
            new Seat { Mesh = TripoPart.JugUpperArm, Node = NodeScale(TripoPart.JugUpperArm), Ball = G(0.0745f, 0.0961f, 0.0621f),
                Scale = 1.6163f, At = G(-0.1449f, 0.1061f, -0.0889f), Rot = Q(0.2313f, 0.4414f, -0.1295f, 0.8572f), Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugForearm, Node = NodeScale(TripoPart.JugForearm), Ball = G(-0.0053f, 0.1278f, -0.0936f),
                Scale = 2.0765f, At = G(-0.3215f, -0.2152f, -0.0681f), Rot = Q(0.2721f, -0.0313f, -0.0327f, 0.9612f), Parent = Part.SuperUpperArm },
            new Seat { Mesh = TripoPart.JugSmallArm, Node = NodeScale(TripoPart.JugSmallArm), Ball = G(-0.0561f, 0.1813f, 0.0124f),
                Scale = 1.5557f, At = G(0.3412f, 0.1333f, -0.0099f), Rot = Q(0.1173f, -0.4732f, -0.0146f, 0.873f), Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugThigh, Node = NodeScale(TripoPart.JugThigh), Ball = G(0.0231f, 0.0769f, -0.0483f),
                Scale = 1.8224f, At = G(-0.1448f, -0.438f, 0.0037f), Rot = Q(0.2129f, 0.0645f, 0.1087f, 0.9689f), Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugShin, Node = NodeScale(TripoPart.JugShin), Ball = G(0.0736f, 0.2476f, -0.1663f),
                Scale = 0.945f, At = G(-0.1359f, -0.7044f, 0.0104f), Rot = Q(0f, 0.2068f, 0f, 0.9784f), Parent = Part.ThighR },
            new Seat { Mesh = TripoPart.JugThigh, Node = NodeScale(TripoPart.JugThigh), Ball = G(0.0231f, 0.0769f, -0.0483f),
                Scale = 1.8224f, At = G(0.1499f, -0.4385f, -0.0058f), Rot = Q(0.2129f, -0.0645f, -0.1087f, 0.9689f), Mirror = true, Parent = Part.Torso },
            new Seat { Mesh = TripoPart.JugShin, Node = NodeScale(TripoPart.JugShin), Ball = G(0.0736f, 0.2476f, -0.1663f),
                Scale = 0.945f, At = G(0.141f, -0.7049f, 0.0009f), Rot = Q(0f, -0.2068f, 0f, 0.9784f), Mirror = true, Parent = Part.ThighL },
        };

        // measured sockets (scene frame of the part that has the cup) and the fist, for the tests and the slam line
        public static readonly Vector3 UpperArmElbowSeat = G(0.0045f, -0.1177f, 0.094f), ThighKneeSeat = G(-0.0073f, -0.0519f, 0.0141f);
        public static readonly Vector3 ForearmTip = G(0.0067f, -0.1407f, 0.1197f);
        public const float ShinSoleY = -0.3f;                       // the shin's sole in its scene frame (rig: shin.joints.sole_y)
        // the super shoulder cup's outward axis (torso frame; glTF [-0.918, 0.089, 0.387], x flipped): the pop-out slides the pivot along it
        public static readonly Vector3 ShoulderCupAxis = new Vector3(0.918f, 0.089f, 0.387f).normalized;

        // Leg and arm lengths in torso units, from the seats: the pose maths (JuggernautPose) keeps feet and knuckles planted with them.
        public static float ThighLen => (Seats[(int)Part.ShinR].At - Seats[(int)Part.ThighR].At).magnitude;
        public static float ShinLen => (Seats[(int)Part.ShinR].Ball.y - ShinSoleY) * Seats[(int)Part.ShinR].Scale;
        /// Shoulder ball to fist tip in the A-pose (torso units): the radius the knuckle swings on.
        public static float RestReach
        {
            get
            {
                var f = Seats[(int)Part.SuperForearm];
                var tip = f.At + f.Rot * (f.Scale * (ForearmTip - f.Ball));
                return (tip - Seats[(int)Part.SuperUpperArm].At).magnitude;
            }
        }
        // the hip centre: the body pivot (lean and bob turn the torso and arms about it; the legs hang from the root)
        public static readonly Vector3 HipCentre = new Vector3(0f, -0.438f, 0f);

        public Transform Root, Body;
        public readonly Transform[] Pivots = new Transform[PartCount];
        public readonly Quaternion[] Rest = new Quaternion[PartCount];
        public readonly Vector3[] RestPos = new Vector3[PartCount];
        public readonly Renderer[] Renderers = new Renderer[PartCount];
        public float Height;          // torso units, foot sole to the top of the head, in the A-pose
        public Vector3 RootRest;      // Root.localPosition that stands the soles on the parent's origin (a crouch drops the root below it)

        public Transform this[Part p] => Pivots[(int)p];

        // A torso-frame pose (position, rotation) as a pivot under parent, whose torso-frame pose is known.
        static Transform Pivot(Transform parent, string name, Vector3 parentAt, Quaternion parentRot, Vector3 at, Quaternion rot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            var inv = Quaternion.Inverse(parentRot);
            t.localPosition = inv * (at - parentAt);
            t.localRotation = inv * rot;
            return t;
        }

        /// Builds the body under parent, scaled so it stands height tall with its soles at parent's origin. Null if a part is missing.
        public static JuggernautBody Build(Transform parent, float height, System.Func<TripoAsset, Material> material)
        {
            for (int i = 0; i < PartCount; i++) if (TripoKit.Get(Seats[i].Mesh) == null) return null;
            var b = new JuggernautBody();
            b.Root = new GameObject("juggernaut").transform;
            b.Root.SetParent(parent, false);
            b.Body = Pivot(b.Root, "body", Vector3.zero, Quaternion.identity, HipCentre, Quaternion.identity);
            var mats = new Material[System.Enum.GetValues(typeof(TripoPart)).Length];
            for (int i = 0; i < PartCount; i++)
            {
                var s = Seats[i];
                Transform pivot;
                if (i == (int)Part.Torso) pivot = Pivot(b.Body, "torso", HipCentre, Quaternion.identity, Vector3.zero, Quaternion.identity);
                else
                {
                    var ps = Seats[(int)s.Parent];
                    // legs hang from the root (the body leans without them); arms ride the body
                    bool thigh = i == (int)Part.ThighR || i == (int)Part.ThighL;
                    var host = thigh ? b.Root : s.Parent == Part.Torso ? b.Body : b.Pivots[(int)s.Parent];
                    Vector3 hostAt = host == b.Root ? Vector3.zero : host == b.Body ? HipCentre : ps.At;
                    Quaternion hostRot = host == b.Root || host == b.Body ? Quaternion.identity : ps.Rot;
                    pivot = Pivot(host, ((Part)i).ToString(), hostAt, hostRot, s.At, s.Rot);
                }
                b.Pivots[i] = pivot; b.Rest[i] = pivot.localRotation; b.RestPos[i] = pivot.localPosition;
                // holder: scene frame -> pivot frame (p - ball) * scale, mirrored in X for the left leg; node: the GLB's own nodes
                var holder = new GameObject("seat").transform;
                holder.SetParent(pivot, false);
                var sc = new Vector3(s.Mirror ? -s.Scale : s.Scale, s.Scale, s.Scale);
                holder.localScale = sc;
                holder.localPosition = -Vector3.Scale(sc, s.Ball);
                var a = TripoKit.Get(s.Mesh);
                var node = new GameObject("tripo " + a.Name).transform;
                node.SetParent(holder, false);
                node.localRotation = Quaternion.Euler(0, TripoKit.Yaw[(int)s.Mesh], 0);
                node.localScale = Vector3.one * s.Node;
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
                var mr = node.gameObject.AddComponent<MeshRenderer>();
                ref var m = ref mats[(int)s.Mesh];
                if (m == null) m = material(a);
                mr.sharedMaterial = m;
                mr.renderingLayerMask |= Feel.HlLook.ActorLayer | Feel.HlLook.EnemyLayer;
                b.Renderers[i] = mr;
            }
            // stand it on its soles and scale it to the sim's height
            float lo = float.MaxValue, hi = float.MinValue;
            var toRoot = b.Root.worldToLocalMatrix;
            foreach (var r in b.Renderers)
            {
                var mb = r.GetComponent<MeshFilter>().sharedMesh.bounds; var m = toRoot * r.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    float y = m.MultiplyPoint3x4(c).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
            }
            b.Height = hi - lo;
            float scale = height / b.Height;
            b.Root.localScale = Vector3.one * scale;
            b.Root.localPosition = b.RootRest = new Vector3(0, -lo * scale, 0);
            return b;
        }

        /// Metres per torso unit (the Root's scale).
        public float MetresPerUnit => Root.localScale.x;

        /// Slides the super shoulder pivot out of its deep seat along the cup axis (torso units; 0 = the rig's rest seat).
        public void ShoulderPop(float units) => Pivots[(int)Part.SuperUpperArm].localPosition = RestPos[(int)Part.SuperUpperArm] + ShoulderCupAxis * units;

        /// Drops the whole rig (soles and all) by units torso units: a crouch keeps its bent legs' soles on the floor this way.
        public void RootDrop(float units) => Root.localPosition = RootRest - Vector3.up * (units * Root.localScale.x);

        /// The fist in world space (the slam line starts here).
        public Vector3 Fist()
        {
            var s = Seats[(int)Part.SuperForearm];
            return Pivots[(int)Part.SuperForearm].TransformPoint(s.Scale * (ForearmTip - s.Ball));
        }

        /// Sets a pivot to its A-pose turned by delta (degrees, about the parent's axes at the ball).
        public void Turn(Part p, Vector3 delta) => Pivots[(int)p].localRotation = Quaternion.Euler(delta) * Rest[(int)p];
    }

    // The Juggernaut's poses as pure functions of the sim's Enemy and the sim tick (H3 plan, 2026-11-13; canon anim-lope-v1 and
    // anim-fight-v1). Nothing here reads engine time: every timing is in 60 Hz sim ticks from Enemy fields (T, Stag, Weak, Guard,
    // Dropping, State) and the ticks at which the view saw a state change (Memory), so two views fed the same snapshots pose the same.
    // BossView applies a Pose to the JuggernautBody pivots; the tests call Step and Compute directly.
    // Angles in degrees. Hip: forward flex is positive here (BossView turns the thigh by -Hip about X). Knee: bend is positive.
    // Shoulder, Elbow, SmallArm: euler deltas as JuggernautBody.Turn takes them (negative X lifts the super arm forward and up).
    public static class JuggernautPose
    {
        public const int Hz = 60;
        // the lope (plan item 2): lean, hip and knee ranges, the knuckle plant, the stride and the bob
        public static float Lean = 25f, HipFront = 26f, HipBack = 14f, HeelLift = 8f, KneeBend = 18f, SwingKnee = 14f, SmallArmSwing = 12f, PlantFlex = 55f, PlantElbow = 20f, SwingElbow = 15f, PlantRoll = 4f;   // roll 4, not the plan's 6: at 6 the shoulder shifts 0.5 m sideways and the knuckle skate reads 11 % of the stride
        public static float BobM = 0.10f, StrideM = 7f, WalkFull = 1.0f;          // stride at BossHeight (scales with e.H); full lope above this speed (m/s)
        public const float PlantShare = 1f / 3f;                                  // the knuckle plant holds a third of the cycle
        // The hips swing asymmetrically (2026-11-13 retune): forward to HipFront, never back past HipBack, so the rear hip stays inside
        // the rig note's -15 degrees in every state; the long front reach is the canon lope's. The swing's anticipation is a heel lift
        // (HeelLift on the knee), not a dip of the hip behind HipBack.
        // the shoulder pop-out (item 1): 0.20 torso units out along the cup axis, out over 6 ticks, back over 12
        public static float PopOutU = 0.20f; public const int PopUp = 6, PopDown = 12; public const float PopLead = 0.9f;   // the pop starts at this gait phase, ahead of the plant
        // landing (item 3): crouch on touchdown, hold 15 ticks, settle over 30
        public static float LandKnee = 30f, LandHip = 35f, LandLean = 20f; public const int LandHold = 15, LandSettle = 30;
        // slam (item 3): the arm rises with a crouch over 18 ticks, hangs at the top, drops in the tell's last 4 ticks, impact held 24, recover over 45
        public static float SlamRaise = 150f, SlamKnee = 20f, SlamLean = 10f, ImpactFlex = 75f, ImpactLean = 30f, ImpactKnee = 25f, ImpactHip = 30f;
        public const int SlamRise = 18, SlamDrop = 4, ImpactHold = 24, ImpactSettle = 45;
        // block (item 4): plates full at 21 ticks of the 30-tick tell, held 9, then the forearm folds behind them over 6 ticks; off over 12
        public static float BlockFlex = 55f, BlockYaw = 30f, CoverYaw = 25f, CoverRoll = 25f, BlockElbow = 40f, BlockLean = 6f;
        public const int SpreadTicks = 21, CoverTicks = 6, BlockOff = 12;
        // stagger, charge, roar, recover (item 4)
        public static float StagLean = 25f, ChargeLean = 22f, TellLean = 10f, RoarLean = 18f, RoarOut = 35f, RoarFlex = 40f;
        public const int StagSnap = 6, RecoverRise = 60;
        // the core window (item 5): vents slide apart over 12 ticks, a 2 Hz pulse from the sim's Weak timer
        public const int CoreSlide = 12; public const float CorePulseHz = 2f;

        public struct Dims { public float ThighLen, ShinLen, Reach, MetresPerUnit; }
        public static Dims DimsFor(float metresPerUnit) => new Dims { ThighLen = JuggernautBody.ThighLen, ShinLen = JuggernautBody.ShinLen, Reach = JuggernautBody.RestReach, MetresPerUnit = metresPerUnit };

        // What the view has seen: the ticks of the last state changes, the distance travelled, the shoulder pop-out slide.
        public struct Memory
        {
            public bool Init; public int Tick; public EState Prev; public bool WasDropping, WasOpen; public float PrevX, PrevZ, PrevStag;
            public float Travel, Speed, StagMax, Pop;
            public int LandTick, GuardTick, BlockEndTick, SlamTick, ImpactTick, RecoverTick, StagTick, CoreTick, CoreShutTick;
            public static Memory Empty => new Memory { LandTick = Never, GuardTick = Never, BlockEndTick = Never, SlamTick = Never, ImpactTick = Never, RecoverTick = Never, StagTick = Never, CoreTick = Never, CoreShutTick = Never };
        }
        public const int Never = int.MinValue / 2;

        public struct Pose
        {
            public float Lean, Roll, BodyLiftM, RootDropU;
            public float HipR, KneeR, HipL, KneeL;
            public Vector3 Shoulder, Elbow, SmallArm;
            public float Pop, Spread, Cover, Raise, Impact, Core, CorePulse;
            public bool Plant;   // the knuckle is planted this tick (the lope)
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        /// 1 for hold ticks from t = 0, then eased down to 0 over settle ticks; 0 before t = 0.
        public static float Hold(int t, int hold, int settle) => t < 0 ? 0f : t < hold ? 1f : 1f - Smooth((t - hold) / (float)settle);
        static float Ramp(int t, int over) => t < 0 ? 0f : Mathf.Clamp01(t / (float)over);

        public static float StrideFor(float height) => StrideM * height / HlRoster.BossHeight;

        /// Advances the memory to this tick from the snapshot (idempotent for a repeated tick). Call once per sim tick before Compute.
        public static void Step(Enemy e, int tick, ref Memory m)
        {
            if (!m.Init)
            {
                m = Memory.Empty; m.Init = true; m.Tick = tick; m.Prev = e.State; m.WasDropping = e.Dropping; m.WasOpen = e.CoreOpen;
                m.PrevX = e.X; m.PrevZ = e.Z; m.PrevStag = e.Stag;
                if (e.Stag > 0) { m.StagTick = tick - StagSnap; m.StagMax = e.Stag; }
                if (e.CoreOpen) m.CoreTick = tick - CoreSlide;
                if (e.State == EState.Slam) m.SlamTick = tick;
                if (e.Blocking) m.GuardTick = tick - CoverTicks;
                return;
            }
            if (tick == m.Tick) return;
            int dtk = Mathf.Max(1, tick - m.Tick); m.Tick = tick;
            // distance travelled on the ground drives the gait; a drop does not
            float dx = e.X - m.PrevX, dz = e.Z - m.PrevZ; float d = Mathf.Sqrt(dx * dx + dz * dz); m.PrevX = e.X; m.PrevZ = e.Z;
            if (e.Dropping || m.WasDropping) d = 0f;
            m.Travel += d;
            m.Speed = Mathf.Lerp(m.Speed, d * Hz / dtk, 0.3f);
            if (m.WasDropping && !e.Dropping) m.LandTick = tick;
            m.WasDropping = e.Dropping;
            if (e.State != m.Prev)
            {
                if (e.State == EState.Slam) m.SlamTick = tick;
                if (m.Prev == EState.Slam && e.State == EState.Recover) m.ImpactTick = tick;
                if (m.Prev == EState.Charge && e.State == EState.Recover) m.RecoverTick = tick;
                if (m.Prev == EState.Block && e.State != EState.Block) { m.BlockEndTick = tick; m.GuardTick = Never; }
                m.Prev = e.State;
            }
            if (e.Blocking && m.GuardTick == Never) m.GuardTick = tick;
            if (!e.Blocking && e.State != EState.Block) m.GuardTick = Never;
            if (e.Stag > 0 && m.PrevStag <= 0) { m.StagTick = tick; m.StagMax = e.Stag; }
            else if (e.Stag > m.StagMax) m.StagMax = e.Stag;
            m.PrevStag = e.Stag;
            if (e.CoreOpen && !m.WasOpen) m.CoreTick = tick;
            if (!e.CoreOpen && m.WasOpen) m.CoreShutTick = tick;
            m.WasOpen = e.CoreOpen;
            // the shoulder pops out for a block, a slam, an impact or a knuckle plant (from the swing's hold, so it is out when the knuckle lands), and slides back after
            float ph = Phase(e, m);
            bool plant = Walk(m) > 0.05f && (ph < PlantShare || ph > PopLead);
            bool want = e.State == EState.Block || e.State == EState.Slam || (m.Prev == EState.Recover && Hold(tick - m.ImpactTick, ImpactHold, ImpactSettle) > 0.01f) || plant || (m.BlockEndTick != Never && tick - m.BlockEndTick < BlockOff);
            m.Pop = Mathf.MoveTowards(m.Pop, want ? 1f : 0f, dtk * (want ? 1f / PopUp : 1f / PopDown));
        }

        public static float Walk(in Memory m) => Mathf.Clamp01(m.Speed / WalkFull);
        public static float Phase(Enemy e, in Memory m) { float u = m.Travel / StrideFor(e.H); return u - Mathf.Floor(u); }

        /// The hip flex (deg, forward positive) that puts the sole targetZ torso units ahead of the hip with the knee bent kneeDeg.
        public static float SolveHip(float targetZ, float kneeDeg, in Dims d)
        {
            float lg = d.ThighLen + d.ShinLen, k = kneeDeg * Mathf.Deg2Rad;
            float h = Mathf.Asin(Mathf.Clamp(targetZ / lg, -0.99f, 0.99f)) + k * d.ShinLen / lg;
            for (int i = 0; i < 3; i++)
            {
                float f = d.ThighLen * Mathf.Sin(h) + d.ShinLen * Mathf.Sin(h - k) - targetZ;
                float df = d.ThighLen * Mathf.Cos(h) + d.ShinLen * Mathf.Cos(h - k);
                if (Mathf.Abs(df) < 1e-4f) break;
                h -= f / df;
            }
            return h * Mathf.Rad2Deg;
        }

        /// How far (torso units) the sole rises above its straight-leg position at this hip flex and knee bend.
        public static float Lift(float hipDeg, float kneeDeg, in Dims d)
        {
            float h = hipDeg * Mathf.Deg2Rad, k = kneeDeg * Mathf.Deg2Rad;
            return d.ThighLen + d.ShinLen - (d.ThighLen * Mathf.Cos(h) + d.ShinLen * Mathf.Cos(h - k));
        }

        /// The share of the gait cycle a foot stays planted: the travel the hip covers from HipFront to -HipBack over the stride.
        public static float StanceShare(float height, in Dims d)
        {
            float lg = d.ThighLen + d.ShinLen, strideU = StrideFor(height) / d.MetresPerUnit;
            return Mathf.Clamp(lg * (Mathf.Sin(HipFront * Mathf.Deg2Rad) + Mathf.Sin(HipBack * Mathf.Deg2Rad)) / strideU, 0.3f, 0.9f);
        }

        // One leg over the gait cycle (u in [0, 1): 0 is this foot's plant). Stance holds the sole still in the world (the hip flex runs
        // in sine space while the body travels, from HipFront to -HipBack), then the swing lifts the heel (anticipation), snaps the leg
        // forward and holds it before the plant: a drawn step, not a sine.
        static void Leg(float u, float fs, float walk, in Dims d, out float hip, out float knee, out float lift)
        {
            float lg = d.ThighLen + d.ShinLen, sf = Mathf.Sin(HipFront * Mathf.Deg2Rad), sb = Mathf.Sin(HipBack * Mathf.Deg2Rad);
            if (u < fs)
            {
                float p = u / fs;
                knee = KneeBend * Mathf.Sin(Mathf.PI * p) * walk;
                hip = SolveHip(lg * (sf - (sf + sb) * p), knee, d) * walk;
                lift = Lift(hip, knee, d);
            }
            else
            {
                float q = (u - fs) / (1f - fs);
                float heel = q < 0.3f ? Mathf.Sin(Mathf.PI * q / 0.3f) * HeelLift : 0f;
                float h = q < 0.3f ? -HipBack : Mathf.Lerp(-HipBack, HipFront, Smooth((q - 0.3f) / 0.55f));
                hip = h * walk; knee = (SwingKnee * Mathf.Sin(Mathf.PI * q) + heel) * walk; lift = 0f;
            }
        }

        /// The pose for this tick. Pure: the same Enemy, tick and Memory give the same Pose.
        public static Pose Compute(Enemy e, int tick, in Memory m, in Dims d)
        {
            var p = new Pose();
            float walk = Walk(m), u = Phase(e, m);
            float strideU = StrideFor(e.H) / d.MetresPerUnit, fs = StanceShare(e.H, d);
            // ---- the lope: two feet and a knuckle
            Leg(u, fs, walk, d, out float hipL, out float kneeL, out float liftL);          // the left foot plants with the knuckle
            float ur = u + 0.5f; if (ur >= 1f) ur -= 1f;
            Leg(ur, fs, walk, d, out float hipR, out float kneeR, out float liftR);
            p.HipL = hipL; p.KneeL = kneeL; p.HipR = hipR; p.KneeR = kneeR;
            float drop = Mathf.Max(liftL, liftR);
            float flex, elbow, plantW = 0f;
            float a0 = PlantFlex * Mathf.Deg2Rad;
            if (u < PlantShare)
            {   // the knuckle holds its place on the ground while the body goes by: the flex runs in sine space over a third of the stride
                float q = u / PlantShare;
                flex = Mathf.Asin(Mathf.Clamp(Mathf.Sin(a0) - q * (strideU * PlantShare) / d.Reach, -0.99f, 0.99f)) * Mathf.Rad2Deg;
                elbow = PlantElbow; plantW = Mathf.Sin(Mathf.PI * q); p.Plant = walk > 0.05f;
            }
            else
            {   // the swing: a dip back (anticipation), a fast arc forward (the smear), then a hold before the plant
                float q = (u - PlantShare) / (1f - PlantShare);
                float a1 = Mathf.Asin(Mathf.Clamp(Mathf.Sin(a0) - (strideU * PlantShare) / d.Reach, -0.99f, 0.99f)) * Mathf.Rad2Deg;
                flex = q < 0.3f ? a1 - 10f * Mathf.Sin(Mathf.PI * q / 0.3f) : Mathf.Lerp(a1, PlantFlex, Smooth((q - 0.3f) / 0.5f));
                elbow = PlantElbow + SwingElbow * Mathf.Sin(Mathf.PI * q);
            }
            p.Shoulder = new Vector3(-flex * walk, 0f, 0f);
            p.Elbow = new Vector3(elbow * walk, 0f, 0f);
            p.SmallArm = new Vector3(SmallArmSwing * Mathf.Sin(2f * Mathf.PI * u) * walk, 0f, 0f);
            p.Lean = Lean * walk; p.Roll = -PlantRoll * plantW * walk;
            p.BodyLiftM = -BobM * (0.5f - 0.5f * Mathf.Cos(4f * Mathf.PI * u)) * walk;
            // ---- in the air, and the landing crouch
            if (e.Dropping) { p.HipL += 15f; p.HipR += 15f; p.KneeL += 25f; p.KneeR += 25f; drop = 0f; }
            float land = Hold(tick - m.LandTick, LandHold, LandSettle);
            if (land > 0f)
            {
                p.HipL += LandHip * land; p.HipR += LandHip * land; p.KneeL += LandKnee * land; p.KneeR += LandKnee * land;
                p.Lean += LandLean * land; p.Shoulder.x -= 40f * land; p.Elbow.x += 15f * land; p.SmallArm.z += 20f * land;
                drop = Mathf.Max(drop, Lift(LandHip * land, LandKnee * land, d));
            }
            // ---- the block (GDD-D105 hooks BlockTelling, Blocking, Ricochet read by BossView)
            float spread = 0f, cover = 0f;
            if (e.State == EState.Block)
            {
                spread = e.Guard ? 1f : Mathf.Clamp01((HlRoster.BlockTell - e.T) / HlRoster.BlockTell * (HlRoster.BlockTell * Hz / SpreadTicks));
                cover = e.Blocking ? Ramp(tick - m.GuardTick, CoverTicks) : 0f;
            }
            else if (m.BlockEndTick != Never) { spread = 1f - Ramp(tick - m.BlockEndTick, BlockOff); cover = spread; }
            if (spread > 0f)
            {
                p.Shoulder += new Vector3(-BlockFlex * spread, -BlockYaw * spread - CoverYaw * cover, CoverRoll * cover);
                p.Elbow.x += BlockElbow * spread; p.Lean += BlockLean * spread;
            }
            p.Spread = spread; p.Cover = cover;
            // ---- the slam: wind-up (rise and crouch), the hang at the top, the drop, the impact pose, the slow recovery
            float raise = 0f, impact = 0f;
            if (e.State == EState.Slam)
            {
                raise = Smooth(Ramp(tick - m.SlamTick, SlamRise));
                float left = e.T * Hz;                                            // ticks left in the tell; the sim flips to Recover when T runs out
                if (e.T > 0f && left < SlamDrop) impact = 1f - left / SlamDrop;
                raise *= 1f - impact;
            }
            else if (m.Prev == EState.Recover && m.ImpactTick != Never) impact = Hold(tick - m.ImpactTick, ImpactHold, ImpactSettle);
            if (raise > 0f)
            {
                p.Shoulder.x -= SlamRaise * raise; p.Elbow.x -= 20f * raise;
                p.KneeL += SlamKnee * raise; p.KneeR += SlamKnee * raise; p.HipL += 10f * raise; p.HipR += 10f * raise; p.Lean += SlamLean * raise;
                drop = Mathf.Max(drop, Lift(10f * raise, SlamKnee * raise, d));
            }
            if (impact > 0f)
            {
                p.Shoulder.x -= ImpactFlex * impact; p.Elbow.x += 10f * impact; p.Lean += ImpactLean * impact;
                p.KneeL += ImpactKnee * impact; p.KneeR += ImpactKnee * impact; p.HipL += ImpactHip * impact; p.HipR += ImpactHip * impact;
                p.SmallArm.x -= 20f * impact;
                drop = Mathf.Max(drop, Lift(ImpactHip * impact, ImpactKnee * impact, d));
            }
            p.Raise = raise; p.Impact = impact;
            // ---- charge, tell, roar, the recovery after a charge
            if (e.State == EState.Charge) { p.Lean += ChargeLean; p.Shoulder.x += 20f; p.Elbow.x += 10f; p.SmallArm.x -= 15f; }
            else if (e.State == EState.Tell) p.Lean += TellLean;
            else if (e.State == EState.Roar) { p.Lean -= RoarLean; p.Shoulder += new Vector3(-RoarFlex, 0f, RoarOut); p.SmallArm += new Vector3(-RoarFlex, 0f, -RoarOut); p.Elbow.x += 30f; }
            else if (e.State == EState.Recover && m.RecoverTick != Never && impact <= 0f) p.Lean += ChargeLean * (1f - Smooth(Ramp(tick - m.RecoverTick, RecoverRise)));
            // ---- the stagger: a 6-tick snap back, then it comes back over the sim's Stag
            if (e.Stag > 0f && m.StagTick != Never)
            {
                int t = tick - m.StagTick;
                float snap = t < StagSnap ? Ramp(t, StagSnap) : Mathf.Clamp01(e.Stag / Mathf.Max(0.01f, m.StagMax));
                p.Lean -= StagLean * snap; p.Shoulder.x += 15f * snap; p.SmallArm.x += 15f * snap;
            }
            p.RootDropU = drop;
            p.Pop = Smooth(m.Pop);
            // ---- the core window (GDD-D105 hook CoreOpen): vents slide apart, the lens pulses at 2 Hz from the sim's Weak timer
            p.Core = e.CoreOpen ? Smooth(Ramp(tick - m.CoreTick, CoreSlide)) : m.CoreShutTick != Never ? 1f - Smooth(Ramp(tick - m.CoreShutTick, CoreSlide)) : 0f;
            p.CorePulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * CorePulseHz * e.Weak);
            return p;
        }
    }
}
