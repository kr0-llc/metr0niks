using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // District 1 item 2 (tech-artist 2026-11-30, `look crewpool`): at Undercity night the gunmetal crew mech sinks into the dark asphalt and reads only
    // by its pink trim. One soft additive ground disc under each living crew mech, cold white (never pink or cyan: it must not read as a selection
    // ring), on the existing Hardlight/NeonHalo material (bright in the middle, gone at the rim, no edge). One mesh, one draw, no light, no shadow,
    // nothing the sim reads. Its level follows the sign schedule (HlDayNight.Signs) like HlNightPools; HlLook mounts it and drives the blend.
    public sealed class HlCrewPool : MonoBehaviour
    {
        /// The pool's colour (#cfd8ff), its gain before the halo falloff, its radius in metres and the lift over the mech's ground.
        public static readonly Color Cold = new Color(0.81f, 0.85f, 1f);
        public const float Gain = 0.22f, Radius = 5f, Lift = 0.06f, FadeHeight = 12f, InnerR = 0.5f, InnerShare = 0.55f;
        const int Segs = 24; static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

        Mesh mesh; Material mat; MeshRenderer mr; float level;
        HlRunner runner;
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector2> u = new List<Vector2>(); readonly List<int> t = new List<int>();
        readonly List<float> groundY = new List<float>();
        public int Quads { get; private set; }
        public bool Shown => mr != null && mr.enabled;

        public void Init(HlRunner r) { runner = r; }

        void Awake()
        {
            mesh = new Mesh { name = "hl crew pool" }; mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = gameObject.AddComponent<MeshRenderer>();
            mat = new Material(HlShaderRefs.Find("Hardlight/NeonHalo")) { name = "hl crew pool" }; mat.SetFloat("_Intensity", 0f);
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.enabled = false;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

        /// HlLook, as the blend moves: on at night where the Undercity look shows (with `look crewpool`), the level the sign schedule's.
        public void SetBlend(float t01, bool on) { level = on ? HlDayNight.Signs(t01) : 0f; }   // the switch is read every frame (LateUpdate), so a flip needs no blend change
        public float Level => level;

        /// The pool's strength for a mech whose feet are 'above' metres over its last ground: full on the ground, gone at FadeHeight (a jump). Pure.
        public static float HeightFade(float above) => Mathf.Clamp01(1f - Mathf.Max(0f, above) / FadeHeight);

        void LateUpdate()
        {
            var raid = runner != null ? runner.Raid : null;
            bool on = level > 0.001f && LookProfile.CrewPool && raid != null;
            if (!on) { if (mr.enabled) mr.enabled = false; return; }
            v.Clear(); c.Clear(); u.Clear(); t.Clear(); int quads = 0;
            var views = runner.Actors != null ? runner.Actors.Mechs : null;
            while (groundY.Count < raid.Mechs.Count) groundY.Add(float.NaN);
            for (int i = 0; i < raid.Mechs.Count; i++)
            {
                var m = raid.Mechs[i]; if (m.Dead) continue;
                var b = views != null && i < views.Count && views[i].Breaker != null ? views[i].Breaker.transform.position : new Vector3(m.X, m.Y, m.Z);
                if (m.Grounded || float.IsNaN(groundY[i])) groundY[i] = m.Y;
                float k = HeightFade(b.y - groundY[i]); if (k <= 0.01f) continue;
                var ctr = new Vector3(b.x, groundY[i] + Lift, b.z);
                // a fan, uv at the middle (the halo material draws it flat and the see-through cone never cuts it, as HlNightPools): full at the
                // centre, InnerShare at InnerR, nothing at the rim; the vertex colours give the soft falloff, so there is no edge to read as a ring
                var col = Cold * (Gain * k); col.a = (i * 37 % 97) / 97f; var mid = col * InnerShare; mid.a = col.a; var rim = new Color(0f, 0f, 0f, col.a);
                int i0 = v.Count; v.Add(ctr); c.Add(col); u.Add(Centre);
                for (int q = 0; q < Segs; q++)
                {
                    float a = q * Mathf.PI * 2f / Segs; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    v.Add(ctr + dir * (Radius * InnerR)); c.Add(mid); u.Add(Centre);
                    v.Add(ctr + dir * Radius); c.Add(rim); u.Add(Centre);
                }
                for (int q = 0; q < Segs; q++)
                {
                    int a0 = i0 + 1 + q * 2, a1 = i0 + 1 + ((q + 1) % Segs) * 2;
                    t.Add(i0); t.Add(a1); t.Add(a0);
                    t.Add(a0); t.Add(a1); t.Add(a1 + 1); t.Add(a0); t.Add(a1 + 1); t.Add(a0 + 1);
                }
                quads++;
            }
            Quads = quads;
            mesh.Clear(); if (Quads > 0) { mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); }
            mr.enabled = Quads > 0; mat.SetFloat("_Intensity", level);
        }
    }
}
