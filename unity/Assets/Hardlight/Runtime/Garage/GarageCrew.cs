using System.Collections.Generic;
using UnityEngine;

namespace Hardlight.Runtime.Garage
{
    // The crew in the garage bay at work (kr0 2026-11-08: "add some npcs in the background of the garage that sometimes walk around or
    // work"). Transform motion only, on unscaled time; nothing reads the sim. Walkers pace a short line behind or beside the mech and
    // pause at each end; workers stay put: the welder's arc flickers, the tablet tech turns and taps, the crouched one bobs.
    public sealed class GarageCrew : MonoBehaviour
    {
        public enum Work { Tablet, Weld, Crouch }

        sealed class Walker { public Transform T; public Vector3 A, B; public float Speed, Pause, Phase; public float BaseY; }
        sealed class Worker { public Transform T; public Work Kind; public float Yaw, Phase; public Vector3 Pos; public Light Arc; public Transform Spark, Hand; }

        readonly List<Walker> walkers = new List<Walker>();
        readonly List<Worker> workers = new List<Worker>();
        public int Walkers => walkers.Count;
        public int Workers => workers.Count;

        // A walker paces a to b and back, `speed` m/s, `pause` s at each end. Points are in the stage's local frame, on the floor.
        public void AddWalker(Transform t, Vector3 a, Vector3 b, float speed, float pause, float phase)
        {
            walkers.Add(new Walker { T = t, A = a, B = b, Speed = speed, Pause = pause, Phase = phase, BaseY = t.localPosition.y });
            Pose(walkers[walkers.Count - 1], 0f);
        }

        public void AddWorker(Transform t, Work kind, float phase, Light arc = null, Transform spark = null, Transform hand = null)
            => workers.Add(new Worker { T = t, Kind = kind, Yaw = t.localEulerAngles.y, Phase = phase, Pos = t.localPosition, Arc = arc, Spark = spark, Hand = hand });

        // Where a walker is at time t: there and back along A-B, with a pause at each end. Pure, so EditMode can check it stays on the line.
        public static Vector3 WalkAt(Vector3 a, Vector3 b, float speed, float pause, float t, out Vector3 heading, out bool moving)
        {
            float len = Vector3.Distance(a, b), leg = len / Mathf.Max(0.01f, speed), cycle = 2f * (leg + pause);
            float u = Mathf.Repeat(t, cycle);
            if (u < leg) { heading = (b - a).normalized; moving = true; return Vector3.Lerp(a, b, u / leg); }
            u -= leg;
            if (u < pause) { heading = (b - a).normalized; moving = false; return b; }
            u -= pause;
            if (u < leg) { heading = (a - b).normalized; moving = true; return Vector3.Lerp(b, a, u / leg); }
            heading = (a - b).normalized; moving = false; return a;
        }

        void Pose(Walker w, float t)
        {
            var p = WalkAt(w.A, w.B, w.Speed, w.Pause, t + w.Phase, out var h, out bool moving);
            p.y = w.BaseY + (moving ? Mathf.Abs(Mathf.Sin((t + w.Phase) * 7f)) * 0.12f : 0f);   // a step bob
            w.T.localPosition = p;
            if (h.sqrMagnitude > 1e-4f)
            {
                var want = Quaternion.LookRotation(-h, Vector3.up);                              // a crew figure faces its local -Z
                w.T.localRotation = Quaternion.RotateTowards(w.T.localRotation, want, 240f * Mathf.Max(Time.unscaledDeltaTime, 1f / 60f));
            }
        }

        void Update()
        {
            float t = Time.unscaledTime;
            foreach (var w in walkers) if (w.T != null) Pose(w, t);
            foreach (var k in workers)
            {
                if (k.T == null) continue;
                float s = t + k.Phase;
                switch (k.Kind)
                {
                    case Work.Tablet:   // turns between the mech and the tablet, taps it now and then
                        k.T.localRotation = Quaternion.Euler(0, k.Yaw + Mathf.Sin(s * 0.45f) * 28f, 0);
                        if (k.Hand != null) k.Hand.localScale = Vector3.one * (Mathf.Repeat(s, 1.7f) < 0.18f ? 0.85f : 1f);
                        break;
                    case Work.Weld:     // the arc flickers in bursts
                        bool on = Mathf.Repeat(s, 3.2f) < 2.2f;
                        float f = on ? 0.55f + 0.45f * Mathf.PerlinNoise(s * 23f, k.Phase) : 0f;
                        if (k.Arc != null) k.Arc.intensity = 3f * f;
                        if (k.Spark != null) k.Spark.localScale = Vector3.one * (0.12f + 0.3f * f);
                        break;
                    case Work.Crouch:   // bobs over the part
                        k.T.localPosition = k.Pos + Vector3.up * (Mathf.Sin(s * 1.6f) * 0.12f);
                        k.T.localRotation = Quaternion.Euler(Mathf.Sin(s * 1.6f) * 4f, k.Yaw, 0);
                        break;
                }
            }
        }
    }
}
