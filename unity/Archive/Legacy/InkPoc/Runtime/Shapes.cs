using InkPoc.Render;
using UnityEngine;

namespace InkPoc
{
    /// The ink board palette and primitive builders. Everything in the PoC is built from these at runtime.
    public static class Ink
    {
        public static readonly Color Pink = Hex("ff4f9a");
        public static readonly Color Cyan = Hex("33fff2");
        public static readonly Color Orange = Hex("ff8a2a");
        public static readonly Color Slate = Hex("767b99");
        public static readonly Color SlateDark = Hex("4c5068");
        public static readonly Color SlateDeep = Hex("343850");
        public static readonly Color Cream = Hex("ede3cc");
        public static readonly Color MechPink = Hex("e8789f");
        public static readonly Color MechPinkDeep = Hex("c8577f");
        public static readonly Color MechGrey = Hex("8d8f9e");
        public static readonly Color Stone = Hex("9a98a8");
        public static readonly Color Glass = Hex("a9c7d6");
        public static readonly Color EnemyWhite = Hex("e8ecf3");
        public static readonly Color EnemyBlue = Hex("4d6fc4");
        public static readonly Color Ink0 = Hex("15121e");

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static Material Mat(Color c, Color net = default) => InkVolumeFactory.Lit(c, Color.black, net);
        public static Material Glow(Color c, float hdr = 2.2f, Color net = default) => InkVolumeFactory.Lit(c, c * hdr, net);

        public static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m,
            Vector3 euler = default, bool collider = false, string name = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name ?? type.ToString();
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        public static GameObject Box(Transform p, Vector3 pos, Vector3 size, Material m, Vector3 euler = default, bool collider = false, string name = null)
            => Prim(PrimitiveType.Cube, p, pos, size, m, euler, collider, name);

        public static GameObject Ball(Transform p, Vector3 pos, Vector3 size, Material m, Vector3 euler = default)
            => Prim(PrimitiveType.Sphere, p, pos, size, m, euler);

        /// A cylinder of the given diameter and full length (Unity's is 2 units tall, so the scale halves it).
        public static GameObject Cyl(Transform p, Vector3 pos, float diameter, float length, Material m, Vector3 euler = default, bool collider = false)
            => Prim(PrimitiveType.Cylinder, p, pos, new Vector3(diameter, length * 0.5f, diameter), m, euler, collider);

        public static Transform Pivot(Transform parent, string name, Vector3 pos, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = euler;
            return t;
        }

        static Mesh cone;

        /// A cone along +Y, base radius 0.5 at y=0, tip at y=1, with flat-shaded sides so the outline pass sees facets.
        public static Mesh Cone()
        {
            if (cone != null) return cone;
            const int sides = 10;
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / sides, a1 = (i + 1) * Mathf.PI * 2 / sides;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                int b = v.Count;
                v.Add(p0); v.Add(Vector3.up); v.Add(p1);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(Vector3.zero);
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            cone = new Mesh { name = "InkCone" };
            cone.SetVertices(v);
            cone.SetTriangles(t, 0);
            cone.RecalculateNormals();
            cone.RecalculateBounds();
            return cone;
        }

        public static GameObject ConeObj(Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var go = new GameObject("Cone");
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = Cone();
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
    }
}
