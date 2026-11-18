using UnityEngine;

namespace Hardlight.Runtime
{
    /// What the Warden's pose is a function of. Nothing else is read: no sim, no engine clock, no history.
    public struct WardenGaitInput
    {
        /// Travel so far (metres): the distance walked plus the turn's arc at TurnRadius. The caller integrates WardenGait.TravelRate.
        public float Travel;
        /// Body-frame velocity in m/s: x right, y forward (a crab can walk sideways). Pass a smoothed velocity: a jump from walk to 0 resets the feet.
        public Vector2 Velocity;
        /// Turn rate, radians per second, + turns right (Unity yaw).
        public float TurnRate;
        /// A free clock (seconds) for the idle sway and breathing only.
        public float Time;
        /// Pose weights, 0..1: the claws open (the tell), the claws snap shut and sweep (the hit), the rear-up for the stomp, the collapse (belly down, legs splayed).
        public float ClawOpen, ClawStrike, Stomp, Collapse;
    }

    /// A pose: the hull in the root's frame (ground at y 0, facing +Z), every part in the hull's frame, in metres.
    public sealed class WardenPose
    {
        public Vector3 HullPos; public Quaternion HullRot = Quaternion.identity;
        public readonly Vector3[] Pos = new Vector3[WardenRigData.PartCount];
        public readonly Quaternion[] Rot = new Quaternion[WardenRigData.PartCount];
        public readonly Vector3[] Target = new Vector3[WardenRigData.LegCount];   // where each foot was asked to go (root frame)
        public readonly Vector3[] Tip = new Vector3[WardenRigData.LegCount];      // where each foot tip is (root frame)
        public readonly bool[] Stance = new bool[WardenRigData.LegCount];
        public readonly float[] LegT = new float[WardenRigData.LegCount];         // stance or swing progress, 0..1
        public float Cycle;

        /// A hull-frame point in the root frame.
        public Vector3 ToRoot(Vector3 hull) => HullPos + HullRot * hull;
    }

    // The Warden's crab gait and poses (plan W2), all pure: WardenGait.Evaluate(input) gives the same pose for the same input on any machine,
    // at any frame rate. A four-beat walk (LF, RH, RF, LH; duty 0.75, so three feet are down), stride 6 m a cycle, lift 1.5 m, phase from the
    // travel the caller passes; a planted foot stays fixed in the world for a steady walk, turn or arc (ProcGait.Drift); two-bone leg IK with the
    // knee bent up and out like the canon turnaround (ASSET-010); the hull bobs 0.3 m and leans toward the lifted leg; the claws sway, open, snap;
    // the stomp rears the front up; the collapse drops the hull to its belly with the legs splayed. Each is a weight in the input.
    public static class WardenGait
    {
        public static float Stride = 6f, Duty = 0.75f, Lift = 1.5f, Bob = 0.3f, RollDeg = 2.5f, PitchDeg = 1.5f;
        /// The arc radius that turns a turn rate into travel (about the feet's distance from the centre, so a turn steps the feet about a stride).
        public static float TurnRadius = 14f;
        /// Below this travel rate (m/s) the stride and lift fade out, so a stopped Warden stands on all four feet.
        public static float MoveFull = 0.4f;
        /// The rest feet sit this much further out than the rig's A-pose (metres, sideways), so a stride has reach to spare.
        public static float StanceOut = 0.0f;
        // swing order: LF, RH, RF, LH (the Warden's own sides; its left is the rig's "_r", Unity -X). Legs: front_r, rear_r, front_l, rear_l.
        static readonly float[] SwingStart = { 0f, 0.75f, 0.5f, 0.25f };
        // poses (degrees, metres)
        public static float ClawSwayDeg = 3f, ClawTellRaise = 35f, ClawTellSpread = 12f, PincerOpenDeg = 28f, PincerShutDeg = 7f, ClawStrikeReach = 25f, ClawStrikeSweep = 28f;
        public static float StompPitch = 16f, StompRise = 1.5f, StompFootLift = 4f, StompFootReach = 1.5f, StompClawRaise = 30f;
        public static float CollapseBaseY = 0.3f, CollapseSplay = 1.25f, CollapseClawRaise = 70f, BreatheM = 0.06f;
        /// The knee's pole: rest knee + this much up (metres per metre of upper leg) and out.
        public static float PoleUp = 0.6f, PoleOut = 0.3f;

        /// The travel rate (m/s) for a body-frame velocity and a turn rate: integrate it for WardenGaitInput.Travel.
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

        public static void RestPose(WardenRest r, WardenPose o) => Evaluate(default, r, o);

        public static WardenPose Evaluate(in WardenGaitInput g, WardenRest r = null) { var o = new WardenPose(); Evaluate(g, r ?? WardenRest.Standard, o); return o; }

        public static void Evaluate(in WardenGaitInput g, WardenRest r, WardenPose o)
        {
            if (r == null) r = WardenRest.Standard;
            float open = Mathf.Clamp01(g.ClawOpen), strike = Mathf.Clamp01(g.ClawStrike), stomp = Mathf.Clamp01(g.Stomp), fall = Mathf.Clamp01(g.Collapse);
            float rate = TravelRate(g.Velocity, g.TurnRate);
            float move = ProcGait.Smooth(0f, MoveFull, rate) * (1f - fall);
            Vector2 u = rate > 1e-5f ? g.Velocity / rate * move : Vector2.zero;
            float k = rate > 1e-5f ? g.TurnRate / rate * move : 0f;
            float cycle = (float.IsNaN(g.Travel) || float.IsInfinity(g.Travel)) ? 0f : g.Travel / Stride;
            o.Cycle = ProcGait.Frac(cycle);
            float half = 0.5f * Duty * Stride;

            // ---- feet (root frame) and the hull's bob, roll and pitch from the lifted leg
            float lift = 0f, roll = 0f, pitch = 0f;
            for (int l = 0; l < WardenRigData.LegCount; l++)
            {
                var leg = ProcGait.At(cycle, ProcGait.Offset(SwingStart[l], Duty), Duty);
                var home = r.Home[l] + new Vector3(SideX(l) * StanceOut, 0f, 0f);
                Vector3 p;
                if (leg.Stance) p = ProcGait.Drift(home, u, k, (leg.T - 0.5f) * 2f * half);
                else
                {
                    var from = ProcGait.Drift(home, u, k, half);
                    var to = ProcGait.Drift(home, u, k, -half);
                    float h = ProcGait.Lift(leg.T) * move;
                    p = Vector3.Lerp(from, to, ProcGait.SwingEase(leg.T)) + Vector3.up * (Lift * h);
                    lift += h; roll += -SideX(l) * RollDeg * h; pitch += SideZ(l) * PitchDeg * h;
                }
                // stomp: the front feet rise and reach; collapse: every foot splays out on the ground
                if (SideZ(l) > 0f && stomp > 0f) p = Vector3.Lerp(p, home + new Vector3(0f, StompFootLift, StompFootReach), stomp);
                if (fall > 0f) p = Vector3.Lerp(p, new Vector3(home.x * CollapseSplay, 0f, home.z * CollapseSplay), fall);
                o.Target[l] = p; o.Stance[l] = leg.Stance; o.LegT[l] = leg.T;
            }

            // ---- the hull (root frame)
            float breathe = BreatheM * Mathf.Sin(g.Time * 1.1f) * (1f - move);
            float y = r.HullY + Bob * (0.5f * move - lift) + breathe;
            var hullRot = Quaternion.Euler(pitch, 0f, roll);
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
                var outward = new Vector3(b0.x - a0.x, 0f, b0.z - a0.z).normalized;
                var pole = b0 + Vector3.up * (PoleUp * ul) + outward * (PoleOut * ul);
                TwoBone.Rotations(a0, b0, c0, target, pole, out var dU, out var dL, out _, out _);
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
                float sway = ClawSwayDeg * (Mathf.Sin(g.Time * 0.7f + c * 1.3f) - Mathf.Sin(c * 1.3f)) * (1f - fall);
                float sway2 = ClawSwayDeg * 0.6f * (Mathf.Sin(g.Time * 0.53f + c * 2.1f) - Mathf.Sin(c * 2.1f)) * (1f - fall);
                float tell = open * (1f - strike);
                // forward and up is a negative turn about +X for a hanging arm; inward is toward the centre line
                float raise = sway + ClawTellRaise * tell + ClawStrikeReach * strike + StompClawRaise * stomp + CollapseClawRaise * fall;
                float yaw = sway2 + sx * ClawTellSpread * tell - sx * ClawStrikeSweep * strike;
                var dArm = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.AngleAxis(-raise, Vector3.right);
                var dPalm = dArm * Quaternion.AngleAxis(-15f * tell + 10f * strike, Vector3.right);
                o.Pos[arm] = r.Pos[arm]; o.Rot[arm] = dArm * r.Rot[arm];
                o.Pos[palm] = r.Pos[arm] + dArm * (r.Pos[palm] - r.Pos[arm]); o.Rot[palm] = dPalm * r.Rot[palm];
                float pin = PincerOpenDeg * tell - PincerShutDeg * strike + 2f * (Mathf.Sin(g.Time * 1.7f + c) - Mathf.Sin(c)) * (1f - tell) * (1f - fall);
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
