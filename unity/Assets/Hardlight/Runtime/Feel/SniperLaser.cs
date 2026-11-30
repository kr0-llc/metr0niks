using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // The rooftop sniper's body laser (GDD-D118, kr0 2026-11-16: "the sniper should target the body like in risk of rain instead of the ground"). The sim aims at the
    // target mech's chest (Enemy.Ax/Ay/Az = mech Y + ChestY, tracked until HlRoster.SniperLockAt, then fixed); the view draws a beam from the muzzle to that point with
    // a dot where it lands. Tracking: a thin flickering beam and a small dot that follows. Locked (Wind <= SniperLockAt): a thicker steady beam and a bigger solid dot,
    // with the rising lock tone (the SniperLock cue). The floor ring is gone. A wall in the way ends the beam at the wall, as it ends the shot (RaidSniper.fireSniper).
    // Government red, never crew pink. Pure numbers here; SniperView draws.
    public static class SniperLaser
    {
        public const float TrackDot = 0.35f, LockedDot = 1.0f;      // metres across, before the distance scale
        public const float LockedWidth = 0.85f;                      // the locked beam: clearly wider than the widest tracking beam (SniperView.ThickWidth 0.5)
        public const float Clearance = 0.5f;                         // the sim's own margin: a wall within 0.5 m of the aim point does not block it

        public static bool Locked(float wind) => wind > 0f && wind <= HlRoster.SniperLockAt;

        /// The beam's width: the telegraph that thickens through the wind-up (SniperView.BeamWidth), then at the lock a step to LockedWidth, steady (no flicker).
        public static float Width(float wind, bool flicker) => Locked(wind) ? LockedWidth : SniperView.BeamWidth(wind, flicker);

        /// The dot's size: small and growing a little while it tracks, big and steady once locked.
        public static float DotSize(float wind) => Locked(wind) ? LockedDot : Mathf.Lerp(TrackDot, TrackDot * 1.6f, SniperView.Progress(wind));

        /// The dot flickers while tracking (it is a moving aim) and holds still once locked.
        public static bool DotOn(float wind, float time) => Locked(wind) || Mathf.Sin(time * 36f) > -0.4f;

        // ---- P2 (DP-4): the paint off screen. A sniper painting the local mech from outside the frame gets an edge arrow toward it (PodWatch.EdgeArrow)
        // and its laser drawn on the HUD from that edge to the mech, so the pilot sees the side the shot comes from for the whole 1.5 s wind-up.
        public const float PaintR = 4f;                              // the aim point this close to the local mech's chest: it is painting me
        public const float EdgeTrackW = 4f, EdgeLockW = 9f;          // the HUD beam's width in canvas px, tracking and locked
        public const float EdgeMargin = 70f;                         // the arrow's inset from the screen edge at 1080 p

        /// The sniper paints this chest now: winding up (SniperView.Winding) with its aim point on it.
        public static bool Paints(Enemy e, Vector3 chest)
        {
            if (e == null || !e.Alive || e.Kind != EnemyKind.Sniper || !SniperView.Winding(e)) return false;
            float dx = e.Ax - chest.x, dy = e.Ay - chest.y, dz = e.Az - chest.z;
            return dx * dx + dy * dy + dz * dz <= PaintR * PaintR;
        }

        /// Where the sniper's eye is in the world (the HUD projects it).
        public static Vector3 Eye(Enemy e) => new Vector3(e.X, e.Y + Mathf.Max(1f, e.H) * 0.9f, e.Z);

        /// The HUD beam's width: thicker once locked.
        public static float EdgeWidth(float wind) => Locked(wind) ? EdgeLockW : EdgeTrackW;

        /// Where the beam ends: the aim point (the chest) when the line is clear, else the first world hit. blocked says which.
        public static Vector3 EndPoint(Raid raid, Vector3 tip, Vector3 aim, out bool blocked)
        {
            blocked = false;
            if (raid == null) return aim;
            var d = aim - tip; float len = d.magnitude;
            if (len < 1e-3f) return aim;
            d /= len;
            if (raid.District.Ray(tip.x, tip.y, tip.z, d.x, d.y, d.z, len, out _, out _, out _, out float wd) && wd < len - Clearance) { blocked = true; return tip + d * wd; }
            return aim;
        }
    }
}
