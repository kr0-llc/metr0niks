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
        HlDressing built; bool builtSafe, builtWash; int builtLm = -1; int builtCount = -1, builtLamps = -1, builtUc = -1; int builtSector = -1; System.Func<Camera> camSource; float level;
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
            ResetSlots();
            mf = gameObject.AddComponent<MeshFilter>(); mr = gameObject.AddComponent<MeshRenderer>();
            mat = new Material(HlShaderRefs.Find("Hardlight/NeonHalo")) { name = "hl night pools" }; mat.SetFloat("_Intensity", 0f);
            mr.sharedMaterial = mat;
             mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false; mr.enabled = false;
        }

        void OnDestroy() { Shader.SetGlobalVector(KerbRectId, Vector4.zero); kerb = null; if (kerbTex != null) Destroy(kerbTex); Shader.SetGlobalVector(WetId, Vector4.zero); Shader.SetGlobalVector(HoloColId, Vector4.zero); if (mesh != null) Destroy(mesh); if (mat != null) Destroy(mat); }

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
            if (d != null && (d != built || d.Items.Count != builtCount || d.Uc.Count != builtUc || builtExtra != ExtraVersion || (lampSource != null && lampSource().Count != builtLamps) || builtSafe != LookProfile.UcSafeRed || builtWash != LookProfile.WashSrc || builtLm != UndercityLandmark.WetVersion)) Rebuild(d, gridSource != null ? gridSource() : null);
            mr.enabled = PoolsOn && d != null && Quads > 0;
            if (mr.enabled) mat.SetFloat("_Intensity", level);
            if (d != null && srcs.Count > 0) LayWet(false); else SetWetFlag(false);
        }

        /// Ad: 0, or 1 + the look of an Undercity ad screen (UndercityLandmark.WetSources): its colour follows the screen's picture and flares on each cut.
        public struct Src { public Vector3 Foot; public float H, W; public Color C; public float Wt; public int Ad; }
        readonly List<Src> srcs = new List<Src>();
        /// S10 (Undercity ground dressing): extra wet-street sources (podium light strips, the red wash toward the hologram) appended to the built list; bump ExtraVersion after changing it.
        public static readonly List<Src> Extra = new List<Src>(); public static int ExtraVersion; int builtExtra = -1;
        // The wet street (look swarm S3 round 5, lead ruling): the ground shader (HlInkLit, the Undercity block "wet street") adds, for each of the
        // WetMax nearest lit sources, a dashed lobe on the street surface from the source's foot toward the camera, times a puddle mask. The sources
        // are passed here as two global vector arrays, refreshed when the camera moves; no geometry stands on the street, so it is additive, under
        // actors, and cannot read as an object.
        public const int WetMax = 32;
        /// The grey ground plates of rounds 1 to 3 (PoolsOn off): the wet term's puddle highlight under each source replaces them.
        public const bool PoolsOn = false;
        public const float WetReach = 110f, WetStep = 1.5f, WetLen = 9f, WetCap = 64f;
        /// Shader pass 2026-12-02: the cold wet-street sheen gain (HlInkLit _HlWetK.w); the A/B is LookProfile.WetSheen. Clamped 0..1.
        public const float WetSheenGain = 0.9f;
        static readonly int WetKId = Shader.PropertyToID("_HlWetK"), HoloId = Shader.PropertyToID("_HlHolo"), HoloColId = Shader.PropertyToID("_HlHoloCol"), WetId = Shader.PropertyToID("_HlWet"), WetCamId = Shader.PropertyToID("_HlWetCam"), WetPosId = Shader.PropertyToID("_HlWetPos"), WetColId = Shader.PropertyToID("_HlWetCol");
        readonly Vector4[] wetPos = new Vector4[WetMax], wetCol = new Vector4[WetMax], lampV = new Vector4[8];
        static readonly int LampId = Shader.PropertyToID("_HlLamp");
        Vector3 wetCam; float wetYaw = 1e9f; bool wetOn;
        public int WetCount { get; private set; }
        System.Func<float> streetY;
        public void SetStreet(System.Func<float> y) { streetY = y; }

        /// Fade seconds of a source that enters or leaves the picked set, and the rank bonus a held source keeps (hysteresis: it must be clearly out-ranked to go).
        public const float FadeSecs = 0.3f, KeepBonus = 1.8f, BehindCut = -0.6f, BehindFull = 0.2f;

        static readonly List<KeyValuePair<float, int>> candBuf = new List<KeyValuePair<float, int>>(64), lampBuf = new List<KeyValuePair<float, int>>(32);
        static readonly System.Comparison<KeyValuePair<float, int>> ByKey = (x, y) => x.Key.CompareTo(y.Key);
        /// The most important (up to into.Length) sources around the focus (the mech's ground point; the lens only gives the facing, so a camera that
        /// rises or pulls back changes nothing): weight (face area) over squared distance, with a gentle front bias (a smooth ramp from BehindCut
        /// to BehindFull of the facing; fully behind is skipped), within WetReach. held (optional) marks sources already shown: they keep KeepBonus.
        /// Index list, best first. Pure.
        public static int Nearest(IReadOnlyList<Src> src, Vector3 focus, Vector3 fwd, int[] into, bool[] held = null)
        {
            fwd.y = 0f; if (fwd.sqrMagnitude > 1e-4f) fwd.Normalize();
            var cand = candBuf; cand.Clear();   // slice5-webperf: one reused buffer (main thread only), no list or comparer per repick
            for (int i = 0; i < src.Count; i++)
            {
                var dv = new Vector3(src[i].Foot.x - focus.x, 0f, src[i].Foot.z - focus.z); float d = dv.sqrMagnitude;
                if (d > WetReach * WetReach) continue;
                float front = d < 1e-4f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BehindCut, BehindFull, Vector3.Dot(dv.normalized, fwd)));
                if (front <= 0f) continue;
                float score = Mathf.Max(src[i].Wt, 0.01f) / Mathf.Max(d, 25f) * (0.3f + 0.7f * front);   // by importance: the big and the bright first, then the near
                if (held != null && i < held.Length && held[i]) score *= KeepBonus;
                cand.Add(new KeyValuePair<float, int>(-score, i));
            }
            cand.Sort(ByKey);
            int n = Mathf.Min(cand.Count, into.Length);
            for (int k = 0; k < n; k++) into[k] = cand[k].Value;
            return n;
        }

        /// A source's lobe length in metres: WetLen times the light's height, 6 to WetCap (a reflection is as long on screen as its light is tall).
        public static float LobeLength(float height) => Mathf.Clamp(height * WetLen, 6f, WetCap);

        /// Slot-stable fade (the same idea as HlNeonSpill's): a picked source that holds a slot stays on it, a new one takes a free slot (or the weakest fading-out one)
        /// and fades in, a source that left the pick fades out in its slot before the slot frees. instant (the first fill): picked sources start at full. Pure.
        public static void Retarget(int[] slotSrc, float[] slotLv, bool[] slotOn, int[] pick, int n, bool instant)
        {
            for (int s = 0; s < slotSrc.Length; s++) slotOn[s] = false;
            for (int k = 0; k < n; k++) { int at = System.Array.IndexOf(slotSrc, pick[k]); if (at >= 0) slotOn[at] = true; }
            for (int k = 0; k < n; k++)
            {
                if (System.Array.IndexOf(slotSrc, pick[k]) >= 0) continue;
                int free = -1, weak = -1;
                for (int s = 0; s < slotSrc.Length; s++)
                {
                    if (slotSrc[s] < 0) { free = s; break; }
                    if (!slotOn[s] && (weak < 0 || slotLv[s] < slotLv[weak])) weak = s;
                }
                int use = free >= 0 ? free : weak; if (use < 0) continue;
                slotSrc[use] = pick[k]; slotLv[use] = instant ? 1f : 0f; slotOn[use] = true;
            }
        }

        /// One fade step of dt seconds; true when any slot level moved. A slot that has faded out frees itself.
        public static bool FadeStep(int[] slotSrc, float[] slotLv, bool[] slotOn, float dt)
        {
            float d = dt / FadeSecs; bool moved = false;
            for (int s = 0; s < slotSrc.Length; s++)
            {
                if (slotSrc[s] < 0) continue;
                float to = slotOn[s] ? 1f : 0f, v = slotLv[s];
                if (v == to) continue;
                v = to > v ? Mathf.Min(to, v + d) : Mathf.Max(to, v - d);
                slotLv[s] = v; moved = true;
                if (!slotOn[s] && v <= 0f) slotSrc[s] = -1;
            }
            return moved;
        }

        readonly int[] wetPick = new int[WetMax], lampPick = new int[8];
        readonly int[] slotSrc = new int[WetMax], lampSlot = new int[8];
        readonly float[] slotLv = new float[WetMax], lampLv = new float[8];
        readonly bool[] slotOn = new bool[WetMax], lampOn = new bool[8];
        bool[] heldBuf = new bool[0], lampHeld = new bool[0]; bool slotsInit;
        readonly Vector4[] lampF = new Vector4[8];
        static readonly int LampFId = Shader.PropertyToID("_HlLampF");
        Vector3 wetFocus = new Vector3(1e9f, 0f, 0f);
        System.Func<Vector3> focusSource;
        /// The ground point the street light is picked around (HlLook: the mech's x and z); without it the camera's own ground point.
        public void SetFocus(System.Func<Vector3> f) { focusSource = f; }

        void ResetSlots()
        {
            for (int k = 0; k < WetMax; k++) { slotSrc[k] = -1; slotLv[k] = 0f; slotOn[k] = false; }
            for (int k = 0; k < 8; k++) { lampSlot[k] = -1; lampLv[k] = 0f; lampOn[k] = false; }
            slotsInit = false; wetFocus = new Vector3(1e9f, 0f, 0f);
        }

        void LayWet(bool force)
        {
            var cam = camSource != null ? camSource() : null;
            if (cam == null) return;
            var p = cam.transform.position; float yaw = cam.transform.eulerAngles.y;
            var f = focusSource != null ? focusSource() : p;
            bool moved = force || new Vector2(f.x - wetFocus.x, f.z - wetFocus.z).sqrMagnitude >= WetStep * WetStep || Mathf.Abs(Mathf.DeltaAngle(yaw, wetYaw)) >= 4f;
            if (moved) Repick(cam, p, f, yaw);
            LensToShader(cam, p, f);
            bool faded = FadeStep(slotSrc, slotLv, slotOn, Time.unscaledDeltaTime);
            faded |= FadeStep(lampSlot, lampLv, lampOn, Time.unscaledDeltaTime);
            if (moved || faded || adLive) Upload();   // adLive: an ad screen's spill follows its picture every frame (32 slots, no allocation)
            SetWetFlag(true);
        }

        // The pick follows the focus (the mech), not the lens: the camera rises and pulls back on a jump, a jet and a roof, and the street's lights must not.
        void Repick(Camera cam, Vector3 p, Vector3 f, float yaw)
        {
            wetFocus = f; wetYaw = yaw; wetCam = p;
            if (heldBuf.Length < srcs.Count) heldBuf = new bool[srcs.Count];
            System.Array.Clear(heldBuf, 0, heldBuf.Length);
            for (int s = 0; s < WetMax; s++) if (slotSrc[s] >= 0 && slotOn[s] && slotSrc[s] < heldBuf.Length) heldBuf[slotSrc[s]] = true;
            int n = Nearest(srcs, f, cam.transform.forward, wetPick, heldBuf);
            Retarget(slotSrc, slotLv, slotOn, wetPick, n, !slotsInit);
            // the 8 nearest lamp heads to the focus, for the warm pool under each and on the wall beside it; a held one keeps a 40% nearer rank
            int ln = 0;
            if (lampSource != null)
            {
                var lamps = lampSource(); var ld = lampBuf; ld.Clear();
                if (lampHeld.Length < lamps.Count) lampHeld = new bool[lamps.Count];
                System.Array.Clear(lampHeld, 0, lampHeld.Length);
                for (int s = 0; s < 8; s++) if (lampSlot[s] >= 0 && lampOn[s] && lampSlot[s] < lampHeld.Length) lampHeld[lampSlot[s]] = true;
                for (int k = 0; k < lamps.Count; k++)
                {
                    float dx = lamps[k].Head.x - f.x, dz = lamps[k].Head.z - f.z, d = dx * dx + dz * dz;
                    if (d < 60f * 60f) ld.Add(new KeyValuePair<float, int>(lampHeld[k] ? d * 0.6f : d, k));
                }
                ld.Sort(ByKey);
                for (int k = 0; k < 8 && k < ld.Count; k++) lampPick[ln++] = ld[k].Value;
            }
            Retarget(lampSlot, lampLv, lampOn, lampPick, ln, !slotsInit);
            slotsInit = true;
        }

        // The lens for the shader, every frame (the lobes lie toward it, the hologram's streak starts under it): its x and z as they are, its height over the
        // floor the mech last stood on, so a jump or a jet (the lens rises with the mech) does not change how long the lobes run (the shader's ratio).
        void LensToShader(Camera cam, Vector3 p, Vector3 f)
        {
            float rise = focusSource != null && streetY != null ? Mathf.Max(0f, f.y - streetY()) : 0f;
            var toHolo = UndercityLandmark.LightPos - p; toHolo.y = 0f; var cf = cam.transform.forward; cf.y = 0f;
            float aim = toHolo.sqrMagnitude > 1f && cf.sqrMagnitude > 1e-4f ? Mathf.Clamp01(Vector3.Dot(toHolo.normalized, cf.normalized) * 2f - 0.2f) : 0f;
            if (LookProfile.WashSrc) aim = 0f;   // holograms and ads change 7: no red smear without a source in frame; the street projectors' feet carry the State red (UndercityLandmark.WetSources)
            Shader.SetGlobalVector(WetCamId, new Vector4(p.x, p.y - rise, p.z, UndercityLandmark.Enabled ? aim : 0f));
        }

        // The slots to the shader: the sources and lamps with a level, compacted, their colour (and a lamp's strength) times the fade level.
        bool adLive;   // an ad screen's source holds a slot: its colour moves with the picture, so the slots upload every frame
        void Upload()
        {
            int c = 0; adLive = false; float now = Time.timeSinceLevelLoad; bool pics = LookProfile.AdPics, motion = LookProfile.AdMotion;
            for (int s = 0; s < WetMax; s++)
            {
                if (slotSrc[s] < 0 || slotLv[s] <= 0.002f || slotSrc[s] >= srcs.Count) continue;
                var sr = srcs[slotSrc[s]];
                if (sr.Ad > 0) { sr.C = UndercityLandmark.AdSpill(sr.Ad - 1, now, pics, motion); adLive |= pics && motion; }
                wetPos[c] = new Vector4(sr.Foot.x, sr.Foot.y, sr.Foot.z, LobeLength(sr.H));
                wetCol[c] = new Vector4(sr.C.r * slotLv[s], sr.C.g * slotLv[s], sr.C.b * slotLv[s], Mathf.Clamp(sr.W, 0.3f, 0.8f));
                c++;
            }
            WetCount = c;
            for (; c < WetMax; c++) { wetPos[c] = Vector4.zero; wetCol[c] = Vector4.zero; }
            for (int k = 0; k < 8; k++) { lampV[k] = Vector4.zero; lampF[k] = Vector4.zero; }
            if (lampSource != null)
            {
                var lamps = lampSource(); int q = 0;
                for (int s = 0; s < 8; s++)
                {
                    if (lampSlot[s] < 0 || lampLv[s] <= 0.002f || lampSlot[s] >= lamps.Count) continue;
                    var l = lamps[lampSlot[s]]; lampV[q] = new Vector4(l.Head.x, l.Head.y, l.Head.z, lampLv[s]); lampF[q] = new Vector4(l.Foot.y, 0f, 0f, 0f); q++;
                }
            }
            Shader.SetGlobalVectorArray(LampId, lampV); Shader.SetGlobalVectorArray(LampFId, lampF);
            Shader.SetGlobalVectorArray(WetPosId, wetPos); Shader.SetGlobalVectorArray(WetColId, wetCol);
        }

        void SetWetFlag(bool on)
        {
            wetOn = on && LookProfile.Wet && level > 0.001f;
            Shader.SetGlobalVector(WetKId, new Vector4(LookProfile.WetHolo, LookProfile.WetRim, 0f, LookProfile.WetSheen ? WetSheenGain : 0f));
            Shader.SetGlobalVector(WetId, new Vector4(wetOn ? 1f : 0f, streetY != null ? streetY() : 1f, WetCount, wetOn ? level : 0f));
            bool holo = UndercityLandmark.Enabled && wetOn;
            Shader.SetGlobalVector(HoloId, new Vector4(UndercityLandmark.LightPos.x, UndercityLandmark.LightPos.y, UndercityLandmark.LightPos.z, UndercityLandmark.LightRange));
            var hc = UndercityLandmark.LightColor; Shader.SetGlobalVector(HoloColId, new Vector4(hc.r, hc.g, hc.b, holo ? level : 0f));
        }

        // ---- kerb map (uclook fix2, kr0 2026-11-25: "the puddles read as leopard spots"): puddles gather along kerbs and wall feet, so the shader needs to know
        // where a street's edge is. One byte a street cell (1 m): 255 at a non-open cell, falling to 0 over KerbReach metres of open street (a 4-neighbour
        // breadth-first pass, built once with the grid), as one R8 texture the shader reads in the wet-street block. Open = ground at y 0 with 3 m of air.
        public const float KerbReach = 6f, KerbBias = 0.13f;
        static byte[] kerb; static int kerbW, kerbD; Texture2D kerbTex; Hardlight.Gen.VoxelGrid kerbGrid;
        static readonly int KerbTexId = Shader.PropertyToID("_HlKerbTex"), KerbRectId = Shader.PropertyToID("_HlKerbRect");

        /// The kerb byte map of a grid (pure; tests read it).
        public static byte[] BuildKerb(Hardlight.Gen.VoxelGrid g)
        {
            int W = g.W, D = g.D; var d = new byte[W * D]; var q = new int[W * D]; int qh = 0, qt = 0; int reach = (int)KerbReach;
            for (int i = 0; i < d.Length; i++) d[i] = 255;   // 255: not reached yet
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    bool open = g.Get(x, 0, z) != 0 && g.Get(x, 1, z) == 0 && g.Get(x, 2, z) == 0 && g.Get(x, 3, z) == 0;
                    if (!open) { d[z * W + x] = 0; q[qt++] = z * W + x; }
                }
            while (qh < qt)
            {
                int i = q[qh++], x = i % W, z = i / W, dv = d[i]; if (dv >= reach) continue;
                if (x > 0 && d[i - 1] == 255) { d[i - 1] = (byte)(dv + 1); q[qt++] = i - 1; }
                if (x < W - 1 && d[i + 1] == 255) { d[i + 1] = (byte)(dv + 1); q[qt++] = i + 1; }
                if (z > 0 && d[i - W] == 255) { d[i - W] = (byte)(dv + 1); q[qt++] = i - W; }
                if (z < D - 1 && d[i + W] == 255) { d[i + W] = (byte)(dv + 1); q[qt++] = i + W; }
            }
            for (int i = 0; i < d.Length; i++) d[i] = d[i] == 255 ? (byte)0 : (byte)Mathf.RoundToInt(255f * (1f - d[i] / KerbReach));
            return d;
        }

        /// 0 in the middle of a street, 1 at its edge (the CPU twin of the shader's kerb sample; 0 where there is no map).
        public static float KerbAt(float x, float z)
        {
            if (kerb == null) return 0f;
            int cx = Mathf.FloorToInt(x), cz = Mathf.FloorToInt(z);
            if (cx < 0 || cz < 0 || cx >= kerbW || cz >= kerbD) return 0f;
            return kerb[cz * kerbW + cx] / 255f;
        }

        void BuildKerbMap(Hardlight.Gen.VoxelGrid grid)
        {
            if (grid == null || grid == kerbGrid) return;
            kerbGrid = grid; kerb = BuildKerb(grid); kerbW = grid.W; kerbD = grid.D;
            if (kerbTex != null) Destroy(kerbTex);
            kerbTex = new Texture2D(kerbW, kerbD, TextureFormat.R8, false, true) { name = "hl kerb map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            kerbTex.SetPixelData(kerb, 0); kerbTex.Apply(false, false);
            Shader.SetGlobalTexture(KerbTexId, kerbTex); Shader.SetGlobalVector(KerbRectId, new Vector4(1f / kerbW, 1f / kerbD, KerbBias, 1f));
        }

        void Rebuild(HlDressing d, Hardlight.Gen.VoxelGrid grid)
        {
            BuildKerbMap(grid);
            built = d; builtCount = d.Items.Count; builtSector = Sector(); builtLamps = lampSource != null ? lampSource().Count : 0; builtUc = d.Uc.Count; builtExtra = ExtraVersion;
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
                // the sources first: the 6 m cell dedupe was for the (off) ground plates and swallowed the shop fronts beside a sign
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f, toCam, 3.2f, 0.8f, WarmWhite, 18f);
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f + along * (p.Size.x * 0.34f), toCam, 3.2f, 0.5f, Sodium);
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 0.5f - along * (p.Size.x * 0.34f), toCam, 3.2f, 0.5f, Sodium);
                long key = Key(ctr, p.Floor); if (!taken.Add(key)) continue;
                b.Pool(ctr, along, n, Mathf.Max(3.6f, p.Size.x * 1.3f) * 0.5f, outw * 0.5f, Sodium, (byte)(b.N * 7));
            }
            // S7 round 4: every market stall lays a warm pool in front of its counter and a reflection toward the lens (emissive underside, no light)
            foreach (var p in d.Uc)
            {
                if (!UndercityPlan.IsMarketStall(p) || ((p.Group - UndercityPlan.MarketGroup) >> 16) >= 5 || b.N >= MaxPools) continue;
                var n = HlDressing.Outward(p.Dir); var along = new Vector3(-n.z, 0f, n.x);
                var ctr = new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 1.4f;
                b.Reflect(new Vector3(p.Pos.x, p.Floor + Lift, p.Pos.z) + n * 1.8f, toCam, 3.4f, 0.7f, WarmWhite);   // the source first (the pool dedupe must not drop it)
                long key = (((long)Mathf.FloorToInt(ctr.x / 3f) << 32) ^ (uint)(Mathf.FloorToInt(ctr.z / 3f) * 64)) ^ 0x77; if (!taken.Add(key)) continue;
                b.Pool(ctr, along, n, 4.4f, 4.4f, Sodium, (byte)(b.N * 11));   // reaches about 8 m into the street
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
                    b.Reflect(new Vector3(l.Head.x, l.Foot.y + Lift, l.Head.z), toCam, LampHeightM, 0.5f, WarmWhite, 10f);
                    if (!taken.Add(Key(ctr, l.Foot.y) ^ 0x5A5A)) continue;
                    b.Pool(ctr, Vector3.right, Vector3.forward, LampRadius, LampRadius, Sodium, (byte)(b.N * 5));   // the head's reflection, long and thin, toward the lens
                }
            // District 1 item 5 (`look ucsafered`): no State red on the slum ground: a red sign's lobe there goes sodium (UcSafeStreet). The S10 red
            // wash toward the hologram (Extra) is the State's own route guide and keeps its red.
            for (int i = 0; i < b.S.Count; i++) { var sc = b.S[i]; var g = UcSafeStreet.Ground(sc.C, sc.Foot, LookProfile.UcSafeRed); if (g != sc.C) { sc.C = g; b.S[i] = sc; } }
            builtSafe = LookProfile.UcSafeRed;
            b.S.AddRange(Extra);
            builtWash = LookProfile.WashSrc; builtLm = UndercityLandmark.WetVersion;
            if (builtWash) b.S.AddRange(UndercityLandmark.WetSources);   // holograms and ads change 7: the street projectors' red feet and the screens' spill
            Quads = b.N; srcs.Clear(); srcs.AddRange(b.S); ResetSlots();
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
