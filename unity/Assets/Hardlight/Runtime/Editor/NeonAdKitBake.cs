using System.Collections.Generic;
using System.IO;
using System.Linq;
using Hardlight.Runtime.Dressing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hardlight.Runtime
{
    // Neon ads slice 3b-1 (tech-artist bake, study 2026-12-07 sections 4 and 5): bakes a dozen frame pieces of the Neon Ads pack into one vertex-coloured, git-ignored kit
    // asset (Resources/NeonAds/NeonAdKit.asset). The pack stays out of every build: only these meshes ship, no texture, no material of the pack.
    //   piece space: x right across the face, y up, z out of the face; the origin is the middle of the lit quad, on the quad's plane (z 0).
    //   sub0 (steel) is merged to one mesh with the role colour as vertex colour; sub1 (glow strip) keeps only its rect; sub2 (quad) keeps only its rect.
    // Needs `npm run packs:link`. Menu: Hardlight > Build > Bake Neon Ad Kit; batch: -executeMethod Hardlight.Runtime.NeonAdKitBake.Bake.
    public static class NeonAdKitBake
    {
        const string Ads = "Assets/_DLNK/Neon props - Ads/[Prefabs]/";
        const string OutDir = "Assets/Hardlight/Resources/NeonAds", OutPath = OutDir + "/NeonAdKit.asset";

        /// Roles, never the pack's tints: the gunmetal body, a darker steel for poles and trusses, a worn lighter edge. Stored linear, as the Undercity's vertex-colour meshes carry them.
        public static readonly Color Gunmetal = Hex("3a3f48").linear, Dark = Hex("1e2126").linear, Worn = Hex("555c66").linear;
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        struct Src { public string Id, Folder, Prefab; public bool Pole; }
        static readonly Src[] Pieces =
        {
            new Src { Id = NeonAdKit.Vertical, Folder = "Screen Vertical", Prefab = "NeonAds00_ScreenAD06_01 Variant" },
            new Src { Id = NeonAdKit.Wide, Folder = "Screen Wide", Prefab = "NeonAds00_ScreenAD04_01 Variant" },
            new Src { Id = NeonAdKit.Ultra, Folder = "Screen Wide Ultra", Prefab = "NeonAds_UltraWide00" },
            new Src { Id = NeonAdKit.Square, Folder = "Screen Square", Prefab = "NeonAds00_ScreenAD03_01 Variant" },
            new Src { Id = NeonAdKit.CornerV, Folder = "Screen Corner Vertical", Prefab = "NeonAds00_ScreenCornerVertical01 Variant" },
            new Src { Id = NeonAdKit.CornerW, Folder = "Screen Corner Wide", Prefab = null },
            new Src { Id = NeonAdKit.CornerS, Folder = "Screen Corner Square", Prefab = null },
            new Src { Id = "pole0", Folder = "Support Beam Basic", Prefab = "SupportBeam_Basic00", Pole = true },
            new Src { Id = "pole1", Folder = "Support Beam Basic", Prefab = "SupportBeam_Basic01", Pole = true },
            new Src { Id = "pole2", Folder = "Support Beam Basic", Prefab = "SupportBeam_Basic02", Pole = true },
            new Src { Id = "pole3", Folder = "Support Beam Basic", Prefab = "SupportBeam_Basic03", Pole = true },
            new Src { Id = "pole4", Folder = "Support Beam Basic", Prefab = "SupportBeam_Basic04", Pole = true },
        };

        [MenuItem("Hardlight/Build/Bake Neon Ad Kit")]
        public static void Bake()
        {
            if (!Directory.Exists("Assets/_DLNK/Neon props - Ads"))
                throw new System.InvalidOperationException("Neon ads pack not linked: run npm run packs:link, then Hardlight > Build > Bake Neon Ad Kit");
            Directory.CreateDirectory(OutDir);
            var kit = ScriptableObject.CreateInstance<NeonAdKit>();
            var list = new List<NeonAdKit.Piece>();
            foreach (var s in Pieces)
            {
                var path = s.Prefab != null ? Ads + s.Folder + "/" + s.Prefab + ".prefab" : FirstIn(Ads + s.Folder);
                var prefab = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
                if (prefab == null) throw new System.InvalidOperationException("Neon ad kit: piece " + s.Id + " not found in " + s.Folder);
                var p = BakeOne(s, prefab); p.id = s.Id; list.Add(p);
                Debug.Log($"NEONKIT {s.Id}: {path} tris {p.mesh.triangles.Length / 3} size {p.size} quad {p.quad} strip {p.strip} stripZ {p.stripZ} bounds {p.bounds.min}..{p.bounds.max} wings {p.wings} vtx {p.vertexSign}");
            }
            kit.pieces = list.ToArray();
            if (File.Exists(OutPath)) AssetDatabase.DeleteAsset(OutPath);
            AssetDatabase.CreateAsset(kit, OutPath);
            foreach (var p in kit.pieces) AssetDatabase.AddObjectToAsset(p.mesh, kit);
            EditorUtility.SetDirty(kit); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log($"NEONKIT baked {kit.pieces.Length} pieces to {OutPath}");
        }

        static string FirstIn(string dir)
        {
            var g = AssetDatabase.FindAssets("t:Prefab", new[] { dir }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(x => x).FirstOrDefault();
            return g;
        }

        static NeonAdKit.Piece BakeOne(Src s, GameObject prefab)
        {
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); tmp.transform.localScale = Vector3.one;
            var skip = new HashSet<Renderer>();   // LOD0 only (as SoUndercity.Baked)
            foreach (var lg in tmp.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = lg.GetLODs();
                for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) skip.Add(r);
            }
            var steel = new List<CombineInstance>(); Bounds? strip = null, quad = null; var quadVerts = new List<Vector3>();
            foreach (var mf in tmp.GetComponentsInChildren<MeshFilter>(false))
            {
                var r = mf.GetComponent<MeshRenderer>();
                if (!r || !r.enabled || skip.Contains(r) || !mf.sharedMesh) continue;
                var m = mf.sharedMesh; var M = mf.transform.localToWorldMatrix; var verts = m.vertices;
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    if (s.Pole || sm == 0) { steel.Add(new CombineInstance { mesh = m, subMeshIndex = sm, transform = M }); continue; }
                    foreach (int i in m.GetIndices(sm))
                    {
                        var v = M.MultiplyPoint3x4(verts[i]);
                        if (sm == 1) { strip = strip.HasValue ? Grow(strip.Value, v) : new Bounds(v, Vector3.zero); }
                        else if (sm == 2) { quad = quad.HasValue ? Grow(quad.Value, v) : new Bounds(v, Vector3.zero); quadVerts.Add(v); }
                    }
                }
            }
            var merged = new Mesh { indexFormat = IndexFormat.UInt32 };
            merged.CombineMeshes(steel.ToArray(), true, true);
            Object.DestroyImmediate(tmp);
            var vs = merged.vertices; var nrm = merged.normals; var piece = new NeonAdKit.Piece();
            Vector3 steelC = merged.bounds.center;
            Matrix4x4 R = Matrix4x4.identity; Vector3 origin; Rect quadRect = default, stripRect = default; float stripZ = 0f, quadZ = 0f;
            if (s.Pole)
            {   // a beam or truss: the middle of its foot is the origin, y up
                var b = merged.bounds; origin = new Vector3(b.center.x, b.min.y, b.center.z);
            }
            else if (quad.Value.size.x > 0.5f && quad.Value.size.z > 0.5f)
            {   // a corner wrap: an L in plan. The empty corner of the bounds is the inside; the opposite one is the vertex. Rotate it to (+x, +z), origin on the vertex line, y at the quad's middle.
                var q = quad.Value; float best = -1f; int vxs = 1, vzs = 1;
                for (int cx = -1; cx <= 1; cx += 2)
                    for (int cz = -1; cz <= 1; cz += 2)
                    {
                        var c = new Vector3(q.center.x + cx * q.extents.x, q.center.y, q.center.z + cz * q.extents.z); float nearest = float.MaxValue;
                        foreach (var v in quadVerts) nearest = Mathf.Min(nearest, new Vector2(v.x - c.x, v.z - c.z).magnitude);
                        if (nearest > best) { best = nearest; vxs = -cx; vzs = -cz; }   // the corner farthest from any quad vertex is the empty one; the vertex is opposite
                    }
                int quarter = vxs > 0 && vzs > 0 ? 0 : vxs < 0 && vzs > 0 ? 1 : vxs < 0 && vzs < 0 ? 2 : 3;
                R = Matrix4x4.Rotate(Quaternion.Euler(0f, 90f * quarter, 0f));   // checked below: the vertex lands on (+,+)
                var vc = R.MultiplyPoint3x4(new Vector3(q.center.x + vxs * q.extents.x, 0f, q.center.z + vzs * q.extents.z));
                origin = new Vector3(vc.x, q.center.y, vc.z);
                float w = q.size.x, h = q.size.y;
                quadRect = new Rect(-w, -h * 0.5f, w, h);   // wing A in canonical form: runs from the vertex toward -x, faces +z
                piece.wings = 2; piece.vertexSign = new Vector2(vxs, vzs);
            }
            else
            {   // a flat screen: the quad's thin axis is x in the pack; the face looks away from the frame's body. Rotate it so the face looks +z, right is +x.
                var q = quad.Value; bool out_ = q.center.x > steelC.x;   // the quad sits on the outward side of the body
                R = Matrix4x4.Rotate(Quaternion.Euler(0f, out_ ? -90f : 90f, 0f));
                var qc = R.MultiplyPoint3x4(q.center); origin = qc;
                quadRect = new Rect(-q.size.z * 0.5f, -q.size.y * 0.5f, q.size.z, q.size.y);
                if (strip.HasValue) { var sb = strip.Value; var sc = R.MultiplyPoint3x4(sb.center); stripRect = new Rect(-sb.size.z * 0.5f, -sb.size.y * 0.5f, sb.size.z, sb.size.y); stripZ = sc.z - origin.z; }
                piece.wings = 1;
            }
            var cols = new Color[vs.Length];
            for (int i = 0; i < vs.Length; i++)
            {
                vs[i] = R.MultiplyPoint3x4(vs[i]) - origin;
                var n = nrm.Length == vs.Length ? R.MultiplyVector(nrm[i]) : Vector3.zero;
                cols[i] = s.Pole ? Dark : (Mathf.Abs(n.z) > 0.7f || Mathf.Abs(n.x) > 0.7f ? Gunmetal : Worn);
            }
            merged.vertices = vs; merged.colors = cols; merged.uv = null; merged.uv2 = null; merged.normals = null;
            merged.RecalculateNormals(); merged.RecalculateBounds(); merged.name = "neonad_" + s.Id;
            piece.mesh = merged; piece.size = merged.bounds.size; piece.quad = quadRect; piece.quadZ = quadZ; piece.strip = stripRect; piece.stripZ = stripZ;
            piece.bounds = merged.bounds;
            return piece;
        }

        static Bounds Grow(Bounds a, Vector3 v) { a.Encapsulate(v); return a; }
    }
}
