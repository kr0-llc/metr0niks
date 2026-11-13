using Hardlight.InkKit;
using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // The Hardlight ink look against art/boards-hardlight/ink-*.jpg. It re-tunes what HlRunner built (InkPoc's InkLook
    // globals, the Volume, fog, moon) without editing InkPoc, and swaps InkPoc's outline pass for Hardlight's
    // weighted one (heavy silhouettes, fine interior lines). It frames the chase camera over the shoulder with the
    // mech lower-left, and feeds the see-through stipple (blockers between the camera and the mech fade; GF-3).
    public sealed class HlLook : MonoBehaviour
    {
        /// Ink look v2 (feedback/synthetic/tech-artist/2026-11-04-ink-look-review.md, built 2026-11-05): the actor jump-flood
        /// silhouette, one-sided world lines, two-tone ramp, SSAO hatching, paper and warm ink, tonal distance fade, two-tone
        /// crew palettes. False draws the old look exactly; flipping it in Play swaps the shaders at once and re-runs InkGrade.
        public static bool InkV2 = true;

        /// The rendering layer bit that marks actor renderers (mechs, enemies) for the jump-flood mask. Bit 8: bits 0 to 7 are
        /// the light layers in TagManager. Set by TripoKit.Mount and, on enemy primitives, EnemyView.MarkActorParts.
        public const uint ActorLayer = 1u << 8;
        /// Enemy parts carry this bit as well as ActorLayer: the actor mask marks them, so their silhouette line is thinner than the mechs'.
        public const uint EnemyLayer = 1u << 9;
        /// Cyberpunk lighting round 1: the neon spill lights carry only this rendering layer ("Light Layer 1" in TagManager, unused before),
        /// and only district and dressing renderers carry it, so a sign never lights an enemy or a mech. HlInkLit checks it (_LIGHT_LAYERS).
        public const uint SpillLayer = 1u << 1;
        /// The neon look runs only when both switches are on (LookProfile.Neon off is the ambience look exactly).
        public static bool NeonOn => LookProfile.Night && LookProfile.Neon;

        [Header("Lines (px at 1080p)")]
        public float Silhouette = 3f, Interior = 0.9f, InteriorDarkness = 0.7f, ThinFrom = 30f;
        [Tooltip("Ink v2: the actor silhouette, px at 1080p (the Jet Set Radio line)")]
        public float ActorLine = 6f;
        /// The enemies' silhouette line in px at 1080p (mechs keep ActorLine). Kr0 2026-11-12: "still sort of thick on the enemies".
        public float EnemyLine = DefaultEnemyLine;
        public const float DefaultEnemyLine = 3.2f, EnemyThinFrom = 20f, EnemyThinSpan = 120f, EnemyFarMul = 0.55f;
        [Tooltip("Ink v2 A/B (mirrors HlLook.InkV2; F11 flips it in Play)")]
        public bool InkV2On = true;
        [Header("See-through")]
        public bool SeeThrough = true;
        public float SeeRadius = 6.5f, SeeKeep = 0.18f, SeeStop = 4.5f;
        [Header("Sky haze")]
        public Color SkyHaze = new Color(0.95f, 0.3f, 0.62f, 0.32f);

        // ---- the look profile (BOARD.md, District ambience item 3): HlLook owns sky, fog, ambient, background, key light and _HlSky.
        // ApplyProfile runs after Init and after every runner.InkGrade() this component triggers, so it wins over InkGrade's day
        // block until CR-1 moves that block here. Night (LookProfile.Night, default on) is the district's base look: indigo cloud with
        // a pink lobe left and a cyan lobe right of the camera, cool moon key, facades 18 points desaturated so neon is the only
        // saturated light, rain and sodium lamps (HlWeather). Day is today's values (the ink v2 numbers InkGrade writes).
        public struct LookValues
        {
            public Color FogColor; public float FogStart, FogEnd;
            public Color Ambient, Background, Key; public float KeyIntensity;
            public Color SkyTop, SkyBottom;      // sRGB; InkLook takes them linear
            public Color Haze;                   // _HlSky: rgb the bounce colour, a its weight
            public Color LobePink, LobeCyan; public float Lobes;   // the two neon lobes in the cloud and the skyline haze (0 = the one haze of today)
            public float Saturation;             // ColorAdjustments
            // Round 2 (cold review): HlInkLit's lit band is albedo x lerp(1, key, 0.35) and its shadow band albedo x the InkLook shadow
            // tint, so ambient never reaches a facade and the key's intensity counts for a third. Night darkens facades through the three
            // knobs that do reach them: the shadow tint, the key, and the outline pass's grade (gain, lift). Day leaves InkGrade's values.
            public bool Facade;                  // write the three below (night only)
            public Color ShadowTint;             // sRGB; InkLook takes it linear
            public float PaperTint;              // cream show-through (InkGrade v2: 0.2); lower at night so the paper does not lift the darks
            public Vector4 Grade;                // _HlGrade: x S-curve, y saturation, z gain, w lift (perceptual)
        }

        public static readonly LookValues Night = new LookValues
        {
            FogColor = new Color(0.16f, 0.16f, 0.30f), FogStart = 120f, FogEnd = 600f,
            Ambient = new Color(0.26f, 0.27f, 0.42f), Background = new Color(0.06f, 0.06f, 0.17f),
            Key = new Color(0.7f, 0.78f, 1.0f), KeyIntensity = 0.55f,
            SkyTop = new Color(0.05f, 0.06f, 0.16f), SkyBottom = new Color(0.22f, 0.17f, 0.36f),
            Haze = new Color(0.62f, 0.42f, 0.82f, 0.35f),
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 1.6f,
            Saturation = -18f,
            Facade = true, ShadowTint = new Color(0.56f, 0.58f, 0.76f), PaperTint = 0.08f, Grade = new Vector4(0.36f, 1.34f, 0.9f, 0.035f),
        };

        public static readonly LookValues Day = new LookValues
        {
            FogColor = new Color(0.43f, 0.47f, 0.63f), FogStart = 160f, FogEnd = 680f,
            Ambient = new Color(0.34f, 0.37f, 0.5f), Background = new Color(0.5f, 0.52f, 0.68f),
            Key = HlPalette.Hex("f4ecdc"), KeyIntensity = 1.2f,
            SkyTop = new Color(0.4f, 0.46f, 0.62f), SkyBottom = new Color(0.64f, 0.67f, 0.79f),
            Haze = new Color(1f, 0.5f, 0.78f, 0.12f),
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 0f,
            Saturation = 0f,
        };

        public static LookValues Values(bool night) => night ? Night : Day;

        /// The profile last applied (tests and the dev console read it); -1 before the first ApplyProfile.
        public int Applied { get; private set; } = -1;
        public HlWeather Weather { get; private set; }
        static readonly int SkyNeonId = Shader.PropertyToID("_HlSkyNeon"), SkyPinkId = Shader.PropertyToID("_HlSkyPink"), SkyCyanId = Shader.PropertyToID("_HlSkyCyan"), GradeId = Shader.PropertyToID("_HlGrade");

        /// Writes the look profile (night or day) over whatever InkGrade and Init left: sky, fog, ambient, background, key light,
        /// _HlSky and its lobes, the grade's saturation, the weather. Day under ink v1 keeps InkGrade's v1 values (only the lobes and weather are set).
        public void ApplyProfile()
        {
            bool night = LookProfile.Night;
            var v = Values(night);
            if (ink == null) ink = FindAnyObjectByType<InkLook>();   // Init finds it; a profile applied before Init (or in a test) looks it up here
            if (night || InkV2)
            {
                RenderSettings.fogColor = v.FogColor; RenderSettings.fogStartDistance = v.FogStart; RenderSettings.fogEndDistance = v.FogEnd;
                RenderSettings.ambientLight = v.Ambient;
                if (runner != null && runner.Cam != null) runner.Cam.backgroundColor = v.Background;
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                    if (l.type == LightType.Directional) { l.color = v.Key; l.intensity = v.KeyIntensity; }
                if (ink != null)
                {
                    ink.skyTop = v.SkyTop.linear; ink.skyBottom = v.SkyBottom.linear;
                    if (v.Facade) { ink.shadowTint = v.ShadowTint.linear; ink.paperTint = v.PaperTint; }
                    ink.Apply();
                }
                if (v.Facade) Shader.SetGlobalVector(GradeId, v.Grade);
                SkyHaze = v.Haze;
                var vol = FindAnyObjectByType<Volume>();
                if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet(out ColorAdjustments grade))
                {
                    if (!satSaved) { satSaved = true; satOrig = grade.saturation.value; }     // restored on destroy: the shared Volume asset is not left dirty
                    grade.saturation.Override(NeonOn ? 0f : v.Saturation);   // neon: the base desaturation moves into the ink pass (emissive exempt)
                }
            }
            ApplyNeon();
            Shader.SetGlobalVector(SkyPinkId, v.LobePink); Shader.SetGlobalVector(SkyCyanId, v.LobeCyan);
            lobes = v.Lobes;
            Shader.SetGlobalVector(SkyId, SkyHaze);
            if (Weather != null) Weather.Apply(night);
            if (runner != null && runner.DistrictView != null) runner.DistrictView.Recolour();
            TripoKit.RegradeGov();
            Applied = night ? 1 : 0;
        }
        float lobes; bool satSaved; float satOrig;

        // ---- Cyberpunk lighting round 1 (BOARD.md plan, tech-artist): the ink-pass grade and haze (_HlNeon), window runs (_HlWinSeed),
        // sign spill (HlNeonSpill), bloom and LUT (HlNeonPost). All off when NeonOn is false.
        static readonly int NeonId = Shader.PropertyToID("_HlNeon"), WinSeedId = Shader.PropertyToID("_HlWinSeed");
        HlNeonPost neonPost; HlNeonSpill spill;
        Hardlight.Sim.Raid seedRaid; uint winSeed;
        public HlNeonSpill Spill => spill;
        public HlNeonPost NeonPost => neonPost;
        public uint WinSeed => winSeed;
        void ApplyNeon()
        {
            bool neon = NeonOn;
            Shader.SetGlobalVector(NeonId, new Vector4(neon ? 1f : 0f, HlNeonMath.NeonBaseSat, 0f, 0f));
            Shader.SetGlobalFloat(WinSeedId, winSeed);
            if (neonPost == null) neonPost = new HlNeonPost();
            var vol = FindAnyObjectByType<Volume>();
            neonPost.Apply(vol != null ? vol.sharedProfile : null, neon);
            if (spill != null) spill.SetOn(neon);
        }
        // The window seed: from what the Raid was built with (Raid.Seed and LevelNo, the same on every co-op machine at Setup), so it does
        // not matter on which frame a machine first sees the raid. Never District.Hash() (it folds in chunk HP), time or an unseeded random.
        public static uint WinSeedFor(Hardlight.Sim.Raid raid) => raid == null ? 0u : HlNeonMath.WinSeedOf(raid.Seed, raid.LevelNo);
        void SeedWindows() => SeedWindows(runner != null ? runner.Raid : null);
        public void SeedWindows(Hardlight.Sim.Raid raid)
        {
            if (raid == null || raid == seedRaid) return;
            seedRaid = raid; winSeed = WinSeedFor(raid);
            Shader.SetGlobalFloat(WinSeedId, winSeed);
        }

        // A look switch flipped (the `look` dev command): the day block is InkGrade's until CR-1, so re-run it, then the profile.
        // InkGradeHook stands in for runner.InkGrade (tests set it to prove ApplyProfile runs after it and wins).
        public System.Action InkGradeHook;
        void OnLookChanged() { if (InkGradeHook != null) InkGradeHook(); else if (runner != null) runner.InkGrade(); ApplyProfile(); }
        public void Subscribe() { LookProfile.Changed -= OnLookChanged; LookProfile.Changed += OnLookChanged; }
        public void Unsubscribe() { LookProfile.Changed -= OnLookChanged; }

        HlRunner runner;
        Material outlineMat, jfaMat;
        Texture2D paperTex;
        InkOutlinePass pass;
        InkLook ink;
        bool appliedV2;
        static readonly int FocusId = Shader.PropertyToID("_HlFocus"), FadeId = Shader.PropertyToID("_HlFade"),
            LineId = Shader.PropertyToID("_HlLine"), SkyId = Shader.PropertyToID("_HlSky"),
            InkV2Id = Shader.PropertyToID("_HlInkV2"), PaperTexId = Shader.PropertyToID("_HlPaperTex");

        public void Init(HlRunner r)
        {
            runner = r;
            ink = FindAnyObjectByType<InkLook>();
            if (ink != null)
            {
                ink.injectPass = false;               // Hardlight's own pass below draws the lines
                ink.lineBoil = 0.4f; ink.boilFps = 8f; ink.lineDarkness = 0.95f;
                ink.depthSensitivity = 7f; ink.normalSensitivity = 1.3f; ink.depthThreshold = 0.2f; ink.normalThreshold = 0.5f;
                ink.lineColor = new Color(0.05f, 0.04f, 0.09f);
                ink.wash = 0.38f; ink.litThreshold = 0.4f; ink.midThreshold = 0.1f; ink.rampWobble = 0.1f;
                ink.shadowTint = new Color(0.43f, 0.44f, 0.64f);
                ink.hatch = 0.3f; ink.hatchPerMetre = 2.2f; ink.hatchColor = new Color(0.1f, 0.09f, 0.2f);
                ink.paperGrain = 0.08f; ink.paperTint = 0.05f; ink.paperFibre = 0.04f;
                ink.skyTop = new Color(0.07f, 0.07f, 0.15f); ink.skyBottom = new Color(0.2f, 0.19f, 0.32f);
                ink.Apply();
            }
            outlineMat = CoreUtils.CreateEngineMaterial(HlPalette.Outline);
            var jfaShader = HlShaderRefs.Find("Hardlight/InkJfa");
            if (jfaShader != null) jfaMat = CoreUtils.CreateEngineMaterial(jfaShader);
            paperTex = MakePaper(512);
            if (outlineMat != null) outlineMat.SetTexture(PaperTexId, paperTex);
            pass = new InkOutlinePass(outlineMat) { JfaMaterial = jfaMat, ActorLayer = ActorLayer, EnemyLayer = EnemyLayer, EnemyLinePx = ActorLinePx(DefaultEnemyLine, 1080) };
            InkV2On = InkV2;
            appliedV2 = InkV2;
            Shader.SetGlobalFloat(InkV2Id, InkV2 ? 1f : 0f);
            RenderPipelineManager.beginCameraRendering += Enqueue;

            RenderSettings.fogColor = new Color(0.17f, 0.17f, 0.28f);
            RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 380f;
            RenderSettings.ambientLight = new Color(0.27f, 0.28f, 0.4f);
            if (r.Cam != null) r.Cam.backgroundColor = new Color(0.08f, 0.08f, 0.18f);
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional) { l.color = new Color(0.86f, 0.88f, 1f); l.intensity = 1.2f; }

            var vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.sharedProfile != null)
            {
                var p = vol.sharedProfile;
                if (p.TryGet(out Bloom bloom)) { bloom.threshold.Override(1.0f); bloom.intensity.Override(1.25f); bloom.scatter.Override(0.5f); }
                if (p.TryGet(out Vignette vig)) { vig.intensity.Override(0.36f); vig.color.Override(new Color(0.05f, 0.03f, 0.12f)); }
                if (p.TryGet(out ColorAdjustments grade)) { grade.contrast.Override(20f); grade.saturation.Override(-4f); grade.colorFilter.Override(new Color(0.98f, 0.98f, 1f)); }
                if (p.TryGet(out SplitToning split)) { split.shadows.Override(new Color(0.42f, 0.42f, 0.56f)); split.highlights.Override(new Color(0.52f, 0.5f, 0.5f)); split.balance.Override(-20f); }
            }

            // over the shoulder: the mech sits lower-left and the crosshair has the centre of the screen (ink-gameplay.jpg);
            // blockers between the lens and the mech stipple out, so the camera only pulls in for a wall right behind it
            var c = r.Chase;
            c.Distance = 22f; c.Height = 11.5f; c.Shoulder = 7.5f; c.MinDistance = 15f; c.WallGap = 1.2f; c.Fov = 56f; c.FovUnderDeck = 66f;

            Weather = gameObject.AddComponent<HlWeather>(); Weather.Init(r);
            spill = gameObject.AddComponent<HlNeonSpill>();
            var feel = GetComponent<HlFeel>();
            spill.Init(() => feel != null ? feel.Dressing : null, () => runner != null ? runner.Cam : null);
            SeedWindows();
            Subscribe();
            ApplyProfile();   // and again on the first LateUpdate: HlRunner.InkGrade runs once after this Init (HlRunner.cs:102) and writes the day block
        }

        // a near-level look down the street at the start of a raid (the boards' eye line); the mouse takes it from there
        public const float StartPitch = 5f;

        void OnDestroy()
        {
            LookProfile.Changed -= OnLookChanged;
            if (satSaved) { var vol = FindAnyObjectByType<Volume>(); if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet(out ColorAdjustments g0)) g0.saturation.Override(satOrig); }
            if (neonPost != null) { var vol = FindAnyObjectByType<Volume>(); neonPost.Release(vol != null ? vol.sharedProfile : null); }   // bloom back, no ColorLookup, LUT freed
            Shader.SetGlobalVector(NeonId, Vector4.zero);
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            Shader.SetGlobalVector(FadeId, Vector4.zero);
            if (outlineMat != null) CoreUtils.Destroy(outlineMat);
            if (jfaMat != null) CoreUtils.Destroy(jfaMat);
            if (paperTex != null) Destroy(paperTex);
            Shader.SetGlobalFloat(InkV2Id, 0f);
            if (ink != null) ink.injectPass = true;
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (outlineMat == null || InkOutlineFeature.FeatureActive) return;
            if (cam.cameraType != CameraType.Game && cam.cameraType != CameraType.SceneView) return;
            // the jump flood only for the raid camera (not the SceneView or any other camera); recorded after this callback
            pass.ActorLines = InkV2 && jfaMat != null && runner != null && cam == runner.Cam;
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        /// The actor line in pixels at this screen height (ActorLine is px at 1080p), clamped to what the flood covers well.
        public static float ActorLinePx(float at1080, int screenHeight)
            => Mathf.Clamp(at1080 * Mathf.Max(0.6f, screenHeight / 1080f), 1.5f, 24f);

        /// An enemy's line in pixels at a screen height and an eye distance in metres: the 1080p width scaled like ActorLinePx,
        /// thinning from EnemyThinFrom to EnemyFarMul of it over EnemyThinSpan m. Mirrors Hardlight/InkOutline.
        public static float EnemyLinePx(float at1080, int screenHeight, float eyeDepth)
            => ActorLinePx(at1080, screenHeight) * Mathf.Lerp(1f, EnemyFarMul, Mathf.Clamp01((eyeDepth - EnemyThinFrom) / EnemyThinSpan));

        /// The first jump-flood step for a reach of maxPx: a power of two, and the steps N, N/2 ... 1 add up to at least maxPx.
        public static int JfaFirstStep(float maxPx)
        {
            int need = Mathf.Max(1, Mathf.CeilToInt(maxPx));
            return Mathf.Max(1, Mathf.NextPowerOfTwo(need + 1) / 2);
        }

        /// A tileable paper grain (R8, mean about 0.5): two octaves of value noise on a periodic lattice plus long fibres, made
        /// once at start so no texture asset or Resources folder is needed. Sampled in screen space by Hardlight/InkOutline (v2).
        public static Texture2D MakePaper(int size, bool keepReadable = false)
        {
            var t = new Texture2D(size, size, TextureFormat.R8, false, true) { name = "hl paper grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new byte[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float g = 0.5f * PeriodicNoise(u, v, 64, 64, 1) + 0.3f * PeriodicNoise(u, v, 128, 128, 2) + 0.2f * PeriodicNoise(u, v, 16, 16, 3);
                    float fibre = PeriodicNoise(u, v, 4, 96, 4);   // long streaks along x
                    g += 0.08f * (fibre - 0.5f);
                    px[y * size + x] = (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255);
                }
            t.SetPixelData(px, 0);
            t.Apply(false, !keepReadable);
            return t;
        }

        // value noise on a px by py lattice over the unit square (wraps at u, v = 0 and 1)
        static float PeriodicNoise(float u, float v, int px, int py, int seed)
        {
            float fx = u * px, fy = v * py;
            int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
            float tx = fx - ix, ty = fy - iy;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            float a = Hash(ix, iy, px, py, seed), b = Hash(ix + 1, iy, px, py, seed);
            float c = Hash(ix, iy + 1, px, py, seed), d = Hash(ix + 1, iy + 1, px, py, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        static float Hash(int x, int y, int px, int py, int seed)
        {
            x = ((x % px) + px) % px; y = ((y % py) + py) % py;
            uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777215f;
        }

        bool profileOnFrame;
        void LateUpdate()
        {
            SeedWindows();
            if (!profileOnFrame) { profileOnFrame = true; ApplyProfile(); }   // after HlRunner's start-up InkGrade (no HlRunner edit; CR-1 makes this redundant)
            // A/B: F11 in Play, or tick InkV2On on the HlFeel object; the static follows the Inspector mirror
            var kb = Keyboard.current;
            if (kb != null && kb.f11Key.wasPressedThisFrame) InkV2On = !InkV2On;
            InkV2 = InkV2On;
            float k = Screen.height / 1080f;
            Shader.SetGlobalVector(LineId, new Vector4(Silhouette * Mathf.Max(0.6f, k), Interior * Mathf.Max(0.6f, k), InteriorDarkness, ThinFrom));
            Shader.SetGlobalFloat(InkV2Id, InkV2 ? 1f : 0f);
            if (pass != null)
            {
                float px = ActorLinePx(ActorLine, Screen.height);
                pass.NarrowGlobals = InkV2;
                pass.ActorLinePx = px;
                pass.EnemyLinePx = Mathf.Min(ActorLinePx(EnemyLine, Screen.height), px);   // never wider than a mech
                pass.JfaFirstStep = JfaFirstStep(px + 2f);
                pass.ActorBoil = ink != null ? ink.lineBoil : 0.5f;
            }
            if (appliedV2 != InkV2) { appliedV2 = InkV2; if (runner != null) runner.InkGrade(); ApplyProfile(); }   // A/B in Play: the grade values follow the toggle, the profile over them
            Shader.SetGlobalVector(SkyId, SkyHaze);
            float camAz = runner != null && runner.Cam != null ? Mathf.Atan2(runner.Cam.transform.forward.x, runner.Cam.transform.forward.z) : 0f;
            Shader.SetGlobalVector(SkyNeonId, new Vector4(lobes, camAz, 0f, 0f));
            if (runner == null || runner.Actors == null || runner.Actors.Mechs.Count == 0) return;
            var mv = runner.Actors.Mechs[Mathf.Clamp(runner.LocalIdx, 0, runner.Actors.Mechs.Count - 1)];   // the see-through follows my mech, not the host's
            var feet = Vector3.Lerp(mv.Prev, mv.Cur, runner.Alpha);
            Shader.SetGlobalVector(FocusId, new Vector4(feet.x, feet.y + 5.5f, feet.z, SeeRadius));
            Shader.SetGlobalVector(FadeId, new Vector4(SeeThrough ? 1 : 0, SeeKeep, SeeStop, 0));
        }
    }

    // Kept for the Showroom (Lab/ShowroomApp.cs, Lab thread): the one ink pass under its old name. HlLook itself uses
    // InkOutlinePass. Lab thread: switch to InkOutlinePass and delete this shim.
    public sealed class HlInkPass : InkOutlinePass { public HlInkPass(Material m) : base(m) { } }
}
