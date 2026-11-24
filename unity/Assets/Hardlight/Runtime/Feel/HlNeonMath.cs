using System;
using UnityEngine;

namespace Hardlight.Runtime.Feel
{
    // Cyberpunk lighting round 1 (BOARD.md plan, tech-artist): the pure twins of what the neon look draws, so EditMode tests can pin the
    // numbers the shaders use. No engine calls (Color and Vector3 are plain structs here). The shader constants match these: a source-scan
    // test reads Hardlight/InkOutline and Hardlight/InkLit and checks them against the constants below.
    //  - NeonGrade: the ink pass's base desaturation (was the Volume's -18) on everything but light; a pixel with a channel over 1 keeps its chroma.
    //  - Window*: lit window runs on facades, from a seed both co-op machines share (Raid.Seed and the level, WinSeedOf), never from time.
    //  - HazeWeight: neon haze on far geometry by linear depth and height.
    //  - LutGrade / LutMap: the night LUT (teal shadows, magenta mids, sodium highlights) with canon hues held by a hue-protect term.
    public static class HlNeonMath
    {
        // ---- grade (HlInkOutline.shader, the _HlNeon block after _HlGrade)
        public const float NeonBaseSat = 0.82f;              // 1 + HlLook.Night.Saturation / 100: the Volume's -18, moved into the ink pass
        /// Max linear channel: below the knee a pixel is a surface, above it light. Round 2: 1.25 to 1.55, so a key-lit white facade (about 1)
        /// and an ordinary spill pool stay under it and are desaturated, while windows (1.6 and up), signs (x3), lasers and lamp heads keep chroma.
        public const float EmitKneeLo = 1.25f, EmitKneeHi = 1.55f;

        /// The shader step: pc is the perceptual colour after _HlGrade, maxLinear the frame's max channel before the grade.
        public static Vector3 NeonDesat(Vector3 pc, float maxLinear)
        {
            float k = Lerp(NeonBaseSat, 1f, SmoothStep(EmitKneeLo, EmitKneeHi, maxLinear));
            float l = pc.x * 0.299f + pc.y * 0.587f + pc.z * 0.114f;
            return new Vector3(l + (pc.x - l) * k, l + (pc.y - l) * k, l + (pc.z - l) * k);
        }

        /// A linear HDR colour through the neon desaturation (perceptual space, as the ink pass grades).
        public static Color NeonGrade(Color c)
        {
            float m = Math.Max(c.r, Math.Max(c.g, c.b));
            var pc = new Vector3(Pow(c.r, 0.4545f), Pow(c.g, 0.4545f), Pow(c.b, 0.4545f));
            var o = NeonDesat(pc, m);
            return new Color(Pow(o.x, 2.2f), Pow(o.y, 2.2f), Pow(o.z, 2.2f), c.a);
        }

        // ---- windows (HlInkLit.shader, HlWindow): a facade cell is 4.2 m wide, a floor 3.6 m (the existing window grid)
        /// A floor is cut into blocks of WinBlock cells (about four runs of 2 to 4). Each block lights one run of 2 to 4 cells near its middle
        /// (hashed jitter up to WinJitter cells); blocks pair up so the two lit runs add to WinPairLit cells. So 27% of cells are lit and every
        /// floor of 48 cells stays between 20% and 34%, with no dark floors.
        public const int WinBlock = 11, WinJitter = 2, WinPairLit = 6, WinRunMin = 2, WinRunMax = 4;
        public const uint WinAccentOneIn = 12;                          // 1 lit run in 12 is violet or cyan, the rest tungsten or sodium
        public const int WinAccentRooms = 2;                            // round 2: an accent run colours its first 2 rooms only, the rest tungsten
        public const float WinEmitMin = 1.6f, WinEmitMax = 2.2f;        // per room, over the bloom threshold (1.1)
        public const float WinFadeEnd = 160f, WinFadeSpan = 80f;        // the glow fades out from 80 m to 160 m (ink detail keeps its 80 m fade)
        public const uint SaltShift = 0x68E31DA4u, SaltPair = 0xA511E9B3u;
        // linear colours (sRGB ffd08a tungsten, ffb347 sodium, ff4f9a crew pink, 38e1ff crew cyan)
        public static readonly Vector3 WinTungsten = new Vector3(1.0000f, 0.6308f, 0.2542f), WinSodium = new Vector3(1.0000f, 0.4508f, 0.0630f),
            WinViolet = new Vector3(0.5776f, 0.0742f, 1.0000f), WinCyan = new Vector3(0.0395f, 0.7529f, 1.0000f);   // violet c84dff: never crew pink ff4f9a

        /// A 64-bit hash folded to 24 bits, so a float global carries it exactly (_HlWinSeed).
        public static uint WinSeed(ulong hash) => (uint)((hash ^ (hash >> 32)) & 0xFFFFFFu);

        /// The raid's window seed from what both co-op machines get when the Raid is built (Raid.Seed and the level), never from the
        /// district's live state (District.Hash() folds in chunk HP, so it differs once anything took damage) or from time.
        public static uint WinSeedOf(int raidSeed, int level) { unchecked { return WinSeed(((ulong)(uint)raidSeed * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)level << 40) ^ 0xD1B54A32D192ED03UL); } }

        /// PCG hash (one round), the same in HlInkLit.
        public static uint Pcg(uint v)
        {
            unchecked
            {
                uint s = v * 747796405u + 2891336453u;
                uint w = ((s >> (int)((s >> 28) + 4u)) ^ s) * 277803737u;
                return (w >> 22) ^ w;
            }
        }

        public static uint Hash3(uint seed, int a, int b) { unchecked { return Pcg(Pcg(Pcg(seed) ^ (uint)a) ^ (uint)b); } }

        static int FloorDiv(int x, int d) => x >= 0 ? x / d : -((-x + d - 1) / d);

        /// The lit run's hash for a cell (0 when the cell is dark); pos is the cell's index in its block.
        static bool Run(uint seed, int row, int cell, out uint h, out int pos) => Run(seed, row, cell, out h, out pos, out _);
        static bool Run(uint seed, int row, int cell, out uint h, out int pos, out int start)
        {
            unchecked
            {
                int sh = (int)(Hash3(seed ^ SaltShift, row, 0) % (uint)WinBlock);
                int x = cell + sh;
                int blk = FloorDiv(x, WinBlock);
                pos = x - blk * WinBlock;
                int pair = FloorDiv(blk, 2);
                int parity = blk - pair * 2;
                uint hp = Hash3(seed ^ SaltPair, row, pair);
                int l0 = WinRunMin + (int)(hp % 3u);
                int len = parity == 0 ? l0 : WinPairLit - l0;
                h = Hash3(seed, row, blk);
                int st = (WinBlock - len) / 2 + (int)((h >> 4) % (uint)(2 * WinJitter + 1)) - WinJitter;
                start = st;
                return pos >= st && pos < st + len;
            }
        }

        public static bool WindowLit(uint seed, int row, int cell) => Run(seed, row, cell, out _, out _);

        /// True when the lit run that holds this cell is a violet or cyan one (false for a dark cell), whatever room of the run it is.
        public static bool WindowAccentRun(uint seed, int row, int cell) => Run(seed, row, cell, out uint h, out _) && (h >> 12) % WinAccentOneIn == 0u;

        /// True when this room glows violet or cyan: an accent run's first WinAccentRooms rooms.
        public static bool WindowAccent(uint seed, int row, int cell) => Run(seed, row, cell, out uint h, out int pos, out int st) && (h >> 12) % WinAccentOneIn == 0u && pos - st < WinAccentRooms;

        /// The room's emission scale in [WinEmitMin, WinEmitMax] (0 for a dark cell).
        public static float WindowEmission(uint seed, int row, int cell)
        {
            if (!Run(seed, row, cell, out uint h, out int pos)) return 0f;
            uint hr; unchecked { hr = Pcg(h ^ ((uint)pos * 0x9E3779B9u)); }
            return WinEmitMin + (WinEmitMax - WinEmitMin) * (hr & 255u) / 255f;
        }

        /// The linear HDR glow of the room at (floor row, cell): colour per run, emission per room; black when dark.
        public static Color WindowGlow(uint seed, int row, int cell)
        {
            if (!Run(seed, row, cell, out uint h, out int pos, out int st)) return Color.black;
            bool acc = (h >> 12) % WinAccentOneIn == 0u && pos - st < WinAccentRooms;
            Vector3 c = acc ? (((h >> 20) & 1u) == 0u ? WinViolet : WinCyan) : (((h >> 16) & 3u) == 0u ? WinSodium : WinTungsten);
            float e = WindowEmission(seed, row, cell);
            return new Color(c.x * e, c.y * e, c.z * e, 1f);
        }

        /// Day to night: the room's own switch-on hash in [0, 1] (bits 16 to 23 of the room hash, which nothing else reads), or -1 for a dark cell.
        /// Room k lights when HlDayNight.RoomOn(window schedule, this) says so; HlInkLit's HlWindow mirrors it. A function of the seed, the row and the
        /// cell only, so every co-op machine lights the same rooms at the same blend.
        public static float RoomStagger(uint seed, int row, int cell)
        {
            if (!Run(seed, row, cell, out uint h, out int pos)) return -1f;
            uint hr; unchecked { hr = Pcg(h ^ ((uint)pos * 0x9E3779B9u)); }
            return ((hr >> 16) & 255u) / 255f;
        }

        /// The room's glow at window schedule w (HlDayNight.Windows): WindowGlow scaled by its share lit; black while it is not its turn.
        public static Color WindowGlowAt(uint seed, int row, int cell, float w)
        {
            float r = RoomStagger(seed, row, cell);
            if (r < 0f) return Color.black;
            float k = HlDayNight.RoomOn(w, r);
            var g = WindowGlow(seed, row, cell);
            return new Color(g.r * k, g.g * k, g.b * k, 1f);
        }

        public static float WindowFade(float distance) => Clamp01((WinFadeEnd - distance) / WinFadeSpan);

        /// Polish (review round 2 note): far rooms thin out by count, not by emission: a lit room shows at this distance when its room hash
        /// falls under WindowFade, and keeps its full emission, so it stays above the grade knee (HlInkLit pre-divides it by the fog too).
        public static bool WindowVisibleAt(uint seed, int row, int cell, float distance)
        {
            if (!Run(seed, row, cell, out uint h, out int pos)) return false;
            uint hr; unchecked { hr = Pcg(h ^ ((uint)pos * 0x9E3779B9u)); }
            return ((hr >> 8) & 255u) / 256f < WindowFade(distance);
        }

        /// The shader's fog offset for the windows: 1 / max(fog intensity, 0.5).
        public static float FogKeep(float fogIntensity) => 1f / Math.Max(fogIntensity, 0.5f);

        /// The shader's fog compensation at window schedule x: FogKeep eased in over the first 1/8 of the schedule (`lerp(1, keep, saturate(x * 8))`),
        /// so the day cells do not jump when the window schedule leaves 0.
        public static float FogKeepAt(float fogIntensity, float x) => Lerp(1f, FogKeep(fogIntensity), Clamp01(x * 8f));

        // ---- spill on a wall (HlInkLit.shader, the additional-light loop; HlNeonSpill.SpillColour)
        /// Round 2 (review must-fix 2: pink spill on warm brick read government red): a spill light (layer exactly SpillLayer) shades with the
        /// albedo's chroma cut to SpillChroma, so the pool takes the sign's hue, not the brick's; and a crew-pink sign's spill is tinted magenta.
        public const float SpillChroma = 0.3f;
        public static readonly Color SpillMagenta = new Color(1f, 0.31f, 0.847f);   // sRGB ff4fd8: blue within 0.3 of red, never IsGovernmentRed
        public const float SpillPinkHue = 334.4f, SpillPinkReach = 25f;

        /// The colour a sign's spill light takes (sRGB in, sRGB out): pinks within SpillPinkReach degrees of crew pink go magenta, others stay.
        public static Color SpillColour(Color sign)
        {
            Hsv(sign, out float h, out float s, out _);
            return s > 0.35f && HueGap(h, SpillPinkHue) < SpillPinkReach ? SpillMagenta : sign;
        }

        /// The ink bands of a spill light's pool at attenuation a: the outer band keeps a hard edge at 0.04-0.07 and grows from 0.25 to 0.45 as
        /// the wall gets closer (it falls off with distance), a small inner core adds 0.2 from 0.35. At most 0.65 (other lights: 0.55 + 0.45).
        public static float SpillBand(float a) => SmoothStep(0.04f, 0.07f, a) * (0.25f + 0.2f * Clamp01(a / 0.3f)) + SmoothStep(0.35f, 0.4f, a) * 0.2f;

        /// One additional light's pool term on a surface, as HlInkLit adds it (linear): (albedo' x 0.7 + 0.08) x light x pool, where albedo' keeps
        /// SpillChroma of its chroma for a spill light and all of it for any other light.
        public static Vector3 PoolTerm(Vector3 albedo, Vector3 light, float pool, bool spill)
        {
            if (spill) { float l = albedo.x * 0.2126f + albedo.y * 0.7152f + albedo.z * 0.0722f; albedo = new Vector3(Lerp(l, albedo.x, SpillChroma), Lerp(l, albedo.y, SpillChroma), Lerp(l, albedo.z, SpillChroma)); }
            return new Vector3((albedo.x * 0.7f + 0.08f) * light.x * pool, (albedo.y * 0.7f + 0.08f) * light.y * pool, (albedo.z * 0.7f + 0.08f) * light.z * pool);
        }

        /// The ink pass's non-sky grade (HlInkOutline.shader, perceptual space), for tests on shaded colours: S-curve, saturation, slate darks,
        /// cream lights, gain and lift (grade = _HlGrade), the neon desaturation when neon, the soft shoulder. Linear HDR in, perceptual out.
        public static Color InkGrade(Color linear, Vector4 grade, bool neon)
        {
            var pc = new Vector3(Pow(linear.r, 0.4545f), Pow(linear.g, 0.4545f), Pow(linear.b, 0.4545f));
            float pl = Dot(pc);
            pc = new Vector3(Lerp(pc.x, SmoothStep(0f, 1f, pc.x), grade.x), Lerp(pc.y, SmoothStep(0f, 1f, pc.y), grade.x), Lerp(pc.z, SmoothStep(0f, 1f, pc.z), grade.x));
            pc = new Vector3(Lerp(pl, pc.x, grade.y), Lerp(pl, pc.y, grade.y), Lerp(pl, pc.z, grade.y));
            float k = SmoothStep(0.4f, 0f, pl) * 0.45f; pc = new Vector3(Lerp(pc.x, pc.x * 0.9f, k), Lerp(pc.y, pc.y * 0.94f, k), Lerp(pc.z, pc.z * 1.06f, k));
            k = SmoothStep(0.55f, 0.95f, pl) * 0.5f; pc = new Vector3(Lerp(pc.x, pc.x * 1.06f, k), Lerp(pc.y, pc.y * 1.02f, k), Lerp(pc.z, pc.z * 0.94f, k));
            pc = pc * grade.z + new Vector3(grade.w, grade.w, grade.w);
            if (neon) pc = NeonDesat(pc, Math.Max(linear.r, Math.Max(linear.g, linear.b)));
            pc = new Vector3(pc.x * (1f - 0.22f * SmoothStep(0.6f, 1f, pc.x)), pc.y * (1f - 0.22f * SmoothStep(0.6f, 1f, pc.y)), pc.z * (1f - 0.22f * SmoothStep(0.6f, 1f, pc.z)));
            return new Color(pc.x, pc.y, pc.z, linear.a);
        }
        static float Dot(Vector3 p) => p.x * 0.299f + p.y * 0.587f + p.z * 0.114f;

        // ---- haze (HlInkOutline.shader, HlNeonHaze): far geometry takes the neon lobes, nothing within HazeNear metres
        public const float HazeNear = 60f, HazeFar = 220f, HazeMax = 0.35f, HazeLowY = 20f, HazeHighY = 140f, HazeTopKeep = 0.35f;

        /// Weight of the haze at a linear eye depth (m) and a world height (m): 0 to HazeNear, up to HazeMax at HazeFar; tower tops keep
        /// HazeTopKeep of it, so the sky line stays navy.
        public static float HazeWeight(float depth, float y)
            => HazeMax * SmoothStep(HazeNear, HazeFar, depth) * Lerp(1f, HazeTopKeep, SmoothStep(HazeLowY, HazeHighY, y));

        // ---- LUT (HlLut, a 1024 x 32 strip on a URP ColorLookup; LDR grading looks it up in sRGB)
        public const float LutContribution = 0.5f;
        public static readonly Vector3 LutTeal = new Vector3(-0.05f, 0.03f, 0.06f), LutMagenta = new Vector3(0.06f, -0.03f, 0.05f), LutSodium = new Vector3(0.06f, 0.02f, -0.06f);
        /// Canon hues held by the hue-protect term (degrees): crew pink ff4f9a, crew cyan 38e1ff, government red e0283c.
        public static readonly float[] ProtectHues = { 334.4f, 189.0f, 353.5f };
        public const float ProtectInner = 12f, ProtectOuter = 28f;

        /// The full-strength LUT entry for an sRGB colour in [0,1]: the split tone by luma, pulled back to identity near the canon hues.
        public static Color LutGrade(Color s)
        {
            float l = 0.2126f * s.r + 0.7152f * s.g + 0.0722f * s.b;
            float ws = (1f - SmoothStep(0f, 0.45f, l)) * SmoothStep(0f, 0.1f, l);   // ink black stays black
            float wh = SmoothStep(0.55f, 1f, l);
            float wm = Math.Max(0f, 1f - (1f - SmoothStep(0f, 0.45f, l)) - wh);
            Vector3 off = LutTeal * ws + LutMagenta * wm + LutSodium * wh;
            var g = new Color(Clamp01(s.r + off.x), Clamp01(s.g + off.y), Clamp01(s.b + off.z), s.a);
            float p = Protect(s);
            return new Color(Lerp(g.r, s.r, p), Lerp(g.g, s.g, p), Lerp(g.b, s.b, p), s.a);
        }

        // ---- the Undercity's night LUT (look swarm S3, 2026-11-23). The flat look has no board grade, so a bright albedo (the cream podium, a pale
        // facade) stays pale under any exposure that keeps the dark streets readable. This LUT compresses the middle and the upper-middle of the
        // luma (a pale surface falls to about half), lets full white through (a clipped window or sign stays white), splits the tone teal in the
        // shadows and sodium in the highlights, and holds the crew pink and cyan, the State red and the sodium and stall oranges at identity,
        // so signs, pools and lit rooms are the brightest things in the frame.
        public static readonly float[] UcProtectHues = { 334.4f, 189.0f, 353.5f, 30f, 42f };
        public static readonly Vector3 UcTeal = new Vector3(-0.025f, 0.02f, 0.045f), UcSodium = new Vector3(0.02f, 0.008f, -0.02f);
        public const float UcSquash = 0.68f, UcSquashLo = 0.12f, UcSquashHi = 0.72f, UcWhiteFrom = 0.64f;
        /// The luma curve: the identity below UcSquashLo, down to 1 - UcSquash of itself by UcSquashHi, back to the identity from UcWhiteFrom to 1.
        public static float UcCurve(float l) => Lerp(l * (1f - UcSquash * SmoothStep(UcSquashLo, UcSquashHi, l)), l, SmoothStep(UcWhiteFrom, 1f, l)) * (1f - 0.16f * SmoothStep(0.04f, 0.18f, l) * (1f - SmoothStep(0.35f, 0.55f, l)));   // and the dark asphalt a third lower: the smears carry the contrast
        public static Color LutGradeUc(Color s)
        {
            float l = 0.2126f * s.r + 0.7152f * s.g + 0.0722f * s.b;
            float k = l > 1e-4f ? UcCurve(l) / l : 1f;
            float ws = (1f - SmoothStep(0f, 0.4f, l)) * SmoothStep(0f, 0.08f, l), wh = SmoothStep(0.45f, 0.95f, l);
            Vector3 off = UcTeal * ws + UcSodium * wh;
            var g = new Color(Clamp01(s.r * k + off.x), Clamp01(s.g * k + off.y), Clamp01(s.b * k + off.z), s.a);
            // dark indigo asphalt goes neutral teal-grey (the street read violet): cut red and blue a little on the dark, low-chroma lumas
            float dg = (1f - SmoothStep(0.18f, 0.5f, l)) * (1f - SmoothStep(0.2f, 0.45f, (Math.Max(s.r, Math.Max(s.g, s.b)) - Math.Min(s.r, Math.Min(s.g, s.b))) / Math.Max(l, 0.05f)));
            g = new Color(g.r * Lerp(1f, 0.84f, dg), g.g * Lerp(1f, 1.04f, dg), g.b * Lerp(1f, 0.8f, dg), s.a);
            // a pale warm surface (the podium under the sodium key) goes to cool concrete, not mud: pull the mid and upper-mid lumas toward a teal grey
            float dz = 0.45f * SmoothStep(0.25f, 0.65f, l) * (1f - SmoothStep(0.85f, 1f, l)), gl = 0.2126f * g.r + 0.7152f * g.g + 0.0722f * g.b;
            g = new Color(Lerp(g.r, gl * 0.92f, dz), Lerp(g.g, gl * 1.0f, dz), Lerp(g.b, gl * 1.08f, dz), s.a);
            Hsv(s, out float h, out float sat, out float v);
            // the crew and State hues hold from sat 0.35; the sodium and stall oranges only from sat 0.6 (a tan podium is pale orange: it must fall, a neon sign must not)
            float p = 0f;
            for (int i = 0; i < UcProtectHues.Length; i++)
            {
                float nearH = 1f - SmoothStep(ProtectInner, ProtectOuter, HueGap(h, UcProtectHues[i]));
                p = Math.Max(p, nearH * (i < 3 ? SmoothStep(0.35f, 0.6f, sat) : SmoothStep(0.45f, 0.7f, sat)));
            }
            p *= SmoothStep(0.15f, 0.3f, v);
            // an emissive (a lit sign, window, lamp head or slot clips toward 1 in the LDR frame) keeps its colour whatever its hue: the street is dark, the lights are not
            float mxc = Math.Max(s.r, Math.Max(s.g, s.b));
            p = Math.Max(p, SmoothStep(0.7f, 0.82f, mxc) * SmoothStep(0.28f, 0.45f, sat));
            // pure white emissive (S9's figure, the State banners): all three channels high stays white (the exposure lands a clipped 1.0 at about 0.81)
            p = Math.Max(p, SmoothStep(0.66f, 0.76f, Math.Min(s.r, Math.Min(s.g, s.b))));
            return new Color(Lerp(g.r, s.r, p), Lerp(g.g, s.g, p), Lerp(g.b, s.b, p), s.a);
        }

        /// What URP draws: lerp(c, LUT(c), contribution) in sRGB.
        public static Color LutMap(Color s, float contribution = LutContribution)
        {
            var g = LutGrade(s);
            return new Color(Lerp(s.r, g.r, contribution), Lerp(s.g, g.g, contribution), Lerp(s.b, g.b, contribution), s.a);
        }

        /// 1 on saturated colours near a canon hue, 0 on the slate facades.
        public static float Protect(Color s)
        {
            Hsv(s, out float h, out float sat, out float v);
            float near = 0f;
            foreach (var ph in ProtectHues) near = Math.Max(near, 1f - SmoothStep(ProtectInner, ProtectOuter, HueGap(h, ph)));
            return near * SmoothStep(0.35f, 0.6f, sat) * SmoothStep(0.15f, 0.3f, v);
        }

        // ---- helpers (HLSL semantics)
        public static float SmoothStep(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Clamp01(float x) => x < 0f ? 0f : (x > 1f ? 1f : x);
        static float Pow(float x, float e) => (float)Math.Pow(Math.Max(x, 0f), e);
        public static float HueGap(float a, float b) { float d = Math.Abs(a - b) % 360f; return d > 180f ? 360f - d : d; }

        /// Hue in degrees, saturation and value (HSV), without the engine.
        public static void Hsv(Color c, out float h, out float s, out float v)
        {
            float mx = Math.Max(c.r, Math.Max(c.g, c.b)), mn = Math.Min(c.r, Math.Min(c.g, c.b)), d = mx - mn;
            v = mx; s = mx > 0f ? d / mx : 0f;
            if (d <= 0f) { h = 0f; return; }
            if (mx == c.r) h = 60f * (((c.g - c.b) / d) % 6f);
            else if (mx == c.g) h = 60f * ((c.b - c.r) / d + 2f);
            else h = 60f * ((c.r - c.g) / d + 4f);
            if (h < 0f) h += 360f;
        }
    }
}
