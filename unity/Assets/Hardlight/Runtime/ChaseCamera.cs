using Hardlight.Sim;
using UnityEngine;

namespace Hardlight.Runtime
{
    // Third-person chase camera over the right shoulder of a 10 m mech. The mouse orbits it; WASD moves the legs
    // relative to its heading. If the district blocks the view it pulls in, never closer than MinDistance, and it
    // widens the lens under the transit deck. (Fading blockers instead of pulling in needs a dither in the ink
    // shader: the juicer's Shaders folder; see BOARD.md.)
    public sealed class ChaseCamera : MonoBehaviour
    {
        public Camera Cam;
        public float Yaw = 90f, Pitch = 12f;
        public float Distance = 21f, MinDistance = 10f, Height = 9.5f, Shoulder = 4.2f;
        public float Fov = 58f, FovUnderDeck = 70f, Sensitivity = 0.11f;
        public float WallGap = 2.5f;   // juicer hook: how far the lens keeps off a side wall (blockers stipple out, so it can be small)
        public bool InvertY;
        public float Netsight;                     // M3: 0 chase, 1 the high 58-degree overview (lerped by the runner over 0.4 s)
        public Vector3 Pivot { get; private set; }
        float dist, fov, low, shoulderNow = -1;

        public void Look(Vector2 delta)
        {
            Yaw += delta.x * Sensitivity;
            Pitch = Mathf.Clamp(Pitch - delta.y * Sensitivity * (InvertY ? -1f : 1f), -25f, 55f);
        }

        public void Follow(Vector3 mechFeet, District d, float dt)
        {
            // under the deck (a ceiling within 12 m over the mech's head) the camera drops to shoulder height and stays
            // level, so it looks along the avenue instead of into the deck's underside
            bool under = d != null && d.Ray(mechFeet.x, mechFeet.y + 10.5f, mechFeet.z, 0, 1, 0, 12f, out _, out _, out _, out _);
            low = Mathf.MoveTowards(low, under ? 1f : 0f, 2.5f * dt);
            Pivot = mechFeet + Vector3.up * Mathf.Lerp(Height, 7.5f, low);
            var rot = Quaternion.Euler(Mathf.Lerp(Pitch, Mathf.Min(Pitch, 4f), low), Yaw, 0);
            // the shoulder offset shrinks against a wall at the mech's side
            var right = rot * Vector3.right;
            float shoulder = Shoulder;
            if (d != null && d.Ray(Pivot.x, Pivot.y, Pivot.z, right.x, right.y, right.z, Shoulder + WallGap, out _, out _, out _, out float side))
                shoulder = Mathf.Max(0f, side - WallGap);
            shoulderNow = shoulderNow <= -1 ? shoulder : Mathf.MoveTowards(shoulderNow, shoulder, 12f * dt);
            var want = Pivot + rot * new Vector3(shoulderNow, 0, -Mathf.Lerp(Distance, 17f, low));
            var dir = want - Pivot; float len = dir.magnitude; dir /= len;
            float target = len;
            // a fat ray: the centre and four rays 1.4 m around it, so the lens never sits in a wall face
            var up = rot * Vector3.up;
            for (int k = 0; k < 5 && d != null; k++)
            {
                var o = Pivot + (k == 1 ? right : k == 2 ? -right : k == 3 ? up : k == 4 ? -up : Vector3.zero) * 1.4f;
                if (d.Ray(o.x, o.y, o.z, dir.x, dir.y, dir.z, len, out _, out _, out _, out float hit))
                    target = Mathf.Min(target, Mathf.Max(MinDistance, hit - 1.2f));
            }
            dist = dist <= 0 ? target : target < dist ? target : Mathf.MoveTowards(dist, target, 25f * dt);
            fov = fov <= 0 ? Fov : Mathf.MoveTowards(fov, under ? FovUnderDeck : Fov, 20f * dt);
            var pos = Pivot + dir * dist;
            if (Netsight > 0)
            {
                float n = Mathf.SmoothStep(0, 1, Netsight);
                var nrot = Quaternion.Euler(58f, Yaw, 0);
                var npos = mechFeet + new Vector3(0, 6, 0) - nrot * Vector3.forward * 150f;
                pos = Vector3.Lerp(pos, npos, n); rot = Quaternion.Slerp(rot, nrot, n); fov = Mathf.Lerp(fov, 34f, n);
            }
            Cam.fieldOfView = fov;
            Cam.transform.SetPositionAndRotation(pos, rot);
        }
    }
}
