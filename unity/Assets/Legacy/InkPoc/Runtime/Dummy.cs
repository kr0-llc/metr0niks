using System.Collections.Generic;
using UnityEngine;

namespace InkPoc
{
    /// Target dummies in the ink enemies' white-and-blue: a squat police walker with a cyan visor, and a riot
    /// drone. They watch the player, idle, flash pink and stagger when hit, and never die.
    public class Dummy : MonoBehaviour
    {
        public static readonly List<Dummy> All = new List<Dummy>();
        public bool IsDrone;
        public float Radius = 1.6f;
        public Vector3 Centre => transform.position + Vector3.up * (IsDrone ? 0f : 1.7f);

        Transform body, head, legL, legR;
        readonly List<Material> flashMats = new List<Material>();
        float flash, stagger, t0;
        Vector3 home, knock;
        Transform target;

        public static Dummy Walker(Transform parent, Vector3 pos, Transform target) => Make(parent, pos, target, false);
        public static Dummy Drone(Transform parent, Vector3 pos, Transform target) => Make(parent, pos, target, true);

        static Dummy Make(Transform parent, Vector3 pos, Transform target, bool drone)
        {
            var go = new GameObject(drone ? "RiotDrone" : "PoliceWalker");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var d = go.AddComponent<Dummy>();
            d.IsDrone = drone;
            d.home = pos;
            d.target = target;
            d.t0 = Random.value * 10f;
            if (drone) d.BuildDrone(); else d.BuildWalker();
            All.Add(d);
            return d;
        }

        Material M(Color c, bool glow = false)
        {
            // own instances so the hit flash only touches this dummy
            var src = glow ? Ink.Glow(c, 2.2f, Ink.Orange) : Ink.Mat(c, Ink.Orange);
            var m = new Material(src);
            flashMats.Add(m);
            return m;
        }

        void BuildWalker()
        {
            var white = M(Ink.EnemyWhite);
            var blue = M(Ink.EnemyBlue);
            var dark = M(Ink.Hex("3a4058"));
            var visor = M(Ink.Cyan, true);
            body = Ink.Pivot(transform, "Body", new Vector3(0, 1.9f, 0));
            Ink.Box(body, Vector3.zero, new Vector3(1.9f, 1.4f, 1.4f), white);
            Ink.Box(body, new Vector3(0, -0.55f, 0), new Vector3(1.5f, 0.35f, 1.2f), blue);
            Ink.Box(body, new Vector3(0, 0.1f, 0.72f), new Vector3(1.2f, 0.7f, 0.1f), M(Ink.Hex("d7dce8")));
            head = Ink.Pivot(body, "Head", new Vector3(0, 0.95f, 0.1f));
            Ink.Box(head, Vector3.zero, new Vector3(1.0f, 0.6f, 0.85f), white);
            Ink.Box(head, new Vector3(0, 0.02f, 0.43f), new Vector3(0.8f, 0.2f, 0.06f), visor);
            foreach (var s in new[] { -1, 1 })
            {
                Ink.Box(body, new Vector3(s * 1.15f, 0.3f, 0), new Vector3(0.55f, 0.6f, 0.8f), white);
                Ink.Ball(body, new Vector3(s * 1.15f, -0.1f, 0), Vector3.one * 0.45f, blue);
                Ink.Box(body, new Vector3(s * 1.2f, -0.6f, 0.25f), new Vector3(0.45f, 0.8f, 0.5f), white);
                Ink.Cyl(body, new Vector3(s * 1.2f, -1.05f, 0.45f), 0.35f, 0.3f, dark, new Vector3(90, 0, 0));
            }
            legL = Leg(-1, white, blue, dark);
            legR = Leg(1, white, blue, dark);
            Radius = 1.6f;
        }

        Transform Leg(int s, Material white, Material blue, Material dark)
        {
            var hip = Ink.Pivot(transform, "Leg", new Vector3(s * 0.55f, 1.25f, 0));
            Ink.Ball(hip, Vector3.zero, Vector3.one * 0.42f, blue);
            Ink.Box(hip, new Vector3(0, -0.45f, 0), new Vector3(0.4f, 0.7f, 0.45f), dark);
            Ink.Box(hip, new Vector3(0, -0.95f, 0.05f), new Vector3(0.55f, 0.55f, 0.6f), white);
            Ink.Box(hip, new Vector3(0, -1.2f, 0.15f), new Vector3(0.65f, 0.12f, 0.85f), blue);
            return hip;
        }

        void BuildDrone()
        {
            var white = M(Ink.EnemyWhite);
            var blue = M(Ink.EnemyBlue);
            var lamp = M(Ink.Orange, true);
            body = Ink.Pivot(transform, "Body", Vector3.zero);
            Ink.Ball(body, Vector3.zero, new Vector3(1.3f, 0.8f, 1.3f), white);
            Ink.Cyl(body, new Vector3(0, -0.1f, 0), 1.35f, 0.18f, blue);
            Ink.Ball(body, new Vector3(0, -0.05f, 0.6f), Vector3.one * 0.3f, lamp);
            for (int i = 0; i < 4; i++)
            {
                var arm = Ink.Pivot(body, "Arm", Vector3.zero, new Vector3(0, 45 + i * 90, 0));
                Ink.Box(arm, new Vector3(0, 0.1f, 1.0f), new Vector3(0.15f, 0.12f, 1.1f), blue);
                Ink.Cyl(arm, new Vector3(0, 0.2f, 1.55f), 0.8f, 0.05f, M(Ink.Hex("c9d2e6")));
            }
            Ink.Cyl(body, new Vector3(0, -0.55f, 0.2f), 0.18f, 0.5f, M(Ink.Hex("3a4058")), new Vector3(70, 0, 0));
            Radius = 1.2f;
        }

        public void Hit(Vector3 dir, float force)
        {
            flash = 1f;
            stagger = Mathf.Min(1f, stagger + force * 0.25f);
            knock += new Vector3(dir.x, 0, dir.z).normalized * force * 0.5f;
        }

        void Update()
        {
            float t = Time.time + t0;
            flash = Mathf.MoveTowards(flash, 0f, 6f * Time.deltaTime);
            stagger = Mathf.MoveTowards(stagger, 0f, 1.5f * Time.deltaTime);
            knock = Vector3.Lerp(knock, Vector3.zero, 3f * Time.deltaTime);
            foreach (var m in flashMats) m.SetFloat("_Flash", flash * 0.8f);

            var pos = home + knock;
            if (IsDrone) pos.y = home.y + Mathf.Sin(t * 1.7f) * 0.35f;
            transform.position = pos;
            if (target != null)
            {
                var to = target.position - transform.position;
                to.y = 0;
                if (to.sqrMagnitude > 0.1f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 2f * Time.deltaTime);
            }
            if (IsDrone)
            {
                body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 6f + stagger * 25f, 0, Mathf.Cos(t * 1.1f) * 6f);
            }
            else
            {
                // idle weight shift, a rocking stagger when hit
                float shift = Mathf.Sin(t * 1.2f);
                body.localPosition = new Vector3(shift * 0.06f, 1.9f + Mathf.Abs(shift) * -0.04f, -stagger * 0.4f);
                body.localRotation = Quaternion.Euler(-stagger * 22f + Mathf.Sin(t * 9f) * stagger * 6f, 0, shift * 2f);
                head.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 0.7f) * 20f, 0);
                legL.localRotation = Quaternion.Euler(Mathf.Max(0, shift) * 8f, 0, 0);
                legR.localRotation = Quaternion.Euler(Mathf.Max(0, -shift) * 8f, 0, 0);
            }
        }

        void OnDestroy() => All.Remove(this);
    }
}
