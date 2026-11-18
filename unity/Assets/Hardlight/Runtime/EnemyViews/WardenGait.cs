using UnityEngine;

namespace Hardlight.Runtime
{
    /// What the Warden's pose is a function of (plus the caller-held WardenFeet, if any). No sim reads, no engine clock.
    public struct WardenGaitInput
    {
        /// The gait's phase source, metres: the sim's distance walked (accumulated per tick in the snapshot, so every machine agrees) plus
        /// WardenGait.TurnRadius x |heading turned| (radians, also per tick). It only ever grows; the leg phase is Travel / Stride.
        public float Travel;
        /// The body's root in the world: position (ground under the hull centre) and heading (radians, Unity yaw, 0 faces +Z). Needed only
        /// with a WardenFeet state, to hold planted feet in the world.
        public Vector3 Position; public float Heading;
        /// Body-frame velocity in m/s: x right, y forward (a crab can walk sideways); the sim's.
        public Vector2 Velocity;
        /// Turn rate, radians per second, + turns right (Unity yaw); the sim's.
        public float TurnRate;
        /// A free clock (seconds) for the idle sway and breathing only.
        public float Time;
        /// Pose weights, 0..1: the claws open (the tell), the claws snap shut and sweep (the hit), the rear-up for the stomp, the collapse (belly down, legs splayed).
        public float ClawOpen, ClawStrike, Stomp, Collapse;
        /// Per leg (front_r, rear_r, front_l, rear_l; WardenRigData.LegUpper order), 0..1: the leg is broken (it drags, the gait skips it, the hull lists toward it).
        public Vector4 Broken;
        /// Per leg, the floor's height under that foot in the root frame (metres; the caller samples the voxel floor at last frame's WardenPose.Target).
        public Vector4 Ground;
    }

    /// The feet's memory, held by the caller (one per Warden, never shared): where each planted foot was put down in the world, so it stays
    /// there however the body's velocity changes (stop, start, turn, crab). Reset it when the Warden is placed or teleported.
    public sealed class WardenFeet
    {
        public readonly Vector3[] Plant = new Vector3[WardenRigData.LegCount];   // world position of the planted foot (or the swing's lift-off)
        public readonly bool[] Down = new bool[WardenRigData.LegCount];
        public readonly float[] SwingFrom = new float[WardenRigData.LegCount];   // the swing progress the foot lifts from (0, or where a stop set it down)
        public readonly Vector3[] To = new Vector3[WardenRigData.LegCount];      // the swing's touch-down target (world) at the last swing frame, and its travel:
        public readonly float[] ToTravel = new float[WardenRigData.LegCount];    // a plant lands on it interpolated to the exact touch-down travel, so the frame rate does not move it
        public readonly bool[] HasTo = new bool[WardenRigData.LegCount];
        public bool Valid;
        public void Reset() { Valid = false; for (int l = 0; l < Down.Length; l++) { Down[l] = false; SwingFrom[l] = 0f; HasTo[l] = false; } }
    }

    /// A pose: the hull in the root's frame (ground at y 0, facing +Z), every part in the hull's frame, in metres.
    public sealed class WardenPose
    {
        public Vector3 HullPos; public Quaternion HullRot = Quaternion.identity;
        public readonly Vector3[] Pos = new Vector3[WardenRigData.PartCount];
        public readonly Quaternion[] Rot = new Quaternion[WardenRigData.PartCount];
        public readonly Vector3[] Target = new Vector3[WardenRigData.LegCount];   // where each foot was asked to go (root frame)
        public readonly Vector3[] Tip = new Vector3[WardenRigData.LegCount];      // where each foot tip is (root frame)
        public readonly bool[] Stance = new bool[WardenRigData.LegCount];         // the foot is down and holding (all four at a standstill; never a dragging broken leg)
        public readonly float[] LegT = new float[WardenRigData.LegCount];         // stance or swing progress, 0..1
        public float Cycle, Move;                                                // Move: 0 standing .. 1 walking

        /// A hull-frame point in the root frame.
        public Vector3 ToRoot(Vector3 hull) => HullPos + HullRot * hull;
    }

    // The Warden's crab gait and poses (plan W2). Evaluate(input) without a WardenFeet is a pure function of the input: the planted feet follow a
    // constant-twist drift, exact for a steady walk, turn or arc. With the caller's WardenFeet, a planted foot is held where it was put down,
    // so stops, starts and switches between walk, turn, crab and back-up do not slide it; the state changes only when a foot plants or lifts,
    // and a plant lands where the pure gait puts it, so two views at different frame rates agree to within a few centimetres.
    // Deterministic for the same input and state on one machine; float trig is not bit-exact across platforms (fine for a view: never copy into Sim/).
    // A four-beat walk (LF, RH, RF, LH; duty 0.75, so three feet are down), stride 6 m a cycle, lift 1.5 m; two-bone leg IK with the knee bent up
    // and out like the canon turnaround (ASSET-010); the hull bobs 0.3 m and leans toward the lifted leg; broken legs drag and list the hull 6
    // degrees; the claws sway, open, snap; the stomp rears the front up; the collapse drops the hull to its belly with the legs splayed.
    public static class WardenGait
    {
        // Lab tunables: read every evaluation, so write them only from the lab or a test (a write changes every Warden's pose).
        public static float Stride = 6f, Duty = 0.75f, Lift = 1.5f, Bob = 0.3f, RollDeg = 2.5f, PitchDeg = 1.5f;
        /// The arc radius that turns a heading change into travel (about the feet's distance from the centre, so a turn steps the feet about a stride).
        public static float TurnRadius = 14f;
        /// Below this rate (m/s, |v| + TurnRadius |turn rate|) the stride and lift fade out of the swinging legs; planted feet are not moved by it.
        public static float MoveFull = 0.4f;
        /// Below this Move every foot counts as down (a swing in progress is set down where it is and resumes from there).
        public const float StandMove = 0.02f;
        /// The rest feet sit this much further out than the rig's A-pose (metres, sideways), so a stride has reach to spare.
        public static float StanceOut = 0.0f;
        // swing order: LF, RH, RF, LH (the Warden's own sides; its left is the rig's "_r", Unity -X). Legs: front_r, rear_r, front_l, rear_l.
        static readonly float[] SwingStart = { 0f, 0.75f, 0.5f, 0.25f };
        // poses (degrees, metres)
        public static float ClawSwayDeg = 3f, ClawTellRaise = 35f, ClawTellSpread = 12f, PincerOpenDeg = 28f, PincerShutDeg = 7f, ClawStrikeReach = 25f, ClawStrikeSweep = 28f;
        /// The claw arm never swings forward and up past this (degrees): further and the palm and pincers go into the hull's front.
        public const float ClawRaiseMax = 75f;
        public static float StompPitch = 16f, StompRise = 1.5f, StompFootLift = 4f, StompFootReach = 1.5f, StompClawRaise = 30f;
        public static float CollapseBaseY = 0.3f, CollapseSplay = 1.55f, CollapseClawRaise = 70f, BreatheM = 0.06f;
        /// A broken leg: its foot trails this far behind and out from home, the hull lists toward it and sinks.
        public static float BrokenListDeg = 6f, BrokenTrail = 2.5f, BrokenOut = 1f, BrokenSink = 0.6f;
        /// The upper leg's highest elevation above the hull's level (degrees): the rest is -5.7; above about 15 the strut cuts the hull (HardlightWardenViewTests).
        public static float KneeRiseDeg = 4f;

        /// The travel rate (m/s) for a body-frame velocity and a turn rate (the per-tick sum the sim keeps for WardenGaitInput.Travel).
        public static float TravelRate(Vector2 velocity, float turnRate) => velocity.magnitude + Mathf.Abs(turnRate) * TurnRadius;

        /// A world velocity in the frame of a body facing heading (degrees, Unity yaw): x right, y forward.
        public static Vector2 BodyVelocity(Vector3 world, float headingDeg)
        {
            var v = Quaternion.Euler(0f, -headingDeg, 0f) * world;
            return new Vector2(v.x, v.z);
        }

        /// Leg l is on the Warden's left (Unity -X): the rig's "_r" legs.
        public static float SideX(int l) => l < 2 ? -1f : 1f;
        public static float SideZ(int l) => (l & 1) == 0 ? 1f : -1f;

        static float Safe(float x) => float.IsNaN(x) || float.IsInfinity(x) ? 0f : x;
        static float W(float x) => Mathf.Clamp01(Safe(x));

        public static void RestPose(WardenRest r, WardenPose o) => Evaluate(default, r, null, o);

        public static WardenPose Evaluate(in WardenGaitInput g, WardenRest r = null) { var o = new WardenPose(); Evaluate(g, r ?? WardenRest.Standard, null, o); return o; }

        public static void Evaluate(in WardenGaitInput g, WardenRest r, WardenPose o) => Evaluate(g, r, null, o);

        public static void Evaluate(in WardenGaitInput g, WardenRest r, WardenFeet feet, WardenPose o)
        {
            if (r == null) r = WardenRest.Standard;
            float open = W(g.ClawOpen), strike = W(g.ClawStrike), stomp = W(g.Stomp), fall = W(g.Collapse);
            var vel = new Vector2(Safe(g.Velocity.x), Safe(g.Velocity.y)); float turn = Safe(g.TurnRate), time = Safe(g.Time);
            float rate = TravelRate(vel, turn);
            float move = ProcGait.Smooth(0f, MoveFull, rate) * (1f - fall);
            bool standing = move < StandMove;
            Vector2 u = rate > 1e-5f ? vel / rate * move : Vector2.zero;
            float k = rate > 1e-5f ? turn / rate * move : 0f;
            float travel = Safe(g.Travel), cycle = travel / Stride;
            o.Cycle = ProcGait.Frac(cycle); o.Move = move;
            float half = 0.5f * Duty * Stride;
            // the root in the world (for the planted feet)
            var pos = new Vector3(Safe(g.Position.x), Safe(g.Position.y), Safe(g.Position.z));
            var head = Quaternion.AngleAxis(Safe(g.Heading) * Mathf.Rad2Deg, Vector3.up); var unhead = Quaternion.Inverse(head);
            bool hold = feet != null && feet.Valid;

            // ---- feet (root frame) and the hull's bob, roll and pitch from the lifted leg
            float lift = 0f, roll = 0f, pitch = 0f, broke = 0f; Vector3 brokeAt = Vector3.zero;
            for (int l = 0; l < WardenRigData.LegCount; l++)
            {
                var leg = ProcGait.At(cycle, ProcGait.Offset(SwingStart[l], Duty), Duty);
                float ground = Safe(g.Ground[l]), b = W(g.Broken[l]);
                var home = new Vector3(r.Home[l].x + SideX(l) * StanceOut, ground, r.Home[l].z);
                Vector3 p; float h = 0f;
                if (leg.Stance)
                {
                    if (hold && feet.Down[l]) p = unhead * (feet.Plant[l] - pos);
                    else if (hold && feet.HasTo[l] && travel > feet.ToTravel[l])
                    {
                        // touch-down since the last frame: on the swing's target, interpolated to the travel where the stance began
                        var nowTo = pos + head * ProcGait.Drift(home, u, k, -half);
                        float w = Mathf.Clamp01((travel - leg.T * Duty * Stride - feet.ToTravel[l]) / (travel - feet.ToTravel[l]));
                        var world = Vector3.Lerp(feet.To[l], nowTo, w); world.y = pos.y + ground;
                        p = unhead * (world - pos);
                    }
                    else p = ProcGait.Drift(home, u, k, (leg.T - 0.5f) * 2f * half);
                    if (feet != null) { feet.Plant[l] = pos + head * p; feet.Down[l] = true; feet.SwingFrom[l] = 0f; feet.HasTo[l] = false; }
                }
                else if (hold && feet.Down[l] && standing) p = unhead * (feet.Plant[l] - pos);   // set down mid-swing by a stop: it stays put
                else
                {
                    float from0 = 0f; Vector3 from;
                    if (hold) { from = unhead * (feet.Plant[l] - pos); from0 = feet.SwingFrom[l]; }
                    else from = ProcGait.Drift(home, u, k, half);
                    if (feet != null) feet.Down[l] = false;
                    float t = from0 < 1f ? Mathf.Clamp01((leg.T - from0) / (1f - from0)) : 1f;
                    var to = ProcGait.Drift(home, u, k, -half);
                    if (feet != null) { feet.To[l] = pos + head * to; feet.ToTravel[l] = travel; feet.HasTo[l] = true; }
                    h = ProcGait.Lift(t) * move * (1f - b);
                    p = Vector3.Lerp(from, to, ProcGait.SwingEase(t)) + Vector3.up * (Lift * h);
                    if (feet != null && standing)
                    {
                        // a stop sets the swinging foot down where it is: it resumes its swing from there
                        p.y = ground; h = 0f;
                        feet.Plant[l] = pos + head * p; feet.Down[l] = true; feet.SwingFrom[l] = leg.T;
                    }
                }
                lift += h; roll += -SideX(l) * RollDeg * h; pitch += SideZ(l) * PitchDeg * h;
                // a broken leg drags: trailing behind and out, on the floor
                if (b > 0f)
                {
                    p = Vector3.Lerp(p, new Vector3(home.x + SideX(l) * BrokenOut, ground, home.z - BrokenTrail), b);
                    if (b > broke) { broke = b; brokeAt = home; }
                }
                // stomp: the front feet rise and reach; collapse: every foot splays out on the ground
                if (SideZ(l) > 0f && stomp > 0f) p = Vector3.Lerp(p, home + new Vector3(0f, StompFootLift, StompFootReach), stomp);
                // the feet splay ahead of the drop (ease out), so the legs straighten outward instead of the knees and struts rising into the hull
                if (fall > 0f) p = Vector3.Lerp(p, new Vector3(home.x * CollapseSplay, ground, home.z * CollapseSplay), 1f - (1f - fall) * (1f - fall));
                o.Target[l] = p; o.Stance[l] = (leg.Stance || standing) && b < 0.5f; o.LegT[l] = leg.T;
            }
            if (feet != null) feet.Valid = true;

            // ---- the hull (root frame)
            float breathe = BreatheM * Mathf.Sin(time * 1.1f) * (1f - move);
            float y = r.HullY + Bob * (0.5f * move - lift) + breathe - BrokenSink * broke;
            var hullRot = Quaternion.Euler(pitch, 0f, roll);
            if (broke > 0f)
            {
                // list toward the broken leg's corner: tilt about the horizontal axis square to it
                var toward = new Vector3(brokeAt.x, 0f, brokeAt.z).normalized;
                var axis = Vector3.Cross(Vector3.up, toward);   // tilting by + about it lowers the toward side
                hullRot = Quaternion.AngleAxis(BrokenListDeg * broke * (1f - fall), axis) * hullRot;
            }
            var hullPos = new Vector3(0f, y, 0f);
            if (stomp > 0f)
            {
                // rear up about the rear hips' line: nose up StompPitch, and rise
                var pivot = new Vector3(0f, y + r.Pos[WardenRigData.UpperRR].y, r.Pos[WardenRigData.UpperRR].z);
                var q = Quaternion.AngleAxis(-StompPitch * stomp, Vector3.right);
                hullPos = pivot + q * (hullPos - pivot) + Vector3.up * (StompRise * stomp);
                hullRot = q * hullRot;
            }
            if (fall > 0f)
            {
                hullPos = Vector3.Lerp(hullPos, new Vector3(0f, CollapseBaseY, 0f), fall);
                hullRot = Quaternion.Slerp(hullRot, Quaternion.identity, fall);
            }
            o.HullPos = hullPos; o.HullRot = hullRot;
            o.Pos[0] = Vector3.zero; o.Rot[0] = Quaternion.identity;
            var toHull = Quaternion.Inverse(hullRot);

            // ---- legs: two-bone IK in the hull frame, hip -> knee -> tip
            for (int l = 0; l < WardenRigData.LegCount; l++)
            {
                int up = WardenRigData.LegUpper[l], lo = WardenRigData.LegLower[l];
                Vector3 a0 = r.Pos[up], b0 = r.Pos[lo], c0 = r.Tip[l];
                var target = toHull * (o.Target[l] - hullPos);
                float ul = (b0 - a0).magnitude;
                // the upper leg stays as near its rest direction as the foot allows (the knee bends up and out as in the canon turnaround and
                // the strut barely turns in its hip cup), and never rises more than KneeRiseDeg above level, or it cuts the hull's side skirt
                var outward = new Vector3(a0.x, 0f, a0.z).normalized;   // away from the hull's centre: a knee held down by the ceiling goes out, never in under the hull
                TwoBone.RotationsPrefer(a0, b0, c0, target, a0.y + ul * Mathf.Sin(KneeRiseDeg * Mathf.Deg2Rad), outward, out var dU, out var dL, out _, out _);
                o.Pos[up] = a0; o.Rot[up] = dU * r.Rot[up];
                o.Pos[lo] = a0 + dU * (b0 - a0); o.Rot[lo] = dL * r.Rot[lo];
                o.Tip[l] = o.ToRoot(o.Pos[lo] + o.Rot[lo] * r.TipLocal[l]);
            }

            // ---- claws: arm -> palm -> two pincers, rotated about each ball in the hull frame (deltas on the rest pose)
            for (int c = 0; c < 2; c++)
            {
                int arm = WardenRigData.ArmOf[c], palm = WardenRigData.PalmOf[c];
                float sx = Mathf.Sign(r.Pos[arm].x);   // Unity side
                // the idle sway is 0 at Time 0 on both sides, so the rest pose is the rig's
                float sway = ClawSwayDeg * (Mathf.Sin(time * 0.7f + c * 1.3f) - Mathf.Sin(c * 1.3f)) * (1f - fall);
                float sway2 = ClawSwayDeg * 0.6f * (Mathf.Sin(time * 0.53f + c * 2.1f) - Mathf.Sin(c * 2.1f)) * (1f - fall);
                float tell = open * (1f - strike);
                // forward and up is a negative turn about +X for a hanging arm; inward is toward the centre line
                float raise = Mathf.Min(ClawRaiseMax, sway + ClawTellRaise * tell + ClawStrikeReach * strike + StompClawRaise * stomp + CollapseClawRaise * fall);
                float yaw = sway2 + sx * ClawTellSpread * tell - sx * ClawStrikeSweep * strike;
                var dArm = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-raise, Vector3.right);
                var dPalm = dArm * Quaternion.AngleAxis(-15f * tell + 10f * strike, Vector3.right);
                o.Pos[arm] = r.Pos[arm]; o.Rot[arm] = dArm * r.Rot[arm];
                o.Pos[palm] = r.Pos[arm] + dArm * (r.Pos[palm] - r.Pos[arm]); o.Rot[palm] = dPalm * r.Rot[palm];
                float pin = PincerOpenDeg * tell - PincerShutDeg * strike + 2f * (Mathf.Sin(time * 1.7f + c) - Mathf.Sin(c)) * (1f - tell) * (1f - fall);
                int pa = WardenRigData.PincersOf[c, 0], pb = WardenRigData.PincersOf[c, 1];
                var mid = 0.5f * (r.Pos[pa] + r.Pos[pb]);
                for (int s = 0; s < 2; s++)
                {
                    int pi = WardenRigData.PincersOf[c, s];
                    var d = r.PincerTip[pi] - r.Pos[pi];
                    var away = r.Pos[pi] - mid; away -= d * (Vector3.Dot(away, d) / Mathf.Max(d.sqrMagnitude, 1e-9f));
                    var axis = Vector3.Cross(d, away);
                    var dPin = dPalm * (axis.sqrMagnitude > 1e-12f ? Quaternion.AngleAxis(pin, axis.normalized) : Quaternion.identity);
                    o.Pos[pi] = o.Pos[palm] + dPalm * (r.Pos[pi] - r.Pos[palm]);
                    o.Rot[pi] = dPin * r.Rot[pi];
                }
            }
        }
    }
}
