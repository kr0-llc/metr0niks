using System.Collections.Generic;
using Metr0niks.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metr0niks
{
    // Draws the voxel city: one mesh per 8x8 column chunk, rebuilt when the sim touches it, plus a mesh per
    // falling cluster. Faces between two solid cells are culled; each face carries 0..1 UVs for the edge lines,
    // and vertex alpha 0 marks glowing cells (lit windows, lamps).
    public sealed class WorldView : MonoBehaviour
    {
        World world;
        Material mat;
        MeshFilter[] chunkMeshes;
        readonly Dictionary<int, GameObject> clusters = new Dictionary<int, GameObject>();
        GameObject ground;
        public float VoxelScale = 1;   // 1 = full cubes; < 1 shrinks each cell (a look option)
        // Grime Micro: faces also carry the cell's damage and which of their edges are exposed (uv1), for the shader lattice
        public bool Micro;
        // measurement hook: milliseconds of every chunk rebuild while Record is on
        public bool Record;
        public readonly List<float> RebuildMs = new List<float>();

        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Vector3> norms = new List<Vector3>();
        readonly List<Color32> cols = new List<Color32>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Vector2> uvs1 = new List<Vector2>();
        readonly List<int> tris = new List<int>();

        public void Init(World w, Material material, Material groundMat)
        {
            foreach (Transform c in transform) Destroy(c.gameObject);
            clusters.Clear();
            world = w; mat = material;
            chunkMeshes = new MeshFilter[w.RcW * w.RcD];
            for (int i = 0; i < chunkMeshes.Length; i++)
            {
                var go = new GameObject("chunk " + i);
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.On;
                mf.sharedMesh = new Mesh { name = "chunk " + i, indexFormat = IndexFormat.UInt32 };
                chunkMeshes[i] = mf;
                w.RenderDirty[i] = true;
            }
            ground = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ground.name = "street";
            Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(transform, false);
            ground.GetComponent<MeshFilter>().sharedMesh = GroundMesh(w.W, w.D);
            ground.transform.localRotation = Quaternion.identity;
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
        }

        Mesh GroundMesh(int W, int D)
        {
            // one quad per 4x4 tile so the edge band draws a street grid
            var m = new Mesh { name = "street", indexFormat = IndexFormat.UInt32 };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int S = 4;
            for (int y = 0; y < D; y += S)
                for (int x = 0; x < W; x += S)
                {
                    int b = v.Count;
                    bool lane = y >= MapGen.DeckY0 && y <= MapGen.DeckY1;
                    byte g = (byte)(lane ? 78 : 92 + (World.Hash(x, y, 7) * 10));
                    var col = new Color32(g, g, (byte)(g + 4), 255);
                    v.Add(Coords.U(x, y, 0)); v.Add(Coords.U(x + S, y, 0)); v.Add(Coords.U(x + S, y + S, 0)); v.Add(Coords.U(x, y + S, 0));
                    for (int k = 0; k < 4; k++) { n.Add(Vector3.up); c.Add(col); }
                    uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                    t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                }
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        public void SetMaterial(Material material, Material groundMat)
        {
            mat = material;
            foreach (var mf in chunkMeshes) mf.GetComponent<MeshRenderer>().sharedMaterial = mat;
            foreach (var c in clusters.Values) c.GetComponent<MeshRenderer>().sharedMaterial = mat;
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
        }

        public void MarkAllDirty() { for (int i = 0; i < world.RenderDirty.Length; i++) world.RenderDirty[i] = true; }

        public void Tick()
        {
            int budget = 12;
            for (int i = 0; i < world.RenderDirty.Length && budget > 0; i++)
            {
                if (!world.RenderDirty[i]) continue;
                world.RenderDirty[i] = false; budget--;
                if (Record) { var sw = System.Diagnostics.Stopwatch.StartNew(); Rebuild(i); RebuildMs.Add((float)sw.Elapsed.TotalMilliseconds); }
                else Rebuild(i);
            }
            // falling pieces
            var live = new HashSet<int>();
            foreach (var c in world.Clusters)
            {
                live.Add(c.Id);
                if (!clusters.TryGetValue(c.Id, out var go)) { go = ClusterObject(c); clusters[c.Id] = go; }
                float shake = c.Creak > 0 ? Mathf.Sin(Time.time * 60) * .04f : 0;
                go.transform.localPosition = new Vector3(shake, c.Off, 0);
            }
            var dead = new List<int>();
            foreach (var kv in clusters) if (!live.Contains(kv.Key)) dead.Add(kv.Key);
            foreach (int id in dead) { Destroy(clusters[id]); clusters.Remove(id); }
        }

        void Rebuild(int rc)
        {
            int rx = rc % world.RcW, ry = rc / world.RcW;
            Begin();
            for (int z = 0; z < world.H; z++)
                for (int y = ry * World.RC; y < Mathf.Min(world.D, ry * World.RC + World.RC); y++)
                    for (int x = rx * World.RC; x < Mathf.Min(world.W, rx * World.RC + World.RC); x++)
                    {
                        int i = world.Vi(x, y, z); int m = world.Vox[i];
                        if (m == 0) continue;
                        AddCell(x, y, z, world.Color[i], World.Glows((Mat)m), world.Dmg[i] / World.MatHp[m], (a, b, c) => world.Get(a, b, c) != 0);
                    }
            End(chunkMeshes[rc].sharedMesh);
        }

        GameObject ClusterObject(Cluster c)
        {
            var set = new HashSet<long>();
            foreach (var v in c.Voxels) set.Add(Key(v.X, v.Y, v.Z));
            Begin();
            foreach (var v in c.Voxels) AddCell(v.X, v.Y, v.Z, v.Color, v.Glow, 0, (a, b, z) => set.Contains(Key(a, b, z)));
            var go = new GameObject("falling " + c.Id);
            go.transform.SetParent(transform, false);
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            End(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static long Key(int x, int y, int z) => ((long)z << 32) | ((long)y << 16) | (uint)x;

        void Begin() { verts.Clear(); norms.Clear(); cols.Clear(); uvs.Clear(); uvs1.Clear(); tris.Clear(); }
        void End(Mesh m)
        {
            m.Clear();
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(cols); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            if (Micro) m.SetUVs(1, uvs1);
            m.RecalculateBounds();
        }

        // Unity-space face directions for sim neighbours: +x, -x, +z(up), -z, -y(sim south is unity -z)...
        static readonly Vector3[] Dir = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        static readonly int[,] SimN = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 0, 1 }, { 0, 0, -1 }, { 0, -1, 0 }, { 0, 1, 0 } };

        // Face f's in-plane neighbours as indexes into Dir (Dir pairs are opposites, so -u is index ^ 1)
        static readonly int[] FaceUI = { 2, 4, 4, 0, 0, 2 }, FaceVI = { 4, 2, 0, 4, 2, 0 };

        void AddCell(int x, int y, int z, uint rgb, bool glow, float dmg, System.Func<int, int, int, bool> solid)
        {
            // unity origin of the cell: (x, z, -y-1); size 1
            float s = VoxelScale, pad = (1 - s) * .5f;
            var o = new Vector3(x + pad, z + pad * (z == 0 ? 0 : 1), -y - 1 + pad);
            var col = Coords.C(rgb);
            if (dmg > 0) col = Color.Lerp(col, new Color(.15f, .13f, .12f), Mathf.Clamp01(dmg) * .6f);
            col.a = glow ? 0 : 1;
            Color32 c32 = col;
            // the six neighbours, asked once: they decide which faces show and, for Micro, which face edges are exposed
            bool micro = Micro;
            if (micro) for (int k = 0; k < 6; k++) nb[k] = solid(x + SimN[k, 0], y + SimN[k, 1], z + SimN[k, 2]);
            for (int f = 0; f < 6; f++)
            {
                if (s >= .999f && (micro ? nb[f] : solid(x + SimN[f, 0], y + SimN[f, 1], z + SimN[f, 2]))) continue;
                if (f == 3 && z == 0) continue;   // never draw the underside of the street layer
                Vector2 aux = default;
                if (micro)
                {
                    // bit 0: -u side exposed, 1: +u, 2: -v, 3: +v (a convex edge: the in-plane neighbour is empty)
                    int ui = FaceUI[f], vi = FaceVI[f], mask = 0;
                    if (!nb[ui ^ 1]) mask |= 1;
                    if (!nb[ui]) mask |= 2;
                    if (!nb[vi ^ 1]) mask |= 4;
                    if (!nb[vi]) mask |= 8;
                    aux = new Vector2(Mathf.Clamp01(dmg), mask);
                }
                Face(o, s, Dir[f], c32, aux);
            }
        }
        readonly bool[] nb = new bool[6];

        void Face(Vector3 o, float s, Vector3 n, Color32 c, Vector2 aux)
        {
            Vector3 u, v, p = o;
            if (n == Vector3.right) { u = Vector3.up; v = Vector3.forward; p += Vector3.right * s; }
            else if (n == Vector3.left) { u = Vector3.forward; v = Vector3.up; }
            else if (n == Vector3.up) { u = Vector3.forward; v = Vector3.right; p += Vector3.up * s; }
            else if (n == Vector3.down) { u = Vector3.right; v = Vector3.forward; }
            else if (n == Vector3.forward) { u = Vector3.right; v = Vector3.up; p += Vector3.forward * s; }
            else { u = Vector3.up; v = Vector3.right; }
            u *= s; v *= s;
            int b = verts.Count;
            verts.Add(p); verts.Add(p + u); verts.Add(p + u + v); verts.Add(p + v);
            for (int k = 0; k < 4; k++) { norms.Add(n); cols.Add(c); }
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
            if (Micro) { uvs1.Add(aux); uvs1.Add(aux); uvs1.Add(aux); uvs1.Add(aux); }
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }
    }
}
