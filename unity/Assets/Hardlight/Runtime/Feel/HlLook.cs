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
        /// The neon look (ink-pass grade, window runs, sign spill, haze, LUT) shows as the blend brings it in; LookProfile.Neon off is the ambience look exactly.
        public static bool NeonOn => LookProfile.Neon;

        /// World line hierarchy (Foundry kit slice 2b, tech-artist review 2026-11-20 item 2; default 1): 0 = the ink v2 world lines as they were, 1 = world
        /// silhouettes keep at least WorldSilPx (at 1080p) and full ink out to WorldSilInkTo metres, seams fade between 30 and WorldSeamFade metres
        /// at 0.75 of their darkness. Fed to HlInkOutline as the global _HlWorldLineWeight every LateUpdate (clamped 0..1). The `look` A/B hook
        /// (LookProfile) is the implementer's: set this static from it.
        public static float WorldLineWeight = 1f;   // 1 since the slice 2b look review (LookProfile.DefaultLineWeight)
        public const float WorldSilPx = 2f, WorldSeamFade = 70f, WorldSilInkTo = 140f;
        public static float WorldLineWeightClamped => float.IsNaN(WorldLineWeight) ? 0f : Mathf.Clamp01(WorldLineWeight);
        static readonly int WorldLineId = Shader.PropertyToID("_HlWorldLineWeight");

        /// Foundry kit glow schedule (review item 4c): the C# twin of HlInkLit's _KitWin block, pinned by HardlightKitLookTests. A pane's
        /// vertex alpha is its lit roll: 255 always lit (furnace band, shop neon), else roll = a / 254 (KitPlan.LitRoll / 100 fits in 0..254).
        /// Lit share rises from KitWinDayShare to KitWinNightShare with the window schedule _HlNeon.x; lit glow gains to KitWinNightGain.
        public const float KitWinDayShare = 0.16f, KitWinNightShare = 0.60f, KitWinSwitch = 0.01f, KitWinNightGain = 1.2f;
        /// Fix round W (e, walkthrough and final captures: the day pass read as lit windows): by day a lit window glows at KitWinDayGain of
        /// its glow and the always-lit amber furnace band at KitBandDayGain, rising to KitWinNightGain with the window schedule; shop neon
        /// (pink, cyan: not amber) keeps 1. A pane is amber when its vertex blue times KitAmberBlue is under its red (amber ffb82a: blue 0.02).
        public const float KitWinDayGain = 0.3f, KitBandDayGain = 0.5f, KitAmberBlue = 6f;
        /// Fix round W (final captures, high night: the sawtooth north lights were the brightest thing in the frame): a lit pane whose face
        /// looks up (normal y over KitUpNy: the north light's glazed head, KitMeshes.Cap) glows at KitNorthGain, its lit albedo at KitNorthAlbedo.
        /// Look pass 2026-11-21 (sawtooth glare: at night every hall roof read as one sheet of yellow from above): the threshold drops to
        /// 0.1 so the steep glazing counts too (walls are 0), the glow to 0.2 and the lit albedo to 0.3, so a lit roof is a warm line in the grade.
        public const float KitUpNy = 0.1f, KitNorthGain = 0.2f, KitNorthAlbedo = 0.3f;
        public const byte KitAlwaysLit = 255;
        /// F3 molten glow (look smog): the Foundry's smog day blooms about as its dusk does (threshold 1.05, intensity 0.95: the hot faces are HDR, a lit wall is not),
        /// easing to the shared night's values as the post blend rises. Smog off: the day values as they were.
        public const float SmogDayBloomThreshold = 1.05f, SmogDayBloomIntensity = 0.95f;
        /// F3 day-gain exemption (look smog): an always-lit amber pane (the tap holes, the furnace band) holds full gain by day, not KitBandDayGain, so the orange
        /// stands in a dim smoggy day. The molten glow draws its own hot face over such a pane at full gain by day (HlMoltenGlow), so this twin is what the HlInkLit
        /// block would read once its `kDay` takes the same flag (a shader change, requested on BOARD.md); smog false is KitGlowGain as it was.
        public static float KitGlowGain(float wt, byte a, bool amber, bool up, bool smog)
        {
            if (!smog || a < KitAlwaysLit || !amber) return KitGlowGain(wt, a, amber, up);
            return Mathf.Lerp(1f, KitWinNightGain, Mathf.Clamp01(wt)) * (up ? KitNorthGain : 1f);
        }

        /// The vertex alpha for a pane whose roll is 0..99 (KitPlan.LitRoll): 0..251, so roll r reads back as r / 100 in the shader.
        public static byte KitRollAlpha(int roll) => (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(roll, 0, 99) * 2.54f), 0, 254);
        /// How lit a pane is (0..1) at window schedule wt for vertex alpha a.
        public static float KitWindowOn(byte a, float wt)
        {
            if (a >= KitAlwaysLit) return 1f;
            float r = a / 254f, share = Mathf.Lerp(KitWinDayShare, KitWinNightShare, Mathf.Clamp01(wt));
            return Mathf.Clamp01((share - r) / KitWinSwitch);
        }
        /// Whether a glow vertex colour is the amber (furnace band, windows, north lights) rather than shop neon.
        public static bool KitAmber(Color32 c) => c.b * KitAmberBlue < c.r;
        /// The emission gain of a lit kit pane at window schedule wt: a scheduled pane (alpha under 255) from KitWinDayGain, an always-lit
        /// amber band from KitBandDayGain, shop neon from 1, each to KitWinNightGain; an upward face (north light) at KitNorthGain of that.
        /// The gain of an always-lit pane that is not amber (shop neon): 1 to KitWinNightGain, the one gain every pane had before fix round W.
        public static float KitGlowGain(float wt) => KitGlowGain(wt, KitAlwaysLit, false);
        public static float KitGlowGain(float wt, byte a, bool amber = true, bool up = false)
        {
            float day = a < KitAlwaysLit ? KitWinDayGain : amber ? KitBandDayGain : 1f;
            return Mathf.Lerp(day, KitWinNightGain, Mathf.Clamp01(wt)) * (up ? KitNorthGain : 1f);
        }

        [Header("Lines (px at 1080p)")]
        public float Silhouette = 3f, Interior = 0.9f, InteriorDarkness = 0.7f, ThinFrom = 30f;
        [Tooltip("Ink v2: the actor silhouette, px at 1080p (the Jet Set Radio line)")]
        public float ActorLine = 4.5f;
        /// The enemies' silhouette line in px at 1080p (mechs keep ActorLine). Kr0 2026-11-12: "still sort of thick on the enemies".
        public float EnemyLine = DefaultEnemyLine;
        public const float DefaultEnemyLine = 2.6f, EnemyThinFrom = 20f, EnemyThinSpan = 120f, EnemyFarMul = 0.55f;
        [Tooltip("Ink v2 A/B (mirrors HlLook.InkV2; F11 flips it in Play)")]
        public bool InkV2On = true;
        [Header("See-through")]
        public bool SeeThrough = true;
        public float SeeRadius = 6.5f, SeeKeep = 0.18f, SeeStop = 4.5f;
        [Tooltip("Near-lens fade (kr0 2026-12-09, mech map guide 3.1): anything closer to the lens than NearFrom metres stipples out, fully at NearTo")]
        public bool NearFade = true;
        public float NearFrom = NearFadeFrom, NearTo = NearFadeTo;
        public const float NearFadeFrom = 3f, NearFadeTo = 1.2f;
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
            // Day to night (HlDayNight.Blend): the post stack's ends. Day is InkGrade's bloom, night the neon bloom with the LUT at 0.5.
            public float BloomThreshold, BloomIntensity, BloomScatter; public Color BloomTint; public float LutWeight;
            // Undercity look swarm S3 (2026-11-23): the flat look has no board grade (_HlFlat.x skips _HlGrade), so a dark night is the Volume's
            // ColorAdjustments: post exposure in EV and a contrast add on the profile's own contrast. Zero (Day, Night, Dusk) leaves the Volume as it was.
            public float PostExposure, ContrastAdd;
            public int LutKind;                  // 0 the neon night LUT (HlNeonMath.LutGrade), 1 the Undercity's (LutGradeUc)
            public Color FlatShadow;             // flat look, night: the shadow step's tint (the teal fill); a = 0 keeps the look's own (LookProfile.FlatShadow)
        }

        public static readonly LookValues Night = new LookValues
        {
            FogColor = new Color(0.16f, 0.16f, 0.30f), FogStart = 120f, FogEnd = 600f,
            // N2 (verifier pass 2: a lens pitched up at night was a black screen, mean luma 1.5): the sky is a deep indigo wash, never
            // black (art/style/hardlight-ink.md, night wash), with a lighter mauve horizon; both at least NightSkyFloor
            Ambient = new Color(0.26f, 0.27f, 0.42f), Background = new Color(0.14f, 0.14f, 0.30f),
            Key = new Color(0.7f, 0.78f, 1.0f), KeyIntensity = 0.55f,
            SkyTop = new Color(0.16f, 0.16f, 0.33f), SkyBottom = new Color(0.27f, 0.21f, 0.43f),
            Haze = new Color(0.62f, 0.42f, 0.82f, 0.35f),
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 1.6f,
            Saturation = -18f,
            Facade = true, ShadowTint = new Color(0.56f, 0.58f, 0.76f), PaperTint = 0.08f, Grade = new Vector4(0.36f, 1.34f, 0.9f, 0.035f),
            BloomThreshold = HlNeonPost.BloomThreshold, BloomIntensity = HlNeonPost.BloomIntensity, BloomScatter = HlNeonPost.BloomScatter, BloomTint = HlNeonPost.BloomTint, LutWeight = HlNeonMath.LutContribution,
        };

        /// The Undercity's night (look swarm S3, kr0 2026-11-23: night with rain is the Undercity's default). Near-black teal air, a low sodium
        /// key (the city glow), a teal fill in the shadow step, and a darker Volume: post exposure and contrast pull the flat world down so
        /// only emissives (signs, lit rooms, pools, lamps) read, with the bloom threshold above a lit wall. Other districts keep Night.
        public static readonly LookValues UndercityNight = new LookValues
        {
            FogColor = new Color(0.05f, 0.08f, 0.13f), FogStart = 120f, FogEnd = 600f,
            Ambient = new Color(0.14f, 0.19f, 0.27f), Background = new Color(0.05f, 0.06f, 0.12f),
            Key = new Color(1.0f, 0.74f, 0.5f), KeyIntensity = 0.8f,
            SkyTop = new Color(0.05f, 0.09f, 0.18f), SkyBottom = new Color(0.09f, 0.15f, 0.21f),   // teal high, a sodium hint low (the haze); no pink or purple over the near city
            Haze = new Color(0.34f, 0.28f, 0.17f, 0.26f),   // the far skyline band takes this: dark teal-grey, never lilac
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 0f,
            Saturation = -18f,
            Facade = true, ShadowTint = new Color(0.30f, 0.42f, 0.52f), PaperTint = 0.04f, Grade = new Vector4(0.36f, 1.34f, 0.9f, 0.035f),
            BloomThreshold = UcBloomThreshold, BloomIntensity = UcBloomIntensity, BloomScatter = UcBloomScatter, BloomTint = HlNeonPost.BloomTint, LutWeight = UcLut,
            PostExposure = UcExposure, ContrastAdd = UcContrast, LutKind = 1, FlatShadow = new Color(0.44f, 0.60f, 0.66f, 1f),
        };
        /// Shader pass 2026-12-02: the Undercity night's shadow leans indigo (bible night wash #5a5f8a) instead of teal: the tint (0.30, 0.42, 0.52) times (1.03, 0.90, 1.12) is (0.31, 0.38, 0.58),
        /// weighted by how far the look is into the Undercity night (LutWeight over UcLut), so day and dusk keep their own tint. `look indigo off` is the old teal (the A/B). Pure, tested.
        public static readonly Vector3 UcIndigoShift = new Vector3(1.03f, 0.90f, 1.12f);
        public static Color IndigoShadow(in LookValues v)
        {
            if (!LookProfile.Indigo || v.LutKind != 1) return v.ShadowTint;
            float w = Mathf.Clamp01(v.LutWeight / UcLut);
            var c = v.ShadowTint;
            return new Color(Mathf.Min(1f, c.r * Mathf.Lerp(1f, UcIndigoShift.x, w)), Mathf.Min(1f, c.g * Mathf.Lerp(1f, UcIndigoShift.y, w)), Mathf.Min(1f, c.b * Mathf.Lerp(1f, UcIndigoShift.z, w)), c.a);
        }
        public const float UcLut = 0.85f, UcBloomThreshold = 1.2f, UcBloomIntensity = 2.6f, UcBloomScatter = 0.7f, UcExposure = 0f, UcContrast = 6f;

        public static readonly LookValues Day = new LookValues
        {
            FogColor = new Color(0.43f, 0.47f, 0.63f), FogStart = 160f, FogEnd = 680f,
            Ambient = new Color(0.34f, 0.37f, 0.5f), Background = new Color(0.5f, 0.52f, 0.68f),
            Key = HlPalette.Hex("f4ecdc"), KeyIntensity = 1.2f,
            // ASSET-063 avenue-day: a clear blue top and a pale cream-blue horizon (was a slate 0.4,0.46,0.62 / 0.64,0.67,0.79)
            SkyTop = new Color(0.42f, 0.58f, 0.82f), SkyBottom = new Color(0.80f, 0.86f, 0.94f),
            Haze = new Color(1f, 0.5f, 0.78f, 0.12f),
            LobePink = HlPalette.Hex("ff4f9a"), LobeCyan = HlPalette.Hex("38e1ff"), Lobes = 0f,
            Saturation = 0f,
            // InkGrade's v2 facade values (HlRunner.InkGrade): written every frame now, so the blend has no step at t = 0
            Facade = true, ShadowTint = new Color(0.78f, 0.82f, 0.92f), PaperTint = 0.2f, Grade = new Vector4(0.36f, 1.34f, 0.95f, 0.075f),
            BloomThreshold = HlNeonPost.DayThreshold, BloomIntensity = HlNeonPost.DayIntensity, BloomScatter = HlNeonPost.DayScatter, BloomTint = HlNeonPost.DayTint, LutWeight = 0f,
        };

        public static LookValues Values(bool night) => night ? Night : Day;

        /// N2: the darkest the night sky and the clear colour may be (sRGB grayscale): a lens pitched up at night reads as indigo sky, not a dead screen.
        public const float NightSkyFloor = 0.15f;

        /// The profile last applied (tests and the dev console read it): 1 when the blend is above 0.5, else 0; -1 before the first ApplyProfile.
        public int Applied { get; private set; } = -1;
        /// The day-to-night blend last applied (0 day, 1 night); HlDayNight.Blend(T) is what the look shows.
        public float T { get; private set; }
        public HlWeather Weather { get; private set; }
        /// The Foundry street fog and lamp glow (HlLookFog; op 2 only, `look fog`).
        public HlLookFog Fog { get; private set; }
        /// F3: the molten glow (hot faces, pour, shafts, pools under armed slag hazards), `look smog` only.
        public HlMoltenGlow Molten { get; private set; }
        static readonly int SkyNeonId = Shader.PropertyToID("_HlSkyNeon"), SkyPinkId = Shader.PropertyToID("_HlSkyPink"), SkyCyanId = Shader.PropertyToID("_HlSkyCyan"), GradeId = Shader.PropertyToID("_HlGrade"), DaySkyId = Shader.PropertyToID("_HlDaySky"), SmogFogId = Shader.PropertyToID("_HlSmogFog"), SmogSkyId = Shader.PropertyToID("_HlSmogSky");

        /// The blend this look should show now: the `look night` switch, else the sim's Raid.NightBlend (a pure function of the Tick, so every
        /// co-op machine reads the same value); day on the title, garage, briefing and lobby screens and with no raid.
        public float DriverT()
        {
            var raid = runner != null ? runner.Raid : null;
            bool menu = raid == null;
            var g = runner != null ? runner.Game : null;
            if (g != null && (g.Phase == Phase.Title || g.Phase == Phase.Garage || g.Phase == Phase.Splash || g.Phase == Phase.Lobby || g.Phase == Phase.CityMap || g.Phase == Phase.RestStop || g.Phase == Phase.Collection)) menu = true;
            return HlDayNight.TargetFor(LookProfile.NightSwitch, LookProfile.FixedBlend, raid != null ? raid.NightBlend : 0f, menu, HlFogRules.UndercityLook(raid) || (LookProfile.Foundry2 && HlFogRules.IsFoundry(raid)));   // Foundry 2 plays at night like the Undercity
        }

        /// Writes the whole look at the driver's blend over whatever InkGrade and Init left: sky, fog, ambient, background, key light, _HlSky
        /// and its lobes, the grade, the post, the weather and the lights. Heavy (finds the lights and the Volume again, recolours the district);
        /// the per-frame path is ApplyAt(t, false). Day under ink v1 keeps InkGrade's v1 values (only the lobes and weather are set).
        public void ApplyProfile() { ApplyAt(DriverT(), true); if (InkV2) ApplyInkLines(); }

        /// The Ink look's lines from LookProfile (the Sandbox Look tab's Ink group), over what runner.InkGrade wrote: its values are the defaults, so nothing moves until a tab changes one.
        public void ApplyInkLines() { ActorLine = LookProfile.InkActorLine; EnemyLine = LookProfile.InkEnemyLine; Silhouette = LookProfile.InkSilhouette; Interior = LookProfile.InkInterior; }

        Light[] dirLights; Volume vol;
        float appliedT = -1f;
        const float MinStep = 1f / 4096f;   // the shown blend may lag the true one by under 2.4e-4 (not a pure function at that scale; invisible)
        static readonly int KitNearDimId = Shader.PropertyToID("_HlKitNearDim"), SkyTId = Shader.PropertyToID("_HlSkyT"), NightBlendId = Shader.PropertyToID("_HlNightBlend"), RimCyanId = Shader.PropertyToID("_HlRimCyan");

        public void ApplyAt(float t, bool full)
        {
            T = t; appliedT = t;
            Shader.SetGlobalFloat(RimCyanId, LookProfile.RimCyan ? 1f : 0f);   // shader pass 2026-12-02: the crew's cyan night rim (HlInkLit), 0 off
            Shader.SetGlobalFloat(NightBlendId, t);   // S5's kit shader reads it for lit windows (0 by day, 1 at full night)
            bool foundryNow = HlFogRules.IsFoundry(runner != null ? runner.Raid : null);
            bool ucNow = HlFogRules.UndercityLook(runner != null ? runner.Raid : null);
            var v = HlDayNight.Blend(t, foundryNow, ucNow);   // fix round W (e): the Foundry's own overcast day key; the Undercity keeps Day
            bool neon = NeonOn, low = LookProfile.LowQuality;
            if (ink == null) ink = FindAnyObjectByType<InkLook>();   // Init finds it; a profile applied before Init (or in a test) looks it up here
            if (full || dirLights == null)
            {
                var list = new System.Collections.Generic.List<Light>();
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) list.Add(l);
                dirLights = list.ToArray();
            }
            if (full || vol == null) vol = FindAnyObjectByType<Volume>();
            bool writeLook = t > 0f || InkV2;
            if (writeLook)
            {
                RenderSettings.fogColor = v.FogColor; RenderSettings.fogStartDistance = v.FogStart; RenderSettings.fogEndDistance = v.FogEnd;
                fogStart0 = v.FogStart; fogEnd0 = v.FogEnd; highApplied = -1f;   // the height ease (LateUpdate, ApplyHigh) stretches these
                RenderSettings.ambientLight = v.Ambient;
                if (runner != null && runner.Cam != null) runner.Cam.backgroundColor = v.Background;
                foreach (var l in dirLights) if (l != null) { l.color = v.Key; l.intensity = v.KeyIntensity; }
                if (ink != null)
                {
                    ink.skyTop = v.SkyTop.linear; ink.skyBottom = v.SkyBottom.linear;
                    if (v.Facade) { ink.shadowTint = IndigoShadow(v).linear; ink.paperTint = v.PaperTint; }
                    ink.Apply();
                }
                if (v.Facade) Shader.SetGlobalVector(GradeId, v.Grade);
                SkyHaze = v.Haze;
                if (!satSaved && vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet(out ColorAdjustments grade)) { satSaved = true; satOrig = grade.saturation.value; }   // restored on destroy: the shared Volume asset is not left dirty
            }
            flatShadowNight = neon && ucNow ? v.FlatShadow : default; flatUc = ucNow;
            smogNow = HlDayNight.SmogFor(foundryNow, ucNow);
            ApplyNeon(v, t, neon, low, writeLook);
            // the day sky (cream sun and cumulus in HlInkOutline) fades out as the dusk comes in; the sun sits where the key light comes from
            Vector3 sun = Vector3.up;
            if (dirLights != null) foreach (var l in dirLights) if (l != null) { sun = -l.transform.forward; break; }
            bool smog = HlDayNight.SmogFor(foundryNow, ucNow);   // S1/F1: the Foundry smog day has no cumulus or sun disc, and a bigger flat-look fog share
            Shader.SetGlobalVector(DaySkyId, new Vector4(HlDayNight.DaySkyWeight(t, smog), sun.x, sun.y, sun.z));
            Shader.SetGlobalFloat(SmogFogId, smog ? HlDayNight.SmogFlatFog : 0f); Shader.SetGlobalFloat(SmogSkyId, smog ? HlDayNight.SmogSkyCurve : 0f);
            Shader.SetGlobalVector(SkyPinkId, v.LobePink); Shader.SetGlobalVector(SkyCyanId, v.LobeCyan);
            lobes = v.Lobes;
            Shader.SetGlobalVector(SkyId, SkyHaze);
            ApplyLights(t, neon, low);
            if (full)
            {
                if (runner != null && runner.DistrictView != null) runner.DistrictView.Recolour();
                TripoKit.RegradeGov();
            }
            Applied = t > 0.5f ? 1 : 0;
        }
        /// The post volume's live bloom, grade, vignette and LUT values as one line (the dev console and the look captures read it).
        public string PostReport()
        {
            var v = vol != null ? vol : FindAnyObjectByType<Volume>(); var p = v != null ? v.sharedProfile : null;
            if (p == null) return "no volume";
            var sb = new System.Text.StringBuilder();
            if (p.TryGet(out Bloom b)) sb.Append("bloom thr ").Append(b.threshold.value.ToString("0.###")).Append(" int ").Append(b.intensity.value.ToString("0.###")).Append(" scatter ").Append(b.scatter.value.ToString("0.###")).Append(" tint ").Append(b.tint.value).Append(" active ").Append(b.active).Append("; ");
            if (p.TryGet(out ColorAdjustments c)) sb.Append("grade exposure ").Append(c.postExposure.value.ToString("0.###")).Append(" contrast ").Append(c.contrast.value.ToString("0.##")).Append(" saturation ").Append(c.saturation.value.ToString("0.##")).Append(" filter ").Append(c.colorFilter.value).Append("; ");
            if (p.TryGet(out Vignette vg)) sb.Append("vignette ").Append(vg.intensity.value.ToString("0.##")).Append("; ");
            if (p.TryGet(out ColorLookup l)) sb.Append("lut ").Append(l.contribution.value.ToString("0.##")).Append(" active ").Append(l.active).Append("; ");
            return sb.ToString();
        }
        float lobes; bool smogNow; bool satSaved; float satOrig; Color flatShadowNight; bool flatUc;

        // ---- fog from above (fix round W, item d): as the raid camera rises over the Foundry street the far cover eases, so roofs keep
        // their contrast from 60 m up: the linear fog's distances stretch (HlFogRules.HighFogStretch), the ink pass's neon haze is cut and
        // turns from the lavender lobes toward the night sky's indigo, and far world lines keep more ink (_HlHighFog, HlInkOutline); the
        // street fog's own cover and colour ease in HlLookFog. All zero at eye height (HlFogRules.HighEase is 0 to HighFrom metres over the
        // street), so the rainy street keeps its mood exactly. Foundry only (`HlFogRules.HighEaseOn` is the A/B); every frame, no allocation.
        static readonly int HighFogId = Shader.PropertyToID("_HlHighFog");
        float fogStart0 = -1f, fogEnd0 = -1f, highApplied = -1f, dropApplied = -1f;
        /// The height ease last applied (0 at the street, 1 high); tests and the dev console read it.
        public float HighEaseNow { get; private set; }
        /// The Undercity's sky drop: from UcSkyDropFrom metres over the street the skyline sinks by the extra height over UcSkyDropDist metres.
        public const float UcSkyDropFrom = 20f, UcSkyDropDist = 420f;
        public static float UcSkyDrop(float camH) => float.IsNaN(camH) ? 0f : Mathf.Max(0f, camH - UcSkyDropFrom) / UcSkyDropDist;
        void ApplyHigh()
        {
            float e = 0f, drop = 0f;
            var cam = runner != null ? runner.Cam : null;
            if (HlFogRules.HighEaseOn && cam != null && HlFogRules.IsFoundry(runner.Raid))
            {
                float camH = cam.transform.position.y - (Weather != null ? Weather.StreetY : 0f);
                e = HlFogRules.HighEase(camH); drop = HlFogRules.SkyDrop(camH);
            }
            else if (cam != null && HlFogRules.UndercityLook(runner != null ? runner.Raid : null))
            {
                // look swarm S3: the Undercity's painted skyline sinks with the lens as the Foundry's does (C2: a gap of bare ground under the band
                // from 120 m up), by a steeper rule (UcSkyDrop); the street fog and the line fade stay as they were (e = 0)
                drop = UcSkyDrop(cam.transform.position.y - (Weather != null ? Weather.StreetY : 0f));
            }
            HighEaseNow = e;
            if (e == highApplied && drop == dropApplied) return;
            bool eChanged = e != highApplied;
            highApplied = e; dropApplied = drop;
            var hg = HlFogRules.HighGlobal(e); hg.w = drop;   // w: the sky skyline's drop (HlFogRules.SkyDrop)
            Shader.SetGlobalVector(HighFogId, hg);
            if (!eChanged) return;
            if (fogStart0 >= 0f && (T > 0f || InkV2))
            {
                float k = HlFogRules.FogStretch(e);
                RenderSettings.fogStartDistance = fogStart0 * k; RenderSettings.fogEndDistance = fogEnd0 * k;
            }
        }

        // ---- Day to night: the ink-pass grade and haze (_HlNeon), window runs (_HlWinSeed), sign spill and pool lights (HlNeonSpill), lamps, rain
        // (HlWeather), bloom and LUT (HlNeonPost). Every channel is a continuous function of the blend (HlDayNight); none steps.
        static readonly int NeonId = Shader.PropertyToID("_HlNeon"), WinSeedId = Shader.PropertyToID("_HlWinSeed");
        HlNeonPost neonPost; HlNeonSpill spill; HlNightPools nightPools; HlCrewPool crewPool; float groundRef = 1f;
        public HlNightPools NightPools => nightPools;
        Hardlight.Sim.Raid seedRaid, lastRaid; uint winSeed;
        public HlNeonSpill Spill => spill;
        public HlNeonPost NeonPost => neonPost;
        public uint WinSeed => winSeed;
        void ApplyNeon(in LookValues v, float t, bool neon, bool low, bool writeSat)
        {
            float w = neon ? HlDayNight.Windows(t) : 0f, post = neon ? HlDayNight.Post(t) : 0f;
            // the base desaturation (-18 at night) lives in the ink pass under neon (emissive exempt), in the Volume otherwise
            bool flat = LookProfile.Flat;   // the flat look keeps true colours: no base desaturation, in the ink pass or the Volume
            Shader.SetGlobalVector(NeonId, new Vector4(w, neon && !flat ? 1f + v.Saturation / 100f : 1f, post, 0f));
            Shader.SetGlobalFloat(WinSeedId, winSeed);
            Shader.SetGlobalFloat(KitNearDimId, LookProfile.UcWinDim ? 1f : 0f);   // District 1 item 3 (`look ucwindim`, off by default: kr0 decides)
            if (neonPost == null) neonPost = new HlNeonPost();
            var pv = v;
            if (!neon) { var d = Day; pv.BloomThreshold = d.BloomThreshold; pv.BloomIntensity = d.BloomIntensity; pv.BloomScatter = d.BloomScatter; pv.BloomTint = d.BloomTint; pv.LutWeight = 0f; pv.PostExposure = 0f; pv.ContrastAdd = 0f; }
            if (smogNow) { pv.BloomThreshold = Mathf.Lerp(SmogDayBloomThreshold, pv.BloomThreshold, post); pv.BloomIntensity = Mathf.Lerp(SmogDayBloomIntensity, pv.BloomIntensity, post); }   // F3: the Foundry's smog day blooms like its dusk, so a hot core glows; night is the shared night's
            var profile = vol != null ? vol.sharedProfile : null;
            float sat = neon ? 0f : v.Saturation;
            if (!writeSat && profile != null && profile.TryGet(out ColorAdjustments ca0)) sat = ca0.saturation.value;   // ink v1 day: the Volume keeps InkGrade's value
            if (flat) sat = 0f;
            sat = HlDayNight.VolumeSaturation(smogNow, sat);   // round 3: the smog day desaturates the whole frame through the Volume
            neonPost.Apply(profile, pv, !low, !low, sat, HlFogRules.UndercityLook(runner != null ? runner.Raid : null), smogNow);
        }

        void ApplyLights(float t, bool neon, bool low)
        {
            var b = HlDayNight.BudgetFor(t, low, LookProfile.Rain);
            // Foundry kit step C: op 2 rains at night and has the street fog; `look rain` set by hand overrides the rain anywhere (HlFogRules)
            bool foundry = HlFogRules.IsFoundry(runner != null ? runner.Raid : null);
            // the Undercity visible pass (kr0 2026-11-22, look Q4): the Undercity rains at night and has the street fog with its warm low band
            // while `look undercity` is on; off, it is today's rule exactly (dry unless `look rain on`, no street fog)
            bool undercity = HlFogRules.UndercityLook(runner != null ? runner.Raid : null);
            bool rain = HlFogRules.RainShown(t, low, foundry, undercity, LookProfile.RainSet, LookProfile.Rain);
            if (Weather != null) Weather.SetBlend(t, rain, b.Lamps);
            if (Fog != null) Fog.Apply(t, HlFogRules.FogShown(LookProfile.Fog, low, foundry, undercity), HlFogRules.GlowShown(low, foundry), Weather != null ? Weather.LampLevel : 0f, rain, undercity);
            if (nightPools != null) nightPools.SetBlend(t, undercity && neon && !low);
            if (crewPool != null) crewPool.SetBlend(t, undercity && neon);   // District 1 item 2: one draw, kept under `look quality low`
            if (spill != null) { spill.SetScale(undercity ? HlNeonSpill.UcRangeScale : 1f, undercity ? HlNeonSpill.UcIntensityScale : 1f); spill.SetBlend(t, neon ? b.Spill : 0, b.Pool); }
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
        static readonly int NearId = Shader.PropertyToID("_HlNear");
        static readonly int FocusId = Shader.PropertyToID("_HlFocus"), FadeId = Shader.PropertyToID("_HlFade"),
            LineId = Shader.PropertyToID("_HlLine"), SkyId = Shader.PropertyToID("_HlSky"),
            InkV2Id = Shader.PropertyToID("_HlInkV2"), PaperTexId = Shader.PropertyToID("_HlPaperTex"), CelId = Shader.PropertyToID("_HlCel"), FlatId = Shader.PropertyToID("_HlFlat"), FlatShadowId = Shader.PropertyToID("_HlFlatShadow"), SoftCelId = Shader.PropertyToID("_HlSoftCel"), NoLinesId = Shader.PropertyToID("_HlNoLines");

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
            if (Application.isPlaying) { LookProfile.LoadShader((int)LookProfile.Saved); LookProfile.LoadStyle((int)LookProfile.SavedStyle); LookProfile.LoadProfile(); }   // kr0 2026-12-07: and the picked look profile's tunables   // the Settings or Y pick (default Flat Kit: Bold, GDD-D276)
            InkV2On = InkV2 || plainForced;   // PLAIN turned the static off last frame (or last Play): the mirror stays the A/B's own value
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
            Fog = gameObject.AddComponent<HlLookFog>(); Fog.Init(r, Weather);
            Molten = new GameObject("molten glow root").AddComponent<HlMoltenGlow>(); Molten.transform.SetParent(transform, false); Molten.Init(r);   // F3: draws only under `look smog` on the Foundry
            spill = gameObject.AddComponent<HlNeonSpill>();
            var feel = GetComponent<HlFeel>();
            nightPools = new GameObject("night pools").AddComponent<HlNightPools>(); nightPools.transform.SetParent(transform, false);
            crewPool = new GameObject("crew pool").AddComponent<HlCrewPool>(); crewPool.transform.SetParent(transform, false); crewPool.Init(runner);   // District 1 item 2
            nightPools.Init(() => feel != null ? feel.Dressing : null, () => runner != null && runner.Raid != null ? runner.Raid.District.Grid : null, () => Weather != null ? Weather.Lamps : null, () => runner != null ? runner.Cam : null);
            spill.Init(() => feel != null ? feel.Dressing : null, () => runner != null ? runner.Cam : null);
            // the street light follows the mech's ground point, never its height or the lens (uclook fix1: the lights went out on a jump or a roof): _HlWet.y is the floor
            // the mech last stood on (the hologram smear's plane only), and the picks (street sources, lamps, spill and pool lights) are made around the mech's x and z
            nightPools.SetStreet(() => { var r0 = runner != null ? runner.Raid : null; if (r0 != null && r0.Mechs.Count > 0 && r0.Mechs[0].Grounded) groundRef = r0.Mechs[0].Y; return groundRef; });
            nightPools.SetFocus(() => { var r0 = runner != null ? runner.Raid : null; return r0 != null && r0.Mechs.Count > 0 ? new Vector3(r0.Mechs[0].X, r0.Mechs[0].Y, r0.Mechs[0].Z) : (runner != null && runner.Cam != null ? runner.Cam.transform.position : Vector3.zero); });
            spill.SetFocus(() => { var r0 = runner != null ? runner.Raid : null; return r0 != null && r0.Mechs.Count > 0 ? new Vector3(r0.Mechs[0].X, groundRef, r0.Mechs[0].Z) : (Vector3?)null; });
            SeedWindows();
            Subscribe();
            ApplyProfile();   // and again on the first LateUpdate: HlRunner.InkGrade runs once after this Init (HlRunner.cs:102) and writes the day block
        }

        // a near-level look down the street at the start of a raid (the boards' eye line); the mouse takes it from there
        public const float StartPitch = 5f;

        void OnDestroy()
        {
            LookProfile.Changed -= OnLookChanged;
            var vol0 = FindAnyObjectByType<Volume>();
            if (satSaved) { if (vol0 != null && vol0.sharedProfile != null && vol0.sharedProfile.TryGet(out ColorAdjustments g0)) g0.saturation.Override(satOrig); }
            if (neonPost != null) neonPost.Release(vol0 != null ? vol0.sharedProfile : null);   // bloom back, no ColorLookup, LUT freed
            Shader.SetGlobalFloat(NightBlendId, 0f); Shader.SetGlobalVector(NeonId, Vector4.zero); Shader.SetGlobalVector(DaySkyId, Vector4.zero); Shader.SetGlobalVector(HighFogId, Vector4.zero);
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            Shader.SetGlobalVector(FadeId, Vector4.zero); Shader.SetGlobalVector(NearId, Vector4.zero);
            if (outlineMat != null) CoreUtils.Destroy(outlineMat);
            if (jfaMat != null) CoreUtils.Destroy(jfaMat);
            if (paperTex != null) Destroy(paperTex);
            Shader.SetGlobalFloat(InkV2Id, 0f);
            Shader.SetGlobalFloat(WorldLineId, 0f);
            Shader.SetGlobalVector(CelId, Vector4.zero);
            Shader.SetGlobalVector(FlatId, Vector4.zero); Shader.SetGlobalFloat(SoftCelId, 0f); Shader.SetGlobalFloat(NoLinesId, 0f);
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

        /// The cel look shows only on top of ink v2 (its outline is the v2 jump flood): `look cel on` with v2 off draws v2-off exactly.
        public static bool CelActive => InkV2 && LookProfile.Cel && LookProfile.CelLook;

        /// _HlFlat for Hardlight/InkLit and InkOutline (the flat look, LookProfile.Shader Flat): x on, y light steps (1..4), z how dark the shadow
        /// step is, w the share of the palette grade kept (0 = the model's own colours).
        public static Vector4 FlatGlobal(bool on, float steps, float shadow, float grade)
            => on ? new Vector4(1f, Mathf.Clamp(Mathf.Round(steps), 1f, 4f), Mathf.Clamp(shadow, 0.2f, 0.9f), Mathf.Clamp01(grade)) : Vector4.zero;
        /// The flat look's shadow: the surface's own colour at the shadow share, leaning cool (a coloured shadow, never grey or black).
        public static Vector4 FlatShadowTint(float shadow) { float s = Mathf.Clamp(shadow, 0.2f, 0.9f); return new Vector4(s * 0.92f, s * 0.94f, Mathf.Min(1f, s * 1.3f), 1f); }

        /// _HlCel for Hardlight/InkLit: x on, y the light band threshold (0.05..0.95), z the bake's two steps (0.42 and 0.9 of the grade ramp).
        public static Vector4 CelGlobal(bool on, float band, bool world = false) => on ? new Vector4(world ? 2f : 1f, Mathf.Clamp(band, 0.05f, 0.95f), 0.42f, 0.9f) : Vector4.zero;

        /// The actor line in pixels at this render height (ActorLine is px at 1080p), clamped to what the flood covers well. The same share of
        /// the screen at any render height or render scale (no 0.6 floor any more: below a 648 px render height it drew the line thicker on screen).
        public static float ActorLinePx(float at1080, int screenHeight)
            => Mathf.Clamp(at1080 * screenHeight / 1080f, 1.5f, 24f);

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

        static bool plainForced;
        bool profileOnFrame;
        void LateUpdate()
        {
            SeedWindows();
            Shader.SetGlobalFloat(SkyTId, runner != null && runner.Raid != null ? runner.Raid.Tick / 60f : 0f);   // the cloud drift follows the sim Tick, never the clock
            if (!profileOnFrame) { profileOnFrame = true; ApplyProfile(); }   // after HlRunner's start-up InkGrade (no HlRunner edit; CR-1 makes this redundant)
            else
            {
                // day to night: a new raid starts in day (its own NightBlend is 0, whatever the last one reached) and re-applies in full; during a blend the
                // cheap path runs only when the blend moved by a visible step (or reached an end), so a held day or night costs nothing
                var raid = runner != null ? runner.Raid : null;
                float t = DriverT();
                if (raid != lastRaid) { lastRaid = raid; ApplyAt(t, true); }
                else if (t != appliedT && (Mathf.Abs(t - appliedT) >= MinStep || t <= 0f || t >= 1f)) ApplyAt(t, false);
            }
            plainForced = LookProfile.Shader == ShaderLook.Plain;
            InkV2 = InkV2On && !plainForced;
            int renderH = Mathf.Max(1, Mathf.RoundToInt(Screen.height * Diag.DisplaySettings.RenderScale));
            float k = renderH / 1080f;
            Shader.SetGlobalVector(LineId, new Vector4(Silhouette * Mathf.Max(0.6f, k), Interior * Mathf.Max(0.6f, k), InteriorDarkness, ThinFrom));
            Shader.SetGlobalFloat(WorldLineId, WorldLineWeightClamped);
            Shader.SetGlobalFloat(InkV2Id, InkV2 ? 1f : 0f);
            bool cel = CelActive;
            Shader.SetGlobalVector(CelId, CelGlobal(cel, LookProfile.CelBand, LookProfile.Shader == ShaderLook.CelAll));
            bool flat = LookProfile.Flat;
            Shader.SetGlobalVector(FlatId, FlatGlobal(flat, LookProfile.FlatSteps, LookProfile.FlatShadow, LookProfile.FlatGrade));
            {
                // the night's teal fill in the flat shadow step (Undercity; weight = the post schedule): the look's own tint blends to it
                var fs = FlatShadowTint(LookProfile.FlatShadow);
                if (flatShadowNight.a > 0f)
                {
                    float sk = LookProfile.FlatShadow / LookProfile.DefaultFlatShadow, w = flatShadowNight.a;
                    fs = new Vector4(Mathf.Lerp(fs.x, flatShadowNight.r * sk, w), Mathf.Lerp(fs.y, flatShadowNight.g * sk, w), Mathf.Lerp(fs.z, Mathf.Min(1f, flatShadowNight.b * sk), w), 1f);
                }
                // S5: the Undercity's day shadow is a neutral grey step (blue at 1.08 times red, not the 1.3 times that read violet on the asphalt); the night fill above takes over as the night comes in
                if (flatUc) fs.z = Mathf.Lerp(Mathf.Min(1f, fs.x * 1.08f), fs.z, flatShadowNight.a);
                Shader.SetGlobalVector(FlatShadowId, fs);
            }
            Shader.SetGlobalFloat(SoftCelId, LookProfile.SoftCel || LookProfile.FlatKit ? (LookProfile.Shader == ShaderLook.FlatKit && LookProfile.Style == FlatKitStyle.CleanInk ? 2f : 1f) : 0f);   // 2 = Flat Kit style A: a crisper band edge and received shadow in HlInkLit
            Shader.SetGlobalFloat(NoLinesId, LookProfile.FlatKit ? 1f : 0f);   // the Flat Kit look draws its own outline on actors; ours are off
            if (flat) cel = true;   // the flat look keeps the steady thick actor line
            if (pass != null)
            {
                // cel look (LookProfile.Cel): the thick mech line and a lighter enemy line, even (no boil along the contour)
                float px = ActorLinePx(cel ? LookProfile.CelLine : ActorLine, renderH);
                pass.NarrowGlobals = InkV2;
                pass.ActorLinePx = px;
                pass.EnemyLinePx = Mathf.Min(ActorLinePx(cel ? LookProfile.CelEnemyLine : EnemyLine, renderH), px);   // never wider than a mech
                pass.JfaFirstStep = JfaFirstStep(px + 2f);
                pass.ActorBoil = cel ? 0f : ink != null ? ink.lineBoil : 0.5f;
            }
            if (appliedV2 != InkV2) { appliedV2 = InkV2; if (runner != null) runner.InkGrade(); ApplyProfile(); }   // A/B in Play: the grade values follow the toggle, the profile over them
            Shader.SetGlobalVector(SkyId, SkyHaze);
            ApplyHigh();
            float camAz = runner != null && runner.Cam != null ? Mathf.Atan2(runner.Cam.transform.forward.x, runner.Cam.transform.forward.z) : 0f;
            Shader.SetGlobalVector(SkyNeonId, new Vector4(lobes, camAz, 0f, 0f));
            Shader.SetGlobalVector(NearId, NearGlobal(NearFade, HlPhoto.On, NearFrom, NearTo));
            if (runner == null || runner.Actors == null || runner.Actors.Mechs.Count == 0) return;
            var mv = runner.Actors.Mechs[Mathf.Clamp(runner.LocalIdx, 0, runner.Actors.Mechs.Count - 1)];   // the see-through follows my mech, not the host's
            var feet = Vector3.Lerp(mv.Prev, mv.Cur, runner.Alpha);
            Shader.SetGlobalVector(FocusId, new Vector4(feet.x, feet.y + 5.5f, feet.z, SeeRadius));
            var fade = FadeGlobal(SeeThrough, HlPhoto.On, SeeKeep, SeeStop);
            fade.w = LookProfile.Fade ? feet.y + FloorGuard + 1f : 0f;   // the occlusion fade (HlInk.hlsl): the floor guard's height + 1
            Shader.SetGlobalVector(FadeId, fade);
            // Cutaway cone around nearby enemies through walls removed per human feedback (keep FocusId on my mech only).
            Shader.SetGlobalVector(Focus2Id, Vector4.zero);
        }

        /// The occlusion fade (`look fade`, Undercity pass C; deep playtest 2026-11-23: in narrow streets the walls hid the mech and what
        /// shot it): fragments under the mech's feet plus FloorGuard never cut, and a second cone opens to the nearest live enemy within
        /// AttackerRange of my mech (the one most likely shooting it), AttackerRadius wide at its chest (wider for a big one).
        public const float FloorGuard = 0.8f, AttackerRange = 55f, AttackerRadius = 4f;
        static readonly int Focus2Id = Shader.PropertyToID("_HlFocus2");

        public static Vector4 AttackerFocus(Hardlight.Sim.Raid raid, Vector3 feet)
        {
            if (raid == null) return Vector4.zero;
            Hardlight.Sim.Enemy best = null; float bestD = AttackerRange * AttackerRange;
            foreach (var e in raid.Enemies)
            {
                if (!e.Alive || e.Dropping || e.Off > 0f) continue;
                float dx = e.X - feet.x, dz = e.Z - feet.z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best == null ? Vector4.zero : new Vector4(best.X, best.CentreY, best.Z, Mathf.Max(AttackerRadius, best.R * 2.5f));
        }

        /// _HlFade: the see-through lens (the stipple cone between the camera and the mech) on unless photo mode is (fix pass 2026-11-21,
        /// playtest broken 4: the lens showed in photo shots from the free camera; photo mode hides every guide).
        public static Vector4 FadeGlobal(bool seeThrough, bool photo, float keep, float stop) => new Vector4(seeThrough && !photo ? 1 : 0, keep, stop, 0);

        /// _HlNear (kr0 2026-12-09, research/2026-11-21-mech-map-camera-guide.md 3.1): hanging signs, cables, banners, kit glow and any other
        /// surface that comes within `from` metres of the lens stipple out with the see-through's halftone, fully by `to`, so clutter the lens
        /// sweeps past never fills the screen. View only (the lens rays never see these pieces); off in photo mode, like every guide.
        public static Vector4 NearGlobal(bool on, bool photo, float from, float to) => on && !photo && from > to ? new Vector4(1, from, to, 0) : Vector4.zero;
    }

    // Kept for the Showroom (Lab/ShowroomApp.cs, Lab thread): the one ink pass under its old name. HlLook itself uses
    // InkOutlinePass. Lab thread: switch to InkOutlinePass and delete this shim.
    public sealed class HlInkPass : InkOutlinePass { public HlInkPass(Material m) : base(m) { } }
}
