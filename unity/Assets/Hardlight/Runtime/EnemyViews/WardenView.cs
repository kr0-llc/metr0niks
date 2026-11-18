using Hardlight.Sim;
using UnityEngine;
using PInk = Hardlight.InkKit.Ink;
using Pal = Hardlight.Runtime.Feel.HlPalette;

namespace Hardlight.Runtime
{
    // The Warden's body in a raid (GDD-D133, plan W1 hookup): the canon rig (WardenRig, ASSET-068) posed by WardenGait from the sim's snapshot
    // every frame: position and heading (the EnemyView root), body-frame velocity and turn rate, Travel = the distance walked + WardenGait.TurnRadius
    // x the heading turned (WardenState.Walked, Turned), the pose weights (claw tell and strike, stomp, collapse) and the broken legs. A caller-held
    // WardenFeet keeps planted feet still through stops and turns. Its riders are ordinary Sniper enemies whose SniperView the sim seats at the rig's
    // rider sockets (HlWarden.Seat*); its legs and platforms are EnemyKind.Part enemies with no body of their own (EnemyViewRoster).
    // Without the part meshes (HlMeshRefs not rebuilt) a primitive stand-in shows: a red hull box on four struts, unposed.
    // Read from the sim's Enemy; changes no rule. The juice (rings, recoil, hatch, eye glow, the boss bar) is W3's.
    public sealed class WardenView : MonoBehaviour
    {
        EnemyView host; WardenRig rig; WardenPose pose; readonly WardenFeet feet = new WardenFeet();
        Transform stand;   // the primitive stand-in's root (null with the rig)
        public WardenRig Rig => rig;
        public WardenPose Pose => pose;
        /// <summary>The rider sockets in the world (null without the rig): the juicer's seat for a rider's view, if the sim's seat ever drifts from it.</summary>
        public Transform RiderLeft => rig?.RiderR;
        public Transform RiderRight => rig?.RiderL;

        public static WardenView Attach(EnemyView host, Enemy e)
        {
            var v = host.gameObject.AddComponent<WardenView>(); v.host = host; v.Build(e);
            return v;
        }

        void Build(Enemy e)
        {
            if (WardenRig.Ready)
                rig = WardenRig.Build(transform, a => { var m = TripoKit.MakeMaterial(a, PInk.Orange, TripoKit.LookProfile.Boss); host.Track(m); return m; });
            if (rig != null) { pose = new WardenPose(); return; }
            // the stand-in: hull, stacks, four struts from the hips to the rest feet
            stand = PInk.Pivot(transform, "warden stand-in", Vector3.zero);
            var red = host.RM(Pal.GovRed); var dark = host.RM(Pal.GovDark);
            PInk.Box(stand, new Vector3(0f, HlWarden.BellyY + 2.5f, 0f), new Vector3(2f * HlWarden.HullHalfW, 5f, 2f * HlWarden.HullHalfD), red);
            for (int i = 0; i < 4; i++) PInk.Cyl(stand, new Vector3(-6f + i * 4f, HlWarden.BellyY + 5f + 4f, -3f), 1.6f, 8f, dark);
            for (int l = 0; l < 4; l++)
            {
                var foot = new Vector3(Raid.LegSideX(l) * HlWarden.FootX, 0f, Raid.LegSideZ(l) * HlWarden.FootZ);   // the sim's body x is Unity's local x
                var hip = new Vector3(foot.x * 0.6f, HlWarden.BellyY + 1f, foot.z * 0.6f);
                var mid = (foot + hip) * 0.5f; var d = hip - foot;
                PInk.Cyl(stand, mid, 1.4f, d.magnitude, dark, Quaternion.FromToRotation(Vector3.up, d.normalized).eulerAngles);
            }
        }

        void LateUpdate() => Animate(Time.time);

        /// <summary>One frame of the pose from the sim's Enemy (LateUpdate; tests call it).</summary>
        public void Animate(float now)
        {
            var e = host != null ? host.Last : null;
            if (e == null || e.W == null || rig == null) return;
            WardenGait.Evaluate(Input(e, transform.position, transform.eulerAngles.y * Mathf.Deg2Rad, now), rig.Rest, feet, pose);
            rig.Apply(pose);
        }

        /// <summary>The gait's input from a sim snapshot: pure of the Enemy and its WardenState (no engine clock but `now`, the idle sway's).</summary>
        public static WardenGaitInput Input(Enemy e, Vector3 position, float heading, float now)
        {
            var s = e.W;
            var vel = WardenGait.BodyVelocity(new Vector3(e.Vx, 0f, e.Vz), heading * Mathf.Rad2Deg);
            var broken = new Vector4(s.LegBroken(0) ? 1f : 0f, s.LegBroken(1) ? 1f : 0f, s.LegBroken(2) ? 1f : 0f, s.LegBroken(3) ? 1f : 0f);
            return new WardenGaitInput
            {
                Travel = s.Walked + WardenGait.TurnRadius * s.Turned,
                Position = position, Heading = heading,
                Velocity = vel, TurnRate = s.TurnRate, Time = now,
                ClawOpen = s.ClawOpen, ClawStrike = s.ClawStrike, Stomp = s.Stomp, Collapse = s.Collapse,
                Broken = broken, Ground = Vector4.zero,   // the Uplink yard is flat; per-foot floor sampling is W3's if a yard ever is not
            };
        }
    }
}
