using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    public enum SoGrade { None, Miss, Good, Perfect }

    // B-1: Bell-E's rocket lock rhythm, the same numbers as Hardlight's heavy-weapon timing ring (design/gdd.md): hold RMB on a hovered mob,
    // the ring closes 1.0 s after the press; release Perfect 1.0 +- 0.086 s, Good 1.0 +- 0.31 s (outside Perfect), else Miss.
    // Still held at 1.31 s: it fires on its own, graded Miss.
    public static class SoLockRules
    {
        public const float Window = 1f, PerfectHalf = 0.086f, GoodHalf = 0.31f, AutoFire = Window + GoodHalf;
        public const float PerfectDamage = 2f, MissDamage = 0.5f;   // rocket damage multipliers
        public const float TurnRate = 220f;                          // deg/s cap on a homing rocket

        public static SoGrade Grade(float held)
        {
            float d = Mathf.Abs(held - Window);
            if (d <= PerfectHalf) return SoGrade.Perfect;
            if (d <= GoodHalf) return SoGrade.Good;
            return SoGrade.Miss;
        }

        public static float Damage(SoGrade g) => g == SoGrade.Perfect ? PerfectDamage : g == SoGrade.Miss ? MissDamage : 1f;

        // How far from the aim ray (m) a mob can be and still be hovered: a base plus a share of its distance.
        public static float Tolerance(float dist, float radius) => 1.2f + radius + dist * 0.035f;

        // Rotate dir toward want by at most maxDeg degrees.
        public static Vector3 Steer(Vector3 dir, Vector3 want, float maxDeg) => Vector3.RotateTowards(dir, want, maxDeg * Mathf.Deg2Rad, 0f);
    }

    // A mob Bell-E can lock: a drone, or a SoTarget (the dummies, placed enemies, vault cameras).
    public struct SoMob
    {
        public SoDrone Drone; public SoTarget Target;
        public bool Valid => Drone || Target;
        public bool Alive => Drone ? !Drone.Dead && !Drone.Lifting : Target && !Target.Down && Target.Health > 0f;
        public Vector3 Point => Drone ? Drone.LockPoint : Target ? Target.LockPoint : Vector3.zero;
        public float Radius => Drone ? 1.6f : Target ? Target.LockRadius : 1f;
        public bool Same(SoMob o) => (Drone && Drone == o.Drone) || (Target && Target == o.Target);

        static readonly List<SoMob> tmp = new List<SoMob>();

        // The mob nearest the aim ray, within a tolerance that grows with distance; one with a clear line from the camera.
        public static SoMob Pick(Vector3 origin, Vector3 dir, float maxRange, int mask)
        {
            SoMob best = default; float bestScore = float.MaxValue;
            void Try(SoMob m)
            {
                if (!m.Alive) return;
                var p = m.Point; var to = p - origin;
                float along = Vector3.Dot(to, dir);
                if (along < 6f || along > maxRange) return;
                float off = (to - dir * along).magnitude;
                float tol = SoLockRules.Tolerance(along, m.Radius);
                if (off > tol) return;
                float score = off / tol + along * 0.0004f;
                if (score >= bestScore) return;
                if (Physics.Linecast(origin + dir * 2f, p, out var h, mask, QueryTriggerInteraction.Ignore))
                {
                    var hd = h.collider.GetComponentInParent<SoDrone>(); var ht = h.collider.GetComponentInParent<SoTarget>();
                    if (!((m.Drone && hd == m.Drone) || (m.Target && ht == m.Target))) return;
                }
                best = m; bestScore = score;
            }
            foreach (var d in SoDrone.All) if (d) Try(new SoMob { Drone = d });
            foreach (var t in SoTarget.All) if (t) Try(new SoMob { Target = t });
            return best;
        }
    }
}
