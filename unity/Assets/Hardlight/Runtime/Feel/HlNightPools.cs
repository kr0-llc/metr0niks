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
        public const float Gain = 1.0f, ScreenGain = 1.15f, CellSize = 6, MinSat = 0.8f, OuterStep = 0.34f, InnerStep = 0.55f, LampRadius = 3.6f;
        public static readonly Color Sodium = new Color(1f, 0.62f, 0.24f), WarmWhite = new Color(1f, 0.82f, 0.55f), Teal = new Color(0.22f, 0.85f, 0.8f);
        public const int MaxPools = 6000;
        /// A sign higher than this over its floor throws no ground pool (its light falls on a wall or a roof, not the street).
        public const float MaxHeight = 13f;

        Mesh mesh; Material mat; MeshRenderer mr; MeshFilter mf;
        HlDressing built; int builtCount = -1, builtLamps = -1, builtUc = -1; float level;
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

        /// What a pool takes from a sign's colour (kr0 2026-11-23, lead steer: the night is sodium and teal, pink and violet are the Krew's): a warm
        /// sign (red, orange, amber, yellow) its own hue at full value; a white one warm white; a cyan or teal one teal; green falls to sodium; pink,
        /// magenta and violet cast no pool (strength 0). Pure.
        public static Color Policy(Color sign, out float strength)
        {
            Color.RGBToHSV(sign, out float h, out float sat, out float v); float deg = h * 360f; strength = 1f;
            if (sat < 0.25f) return WarmWhite;
            if (deg < 65f || deg >= 345f) return Saturate(sign);
            if (deg >= 165f && deg <= 205f) { strength = 0.6f; return Teal; }
            if (deg > 205f) { strength = 0f; return sign; }
            strength = 0.8f; return Sodium;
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

        System.Func<HlDressing> source; System.Func<Hardlight.Gen.VoxelGrid> gridSource; System.Func<IReadOnlyList<HlWeather.Lamp>> lampSource;
        public void Init(System.Func<HlDressing> dressing, System.Func<Hardlight.Gen.VoxelGrid> grid, System.Func<IReadOnlyList<HlWeather.Lamp>> lamps = null) { source = dressing; gridSource = grid; lampSource = lamps; }

        /// HlLook, every time the blend moves: on at night in the Undercity, the level follows the sign schedule.
        public void SetBlend(float t, bool on) { level = on ? HlDayNight.Signs(t) : 0f; Refresh(); }

        void LateUpdate() { if (level > 0.001f) Refresh(); }

        void Refresh()
        {
            if (mr == null) return;
            var d = level > 0.001f && source != null ? source() : null;
            if (d != null && (d != built || d.Items.Count != builtCount || d.Uc.Count != builtUc || (lampSource != null && lampSource().Count != builtLamps))) Rebuild(d, gridSource != null ? gridSource() : null);
            mr.enabled = d != null && Quads > 0;
            if (mr.enabled) mat.SetFloat("_Intensity", level);
        }

        void Rebuild(HlDressing d, Hardlight.Gen.VoxelGrid grid)
        {
            built = d; builtCount = d.Items.Count; builtLamps = lampSource != null ? lampSource().Count : 0; builtUc = d.Uc.Count;
            var b = new Buf(); taken.Clear();
            AddItems(d.Items, false, grid, b);
            AddItems(d.SpillCandidates, true, grid, b);
            // every lit shop front lays a warm pool in front of its window
            foreach (var p in d.Uc)
            {
                if (p.Shape != UcShape.MouthGlow || b.N >= MaxPools) continue;
                int free = grid != null ? HlDressing.FreeRun(grid, p.Cx, (int)p.Floor, p.Cz, p.Dir, 12) : 8;
                if (free < 3) continue;
                var n = HlDressing.Outward(p.Dir); var along = new Vector3(-n.z, 0f, n.x);
                float outw = Mathf.Min(5.5f, free - 0.5f); if (outw < 3f) continue;
                var ctr = new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * (0.4f + outw * 0.5f);
                long key = Key(ctr, p.Floor); if (!taken.Add(key)) continue;
                b.Pool(ctr, along, n, Mathf.Max(3.6f, p.Size.x * 1.3f) * 0.5f, outw * 0.5f, Sodium, (byte)(b.N * 7));
                // two long reflection streaks of the window on the wet street, reaching out from it (crisp, white-warm)
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    b.Streak(new Vector3(p.Pos.x, p.Floor + Lift + 0.006f, p.Pos.z) + n * (0.4f + outw * 0.75f) + along * (sgn * Mathf.Max(1.2f, p.Size.x * 0.28f)), n, along, outw * 0.75f, 0.28f, WarmWhite * 0.5f);
            }
            // and every lamp head, a round pool under it
            if (lampSource != null)
                foreach (var l in lampSource())
                {
                    if (b.N >= MaxPools) break;
                    var ctr = new Vector3(l.Head.x, l.Foot.y + Lift, l.Head.z);
                    if (!taken.Add(Key(ctr, l.Foot.y) ^ 0x5A5A)) continue;
                    b.Pool(ctr, Vector3.right, Vector3.forward, LampRadius, LampRadius, Sodium, (byte)(b.N * 5));
                    var arm = -HlDressing.Outward(l.Dir); if (arm.sqrMagnitude < 0.5f) arm = Vector3.forward;
                    b.Streak(ctr + arm * 4.5f + Vector3.up * 0.006f, arm, new Vector3(-arm.z, 0f, arm.x), 5.5f, 0.4f, WarmWhite * 0.65f);   // the head's reflection, long and thin
                }
            Quads = b.N;
            if (mesh == null) { mesh = new Mesh { name = "hl night pools", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mf.sharedMesh = mesh; }
            mesh.Clear(); mesh.SetVertices(b.V); mesh.SetColors(b.C); mesh.SetUVs(0, b.U); mesh.SetTriangles(b.T, 0);
            mesh.RecalculateBounds();
        }

        static long Key(Vector3 ctr, float gy) => ((long)Mathf.FloorToInt(ctr.x / CellSize) << 32) ^ (uint)(Mathf.FloorToInt(ctr.z / CellSize) * 64 + Mathf.RoundToInt(gy / 4f));

        /// The mesh being built: flat polygons, two steps (an outer band and a brighter inner one), uv at the middle so the halo material draws them flat.
        sealed class Buf
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>();
            public int N;
            public void Pool(Vector3 ctr, Vector3 ax, Vector3 az, float rx, float rz, Color c, byte variant)
            {
                Poly(ctr, ax, az, rx, rz, c * OuterStep, variant);
                Poly(ctr + Vector3.up * 0.004f, ax, az, rx * 0.58f, rz * 0.58f, c * InnerStep, (byte)(variant * 7 + 3));
                N++;
            }
            /// A thin crisp streak: a long quad centred at ctr along axis ax (half length hl, half width hw), one flat step.
            public void Streak(Vector3 ctr, Vector3 ax, Vector3 side, float hl, float hw, Color c)
            {
                int i0 = V.Count; c.a = 0.37f;
                V.Add(ctr - ax * hl - side * hw); V.Add(ctr - ax * hl + side * hw); V.Add(ctr + ax * hl + side * hw * 0.3f); V.Add(ctr + ax * hl - side * hw * 0.3f);
                for (int k = 0; k < 4; k++) { C.Add(c); U.Add(new Vector2(0.5f, 0.5f)); }
                T.Add(i0); T.Add(i0 + 2); T.Add(i0 + 1); T.Add(i0); T.Add(i0 + 3); T.Add(i0 + 2);
            }
            void Poly(Vector3 ctr, Vector3 ax, Vector3 az, float rx, float rz, Color c, byte variant)
            {
                const int K = 10; int i0 = V.Count; c.a = (variant % 97) / 97f;
                V.Add(ctr); C.Add(c); U.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < K; i++)
                {
                    float a = i * Mathf.PI * 2f / K, j = 0.78f + 0.22f * (((variant * 31 + i * 17) & 15) / 15f);
                    V.Add(ctr + ax * (Mathf.Cos(a) * rx * j) + az * (Mathf.Sin(a) * rz * j)); C.Add(c); U.Add(new Vector2(0.5f, 0.5f));
                }
                for (int i = 0; i < K; i++) { T.Add(i0); T.Add(i0 + 1 + (i + 1) % K); T.Add(i0 + 1 + i); }
            }
        }

        static readonly HashSet<long> taken = new HashSet<long>();   // one pool per CellSize cell of street: stacked pools smear
        static void AddItems(List<HlDressing.Item> items, bool candidates, Hardlight.Gen.VoxelGrid grid, Buf b)
        {
            if (items == null) return;
            for (int i = 0; i < items.Count && b.N < MaxPools; i++)
            {
                var it = items[i];
                if (!candidates && !(HlNeonSpill.IsSign(it.Kind) && !it.State)) continue;
                if (candidates && HlNeonSpill.IsSign(it.Kind)) continue;
                if (it.State) continue;
                var pc = Policy(it.Colour, out float strength); if (strength <= 0f) continue;
                float gy = it.Cy; int free = 8;
                if (grid != null)
                {
                    var o = HlDressing.Outward(it.Dir); int gx = it.Cx + (int)o.x * 2, gz = it.Cz + (int)o.z * 2, yy = it.Cy;
                    while (yy > 0 && grid.Get(gx, yy, gz) == 0) yy--;
                    if (it.Cy - yy > 20) continue;
                    gy = yy + 1;
                    free = HlDressing.FreeRun(grid, it.Cx, yy + 1, it.Cz, it.Dir, 14);
                }
                if (!PlaceQuad(it, gy, free, out var ctr, out var along, out var size)) continue;
                if (!taken.Add(Key(ctr, gy))) continue;
                b.Pool(ctr, along, HlDressing.Outward(it.Dir), size.x * 0.5f, size.y * 0.5f, pc * strength * (candidates || it.Ad ? ScreenGain : Gain), (byte)(i % 251));
            }
        }
    }
}
