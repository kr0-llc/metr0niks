using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks.MetroLab
{
    // Street light for the ink look (view only, reads the plan): sodium pools on the arterials every 64 m, each with a
    // lamp head, and government red pools at the surveillance spires and the security bases' gates. Rebuilt around
    // the camera when it has moved 96 m, so a Manhattan city costs the same as a small one.
    [RequireComponent(typeof(MetroLabRunner))]
    public sealed class MetroStreetLights : MonoBehaviour
    {
        public float Radius = 560, Spacing = 64;
        public bool Show = true;

        MetroLabRunner runner; Camera cam;
        GameObject pools, heads; Mesh poolMesh, headMesh; Material poolMat;
        Vector3 builtAt = new Vector3(-1e6f, 0, 0); MetroPlan builtFor;
        static Texture2D glow;

        void Awake() { runner = GetComponent<MetroLabRunner>(); Debug.Assert(runner != null, nameof(runner), this); }

        static Texture2D Glow()
        {
            if (glow != null) return glow;
            const int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "metro pool" };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f - .5f, n / 2f - .5f)) / (n / 2f);
                    float a = Mathf.Clamp01(1 - d); a = a * a * (3 - 2 * a);
                    a = Mathf.Floor(a * 3f + .5f) / 3f;   // three tone bands, like the washes
                    t.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            t.Apply(); return glow = t;
        }

        // The pool and head meshes are this component's own; free them with it (the host's asset unload is not the only safety net).
        void OnDestroy()
        {
            if (poolMesh != null) Destroy(poolMesh);
            if (headMesh != null) Destroy(headMesh);
            if (poolMat != null) Destroy(poolMat);
        }

        void LateUpdate()
        {
            if (runner.Plan == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (pools != null) { pools.SetActive(Show); heads.SetActive(Show); }
            var p = cam.transform.position; p.y = 0;
            if (builtFor == runner.Plan && (p - builtAt).sqrMagnitude < 96 * 96) return;
            builtFor = runner.Plan; builtAt = p; Build(p);
        }

        void Build(Vector3 c)
        {
            var plan = runner.Plan;
            var amber = new List<(float x, float z, float r)>(); var red = new List<(float x, float z, float r)>();
            void Line(int a, int w, bool alongZ, int size)
            {
                float mid = a + w / 2f;
                for (float t = Spacing / 2; t < size; t += Spacing)
                {
                    float x = alongZ ? mid : t, z = alongZ ? t : mid;
                    if (Mathf.Abs(x - c.x) > Radius || Mathf.Abs(z - c.z) > Radius) continue;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float ox = alongZ ? x + side * (w / 2f - 5) : x, oz = alongZ ? z : z + side * (w / 2f - 5);
                        if (!plan.InCity((int)ox, (int)oz)) continue;
                        var k = (CellKind)plan.Kind[plan.CellIndex((int)ox, (int)oz)];
                        if (k == CellKind.Street || k == CellKind.Avenue || k == CellKind.Plaza) amber.Add((ox, oz, 15));
                    }
                }
            }
            foreach (int a in plan.ArtX) Line(a, plan.ArtW(a, true), true, plan.SizeZ);
            foreach (int a in plan.ArtZ) Line(a, plan.ArtW(a, false), false, plan.SizeX);
            foreach (var (x, z) in plan.Spires) if (Mathf.Abs(x - c.x) < Radius && Mathf.Abs(z - c.z) < Radius) red.Add((x, z, 22));
            foreach (var s in plan.Sites)
                if (s.Kind == SiteKind.Base && Mathf.Abs(s.GateX - c.x) < Radius && Mathf.Abs(s.GateZ - c.z) < Radius) red.Add((s.GateX, s.GateZ, 34));
            foreach (var l in plan.Lots)
                if (l != null && l.Use == Use.Ministry) red.Add(((l.X0 + l.X1) / 2f, l.Z0 - 14, 40));

            var v = new List<Vector3>(); var uv = new List<Vector2>(); var col = new List<Color32>(); var idx = new List<int>();
            void Quad(float x, float z, float r, Color32 cc)
            {
                int i = v.Count; const float y = .25f;
                v.Add(new Vector3(x - r, y, z - r)); v.Add(new Vector3(x - r, y, z + r)); v.Add(new Vector3(x + r, y, z + r)); v.Add(new Vector3(x + r, y, z - r));
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                for (int k = 0; k < 4; k++) col.Add(cc);
                idx.Add(i); idx.Add(i + 1); idx.Add(i + 2); idx.Add(i); idx.Add(i + 2); idx.Add(i + 3);
            }
            var sodium = new Color32(255, 154, 46, 150); var govRed = new Color32(224, 40, 60, 170);
            foreach (var (x, z, r) in amber) Quad(x, z, r, sodium);
            foreach (var (x, z, r) in red) Quad(x, z, r, govRed);
            if (pools == null)
            {
                pools = new GameObject("street light pools"); pools.transform.SetParent(transform, false);
                poolMesh = new Mesh { name = "pools", indexFormat = IndexFormat.UInt32 };
                pools.AddComponent<MeshFilter>().sharedMesh = poolMesh;
                var mr = pools.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                var sh = Shader.Find("Sprites/Default");
                poolMat = new Material(sh) { mainTexture = Glow(), name = "metro pool" };
                mr.sharedMaterial = poolMat;
                heads = new GameObject("street lamp heads"); heads.transform.SetParent(transform, false);
                headMesh = new Mesh { name = "heads", indexFormat = IndexFormat.UInt32 };
                heads.AddComponent<MeshFilter>().sharedMesh = headMesh;
                var hr = heads.AddComponent<MeshRenderer>(); hr.shadowCastingMode = ShadowCastingMode.Off; hr.receiveShadows = false;
            }
            poolMesh.Clear(); poolMesh.SetVertices(v); poolMesh.SetUVs(0, uv); poolMesh.SetColors(col); poolMesh.SetTriangles(idx, 0); poolMesh.RecalculateBounds();
            // lamp heads: a pole and a bright head over each pool (sodium: the arterial lamps; red: the government's)
            var hv = new List<Vector3>(); var hn = new List<Vector3>(); var hi0 = new List<int>(); var hi1 = new List<int>(); var hi2 = new List<int>();
            void Box(List<int> ix, float x, float y, float z, float sx, float sy, float sz)
            {
                int b = hv.Count; float hx = sx / 2, hz = sz / 2;
                var c8 = new[] { new Vector3(x - hx, y, z - hz), new Vector3(x + hx, y, z - hz), new Vector3(x + hx, y, z + hz), new Vector3(x - hx, y, z + hz),
                                 new Vector3(x - hx, y + sy, z - hz), new Vector3(x + hx, y + sy, z - hz), new Vector3(x + hx, y + sy, z + hz), new Vector3(x - hx, y + sy, z + hz) };
                foreach (var q in c8) { hv.Add(q); hn.Add(Vector3.up); }
                int[] f = { 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0, 4, 7, 6, 4, 6, 5 };
                foreach (int i in f) ix.Add(b + i);
            }
            foreach (var (x, z, r) in amber) { Box(hi0, x, 0, z, .5f, 8, .5f); Box(hi1, x - .6f, 8, z - .6f, 1.2f, .7f, 1.2f); }
            foreach (var (x, z, r) in red) { Box(hi0, x, 0, z, .5f, 6, .5f); Box(hi2, x - .6f, 6, z - .6f, 1.2f, .7f, 1.2f); }
            headMesh.Clear(); headMesh.indexFormat = IndexFormat.UInt32; headMesh.SetVertices(hv); headMesh.SetNormals(hn); headMesh.subMeshCount = 3;
            headMesh.SetTriangles(hi0, 0); headMesh.SetTriangles(hi1, 1); headMesh.SetTriangles(hi2, 2); headMesh.RecalculateBounds();
            heads.GetComponent<MeshRenderer>().sharedMaterials = new[] { runner.Material(Metr0niks.MetroLab.GenBase.Ink.Slate), runner.Material(MetroInk.Sodium), runner.Material(MetroInk.GovRed) };
        }
    }
}
