// SailOut Foundry v2, round 5 (kr0 2026-12-07: "use the floors from the industry asset pack"): the pack's Ground pieces pave the level. Each piece is a terraced
// concrete block (Ground_05: 215 x 51.5 m, flat and marked for 145 m, then steps, a trench and a 5 m lip). At build time the flat windows of its top face are cut
// out (plane clip: the triangles whose centroid lies in the window and whose corners all lie on the top face) into tile meshes saved beside the built level
// (FoundryV2Mats, gitignored: derived from the pack, never committed), then laid on a grid over the play area with a varied window and a half turn so the
// painted bays, drains and joints do not repeat. The walk stays on the flat generated ground collider under the tiles (no collider of their own), so posts and
// drain covers never snag a mech or the boss. Layout switch: floors.pave (tools/maps/foundry_v2_compose.py).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace SailOut.Foundry
{
    public static partial class FoundryBuilder
    {
        [Serializable] class LFloors { public bool pave; public float cell; public LRect[] rects; public LRect[] skip; }
        [Serializable] class LRect { public float x0, z0, x1, z1; }
        [Serializable] class LFloorsHost { public LFloors floors; }

        public const float FloorTop = 0.03f;   // the tiles' top face: over the generated ground (0), under the hazards' discs and stripes (0.05 and up)
        class FloorTile { public Mesh Mesh; public Material[] Mats; public Vector2 Size; public string Name; }

        // one vertex while clipping: position, normal, uv
        struct CV { public Vector3 P, N; public Vector2 U; }
        static CV Lerp(CV a, CV b, float t) => new CV { P = Vector3.Lerp(a.P, b.P, t), N = Vector3.Lerp(a.N, b.N, t).normalized, U = Vector2.Lerp(a.U, b.U, t) };
        // clips a convex polygon to the half space keep(p) >= 0, where d(p) is a signed distance along one axis
        static List<CV> ClipPoly(List<CV> poly, Func<Vector3, float> d)
        {
            var o = new List<CV>(poly.Count + 2);
            for (int i = 0; i < poly.Count; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Count]; float da = d(a.P), db = d(b.P);
                if (da >= 0f) o.Add(a);
                if ((da >= 0f) != (db >= 0f)) o.Add(Lerp(a, b, da / (da - db)));
            }
            return o;
        }

        // the flat windows of one Ground piece's top face, `w` long along its long axis, the full width across: every triangle of the top face and of what stands on
        // it is clipped at the window's two edges (a true plane clip: the top face is a few long triangles), and a window is kept when at least 90 % of it is top face
        public static float FlatMin = 0.8f, MaxRise = 1.6f;   // a window is a tile when this share of it is top face and nothing on it stands taller than this
        public static readonly List<string> CutLog = new List<string>();
        static List<FloorTile> CutTiles(string piece, float w)
        {
            var tiles = new List<FloorTile>();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_IndustrialZone/Meshes/HERO_Ground_Assts_2K/" + piece + ".fbx"); if (!go) return tiles;
            var mf = go.GetComponentInChildren<MeshFilter>(true); var mr = mf.GetComponent<MeshRenderer>(); var src = mf.sharedMesh;
            var M = mf.transform.localToWorldMatrix; var v = src.vertices.Select(p => M.MultiplyPoint3x4(p)).ToArray();
            var nrm = src.normals.Select(n => M.MultiplyVector(n).normalized).ToArray(); var uv = src.uv.Length > 0 ? src.uv : new Vector2[v.Length];
            var b = new Bounds(v[0], Vector3.zero); foreach (var p in v) b.Encapsulate(p);
            bool alongX = b.size.x >= b.size.z; float len = alongX ? b.size.x : b.size.z, wid = alongX ? b.size.z : b.size.x, lo = alongX ? b.min.x : b.min.z;
            Func<Vector3, float> A = p => alongX ? p.x : p.z;
            // the top face's height: the height with the most up-facing area (faces whose normals point up)
            var hist = new Dictionary<int, float>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var a = v[t[i]]; var c1 = v[t[i + 1]]; var c2 = v[t[i + 2]]; var fn = (nrm[t[i]] + nrm[t[i + 1]] + nrm[t[i + 2]]).normalized;
                    if (fn.y < 0.95f) continue; float area = Vector3.Cross(c1 - a, c2 - a).magnitude * 0.5f; int k = Mathf.RoundToInt((a.y + c1.y + c2.y) / 3f * 5f);
                    hist[k] = (hist.TryGetValue(k, out var q) ? q : 0f) + area;
                }
            }
            int bin = hist.OrderByDescending(kv => kv.Value).First().Key; float sumH = 0f, sumA = 0f;   // the exact height: area-weighted over the winning 0.2 m bin
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var a = v[t[i]]; var c1 = v[t[i + 1]]; var c2 = v[t[i + 2]]; var fn = (nrm[t[i]] + nrm[t[i + 1]] + nrm[t[i + 2]]).normalized; float h = (a.y + c1.y + c2.y) / 3f;
                    if (fn.y < 0.95f || Mathf.RoundToInt(h * 5f) != bin) continue; float area = Vector3.Cross(c1 - a, c2 - a).magnitude * 0.5f; sumH += h * area; sumA += area;
                }
            }
            float top = sumA > 0f ? sumH / sumA : bin / 5f;
            for (float x0 = lo; x0 + w <= lo + len + 0.01f; x0 += w / 3f)   // windows slid in thirds: more distinct tiles from the one flat run
            {
                float x1 = x0 + w;
                var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>(); var subs = new List<List<int>>(); float flat = 0f;
                for (int s = 0; s < src.subMeshCount; s++)
                {
                    var t = src.GetTriangles(s); var keep = new List<int>();
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        var a = v[t[i]]; var c1 = v[t[i + 1]]; var c2 = v[t[i + 2]];
                        if (Mathf.Min(a.y, Mathf.Min(c1.y, c2.y)) < top - 0.35f) continue;                       // the top face and what stands on it only
                        if (Mathf.Max(A(a), Mathf.Max(A(c1), A(c2))) < x0 || Mathf.Min(A(a), Mathf.Min(A(c1), A(c2))) > x1) continue;
                        var poly = new List<CV> { new CV { P = a, N = nrm[t[i]], U = uv[t[i]] }, new CV { P = c1, N = nrm[t[i + 1]], U = uv[t[i + 1]] }, new CV { P = c2, N = nrm[t[i + 2]], U = uv[t[i + 2]] } };
                        poly = ClipPoly(poly, p => A(p) - x0); if (poly.Count < 3) continue;
                        poly = ClipPoly(poly, p => x1 - A(p)); if (poly.Count < 3) continue;
                        bool isTop = poly.All(q => Mathf.Abs(q.P.y - top) < 0.12f) && (poly[0].N + poly[1].N + poly[2].N).y > 2.85f;
                        int b0 = verts.Count; foreach (var q in poly) { verts.Add(q.P); norms.Add(q.N); uvs.Add(q.U); }
                        for (int k = 1; k + 1 < poly.Count; k++)
                        {
                            keep.Add(b0); keep.Add(b0 + k); keep.Add(b0 + k + 1);
                            if (isTop) flat += Vector3.Cross(poly[k].P - poly[0].P, poly[k + 1].P - poly[0].P).magnitude * 0.5f;
                        }
                    }
                    subs.Add(keep);
                }
                CutLog.Add($"{piece} window {x0 - lo:0}-{x1 - lo:0}: {flat / (w * wid) * 100f:0} % top face, max rise {verts.Select(q => q.y - top).DefaultIfEmpty(0f).Max():0.0} m");
                if (flat < FlatMin * w * wid || verts.Any(q => q.y - top > MaxRise)) continue;   // a step, ramp, trench or lip in this window: not a floor tile
                var centre = alongX ? new Vector3(x0 + w * 0.5f, top, b.center.z) : new Vector3(b.center.x, top, x0 + w * 0.5f);
                for (int i = 0; i < verts.Count; i++) { var p = verts[i] - centre; verts[i] = alongX ? p : new Vector3(p.z, p.y, -p.x); norms[i] = alongX ? norms[i] : new Vector3(norms[i].z, norms[i].y, -norms[i].x); }
                var used = Enumerable.Range(0, subs.Count).Where(s => subs[s].Count > 0).ToList();   // only the materials this window uses: an empty slot still costs a draw
                var mesh = new Mesh { name = $"FloorTile_{piece}_{tiles.Count}", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs); mesh.subMeshCount = used.Count;
                for (int k = 0; k < used.Count; k++) mesh.SetTriangles(subs[used[k]], k, false);
                mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.Optimize();
                AssetDatabase.CreateAsset(mesh, MatDir + "/" + mesh.name + ".asset");
                tiles.Add(new FloorTile { Mesh = mesh, Mats = used.Select(k => mr.sharedMaterials[k]).ToArray(), Size = new Vector2(w, wid), Name = mesh.name });
            }
            return tiles;
        }

        // the paving: a grid of tiles over the layout's floors.areas (x0, z0, x1, z1), skipping floors.skip (the slag pit); returns the note with the paved share
        static string BuildFloors(string json, Transform parent, out float pavedShare)
        {
            pavedShare = 0f;
            var f = JsonUtility.FromJson<LFloorsHost>(json).floors;
            if (f == null || !f.pave || f.rects == null) return "pack floors off";
            foreach (var m in AssetDatabase.FindAssets("t:Mesh", new[] { MatDir }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.Contains("FloorTile_")).ToList()) AssetDatabase.DeleteAsset(m);
            float cell = f.cell > 0f ? f.cell : 36f;
            var tiles = CutTiles("Ground_05", cell);
            if (tiles.Count == 0) return "pack floors: no flat window found in Ground_05";
            var rng = new System.Random(20261207); int n = 0; long tris = 0; float paved = 0f, total = 0f;
            foreach (var r in f.rects)
            {
                var th = tiles[0].Size;
                for (float x = r.x0; x < r.x1 - 0.5f; x += th.x)
                    for (float z = r.z0; z < r.z1 - 0.5f; z += th.y)
                    {
                        float cx = x + th.x * 0.5f, cz = z + th.y * 0.5f;
                        total += th.x * th.y;
                        if (f.skip != null && f.skip.Any(k => cx > k.x0 && cx < k.x1 && cz > k.z0 && cz < k.z1)) continue;
                        var t = tiles[rng.Next(tiles.Count)]; bool turn = rng.Next(2) == 1;
                        var go = new GameObject("floor tile " + n); go.transform.SetParent(parent);
                        go.transform.SetPositionAndRotation(new Vector3(cx, FloorTop, cz), Quaternion.Euler(0f, turn ? 180f : 0f, 0f));
                        go.AddComponent<MeshFilter>().sharedMesh = t.Mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = t.Mats; mr.shadowCastingMode = ShadowCastingMode.Off;
                        n++; tris += t.Mesh.triangles.Length / 3; paved += th.x * th.y;
                    }
            }
            pavedShare = total > 0f ? paved / total : 0f;
            return $"pack floors: {tiles.Count} flat windows cut from Ground_05 ({string.Join("/", tiles.Select(t => (t.Mesh.triangles.Length / 3 / 1000f).ToString("0.0") + "k"))} tris), {n} tiles laid ({tris / 1000000f:0.0} M tris, {tiles.Average(t => t.Mats.Length):0.0} materials a tile), {pavedShare * 100f:0} % of the floor areas paved";
        }
    }
}
