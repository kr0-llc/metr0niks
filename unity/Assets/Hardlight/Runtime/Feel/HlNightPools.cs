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
             mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.enabled = false;
        }

        void OnDestroy() { Shader.SetGlobalVector(WetId, Vector4.zero); Shader.SetGlobalVector(HoloColId, Vector4.zero); if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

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
            mr.enabled = PoolsOn && d != null && Quads > 0;
            if (mr.enabled) mat.SetFloat("_Intensity", level);
            if (d != null && srcs.Count > 0) LayWet(false); else SetWetFlag(false);
        }

        public struct Src { public Vector3 Foot; public float H, W; public Color C; public float Wt; }
        readonly List<Src> srcs = new List<Src>();
        // The wet street (look swarm S3 round 5, lead ruling): the ground shader (HlInkLit, the Undercity block "wet street") adds, for each of the
        // WetMax nearest lit sources, a dashed lobe on the street surface from the source's foot toward the camera, times a puddle mask. The sources
        // are passed here as two global vector arrays, refreshed when the camera moves; no geometry stands on the street, so it is additive, under
        // actors, and cannot read as an object.
        public const int WetMax = 48;
        /// The grey ground plates of rounds 1 to 3 (PoolsOn off): the wet term's puddle highlight under each source replaces them.
        public const bool PoolsOn = false;
        public const float WetReach = 110f, WetStep = 1.5f, WetLen = 9f, WetCap = 64f;
        static readonly int WetKId = Shader.PropertyToID("_HlWetK"), HoloId = Shader.PropertyToID("_HlHolo"), HoloColId = Shader.PropertyToID("_HlHoloCol"), WetId = Shader.PropertyToID("_HlWet"), WetCamId = Shader.PropertyToID("_HlWetCam"), WetPosId = Shader.PropertyToID("_HlWetPos"), WetColId = Shader.PropertyToID("_HlWetCol");
        readonly Vector4[] wetPos = new Vector4[WetMax], wetCol = new Vector4[WetMax], lampV = new Vector4[8];
        static readonly int LampId = Shader.PropertyToID("_HlLamp");
        Vector3 wetCam = new Vector3(1e9f, 0f, 0f); float wetYaw = 1e9f; bool wetOn;
        public int WetCount { get; private set; }
        /// Diagnostics (the capture harness): the sources within r m of a point, whether the last pick took each, and its importance rank.
        public string Diag(Vector3 around, float r)
        {
            var sb = new System.Text.StringBuilder(); var cam = camSource != null ? camSource().transform.position : around;
            for (int i = 0; i < srcs.Count; i++)
            {
                var s0 = srcs[i]; if ((s0.Foot - around).sqrMagnitude > r * r) continue;
                bool picked = false; for (int k = 0; k < WetCount; k++) if (wetPick[k] == i) picked = true;
                var dv = new Vector3(s0.Foot.x - cam.x, 0f, s0.Foot.z - cam.z);
                sb.Append($"src {i} foot {s0.Foot} wt {s0.Wt:0.#} h {s0.H:0.#} camdist {dv.magnitude:0} score {s0.Wt / Mathf.Max(dv.sqrMagnitude, 25f):0.0000} picked {picked}\n");
            }
            return sb.ToString();
        }
        System.Func<float> streetY;
        public void SetStreet(System.Func<float> y) { streetY = y; }

        /// The most important (up to max) sources: weight (face area) over squared distance, in front of the camera within WetReach: index list, nearest first. Pure.
        public static int Nearest(IReadOnlyList<Src> src, Vector3 cam, Vector3 fwd, int[] into)
        {
            fwd.y = 0f; if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            var cand = new List<KeyValuePair<float, int>>();
            for (int i = 0; i < src.Count; i++)
            {
                var dv = new Vector3(src[i].Foot.x - cam.x, 0f, src[i].Foot.z - cam.z); float d = dv.sqrMagnitude;
                if (d > WetReach * WetReach || d < 25f) continue;
                if (Vector3.Dot(dv.normalized, fwd) < -0.3f) continue;
                cand.Add(new KeyValuePair<float, int>(-(Mathf.Max(src[i].Wt, 0.01f) / Mathf.Max(d, 25f)), i));   // by importance: the big and the bright first, then the near
            }
            cand.Sort((x, y) => x.Key.CompareTo(y.Key));
            int n = Mathf.Min(cand.Count, into.Length);
            for (int k = 0; k < n; k++) into[k] = cand[k].Value;
            return n;
        }

        /// A source's lobe length in metres: WetLen times the light's height, 6 to WetCap (a reflection is as long on screen as its light is tall).
        public static float LobeLength(float height) => Mathf.Clamp(height * WetLen, 6f, WetCap);

        readonly int[] wetPick = new int[WetMax];
        void LayWet(bool force)
        {
            var cam = camSource != null ? camSource() : null;
            if (cam == null) return;
            var p = cam.transform.position; float yaw = cam.transform.eulerAngles.y;
            if (!force && (p - wetCam).sqrMagnitude < WetStep * WetStep && Mathf.Abs(Mathf.DeltaAngle(yaw, wetYaw)) < 4f) return;
            wetCam = p; wetYaw = yaw;
            int n = Nearest(srcs, p, cam.transform.forward, wetPick);
            for (int k = 0; k < WetMax; k++)
            {
                if (k >= n) { wetPos[k] = Vector4.zero; wetCol[k] = Vector4.zero; continue; }
                var s = srcs[wetPick[k]];
                wetPos[k] = new Vector4(s.Foot.x, s.Foot.y, s.Foot.z, LobeLength(s.H));
                wetCol[k] = new Vector4(s.C.r, s.C.g, s.C.b, Mathf.Clamp(s.W, 0.3f, 0.8f));
            }
            WetCount = n;
            // the 8 nearest lamp heads, for the warm pool on the wall beside each
            for (int k = 0; k < 8; k++) lampV[k] = Vector4.zero;
            if (lampSource != null)
            {
                var lamps = lampSource(); var ld = new List<KeyValuePair<float, int>>();
                for (int k = 0; k < lamps.Count; k++) { float d = (lamps[k].Head - p).sqrMagnitude; if (d < 60f * 60f) ld.Add(new KeyValuePair<float, int>(d, k)); }
                ld.Sort((x, y) => x.Key.CompareTo(y.Key));
                for (int k = 0; k < 8 && k < ld.Count; k++) { var h = lamps[ld[k].Value].Head; lampV[k] = new Vector4(h.x, h.y, h.z, 1f); }
            }
            Shader.SetGlobalVectorArray(LampId, lampV);
            Shader.SetGlobalVectorArray(WetPosId, wetPos); Shader.SetGlobalVectorArray(WetColId, wetCol);
            var toHolo = UndercityLandmark.LightPos - p; toHolo.y = 0f; var cf = cam.transform.forward; cf.y = 0f;
            float aim = toHolo.sqrMagnitude > 1f && cf.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(toHolo.normalized, cf.normalized) * 2f - 0.2f) : 0f;
            Shader.SetGlobalVector(WetCamId, new Vector4(p.x, p.y, p.z, UndercityLandmark.Enabled ? aim : 0f));
            SetWetFlag(true);
        }

        void SetWetFlag(bool on)
        {
            wetOn = on && LookProfile.Wet && level > 0.001f;
            Shader.SetGlobalVector(WetKId, new Vector4(LookProfile.WetHolo, LookProfile.WetRim, 0f, 0f));
            Shader.SetGlobalVector(WetId, new Vector4(wetOn ? 1f : 0f, streetY != null ? streetY() : 1f, WetCount, wetOn ? level : 0f));
            bool holo = UndercityLandmark.Enabled && wetOn;
            Shader.SetGlobalVector(HoloId, new Vector4(UndercityLandmark.LightPos.x, UndercityLandmark.LightPos.y, UndercityLandmark.LightPos.z, UndercityLandmark.LightRange));
            var hc = UndercityLandmark.LightColor; Shader.SetGlobalVector(HoloColId, new Vector4(hc.r, hc.g, hc.b, holo ? level : 0f));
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
                // the sources first: the 6 m cell dedupe was for the (now off) ground plates and swallowed the shop fronts that stand beside a sign (round 11 diagnosis)
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f, toCam, 3.2f, 0.8f, WarmWhite, 18f);
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f + along * (p.Size.x * 0.34f), toCam, 3.2f, 0.5f, Sodium);
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f - along * (p.Size.x * 0.34f), toCam, 3.2f, 0.5f, Sodium);
                long key = Key(ctr, p.Floor); if (!taken.Add(key)) continue;
                b.Pool(ctr, along, n, Mathf.Max(3.6f, p.Size.x * 1.3f) * 0.5f, outw * 0.5f, Sodium, (byte)(b.N * 7));
            }
            // S7 round 4: every market stall lays a warm pool in front of its counter and a reflection toward the lens (emissive underside, no light)
            foreach (var p in d.Uc)
            {
                if (!UndercityPlan.IsMarketStall(p) || b.N >= MaxPools) continue;
                var n = HlDressing.Outward(p.Dir); var along = new Vector3(-n.z, 0f, n.x);
                var ctr = new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 1.4f;
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 1.8f, toCam, 3.4f, 0.7f, WarmWhite);   // the source first (the pool dedupe must not drop it)
                long key = (((long)Mathf.FloorToInt(ctr.x / 3f) << 32) ^ (uint)(Mathf.FloorToInt(ctr.z / 3f) * 64)) ^ 0x77; if (!taken.Add(key)) continue;
                b.Pool(ctr, along, n, 3.4f, 2.8f, Sodium, (byte)(b.N * 11));
            }
            // lit signs, awnings, frames and screens of the Undercity pieces: street-level sources too (no pool, the lobe only)
            foreach (var p in d.Uc)
            {
                if (!p.Lit || p.Shape == UcShape.MouthGlow || p.Shape == UcShape.Puddle || p.Band == UcBand.Line || p.Band == UcBand.Ground || b.S.Count >= 2000) continue;
                float hh = p.Pos.y - p.Floor; if (hh < 1.5f || hh > 13f) continue;
                var uc = Policy(UndercityPlan.ColourOf(p.Colour), out float uk); if (uk <= 0f) continue;
                b.S.Add(new Src { Foot = new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + HlDressing.Outward(p.Dir) * 1.2f, H = hh, W = Mathf.Clamp(p.Size.x * 0.1f, 0.3f, 0.8f), C = uc * uk, Wt = Mathf.Max(1f, p.Size.x * p.Size.y) });
            }
            // and every lamp head, a round pool under it
            if (lampSource != null)
                foreach (var l in lampSource())
                {
                    if (b.N >= MaxPools) break;
                    var ctr = new Vector3(l.Head.x, l.Foot.y + Lift, l.Head.z);
                    b.Reflect(new Vector3(l.Head.x, l.Foot.y + Lift, l.Head.z), toCam, LampHeightM, 0.5f, WarmWhite, 10f);   // the head's reflection, long and thin, toward the lens
                    if (!taken.Add(Key(ctr, l.Foot.y) ^ 0x5A5A)) continue;
                    b.Pool(ctr, Vector3.right, Vector3.forward, LampRadius, LampRadius, Sodium, (byte)(b.N * 5));
                }
            Quads = b.N; srcs.Clear(); srcs.AddRange(b.S); wetCam = new Vector3(1e9f, 0f, 0f);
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
            /// A wet-street reflection source: the ground shader draws the lobe (HlInkLit, wet street), nothing is built for it here.
            public void Reflect(Vector3 foot, Vector3 toward, float height, float halfWidth, Color c, float wt = 4f) { S.Add(new Src { Foot = foot, H = height, W = halfWidth, C = c, Wt = wt }); }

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
                float hgt = Mathf.Clamp(it.Pos.y - gy, 2f, 9f), rw = (candidates || it.Ad ? ScreenGain : Gain);
                if (strength <= 0f) continue;   // cyan, teal, pink, magenta and violet signs cast no pool and no streak
                b.Reflect(new Vector3(it.Pos.x, gy + Lift, it.Pos.z) + HlDressing.Outward(it.Dir) * 1.2f, toCam, hgt, Mathf.Clamp(it.Size.x * 0.12f, 0.3f, 0.8f), pc, Mathf.Max(1f, it.Size.x * it.Size.y));
                if (!taken.Add(Key(ctr, gy))) continue;
                b.Pool(ctr, along, HlDressing.Outward(it.Dir), size.x * 0.5f, size.y * 0.5f, pc * strength * (candidates || it.Ad ? ScreenGain : Gain), (byte)(i % 251));
            }
        }
    }
}
