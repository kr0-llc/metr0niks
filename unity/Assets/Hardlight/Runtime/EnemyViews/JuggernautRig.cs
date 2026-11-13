using System;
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
                mr.renderingLayerMask |= Feel.HlLook.ActorLayer;   // the boss takes the mechs' 6 px line (plan item 7; EnemyView.MarkActorParts agrees)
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

    // The Juggernaut's poses as pure functions of the sim's Enemy snapshot and the sim tick (H3; canon anim-lope-v1 and anim-fight-v1).
    // Nothing here keeps history or reads engine time: every clock is a sim timer (T for the slam, tell, charge, recover, block and roar;
    // Weak for the core window and the block drop; Stag for the stagger; BlockCd and Aux, which landRoster sets together, for the landing),
    // and the gait phase is the sim tick at the state's nominal cadence. Two views, built at any tick, at any frame rate, on any machine,
    // pose the same tick of the same raid identically (review round 1, must-fixes 1 to 3). BossView applies a Pose to the JuggernautBody.
    // Angles in degrees. Hip: forward flex is positive (BossView turns the thigh by -Hip about X). Knee: bend is positive.
    // Shoulder, Elbow, SmallArm: euler deltas as JuggernautBody.Turn takes them (negative X lifts the super arm forward and up).
    public static class JuggernautPose
    {
        public const int Hz = 60;
        public const int Never = int.MinValue / 2;   // a clock that is not running
        // the lope (plan item 2): lean, hip and knee ranges, the knuckle plant, the stride and the bob
        public static float Lean = 25f, HipFront = 26f, HipBack = 14f, HeelLift = 8f, KneeBend = 18f, SwingKnee = 14f, SmallArmSwing = 12f, PlantFlex = 55f, PlantElbow = 20f, SwingElbow = 15f, PlantRoll = 4f;   // roll 4, not the plan's 6: at 6 the shoulder shifts 0.5 m sideways and the knuckle skate reads 11 % of the stride
        public static float BobM = 0.10f, StrideM = 7f;                           // stride at BossHeight (scales with e.H)
        public const float PlantShare = 1f / 3f;                                  // the knuckle plant holds a third of the cycle
        // The hips swing asymmetrically: forward to HipFront, never back past HipBack (the rig note's -15); the swing's anticipation is a heel
        // lift on the knee. The cadence is fixed per state (the nominal speed over the stride) and the amplitude follows the sim's speed, so a
        // planted sole and knuckle stay put at any speed the sim reaches (sweep = speed x stance time).
        // the shoulder pop-out (item 1): 0.20 torso units out along the cup axis, out over 6 ticks, back over 12
        public static float PopOutU = 0.20f; public const int PopUp = 6, PopDown = 12; public const float PopLead = 0.9f;   // the plant pop starts at this gait phase
        // landing (item 3): crouch on touchdown, hold 15 ticks, settle over 30
        public static float LandKnee = 30f, LandHip = 35f, LandLean = 20f; public const int LandHold = 15, LandSettle = 30;
        // slam (item 3, GF-1): the arm rises overhead over 18 ticks while the body crouches and rears back 18 degrees, hangs to tick 74, drops
        // in the tell's last 4 ticks; impact (fist in the ground, torso down 30) held 24 ticks, eased out over 45, all inside the 120-tick Recover
        public static float SlamRaise = 150f, SlamKnee = 26f, SlamHip = 16f, SlamRearBack = 18f, ImpactFlex = 75f, ImpactLean = 30f, ImpactKnee = 25f, ImpactHip = 30f;
        public const int SlamRise = 18, SlamDrop = 4, ImpactHold = 24, ImpactSettle = 45;
        // block (item 4): plates full at 21 ticks of the 30-tick tell, then the forearm folds behind them over 6 ticks; off over 12
        public static float BlockFlex = 55f, BlockYaw = 30f, CoverYaw = 25f, CoverRoll = 25f, BlockElbow = 40f, BlockLean = 6f;
        public const int SpreadTicks = 21, CoverTicks = 6, BlockOff = 12;
        // the charge tell (review must-fix 4): a crouch, a 24 degree lean and the super arm drawn back, in over 8 ticks and held for the tell
        public static float TellLean = 24f, TellKnee = 28f, TellHip = 30f, TellDraw = 40f, TellElbow = 35f, TellSmall = 25f; public const int TellIn = 8;
        // the charge on top of the lope lean, the recovery after it, stagger and roar (item 4)
        public static float ChargeLean = 10f, StagLean = 25f, RoarLean = 18f, RoarOut = 35f, RoarFlex = 40f;
        public const int ChargeIn = 6, StagSnap = 6, StagOut = 20, RecoverRise = 60, RoarIn = 8;
        // the stride fades out over StrideOut ticks as a charge stops (on the charge's own phase) and in over StrideIn ticks when Hunt resumes,
        // so the gait phase only changes formula while no stride shows (round 3: no jump across Charge, Recover, Hunt)
        public const int StrideOut = 12, StrideIn = 12, OffFade = 12;
        // the core window (item 5, GF-3): vents slide apart over 12 ticks, the lens pulses at 2 Hz from the sim's Weak timer
        public const int CoreSlide = 12; public const float CorePulseHz = 2f;
        // the ricochet pulse (GF-2): ticks at full glow after a red bolt leaves the shield, then the fade
        public const int RicochetHold = 6, RicochetFade = 4;   // 6 ticks (100 ms): 4 (67 ms) was at the edge of what reads (game-feel round 2)

        public struct Dims { public float ThighLen, ShinLen, Reach, MetresPerUnit; }
        public static Dims DimsFor(float metresPerUnit) => new Dims { ThighLen = JuggernautBody.ThighLen, ShinLen = JuggernautBody.ShinLen, Reach = JuggernautBody.RestReach, MetresPerUnit = metresPerUnit };

        public struct Pose
        {
            public float Lean, Roll, BodyLiftM, RootDropU;
            public float HipR, KneeR, HipL, KneeL;
            public Vector3 Shoulder, Elbow, SmallArm;
            public float Pop, Spread, Cover, Raise, Impact, Core, CorePulse, Tell, RicochetPulse, Walk, Phase;
            public bool Plant;   // the knuckle is planted this tick (the lope)
        }

        // Ticks since each beat started, read from the sim's timers (Never when that beat is not running).
        public struct Clocks
        {
            public int Land, BlockTell, Guard, Drop, Slam, Impact, Tell, Charge, Rise, Stag, Roar, Open, HuntIn;
            public bool SlamRecover;
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        /// 1 for hold ticks from t = 0, then eased down to 0 over settle ticks; 0 before t = 0.
        public static float Hold(int t, int hold, int settle) => t < 0 ? 0f : t < hold ? 1f : 1f - Smooth((t - hold) / (float)settle);
        static float Ramp(int t, int over) => t < 0 ? 0f : Mathf.Clamp01(t / (float)over);
        static int Ticks(float seconds) => Mathf.RoundToInt(seconds * Hz);

        public static float StrideFor(float height) => StrideM * height / HlRoster.BossHeight;

        /// The sim's speed for this state (m/s): BossSpeed, or BossChargeSpeed in a charge, x BossEnrageSpeed in phase 3.
        public static float NominalSpeed(Enemy e, bool charge) => (charge ? HlRoster.BossChargeSpeed : HlRoster.BossSpeed) * (e.Phase >= 3 ? HlRoster.BossEnrageSpeed : 1f);

        /// Ticks since each beat began, from the sim's own timers.
        public static Clocks ClocksOf(Enemy e)
        {
            var c = new Clocks { Land = Never, BlockTell = Never, Guard = Never, Drop = Never, Slam = Never, Impact = Never, Tell = Never, Charge = Never, Rise = Never, Stag = Never, Roar = Never, Open = Never, HuntIn = Never };
            // landRoster sets BlockCd = BlockFirst and Aux = BossSlamEvery / 2 on every landing and bossAI counts both down each tick: while
            // they still agree, the time since the landing is what both have counted
            float sinceBlockCd = HlRoster.BlockFirst - e.BlockCd, sinceAux = HlRoster.BossSlamEvery * 0.5f - e.Aux;
            if (!e.Dropping && sinceBlockCd >= 0f && Mathf.Abs(sinceBlockCd - sinceAux) < 0.5f / Hz) c.Land = Ticks(sinceBlockCd);
            switch (e.State)
            {
                case EState.Block:
                    if (e.Guard) c.Guard = Ticks(HlRoster.BlockHold - e.T); else c.BlockTell = Ticks(HlRoster.BlockTell - e.T);
                    break;
                case EState.Slam: c.Slam = Ticks(HlRoster.BossSlamTell - e.T); break;
                case EState.Tell: c.Tell = Ticks(HlRoster.BossTell - e.T); break;
                case EState.Charge: c.Charge = Ticks(HlRoster.BossCharge - e.T); break;
                case EState.Roar: c.Roar = Ticks(HlRoster.BossRoar - e.T); break;
                case EState.Recover:
                    // doSlam sets Weak = BossWeakTime and T = 2 x BossRecover on the same tick, and both count down every tick after
                    c.SlamRecover = e.Weak > 0f && Mathf.Abs((e.Weak - e.T) - (HlRoster.BossWeakTime - 2f * HlRoster.BossRecover)) < 2f / Hz;
                    if (c.SlamRecover) c.Impact = Ticks(2f * HlRoster.BossRecover - e.T); else c.Rise = Ticks(HlRoster.BossRecover - e.T);
                    break;
            }
            // a block that ran out (or met a Perfect) drops with Weak = CoreTime, which counts down from there; BlockCd says the block began
            // recently enough for this Weak to be its window (a slam's Weak passing CoreTime is seconds after any block)
            if (e.State != EState.Block && !c.SlamRecover && e.Weak > 0f && e.Weak <= HlRoster.CoreTime + 0.5f / Hz)
            {
                float since = (e.Phase >= 3 ? HlRoster.BlockEveryEnraged : HlRoster.BlockEvery) - e.BlockCd;
                int drop = Ticks(HlRoster.CoreTime - e.Weak);
                if (since * Hz >= drop && since <= HlRoster.BlockTell + HlRoster.BlockHold + (drop + 2f) / Hz) c.Drop = drop;
            }
            if (e.Stag > 0f) c.Stag = e.Stag <= HlTune.StaggerTime ? Ticks(HlTune.StaggerTime - e.Stag) : StagSnap;   // a Tandem's longer stagger is in at once
            if (e.CoreOpen) c.Open = c.SlamRecover ? c.Impact : c.Drop != Never ? c.Drop : CoreSlide;   // a window opened any other way is simply open
            if (e.State == EState.Hunt)
            {
                // back in Hunt after a charge: bossCharge set Cd = BossCooldown (x BossEnrageCooldown in phase 3) as Recover began, counting down
                int afterCharge = Ticks(BossCooldownAt(e) - e.Cd) - Ticks(HlRoster.BossRecover);
                // back in Hunt after a slam: doSlam set Weak = BossWeakTime as its 2 x BossRecover Recover began
                int afterSlam = e.Weak > HlRoster.CoreTime ? Ticks(HlRoster.BossWeakTime - e.Weak) - Ticks(2f * HlRoster.BossRecover) : Never;
                if (afterCharge >= 0 && afterCharge < StrideIn) c.HuntIn = afterCharge;
                else if (afterSlam >= 0 && afterSlam < StrideIn) c.HuntIn = afterSlam;
            }
            return c;
        }

        /// The cooldown bossCharge sets as a charge ends.
        public static float BossCooldownAt(Enemy e) => HlRoster.BossCooldown * (e.Phase >= 3 ? HlRoster.BossEnrageCooldown : 1f);

        /// True while the gait runs at the charge's cadence: the charge, and the Recover that ends it (a slam's Recover is not one).
        static bool ChargeGait(Enemy e, in Clocks c) => e.State == EState.Charge || c.Rise != Never;

        /// The gait phase in [0, 1) at this tick: the sim tick at the cadence of the gait that shows (Hunt's, or the charge's through the charge
        /// and its Recover). One formula per cadence, so the phase never jumps while a stride shows; it changes cadence only at zero stride.
        public static float Phase(Enemy e, int tick)
        {
            var c = ClocksOf(e);
            double rate = NominalSpeed(e, ChargeGait(e, c)) / (Hz * (double)StrideFor(e.H)), u = tick * rate;
            return (float)(u - Math.Floor(u));
        }

        /// Ticks a full stride takes at this state's cadence.
        public static float CycleTicks(Enemy e) => StrideFor(e.H) * Hz / NominalSpeed(e, ChargeGait(e, ClocksOf(e)));

        /// How much of the lope shows. Hunt: the sim's speed over the nominal (the cadence is fixed and the sweep scales with it, so a slow boss
        /// takes short planted steps), eased in over StrideIn ticks after a charge or slam, and faded while staggered or shut off. Charge: eased
        /// in over ChargeIn ticks; its Recover: eased out over StrideOut. Anything else: none.
        public static float Walk(Enemy e)
        {
            if (e.Dropping) return 0f;
            var c = ClocksOf(e);
            if (e.State == EState.Charge) return Ramp(c.Charge, ChargeIn);
            if (c.Rise != Never) return 1f - Ramp(c.Rise, StrideOut);
            if (e.State != EState.Hunt) return 0f;
            float w = Mathf.Clamp01(new Vector2(e.Vx, e.Vz).magnitude / NominalSpeed(e, false));
            if (c.HuntIn != Never) w *= Ramp(c.HuntIn, StrideIn);
            if (e.Stag > 0f) w *= 1f - Ramp(Ticks(e.Stag), StagOut);   // the sim stands still while staggered (its velocity is stale)
            if (e.Off > 0f) w *= 1f - Ramp(Ticks(e.Off), OffFade);     // and while shut off
            return w;
        }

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

        // One leg over the gait cycle (u in [0, 1): 0 is this foot's plant). Stance holds the sole still: the sole's target slides back by
        // walk x the stride share while the body travels speed x the stance time, which is the same distance; then the swing lifts the heel,
        // snaps the leg forward and holds it before the plant: a drawn step, not a sine.
        static void Leg(float u, float fs, float walk, in Dims d, out float hip, out float knee, out float lift)
        {
            float lg = d.ThighLen + d.ShinLen, sf = Mathf.Sin(HipFront * Mathf.Deg2Rad), sb = Mathf.Sin(HipBack * Mathf.Deg2Rad);
            if (u < fs)
            {
                float p = u / fs;
                knee = KneeBend * Mathf.Sin(Mathf.PI * p) * walk;
                hip = SolveHip(walk * lg * (sf - (sf + sb) * p), knee, d);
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

        // The knuckle's shoulder flex: during the plant the fist's reach shrinks by exactly the ground the body covers (walk x a third of the
        // stride), so it stays put; the swing dips back, arcs forward fast and holds.
        static float Knuckle(float u, float walk, float strideU, in Dims d, out float elbow, out float plantW)
        {
            float s0 = walk * Mathf.Sin(PlantFlex * Mathf.Deg2Rad), travel = walk * strideU * PlantShare / d.Reach;
            float a1 = Mathf.Asin(Mathf.Clamp(s0 - travel, -0.99f, 0.99f)) * Mathf.Rad2Deg, a0 = Mathf.Asin(Mathf.Clamp(s0, -0.99f, 0.99f)) * Mathf.Rad2Deg;
            if (u < PlantShare)
            {
                float q = u / PlantShare;
                elbow = PlantElbow * walk; plantW = Mathf.Sin(Mathf.PI * q);
                return Mathf.Asin(Mathf.Clamp(s0 - q * travel, -0.99f, 0.99f)) * Mathf.Rad2Deg;
            }
            float r = (u - PlantShare) / (1f - PlantShare);
            elbow = (PlantElbow + SwingElbow * Mathf.Sin(Mathf.PI * r)) * walk; plantW = 0f;
            return r < 0.3f ? a1 - 10f * walk * Mathf.Sin(Mathf.PI * r / 0.3f) : Mathf.Lerp(a1, a0, Smooth((r - 0.3f) / 0.5f));
        }

        /// The ricochet glow pulse for a bolt that left the shield ageTicks ago (Never: none): full for RicochetHold ticks, then fading.
        public static float RicochetPulse(int ageTicks) => ageTicks < 0 ? 0f : ageTicks < RicochetHold ? 1f : 1f - Ramp(ageTicks - RicochetHold, RicochetFade);

        /// The pose for this tick. Pure: the same Enemy fields and tick give the same Pose. ricochetAge: ticks since this boss's newest red
        /// bolt left the shield (the sim's Orb Life), or Never.
        public static Pose Compute(Enemy e, int tick, in Dims d, int ricochetAge = Never)
        {
            var p = new Pose();
            var c = ClocksOf(e);
            float land = Hold(c.Land, LandHold, LandSettle);
            // the block's spread first: the lope comes in as the plates go down (a dropped block does not stack on a stride)
            float spread = 0f, cover = 0f;
            if (c.BlockTell != Never) spread = Ramp(c.BlockTell, SpreadTicks);
            else if (c.Guard != Never) { spread = 1f; cover = Ramp(c.Guard, CoverTicks); }
            else if (c.Drop != Never) { spread = 1f - Ramp(c.Drop, BlockOff); cover = spread; }
            float walk = Walk(e) * (1f - land) * (1f - spread), u = Phase(e, tick), strideU = StrideFor(e.H) / d.MetresPerUnit, fs = StanceShare(e.H, d);   // it crouches on touchdown, then walks out of it
            p.Walk = walk; p.Phase = u;
            // ---- the lope: two feet and a knuckle
            Leg(u, fs, walk, d, out float hipL, out float kneeL, out float liftL);          // the left foot plants with the knuckle
            float ur = u + 0.5f; if (ur >= 1f) ur -= 1f;
            Leg(ur, fs, walk, d, out float hipR, out float kneeR, out float liftR);
            p.HipL = hipL; p.KneeL = kneeL; p.HipR = hipR; p.KneeR = kneeR;
            float drop = Mathf.Max(liftL, liftR);
            float flex = Knuckle(u, walk, strideU, d, out float elbow, out float plantW);
            p.Plant = walk > 0.05f && u < PlantShare;
            p.Shoulder = new Vector3(-flex, 0f, 0f);
            p.Elbow = new Vector3(elbow, 0f, 0f);
            p.SmallArm = new Vector3(SmallArmSwing * Mathf.Sin(2f * Mathf.PI * u) * walk, 0f, 0f);
            p.Lean = Lean * walk; p.Roll = -PlantRoll * plantW * walk;
            p.BodyLiftM = -BobM * (0.5f - 0.5f * Mathf.Cos(4f * Mathf.PI * u)) * walk;
            // ---- in the air, and the landing crouch
            if (e.Dropping) { p.HipL += 15f; p.HipR += 15f; p.KneeL += 25f; p.KneeR += 25f; drop = 0f; }
            if (land > 0f)
            {
                p.HipL += LandHip * land; p.HipR += LandHip * land; p.KneeL += LandKnee * land; p.KneeR += LandKnee * land;
                p.Lean += LandLean * land; p.Shoulder.x -= 40f * land; p.Elbow.x += 15f * land; p.SmallArm.z += 20f * land;
                drop = Mathf.Max(drop, Lift(LandHip * land, LandKnee * land, d));
            }
            // ---- the block (GDD-D105 hooks BlockTelling, Blocking, Ricochet read by BossView)
            if (spread > 0f)
            {
                p.Shoulder += new Vector3(-BlockFlex * spread, -BlockYaw * spread - CoverYaw * cover, CoverRoll * cover);
                p.Elbow.x += BlockElbow * spread; p.Lean += BlockLean * spread;
            }
            p.Spread = spread; p.Cover = cover;
            p.RicochetPulse = e.Ricochet && e.Blocking ? RicochetPulse(ricochetAge) : 0f;
            // ---- the slam: wind-up (the arm overhead, a crouch, the torso rearing back), the hang, the drop, the impact, the ease out
            float raise = 0f, impact = 0f;
            if (c.Slam != Never)
            {
                raise = Smooth(Ramp(c.Slam, SlamRise));
                float left = e.T * Hz;                                            // ticks left in the tell; the sim slams when T runs out
                if (e.T > 0f && left < SlamDrop) impact = 1f - left / SlamDrop;
                raise *= 1f - impact;
            }
            else if (c.Impact != Never) impact = Hold(c.Impact, ImpactHold, ImpactSettle);
            if (raise > 0f)
            {
                float w = raise * (1f - impact);
                p.Shoulder.x -= SlamRaise * raise; p.Elbow.x -= 20f * raise;
                p.KneeL += SlamKnee * w; p.KneeR += SlamKnee * w; p.HipL += SlamHip * w; p.HipR += SlamHip * w; p.Lean -= SlamRearBack * w;
                drop = Mathf.Max(drop, Lift(SlamHip * w, SlamKnee * w, d));
            }
            if (impact > 0f)
            {
                p.Shoulder.x -= ImpactFlex * impact; p.Elbow.x += 10f * impact; p.Lean += ImpactLean * impact;
                p.KneeL += ImpactKnee * impact; p.KneeR += ImpactKnee * impact; p.HipL += ImpactHip * impact; p.HipR += ImpactHip * impact;
                p.SmallArm.x -= 20f * impact;
                drop = Mathf.Max(drop, Lift(ImpactHip * impact, ImpactKnee * impact, d));
            }
            p.Raise = raise; p.Impact = impact;
            // ---- the charge tell (crouch, lean, the super arm drawn back), the charge, the recovery from it, the roar
            float tell = c.Tell != Never ? Smooth(Ramp(c.Tell, TellIn)) : c.Charge != Never ? 1f - Smooth(Ramp(c.Charge, ChargeIn)) : 0f;
            if (tell > 0f)
            {
                p.Lean += TellLean * tell; p.Shoulder.x += TellDraw * tell; p.Elbow.x += TellElbow * tell; p.SmallArm.x -= TellSmall * tell;
                p.KneeL += TellKnee * tell; p.KneeR += TellKnee * tell; p.HipL += TellHip * tell; p.HipR += TellHip * tell;
                drop = Mathf.Max(drop, Lift(TellHip * tell, TellKnee * tell, d));
            }
            p.Tell = tell;
            // the charge's extras ease in with it and out over StrideOut of its Recover; the Recover's lean then comes up from the charge's
            float chargeW = c.Charge != Never ? Smooth(Ramp(c.Charge, ChargeIn)) : c.Rise != Never ? 1f - Smooth(Ramp(c.Rise, StrideOut)) : 0f;
            if (chargeW > 0f) { p.Lean += ChargeLean * chargeW; p.Shoulder.x += 20f * chargeW; p.Elbow.x += 10f * chargeW; p.SmallArm.x -= 15f * chargeW; }
            if (c.Rise != Never) p.Lean += (Lean + ChargeLean) * (1f - Smooth(Ramp(c.Rise, RecoverRise))) - (Lean * walk + ChargeLean * chargeW);
            if (c.Roar != Never)
            {
                float w = Mathf.Min(Ramp(c.Roar, RoarIn), Ramp(Ticks(e.T), RoarIn));
                p.Lean -= RoarLean * w; p.Shoulder += new Vector3(-RoarFlex, 0f, RoarOut) * w; p.SmallArm += new Vector3(-RoarFlex, 0f, -RoarOut) * w; p.Elbow.x += 30f * w;
            }
            // ---- the stagger: snapped back in 6 ticks, eased out over the sim's last 20 ticks of Stag
            if (c.Stag != Never)
            {
                float w = Mathf.Min(Ramp(c.Stag, StagSnap), Ramp(Ticks(e.Stag), StagOut));
                p.Lean -= StagLean * w; p.Shoulder.x += 15f * w; p.SmallArm.x += 15f * w;
            }
            p.RootDropU = drop;
            // ---- the shoulder pop-out: out for a block, a slam, an impact and each knuckle plant; back over PopDown after
            float pop = 0f;
            if (c.BlockTell != Never) pop = Ramp(c.BlockTell, PopUp);
            else if (c.Guard != Never) pop = 1f;
            else if (c.Drop != Never) pop = 1f - Ramp(c.Drop, PopDown);
            if (c.Slam != Never) pop = Mathf.Max(pop, Ramp(c.Slam, PopUp));
            if (c.Impact != Never) pop = Mathf.Max(pop, 1f - Ramp(c.Impact - (ImpactHold + ImpactSettle), PopDown));
            if (walk > 0.05f)
            {
                float cyc = CycleTicks(e), x = u - PopLead, win = (1f - PopLead + PlantShare) * cyc;
                x = (x - Mathf.Floor(x)) * cyc;
                pop = Mathf.Max(pop, x < PopUp ? x / PopUp : x < win ? 1f : Mathf.Clamp01(1f - (x - win) / PopDown));
            }
            p.Pop = Smooth(pop);
            // ---- the core window (GDD-D105 hook CoreOpen): vents slide apart, the lens pulses at 2 Hz from the sim's Weak timer
            p.Core = e.CoreOpen ? Smooth(Mathf.Min(Ramp(c.Open, CoreSlide), Ramp(Ticks(e.Weak), CoreSlide))) : 0f;
            p.CorePulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * CorePulseHz * e.Weak);
            return p;
        }
    }
}
