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
    /// Which arm lifts the drone: the small arm's open hand (it can grab as built) or the super arm (a closed fist).
    public enum GrabArm { Small, Super }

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
        /// The sole point in the shin's scene frame (x flipped like every rig point): the plant dust and the foot tests read it.
        public static readonly Vector3 SoleScene = G(0.0736f, -0.3f, -0.1663f);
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
                var tip = f.At + f.Rot * (ForearmScale * (ForearmTip - f.Ball));
                return (tip - Seats[(int)Part.SuperUpperArm].At).magnitude;
            }
        }
        // the hip centre: the body pivot (lean and bob turn the torso and arms about it; the legs hang from the root)
        public static readonly Vector3 HipCentre = new Vector3(0f, -0.438f, 0f);

        /// The super forearm's scale multiplier on the rig's (gorilla gait reach, option 1 of UNITY-HANDOFF: kmul 0.95 to 1.045 is x1.10). It scales the whole part (fist and girth
        /// too, not just the length): the forearm's axis (tip minus ball) is 38 degrees off every node axis, so a length-only stretch would need a shear the node cannot hold.
        /// A const, read at Build and by RestReach and Dims alike, so the IK and the mesh cannot disagree. The shoulder sink (PlantSinkW, PlantSinkG) closes the rest of the reach.
        public const float ForearmStretch = 1.10f;
        public static float ForearmScale => Seats[(int)Part.SuperForearm].Scale * ForearmStretch;
        /// The small arm's open hand: the tip of its three fingers (rig: small-arm tip, scene frame); the held drone's anchor sits a little in from it.
        public static readonly Vector3 SmallHandTip = G(0.0319f, -0.245f, 0.0521f);
        public const float HandInset = 0.12f;   // the anchor sits this share of the arm back from the tip, on the palm

        public Transform Root, Body, SuperHand, SmallHand;   // SuperHand, SmallHand: the held-drone anchors on each arm (the juicer attaches the drone view to the one JuggernautPose.GrabArm picks)
        public Transform HeldAnchor(GrabArm arm) => arm == GrabArm.Super ? SuperHand : SmallHand;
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
                float scl = i == (int)Part.SuperForearm ? ForearmScale : s.Scale;
                var sc = new Vector3(s.Mirror ? -scl : scl, scl, scl);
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
            // the held-drone anchors: the fist tip, and a point on the open hand's palm
            b.SuperHand = new GameObject("held anchor super").transform; b.SuperHand.SetParent(b.Pivots[(int)Part.SuperForearm], false);
            b.SuperHand.localPosition = ForearmScale * (ForearmTip - Seats[(int)Part.SuperForearm].Ball);
            var sm = Seats[(int)Part.SmallArm];
            b.SmallHand = new GameObject("held anchor small").transform; b.SmallHand.SetParent(b.Pivots[(int)Part.SmallArm], false);
            b.SmallHand.localPosition = sm.Scale * (Vector3.Lerp(sm.Ball, SmallHandTip, 1f - HandInset) - sm.Ball);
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
        public void ShoulderPop(float units, float sink = 0f) => Pivots[(int)Part.SuperUpperArm].localPosition = RestPos[(int)Part.SuperUpperArm] + ShoulderCupAxis * units - Vector3.up * sink;

        /// Drops the whole rig (soles and all) by units torso units: a crouch keeps its bent legs' soles on the floor this way.
        public void RootDrop(float units) => Root.localPosition = RootRest - Vector3.up * (units * Root.localScale.x);

        /// The fist in world space (the slam line starts here).
        public Vector3 Fist()
        {
            var s = Seats[(int)Part.SuperForearm];
            return Pivots[(int)Part.SuperForearm].TransformPoint(ForearmScale * (ForearmTip - s.Ball));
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
        // GDD-D111: the grab lasts 0.6 s and the throw's tell 0.9 s (the sim's HlRoster values land with slice S; a test pins these to them then); the Recover
        // after a release is BossRecover, after a grip break 0.8 s. The sim's T counts these down.
        public const float GrabTime = HlRoster.GrabTime, ThrowTime = HlRoster.ThrowTell, ThrowRecoverTime = HlRoster.ThrowRecover, BreakRecover = HlRoster.GripRecover;   // slice S's values
        public const int Never = int.MinValue / 2;   // a clock that is not running
        // the lope (plan item 2): lean, hip and knee ranges, the knuckle plant, the stride and the bob
        public static float HipFront = 26f, HipBack = 14f, HeelLift = 3f, KneeBend = 10f, SwingKnee = 5f, SmallArmSwing = 12f, PlantElbow = 0f, SwingElbow = 15f;   // roll 4, not the plan's 6: at 6 the shoulder shifts 0.5 m sideways and the knuckle skate reads 11 % of the stride
        // ---- the gorilla gait (kr0 2026-11-14, GDD-D110): the walk is a knuckle-walk (a low crouch, the fist plants every stride, 0.3 of the cycle),
        // above GallopOn the boss gallops (a shorter plant, both feet off the ground in the flight beat, the torso bobbing up), the charge is the full gallop.
        // Suffix W is the walk's value, G the gallop's; the blend weight G follows the sim's speed (see GallopWeight).
        public static float LeanW = 35f, LeanG = 38f, CrouchW = 26f, CrouchG = 28f, PlantW = 0.30f, PlantG = 0.18f, BobW = 0.10f, BobG = 0.30f, StrideW = 7f, StrideG = 9.5f, GallopStance = 0.38f, GallopTuck = 11f, GallopHeel = 6f;   // stride in metres at BossHeight (it scales with e.H); StrideG: 7.4 m/s covers 9.5 m, the cadence the walk's (0.78 cycles/s); GallopStance: each foot's planted share in the gallop, so the flight beat is 1 - 2 x 0.40 = 0.2 of the cycle; the tuck and heel add to the swing knee in the gallop
        // GF-1 (game-feel, 2026-11-14): at 40 m the walk, gallop and charge read alike head-on, so the gallop heaves more: the plant roll (4 degrees at the walk, 7 at the gallop: any more and the
        // knuckle skates), a waddle (the shoulders rock side to side once a cycle) and a head nod (the torso pitches twice a cycle, forward on each plant, back in the flight beat).
        public static float PlantRollW = 4f, PlantRollG = 4.5f, SwayW = 2f, SwayG = 3f, NodW = 1f, NodG = 1.5f;
        public static float PlantFlexW = 32f, PlantFlexG = 32f, PlantSinkW = 0.07f, PlantSinkG = 0.08f;   // the shoulder sinks this much (torso units) under the planted fist: the weight comes onto the arm
        // The view's copies of the sim speeds (GDD-D110: walk 3.0 x SpeedK = 5.46 m/s, charge 7.0 x SpeedK = 12.7 m/s; HlRoster.BossSpeed and BossChargeSpeed
        // follow when slice S lands, and a test then pins these to them). The cadence is the walk's speed over its stride, the same for the lope and the
        // gallop (so the phase never jumps between them); a faster boss takes a longer step (the sweep scales with |V|), up to GallopRef = BossMaxSpeed.
        public static float WalkRef = 3.0f * HlTune.SpeedK, ChargeRef = 7.0f * HlTune.SpeedK, GallopRef = 8.4f;
        // The gallop weight is a smooth step of the sim's speed from GallopOn - GallopBand to GallopOn + GallopBand (6.25 m/s +- 0.75: 5.5 to 7.0, so the walk's 5.46 is 0 and the gallop's 7.4 is 1): there is no
        // switch to flicker at 6.5. (The pose keeps no history, so a latching hysteresis is not available; the band does the same job.)
        public static float GallopOn = 6.25f, GallopBand = 0.75f, FlightRise = 0.07f;   // FlightRise: torso units the hip rises over the flight beat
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

        // ---- the drone grab and throw (kr0 2026-11-14, GDD-D111). Grab 0.6 s: the arm reaches at the drone over GrabReach ticks, then lifts it overhead
        // while the torso arches back; Throw 0.9 s: held overhead (the red ring is the juicer's); the release is a SnapTicks snap forward in the Recover
        // that follows (the sim sets Thrown on the boss), then FollowTicks of follow-through; a shot-dead drone is a BreakSnap recoil eased out over BreakOut.
        // Arm: the small arm's open hand by default (it can grab as built; the super fist is closed), the super arm by switch (A/B in captures).
        public static GrabArm Arm = GrabArm.Small;
        public static float ArchBack = 20f, HoldKnee = 14f, HoldFlexSuper = 165f, HoldElbow = 5f, HoldFlexSmall = 170f, ThrowLean = 22f, ThrowFlexSuper = 40f, ThrowFlexSmall = 50f, ThrowKnee = 24f;
        public static float ReachYawMax = 50f, BreakFlex = 30f, BreakArch = 12f;
        public const int GrabReach = 18, SnapTicks = 4, FollowTicks = 20, BreakSnap = 3, BreakOut = 24, HeldAfter = 18;   // the drone follows the hand from 0.3 s into the grab (HeldAfter ticks)

        struct Beat { public float Lean, Knee, Hip; public Vector3 Shoulder, Elbow, Small; public float Lift; }
        static Beat Lerp(in Beat a, in Beat b, float t) => new Beat { Lean = Mathf.Lerp(a.Lean, b.Lean, t), Knee = Mathf.Lerp(a.Knee, b.Knee, t), Hip = Mathf.Lerp(a.Hip, b.Hip, t),
            Shoulder = Vector3.Lerp(a.Shoulder, b.Shoulder, t), Elbow = Vector3.Lerp(a.Elbow, b.Elbow, t), Small = Vector3.Lerp(a.Small, b.Small, t), Lift = Mathf.Lerp(a.Lift, b.Lift, t) };

        // The grab's pose: reachW (0 to 1) the arm toward the drone, up the lift to overhead, arch the torso's lean from the walk's stance to rearing back.
        static Beat GrabBeat(float reachW, float up, float arch, float reachFlex, float reachYaw, in Dims d)
        {
            var b = new Beat { Lean = Mathf.Lerp(LeanW, -ArchBack, arch), Knee = Mathf.Lerp(CrouchW, HoldKnee, arch) };
            b.Hip = SolveHip(0f, b.Knee, d);
            float yaw = Mathf.Clamp(reachYaw, -ReachYawMax, ReachYawMax) * reachW * (1f - up);
            if (Arm == GrabArm.Super)
            {
                float flex = Mathf.Lerp(Mathf.Lerp(PlantFlexW * (1f - arch), reachFlex, reachW), HoldFlexSuper, up);   // the planted fist lets go as the torso comes up
                b.Shoulder = new Vector3(-flex, yaw, 0f); b.Elbow = new Vector3(Mathf.Lerp(PlantElbow * (1f - arch), HoldElbow, up), 0f, 0f);
            }
            else
            {
                b.Shoulder = new Vector3(-PlantFlexW * (1f - arch), 0f, 0f); b.Elbow = new Vector3(PlantElbow * (1f - arch), 0f, 0f);   // the fist lets go; the small hand does the work
                b.Small = new Vector3(-Mathf.Lerp(reachFlex * reachW, HoldFlexSmall, up), yaw, 0f);
            }
            return b;
        }
        // The pose the release snaps to: the torso forward, the arm swung forward and down, knees driving.
        static Beat ThrowBeat(in Dims d)
        {
            var b = new Beat { Lean = ThrowLean, Knee = ThrowKnee };
            b.Hip = SolveHip(0f, b.Knee, d);
            if (Arm == GrabArm.Super) { b.Shoulder = new Vector3(-ThrowFlexSuper, 0f, 0f); b.Elbow = new Vector3(HoldElbow, 0f, 0f); }
            else b.Small = new Vector3(-ThrowFlexSmall, 0f, 0f);
            return b;
        }
        // The grip break: the hold thrown further back (the arm over, the torso rocked), knees dipping.
        static Beat BreakBeat(in Beat hold, in Dims d)
        {
            var b = hold; b.Lean -= BreakArch; b.Knee += 10f; b.Hip = SolveHip(0f, b.Knee, d);
            if (Arm == GrabArm.Super) b.Shoulder.x -= BreakFlex; else b.Small.x -= BreakFlex;
            return b;
        }

        /// From the boss to a drone at (tx, ty, tz) in the sim's frame: the yaw (degrees, right of its heading positive) and the elevation above its shoulder, for the reach.
        public static void ReachAngles(Enemy boss, float tx, float ty, float tz, out float yaw, out float pitch)
        {
            float dx = tx - boss.X, dz = tz - boss.Z, dy = ty - (boss.Y + boss.H * 0.7f);
            float world = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
            yaw = Mathf.DeltaAngle(boss.Head * Mathf.Rad2Deg, world);
            pitch = Mathf.Atan2(dy, Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        public struct Dims { public float ThighLen, ShinLen, Reach, MetresPerUnit; }
        public static Dims DimsFor(float metresPerUnit) => new Dims { ThighLen = JuggernautBody.ThighLen, ShinLen = JuggernautBody.ShinLen, Reach = JuggernautBody.RestReach, MetresPerUnit = metresPerUnit };

        public struct Pose
        {
            public float Lean, Roll, BodyLiftM, RootDropU;
            public float HipR, KneeR, HipL, KneeL;
            public Vector3 Shoulder, Elbow, SmallArm;
            public float Pop, Spread, Cover, Raise, Impact, Core, CorePulse, Tell, RicochetPulse, Walk, Phase;
            public float Gallop;   // 0 the knuckle-walk, 1 the gallop (the blend; the charge is 1)
            public float Grab, Arch, Release, Break;   // the drone beats: the arm's lift (0 down, 1 overhead), the torso's arch back, the throw's snap and follow-through, the grip break's recoil
            public bool Held;      // a drone is in the hand: the juicer's drone view follows BossView.HeldAnchor (from 0.3 s into the grab, until the release)
            public float Sink;   // torso units the super shoulder sinks while the fist takes the weight (the plant's plateau)
            public bool Plant;   // the knuckle is planted this tick (the lope)
        }

        // Ticks since each beat started, read from the sim's timers (Never when that beat is not running).
        public struct Clocks
        {
            public int Land, BlockTell, Guard, Drop, Slam, Impact, Tell, Charge, Rise, Stag, Roar, Open, HuntIn, Grab, Throw, Release, Break;
            public bool SlamRecover, HuntHold;   // HuntHold: Hunt's first 12 ticks after a release's or a shot-dead drone's Recover (the stance carries on)
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        /// 1 for hold ticks from t = 0, then eased down to 0 over settle ticks; 0 before t = 0.
        public static float Hold(int t, int hold, int settle) => t < 0 ? 0f : t < hold ? 1f : 1f - Smooth((t - hold) / (float)settle);
        static float Ramp(int t, int over) => t < 0 ? 0f : Mathf.Clamp01(t / (float)over);
        static int Ticks(float seconds) => Mathf.RoundToInt(seconds * Hz);

        public static float StrideFor(float height) => StrideW * height / HlRoster.BossHeight;
        public static float StrideAt(float height, float g) => Mathf.Lerp(StrideW, StrideG, g) * height / HlRoster.BossHeight;

        /// The speed the cadence is set from (m/s): the walk's (WalkRef), or the charge's, x BossEnrageSpeed in phase 3.
        public static float NominalSpeed(Enemy e, bool charge) => (charge ? ChargeRef : WalkRef) * (e.Phase >= 3 ? HlRoster.BossEnrageSpeed : 1f);
        public static float Speed(Enemy e) => Mathf.Sqrt(e.Vx * e.Vx + e.Vz * e.Vz);
        /// 0 the knuckle-walk, 1 the gallop: a smooth step of the sim's speed about GallopOn; the charge is always 1.
        public static float GallopWeight(float speed, bool charge) => charge ? 1f : Smooth((speed - (GallopOn - GallopBand)) / (2f * GallopBand));
        /// Gait cycles per second at this state's cadence (the lope's and the gallop's are the walk's; the charge has its own).
        public static float Cadence(Enemy e, bool charge) => NominalSpeed(e, charge) / (charge ? StrideAt(e.H, 1f) : StrideAt(e.H, 0f));

        /// Ticks since each beat began, from the sim's own timers.
        public static Clocks ClocksOf(Enemy e, bool released = false, float throwCdFull = 0f)
        {
            var c = new Clocks { Land = Never, BlockTell = Never, Guard = Never, Drop = Never, Slam = Never, Impact = Never, Tell = Never, Charge = Never, Rise = Never, Stag = Never, Roar = Never, Open = Never, HuntIn = Never, Grab = Never, Throw = Never, Release = Never, Break = Never };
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
                case EState.Grab: c.Grab = Ticks(GrabTime - e.T); break;
                case EState.Throw: c.Throw = Ticks(ThrowTime - e.T); break;
                case EState.Recover:
                    // doSlam sets Weak = BossWeakTime and T = 2 x BossRecover on the same tick, and both count down every tick after
                    c.SlamRecover = e.Weak > 0f && Mathf.Abs((e.Weak - e.T) - (HlRoster.BossWeakTime - 2f * HlRoster.BossRecover)) < 2f / Hz;
                    if (c.SlamRecover) c.Impact = Ticks(2f * HlRoster.BossRecover - e.T);
                    else if (System.Math.Abs(Ticks(BossCooldownAt(e) - e.Cd) - Ticks(HlRoster.BossRecover - e.T)) <= 2) c.Rise = Ticks(HlRoster.BossRecover - e.T);   // a charge's: bossCharge set Cd as this Recover began
                    else if (released) c.Release = Ticks(ThrowRecoverTime - e.T);   // after a release (a Lob of this boss is in flight; the sim sets no flag on the boss)
                    else c.Break = Ticks(BreakRecover - e.T);                       // after a shot-dead held drone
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
                int since = Ticks(BossCooldownAt(e) - e.Cd), afterCharge = since - Ticks(HlRoster.BossRecover);
                // back in Hunt after a slam: doSlam set Weak = BossWeakTime as its 2 x BossRecover Recover began
                int afterSlam = e.Weak > HlRoster.CoreTime ? Ticks(HlRoster.BossWeakTime - e.Weak) - Ticks(2f * HlRoster.BossRecover) : Never;
                if (afterCharge >= 0 && afterCharge < StrideIn) c.HuntIn = afterCharge;
                else if (afterSlam >= 0 && afterSlam < StrideIn) c.HuntIn = afterSlam;
                if (throwCdFull > 0f && e.ThrowCd > 0f)
                {
                    // The sim sets ThrowCd to its full cooldown as a release's (0.4 s) or a shot-dead drone's (0.8 s) Recover begins and counts it down, so it dates Hunt's first ticks. The
                    // sim sets V to 0 on the first Hunt tick and to full speed on the next, so the stance is held for 12 ticks instead of ramping from nothing. The two windows cannot tell a
                    // throw's second window from a break's: a false hit only holds a stride that is already running, which changes nothing.
                    int sinceThrow = Ticks(throwCdFull - e.ThrowCd), afterThrow = sinceThrow - Ticks(ThrowRecoverTime), afterGrip = sinceThrow - Ticks(BreakRecover);
                    c.HuntHold = (afterThrow >= 0 && afterThrow < StrideIn) || (afterGrip >= 0 && afterGrip < StrideIn);
                }
            }
            return c;
        }

        /// The sim's throw cooldown for this boss (RaidBoss.throwCooldown): 7 s, 5 s enraged, x1.4 at level 1; 0 when the level is not known.
        public static float ThrowCooldownFull(Enemy e, int level) => level <= 0 ? 0f : (e.Phase >= 3 ? HlRoster.ThrowEveryEnraged : HlRoster.ThrowEvery) * (level <= 1 ? HlRoster.ThrowLevel1Mul : 1f);

        /// The cooldown bossCharge sets as a charge ends.
        public static float BossCooldownAt(Enemy e) => HlRoster.BossCooldown * (e.Phase >= 3 ? HlRoster.BossEnrageCooldown : 1f);

        /// True while the gait runs at the charge's cadence: the charge, and the Recover that ends it (a slam's Recover is not one).
        static bool ChargeGait(Enemy e, in Clocks c) => e.State == EState.Charge || c.Rise != Never;

        /// The gait phase in [0, 1) at this tick: the sim tick at the cadence of the gait that shows (Hunt's, or the charge's through the charge
        /// and its Recover). One formula per cadence, so the phase never jumps while a stride shows; it changes cadence only at zero stride.
        public static float Phase(Enemy e, int tick)
        {
            var c = ClocksOf(e);
            double rate = Cadence(e, ChargeGait(e, c)) / Hz, u = tick * rate;
            return (float)(u - Math.Floor(u));
        }

        /// Ticks a full stride takes at this state's cadence.
        public static float CycleTicks(Enemy e) => Hz / Cadence(e, ChargeGait(e, ClocksOf(e)));

        /// How much of the lope shows. Hunt: the sim's speed over the nominal (the cadence is fixed and the sweep scales with it, so a slow boss
        /// takes short planted steps), eased in over StrideIn ticks after a charge or slam, and faded while staggered or shut off. Charge: eased
        /// in over ChargeIn ticks; its Recover: eased out over StrideOut. Anything else: none.
        public static float Walk(Enemy e, float throwCdFull = 0f)
        {
            if (e.Dropping) return 0f;
            var c = ClocksOf(e, false, throwCdFull);
            if (e.State == EState.Charge) return Ramp(c.Charge, ChargeIn);
            if (c.Rise != Never) return 1f - Ramp(c.Rise, StrideOut);
            if (e.State != EState.Hunt) return 0f;
            float v = Speed(e);
            float w = Mathf.Clamp(v / (Cadence(e, false) * StrideAt(e.H, GallopWeight(v, false))), 0f, 1.25f);   // capped at 1.25: the sim never runs faster than 1.25 x what the stride covers (the cap speed over the walk gait's cover); the share of a full stride the sweep covers at this speed
            if (c.HuntIn != Never) w *= Ramp(c.HuntIn, StrideIn);
            if (c.HuntHold) w = Mathf.Max(w, 1f);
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
        public static float StanceShare(float height, in Dims d, float gallop = 0f)
        {
            float lg = d.ThighLen + d.ShinLen, strideU = StrideAt(height, 0f) / d.MetresPerUnit;
            float walkFs = Mathf.Clamp(lg * (Mathf.Sin(HipFront * Mathf.Deg2Rad) + Mathf.Sin(HipBack * Mathf.Deg2Rad)) / strideU, 0.2f, 0.9f);
            return Mathf.Lerp(walkFs, GallopStance, gallop);
        }
        /// How much of the hips' full swing the stance sweeps: the planted share times the stride, over the swing the hip range covers. 1 at the walk; under 1 in the gallop (a shorter stance, a smaller swing).
        public static float Sweep(float height, in Dims d, float gallop)
        {
            float lg = d.ThighLen + d.ShinLen, strideU = StrideAt(height, gallop) / d.MetresPerUnit;
            return StanceShare(height, d, gallop) * strideU / (lg * (Mathf.Sin(HipFront * Mathf.Deg2Rad) + Mathf.Sin(HipBack * Mathf.Deg2Rad)));
        }

        // ---- the legs (IK on a hip that rides over the planted soles). The hip travels over an arc: each planted sole sits z ahead of the hip, the leg spans
        // r0 (the span of a knee bent by the crouch), so the hip's height over a foot is sqrt(r0^2 - z^2): low as a foot lands, highest when it is under the hip.
        // Two planted feet share one hip height (the weighted mean of what each wants; a landing foot's weight rises in 4 % of its stance and a leaving foot's
        // falls over its last 20 %), and each foot's knee is solved so its sole stays on the floor. In the gallop's flight beat (both feet off) the hip eases between
        // the leaving foot's height and the landing foot's. Swing: the knee blends from where the stance ended to where the next stance starts, plus a heel lift
        // and a swing tuck; the sole's z runs from the rear to the front. Every number is a function of the phase, so the pose is pure and continuous.
        static float PlantWeight(float p) => Smooth(p / 0.04f) * (1f - Smooth((p - 0.8f) / 0.2f));
        static float Span(float kneeDeg, in Dims d)
        {
            float k = kneeDeg * Mathf.Deg2Rad; return Mathf.Sqrt(d.ThighLen * d.ThighLen + d.ShinLen * d.ShinLen + 2f * d.ThighLen * d.ShinLen * Mathf.Cos(k));
        }
        static float Over(float z, float r0) => Mathf.Sqrt(Mathf.Max(0.01f, r0 * r0 - z * z));
        // the hip height at global phase u (feet at u and u + 0.5)
        static float HipHeight(float u, float fs, float walk, float r0, in Dims d)
        {
            float lg = d.ThighLen + d.ShinLen, sf = Mathf.Sin(HipFront * Mathf.Deg2Rad), sb = Mathf.Sin(HipBack * Mathf.Deg2Rad);
            float sum = 0f, wsum = 0f;
            for (int f = 0; f < 2; f++)
            {
                float ui = u + 0.5f * f; ui -= Mathf.Floor(ui);
                if (ui >= fs) continue;
                float p = ui / fs, w = PlantWeight(p);
                sum += w * Over(walk * lg * (sf - (sf + sb) * p), r0); wsum += w;
            }
            if (wsum > 1e-3f) return sum / wsum;
            // flight (fs < 0.5): ease from the leaving foot's height to the landing foot's
            float m = u - Mathf.Floor(u * 2f) * 0.5f, t = Smooth((m - fs) / Mathf.Max(0.5f - fs, 1e-3f));
            return Mathf.Lerp(Over(-walk * lg * sb, r0), Over(walk * lg * sf, r0), t) + FlightRise * Mathf.Sin(Mathf.PI * t) * Mathf.Min(1f, walk * 2f);   // and up: the body is in the air
        }
        static void Stance(float z, float h0, in Dims d, out float hip, out float knee)
        {
            float T = d.ThighLen, S = d.ShinLen, lg = T + S;
            float r = Mathf.Min(Mathf.Sqrt(z * z + h0 * h0), 0.9995f * lg);
            float k = Mathf.Acos(Mathf.Clamp((r * r - T * T - S * S) / (2f * T * S), -1f, 1f));
            float hz = Mathf.Sqrt(Mathf.Max(1e-4f, r * r - z * z));
            hip = (Mathf.Atan2(z, hz) + Mathf.Atan2(S * Mathf.Sin(k), T + S * Mathf.Cos(k))) * Mathf.Rad2Deg; knee = k * Mathf.Rad2Deg;
        }

        // One leg over the gait cycle (u in [0, 1): 0 is this foot's plant; global is the phase of the first foot, off the foot's by oi).
        static void Leg(float u, float global, float oi, float fs, float walk, float amp, float g, float r0, in Dims d, out float hip, out float knee, out float lift)
        {
            float lg = d.ThighLen + d.ShinLen, sf = Mathf.Sin(HipFront * Mathf.Deg2Rad), sb = Mathf.Sin(HipBack * Mathf.Deg2Rad);
            if (u < fs)
            {
                float p = u / fs, h0 = HipHeight(global, fs, walk, r0, d);
                Stance(walk * lg * (sf - (sf + sb) * p), h0, d, out hip, out knee);
                lift = lg - h0;
            }
            else
            {
                float q = (u - fs) / (1f - fs);
                float uEnd = fs - oi, uStart = -oi; uEnd -= Mathf.Floor(uEnd); uStart -= Mathf.Floor(uStart);
                Stance(-walk * lg * sb, HipHeight(uEnd, fs, walk, r0, d), d, out _, out float kS);
                Stance(walk * lg * sf, HipHeight(uStart, fs, walk, r0, d), d, out _, out float kE);
                float heel = q < 0.3f ? Mathf.Sin(Mathf.PI * q / 0.3f) * (HeelLift + GallopHeel * g) : 0f;
                float z = q < 0.3f ? -sb : Mathf.Lerp(-sb, sf, Smooth((q - 0.3f) / 0.55f));
                knee = Mathf.Lerp(kS, kE, Smooth(q)) + ((SwingKnee + GallopTuck * g) * Mathf.Sin(Mathf.PI * q) + heel) * amp;
                hip = SolveHip(walk * lg * z, knee, d); lift = 0f;
            }
        }

        // The knuckle's shoulder flex: during the plant the fist's reach shrinks by exactly the ground the body covers (walk x a third of the
        // stride), so it stays put; the swing dips back, arcs forward fast and holds.
        static float Knuckle(float u, float walk, float strideU, float plantShare, float plantFlex, in Dims d, out float elbow, out float plantW, out float sink)
        {
            float s0 = walk * Mathf.Sin(plantFlex * Mathf.Deg2Rad), travel = walk * strideU * plantShare / d.Reach;
            float a1 = Mathf.Asin(Mathf.Clamp(s0 - travel, -0.99f, 0.99f)) * Mathf.Rad2Deg, a0 = Mathf.Asin(Mathf.Clamp(s0, -0.99f, 0.99f)) * Mathf.Rad2Deg;
            if (u < plantShare)
            {
                float q = u / plantShare;
                elbow = PlantElbow * walk; plantW = Mathf.Sin(Mathf.PI * q); sink = walk * Smooth(Mathf.Min(q, 1f - q) / 0.25f);
                return Mathf.Asin(Mathf.Clamp(s0 - q * travel, -0.99f, 0.99f)) * Mathf.Rad2Deg;
            }
            float r = (u - plantShare) / (1f - plantShare);
            elbow = (PlantElbow + SwingElbow * Mathf.Sin(Mathf.PI * r)) * walk; plantW = 0f; sink = 0f;
            return r < 0.3f ? a1 - 10f * walk * Mathf.Sin(Mathf.PI * r / 0.3f) : Mathf.Lerp(a1, a0, Smooth((r - 0.3f) / 0.5f));
        }

        /// The ricochet glow pulse for a bolt that left the shield ageTicks ago (Never: none): full for RicochetHold ticks, then fading.
        public static float RicochetPulse(int ageTicks) => ageTicks < 0 ? 0f : ageTicks < RicochetHold ? 1f : 1f - Ramp(ageTicks - RicochetHold, RicochetFade);

        /// The pose for this tick. Pure: the same Enemy fields and tick give the same Pose. ricochetAge: ticks since this boss's newest red
        /// bolt left the shield (the sim's Orb Life), or Never.
        public static Pose Compute(Enemy e, int tick, in Dims d, int ricochetAge = Never, float reachYaw = 0f, float reachPitch = 0f, bool released = false, float throwCdFull = 0f)
        {
            var p = new Pose();
            var c = ClocksOf(e, released, throwCdFull);
            float land = Hold(c.Land, LandHold, LandSettle);
            // the block's spread first: the lope comes in as the plates go down (a dropped block does not stack on a stride)
            float spread = 0f, cover = 0f;
            if (c.BlockTell != Never) spread = Ramp(c.BlockTell, SpreadTicks);
            else if (c.Guard != Never) { spread = 1f; cover = Ramp(c.Guard, CoverTicks); }
            else if (c.Drop != Never) { spread = 1f - Ramp(c.Drop, BlockOff); cover = spread; }
            float walk = Walk(e, throwCdFull) * (1f - land) * (1f - spread), u = Phase(e, tick);
            // the last StrideIn ticks of a release's or a shot-dead drone's Recover blend the beat into the walk's stance, so Hunt (which starts at full speed, with no Cd to ramp from) joins it without a pop
            // the upper body (12 ticks) hands over first, the legs only in the last 4: a boss standing in Recover must not walk in place
            bool recov = c.Release != Never || c.Break != Never; float wu = 1f, wl = 1f;
            if (recov) { wu = Smooth(1f - Mathf.Clamp01(Ticks(e.T) / (float)StrideIn)); wl = Smooth(1f - Mathf.Clamp01(Ticks(e.T) / 4f)); walk = 1f; }
            bool chargeGait = ChargeGait(e, c);
            float g = GallopWeight(Speed(e), chargeGait);
            float lean = Mathf.Lerp(LeanW, LeanG, g), crouch = Mathf.Lerp(CrouchW, CrouchG, g), plantShare = Mathf.Lerp(PlantW, PlantG, g), bob = Mathf.Lerp(BobW, BobG, g), plantFlex = Mathf.Lerp(PlantFlexW, PlantFlexG, g);
            float strideU = StrideAt(e.H, g) / d.MetresPerUnit, fs = StanceShare(e.H, d, g);
            p.Walk = recov ? wu : walk; p.Phase = u; p.Gallop = g;
            // ---- the lope and the gallop: two feet and a knuckle
            float amp = Mathf.Min(walk, 1f), zw = walk * Sweep(e.H, d, g);   // amp: crouch, lean, tuck (a speed over the capacity does not bend further); zw: how far the soles sweep
            float r0 = Span(crouch * amp, d);
            Leg(u, u, 0f, fs, zw, amp, g, r0, d, out float hipL, out float kneeL, out _);          // the left foot plants with the knuckle
            float ur = u + 0.5f; if (ur >= 1f) ur -= 1f;
            Leg(ur, u, 0.5f, fs, zw, amp, g, r0, d, out float hipR, out float kneeR, out _);
            p.HipL = hipL; p.KneeL = kneeL; p.HipR = hipR; p.KneeR = kneeR;
            float drop = d.ThighLen + d.ShinLen - HipHeight(u, fs, zw, r0, d);   // the whole rig drops to the hip's height over the planted soles
            float flex = Knuckle(u, walk, strideU, plantShare, plantFlex, d, out float elbow, out float plantW, out float sink);
            p.Sink = Mathf.Lerp(PlantSinkW, PlantSinkG, g) * sink * wu;
            p.Plant = walk > 0.05f && u < plantShare && wu > 0.5f;
            p.Shoulder = new Vector3(-flex, 0f, 0f);
            p.Elbow = new Vector3(elbow, 0f, 0f);
            p.SmallArm = new Vector3(SmallArmSwing * Mathf.Sin(2f * Mathf.PI * u) * walk, 0f, 0f);
            float nod = -Mathf.Cos(4f * Mathf.PI * (u - 0.5f * (fs + 0.5f)));
            p.Lean = (lean + Mathf.Lerp(NodW, NodG, g) * nod) * amp; p.Roll = (-Mathf.Lerp(PlantRollW, PlantRollG, g) * plantW + Mathf.Lerp(SwayW, SwayG, g) * Mathf.Sin(2f * Mathf.PI * u)) * amp;
            // the walk's torso dips between plants; the gallop's rises through the flight beat (both feet off, between one foot's lift and the other's plant) and sinks on each plant
            float uc = 0.5f * (fs + 0.5f);
            float dip = -(0.5f - 0.5f * Mathf.Cos(4f * Mathf.PI * u)), spring = 0.5f * Mathf.Cos(4f * Mathf.PI * (u - uc));
            p.BodyLiftM = bob * Mathf.Lerp(dip, spring, g) * amp;
            // ---- the drone beats replace the stride: grab (reach, lift, arch), throw (held overhead), the release's snap and follow-through, the grip break
            if (c.Grab != Never || c.Throw != Never || c.Release != Never || c.Break != Never)
            {
                float reachFlex = Mathf.Clamp(90f + reachPitch, 70f, 150f);
                Beat hold = GrabBeat(1f, 1f, 1f, reachFlex, 0f, d), beat;
                if (c.Grab != Never)
                {
                    int total = Ticks(GrabTime);
                    float rw = Smooth(Ramp(c.Grab, GrabReach)), up = Smooth(Ramp(c.Grab - GrabReach, total - GrabReach)), arch = Smooth(Ramp(c.Grab, total));
                    beat = GrabBeat(rw, up, arch, reachFlex, reachYaw, d); p.Grab = up; p.Arch = arch; p.Held = c.Grab >= HeldAfter;
                }
                else if (c.Throw != Never) { beat = hold; p.Grab = 1f; p.Arch = 1f; p.Held = true; }
                else if (c.Release != Never)
                {
                    float sn = Smooth(Ramp(c.Release, SnapTicks)), f = 1f - Smooth(Ramp(c.Release - SnapTicks, FollowTicks));
                    beat = Lerp(default, Lerp(hold, ThrowBeat(d), sn), f); p.Release = f; p.Grab = (1f - sn) * f; p.Arch = (1f - sn) * f;
                }
                else
                {
                    float sn = Smooth(Ramp(c.Break, BreakSnap)), f = 1f - Smooth(Ramp(c.Break - BreakSnap, BreakOut));
                    beat = Lerp(default, Lerp(hold, BreakBeat(hold, d), sn), f); p.Break = f; p.Grab = f; p.Arch = f;
                }
                float bu = recov ? 1f - wu : 1f, bl = recov ? 1f - wl : 1f;   // the beat's share of the upper body and of the legs (1 except as a Recover hands over to Hunt)
                p.Lean = Mathf.Lerp(p.Lean, beat.Lean, bu); p.Shoulder = Vector3.Lerp(p.Shoulder, beat.Shoulder, bu); p.Elbow = Vector3.Lerp(p.Elbow, beat.Elbow, bu); p.SmallArm = Vector3.Lerp(p.SmallArm, beat.Small, bu);
                p.KneeL = Mathf.Lerp(p.KneeL, beat.Knee, bl); p.KneeR = Mathf.Lerp(p.KneeR, beat.Knee, bl); p.HipL = Mathf.Lerp(p.HipL, beat.Hip, bl); p.HipR = Mathf.Lerp(p.HipR, beat.Hip, bl);
                p.Roll *= recov ? wu : 0f; p.BodyLiftM *= recov ? wu : 0f;
                drop = Mathf.Lerp(drop, Lift(beat.Hip, beat.Knee, d), bl);
            }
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
            if (c.Rise != Never) p.Lean += (lean + ChargeLean) * (1f - Smooth(Ramp(c.Rise, RecoverRise))) - (lean * amp + ChargeLean * chargeW);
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
            if (Arm == GrabArm.Super && p.Grab > 0f) pop = Mathf.Max(pop, p.Grab);   // the super arm rises out of its deep seat for the lift too
            if (walk > 0.05f && wu > 0.01f)
            {
                float cyc = CycleTicks(e), x = u - PopLead, win = (1f - PopLead + plantShare) * cyc;
                x = (x - Mathf.Floor(x)) * cyc;
                pop = Mathf.Max(pop, wu * (x < PopUp ? x / PopUp : x < win ? 1f : Mathf.Clamp01(1f - (x - win) / PopDown)));
            }
            p.Pop = Smooth(pop);
            // ---- the core window (GDD-D105 hook CoreOpen): vents slide apart, the lens pulses at 2 Hz from the sim's Weak timer
            p.Core = e.CoreOpen ? Smooth(Mathf.Min(Ramp(c.Open, CoreSlide), Ramp(Ticks(e.Weak), CoreSlide))) : 0f;
            p.CorePulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * CorePulseHz * e.Weak);
            return p;
        }
    }
}
