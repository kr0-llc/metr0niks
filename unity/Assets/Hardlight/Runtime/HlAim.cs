using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime
{
    // The crosshair ray (kr0, 2026-11-07: "can't aim at floor nor up, like when under the overpass"). From the camera along its
    // forward, against the enemies (ray-sphere) and the district grid; the sim takes the point as a free 3D aim and never clamps it.
    // Pure (no camera, no device), so a test can cast it on a real seed.
    public static class HlAim
    {
        public const float Reach = 260f;

        // The top-down view (kr0 playtest 2026-11-22, feedback 20261122073236-c73bb887: "the reticle is stuck on the character"). Its lens sits
        // over the mech (no shoulder) looking 40 to 68 degrees down, so the screen-centre ray met the floor 2 to 5 m past the feet: the reticle
        // never left the mech and the player could not aim. In that view the ray starts at the pivot instead, along the camera's heading, and
        // the mouse's pitch sets how far ahead it comes down: TopFar at the view's flattest pitch, TopNear at its steepest.
        public const float TopFar = 40f, TopNear = 6f;

        /// The top-down aim ray: from the pivot, heading yaw, sloping down to meet the feet's floor TopFar..TopNear ahead as the pitch goes
        /// from pitchMin to pitchMax. Pure, so a test can check it.
        public static void TopDownRay(Vector3 pivot, Vector3 feet, float yaw, float pitch, float pitchMin, float pitchMax, out Vector3 o, out Vector3 d)
        {
            float t = pitchMax > pitchMin ? Mathf.Clamp01((pitch - pitchMin) / (pitchMax - pitchMin)) : 0f;
            float ahead = Mathf.Lerp(TopFar, TopNear, t);
            float drop = Mathf.Max(0.5f, pivot.y - feet.y);
            o = pivot;
            d = Quaternion.Euler(Mathf.Atan2(drop, ahead) * Mathf.Rad2Deg, yaw, 0f) * Vector3.forward;
        }

        /// o, d: the camera's position and forward. pivot: the chase camera's pivot over the mech. feet: the mech's feet.
        /// The ray starts at the pivot's depth, so walls between the lens and the mech never take the shot. If the grid does not
        /// report the ground (off its edge), a downward ray meets the floor at FloorAt under the point where it comes down.
        public static Vector3 Point(Vector3 o, Vector3 d, Vector3 pivot, Vector3 feet, Raid raid, out bool onEnemy) => Point(o, d, pivot, feet, raid, out onEnemy, out _);

        /// The same, with the id of the enemy the ray stops on (0 when it stops on the district or the floor): the crew Flag reads it.
        public static Vector3 Point(Vector3 o, Vector3 d, Vector3 pivot, Vector3 feet, Raid raid, out bool onEnemy, out int enemyId) => Point(o, d, pivot, feet, raid, false, out onEnemy, out enemyId);

        public const float TopSkipH = 12f;

        /// A standing State camera whose lens the aim ray passes this close is the aim point itself (the gun's ray then runs to the lens, inside the sim's
        /// 1 m CamHitR whatever the muzzle's offset from the camera's ray; kr0 playtest 2026-12-02: the crosshair past a far lens never broke it).
        public const float CamLockR = 2.5f;

        /// enemiesFromLens: enemies count from the lens on (the Top-down cursor: an enemy drawn between the lens and the mech is under it on
        /// screen); the district is still skipped to the pivot's depth (walls by the lens are faded out of the way).
        public static Vector3 Point(Vector3 o, Vector3 d, Vector3 pivot, Vector3 feet, Raid raid, bool enemiesFromLens, out bool onEnemy, out int enemyId)
        {
            enemyId = 0;
            float skip = Mathf.Max(0f, Vector3.Dot(pivot - o, d));   // at the pivot's depth the ray is at the pivot's height (the shoulder offset is level), so it never starts below the feet
            float eskip = enemiesFromLens ? 0f : skip;
            // the Top-down lens looks down past the mech, so ground nearer the lens than the mech is in view too: the district counts once the
            // ray is TopSkipH over the feet (a faded wall up by the lens never takes the shot, the street under the cursor does)
            if (enemiesFromLens) skip = d.y < -1e-3f ? Mathf.Max(0f, (o.y - (feet.y + TopSkipH)) / -d.y) : skip;
            float best = Reach; onEnemy = false;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive) continue;
                if (Raid.RaySphere(o.x, o.y, o.z, d.x, d.y, d.z, e.X, e.CentreY, e.Z, Raid.HitRadius(e), out float t) && t > eskip && t < best) { best = t; onEnemy = true; enemyId = e.Id; }
            }
            bool locked = false; var lockAt = Vector3.zero;
            if (raid.LibCamsShown)
                foreach (var c in raid.LibCameras)
                {
                    if (c.Broken) continue;
                    var w = new Vector3(c.X, c.Y, c.Z) - o; float t = Vector3.Dot(w, d);
                    if (t <= eskip || t >= best || (w - d * t).sqrMagnitude > CamLockR * CamLockR) continue;
                    best = t; locked = true; lockAt = new Vector3(c.X, c.Y, c.Z); onEnemy = false; enemyId = 0;
                }
            var s = o + d * skip;
            if (best > skip && raid.District.Ray(s.x, s.y, s.z, d.x, d.y, d.z, best - skip, out _, out _, out _, out float wd) && skip + wd < best) { best = skip + wd; onEnemy = false; enemyId = 0; locked = false; }
            else if (!onEnemy && !locked && d.y < -1e-3f)
            {
                // the grid has no cell there (off its edge or below its floor row): meet the floor plane under where the ray comes down
                float t0 = (o.y - feet.y) / -d.y; var p = o + d * t0;
                float fy = raid.FloorAt(p.x, p.z, 0f, feet.y);
                float t = (o.y - fy) / -d.y;
                if (t > skip && t < best) best = t;
            }
            return locked ? lockAt : o + d * best;
        }
    }
}
