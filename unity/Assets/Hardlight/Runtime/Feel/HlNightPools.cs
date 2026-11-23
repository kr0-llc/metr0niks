using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Undercity look swarm S3 (kr0 2026-11-23): light pooling on wet streets. One soft additive ground quad under and in front of every lit sign,
    // shop front and screen, in the sign's own colour (the existing Hardlight/NeonHalo material: brightest at the middle, gone at the rim), all in
    // ONE mesh and one draw. It is a pooled decal, not a light: no shadows, no light budget, no collision, nothing the sim reads. The 12 real spill
    // lights and the dressing's small puddles (UndercityDressing) stay; this adds the wide soft pool a wet street throws back. Undercity at night
    // only (HlLook builds it there); its level follows the sign schedule (HlDayNight.Signs). Pure placement (PlaceQuad) so EditMode can test it.
    public sealed class HlNightPools : MonoBehaviour
    {
        /// Quad sizes: across the street front (sign width plus Pad, clamped) and out from the wall (the street's free run, clamped).
        public const float MinAcross = 5f, MaxAcross = 9f, Pad = 3f, MinOut = 4f, MaxOut = 7f, Lift = 0.05f;
        /// Brightness of a pool in the sign's colour (additive, before the halo falloff), and the most signs pooled.
        public const float Gain = 1.0f, ScreenGain = 1.15f, CellSize = 6, MinSat = 0.8f;
        public const int MaxPools = 6000;
        /// A sign higher than this over its floor throws no ground pool (its light falls on a wall or a roof, not the street).
        public const float MaxHeight = 13f;

        Mesh mesh; Material mat; MeshRenderer mr; MeshFilter mf;
        HlDressing built; int builtCount = -1; float level;
        public int Quads { get; private set; }
        public float Level => level;
        public bool Shown => mr != null && mr.enabled;

        /// The quad for one lit item: centre, the along-wall axis and size (across, out). Null when the pool would hang off the street.
        public static bool PlaceQuad(in HlDressing.Item it, float groundY, int free, out Vector3 centre, out Vector3 along, out Vector2 size)
        {
            centre = default; along = default; size = default;
            if (it.Hidden || it.Pos.y - groundY > MaxHeight || free < 3) return false;
            var n = HlDressing.Outward(it.Dir);
            along = new Vector3(-n.z, 0f, n.x);
            bool blade = it.Kind == HlDressing.Kind.BladeSign;
            float w = blade ? it.Size.z : it.Size.x;
            float across = Mathf.Clamp(w + Pad, MinAcross, MaxAcross);
            float outw = Mathf.Min(Mathf.Clamp(free - 0.5f, MinOut, MaxOut), free - 0.5f);
            if (outw < 3f) return false;
            float face = (blade ? 0f : it.Size.z * 0.5f) + 0.2f;
            centre = new Vector3(it.Pos.x, groundY + Lift, it.Pos.z) + n * (face + outw * 0.5f);
            size = new Vector2(across, outw);
            return true;
        }

        /// A pool keeps its sign's hue at full value and at least MinSat saturation: a pale sign would pool grey, and the exposure and LUT would take it to slate.
        public static Color Saturate(Color sign)
        {
            Color.RGBToHSV(sign, out float h, out float sat, out _);
            var c = Color.HSVToRGB(h, Mathf.Max(sat, MinSat), 1f); c.a = 1f; return c;
        }

        void Awake()
        {
            mf = gameObject.AddComponent<MeshFilter>(); mr = gameObject.AddComponent<MeshRenderer>();
            mat = new Material(HlShaderRefs.Find("Hardlight/NeonHalo")) { name = "hl night pools" }; mat.SetFloat("_Intensity", 0f);
            mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.enabled = false;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

        System.Func<HlDressing> source; System.Func<Hardlight.Gen.VoxelGrid> gridSource;
        public void Init(System.Func<HlDressing> dressing, System.Func<Hardlight.Gen.VoxelGrid> grid) { source = dressing; gridSource = grid; }

        /// HlLook, every time the blend moves: on at night in the Undercity, the level follows the sign schedule.
        public void SetBlend(float t, bool on) { level = on ? HlDayNight.Signs(t) : 0f; Refresh(); }

        void LateUpdate() { if (level > 0.001f) Refresh(); }

        void Refresh()
        {
            if (mr == null) return;
            var d = level > 0.001f && source != null ? source() : null;
            if (d != null && (d != built || d.Items.Count != builtCount)) Rebuild(d, gridSource != null ? gridSource() : null);
            mr.enabled = d != null && Quads > 0;
            if (mr.enabled) mat.SetFloat("_Intensity", level);
        }

        void Rebuild(HlDressing d, Hardlight.Gen.VoxelGrid grid)
        {
            built = d; builtCount = d.Items.Count;
            var verts = new List<Vector3>(); var cols = new List<Color>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            int n = 0; taken.Clear();
            Add(d.Items, false, grid, verts, cols, uvs, tris, ref n);
            Add(d.SpillCandidates, true, grid, verts, cols, uvs, tris, ref n);
            Quads = n;
            if (mesh == null) { mesh = new Mesh { name = "hl night pools", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mf.sharedMesh = mesh; }
            mesh.Clear(); mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
        }

        static readonly HashSet<long> taken = new HashSet<long>();   // one pool per CellSize x CellSize cell of street: stacked pools of three colours read as a pastel smear
        static void Add(List<HlDressing.Item> items, bool candidates, Hardlight.Gen.VoxelGrid grid, List<Vector3> v, List<Color> c, List<Vector2> uv, List<int> t, ref int n)
        {
            if (items == null) return;
            for (int i = 0; i < items.Count && n < MaxPools; i++)
            {
                var it = items[i];
                if (!candidates && !(HlNeonSpill.IsSign(it.Kind) && !it.State)) continue;   // the lit signs; the candidates list adds the lit board faces
                if (candidates && HlNeonSpill.IsSign(it.Kind)) continue;                       // (its signs are already in Items)
                if (it.State) continue;                                                        // State things take no crew or sign pool
                float gy = it.Cy; int free = 8;
                if (grid != null)
                {
                    // the street under the sign: down the column two metres out from its wall to the first solid cell (Item.Cy is the wall cell, not the floor)
                    var o = HlDressing.Outward(it.Dir); int gx = it.Cx + (int)o.x * 2, gz = it.Cz + (int)o.z * 2, yy = it.Cy;
                    while (yy > 0 && grid.Get(gx, yy, gz) == 0) yy--;
                    if (it.Cy - yy > 20) continue;
                    gy = yy + 1;
                    free = HlDressing.FreeRun(grid, it.Cx, yy + 1, it.Cz, it.Dir, 14);
                }
                if (!PlaceQuad(it, gy, free, out var ctr, out var along, out var size)) continue;
                long key = ((long)Mathf.FloorToInt(ctr.x / CellSize) << 32) ^ (uint)(Mathf.FloorToInt(ctr.z / CellSize) * 64 + Mathf.RoundToInt(gy / 4f));
                if (!taken.Add(key)) continue;
                var outw = HlDressing.Outward(it.Dir);
                var col = Saturate(HlNeonMath.SpillColour(it.Colour)) * (candidates || it.Ad ? ScreenGain : Gain); col.a = (i % 97) / 97f;
                int b = v.Count; var hx = along * (size.x * 0.5f); var hz = outw * (size.y * 0.5f);
                v.Add(ctr - hx - hz); v.Add(ctr + hx - hz); v.Add(ctr + hx + hz); v.Add(ctr - hx + hz);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                for (int k = 0; k < 4; k++) c.Add(col);
                t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2);
                n++;
            }
        }
    }
}
