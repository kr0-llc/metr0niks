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

        /// o, d: the camera's position and forward. pivot: the chase camera's pivot over the mech. feet: the mech's feet.
        /// The ray starts at the pivot's depth, so walls between the lens and the mech never take the shot; when the camera looks
        /// down that start is held above the mech's feet, so the street in front of the mech is never skipped. If the grid does
        /// not report the ground, a downward ray meets the floor at FloorAt.
        public static Vector3 Point(Vector3 o, Vector3 d, Vector3 pivot, Vector3 feet, Raid raid, out bool onEnemy)
        {
            float skip = Mathf.Max(0f, Vector3.Dot(pivot - o, d));
            if (d.y < -1e-3f)
            {
                float toFeet = (o.y - (feet.y + 0.5f)) / -d.y;          // depth where the ray comes down to just above the feet
                if (toFeet < skip) skip = Mathf.Max(0f, toFeet - 1f);
            }
            float best = Reach; onEnemy = false;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive) continue;
                if (Raid.RaySphere(o.x, o.y, o.z, d.x, d.y, d.z, e.X, e.CentreY, e.Z, Raid.HitRadius(e), out float t) && t > skip && t < best) { best = t; onEnemy = true; }
            }
            var s = o + d * skip;
            if (raid.District.Ray(s.x, s.y, s.z, d.x, d.y, d.z, best - skip, out _, out _, out _, out float wd) && skip + wd < best) { best = skip + wd; onEnemy = false; }
            else if (!onEnemy && d.y < -1e-3f)
            {
                // the grid has no cell there (off its edge or below its floor row): meet the floor plane under where the ray comes down
                float t0 = (o.y - feet.y) / -d.y; var p = o + d * t0;
                float fy = raid.FloorAt(p.x, p.z, 0f, feet.y);
                float t = (o.y - fy) / -d.y;
                if (t > skip && t < best) best = t;
            }
            return o + d * best;
        }
    }
}
