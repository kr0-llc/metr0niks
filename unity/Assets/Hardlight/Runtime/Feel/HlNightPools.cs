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
        public const float MinAcross = 4f, MaxAcross = 7f, Pad = 2f, MinOut = 3.5f, MaxOut = 6f, Lift = 0.05f;
        /// Brightness of a pool in the sign's colour (additive, before the halo falloff), and the most signs pooled.
        public const float Gain = 1.0f, ScreenGain = 1.15f, CellSize = 6, MinSat = 0.8f, OuterStep = 0.30f, InnerStep = 0.75f, LampRadius = 2.8f, StreakMax = 9f;
        public static readonly Color Sodium = new Color(1f, 0.55f, 0.16f), WarmWhite = new Color(1f, 0.72f, 0.36f), Teal = new Color(0.22f, 0.85f, 0.8f);
        public const int MaxPools = 6000; public const float LampHeightM = 7f;
        /// A sign higher than this over its floor throws no ground pool (its light falls on a wall or a roof, not the street).
        public const float MaxHeight = 13f;

        Mesh mesh; Material mat; MeshRenderer mr; MeshFilter mf;
        HlDressing built; int builtCount = -1, builtLamps = -1, builtUc = -1; int builtSector = -1; System.Func<Camera> camSource; float level;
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
        /// A sign's own colour on the wet street, faint, for the signs that cast no pool (cyan, teal, pink, magenta, violet): the shop's own neon. Zero for the rest.
        public static Color OwnStreak(Color sign, out float strength)
        {
            Policy(sign, out float k); strength = 0f;
            Color.RGBToHSV(sign, out float h, out float sat, out _); float deg = h * 360f;
            if (sat < 0.25f || deg < 65f || deg >= 345f) return sign;
            if (deg > 205f || (deg >= 165f && deg <= 205f)) { strength = 0.45f; return Saturate(sign); }
            return sign;
        }

        public static Color Policy(Color sign, out float strength)
        {
            Color.RGBToHSV(sign, out float h, out float sat, out float v); float deg = h * 360f; strength = 1f;
            if (sat < 0.25f) return WarmWhite;
            if (deg < 65f || deg >= 345f) return Saturate(sign);
            if (deg >= 165f && deg <= 205f) { strength = 0f; return Teal; }   // cyan and teal: a faint own-colour streak only (OwnStreak), no pool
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
            mr.sharedMaterial = mat;
            var sg = new GameObject("night streaks"); sg.transform.SetParent(transform, false); smf = sg.AddComponent<MeshFilter>(); smr = sg.AddComponent<MeshRenderer>(); smr.sharedMaterial = mat; smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; smr.receiveShadows = false; smr.enabled = false; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.enabled = false;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (streakMesh != null) Destroy(streakMesh); if (mat != null) Destroy(mat); }

        System.Func<HlDressing> source; System.Func<Hardlight.Gen.VoxelGrid> gridSource; System.Func<IReadOnlyList<HlWeather.Lamp>> lampSource;
        public void Init(System.Func<HlDressing> dressing, System.Func<Hardlight.Gen.VoxelGrid> grid, System.Func<IReadOnlyList<HlWeather.Lamp>> lamps = null, System.Func<Camera> cam = null) { source = dressing; gridSource = grid; lampSource = lamps; camSource = cam; }

        /// The street axis the camera looks along, snapped to +x, -x, +z or -z (0..3): the wet streaks are laid along it, toward the lens.
        static int SectorOf(Vector3 fwd) { fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) return 2; return Mathf.Abs(fwd.x) > Mathf.Abs(fwd.z) ? (fwd.x > 0 ? 0 : 1) : (fwd.z > 0 ? 2 : 3); }
        static Vector3 AxisOf(int sector) => sector == 0 ? Vector3.right : sector == 1 ? Vector3.left : sector == 2 ? Vector3.forward : Vector3.back;

        /// HlLook, every time the blend moves: on at night in the Undercity, the level follows the sign schedule.
        public void SetBlend(float t, bool on) { level = on ? HlDayNight.Signs(t) : 0f; Refresh(); }

        void LateUpdate() { if (level > 0.001f) Refresh(); }

        int Sector() { var c = camSource != null ? camSource() : null; return c != null ? SectorOf(c.transform.forward) : 2; }

        void Refresh()
        {
            if (mr == null) return;
            var d = level > 0.001f && source != null ? source() : null;
            if (d != null && (d != built || d.Items.Count != builtCount || d.Uc.Count != builtUc || (lampSource != null && lampSource().Count != builtLamps))) Rebuild(d, gridSource != null ? gridSource() : null);
            mr.enabled = d != null && Quads > 0;
            if (smr != null) smr.enabled = mr.enabled;
            if (mr.enabled) { mat.SetFloat("_Intensity", level); LayStreaks(false); }
        }

        public struct Src { public Vector3 Foot; public float H, W; public Color C; }
        readonly List<Src> srcs = new List<Src>();
        Mesh streakMesh; MeshFilter smf; MeshRenderer smr; Vector3 streakCam = new Vector3(1e9f, 0f, 0f); float streakYaw = 1e9f;
        public int StreakCount { get; private set; }
        public const float StreakReach = 75f, StreakMin = 4f, StreakLen = 6f, StreakCap = 34f, MoveStep = 1.5f, YawStep = 4f;
        
        /// Lays every source's streak from its foot toward the camera's ground point: length StreakLen times the light's height (4 to 14 m, never past
        /// the lens), three nested strips (long dim, middle, short bright core), tapering to a point at the far end. Pure so EditMode can test it.
        public static int Lay(IReadOnlyList<Src> src, Vector3 cam, Vector3 fwd, List<Vector3> v, List<Color> c, List<Vector2> uv, List<int> t, int max = 700)
        {
            int n = 0; fwd.y = 0f; if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            for (int i = 0; i < src.Count && n < max; i++)
            {
                var s = src[i]; var d = new Vector3(cam.x - s.Foot.x, 0f, cam.z - s.Foot.z); float dist = d.magnitude;
                if (dist < StreakMin + 2f || dist > StreakReach) continue;
                d /= dist; if (Vector3.Dot(-d, fwd) < -0.3f) continue;   // behind the lens
                // a reflection is as long on the screen as its light is tall, so seen from a low lens a lamp 7 m up and 25 m off reaches 15 m toward the camera
                float len = Mathf.Min(Mathf.Clamp(s.H * StreakLen, 6f, StreakCap), dist - 3f); if (len < 2f) continue;
                var side = new Vector3(-d.z, 0f, d.x); float w0 = Mathf.Clamp(s.W, 0.3f, 0.8f);
                // 4 dashes with gaps (the wet-road ripple look), constant width widening a little away from the light, brightness falling to 0
                for (int k = 0; k < Dash0.Length; k++)
                {
                    float t0 = Dash0[k], t1 = Dash1[k], b = DashBright[k];
                    var col = s.C * b; col.a = 0.37f;
                    var o0 = s.Foot + d * (len * t0) + Vector3.up * 0.012f; var o1 = s.Foot + d * (len * t1) + Vector3.up * 0.012f;
                    float wa = w0 * (1f + 0.3f * t0), wb = w0 * (1f + 0.3f * t1); int b0 = v.Count;
                    v.Add(o0 - side * wa); v.Add(o0 + side * wa); v.Add(o1 + side * wb); v.Add(o1 - side * wb);
                    for (int q = 0; q < 4; q++) { c.Add(col); uv.Add(new Vector2(0.5f, 0.5f)); }
                    t.Add(b0); t.Add(b0 + 2); t.Add(b0 + 1); t.Add(b0); t.Add(b0 + 3); t.Add(b0 + 2);
                }
                n++;
            }
            return n;
        }
        static readonly float[] Dash0 = { 0f, 0.34f, 0.62f, 0.84f }, Dash1 = { 0.26f, 0.54f, 0.76f, 0.94f }, DashBright = { 0.38f, 0.28f, 0.18f, 0.09f };

        void LayStreaks(bool force)
        {
            var cam = camSource != null ? camSource() : null; if (cam == null || smr == null) return;
            var p = cam.transform.position; float yaw = cam.transform.eulerAngles.y;
            if (!force && (p - streakCam).sqrMagnitude < MoveStep * MoveStep && Mathf.Abs(Mathf.DeltaAngle(yaw, streakYaw)) < YawStep) return;
            streakCam = p; streakYaw = yaw;
            var v = new List<Vector3>(); var c = new List<Color>(); var uv = new List<Vector2>(); var t = new List<int>();
            StreakCount = Lay(srcs, p, cam.transform.forward, v, c, uv, t);
            if (streakMesh == null) { streakMesh = new Mesh { name = "hl night streaks", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; smf.sharedMesh = streakMesh; }
            streakMesh.Clear(); streakMesh.SetVertices(v); streakMesh.SetColors(c); streakMesh.SetUVs(0, uv); streakMesh.SetTriangles(t, 0); streakMesh.bounds = new Bounds(p, new Vector3(StreakReach * 2f, 40f, StreakReach * 2f));
        }

        void Rebuild(HlDressing d, Hardlight.Gen.VoxelGrid grid)
        {
            built = d; builtCount = d.Items.Count; builtSector = Sector(); builtLamps = lampSource != null ? lampSource().Count : 0; builtUc = d.Uc.Count;
            var b = new Buf(); taken.Clear(); var toCam = -AxisOf(builtSector);
            AddItems(d.Items, false, grid, b, toCam);
            AddItems(d.SpillCandidates, true, grid, b, toCam);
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
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f, toCam, 3.2f, 0.8f, WarmWhite);
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f + along * (p.Size.x * 0.34f), toCam, 3.2f, 0.5f, Sodium);
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f - along * (p.Size.x * 0.34f), toCam, 3.2f, 0.5f, Sodium);
            }
            // and every lamp head, a round pool under it
            if (lampSource != null)
                foreach (var l in lampSource())
                {
                    if (b.N >= MaxPools) break;
                    var ctr = new Vector3(l.Head.x, l.Foot.y + Lift, l.Head.z);
                    if (!taken.Add(Key(ctr, l.Foot.y) ^ 0x5A5A)) continue;
                    b.Pool(ctr, Vector3.right, Vector3.forward, LampRadius, LampRadius, Sodium, (byte)(b.N * 5));
                    b.Reflect(new Vector3(l.Head.x, l.Foot.y + Lift, l.Head.z), toCam, LampHeightM, 0.5f, WarmWhite);   // the head's reflection, long and thin, toward the lens
                }
            Quads = b.N; srcs.Clear(); srcs.AddRange(b.S); streakCam = new Vector3(1e9f, 0f, 0f);
            if (mesh == null) { mesh = new Mesh { name = "hl night pools", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mf.sharedMesh = mesh; }
            mesh.Clear(); mesh.SetVertices(b.V); mesh.SetColors(b.C); mesh.SetUVs(0, b.U); mesh.SetTriangles(b.T, 0);
            mesh.RecalculateBounds();
        }

        static long Key(Vector3 ctr, float gy) => ((long)Mathf.FloorToInt(ctr.x / CellSize) << 32) ^ (uint)(Mathf.FloorToInt(ctr.z / CellSize) * 64 + Mathf.RoundToInt(gy / 4f));

        /// The mesh being built: flat polygons, two steps (an outer band and a brighter inner one), uv at the middle so the halo material draws them flat.
        sealed class Buf
        {
            public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Color> C = new List<Color>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<int> T = new List<int>();
            public int N; public readonly List<Src> S = new List<Src>();
            public void Pool(Vector3 ctr, Vector3 ax, Vector3 az, float rx, float rz, Color c, byte variant)
            {
                Poly(ctr, ax, az, rx, rz, c * OuterStep, variant);
                Poly(ctr + Vector3.up * 0.004f, ax, az, rx * 0.58f, rz * 0.58f, c * InnerStep, (byte)(variant * 7 + 3));
                N++;
            }
            /// A wet-street reflection source (the streak itself is laid every time the camera moves, toward the lens: HlNightPools.LayStreaks).
            public void Reflect(Vector3 foot, Vector3 toward, float height, float halfWidth, Color c) { S.Add(new Src { Foot = foot, H = height, W = halfWidth, C = c }); }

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
                const int K = 14; int i0 = V.Count; c.a = (variant % 97) / 97f;
                V.Add(ctr); C.Add(c); U.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < K; i++)
                {
                    float a = i * Mathf.PI * 2f / K, j = 0.88f + 0.12f * (((variant * 31 + i * 17) & 15) / 15f);
                    V.Add(ctr + ax * (Mathf.Cos(a) * rx * j) + az * (Mathf.Sin(a) * rz * j)); C.Add(c); U.Add(new Vector2(0.5f, 0.5f));
                }
                for (int i = 0; i < K; i++) { T.Add(i0); T.Add(i0 + 1 + (i + 1) % K); T.Add(i0 + 1 + i); }
            }
        }

        static readonly HashSet<long> taken = new HashSet<long>();   // one pool per CellSize cell of street: stacked pools smear
        static void AddItems(List<HlDressing.Item> items, bool candidates, Hardlight.Gen.VoxelGrid grid, Buf b, Vector3 toCam)
        {
            if (items == null) return;
            for (int i = 0; i < items.Count && b.N < MaxPools; i++)
            {
                var it = items[i];
                if (!candidates && !(HlNeonSpill.IsSign(it.Kind) && !it.State)) continue;
                if (candidates && HlNeonSpill.IsSign(it.Kind)) continue;
                if (it.State) continue;
                var pc = Policy(it.Colour, out float strength);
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
                float hgt = Mathf.Clamp(it.Pos.y - gy, 2f, 9f), rw = (candidates || it.Ad ? ScreenGain : Gain);
                if (strength <= 0f) continue;   // cyan, teal, pink, magenta and violet signs cast no pool and no streak
                b.Reflect(new Vector3(it.Pos.x, gy + Lift, it.Pos.z) + HlDressing.Outward(it.Dir) * 1.2f, toCam, hgt, Mathf.Clamp(it.Size.x * 0.12f, 0.3f, 0.8f), pc);
                b.Pool(ctr, along, HlDressing.Outward(it.Dir), size.x * 0.5f, size.y * 0.5f, pc * strength * (candidates || it.Ad ? ScreenGain : Gain), (byte)(i % 251));
            }
        }
    }
}
