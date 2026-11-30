using System;
using System.Collections.Generic;
using UnityEngine;

namespace SailOut
{
    // City traffic: cars run their lanes end to end and loop, ground lanes on the streets and air lanes above them.
    // View only, no colliders: the mech walks through traffic.
    public class SoTraffic : MonoBehaviour
    {
        [Serializable]
        public class Lane { public Vector3 From, To; public float Speed = 18f; public int Cars = 4; public bool Air; public Vector3[] Loop; }   // Loop: a closed path instead of From-To (cars turn its corners)

        public List<Lane> Lanes = new List<Lane>();
        public GameObject[] GroundCars, AirCars;
        public float GroundScale = 1.8f, AirScale = 2f;

        sealed class Car { public Transform T; public Lane L; public float S, Len, Bob; }
        readonly List<Car> cars = new List<Car>();

        void Start()
        {
            var rng = new System.Random(7);
            foreach (var lane in Lanes)
            {
                var pool = lane.Air ? AirCars : GroundCars;
                if (pool == null || pool.Length == 0) continue;
                float len = Length(lane);
                for (int i = 0; i < lane.Cars; i++)
                {
                    var go = Instantiate(pool[rng.Next(pool.Length)], transform);
                    foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
                    foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
                    go.transform.localScale = Vector3.one * (lane.Air ? AirScale : GroundScale);
                    cars.Add(new Car { T = go.transform, L = lane, Len = len, S = (i + (float)rng.NextDouble()) / lane.Cars * len, Bob = (float)rng.NextDouble() * 6f });
                }
            }
        }

        static float Length(Lane l)
        {
            if (l.Loop == null || l.Loop.Length < 2) return Vector3.Distance(l.From, l.To);
            float d = 0; for (int i = 0; i < l.Loop.Length; i++) d += Vector3.Distance(l.Loop[i], l.Loop[(i + 1) % l.Loop.Length]);
            return d;
        }

        static void At(Lane l, float s, out Vector3 p, out Vector3 dir)
        {
            if (l.Loop == null || l.Loop.Length < 2) { dir = (l.To - l.From).normalized; p = l.From + dir * s; return; }
            for (int i = 0; ; i = (i + 1) % l.Loop.Length)
            {
                var a = l.Loop[i]; var b = l.Loop[(i + 1) % l.Loop.Length]; float seg = Vector3.Distance(a, b);
                if (s <= seg || seg <= 0f) { dir = (b - a).normalized; p = a + dir * s; return; }
                s -= seg;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime, t = Time.time;
            foreach (var c in cars)
            {
                c.S += c.L.Speed * dt;
                if (c.S > c.Len) c.S -= c.Len;
                At(c.L, c.S, out var p, out var dir);
                if (c.L.Air) p.y += Mathf.Sin(t * 0.7f + c.Bob) * 1.5f;
                c.T.SetPositionAndRotation(p, Quaternion.Slerp(c.T.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-8f * dt)));
            }
        }
    }
}
