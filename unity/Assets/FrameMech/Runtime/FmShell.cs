using UnityEngine;

namespace FrameMech
{
    public class FmShell : MonoBehaviour
    {
        public float Speed, Radius, Life = 5f;
        public int Damage;
        public Material Glow;
        public FmCamera Cam;

        void Update()
        {
            float step = Speed * Time.deltaTime;
            Life -= Time.deltaTime;
            bool struck = Physics.Raycast(transform.position, transform.forward, out var hit, step, ~(1 << 2), QueryTriggerInteraction.Ignore);
            if (struck || Life <= 0f)
            {
                var p = struck ? hit.point : transform.position;
                foreach (var c in Physics.OverlapSphere(p, Radius, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    if (c.TryGetComponent<FmTarget>(out var t)) t.Hit(Damage, c.ClosestPoint(p));
                FmBlast.At(p, Radius, Glow);
                Cam.Kick(Radius * 0.04f);
                Destroy(gameObject);
                return;
            }
            transform.position += transform.forward * step;
        }
    }

    public class FmBlast : MonoBehaviour
    {
        float t, size;

        public static void At(Vector3 p, float size, Material glow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = p;
            go.GetComponent<Renderer>().sharedMaterial = glow;
            go.AddComponent<FmBlast>().size = size;
        }

        void Update()
        {
            t += Time.deltaTime / 0.25f;
            transform.localScale = Vector3.one * (size * 2f * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI));
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
