using System.Collections.Generic;
using Hardlight.Runtime.Dressing;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hardlight.Runtime.Feel
{
    // Foundry kit step C (plan design/plans/2026-11-20-foundry-city-kit.md section 4 row 5; kr0, Review Desk q-foundry-kit-rain: "On for op 2
    // at night", "rain and fog must look really nice and be very performant ... the sodium lights going through look cool"). Look only; no rule.
    // The rules (pure, tested by HardlightStreetFogTests): rain shows in op 2 (the Foundry Belt raids) once the night blend is past
    // HlDayNight.RainFrom, never on quality low; `look rain on|off` overrides it anywhere (LookProfile.RainSet); other districts keep the old
    // rule (off unless `look rain on`). The fog shows in op 2 with `look fog` on (default), never on quality low. The lamp glow (halos,
    // cones, ground pools) shows in op 2 whenever the quality is not low, `look fog` or not (tech-artist slice 2b change 4: the sodium
    // light is the street's warmth, the haze is a separate choice). So `look fog off` drops only the haze; op 2 as it was before step C
    // is quality low (or `look fog off` plus `look rain off`, which still keeps the lamp glow). The web keeps the same fog (one full-screen
    // draw either way) and fewer, shorter-range lamp glows.
    public static class HlFogRules
    {
        /// Fog at night: optical density per metre at the street (base height), the height falloff per metre (half every 6.3 m up),
        /// metres of clear air in front of the lens (the mech stays crisp), the most the fog may cover, and the share of the scene it
        /// dims for what it adds (under 1: a sign loses less than the fog adds, so neon cuts through).
        public const float Density = 0.009f, Falloff = 0.11f, Start = 14f, MaxOpacity = 0.78f, Extinction = 0.8f;
        /// Units stay readable at fight range (reviewer round 1 should-fix 2): the fog covers at most NearCap of a pixel out to NearTo metres,
        /// rising to MaxOpacity by FarFrom, so a mech or an enemy lamp at 60 to 100 m keeps about what it had at 0.0065 per m, and only the
        /// street end beyond sinks. Applies to every pixel (walls too): the actor mask is not a global the fog pass can read.
        public const float NearCap = 0.25f, NearTo = 100f, FarFrom = 180f;
        /// Warm low, cool high (tech-artist slice 2b change 3): below WarmBelow metres over the street the fog is the horizon mixed WarmMix
        /// toward the sodium dusk (WarmHex) as far as the lamps are lit (HlDayNight.Lamps), back to the horizon by CoolAbove metres.
        /// s2c issue 3 (concept A's street carries its warmth low): WarmMix 0.35 to 0.5 and WarmBelow 6 to 8 m, so the warm layer reaches
        /// past the lamp heads (LampHeight about 7 m). Colour only: the cover (density, caps) is unchanged, so readability is too.
        public const float WarmMix = 0.5f, WarmBelow = 8f, CoolAbove = 25f;
        public static readonly Color WarmHex = HlPalette.Hex("ff9a2e");
        /// By day the haze is this share of the night's density (op 2 starts in day; depth still reads, lighter).
        public const float DayShare = 0.3f;
        /// The smog day (`look smog`, S1/F1; Foundry only): the street fog's day share, the fog colour's value (the horizon x this: a dark smog, not a
        /// pale one), and the height-free distance haze (the Undercity's path): up to SmogHazeMax from SmogHazeStart metres, at SmogHazeDensity per m.
        /// NearCap stays, so a unit at 60 to 100 m keeps its read (the haze is 0.17 at 100 m, 0.39 at 200 m); round 2: the fog colour is the horizon x 0.85, so far buildings fade into it.
        public const float SmogDayShare = 0.7f, SmogFogValue = 0.85f, SmogHazeMax = 0.65f, SmogHazeStart = 50f, SmogHazeDensity = 0.006f;
        /// The fog colour is the horizon of the blend (HlDayNight.Blend(t).SkyBottom), a little darker so the street sinks into it.
        public const float FogValue = 0.9f;

        /// Lamp glow: the most lamps one glow mesh holds (spread evenly over the district when it has more), and the ranges in metres.
        public const int MaxHalos = 160, MaxHalosWeb = 64;
        public const float HaloRange = 150f, HaloRangeWeb = 90f, ConeRange = 90f, ConeRangeWeb = 55f, NearFade = 5f;
        /// Cones fan to about a lane (concept A's trapezoids); the halo core goes toward HaloWhite so it reads amber, not salmon, over the
        /// indigo, and each sprite covers the scene behind it by its own share (HaloCover, ConeCover; premultiplied, so the indigo under a
        /// halo is replaced, not added to). The ground pool: a flat two-band ellipse PoolLong x PoolShort metres (long along the kerb) on
        /// the street under each head, PoolGain bright, drawn where the scene's own surface is within PoolDepth metres of the street.
        /// s2c issue 3 (concept A's pools are about a lane wide and carry the street's warmth; ours read as small salmon smudges): 6 x 4 m
        /// to 11 x 7 m, gain 0.35 to 0.6, and the pool now covers PoolCover of its own light's share of the street under it (premultiplied,
        /// as the halo), so the indigo under the core turns amber instead of adding to salmon. Still two flat bands, same sprite count.
        /// PoolLong stays inside the glow mesh bounds HlWeather sets (half x 1.15 within ConeBottomR + HaloSize).
        public const float ConeTopR = 0.35f, ConeBottomR = 4.5f, HaloSize = 2.2f, HaloDraw = 0.8f, HaloGain = 1.3f, ConeGain = 0.55f;
        public const float HaloWhite = 0.45f, HaloCover = 0.5f, ConeCover = 0.2f;
        public const float PoolLong = 11f, PoolShort = 7f, PoolGain = 0.6f, PoolDepth = 0.8f, PoolCover = 0.5f;
        public const int VertsPerLamp = 12, TrisPerLamp = 6;

        /// The WebGL setting (a test sets it; null follows the platform).
        public static bool? WebOverride;
        public static bool Web => WebOverride ?? Application.platform == RuntimePlatform.WebGLPlayer;

        /// Pass events after BeforeRenderingPostProcessing (the ink pass): the fog at + FogEvent, the extract field at + FieldEvent, so the
        /// objective is never fogged whatever order the two subscribed in (reviewer round 1 should-fix 1). Plain ints: tests read them
        /// without the URP assembly.
        public const int FogEvent = 1, FieldEvent = 2, BeaconEvent = 3;

        // ---- fog from above (fix round W, item d; walkthrough 2026-11-21: high views washed pink and lavender, roofs lost their edges).
        // One ease of the camera's height over the street, HighEase: 0 up to HighFrom metres (eye height 6 to 12 m is untouched, pinned by
        // HardlightStreetFogTests), 1 from HighFull. At full ease: the street fog covers HighFogKeep of today (its max opacity and near cap),
        // its high colour moves HighIndigo of the way from the lavender horizon to the night sky's indigo (by the night blend: day keeps
        // its colour); the linear fog's distances stretch by HighFogStretch; the ink pass's neon haze is cut by HighHazeCut and its colour
        // goes HighIndigo toward the sky top; far world lines lose HighLineCut less ink. Foundry only; HighEaseOn is the A/B (off: today).
        public const float HighFrom = 20f, HighFull = 80f, HighFogKeep = 0.5f, HighIndigo = 0.7f, HighFogStretch = 2f, HighHazeCut = 0.6f, HighLineCut = 0.5f;
        public static bool HighEaseOn = true;
        /// The ease at a camera height over the street (metres): smoothstep(HighFrom, HighFull); 0 for NaN.
        public static float HighEase(float camH) => float.IsNaN(camH) ? 0f : HlDayNight.Smooth(HighFrom, HighFull, camH);
        /// The linear fog's distance stretch at ease e (1 at the street).
        public static float FogStretch(float e) => Mathf.Lerp(1f, HighFogStretch, Mathf.Clamp01(e));
        /// _HlHighFog for HlInkOutline at ease e: x the share of the neon haze cut, y how far its colour goes to the sky top, z the share of the
        /// far world line fade cut. Zero at the street (and the global's default when no look runs).
        /// The sky skyline's drop (HlInkOutline, _HlHighFog.w; fix pass 2026-11-21, playtest s7): from SkyDropFrom metres over the street
        /// the painted skyline sinks by the camera's extra height over SkyDropDist (a city that far out), so its foot stays under the far
        /// ground's horizon from the high orbit. 0 at eye height and for NaN.
        public const float SkyDropFrom = 20f, SkyDropDist = 900f;
        public static float SkyDrop(float camH) => float.IsNaN(camH) ? 0f : Mathf.Max(0f, camH - SkyDropFrom) / SkyDropDist;
        public static Vector4 HighGlobal(float e) { e = float.IsNaN(e) ? 0f : Mathf.Clamp01(e); return new Vector4(HighHazeCut * e, HighIndigo * e, HighLineCut * e, 0f); }

        /// The street fog seen from a camera camH metres over the street at blend t: the cover eases to HighFogKeep and the high colour
        /// toward the night sky's indigo. Equal to p below HighFrom.
        public static FogParams AtHeight(FogParams p, float t, float camH)
        {
            float e = HighEaseOn ? HighEase(camH) : 0f;
            if (e <= 0f) return p;
            float keep = Mathf.Lerp(1f, HighFogKeep, e);
            p.MaxOpacity *= keep; p.NearCap *= keep;
            t = float.IsNaN(t) ? 0f : Mathf.Clamp01(t);
            var top = HlDayNight.Blend(t, true).SkyTop;
            var indigo = new Color(top.r * FogValue, top.g * FogValue, top.b * FogValue, 1f);
            p.Colour = Color.Lerp(p.Colour, indigo, HighIndigo * e * t); p.Colour.a = 1f;
            return p;
        }

        /// The night look's total far cover at a pixel (tests: the roof-contrast and street pins): the street fog (AtHeight), the linear
        /// fog (HlLook.Night's start and end, stretched), and the ink pass's neon haze (HlNeonMath.HazeWeight, cut), stacked as
        /// 1 - (1 - a)(1 - b)(1 - c). Eye depth is taken as the distance. Heights are over the street.
        public static float TotalCoverNight(float camH, float sampleH, float dist, bool ease = true)
        {
            float e = ease ? HighEase(camH) : 0f;
            var p = At(1f, 0f); if (ease) p = AtHeight(p, 1f, camH);
            float a = CoverAt(p, camH, sampleH, dist);
            float k = FogStretch(e), n0 = HlLook.Night.FogStart * k, n1 = HlLook.Night.FogEnd * k;
            float b = Mathf.Clamp01((dist - n0) / (n1 - n0));
            float c = HlNeonMath.HazeWeight(dist, sampleH) * (1f - HighGlobal(e).x);
            return 1f - (1f - a) * (1f - b) * (1f - c);
        }

        // ---- the map edge (fix round W, item f): past the grid's rect the fog thickens over EdgeSpan metres to EdgeMax of a pixel (at night;
        // EdgeDayShare of that by day), so the outskirts (HlOutskirts) sink into haze and no height shows where the city stops.
        public const float EdgeSpan = 300f, EdgeMax = 0.75f, EdgeDayShare = 0.6f;
        /// The edge term at a world point (x, z) outside the rect [0, l] x [0, d], at blend t (the shader's twin).
        public static float EdgeCover(float x, float z, float l, float d, float t)
        {
            float ox = Mathf.Max(Mathf.Max(-x, x - l), 0f), oz = Mathf.Max(Mathf.Max(-z, z - d), 0f);
            float u = Mathf.Clamp01(Mathf.Sqrt(ox * ox + oz * oz) / EdgeSpan);
            return EdgeMax * Mathf.Lerp(EdgeDayShare, 1f, Mathf.Clamp01(t)) * u * u * (3f - 2f * u);
        }

        /// The warm low share past the edge (slice C fix pass, 2026-11-21; the capture set read a "warm maroon fog tint when heroes are on":
        /// not a material or global leak from the hero mesh (it adds none and writes no global), but the warm low layer (WarmAt) over the
        /// bare skirt ground the old sight corridor left in front of the works, under the edge term's full cover; with the heroes off,
        /// cards stood there and the fog sampled them high and cool). The lamps are only in the grid, so past its rect the warmth fades over
        /// EdgeSpan with the edge term's own distance (the shader's twin).
        public static float WarmPastEdge(float warm, float x, float z, float l, float d)
        {
            float ox = Mathf.Max(Mathf.Max(-x, x - l), 0f), oz = Mathf.Max(Mathf.Max(-z, z - d), 0f);
            return warm * (1f - Mathf.Clamp01(Mathf.Sqrt(ox * ox + oz * oz) / EdgeSpan));
        }

        public static bool IsFoundry(Hardlight.Sim.Raid raid) => raid != null && raid.Spec != null && raid.Spec.Profile == Hardlight.Gen.ProfileId.FoundryBelt;

        /// Rain at blend t: never on quality low; `look rain` set by hand decides anywhere; else op 2 rains past RainFrom and other districts do not.
        public static bool RainShown(float t, bool low, bool foundry, bool rainSet, bool rainSwitch)
        {
            if (low || !(t > HlDayNight.RainFrom)) return false;
            return rainSet && rainSwitch;   // kr0 2026-12-02 (13cc2d90): no constant rain; the wet street (puddles, HlInkLit) stays; only a typed `look rain on` rains
        }

        /// The fog: op 2 only, `look fog` on, never on quality low (low keeps the plain linear fog of today).
        public static bool FogShown(bool fogSwitch, bool low, bool foundry) => fogSwitch && !low && foundry;

        // ---- per district (the Undercity visible pass, sub-slice A; kr0 2026-11-22, look question 4: "yes"): the Undercity rains past
        // RainFrom at night and gets the street fog with its own warm low band, both only while `look undercity` is on (off: today exactly).
        // A typed `look rain on|off` still overrides anywhere; quality low still turns both off. `undercity` below means the district is
        // the Undercity and `look undercity` is on (UndercityLook).

        /// The Undercity with the new layer on (the district's profile is Undercity and `look undercity` is on).
        public static bool UndercityLook(Hardlight.Sim.Raid raid) => LookProfile.Undercity && IsUndercity(raid);
        public static bool IsUndercity(Hardlight.Sim.Raid raid) => raid != null && raid.Spec != null && raid.Spec.Profile == Hardlight.Gen.ProfileId.Undercity;

        /// Rain at blend t per district: never on quality low or by day; a typed `look rain` decides anywhere; else op 2 and the Undercity
        /// (with `look undercity` on) rain past RainFrom.
        public static bool RainShown(float t, bool low, bool foundry, bool undercity, bool rainSet, bool rainSwitch)
        {
            if (low || !(t > HlDayNight.RainFrom)) return false;
            return rainSet && rainSwitch;   // kr0 2026-12-02 (13cc2d90): dry by default everywhere
        }

        /// The fog per district: op 2 or the Undercity (with `look undercity` on), `look fog` on, never on quality low.
        public static bool FogShown(bool fogSwitch, bool low, bool foundry, bool undercity) => fogSwitch && !low && (foundry || undercity);

        /// The Undercity's warm low band: the stall light (UcColour.Warm, ffd08a, the shop mouths' glow) instead of the Foundry's sodium,
        /// mixed UcWarmMix toward it as the night comes in, and kept lower (UcWarmBelow to UcCoolAbove metres) so the stalls glow under the
        /// tenement fronts and the signs above stay clear. Cover (density and caps) is the Foundry's, so units read the same at fight range.
        public const float UcWarmMix = 0.42f, UcWarmBelow = 5f, UcCoolAbove = 18f;
        public static readonly Color UcWarmHex = HlPalette.Hex("ffd08a");

        // ---- Undercity haze and distance (look swarm S4; critique "Look at distance"): the city goes on past the map and dissolves in
        // layers. The street fog keeps the Foundry's density, start and near cap (a fight at 60 m reads as before), but its height falloff is
        // gentler (UcFalloff, half every 14 m, so a 40 m tower still sits in it), it may cover UcMaxOpacity, and its high colour leans UcTealMix
        // toward teal at night (sodium low, teal high). A height-free distance haze (UcHaze*) rises from UcHazeStart metres, so the city ring's
        // three rows (60 to 500 m past the edge) stack as separate layers even from a 120 m camera, and the map edge's thickening runs over
        // UcEdgeSpan to UcEdgeMax. Day keeps UcDayShare of the haze and of the edge. Looks only: no rule reads any of it.
        public const float UcFalloff = 0.05f, UcMaxOpacity = 0.88f, UcTealMix = 0.7f, UcNightDark = 0.7f, UcDayShare = 0.6f;
        public const float UcHazeMax = 0.78f, UcHazeStart = 140f, UcHazeDensity = 0.0028f;
        public const float UcEdgeSpan = 700f, UcEdgeMax = 0.88f;
        public static readonly Color UcTealHex = HlPalette.Hex("2f7a86");
        /// The haze's cover at a distance in metres (no height): 0 to UcHazeStart, then rising to Max (the shader's twin).
        public static float HazeAt(FogParams p, float dist) => p.HazeMax <= 0f ? 0f : p.HazeMax * (1f - Mathf.Exp(-p.HazeDensity * Mathf.Max(dist - p.HazeStart, 0f)));
        /// The map-edge span and cap for a district (the Undercity's are wider, so the city ring thickens in layers).
        public static Vector2 EdgeFor(float t, bool undercity)
        {
            t = float.IsNaN(t) ? 0f : Mathf.Clamp01(t);
            return undercity ? new Vector2(UcEdgeSpan, UcEdgeMax * Mathf.Lerp(UcDayShare, 1f, t)) : new Vector2(EdgeSpan, EdgeMax * Mathf.Lerp(EdgeDayShare, 1f, t));
        }

        /// The fog at blend t over a street at baseY in a district: the Undercity takes its own day key (HlDayNight.Blend(t, false)) and
        /// its warm low band; any other district is At(t, baseY).
        public static FogParams At(float t, float baseY, bool undercity)
        {
            if (!undercity) return At(t, baseY);
            t = float.IsNaN(t) ? 0f : Mathf.Clamp01(t);
            var sky = HlDayNight.Blend(t, false).SkyBottom;
            var high = new Color(sky.r * FogValue, sky.g * FogValue, sky.b * FogValue, 1f);
            high = Color.Lerp(high, UcTealHex * FogValue, UcTealMix * t);   // teal high at night (none by day), and darker: a night haze is not a lit wall
            float dark = Mathf.Lerp(1f, UcNightDark, t); high = new Color(high.r * dark, high.g * dark, high.b * dark, 1f);
            var low = Color.Lerp(high, UcWarmHex * FogValue, UcWarmMix * HlDayNight.Lamps(t)); low.a = 1f;
            return Clamp(new FogParams
            {
                Density = Density * Mathf.Lerp(DayShare, 1f, t), Falloff = UcFalloff, Start = Start, MaxOpacity = UcMaxOpacity, Base = baseY, Extinction = Extinction,
                NearCap = NearCap, NearTo = NearTo, FarFrom = FarFrom, WarmBelow = UcWarmBelow, CoolAbove = UcCoolAbove,
                Colour = high, ColourLow = low,
                HazeMax = UcHazeMax * Mathf.Lerp(UcDayShare, 1f, t), HazeStart = UcHazeStart, HazeDensity = UcHazeDensity,
            });
        }
        /// The lamp glow (halos, cones, pools): op 2 only, never on quality low; `look fog` does not touch it.
        public static bool GlowShown(bool low, bool foundry) => !low && foundry;
        /// The glow mesh is built for op 2 districts only (the Undercity has none).
        public static bool GlowBuilt(Hardlight.Gen.ProfileId? profile) => profile == Hardlight.Gen.ProfileId.FoundryBelt;

        public static int HaloCap(bool web) => web ? MaxHalosWeb : MaxHalos;
        /// Lamps that get a glow: none on low, else at most the cap.
        public static int HaloCount(int lamps, bool web, bool low) => low || lamps <= 0 ? 0 : Mathf.Min(lamps, HaloCap(web));

        /// Which lamps get a glow when there are more than the cap: an even stride over the list (no region goes dark). Fills into.
        public static void PickHalos(int lamps, int cap, List<int> into)
        {
            into.Clear();
            if (lamps <= 0 || cap <= 0) return;
            if (lamps <= cap) { for (int i = 0; i < lamps; i++) into.Add(i); return; }
            for (int i = 0; i < cap; i++) into.Add((int)((long)i * lamps / cap));
        }

        public struct FogParams
        {
            public float Density, Falloff, Start, MaxOpacity, Base, Extinction;
            public float NearCap, NearTo, FarFrom, WarmBelow, CoolAbove;
            public Color Colour;      // sRGB, high (CoolAbove and up)
            public Color ColourLow;   // sRGB, low (WarmBelow and down)
            public float HazeMax, HazeStart, HazeDensity;   // the height-free distance haze (Undercity only; 0 = none)
        }

        static float C(float v, float lo, float hi, float nan) => float.IsNaN(v) ? nan : v < lo ? lo : v > hi ? hi : v;
        /// Every fog value in a range the shader is safe with: density 0..0.05 per m, falloff 0.01..1 per m, start 0..80 m, opacity 0..0.95,
        /// base -50..200 m, extinction 0..1; NaN takes the default.
        public static FogParams Clamp(FogParams p)
        {
            p.Density = C(p.Density, 0f, 0.05f, Density);
            p.Falloff = C(p.Falloff, 0.01f, 1f, Falloff);
            p.Start = C(p.Start, 0f, 80f, Start);
            p.MaxOpacity = C(p.MaxOpacity, 0f, 0.95f, MaxOpacity);
            p.Base = C(p.Base, -50f, 200f, 0f);
            p.Extinction = C(p.Extinction, 0f, 1f, Extinction);
            p.NearCap = C(p.NearCap, 0f, p.MaxOpacity, Mathf.Min(NearCap, p.MaxOpacity));
            p.NearTo = C(p.NearTo, p.Start, 400f, NearTo);
            p.FarFrom = C(p.FarFrom, p.NearTo + 1f, 800f, Mathf.Max(FarFrom, p.NearTo + 1f));
            p.WarmBelow = C(p.WarmBelow, 0f, 100f, WarmBelow);
            p.CoolAbove = C(p.CoolAbove, p.WarmBelow + 0.5f, 200f, Mathf.Max(CoolAbove, p.WarmBelow + 0.5f));
            p.HazeMax = C(p.HazeMax, 0f, 0.95f, 0f); p.HazeStart = C(p.HazeStart, 0f, 1000f, 0f); p.HazeDensity = C(p.HazeDensity, 0f, 0.05f, 0f);
            return p;
        }

        /// The fog at blend t over a street at baseY: the day share by day rising to the full density at night; high, the horizon colour of
        /// the blend; low, that horizon mixed toward the sodium dusk as far as the lamps are lit (none by day).
        public static FogParams At(float t, float baseY)
        {
            t = float.IsNaN(t) ? 0f : Mathf.Clamp01(t);
            var sky = HlDayNight.Blend(t, true).SkyBottom;   // op 2 only: the Foundry's day key (fix round W)
            bool smog = HlDayNight.SmogFor(true, false);     // `look smog`: a dark fog colour, a thicker day share, the distance haze
            float fv = smog ? SmogFogValue : FogValue;
            var high = new Color(sky.r * fv, sky.g * fv, sky.b * fv, 1f);
            var low = Color.Lerp(high, WarmHex * fv, WarmMix * HlDayNight.Lamps(t)); low.a = 1f;
            return Clamp(new FogParams
            {
                HazeMax = smog ? SmogHazeMax : 0f, HazeStart = smog ? SmogHazeStart : 0f, HazeDensity = smog ? SmogHazeDensity : 0f,
                Density = Density * Mathf.Lerp(smog ? SmogDayShare : DayShare, 1f, t), Falloff = Falloff, Start = Start, MaxOpacity = MaxOpacity, Base = baseY, Extinction = Extinction,
                NearCap = NearCap, NearTo = NearTo, FarFrom = FarFrom, WarmBelow = WarmBelow, CoolAbove = CoolAbove,
                Colour = high, ColourLow = low,
            });
        }

        /// The shader's fog cover at a pixel (pass 0's twin; tests and the readability check use it): camera height and sample height
        /// above the base, distance in metres. Returns the share of the pixel the fog covers (alpha before the extinction share): the
        /// height fog times MaxOpacity, never more than the cap (NearCap out to NearTo, rising to MaxOpacity by FarFrom).
        public static float CoverAt(FogParams p, float camY, float sampleY, float dist)
        {
            float k = p.Falloff, y0 = Mathf.Max(camY - p.Base, 0f), y1 = Mathf.Max(sampleY - p.Base, 0f), kd = k * (y1 - y0);
            float shape = Mathf.Abs(kd) > 0.001f ? (1f - Mathf.Exp(-kd)) / kd : 1f - 0.5f * kd;
            float od = p.Density * Mathf.Exp(-k * y0) * shape * Mathf.Max(dist - p.Start, 0f);
            float cap = Mathf.Lerp(p.NearCap, p.MaxOpacity, Mathf.Clamp01((dist - p.NearTo) / (p.FarFrom - p.NearTo)));
            float street = Mathf.Min((1f - Mathf.Exp(-od)) * p.MaxOpacity, cap);
            float haze = HazeAt(p, dist);
            return haze <= 0f ? street : 1f - (1f - street) * (1f - haze);
        }

        /// How warm the fog is at a sample height over the base: 1 at WarmBelow and under, 0 at CoolAbove and over (smoothstep between).
        public static float WarmAt(FogParams p, float sampleY)
        {
            float x = Mathf.Clamp01((sampleY - p.Base - p.WarmBelow) / (p.CoolAbove - p.WarmBelow));
            return 1f - x * x * (3f - 2f * x);
        }
    }

    /// Owns the street fog material and pass (HlLook makes it, after HlWeather). Apply(...) from HlLook.ApplyLights writes the values;
    /// the pass is enqueued for the raid camera only while the fog or the lamp glow shows and RenderSettings.fog is on (the Netsight turns
    /// it off); with the fog off it draws the glow mesh alone.
    public sealed class HlLookFog : MonoBehaviour
    {
        HlRunner runner; HlWeather weather; Material mat; HlLookFogPass pass; bool hooked;
        float lastT, heightAt = float.NaN;
        /// The map-edge skyline (fix round W, item f), mounted here.
        public HlOutskirts Outskirts { get; private set; }
        /// The Foundry's smoke and plumes over the heroes (smoke slice, tech-artist 2026-11-23), mounted here.
        public HlSmoke Smoke { get; private set; }
        /// The street fog as the raid camera sees it now (Params eased by its height: HlFogRules.AtHeight).
        public HlFogRules.FogParams Seen { get; private set; }
        /// The fog (pass 0) shows.
        public bool Shown { get; private set; }
        /// The lamp glow (pass 1) shows: op 2, not quality low, lamps lit (it draws once HlWeather has built the glow mesh).
        public bool GlowShown { get; private set; }
        /// Whether the pass is enqueued for the raid camera: the fog shows, or the glow shows and its mesh is built.
        public bool Drawn => Shown || (GlowShown && weather != null && weather.GlowMesh != null);
        public HlFogRules.FogParams Params { get; private set; }
        public Material Material => mat;
        static readonly int FogA = Shader.PropertyToID("_HlFogA"), FogB = Shader.PropertyToID("_HlFogB"), FogCol = Shader.PropertyToID("_HlFogColor"),
            GlowA = Shader.PropertyToID("_HlGlowA"), GlowB = Shader.PropertyToID("_HlGlowB"), GlowC = Shader.PropertyToID("_HlGlowC"), GlowCol = Shader.PropertyToID("_HlGlowColor"),
            FogC = Shader.PropertyToID("_HlFogC"), FogColLow = Shader.PropertyToID("_HlFogColorLow"), GlowD = Shader.PropertyToID("_HlGlowD"), GlowE = Shader.PropertyToID("_HlGlowE"),
            FogD = Shader.PropertyToID("_HlFogD"), FogE = Shader.PropertyToID("_HlFogE"), FogF = Shader.PropertyToID("_HlFogF");

        public void Init(HlRunner r, HlWeather w)
        {
            runner = r; weather = w;
            var sh = HlShaderRefs.Find("Hardlight/StreetFog");
            if (sh != null) mat = CoreUtils.CreateEngineMaterial(sh);
            pass = new HlLookFogPass { Material = mat };
            Outskirts = gameObject.AddComponent<HlOutskirts>(); Outskirts.Init(r, w);
            Smoke = gameObject.AddComponent<HlSmoke>(); Smoke.Init(r);
            if (Application.isPlaying && mat != null) { RenderPipelineManager.beginCameraRendering += Enqueue; hooked = true; }
        }

        /// The look at blend t: the fog shown (HlFogRules.FogShown), the glow shown (HlFogRules.GlowShown), the lamps' level
        /// (HlWeather.LampLevel) and whether it rains (flecks in the cones).
        public void Apply(float t, bool shown, bool glow, float lampLevel, bool rain) => Apply(t, shown, glow, lampLevel, rain, false);

        /// The same, with the district's warm low band: undercity picks HlFogRules.At(t, baseY, true) (the Undercity visible pass).
        public void Apply(float t, bool shown, bool glow, float lampLevel, bool rain, bool undercity)
        {
            Shown = shown && mat != null;
            GlowShown = glow && mat != null && lampLevel > 0.001f;
            var p = HlFogRules.At(t, weather != null ? weather.StreetY : 0f, undercity);
            Params = p; Seen = p; lastT = t; heightAt = float.NaN;
            if (mat == null) return;
            bool web = HlFogRules.Web;
            var fc = p.Colour.linear;
            mat.SetVector(FogA, new Vector4(p.Density, p.Falloff, p.Start, p.MaxOpacity));
            mat.SetVector(FogB, new Vector4(p.Base, p.Extinction, p.WarmBelow, p.CoolAbove));
            mat.SetVector(FogC, new Vector4(p.NearCap, p.NearTo, p.FarFrom, 0f));
            mat.SetColor(FogCol, fc);
            mat.SetColor(FogColLow, p.ColourLow.linear);
            mat.SetVector(GlowA, new Vector4(Mathf.Clamp01(lampLevel), web ? HlFogRules.HaloRangeWeb : HlFogRules.HaloRange, web ? HlFogRules.ConeRangeWeb : HlFogRules.ConeRange, HlFogRules.NearFade));
            mat.SetVector(GlowB, new Vector4(HlWeather.LampHeight + 0.4f, HlFogRules.ConeTopR, HlFogRules.ConeBottomR, rain ? 1f : 0f));
            mat.SetVector(GlowC, new Vector4(HlFogRules.HaloDraw, HlFogRules.HaloGain, HlFogRules.ConeGain, HlFogRules.HaloWhite));
            mat.SetVector(GlowD, new Vector4(HlFogRules.PoolLong * 0.5f, HlFogRules.PoolShort * 0.5f, HlFogRules.PoolGain, HlFogRules.PoolDepth));
            mat.SetVector(GlowE, new Vector4(HlFogRules.HaloCover, HlFogRules.ConeCover, HlWeather.LampHeight, HlFogRules.PoolCover));
            mat.SetColor(GlowCol, HlWeather.Sodium.linear);
            // the map edge: the grid's rect and the thickening past it (HlFogRules.EdgeCover)
            var g = runner != null && runner.Raid != null && runner.Raid.District != null ? runner.Raid.District.Grid : null;
            mat.SetVector(FogD, g != null ? new Vector4(0f, 0f, g.W, g.D) : Vector4.zero);
            var edge = HlFogRules.EdgeFor(t, undercity);
            mat.SetVector(FogE, g != null ? new Vector4(edge.x, edge.y, 0f, 0f) : Vector4.zero);
            mat.SetVector(FogF, new Vector4(p.HazeMax, p.HazeStart, p.HazeDensity, 0f));
            pass.FogOn = Shown;
            pass.GlowOn = glow && lampLevel > 0.001f;
        }

        void Enqueue(ScriptableRenderContext ctx, Camera cam)
        {
            if (!Drawn || !RenderSettings.fog || cam == null || cam.cameraType != CameraType.Game) return;
            if (runner != null && runner.Cam != null && cam != runner.Cam) return;
            pass.Glow = weather != null ? weather.GlowMesh : null;
            float y = weather != null ? weather.StreetY : 0f;   // the lamps may be built after the last Apply (a new raid): follow the street
            if (y != Params.Base) { var p = Params; p.Base = HlFogRules.Clamp(new HlFogRules.FogParams { Base = y, Density = p.Density, Falloff = p.Falloff, Start = p.Start, MaxOpacity = p.MaxOpacity, Extinction = p.Extinction }).Base; Params = p; mat.SetVector(FogB, new Vector4(p.Base, p.Extinction, p.WarmBelow, p.CoolAbove)); }
            Height(cam.transform.position.y - Params.Base);
            cam.GetUniversalAdditionalCameraData().scriptableRenderer?.EnqueuePass(pass);
        }

        /// Fog from above (fix round W, item d): the cover and the high colour at the camera's height over the street; writes only when
        /// the eased values move (a held camera costs nothing).
        void Height(float camH)
        {
            float e = HlFogRules.HighEaseOn ? HlFogRules.HighEase(camH) : 0f;
            if (e == heightAt) return;
            heightAt = e;
            var p = HlFogRules.AtHeight(Params, lastT, camH);
            Seen = p;
            mat.SetVector(FogA, new Vector4(p.Density, p.Falloff, p.Start, p.MaxOpacity));
            mat.SetVector(FogC, new Vector4(p.NearCap, p.NearTo, p.FarFrom, 0f));
            mat.SetColor(FogCol, p.Colour.linear);
        }

        void OnDestroy()
        {
            if (hooked) RenderPipelineManager.beginCameraRendering -= Enqueue;
            hooked = false;
            if (mat != null) CoreUtils.Destroy(mat);
        }
    }
}
