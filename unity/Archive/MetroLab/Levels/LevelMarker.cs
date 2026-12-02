using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab.Levels
{
    // The scale marker: a blockout of a crew mech, 6.5 m tall (kr0, 2026-11-07: Hardlight's mech is 6.5 m). It is the old 8 m
    // proxy scaled by 0.8125. Flat URP Lit materials, so it reads the same in every level whatever look that level has.
    public static class LevelMarker
    {
        public const float Height = 6.5f, ProxyScale = 0.8125f;   // 8 m * 0.8125

        public static GameObject Build()
        {
            var rig = new GameObject("6.5 m mech marker");
            var body = new GameObject("body").transform; body.SetParent(rig.transform, false); body.localScale = Vector3.one * ProxyScale;
            var shader = Shader.Find("Universal Render Pipeline/Lit"); var mats = new System.Collections.Generic.Dictionary<Color, Material>();
            Material Mat(Color c)
            {
                if (mats.TryGetValue(c, out var m)) return m;
                m = new Material(shader) { name = "marker" }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.1f);
                return mats[c] = m;
            }
            var slate = new Color(.30f, .33f, .42f); var stone = new Color(.62f, .62f, .60f); var cream = new Color(.92f, .88f, .78f);
            var pink = new Color(1f, .31f, .60f); var indigo = new Color(.18f, .18f, .42f);   // #ff4f9a, the crew colour
            void Part(string n, float x, float y, float z, float sx, float sy, float sz, Color c)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.name = n;
                Object.DestroyImmediate(cube.GetComponent<Collider>());   // a ray for the ground must pass through it
                cube.transform.SetParent(body, false); cube.transform.localPosition = new Vector3(x, y, z); cube.transform.localScale = new Vector3(sx, sy, sz);
                var r = cube.GetComponent<Renderer>(); r.sharedMaterial = Mat(c); r.shadowCastingMode = ShadowCastingMode.Off;
            }
            foreach (float sx in new[] { -1.6f, 1.6f }) { Part("leg", sx, 1.6f, 0, 1.6f, 3.2f, 2.0f, slate); Part("foot", sx, .3f, .5f, 2.0f, .6f, 3.0f, stone); }
            Part("hip", 0, 3.4f, 0, 4.4f, .8f, 2.6f, pink);   // a hot pink belt: reads among grey crates and washed ink alike
            Part("shin band", 0, 1.1f, 0, 5.4f, .35f, 2.4f, pink);
            Part("torso", 0, 5.2f, 0, 4.6f, 3.0f, 3.2f, cream);
            Part("reactor", -1.1f, 5.6f, -2.2f, .9f, 3.2f, .9f, stone); Part("reactor", 1.1f, 5.6f, -2.2f, .9f, 3.2f, .9f, stone);
            Part("head", 0, 7.2f, .3f, 2.2f, 1.6f, 2.0f, cream);
            Part("eye", 0, 7.2f, 1.35f, 1.0f, .7f, .2f, pink);
            Part("stripe", 0, 5.2f, 1.65f, 4.7f, .5f, .2f, pink);
            foreach (float sx in new[] { -3.2f, 3.2f }) { Part("arm", sx, 5.0f, .4f, 1.4f, 2.8f, 1.6f, slate); Part("hand", sx, 3.2f, .8f, 1.6f, 1.2f, 2.2f, stone); }
            Part("shoulder", -3.2f, 6.9f, .4f, 2.0f, .9f, 2.2f, indigo); Part("shoulder", 3.2f, 6.9f, .4f, 2.0f, .9f, 2.2f, pink);
            // A pink ground ring, 11 m across, so it is found from far away and the spot it stands on is clear.
            var ringGo = new GameObject("ring"); ringGo.transform.SetParent(rig.transform, false);
            var lr = ringGo.AddComponent<LineRenderer>();
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "marker ring" }; unlit.SetColor("_BaseColor", pink);
            const int n = 48; lr.positionCount = n; lr.loop = true; lr.useWorldSpace = false; lr.alignment = LineAlignment.TransformZ;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; lr.SetPosition(i, new Vector3(Mathf.Cos(a) * 5.5f, Mathf.Sin(a) * 5.5f, 0)); }
            lr.startWidth = lr.endWidth = .7f; lr.sharedMaterial = unlit; lr.shadowCastingMode = ShadowCastingMode.Off;
            ringGo.transform.localPosition = new Vector3(0, .08f, 0); ringGo.transform.localRotation = Quaternion.Euler(90, 0, 0);   // drawn in XY, laid flat; the line faces up
            return rig;
        }

        // A standing 6.5 m mech as a line drawing (Showcase Street puts one at every stop, for scale beside every row): one closed outline of the marker's
        // front, in the plane x-y, so it faces +z; turn it with the transform. Cream, unlit, 0.3 m wide.
        static readonly Vector2[] OutlineHalf =
        {
            new Vector2(1.1f, 8.0f), new Vector2(1.1f, 7.35f), new Vector2(4.2f, 7.35f), new Vector2(4.2f, 6.4f), new Vector2(3.9f, 6.4f), new Vector2(3.9f, 2.8f),
            new Vector2(2.5f, 2.8f), new Vector2(2.5f, 3.0f), new Vector2(2.4f, 3.0f), new Vector2(2.4f, .6f), new Vector2(2.6f, .6f), new Vector2(2.6f, 0f),
            new Vector2(.6f, 0f), new Vector2(.6f, .6f), new Vector2(.8f, .6f), new Vector2(.8f, 3.0f),
        };

        public static Vector3[] OutlinePoints()
        {
            var pts = new System.Collections.Generic.List<Vector3>();
            pts.Add(new Vector3(0, 8.0f * ProxyScale, 0));
            foreach (var v in OutlineHalf) pts.Add(new Vector3(v.x * ProxyScale, v.y * ProxyScale, 0));
            pts.Add(new Vector3(0, 3.0f * ProxyScale, 0));
            for (int i = OutlineHalf.Length - 1; i >= 0; i--) pts.Add(new Vector3(-OutlineHalf[i].x * ProxyScale, OutlineHalf[i].y * ProxyScale, 0));
            return pts.ToArray();
        }

        public static GameObject BuildOutline()
        {
            var go = new GameObject("6.5 m mech outline");
            var lr = go.AddComponent<LineRenderer>();
            var pts = OutlinePoints();
            lr.positionCount = pts.Length; lr.SetPositions(pts); lr.loop = true; lr.useWorldSpace = false;
            lr.startWidth = lr.endWidth = .3f; lr.numCornerVertices = 2; lr.shadowCastingMode = ShadowCastingMode.Off;
            var unlit = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "marker outline" };
            unlit.SetColor("_BaseColor", new Color(.96f, .92f, .80f));
            lr.sharedMaterial = unlit;
            return go;
        }

        // The outline's height in metres: the top of the line's points above its feet (the line is a ribbon, so its width is not counted).
        public static float OutlineHeight(GameObject outline)
        {
            var lr = outline.GetComponent<LineRenderer>(); float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < lr.positionCount; i++) { float y = outline.transform.TransformPoint(lr.GetPosition(i)).y; lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            return hi - lo;
        }

        // The marker's world height, from its renderers (the test and the host agree on one number).
        public static float MeasureHeight(GameObject marker)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var r in marker.GetComponentsInChildren<MeshRenderer>())   // the ring is a line: its width is not the mech's height
             { lo = Mathf.Min(lo, r.bounds.min.y); hi = Mathf.Max(hi, r.bounds.max.y); }
            return hi - lo;
        }
    }
}
