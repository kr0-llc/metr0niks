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
        public enum Part { Torso, SuperUpperArm, SuperForearm, SmallArm, ThighR, ShinR, ThighL, ShinL, Head }
        /// Pivots per body: 9 with the gorilla read's parts (the head cut free, M2), 8 with today's (the head is baked into the torso; Pivots[Head] is null).
        public const int PartCount = 9;
        /// The parts follow BossView.GorillaGait (JuggernautPose.Gorilla): on, the M1 short shin and the M2 headless torso plus head; off, today's r9 parts.
        public static bool Gorilla => JuggernautPose.Gorilla;

        static Vector3 G(float x, float y, float z) => new Vector3(-x, y, z);
        static Quaternion Q(float x, float y, float z, float w) => new Quaternion(x, -y, -z, w);

        // per part: its mesh, the GLB mesh node's uniform scale, the ball centre (scene frame), the A-pose (scale, ball_at, rotation), mirror
        public struct Seat { public TripoPart Mesh; public float Node; public Vector3 Ball; public float Scale; public Vector3 At; public Quaternion Rot; public bool Mirror; public Part Parent; public string Extra; public float ExtraYaw; }   // Extra: a GLB by name in HlMeshRefs (the M1 and M2 parts, already in the scene frame: no node yaw or scale)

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

        static readonly Seat[] SeatsToday =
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

        // The gorilla read's parts (art thread 2026-11-16, 0 CU; rig.json "shin-short" and "head"): M1 the shin with its shank squashed to 0.70 (same assembly, only the ball centre moves:
        // 0.407 torso units ball to sole, was 0.517), M2 the torso cut at the collar (headless) and the head as a ninth part pivoting at the neck, both in the torso's own frame.
        public static readonly Vector3 Neck = G(-0.008f, 0.31f, 0.042f), ShortShinBall = G(0.0736f, 0.1306f, -0.1663f);
        public const string TorsoHeadless = "juggernaut-torso-headless", HeadGlb = "juggernaut-head", ShinShort = "juggernaut-shin-short";
        static Seat[] MakeGorillaSeats()
        {
            var g = (Seat[])SeatsToday.Clone();
            g[(int)Part.Torso].Extra = TorsoHeadless; g[(int)Part.Torso].Node = 1f;
            foreach (var i in new[] { (int)Part.ShinR, (int)Part.ShinL }) { g[i].Extra = ShinShort; g[i].Node = 1f; g[i].Ball = ShortShinBall; }
            System.Array.Resize(ref g, PartCount);
            g[(int)Part.Head] = new Seat { Mesh = TripoPart.JugTorso, Extra = HeadGlb, Node = 1f, Ball = Neck, Scale = 1f, At = Neck, Rot = Quaternion.identity, Parent = Part.Torso };
            return g;
        }
        static readonly Seat[] SeatsGorilla = MakeGorillaSeats();

        // r11 (art thread 2026-11-16, rig.json "torso-hump", "super-upper-arm-r10", "assembly_r11"): the hunched headless torso (M3), the short massive r10 super upper arm, the
        // M1 shins and the M2 head scaled 1.25 under the hump. The torso is centred (its hip cups at y -0.415, z 0.01), so the body pivot, the shoulder cup axis and the elbow cup move.
        public const string TorsoHump = "juggernaut-torso-hump", UpperArmR10 = "juggernaut-r10-super-upper-arm";
        static Seat[] MakeR11Seats()
        {
            var t = SeatsToday;
            var r = new Seat[PartCount];
            r[(int)Part.Torso] = new Seat { Mesh = TripoPart.JugTorso, Extra = TorsoHump, Node = 1f, Ball = Vector3.zero, Scale = 1f, At = Vector3.zero, Rot = Quaternion.identity, Parent = Part.Torso };
            // the r10 arm GLB keeps Tripo's two scene nodes: a 0.50024 scale and a 39.63 degree yaw (code yaw 90 - 39.63, the TripoKit rule)
            r[(int)Part.SuperUpperArm] = new Seat { Mesh = TripoPart.JugUpperArm, Extra = UpperArmR10, Node = 0.50024f, ExtraYaw = 50.37f, Ball = G(-0.1924f, -0.0562f, -0.0792f), Scale = 1.3338f,
                At = G(-0.2067f, 0.1191f, 0.0568f), Rot = Q(-0.0953f, -0.9708f, 0.1487f, -0.1623f), Parent = Part.Torso };
            r[(int)Part.SuperForearm] = t[(int)Part.SuperForearm]; r[(int)Part.SuperForearm].Scale = 2.1858f; r[(int)Part.SuperForearm].At = G(-0.3829f, -0.0815f, -0.2414f);
            r[(int)Part.SmallArm] = t[(int)Part.SmallArm]; r[(int)Part.SmallArm].Scale = 1.8474f; r[(int)Part.SmallArm].At = G(0.3822f, 0.1178f, 0.0723f);
            r[(int)Part.ThighR] = t[(int)Part.ThighR]; r[(int)Part.ThighR].Scale = 2.0958f; r[(int)Part.ThighR].At = G(-0.13f, -0.415f, 0.01f);
            r[(int)Part.ThighL] = t[(int)Part.ThighL]; r[(int)Part.ThighL].Scale = 2.0958f; r[(int)Part.ThighL].At = G(0.13f, -0.415f, 0.01f);
            r[(int)Part.ShinR] = new Seat { Mesh = TripoPart.JugShin, Extra = ShinShort, Node = 1f, Ball = ShortShinBall, Scale = 1.0451f, At = G(-0.1198f, -0.7214f, 0.0177f), Rot = Q(0f, 0.2001f, 0f, 0.9798f), Parent = Part.ThighR };
            r[(int)Part.ShinL] = new Seat { Mesh = TripoPart.JugShin, Extra = ShinShort, Node = 1f, Ball = ShortShinBall, Scale = 1.0451f, At = G(0.1198f, -0.7214f, 0.0177f), Rot = Q(0f, -0.2001f, 0f, 0.9798f), Mirror = true, Parent = Part.ThighL };
            r[(int)Part.Head] = new Seat { Mesh = TripoPart.JugTorso, Extra = HeadGlb, Node = 1f, Ball = Neck, Scale = 1.25f, At = G(0f, 0.2f + 0.06f, 0.17f + 0.05f), Rot = Quaternion.identity, Parent = Part.Torso };
            return r;
        }
        static readonly Seat[] SeatsR11 = MakeR11Seats();

        // r12 (art thread 2026-11-16, rig.json "assembly_r12", "r12_parts"): the r11 seats with bulkier parts (a smaller pad, heavier thighs and calves, a panelled hump) and the
        // super upper arm rolled 0 instead of 45 (kr0: "the arm looks rotated"), which moves the elbow and so the forearm's ball. Every joint of r11 holds.
        public const string TorsoHumpR12 = "juggernaut-r12-torso-hump", UpperArmR12 = "juggernaut-r12-super-upper-arm", ThighR12 = "juggernaut-r12-thigh", ShinR12 = "juggernaut-r12-shin-short";
        static Seat[] MakeR12Seats()
        {
            var r = (Seat[])SeatsR11.Clone();
            r[(int)Part.Torso].Extra = TorsoHumpR12;
            r[(int)Part.SuperUpperArm].Extra = UpperArmR12; r[(int)Part.SuperUpperArm].Rot = Q(-0.0563f, -0.9613f, 0.1317f, 0.2355f);
            r[(int)Part.SuperForearm].At = G(-0.5567f, -0.0505f, -0.0378f);
            foreach (var i in new[] { (int)Part.ThighR, (int)Part.ThighL }) { r[i].Extra = ThighR12; r[i].Node = 0.20010f; r[i].ExtraYaw = 115.08f; }   // the thigh's own Tripo nodes, as TripoKit's
            foreach (var i in new[] { (int)Part.ShinR, (int)Part.ShinL }) r[i].Extra = ShinR12;
            return r;
        }
        static readonly Seat[] SeatsR12 = MakeR12Seats();

        /// Which parts a body wears: Today (8, the r9 set), M1M2 (9: short shin, headless torso and head), R11 (9: the hunched torso, the r10 super arm, the short shins, the head).
        public enum PartSet { Today, M1M2, R11, R12 }
        /// GorillaGait on: r11 if its GLBs are in HlMeshRefs, else M1/M2, else today's (logged once; never the walker primitives). Off: today's.
        public static PartSet Parts => !Gorilla || HideGorillaPartsForTests ? PartSet.Today : Ready(PartSet.R12) ? PartSet.R12 : Ready(PartSet.R11) ? PartSet.R11 : Ready(PartSet.M1M2) ? PartSet.M1M2 : PartSet.Today;
        /// r11 or r12: the hump skeleton (its hip centre, shoulder cup and elbow seat).
        public static bool Hump => Parts >= PartSet.R11;
        /// The seats of the parts in use.
        public static Seat[] Seats { get { switch (Parts) { case PartSet.R12: return SeatsR12; case PartSet.R11: return SeatsR11; case PartSet.M1M2: return SeatsGorilla; default: return SeatsToday; } } }
        public static bool GorillaParts => Parts != PartSet.Today;
        public static bool HideGorillaPartsForTests;   // test hook: behave as if the M1/M2 and r11 GLBs were missing
        public static bool HideR11ForTests;            // test hook: behave as if the r11 and r12 GLBs were missing
        public static bool HideR12ForTests;            // test hook: behave as if only the r12 GLBs were missing
        static readonly int[] ready = { 1, -1, -1, -1 };
        static bool Ready(PartSet p)
        {
            if ((p == PartSet.R11 || p == PartSet.R12) && HideR11ForTests) return false;
            if (p == PartSet.R12 && HideR12ForTests) return false;
            ref int r = ref ready[(int)p];
            if (r < 0)
            {
                bool ok = HlMeshRefs.TryGet(HeadGlb, out _, out _) && HlMeshRefs.TryGet(ShinShort, out _, out _)
                    && (p == PartSet.R12 ? HlMeshRefs.TryGet(TorsoHumpR12, out _, out _) && HlMeshRefs.TryGet(UpperArmR12, out _, out _) && HlMeshRefs.TryGet(ThighR12, out _, out _) && HlMeshRefs.TryGet(ShinR12, out _, out _)
                    : p == PartSet.R11 ? HlMeshRefs.TryGet(TorsoHump, out _, out _) && HlMeshRefs.TryGet(UpperArmR10, out _, out _) : HlMeshRefs.TryGet(TorsoHeadless, out _, out _));
                r = ok ? 1 : 0;
                if (!ok) Debug.LogWarning($"Juggernaut: the {p} parts are not in HlMeshRefs (Hardlight > Build > Rebuild Mesh Refs); the gorilla gait falls back");
            }
            return r == 1;
        }

        // The ASSET-048 shield (rig.json "shield"): five plates parented under the super forearm in its scene frame, each pivoting at its hinge knuckle about its own +Z.
        public const string ShieldCentre = "juggernaut-shield-centre", ShieldSide = "juggernaut-shield-side";
        public static readonly Vector3 ShieldMount = G(0.0032f, -0.0115f, 0.0617f);
        public static readonly Quaternion ShieldRest = Q(-0.3296f, 0.0239f, 0.0102f, 0.9438f);
        public const float ShieldScaleInForearm = 0.4575f;
        public struct ShieldPlateSeat { public string Glb; public float Scale, Angle; public Vector3 Slide, Lift; }
        public static readonly ShieldPlateSeat[] ShieldPlates =
        {
            new ShieldPlateSeat { Glb = ShieldSide, Scale = 0.85f, Angle = -74f, Slide = G(-0.0032f, 0.0716f, -0.0569f), Lift = G(0f, 0f, 0f) },
            new ShieldPlateSeat { Glb = ShieldSide, Scale = 1.00f, Angle = -82f, Slide = G(-0.0016f, 0.0358f, -0.0284f), Lift = G(0.0002f, 0.0025f, 0.0031f) },
            new ShieldPlateSeat { Glb = ShieldCentre, Scale = 1.00f, Angle = -90f, Slide = G(0f, 0f, 0f), Lift = G(0.0003f, 0.005f, 0.0063f) },
            new ShieldPlateSeat { Glb = ShieldSide, Scale = 1.00f, Angle = -98f, Slide = G(0.0016f, -0.0358f, 0.0284f), Lift = G(0.0002f, 0.0025f, 0.0031f) },
            new ShieldPlateSeat { Glb = ShieldSide, Scale = 0.85f, Angle = -106f, Slide = G(0.0032f, -0.0716f, 0.0569f), Lift = G(0f, 0f, 0f) },
        };
        /// The plate's rotation in the forearm frame: folded at rest, swung by swing x its deployed angle about its hinge (glTF +Z: the x flip negates the angle).
        public static Quaternion ShieldPlateRot(int i, float swing) => ShieldRest * Quaternion.AngleAxis(-ShieldPlates[i].Angle * swing, Vector3.forward);
        public static Vector3 ShieldPlatePos(int i, float slide) => ShieldMount + ShieldPlates[i].Lift + ShieldPlates[i].Slide * slide;
        public static bool HideShieldForTests;
        /// The shield GLBs are in HlMeshRefs and the gorilla parts are on: the real plates replace the placeholder boxes.
        public static bool ShieldReady => GorillaParts && !HideShieldForTests && ExtraAsset(ShieldCentre) != null && ExtraAsset(ShieldSide) != null;
        public static TripoAsset ExtraAsset(string name) => Asset(new Seat { Extra = name });

        // An M1 or M2 part, straight from HlMeshRefs (its texture is already 2048 px); null until Hardlight > Build > Rebuild Mesh Refs has picked the GLB up.
        static readonly System.Collections.Generic.Dictionary<string, TripoAsset> extras = new System.Collections.Generic.Dictionary<string, TripoAsset>();
        public static TripoAsset Asset(in Seat s)
        {
            if (s.Extra == null) return TripoKit.Get(s.Mesh);
            if (extras.TryGetValue(s.Extra, out var a) && a.Mesh != null) return a;
            if (!HlMeshRefs.TryGet(s.Extra, out var mesh, out var tex)) return null;
            mesh.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            if (tex != null) tex.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            return extras[s.Extra] = new TripoAsset { Name = s.Extra, Mesh = mesh, Tex = tex, HadTexture = tex != null };
        }
        static float SeatYaw(in Seat s) => s.Extra != null ? s.ExtraYaw : TripoKit.Yaw[(int)s.Mesh];

        // measured sockets (scene frame of the part that has the cup) and the fist, for the tests and the slam line
        public static readonly Vector3 ThighKneeSeat = G(-0.0073f, -0.0519f, 0.0141f);
        public static Vector3 UpperArmElbowSeat => Hump ? G(-0.0134f, -0.1704f, 0.1329f) : G(0.0045f, -0.1177f, 0.094f);   // (r10: the cup seat taken 2 ball radii in, where assembly_r11 seats the forearm ball)
        public static readonly Vector3 ForearmTip = G(0.0067f, -0.1407f, 0.1197f);
        /// The sole point in the shin's scene frame (x flipped like every rig point): the plant dust and the foot tests read it.
        public static readonly Vector3 SoleScene = G(0.0736f, -0.3f, -0.1663f);
        public const float ShinSoleY = -0.3f;                       // the shin's sole in its scene frame (rig: shin.joints.sole_y)
        // the super shoulder cup's outward axis (torso frame; glTF [-0.918, 0.089, 0.387], x flipped): the pop-out slides the pivot along it
        public static Vector3 ShoulderCupAxis => Hump ? new Vector3(0.995f, -0.007f, 0.088f).normalized : new Vector3(0.918f, 0.089f, 0.387f).normalized;   // r11: the hump's shoulder cup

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
        /// The right sole's height in the A-pose (torso units, Root frame): the floor estimate when a body's measured Lo is not to hand.
        public static float SoleRestY { get { var s = Seats[(int)Part.ShinR]; return (s.At + s.Rot * (s.Scale * (SoleScene - s.Ball))).y; } }
        // the hip centre: the body pivot (lean and bob turn the torso and arms about it; the legs hang from the root)
        public static Vector3 HipCentre => Hump ? new Vector3(0f, -0.415f, 0.01f) : new Vector3(0f, -0.438f, 0f);   // r11: between the hump's hip cups

        /// The super forearm's scale multiplier on the rig's (gorilla gait reach, option 1 of UNITY-HANDOFF: kmul 0.95 to 1.045 is x1.10). It scales the whole part (fist and girth
        /// too, not just the length): the forearm's axis (tip minus ball) is 38 degrees off every node axis, so a length-only stretch would need a shear the node cannot hold.
        /// A const, read at Build and by RestReach and Dims alike, so the IK and the mesh cannot disagree. The shoulder sink (PlantSinkW, PlantSinkG) closes the rest of the reach.
        public const float ForearmStretch = 1.10f;
        /// The gorilla gait's forearm (BossView.GorillaGait). The plan asked for 1.04 "if the lean gives the reach": measured 2026-11-16 (review round 1, SolveFist on the M1 legs), it does
        /// not at the walk's plant ends (the fist hovered 0.52 m at 1.04, and lowering the hips for it needs knees past the rig's 45), so it stays at today's 1.10: this arm only spans
        /// 0.78 to 1.10 torso units of reach whatever the elbow does.
        public const float ForearmStretchGorilla = 1.10f;
        public static float Stretch => Parts == PartSet.R12 ? ForearmStretchR12 : Parts == PartSet.R11 ? ForearmStretchR11 : GorillaParts ? ForearmStretchGorilla : ForearmStretch;
        /// r11's forearm (assembly_r11 already scales it to 2.1858): measured as below.
        public const float ForearmStretchR11 = 1.25f;
        /// r12's forearm (its elbow moved out with the roll-0 arm): measured as below.
        public const float ForearmStretchR12 = 1.4f;
        public static float ForearmScale => Seats[(int)Part.SuperForearm].Scale * Stretch;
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
        public float Lo;              // torso units: the lowest point of the A-pose (the floor in the Root's frame before any crouch)
        public PartSet BuiltParts;    // the part set this body was built with (BossView rebuilds it when JuggernautBody.Parts says otherwise)
        public bool BuiltGorilla => BuiltParts != PartSet.Today;
        public int Count;             // parts built: 9 or 8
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
            var seats = Seats;
            for (int i = 0; i < seats.Length; i++) if (Asset(seats[i]) == null) return null;
            var b = new JuggernautBody { BuiltParts = Parts, Count = seats.Length };
            b.Root = new GameObject("juggernaut").transform;
            b.Root.SetParent(parent, false);
            b.Body = Pivot(b.Root, "body", Vector3.zero, Quaternion.identity, HipCentre, Quaternion.identity);
            var mats = new Material[System.Enum.GetValues(typeof(TripoPart)).Length];
            for (int i = 0; i < seats.Length; i++)
            {
                var s = seats[i];
                Transform pivot;
                if (i == (int)Part.Torso) pivot = Pivot(b.Body, "torso", HipCentre, Quaternion.identity, Vector3.zero, Quaternion.identity);
                else if (i == (int)Part.Head) pivot = Pivot(b.Pivots[(int)Part.Torso], "Head", Vector3.zero, Quaternion.identity, s.At, s.Rot);   // a child of the torso, at the neck
                else
                {
                    var ps = seats[(int)s.Parent];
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
                var a = Asset(s);
                var node = new GameObject("tripo " + a.Name).transform;
                node.SetParent(holder, false);
                node.localRotation = Quaternion.Euler(0, SeatYaw(s), 0);
                node.localScale = Vector3.one * s.Node;
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = a.Mesh;
                var mr = node.gameObject.AddComponent<MeshRenderer>();
                Material m;
                if (s.Extra != null) m = material(a);   // the M1 and M2 parts carry their own textures
                else { ref var mm = ref mats[(int)s.Mesh]; if (mm == null) mm = material(a); m = mm; }
                mr.sharedMaterial = m;
                mr.renderingLayerMask |= Feel.HlLook.ActorLayer;   // the boss takes the mechs' 6 px line (plan item 7; EnemyView.MarkActorParts agrees)
                b.Renderers[i] = mr;
            }
            // the held-drone anchors: the fist tip, and a point on the open hand's palm
            b.SuperHand = new GameObject("held anchor super").transform; b.SuperHand.SetParent(b.Pivots[(int)Part.SuperForearm], false);
            b.SuperHand.localPosition = ForearmScale * (ForearmTip - seats[(int)Part.SuperForearm].Ball);
            var sm = seats[(int)Part.SmallArm];
            b.SmallHand = new GameObject("held anchor small").transform; b.SmallHand.SetParent(b.Pivots[(int)Part.SmallArm], false);
            b.SmallHand.localPosition = sm.Scale * (Vector3.Lerp(sm.Ball, SmallHandTip, 1f - HandInset) - sm.Ball);
            // stand it on its soles and scale it to the sim's height
            float lo = float.MaxValue, hi = float.MinValue;
            var toRoot = b.Root.worldToLocalMatrix;
            foreach (var r in b.Renderers)
            {
                if (r == null) continue;
                var mb = r.GetComponent<MeshFilter>().sharedMesh.bounds; var m = toRoot * r.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                    float y = m.MultiplyPoint3x4(c).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
            }
            b.Height = hi - lo; b.Lo = lo;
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
        // The view's copies of the sim speeds (GDD-D147 (6), 2026-11-20: walk 3.3 x SpeedK = 6.0 m/s, charge 7.6 x SpeedK = 13.8 m/s; were GDD-D110's 3.0 and 7.0; HlRoster.BossSpeed and BossChargeSpeed
        // follow when slice S lands, and a test then pins these to them). The cadence is the walk's speed over its stride, the same for the lope and the
        // gallop (so the phase never jumps between them); a faster boss takes a longer step (the sweep scales with |V|), up to GallopRef = BossMaxSpeed.
        public static float WalkRef = 3.3f * HlTune.SpeedK, ChargeRef = 7.6f * HlTune.SpeedK, GallopRef = 8.4f;
        // The gallop weight is a smooth step of the sim's speed from GallopOn - GallopBand to GallopOn + GallopBand (6.71 m/s +- 0.69: 6.02 to 7.4, so the walk's 6.0 is 0 and the gallop's 7.4 is 1): there is no
        // switch to flicker at 6.5. (The pose keeps no history, so a latching hysteresis is not available; the band does the same job.)
        public static float GallopOn = 6.71f, GallopBand = 0.69f, FlightRise = 0.07f;   // FlightRise: torso units the hip rises over the flight beat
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
        public static float TellDrawG = 55f;   // the gorilla tell draws the arm back from plumb under the lean (r11's short arm needs more to read at range)
        public static float TellLean = 24f, TellKnee = 28f, TellHip = 30f, TellDraw = 40f, TellElbow = 35f, TellSmall = 25f; public const int TellIn = 8;
        // the charge on top of the lope lean, the recovery after it, stagger and roar (item 4)
        public static float ChargeLean = 10f, StagLean = 25f, RoarLean = 18f, RoarOut = 35f, RoarFlex = 40f;
        // GDD-D147 (7), the shoulder bash's tell (Raid.ShoulderTelling, 0.7 s, the boss stood still): it drops the super shoulder (a roll onto that side), crouches and
        // tucks the super arm back out of the way over ShoulderIn ticks, then lunges into the last ShoulderThrust ticks as the bash lands. Nothing after: the sim keeps no
        // clock of the bash itself (ShoulderT is 0 again), and the shove is the mechs'.
        public static float ShoulderRoll = 14f, ShoulderLean = 8f, ShoulderLunge = 12f, ShoulderKnee = 18f, ShoulderHip = 20f, ShoulderTuck = 25f;
        public const int ShoulderIn = 8, ShoulderThrust = 6;
        public const int StagSnapG = 24, StagFadeG = 28;   // the gorilla stagger's rock back, and the stance fade while one runs
        // RecoverRise follows the charge's Recover (GDD-D147 cut BossRecover from 1.0 to 0.7 s, 42 ticks): the old literal 60 left the legacy gait's rise 18 ticks short of done
        // when the Recover ended. Only the legacy (non-gorilla) gait reads it; the gorilla gait eases its lean over LeanIn.
        public const int ChargeIn = 6, StagSnap = 6, StagOut = 20, RecoverRise = (int)(HlRoster.BossRecover * Hz + 0.5f), RoarIn = 8;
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
        public const int HurlRise = 24;   // GDD-D147: the hurl's hold comes in over 0.4 s of its 1.2 s tell
        public const int GrabReach = 18, SnapTicks = 4, FollowTicks = 20, BreakSnap = 3, BreakOut = 24, HeldAfter = 18;   // the drone follows the hand from 0.3 s into the grab (HeldAfter ticks)

        // ---- the gorilla read (kr0 2026-11-16 "still doesn't read as gorilla like"; tech-artist review 2026-11-16-gorilla-read-review.md, POSE items 1 to 7). BossView.GorillaGait (this
        // switch) turns it on; off is the gait above exactly. Lean: walk 50, gallop 52 rocking +-9 (forward on the fist strike, back as the feet land), charge 60, in over LeanIn ticks.
        // The walk is a lateral sequence: left foot at 0, right foot at 0.5, the fist a quarter cycle after the right foot (0.75), down 0.62 of the cycle. The gallop is a three-point
        // half-bound: the fist strikes at 0.60 (of the left foot's cycle), the body vaults over it, the legs swing through as a pair (the right foot 0.06 after the left) and the hips
        // rise through the flight. Every phase offset blends with the gallop weight, so nothing switches. Strides 11 m (walk, 0.50 Hz), 14 m (gallop), 18 m (charge, 0.71 Hz), tied
        // to the sim's speed. The fist is solved onto the floor (SolveFist) through every plant, so no shoulder sink. The small arm stays tucked. While the core is open the body rears
        // up to lean RearLean (kr0's call in the round 2 plan: built behind this switch). The head (M2) counter-pitches against the lean to keep the gaze level.
        public static bool Gorilla = true;
        public static float LeanWG = 50f, LeanGG = 52f, LeanCG = 60f, RockG = 9f, NodWG = 1.5f;
        // RUN and STAND (kr0, Review Desk ASSET-048, 2026-11-16: "run like Winston ... and also go into standing mode"): the gorilla gait is RUN, on all fours, low and fist-led;
        // idle, block, slam, roar, grab, throw and the core window STAND, upright. Pose.Run is the blend (1 runs, 0 stands), keyed on sim state only: the stride's share of the sim's
        // speed (the sim eases a stopping boss's speed down), and each state's own clock, so rising onto the legs and dropping back to the knuckles take LeanIn ticks.
        public const int LeanIn = 16, TellArmOut = 12, RearIn = 20;
        /// The super shoulder's abduction while it runs and stands (degrees about the body's Z, positive swings the arm out): the r10 arm's elbow and pad cleared the chest and thigh.
        public static float AbductG = 12f, AbductRunG = 12f, LegRollG = -20f;   // LegRollG: the right thigh rolls inward this much in the bound (the right shin swings forward through the arm)
        // the gorilla guard (measured 2026-11-16, a sweep against the core): the wall is about 5 m wide, so block yaw 30 plus cover yaw 52 centres it on the core, and flex 40 puts the centre plate level with it
        public static float BlockFlexG = 10f, BlockYawG = 30f, CoverYawG = 52f;
        public static float ShieldRoll = -110f;   // measured 2026-11-16 (a sweep of the roll at the guard): the wall stands upright (runs.up 0.99) and faces 0.67 forward; at 0 it lay flat over the head
        public const float ShieldSnapOver = 0.15f;
        public const int ShieldHeld = 1 << 20;   // ShieldTick once the deploy is over (held through the guard)
        /// The deploy's beats as fractions of the sim's block tell (HlRoster.BlockTell, 30 ticks at 0.5 s): slide out 0.30, the centre-first stagger 0.13, swing 0.30, the snap at 0.73 for 0.20.
        /// Every plate is up by the snap's start and the snap ends inside the tell, whatever the tell is retuned to.
        public struct ShieldBeats { public int Tell, Slide, Stagger, Swing, SnapAt, SnapLen; }
        public static ShieldBeats ShieldBeatsFor(int tellTicks)
        {
            int T = Mathf.Max(8, tellTicks); var b = new ShieldBeats { Tell = T, Slide = Mathf.Max(1, Mathf.RoundToInt(0.30f * T)), Stagger = Mathf.RoundToInt(0.13f * T), Swing = Mathf.Max(1, Mathf.RoundToInt(0.30f * T)), SnapLen = Mathf.Max(1, Mathf.RoundToInt(0.20f * T)) };
            b.SnapAt = Mathf.Max(b.Slide + b.Stagger + b.Swing, Mathf.RoundToInt(0.73f * T)); b.SnapLen = Mathf.Min(b.SnapLen, Mathf.Max(1, T - b.SnapAt));
            return b;
        }
        /// The beats for the sim's own tell, by reference.
        public static ShieldBeats ShieldBeatsNow => ShieldBeatsFor(Ticks(HlRoster.BlockTell));
        /// One plate of n at this pose: how far it has slid out along the forearm and swung up into the wall (0 folded, 1 deployed): the plates slide out along the forearm, swing up from
        /// the centre outwards, and snap past the wall (Pose.Snap); on the drop the outer plates swing down first (half the plates' fade), then all slide home (BlockOff / 2 each). Pure of the pose.
        public static void ShieldPlate(int i, int n, in Pose p, out float slide, out float swing)
        {
            slide = swing = 0f;
            if (p.ShieldTick == Never) return;
            var bt = ShieldBeatsFor(p.ShieldTell);
            float half = (n - 1) * 0.5f, st = Mathf.Abs(i - half) * (bt.Stagger / Mathf.Max(half, 1f)), stMax = bt.Stagger;   // centre first, the outer plates a stagger later
            slide = Smooth(Ramp(p.ShieldTick, bt.Slide));
            swing = Smooth(Ramp(p.ShieldTick - bt.Slide - Mathf.RoundToInt(st), bt.Swing));
            if (p.ShieldDrop != Never)
            {
                int half2 = BlockOff / 2;
                swing *= 1f - Smooth(Ramp(p.ShieldDrop - Mathf.RoundToInt((stMax - st) * 0.5f), half2));
                slide *= 1f - Smooth(Ramp(p.ShieldDrop - half2, half2));
            }
        }
        public const float KneeMaxG = 44.5f;
        public const int StrideOutG = 18;   // the gorilla stride's fade as a charge stops (its legs swing further than today's)
        public const int LeanOutG = 20;   // the gorilla lean (67 degrees at the charge) eases out over this many ticks of the charge's Recover; over LeanIn (16) the step peaked at 6.4 degrees a tick once GDD-D147 made the charge 13.8 m/s
        // LeanIn: the upper body's ramp (lean and arm) into a stride: 50 degrees in 12 ticks would snap
        public static float FistAtW = 0.75f, FistAtG = 0.60f, FistShareW = 0.62f, FistShareG = 0.28f, FootOffW = 0.5f, FootOffG = 0.06f;
        public static float StrideWG = 11f, StrideGG = 14f, StrideCG = 18f, HipFrontG = 26f, HipBackG = 15f, GallopStanceG = 0.28f;   // the hips swing 26 forward, 15 back (the rig note's -15). On the r12 legs (lg 0.757) 30 forward left the rear knee at 45 for 52 of 240 walking ticks (measured 2026-11-16: at the hand-off the front foot reaches full extension, the hip sits 0.9 leg-lengths high and the rear leg bends 40); 26 peaks at 35 degrees in the walk and 42 in the gallop. Each foot is down 0.43 of the walk, a 0.07 gap the fist does not cover
        public static float BobWG = 0.40f, BobGG = 0.30f, FlightRiseG = 0.19f, VaultPeakG = 0.30f;   // the gallop's 1.2 m heave: 0.3 m of torso bob plus the hips rising FlightRiseG torso units (about 1.2 m) through the flight
        public static Vector3 SmallTuckW = new Vector3(-35f, 0f, -15f), SmallTuckG = new Vector3(-45f, 0f, -25f); public static float SmallSway = 4f;
        public static float SwingElbowG = 22f, SwingDipG = 10f, PopLeadG = 0.08f;
        // The head's counter-pitch. rig.json's M2 note says about 0.6 x lean, capped at 30 (past that the head leaves the r9 collar). On the r11 hump the head sits low under the
        // hump: close-ups at 14 m (2026-11-16) show it seated at 50, with the face level at the charge. 0.85 x lean capped at 50 keeps the gaze near level at the walk (42), gallop (44 +-8)
        // and charge (50); a look call for kr0. On M1/M2 (the r9 collar) it stays at the art note's 0.6 and 30.
        public static float HeadCounter = 0.85f, HeadMax = 50f, HeadCounterM2 = 0.6f, HeadMaxM2 = 30f;
        public static float RearLean = 18f, RearFlex = 40f, RearOut = 35f, RearElbow = 30f;   // the core-window rear-up: lean 20 or less, both arms swung out from the bared chest

        // the active gait's numbers (the gorilla read's when Gorilla is on, today's when off)
        static float HipF => Gorilla ? HipFrontG : HipFront;
        static float HipB => Gorilla ? HipBackG : HipBack;
        static float StrW => Gorilla ? StrideWG : StrideW;
        static float StrG => Gorilla ? StrideGG : StrideG;
        static float StanceG => Gorilla ? GallopStanceG : GallopStance;
        static float Rise(float g) => Gorilla ? FlightRiseG * g : FlightRise;   // the gorilla walk's short foot gap (the fist holds it up) is no flight
        /// The walk's lean at full stride in the active gait (35 today, 50 the gorilla read).
        public static float LeanWalk => Gorilla ? LeanWG : LeanW;
        /// Ticks Hunt's clock (HuntIn) runs after a charge or a slam: the legs come in over StrideIn, the gorilla lean over LeanIn.
        /// (In phase 3 a charge's cooldown is short: Cd reaches 0 about 19 ticks into Hunt, so the window never runs into a Cd that has stopped counting.)
        static int HuntWindow(Enemy e) => Gorilla ? Mathf.Max(1, Mathf.Min(LeanIn, Ticks(BossCooldownAt(e)) - Ticks(HlRoster.BossRecover) - 1)) : StrideIn;   // never under 1 (Ramp over 0 ticks)

        struct Beat { public float Lean, Knee, Hip; public Vector3 Shoulder, Elbow, Small; public float Lift; }
        static Beat Lerp(in Beat a, in Beat b, float t) => new Beat { Lean = Mathf.Lerp(a.Lean, b.Lean, t), Knee = Mathf.Lerp(a.Knee, b.Knee, t), Hip = Mathf.Lerp(a.Hip, b.Hip, t),
            Shoulder = Vector3.Lerp(a.Shoulder, b.Shoulder, t), Elbow = Vector3.Lerp(a.Elbow, b.Elbow, t), Small = Vector3.Lerp(a.Small, b.Small, t), Lift = Mathf.Lerp(a.Lift, b.Lift, t) };

        // The grab's pose: reachW (0 to 1) the arm toward the drone, up the lift to overhead, arch the torso's lean from the walk's stance to rearing back.
        static Beat GrabBeat(float reachW, float up, float arch, float reachFlex, float reachYaw, in Dims d)
        {
            var b = new Beat { Lean = Mathf.Lerp(LeanWalk, -ArchBack, arch), Knee = Mathf.Lerp(CrouchW, HoldKnee, arch) };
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

        public struct Dims { public float ThighLen, ShinLen, Reach, MetresPerUnit, Lo; }   // Lo: the floor in the Root's frame (torso units) before any crouch
        public static Dims DimsFor(float metresPerUnit) => DimsFor(metresPerUnit, JuggernautBody.SoleRestY);
        public static Dims DimsFor(float metresPerUnit, float lo) => new Dims { ThighLen = JuggernautBody.ThighLen, ShinLen = JuggernautBody.ShinLen, Reach = JuggernautBody.RestReach, MetresPerUnit = metresPerUnit, Lo = lo };

        public struct Pose
        {
            public float Lean, Roll, BodyLiftM, RootDropU;
            public float HipR, KneeR, HipL, KneeL;
            public Vector3 Shoulder, Elbow, SmallArm;
            public float Pop, Spread, Cover, Raise, Impact, Core, CorePulse, Tell, RicochetPulse, Walk, Phase;
            public float Gallop;   // 0 the knuckle-walk, 1 the gallop (the blend; the charge is 1)
            public float Bash;     // GDD-D147 (7): 0 to 1 the shoulder drop (the bash's tell), for the tests
            public float Grab, Arch, Release, Break;   // the drone beats: the arm's lift (0 down, 1 overhead), the torso's arch back, the throw's snap and follow-through, the grip break's recoil
            public bool Held;      // a drone is in the hand: the juicer's drone view follows BossView.HeldAnchor (from 0.3 s into the grab, until the release)
            public float Sink;   // torso units the super shoulder sinks while the fist takes the weight (the plant's plateau)
            public bool Plant;   // the knuckle is planted this tick (the lope)
            public float FootOff, FistAt, FistShare;   // the gait's phase offsets: the right foot's plant, the fist's plant (both after the left foot's at 0) and the fist's planted share
            public float Head;   // the head's pitch (degrees about X; negative tips it back): the gaze kept level against the lean (M2; none on today's parts)
            public float Rear;   // 0 to 1: the core-window rear-up (gorilla gait)
            public float LegRoll;   // degrees: the right thigh's inward roll about the body's forward axis (gorilla bound)
            public float Run;    // gorilla gait: 1 runs on all fours (RUN), 0 stands upright (STAND)
            public float Plate0, Plate1, Plate2, Snap;   // gorilla shield deploy: three plates' swing (0 folded on the forearm, 1 open; ShieldPlate(i, 3)) and the full-spread snap
            public float ForearmRoll;                   // degrees about the forearm's own axis (the guard turns the plates' fan from lying flat to standing up in front of the chest)
            public int ShieldTell;                      // the sim's block tell in ticks (the beats are fractions of it)
            public int ShieldTick, ShieldDrop;          // ticks since the deploy began (Never: folded) and since the drop began (Never: not dropping); ShieldPlate reads them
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

        public static float StrideFor(float height) => StrW * height / HlRoster.BossHeight;
        public static float StrideAt(float height, float g) => Mathf.Lerp(StrW, StrG, g) * height / HlRoster.BossHeight;
        /// The stride shown at this gallop weight; the charge's own (18 m in the gorilla gait; today the gallop's).
        public static float StrideOf(float height, float g, bool charge) => charge && Gorilla ? StrideCG * height / HlRoster.BossHeight : StrideAt(height, charge ? 1f : g);

        /// The speed the cadence is set from (m/s): the walk's (WalkRef), or the charge's, x BossEnrageSpeed in phase 3.
        public static float NominalSpeed(Enemy e, bool charge) => (charge ? ChargeRef : WalkRef) * (e.Phase >= 3 ? HlRoster.BossEnrageSpeed : 1f);
        public static float Speed(Enemy e) => Mathf.Sqrt(e.Vx * e.Vx + e.Vz * e.Vz);
        /// 0 the knuckle-walk, 1 the gallop: a smooth step of the sim's speed about GallopOn; the charge is always 1.
        public static float GallopWeight(float speed, bool charge) => charge ? 1f : Smooth((speed - (GallopOn - GallopBand)) / (2f * GallopBand));
        /// Gait cycles per second at this state's cadence (the lope's and the gallop's are the walk's; the charge has its own).
        public static float Cadence(Enemy e, bool charge) => NominalSpeed(e, charge) / StrideOf(e.H, 0f, charge);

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
                case EState.Hurl: c.Throw = Ticks(HlRoster.HurlTell - e.T); break;   // GDD-D147: the rubble hurl holds the slab overhead in the throw's own beat (BossView draws the slab)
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
                if (afterCharge >= 0 && afterCharge < HuntWindow(e)) c.HuntIn = afterCharge;
                else if (afterSlam >= 0 && afterSlam < HuntWindow(e)) c.HuntIn = afterSlam;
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
        public static float Walk(Enemy e, float throwCdFull = 0f) => WalkWith(e, throwCdFull, StrideIn);
        /// Walk with Hunt's ease-in after a charge or slam over rampTicks (the gorilla upper body uses LeanIn).
        static float WalkWith(Enemy e, float throwCdFull, int rampTicks, bool stagFade = true)
        {
            if (e.Dropping) return 0f;
            var c = ClocksOf(e, false, throwCdFull);
            if (e.State == EState.Charge) return Ramp(c.Charge, ChargeIn);
            if (c.Rise != Never) return Gorilla ? 1f - Smooth(Ramp(c.Rise, StrideOutG)) : 1f - Ramp(c.Rise, StrideOut);
            if (e.State != EState.Hunt) return 0f;
            float v = Speed(e);
            float w = Mathf.Clamp(v / (Cadence(e, false) * StrideAt(e.H, GallopWeight(v, false))), 0f, 1.25f);   // capped at 1.25: the sim never runs faster than 1.25 x what the stride covers (the cap speed over the walk gait's cover); the share of a full stride the sweep covers at this speed
            if (c.HuntIn != Never) w *= Ramp(c.HuntIn, rampTicks);
            if (c.HuntHold) w = Mathf.Max(w, 1f);
            if (e.Stag > 0f && stagFade) w *= 1f - Ramp(Ticks(e.Stag), StagOut);   // the sim stands still while staggered (its velocity is stale)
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
            float walkFs = Mathf.Clamp(lg * (Mathf.Sin(HipF * Mathf.Deg2Rad) + Mathf.Sin(HipB * Mathf.Deg2Rad)) / strideU, 0.2f, 0.9f);
            return Mathf.Lerp(walkFs, StanceG, gallop);
        }
        /// How much of the hips' full swing the stance sweeps: the planted share times the stride, over the swing the hip range covers. 1 at the walk; under 1 in the gallop (a shorter stance, a smaller swing).
        public static float Sweep(float height, in Dims d, float gallop, bool charge = false)
        {
            float lg = d.ThighLen + d.ShinLen, strideU = StrideOf(height, gallop, charge) / d.MetresPerUnit;
            return StanceShare(height, d, gallop) * strideU / (lg * (Mathf.Sin(HipF * Mathf.Deg2Rad) + Mathf.Sin(HipB * Mathf.Deg2Rad)));
        }

        // ---- the legs (IK on a hip that rides over the planted soles). The hip travels over an arc: each planted sole sits z ahead of the hip, the leg spans
        // r0 (the span of a knee bent by the crouch), so the hip's height over a foot is sqrt(r0^2 - z^2): low as a foot lands, highest when it is under the hip.
        // Two planted feet share one hip height (the weighted mean of what each wants; a landing foot's weight rises in 4 % of its stance and a leaving foot's
        // falls over its last 20 %), and each foot's knee is solved so its sole stays on the floor. In the gallop's flight beat (both feet off) the hip eases between
        // the leaving foot's height and the landing foot's. Swing: the knee blends from where the stance ended to where the next stance starts, plus a heel lift
        // and a swing tuck; the sole's z runs from the rear to the front. Every number is a function of the phase, so the pose is pure and continuous.
        static float PlantWeight(float p) => Smooth(p / (Gorilla ? 0.15f : 0.04f)) * (1f - Smooth((p - 0.8f) / 0.2f));   // the gorilla feet disagree more (30 forward, 15 back): the landing foot takes the weight over 15 % of its stance, not in two ticks
        static float Span(float kneeDeg, in Dims d)
        {
            float k = kneeDeg * Mathf.Deg2Rad; return Mathf.Sqrt(d.ThighLen * d.ThighLen + d.ShinLen * d.ShinLen + 2f * d.ThighLen * d.ShinLen * Mathf.Cos(k));
        }
        static float Over(float z, float r0) => Mathf.Sqrt(Mathf.Max(0.01f, r0 * r0 - z * z));
        // the hip height at global phase u (the left foot's plant at 0, the right foot's at off: 0.5 today, 0.5 to 0.06 in the gorilla gait)
        static float HipHeight(float u, float fs, float off, float walk, float r0, in Dims d, float g = 1f)
        {
            float lg = d.ThighLen + d.ShinLen, sf = Mathf.Sin(HipF * Mathf.Deg2Rad), sb = Mathf.Sin(HipB * Mathf.Deg2Rad);
            float sum = 0f, wsum = 0f, sinceLift = 1f, untilLand = 1f;
            float reach = 0.995f * lg, cap = float.MaxValue; bool g2 = Gorilla;
            float cz0 = 0f, cw0 = 0f, cz1 = 0f, cw1 = 0f;   // the reach caps (gorilla): each foot's z and the cap's weight
            for (int f = 0; f < 2; f++)
            {
                float ui = g2 ? u - off * f : u + 0.5f * f; ui -= Mathf.Floor(ui);   // (today's gait: main's arithmetic, bit for bit)
                float cw, cz;
                if (ui >= fs)
                {
                    sinceLift = Mathf.Min(sinceLift, ui - fs); untilLand = Mathf.Min(untilLand, 1f - ui);
                    cz = walk * lg * sf; cw = Smooth((ui - 0.9f) / 0.1f);   // about to land: the hips come down to where it will reach
                }
                else
                {
                    float p = ui / fs, w = PlantWeight(p); cz = walk * lg * (sf - (sf + sb) * p);
                    if (g2) { if (p >= 0.5f) sinceLift = 0f; else untilLand = 0f; }   // gorilla: a planted foot with no weight yet (just landed) or none left (leaving) is where the flight starts or ends (today's gait keeps its one-sample edge)
                    sum += w * Over(cz, r0); wsum += w;
                    cw = p < 0.5f ? 1f : w;
                }
                if (f == 0) { cz0 = cz; cw0 = cw; } else { cz1 = cz; cw1 = cw; }
            }
            float hh;
            if (wsum > 1e-3f) hh = sum / wsum;
            else
            {
                // flight (no foot down): ease from the leaving foot's height to the landing foot's
                float t;
                if (g2) t = Smooth(sinceLift / Mathf.Max(sinceLift + untilLand, 1e-3f));
                else { float m = u - Mathf.Floor(u * 2f) * 0.5f; t = Smooth((m - fs) / Mathf.Max(0.5f - fs, 1e-3f)); }   // today's gait: main's formula exactly (its feet are always half a cycle apart)
                hh = Mathf.Lerp(Over(-walk * lg * sb, r0), Over(walk * lg * sf, r0), t) + Rise(g) * Mathf.Sin(Mathf.PI * t) * Mathf.Min(1f, walk * 2f);   // and up: the body is in the air
            }
            if (g2)
            {
                // never higher than a planted (or landing) foot can reach: the gorilla feet land far ahead and leave not far behind, and the mean would hang the front leg off the floor
                float on = Mathf.Min(1f, walk * 4f);   // (a standing boss has nothing to reach for)
                if (cw0 > 0f) hh = Mathf.Min(hh, Mathf.Lerp(hh, Mathf.Sqrt(Mathf.Max(0.01f, reach * reach - cz0 * cz0)), cw0 * on));
                if (cw1 > 0f) hh = Mathf.Min(hh, Mathf.Lerp(hh, Mathf.Sqrt(Mathf.Max(0.01f, reach * reach - cz1 * cz1)), cw1 * on));
            }
            return hh;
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
        static void Leg(float u, float global, float oi, float fs, float off, float walk, float amp, float g, float r0, in Dims d, out float hip, out float knee, out float lift, float exNow = 0f, float exEnd = 0f, float exStart = 0f)
        {
            float lg = d.ThighLen + d.ShinLen, sf = Mathf.Sin(HipF * Mathf.Deg2Rad), sb = Mathf.Sin(HipB * Mathf.Deg2Rad);
            if (u < fs)
            {
                float p = u / fs, h0 = HipHeight(global, fs, off, walk, r0, d, g) - exNow;   // exNow: the bound's hips brought down to the fist's reach (the planted knee takes it)
                float zs = walk * lg * (sf - (sf + sb) * p);
                Stance(zs, h0, d, out hip, out knee);
                if (Gorilla && knee > KneeMaxG) { knee = KneeMaxG; hip = SolveHip(zs, knee, d); }   // the rig's 45: past it the rear heel lifts a little instead (a toe-off)
                lift = lg - h0;
            }
            else
            {
                float q = (u - fs) / (1f - fs);
                float uEnd = Gorilla ? fs + oi : fs - oi, uStart = Gorilla ? oi : -oi; uEnd -= Mathf.Floor(uEnd); uStart -= Mathf.Floor(uStart);   // (today's gait keeps main's expression, bit for bit)   // where this foot's stance ended and the next starts, in the left foot's phase
                Stance(-walk * lg * sb, HipHeight(uEnd, fs, off, walk, r0, d, g) - exEnd, d, out _, out float kS);
                Stance(walk * lg * sf, HipHeight(uStart, fs, off, walk, r0, d, g) - exStart, d, out _, out float kE);
                float heel = q < 0.3f ? Mathf.Sin(Mathf.PI * q / 0.3f) * (HeelLift + GallopHeel * g) : 0f;
                float z = q < 0.3f ? -sb : Mathf.Lerp(-sb, sf, Smooth((q - 0.3f) / 0.55f));
                knee = Mathf.Lerp(kS, kE, Smooth(q)) + ((SwingKnee + GallopTuck * g) * Mathf.Sin(Mathf.PI * q) + heel) * amp;
                hip = SolveHip(walk * lg * z, knee, d); lift = 0f;
                if (Gorilla) { knee = Mathf.Min(knee, KneeMaxG); hip = Mathf.Min(SolveHip(walk * lg * z, knee, d), 49.5f); }   // the rig's 45 knee and 50 hip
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

        // ---- the gorilla gait's planted fist: forward kinematics of the super arm in the Root's frame (torso units), from the same seats JuggernautBody.Build mounts, so the solve
        // and the mesh agree; and a two-joint solve (shoulder flex, elbow) that puts the knuckle on a floor point in the sagittal plane.
        /// The fist tip in the Root's frame for this trunk (lean, roll, lift in torso units, the shoulder pop in torso units) and arm (shoulder.x, elbow.x, as JuggernautBody.Turn takes them).
        public static Vector3 FistRoot(float lean, float roll, float liftU, float pop, float shoulderX, float elbowX, out Vector3 shoulder) => FistRoot(lean, roll, liftU, pop, shoulderX, elbowX, AbductNow, out shoulder);
        // the abduction in use this pose: AbductG standing and walking, AbductRunG in the bound (the right shin swings forward through the arm at 12: 900 vertices inside, none at 28). Compute sets it from the gallop
        // weight before anything reads it, per thread, so every pose is still a function of its inputs alone.
        [System.ThreadStatic] static float abductCtx; [System.ThreadStatic] static bool abductSet;
        static float AbductNow => !Gorilla ? 0f : abductSet ? abductCtx : AbductG;
        public static Vector3 FistRoot(float lean, float roll, float liftU, float pop, float shoulderX, float elbowX, float abduct, out Vector3 shoulder)
        {
            var seats = JuggernautBody.Seats; var su = seats[(int)JuggernautBody.Part.SuperUpperArm]; var sf = seats[(int)JuggernautBody.Part.SuperForearm];
            var body = Quaternion.Euler(lean, 0f, roll); var at = JuggernautBody.HipCentre + Vector3.up * liftU;
            var sh = su.At - JuggernautBody.HipCentre + JuggernautBody.ShoulderCupAxis * pop;
            var inv = Quaternion.Inverse(su.Rot);
            var tip = JuggernautBody.ForearmScale * (JuggernautBody.ForearmTip - sf.Ball);
            var arm = Quaternion.Euler(shoulderX, 0f, abduct) * su.Rot * (inv * (sf.At - su.At) + Quaternion.Euler(elbowX, 0f, 0f) * (inv * sf.Rot) * tip);
            shoulder = at + body * sh;
            return at + body * (sh + arm);
        }
        public const float ElbowMin = -20f, ElbowMax = 60f;
        static float reachFor = -1f, reach2d;   // (a static cache keyed on the forearm scale: pure, but not for poses run on worker threads)
        public static float ExcessMax = 0.035f;   // torso units: about what a planted knee takes from the 26 degree crouch to 44.5 on the r12 legs
        public static float ReachFrac = 0.99f;   // the share of the arm's full reach the solve aims for (nearer 1 the Jacobian turns singular)
        public static float RaiseMax = 0.02f;   // torso units (about 0.1 m): the most the body rises for a fist closer than the arm folds; more lifted the planted soles off the floor
        public static bool AllowRaise = true;    // a fist closer than the arm folds raises the body a little (the legs extend)
        static float minFor = -1f, reachMin;
        /// The arm's shortest swing-plane reach over the rig's elbow range (torso units).
        static float SagittalMin
        {
            get
            {
                float k = JuggernautBody.ForearmScale + 100f * (int)JuggernautBody.Parts + (Gorilla ? 1000f + AbductNow : 0f);
                if (minFor != k) { minFor = k; ReachRange(out reachMin, out _); }
                return reachMin;
            }
        }
        /// The arm's longest reach in its swing plane (torso units), for the tests.
        public static float ReachOfTheArm => SagittalReach;
        /// The shortest and the longest swing-plane reach over the rig's elbow range (torso units): this arm is nearly a fixed length (about 1.00 to 1.07).
        public static void ReachRange(out float min, out float max)
        {
            min = float.MaxValue; max = 0f;
            for (float el = ElbowMin; el <= ElbowMax; el += 2f) { var f = FistRoot(0f, 0f, 0f, 0f, 0f, el, out var sh); var v = f - sh; float r = Mathf.Sqrt(v.y * v.y + v.z * v.z); min = Mathf.Min(min, r); max = Mathf.Max(max, r); }
        }
        /// The super arm's longest reach in its swing plane (torso units): the elbow at about 25 (the bend this rig reaches furthest at), the shoulder's sideways offset taken out.
        static float SagittalReach
        {
            get
            {
                float k = JuggernautBody.ForearmScale;
                k += 100f * (int)JuggernautBody.Parts + (Gorilla ? 1000f + AbductNow : 0f);   // keyed on the part set and the gorilla switch (and the abduction) too
                if (reachFor != k)
                {
                    reachFor = k; reach2d = 0f;
                    for (float el = 0f; el <= 40f; el += 5f)
                    {
                        var f = FistRoot(0f, 0f, 0f, 0f, 0f, el, out var sh); var v = f - sh;
                        reach2d = Mathf.Max(reach2d, Mathf.Sqrt(v.y * v.y + v.z * v.z));
                    }
                }
                return reach2d;
            }
        }   // the rig's elbow range (InRange in the view tests)
        /// Shoulder.x and elbow that put the fist at (y, z) in the Root's frame; Newton on the two joints from a guess (the arm vertical, a small bend), clamped to the rig's ranges.
        /// Returns the height the fist misses by (positive: above the floor; 0 when it reaches).
        public static float SolveFist(float lean, float roll, float liftU, float pop, float y, float z, out float shoulderX, out float elbowX)
        {
            // out of reach (a boss standing up, a straightening leg): aim at the nearest point the arm can reach, so the solve stays smooth and the fist hangs just above the floor
            FistRoot(lean, roll, liftU, pop, -lean, 20f, out var sh);
            float dy = y - sh.y, dz = z - sh.z, dist = Mathf.Sqrt(dy * dy + dz * dz), rmax = ReachFrac * SagittalReach;
            if (dist > rmax) { y = sh.y + dy * rmax / dist; z = sh.z + dz * rmax / dist; }
            // two starts (the elbow bent a little, and a lot): the r12 arm's elbow sits out, and one start can settle on the wrong side; keep the closer, the first on a tie
            float r0 = Newton(lean, roll, liftU, pop, y, z, -lean, 20f, out float a0, out float e0), a1 = a0, e1 = e0, r1 = float.MaxValue;
            if (r0 > 1e-4f) r1 = Newton(lean, roll, liftU, pop, y, z, -lean - 20f, 45f, out a1, out e1);
            if (r1 < r0 - 1e-5f) { shoulderX = a1; elbowX = e1; } else { shoulderX = a0; elbowX = e0; }
            return FistRoot(lean, roll, liftU, pop, shoulderX, elbowX, out _).y - y;
        }
        static float Newton(float lean, float roll, float liftU, float pop, float y, float z, float a, float el, out float shoulderX, out float elbowX)
        {
            for (int i = 0; i < 8; i++)
            {
                var f = FistRoot(lean, roll, liftU, pop, a, el, out _);
                float ry = f.y - y, rz = f.z - z;
                if (ry * ry + rz * rz < 1e-8f) break;
                const float h = 0.5f;
                var fa = FistRoot(lean, roll, liftU, pop, a + h, el, out _); var fe = FistRoot(lean, roll, liftU, pop, a, el + h, out _);
                float j00 = (fa.y - f.y) / h, j01 = (fe.y - f.y) / h, j10 = (fa.z - f.z) / h, j11 = (fe.z - f.z) / h, det = j00 * j11 - j01 * j10;
                if (Mathf.Abs(det) < 1e-9f) break;
                float da = (-ry * j11 + rz * j01) / det, de = (-rz * j00 + ry * j10) / det;
                a += Mathf.Clamp(da, -30f, 30f); el = Mathf.Clamp(el + Mathf.Clamp(de, -30f, 30f), ElbowMin, ElbowMax);
                a = Mathf.Clamp(a, -150f, 40f);
            }
            shoulderX = a; elbowX = el;
            var g = FistRoot(lean, roll, liftU, pop, a, el, out _); return Mathf.Sqrt((g.y - y) * (g.y - y) + (g.z - z) * (g.z - z));
        }

        // The gorilla trunk at gait phase uu: lean (with the rock), the torso's lift (torso units), the roll, the root drop and the plant pop; a pure function of the phase.
        struct GaitCtx { public float G, Fs, Off, Zw, R0, Fo, Pf, LeanBase, LeanAmp, Amp, Walk, Cycle; }
        struct Trunk { public float Lean, LiftU, Roll, Drop, Pop, PlantW; }
        static Trunk TrunkAt(float uu, in GaitCtx k, in Dims d)
        {
            uu -= Mathf.Floor(uu);
            float v = uu - k.Fo; v -= Mathf.Floor(v);                  // the fist's own phase: 0 at its strike
            float rock = Mathf.Lerp(NodWG, RockG, k.G) * Mathf.Cos(2f * Mathf.PI * v);   // forward on the strike, back half a cycle on (as the feet land in the gallop)
            float bob = Mathf.Lerp(BobWG, BobGG, k.G) * 0.5f * Mathf.Cos(2f * Mathf.PI * (v - Mathf.Lerp(k.Pf * 0.5f, VaultPeakG, k.G)));   // the walk vaults over the locked arm (highest mid-plant)
            var t = new Trunk { Lean = k.LeanBase * k.LeanAmp + rock * Mathf.Min(k.LeanAmp, k.Amp), LiftU = bob * k.Amp / d.MetresPerUnit };
            t.PlantW = v < k.Pf ? Mathf.Sin(Mathf.PI * v / k.Pf) : 0f;
            t.Roll = (-Mathf.Lerp(PlantRollW, PlantRollG, k.G) * t.PlantW + Mathf.Lerp(SwayW, SwayG, k.G) * Mathf.Sin(2f * Mathf.PI * uu)) * k.Amp;
            t.Drop = d.ThighLen + d.ShinLen - HipHeight(uu, k.Fs, k.Off, k.Zw, k.R0, d, k.G);
            float lead = Mathf.Max(PopLeadG, PopUp / k.Cycle), down = PopDown / k.Cycle;
            t.Pop = v < k.Pf ? 1f : v > 1f - lead ? Smooth((v - (1f - lead)) / lead) : Mathf.Clamp01(1f - (v - k.Pf) / down);
            return t;
        }
        // How far the root must come down so the shoulder is within the arm's reach of the floor point z (the bound's flight would otherwise lift the vaulting body off its own fist).
        /// The hips' drop for the fist's reach at gait phase uu (torso units): solved through the fist's plant, eased from its leaving value to its landing value between plants, for a
        /// body leaning enough to plant. Continuous in uu, so the legs carry it (each planted knee bends for it).
        static float Excess(float uu, in GaitCtx k, in Dims d, float zLand, float travel)
        {
            float w = Smooth(Mathf.Clamp01((k.LeanAmp - 0.2f) / 0.8f)) * Smooth(Mathf.Clamp01(k.Walk * 2f - 0.5f));   // and only with a stride: standing, a straight leg turns 0.014 of drop into 17 degrees of knee   // only near full lean (a slow, half-leaning boss lets the fist hover rather than fold its knees past the rig's 45); the walk too (its plant ends were 0.5 m out of reach, review round 1): the planted knees take it
            if (w <= 0f) return 0f;
            float v = uu - k.Fo; v -= Mathf.Floor(v);
            // capped at what a planted knee can take from the crouch to the rig's 45 (past that the fist hovers rather than the soles sinking)
            if (v < k.Pf) return w * Mathf.Min(ExcessMax, ReachExcess(TrunkAt(uu, k, d), FistZ(v, zLand, travel, k.Pf), d));
            float e0 = Mathf.Min(ExcessMax, ReachExcess(TrunkAt(k.Fo + k.Pf, k, d), zLand - travel, d)), e1 = Mathf.Min(ExcessMax, ReachExcess(TrunkAt(k.Fo, k, d), zLand, d));
            return w * Mathf.Lerp(e0, e1, Smooth((v - k.Pf) / (1f - k.Pf)));
        }
        static float ReachExcess(in Trunk t, float z, in Dims d)
        {
            FistRoot(t.Lean, t.Roll, t.LiftU, PopOutU * Smooth(t.Pop), 0f, 0f, out var sh);
            float rmax = ReachFrac * SagittalReach, rmin = 1.03f * SagittalMin, dz = z - sh.z, dy = sh.y - (d.Lo + t.Drop);
            float far = dy - Mathf.Sqrt(Mathf.Max(0f, rmax * rmax - dz * dz));
            if (far > 0f) return far;
            float near = dy - Mathf.Sqrt(Mathf.Max(0f, rmin * rmin - dz * dz));   // negative: the floor point is closer than the arm folds, so the body rises (the legs extend)
            return AllowRaise ? Mathf.Max(-RaiseMax, Mathf.Min(0f, near)) : 0f;
        }
        // where the fist is planted at fist phase v (Root frame z): it lands travel / 2 ahead of the shoulder's mean place and the body passes over it
        static float FistZ(float v, float zLand, float travel, float pf) => zLand - travel * Mathf.Clamp01(v / pf);

        /// The ricochet glow pulse for a bolt that left the shield ageTicks ago (Never: none): full for RicochetHold ticks, then fading.
        public static float RicochetPulse(int ageTicks) => ageTicks < 0 ? 0f : ageTicks < RicochetHold ? 1f : 1f - Ramp(ageTicks - RicochetHold, RicochetFade);

        /// The pose for this tick. Pure: the same Enemy fields and tick give the same Pose. ricochetAge: ticks since this boss's newest red
        /// bolt left the shield (the sim's Orb Life), or Never.
        public static Pose Compute(Enemy e, int tick, in Dims d, int ricochetAge = Never, float reachYaw = 0f, float reachPitch = 0f, bool released = false, float throwCdFull = 0f)
        {
            var p = new Pose { ShieldTick = Never, ShieldDrop = Never, ShieldTell = Ticks(HlRoster.BlockTell) };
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
            int upIn = Gorilla ? LeanIn : StrideIn;   // the gorilla lean hands over over LeanIn ticks (50 degrees in 12 would snap)
            if (recov) { wu = Smooth(1f - Mathf.Clamp01(Ticks(e.T) / (float)upIn)); wl = Smooth(1f - Mathf.Clamp01(Ticks(e.T) / (Gorilla ? 6f : 4f))); walk = 1f; }
            bool chargeGait = ChargeGait(e, c);
            float g = GallopWeight(Speed(e), chargeGait);
            float lean, amp, drop, plantShare, gaitPop = 0f, leanShown;
            p.Walk = recov ? wu : walk; p.Phase = u; p.Gallop = g;
            if (!Gorilla)
            {
                float crouch = Mathf.Lerp(CrouchW, CrouchG, g), bob = Mathf.Lerp(BobW, BobG, g), plantFlex = Mathf.Lerp(PlantFlexW, PlantFlexG, g);
                lean = Mathf.Lerp(LeanW, LeanG, g); plantShare = Mathf.Lerp(PlantW, PlantG, g);
                float strideU = StrideAt(e.H, g) / d.MetresPerUnit, fs = StanceShare(e.H, d, g);
                // ---- the lope and the gallop: two feet and a knuckle
                amp = Mathf.Min(walk, 1f); float zw = walk * Sweep(e.H, d, g);   // amp: crouch, lean, tuck (a speed over the capacity does not bend further); zw: how far the soles sweep
                float r0 = Span(crouch * amp, d);
                Leg(u, u, 0f, fs, 0.5f, zw, amp, g, r0, d, out float hipL, out float kneeL, out _);          // the left foot plants with the knuckle
                float ur = u + 0.5f; if (ur >= 1f) ur -= 1f;
                Leg(ur, u, 0.5f, fs, 0.5f, zw, amp, g, r0, d, out float hipR, out float kneeR, out _);
                p.HipL = hipL; p.KneeL = kneeL; p.HipR = hipR; p.KneeR = kneeR;
                drop = d.ThighLen + d.ShinLen - HipHeight(u, fs, 0.5f, zw, r0, d, g);   // the whole rig drops to the hip's height over the planted soles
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
                p.FootOff = 0.5f; p.FistAt = 0f; p.FistShare = plantShare;
                leanShown = lean * amp;
            }
            else
            {
                abductCtx = Mathf.Lerp(AbductG, AbductRunG, g); abductSet = true;
                // ---- the gorilla gait: lateral-sequence walk blending into the three-point half-bound (offsets from the left foot's plant at u = 0)
                float off = Mathf.Lerp(FootOffW, FootOffG, g), fo = Mathf.Lerp(FistAtW, FistAtG, g), pf = Mathf.Lerp(FistShareW, FistShareG, g);
                float crouch = Mathf.Lerp(CrouchW, CrouchG, g);
                lean = chargeGait ? LeanCG : Mathf.Lerp(LeanWG, LeanGG, g); plantShare = pf;
                float strideU = StrideOf(e.H, g, chargeGait) / d.MetresPerUnit, fs = StanceShare(e.H, d, g);
                amp = Mathf.Min(walk, 1f); float zw = walk * Sweep(e.H, d, g, chargeGait);
                float r0 = Span(crouch * amp, d);
                // the upper body's share: in over LeanIn ticks as a charge starts or Hunt resumes, eased out over the charge's Recover (RecoverRise), the stride's share in Hunt
                // (the tell and the charge hold the lean: the tell adds the charge's 10 on top; a block, a slam or a roar starts from a stride, so the lean fades out over LeanIn
                // ticks rather than snapping 50 degrees: the pose keeps no history, so this assumes the boss was walking, as Hunt almost always is)
                int fromStride = c.BlockTell != Never ? c.BlockTell : c.Slam != Never ? c.Slam : c.Roar != Never ? c.Roar : c.Grab != Never ? c.Grab : e.State == EState.Hurl ? c.Throw : Never;   // (GDD-D147: a hurl starts from a stride like a grab)
                // a stagger takes the lean out over LeanIn from its start (the overlay's snap back is the jolt) and gives it back over its last StagOut ticks
                float spreadLa = c.Drop != Never ? 1f - Smooth(Ramp(c.Drop, LeanIn)) : spread;   // after a block drop the stance comes back over LeanIn, not the plates' 12 ticks
                float stagLa = c.Stag != Never ? Mathf.Max(1f - Smooth(Ramp(c.Stag, StagFadeG)), 1f - Ramp(Ticks(e.Stag), StagOut)) : 1f;
                float la = recov || e.State == EState.Tell || e.State == EState.Charge ? 1f : c.Rise != Never ? 1f - Smooth(Ramp(c.Rise, LeanOutG))
                    : e.State == EState.Hunt && !e.Dropping ? Mathf.Min(1f, Mathf.Sqrt(2f * WalkWith(e, throwCdFull, 1, false))) * (c.HuntIn != Never ? Ramp(c.HuntIn, HuntWindow(e)) : 1f) * (1f - land) * (1f - spreadLa) * stagLa   // full lean from half the stride's share (a slow boss still knuckle-walks), in over the window
                    : fromStride != Never && !e.Dropping ? (1f - Smooth(Ramp(fromStride, c.Stag != Never ? StagFadeG : LeanIn))) * (1f - land) * stagLa : 0f;   // (a landing or a stagger had no lean to fade from)
                var k = new GaitCtx { G = g, Fs = fs, Off = off, Zw = zw, R0 = r0, Fo = fo, Pf = pf, LeanBase = lean, LeanAmp = la, Amp = amp, Walk = walk, Cycle = CycleTicks(e) };
                var t = TrunkAt(u, k, d);
                // the fist: planted (solved onto the floor, sliding back under the body exactly as far as the sim moves it), or swinging from where it left to where it lands
                float travel = walk * strideU * pf;
                FistRoot(lean * la, 0f, 0f, PopOutU, -lean * la, 0f, out var sh0);
                float zLand = sh0.z + 0.5f * travel, v = u - fo; v -= Mathf.Floor(v);
                // the whole rig comes down where the planted fist could not reach (only in the bound's flight); between plants the correction runs from the leaving value to the landing one
                Trunk te = TrunkAt(fo + pf, k, d), ts = TrunkAt(fo, k, d);
                // In a charge's Recover, and in Hunt's first stride after it, the fist is not striding: the reach terms hold their running values and fade with the stride's share (left to follow the dying stride they swung from
                // -0.019 to +0.023 in six ticks, and on a nearly straight leg 0.015 of drop is 13 degrees of knee: the foot kick at the lift-off, 2026-11-16)
                var kx = k; float travelX = travel, zLandX = zLand, exFade = 1f;
                if (c.Rise != Never || c.HuntIn != Never) { kx.LeanAmp = 1f; kx.Walk = 1f; travelX = strideU * pf; FistRoot(lean, 0f, 0f, PopOutU, -lean, 0f, out var shX); zLandX = shX.z + 0.5f * travelX; exFade = Smooth(walk); }
                float exNow = exFade * Excess(u, kx, d, zLandX, travelX);
                te.Drop += exFade * Excess(fo + pf, kx, d, zLandX, travelX); ts.Drop += exFade * Excess(fo, kx, d, zLandX, travelX); t.Drop += exNow;
                // the legs carry the same drop: each planted knee bends for it, each swing starts and ends where its stance did
                float ur = u - off; ur -= Mathf.Floor(ur);
                Leg(u, u, 0f, fs, off, zw, amp, g, r0, d, out float hipL, out float kneeL, out _, exNow, exFade * Excess(fs, kx, d, zLandX, travelX), exFade * Excess(0f, kx, d, zLandX, travelX));
                Leg(ur, u, off, fs, off, zw, amp, g, r0, d, out float hipR, out float kneeR, out _, exNow, exFade * Excess(fs + off, kx, d, zLandX, travelX), exFade * Excess(off, kx, d, zLandX, travelX));
                p.HipL = hipL; p.KneeL = kneeL; p.HipR = hipR; p.KneeR = kneeR;
                drop = t.Drop; p.Lean = t.Lean; p.Roll = t.Roll; p.BodyLiftM = t.LiftU * d.MetresPerUnit; gaitPop = t.Pop;
                float sx, el;
                if (v < pf) SolveFist(t.Lean, t.Roll, t.LiftU, PopOutU * Smooth(t.Pop), d.Lo + t.Drop, FistZ(v, zLand, travel, pf), out sx, out el);
                else
                {
                    SolveFist(te.Lean, te.Roll, te.LiftU, PopOutU * Smooth(te.Pop), d.Lo + te.Drop, zLand - travel, out float sxE, out float elE);
                    SolveFist(ts.Lean, ts.Roll, ts.LiftU, PopOutU * Smooth(ts.Pop), d.Lo + ts.Drop, zLand, out float sxS, out float elS);
                    float r = (v - pf) / (1f - pf);
                    sx = r < 0.3f ? sxE + SwingDipG * amp * Mathf.Sin(Mathf.PI * r / 0.3f) : Mathf.Lerp(sxE, sxS, Smooth((r - 0.3f) / 0.55f));   // a short pull back, then the reach
                    el = Mathf.Lerp(elE, elS, Smooth(r)) + SwingElbowG * amp * Mathf.Sin(Mathf.PI * r);
                }
                float armW = Smooth(Mathf.Clamp01(la));   // a boss barely leaning stands with the arm hanging (the floor is out of reach); eased over the whole ramp so the arms never swing in fast
                // the tell does not plant: the arm hangs plumb under the lean (the tell's draw pulls it back from there), and the solved arm comes back over 12 ticks of the charge
                float ik = c.Tell != Never ? 0f : c.Charge != Never ? Smooth(Ramp(c.Charge, TellArmOut)) : 1f;
                p.Shoulder = new Vector3(Mathf.Lerp(-t.Lean, sx, ik) * armW, 0f, abductCtx); p.Elbow = new Vector3(el * ik * armW, 0f, 0f);   // abducted while running and standing alike (no pop at a mode change)
                p.SmallArm = Vector3.Lerp(SmallTuckW, SmallTuckG, g) * armW + new Vector3(SmallSway * Mathf.Sin(2f * Mathf.PI * u) * amp, 0f, 0f);
                p.Sink = 0f;
                p.Plant = walk > 0.05f && v < pf && wu > 0.5f && armW > 0.99f && ik > 0.99f;
                p.FootOff = off; p.FistAt = fo; p.FistShare = pf; p.Run = la; p.LegRoll = LegRollG * g * amp;
                leanShown = t.Lean;
            }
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
                float bu = recov ? 1f - wu : 1f, bl = recov ? 1f - wl : 1f;
                if (Gorilla && e.State == EState.Hurl) { bu = Smooth(Ramp(c.Throw, HurlRise)); bl = bu; }   // GDD-D147: it rises off the knuckles into the hold over HurlRise ticks, as the grab does
                if (Gorilla && c.Grab != Never) { bu = Smooth(Ramp(c.Grab, LeanIn)); bl = bu; }   // the gorilla grab rises off the knuckles over the mode change, not in a tick   // the beat's share of the upper body and of the legs (1 except as a Recover hands over to Hunt)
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
                p.Shoulder += Gorilla ? new Vector3(-BlockFlexG * spread, -BlockYawG * spread - CoverYawG * cover, CoverRoll * cover) : new Vector3(-BlockFlex * spread, -BlockYaw * spread - CoverYaw * cover, CoverRoll * cover);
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
            float tellArm = Gorilla && c.Charge != Never ? 1f - Smooth(Ramp(c.Charge, TellArmOut)) : tell;   // the gorilla draw hands over to the solved arm as it comes back
            if (tell > 0f)
            {
                // the gorilla stance already leans 50: the tell takes it to the charge's 60, which the charge's gait then holds
                p.Lean += (Gorilla ? (c.Tell != Never ? LeanCG - LeanWG : 0f) : TellLean) * tell;
                p.KneeL += TellKnee * tell; p.KneeR += TellKnee * tell; p.HipL += TellHip * tell; p.HipR += TellHip * tell;
                drop = Mathf.Max(drop, Lift(TellHip * tell, TellKnee * tell, d));
            }
            if (tellArm > 0f) { p.Shoulder.x += (Gorilla ? TellDrawG : TellDraw) * tellArm; p.Elbow.x += TellElbow * tellArm; p.SmallArm.x -= TellSmall * tellArm; }
            p.Tell = tell;
            // the charge's extras ease in with it and out over StrideOut of its Recover; the Recover's lean then comes up from the charge's
            // (the gorilla gait has the charge's lean in its own base, 60, and solves the arm onto the floor: no overlay, and its Recover eases the lean out itself)
            float chargeW = Gorilla ? 0f : c.Charge != Never ? Smooth(Ramp(c.Charge, ChargeIn)) : c.Rise != Never ? 1f - Smooth(Ramp(c.Rise, StrideOut)) : 0f;
            if (chargeW > 0f) { p.Lean += ChargeLean * chargeW; p.Shoulder.x += 20f * chargeW; p.Elbow.x += 10f * chargeW; p.SmallArm.x -= 15f * chargeW; }
            if (c.Rise != Never && !Gorilla) p.Lean += (lean + ChargeLean) * (1f - Smooth(Ramp(c.Rise, RecoverRise))) - (leanShown + ChargeLean * chargeW);
            if (c.Roar != Never)
            {
                float w = Mathf.Min(Ramp(c.Roar, RoarIn), Ramp(Ticks(e.T), RoarIn));
                p.Lean -= RoarLean * w; p.Shoulder += new Vector3(-RoarFlex, 0f, RoarOut) * w; p.SmallArm += new Vector3(-RoarFlex, 0f, -RoarOut) * w; p.Elbow.x += 30f * w;
            }
            // ---- the stagger: snapped back in 6 ticks, eased out over the sim's last 20 ticks of Stag
            if (c.Stag != Never)
            {
                // gorilla: the rock back eases in over StagSnapG ticks (a stagger during a stance fade moves the lean 50 to -25: at 6 ticks that was 10 degrees a tick)
                float w = Mathf.Min(Gorilla ? Smooth(Ramp(c.Stag, StagSnapG)) : Ramp(c.Stag, StagSnap), Ramp(Ticks(e.Stag), StagOut));
                p.Lean -= StagLean * w; p.Shoulder.x += 15f * w; p.SmallArm.x += 15f * w;
            }
            // ---- GDD-D147 (7), the shoulder drop: roll onto the super shoulder, crouch, tuck the arm, lunge into the bash's last ticks
            if (Raid.ShoulderTelling(e) && !e.Dropping)
            {
                float w = Smooth(Ramp(Ticks(HlRoster.ShoulderTell - e.ShoulderT), ShoulderIn)), left = e.ShoulderT * Hz;
                float lunge = left < ShoulderThrust ? 1f - left / ShoulderThrust : 0f;
                p.Roll -= ShoulderRoll * w; p.Lean += ShoulderLean * w + ShoulderLunge * lunge;
                p.KneeL += ShoulderKnee * w; p.KneeR += ShoulderKnee * w; p.HipL += ShoulderHip * w; p.HipR += ShoulderHip * w;
                p.Shoulder.x += ShoulderTuck * w; p.SmallArm.x -= 10f * w;
                drop = Mathf.Max(drop, Lift(ShoulderHip * w, ShoulderKnee * w, d));
                p.Bash = w;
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
            if (walk > 0.05f && wu > 0.01f && Gorilla) pop = Mathf.Max(pop, wu * gaitPop);
            else if (walk > 0.05f && wu > 0.01f)
            {
                float cyc = CycleTicks(e), x = u - PopLead, win = (1f - PopLead + plantShare) * cyc;
                x = (x - Mathf.Floor(x)) * cyc;
                pop = Mathf.Max(pop, wu * (x < PopUp ? x / PopUp : x < win ? 1f : Mathf.Clamp01(1f - (x - win) / PopDown)));
            }
            p.Pop = Smooth(pop);
            // ---- the core window (GDD-D105 hook CoreOpen): vents slide apart, the lens pulses at 2 Hz from the sim's Weak timer
            p.Core = e.CoreOpen ? Smooth(Mathf.Min(Ramp(c.Open, CoreSlide), Ramp(Ticks(e.Weak), CoreSlide))) : 0f;
            p.CorePulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * CorePulseHz * e.Weak);
            if (Gorilla)
            {
                // ---- the core window's rear-up (kr0's call, round 2 plan): at lean 50 the chest faces the floor, so while CoreOpen the body comes up to RearLean or less and both arms
                // swing out from the bared chest; never over the slam's impact hold or a block's plates (it comes in as they go)
                // ticks the window has been open: a slam's from its impact (Recover or the Hunt after it: Weak counts down from BossWeakTime), a dropped block's from the drop
                int openFor = c.SlamRecover ? c.Impact : c.Drop != Never ? c.Drop : e.Weak > HlRoster.CoreTime + 0.5f / Hz ? Ticks(HlRoster.BossWeakTime - e.Weak) : RearIn;
                float rear = (e.CoreOpen ? Smooth(Mathf.Min(Ramp(openFor, RearIn), Ramp(Ticks(e.Weak), RearIn))) : 0f) * (1f - impact) * (c.Drop != Never ? Smooth(Ramp(c.Drop, LeanIn)) : 1f - spread);   // over RearIn ticks (the arms swing a long way); after a block drop, in as slowly as the stance
                if (rear > 0f)
                {
                    p.Lean = Mathf.Lerp(p.Lean, Mathf.Min(p.Lean, RearLean), rear);
                    p.Shoulder = Vector3.Lerp(p.Shoulder, new Vector3(-RearFlex, 0f, RearOut), rear); p.Elbow = Vector3.Lerp(p.Elbow, new Vector3(RearElbow, 0f, 0f), rear);
                    p.SmallArm = Vector3.Lerp(p.SmallArm, new Vector3(-RearFlex, 0f, -RearOut), rear);
                    p.Plant = p.Plant && rear < 0.5f;
                }
                p.Rear = rear; p.Run *= 1f - rear;
                // the shield deploy (kr0's mark: "make the animation for the shield coming out cooler"): the block's clocks drive ShieldPlate's three beats (slide, swing, snap)
                var sbt = ShieldBeatsNow;
                p.ForearmRoll = ShieldRoll * (c.BlockTell != Never ? Smooth(Ramp(c.BlockTell - sbt.Slide, sbt.Swing + sbt.Stagger)) : c.Guard != Never ? 1f : c.Drop != Never ? 1f - Smooth(Ramp(c.Drop, BlockOff)) : 0f);
                p.ShieldTick = c.BlockTell != Never ? c.BlockTell : c.Guard != Never || c.Drop != Never ? ShieldHeld : Never;
                p.ShieldDrop = c.Drop != Never ? c.Drop : Never;
                if (c.BlockTell != Never) { int sn = c.BlockTell - sbt.SnapAt; p.Snap = sn >= 0 && sn < sbt.SnapLen ? Mathf.Sin(Mathf.PI * sn / sbt.SnapLen) * ShieldSnapOver : 0f; }
                ShieldPlate(0, 3, p, out _, out p.Plate0); ShieldPlate(1, 3, p, out _, out p.Plate1); ShieldPlate(2, 3, p, out _, out p.Plate2);
                // the rig's ranges as hard limits (an overlay such as the tell's crouch on a running stride would pass them)
                p.Elbow.x = Mathf.Clamp(p.Elbow.x, ElbowMin + 0.1f, ElbowMax - 0.1f); p.KneeL = Mathf.Clamp(p.KneeL, 0f, 44.9f); p.KneeR = Mathf.Clamp(p.KneeR, 0f, 44.9f); p.HipL = Mathf.Clamp(p.HipL, -15f, 49.9f); p.HipR = Mathf.Clamp(p.HipR, -15f, 49.9f);
                bool hump = JuggernautBody.Hump;
                p.Head = -Mathf.Clamp((hump ? HeadCounter : HeadCounterM2) * p.Lean, -(hump ? HeadMax : HeadMaxM2), hump ? HeadMax : HeadMaxM2);   // the gaze kept level (M2's head; today's torso has it baked in)
            }
            return p;
        }
    }
}
