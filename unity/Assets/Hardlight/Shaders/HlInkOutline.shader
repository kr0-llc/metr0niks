// Hardlight/InkOutline: the full-screen ink pass, after InkPoc's (copied; InkPoc stays untouched), with the board's
// line weights: heavy brush silhouettes where depth jumps (things against what is behind them) and fine pen lines
// on interior creases (normal changes on one surface). Lines thin with distance. A deep indigo night sky with a
// low neon haze over the skyline, and a lighter paper than the PoC so the mid-tones stay deep.
// Globals: InkPoc's InkLook (_InkLine, _InkEdge, _InkPaper, colours) plus Hardlight's _HlLine and _HlSky.
Shader "Hardlight/InkOutline"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "HlInkOutline"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Assets/Hardlight/Ink/Shaders/InkNoise.hlsl"
            #include "HlInk.hlsl"

            float4 _InkLine;        // x (unused here), y boil 0..1, z boil fps, w line darkness
            float4 _InkEdge;        // x depth sensitivity, y normal sensitivity, z depth threshold, w normal threshold
            float4 _InkLineColor;
            float4 _InkNetLineColor;
            float4 _InkPaper;       // x grain, y paper tint, z fibre, w panel frame px
            float4 _InkPaperColor;
            float4 _InkSkyTop;
            float4 _InkSkyBottom;
            float _InkNetsight;
            float4 _HlLine;         // x silhouette px, y interior px, z interior darkness, w metres where lines start thinning
            float4 _HlGrade;        // x S-curve, y saturation, z gain, w lift (perceptual space)
            float4 _HlHatch;        // x hatch starts below this perceptual luma, y fully dark below, z strength
            float4 _HlSky;          // rgb neon haze over the horizon, a its strength
            float4 _HlSkyNeon;      // x lobes on (0 = the one haze of today), y the camera's azimuth (radians); _HlSkyPink/_HlSkyCyan the lobe colours (HlLook.Night)
            float4 _HlSkyPink, _HlSkyCyan;
            float _HlSkyT;          // the cloud drift clock: the sim Tick / 60 (0 with no raid), so both machines show the same sky at the same tick
            float _HlSmogSky;       // `look smog` (Foundry only, HlLook): the sky gradient curve exponent, 0 = the plain gradient (today)
            float4 _HlDaySky;       // Day to night (HlLook): x how much day sky (cream sun, flat cumulus; 1 at t = 0, 0 once the dusk is past); yzw the sun direction (the key light's, fixed)
            float4 _HlNeon;         // Day to night (HlLook, HlDayNight): x window schedule, y facade saturation (1 day, HlNeonMath.NeonBaseSat at night), z haze amount, all 0..1 and continuous
            // World line hierarchy (Foundry kit slice 2b, tech-artist review 2026-11-20 item 2; HlLook.WorldLineWeight, 0 = the look before it exactly):
            // ink v2 world silhouettes keep at least HlLook.WorldSilPx (2 px at 1080p) out to 140 m and stay full ink to there; normal-only
            // seams thin and fade between 30 and 70 m. A plain global float: no keyword, no variant, no extra taps.
            float _HlWorldLineWeight;
            float _HlNoLines;       // 1 = no ink lines at all, the grade, fog and sky stay (the Flat Kit look: LookProfile.FlatKit, HlLook)
            float _HlNoNormalsTex;
            // Fog from above (fix round W, item d; HlFogRules.HighGlobal, set by HlLook from the camera's height over the Foundry street;
            // zero at eye height and wherever no look runs): x the share of the neon haze cut, y how far the haze colour goes from the
            // lavender lobes to the sky top's indigo, z the share of the far world line fade cut. A plain global: no keyword, no variant.
            // w (industrial scale fix pass, 2026-11-21): the sky skyline's drop, in elevation (HlFogRules.SkyDrop): as the camera rises the
            // painted skyline sinks as a city about 900 m out would, so from the high orbit it stands on the far ground, not over a pale gap
            // in the sky (playtest s7: "a ring of skyline buildings hangs upside down across the sky"). 0 at eye height and off the Foundry.
            float4 _HlHighFog;
            // The furnace works' sky (Foundry industrial scale slice C fix pass, 2026-11-21; HlOutskirts.SkyDip, zero off the Foundry or with
            // the heroes off): x the works' azimuth (radians, atan2(x, z)), y the sector's half width, z the share of the painted towers' height
            // kept in it. The skyscrapers painted behind the works stood twice their height on screen and made them read small; in the
            // sector the skyline drops to low industrial roofs (ASSET-090 r2's background). A plain global: no keyword, no variant, ~8 ALU on sky pixels.
            float4 _HlSkyDip;
            // Two more sectors (Foundry industrial scale grow pass, 2026-11-21, tech-artist): the nuclear plant's (north, from the north street)
            // and the assembly bay's (east-south-east, from Stop 8), the same form; zero vectors leave the skyline as it is. ~16 ALU more on sky pixels.
            float4 _HlSkyDipN, _HlSkyDipE;

            float HlSkyDipK(float az, float4 d)
            {
                float a = abs(atan2(sin(az - d.x), cos(az - d.x)));
                return lerp(1.0, d.z, (1.0 - smoothstep(d.y * 0.6, d.y, a)) * step(0.0001, d.y));
            }

            // Night (BOARD District ambience item 3): two neon lobes in the low cloud, pink about 50 degrees left and cyan 50 degrees
            // right of where the camera looks, so the city's two sides bounce their own colour. Zero when the lobes are off.
            float3 HlNeonLobes(float2 uv)
            {
                if (_HlSkyNeon.x <= 0.0) return 0.0;
                float3 wp = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                float3 d = normalize(wp - _WorldSpaceCameraPos);
                float rel = atan2(d.x, d.z) - _HlSkyNeon.y; rel = atan2(sin(rel), cos(rel));
                float a = (rel + 0.9) / 0.7, b = (rel - 0.9) / 0.7;   // squared by hand: pow() of a negative base is undefined on GPUs
                float pinkL = exp(-a * a), cyanL = exp(-b * b);
                return (_HlSkyPink.rgb * pinkL + _HlSkyCyan.rgb * cyanL) * _HlSkyNeon.x;
            }
            // Neon haze (HlNeonMath.HazeWeight; constants pinned by a source-scan test): far geometry takes the lobes by linear depth,
            // 0 to 60 m, up to 0.35 at 220 m; tower tops keep 0.35 of it (from 20 to 140 m up), so the sky line stays navy.
            float HlNeonHaze(float depth, float y)
            {
                return 0.35 * smoothstep(60.0, 220.0, depth) * lerp(1.0, 0.35, smoothstep(20.0, 140.0, y));
            }
            // ink look v2 (_HlInkV2 in HlInk.hlsl): the actor jump-flood field and the paper grain. _HlActor* come from the pass's
            // property block (InkOutlinePass with InkJumpFlood); _HlPaperTex is set on the material by HlLook.
            TEXTURE2D(_HlActorJfa);   // rg: pixel position of the nearest actor-mask pixel, -1 where none
            float4 _HlActor;          // x on, y actor line px, z boil 0..1, w enemy line px (0 = same as actors)
            float4 _HlActorSize;      // the field's size: w, h, 1/w, 1/h
            TEXTURE2D(_HlPaperTex); SAMPLER(sampler_HlPaperTex);   // tileable paper grain, 0.5 mean

            float EyeDepth(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            // depth jump across a ring of radius r: a silhouette against what is behind
            float DepthEdge(float2 uv, float2 r, float cd, float thr)
            {
                float2 o1 = float2(r.x, r.y), o2 = float2(-r.x, r.y);
                float d1 = EyeDepth(uv + o1), d2 = EyeDepth(uv + o2), d3 = EyeDepth(uv - o1), d4 = EyeDepth(uv - o2);
                // the nearer side owns the line, so a thick stroke sits on the object, not on the far wall
                float dz = (max(abs(d1 - d3), abs(d2 - d4))) / max(min(min(d1, d3), min(d2, d4)), 0.5);
                return saturate((dz * _InkEdge.x - thr) * 4);
            }

            // v2 (finding 2): one-sided. Only the nearer side of a depth jump fires, so the line sits on the object and never
            // haloes onto the far wall or the sky
            float DepthEdgeNear(float2 uv, float2 r, float cd, float thr)
            {
                float2 o1 = float2(r.x, r.y), o2 = float2(-r.x, r.y);
                float d1 = EyeDepth(uv + o1), d2 = EyeDepth(uv + o2), d3 = EyeDepth(uv - o1), d4 = EyeDepth(uv - o2);
                float dz = max(0.0, max(max(d1, d2), max(d3, d4)) - cd) / max(cd, 0.5);
                return saturate((dz * _InkEdge.x - thr) * 4);
            }

            float NormalEdge(float2 uv, float2 r)
            {
                float2 o1 = float2(r.x, r.y), o2 = float2(-r.x, r.y);
                float3 n1 = SampleSceneNormals(uv + o1), n2 = SampleSceneNormals(uv + o2);
                float3 n3 = SampleSceneNormals(uv - o1), n4 = SampleSceneNormals(uv - o2);
                float dn = length(n1 - n3) + length(n2 - n4);
                return saturate((dn * _InkEdge.y - _InkEdge.w) * 4);
            }

            half4 frag (Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 px = 1.0 / _ScreenParams.xy;
                float2 pxPos = uv * _ScreenParams.xy;
                float t = floor(_Time.y * _InkLine.z);

                float2 suv0 = uv;

                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = raw <= 0.000001;
                #else
                    bool sky = raw >= 0.999999;
                #endif
                float cd0 = EyeDepth(suv0);
                // distance taper (QA fix round 1, kr0: far enemies vanished under thick lines and the far end flickered): past FarStart metres the
                // brush thins to a 1 px line over FarSpan, the boil and dry-brush noise settle, the pen creases fade out, and the depth threshold rises
                // so oblique ground and walls stop shimmering
                float taper = saturate((cd0 - 40.0) / 160.0);
                bool v2 = _HlInkV2 > 0.5;
                float2 jitter;
                float pressN;
                if (!v2)
                {
                    float nA = InkNoise2(pxPos / 38.0 + t * 13.17);
                    float nB = InkNoise2(pxPos / 38.0 + t * 7.31 + 19.0);
                    jitter = (float2(nA, nB) - 0.5) * 2.0 * _InkLine.y * 1.2 * px * (1.0 - taper);
                    pressN = InkNoise2(pxPos / 55.0 + t * 2.3);
                }
                else
                {
                    // v2 (finding 9): world lines get a static wobble anchored to the world position, so they stay put while the
                    // camera moves; only the actor line boils
                    float3 wsW = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                    float wA = InkNoise2(wsW.xz * 0.9 + wsW.y * 0.37);
                    float wB = InkNoise2(wsW.zy * 0.9 + wsW.x * 0.23 + 19.0);
                    jitter = (float2(wA, wB) - 0.5) * 2.0 * _InkLine.y * 1.2 * px * (1.0 - taper);
                    pressN = InkNoise2(wsW.xz * 0.35 + wsW.y * 0.5 + 5.0);
                }
                // v2 (finding 1): the actor silhouette from the jump-flood field, a constant-width closed line around every
                // actor (mechs and enemies), boiling at the ink boil rate. actorIn marks actor pixels (finding 7, 8).
                float actorIn = 0.0, actorNear = 0.0, actorLine = 0.0;
                if (v2 && _HlActor.x > 0.5)
                {
                    float2 seed = LOAD_TEXTURE2D(_HlActorJfa, int2(input.positionCS.xy)).rg;
                    if (seed.x >= 0.0)
                    {
                        float dpx = length(seed - input.positionCS.xy);
                        float seedEye = EyeDepth(seed * _HlActorSize.zw);
                        actorIn = step(dpx, 0.5);
                        float wPx = _HlActor.y * lerp(1.0, 0.5, saturate((seedEye - 60.0) / 200.0));   // far actors keep a thinner line
                        // enemy seeds carry frac(x) .75 (mechs .5, see HlInkJfa): a thinner line that thins from 20 m (HlLook.EnemyLinePx)
                        if (_HlActor.w > 0.0 && frac(seed.x) > 0.625) wPx = _HlActor.w * lerp(1.0, 0.55, saturate((seedEye - 20.0) / 120.0));
                        wPx *= lerp(1.0, 0.85 + 0.3 * InkNoise2(seed / 40.0 + t * 13.17), _HlActor.z);  // boil along the contour
                        actorLine = step(0.5, dpx) * (1.0 - smoothstep(wPx - 0.75, wPx + 0.75, dpx));
                        actorLine *= step(seedEye - (0.5 + 0.02 * seedEye), cd0);   // a wall in front of the actor cuts the line
                        actorNear = max(actorIn, saturate(actorLine * 4.0));
                    }
                }

                float2 suv = uv + jitter;
                float cd = EyeDepth(suv);
                // brush pressure: the heavy line swells and thins along its length; both lines thin with distance
                float far = lerp(max(0.72, 1.0 / (1.0 + max(0.0, cd - _HlLine.w) / 160.0)), 0.0, taper);   // look 3 kept it near full width; the taper now takes it to the 1 px floor
                float press = lerp(1.0, v2 ? 0.8 + 0.4 * pressN : 0.45 + 1.25 * pressN, _InkLine.y * (1.0 - taper));   // v2: 0.8 to 1.2 (finding 2)
                // world line hierarchy (_HlWorldLineWeight, ink v2 only, never on actor pixels): the silhouette ring keeps a 2 px floor at
                // 1080p (HlLook.WorldSilPx). The outer ring's depth threshold grows with it, so the per-pixel sensitivity on oblique ground and
                // far walls stays what it was (no new crawl); the inner ring keeps today's threshold, so no line that fired before is lost
                float wl = v2 ? saturate(_HlWorldLineWeight) * (1.0 - actorNear) : 0.0;
                float silPx0 = max(1.0, _HlLine.x * press * far);
                float silPx = max(silPx0, lerp(1.0, 2.0 * max(0.6, _ScreenParams.y / 1080.0), wl));
                float2 rSil = px * silPx;
                float2 rIn = px * max(0.5, _HlLine.y * lerp(1.0, far, 0.5));
                float thr = _InkEdge.z * lerp(1.0, 2.5, taper);
                float thrOut = thr * (silPx / silPx0);

                float sil;
                // no pen creases beyond about 90 m; under the line hierarchy the seams are lighter and gone by 70 m (HlLook.WorldSeamFade)
                // WebGL skips DepthNormals prepass (_HlNoNormalsTex > 0.5), avoiding a duplicate geometry pass every frame.
                float innerFade = 1.0 - smoothstep(30.0, lerp(90.0, 70.0, wl), cd);
                float inner = (_HlNoNormalsTex < 0.5 && innerFade > 0.001 && _HlLine.z > 0.001)
                    ? NormalEdge(suv, rIn) * _HlLine.z * innerFade * lerp(1.0, 0.75, wl)
                    : 0.0;
                if (v2)
                {
                    // v2 (finding 2): one-sided test, two rings (no 1.6x ring), no boiling dry brush on the world
                    sil = max(DepthEdgeNear(suv, rSil, cd, thrOut), DepthEdgeNear(suv, rSil * 0.5, cd, thr));
                }
                else
                {
                    sil = max(DepthEdge(suv, rSil, cd, thr), max(DepthEdge(suv, rSil * 0.5, cd, thr), DepthEdge(suv, rSil * 1.6, cd, thr) * 0.85));
                    // dry brush: the thick stroke breaks into bristle streaks where the pressure is light
                    sil *= lerp(1.0, smoothstep(0.06, 0.28, InkNoise2(float2(pxPos.x / 3.0, pxPos.y / 9.0) + t * 3.1)), 0.3 * _InkLine.y * (1.0 - taper) * saturate(2.0 - press));
                    // dry-brush breaks on the fine lines only
                    inner *= lerp(1.0, smoothstep(0.12, 0.32, InkNoise2(pxPos / 6.0 + t * 5.0)), 0.45 * _InkLine.y * (1.0 - taper));
                }
                float edge = saturate(max(sil, inner) * 1.15);
                edge *= saturate(1.6 - cd / 420.0);

                float3 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb;
                if (sky)
                {
                    float w = InkFbm2(uv * float2(3.0, 1.6) + float2(0.0, 0.1));
                    float h = saturate(uv.y * 1.25 - 0.1 + (w - 0.5) * 0.45);
                    if (_HlSmogSky > 0.01) h = pow(h, _HlSmogSky);   // smog: a long ochre horizon band, the teal only high
                    float3 skyCol = lerp(_InkSkyBottom.rgb, _InkSkyTop.rgb, h);
                    // the city's neon bleeding into low cloud; at night (HlLook.Night, _HlSkyNeon.x > 0) two lobes, pink left and cyan right of the camera
                    float low = pow(saturate(1.0 - h * 1.6), 2.0) * (0.7 + 0.6 * w);
                    skyCol += (_HlSky.rgb + HlNeonLobes(uv)) * _HlSky.a * low;
                    float bloomRim = frac(w * 3.0);
                    skyCol *= 1 - 0.14 * smoothstep(0.8, 0.95, bloomRim);
                    if (_HlDaySky.x > 0.001)
                    {
                        // day (ASSET-063 avenue-day): a cream sun disc with a pen ring, and flat cumulus with a blue underside and an ink edge. Both are fixed in
                        // the world (world direction, not screen), so they do not slide as the camera turns; the sun keeps the key light's direction.
                        float3 dsk = normalize(ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos);
                        float sd = dot(dsk, _HlDaySky.yzw);
                        float disc = smoothstep(0.99715, 0.9976, sd);
                        float ring = smoothstep(0.9968, 0.9970, sd) * (1.0 - smoothstep(0.9971, 0.99725, sd));
                        float2 cu = float2(atan2(dsk.x, dsk.z) * 3.2 + _HlSkyT * 0.01, dsk.y * 6.0);
                        float cn = InkFbm2(cu * float2(1.0, 1.7));
                        float cn2 = InkFbm2((cu + float2(0.0, 0.16)) * float2(1.0, 1.7));
                        float band = smoothstep(0.02, 0.1, dsk.y) * (1.0 - smoothstep(0.45, 0.7, dsk.y));
                        float cm = step(0.6, cn) * band, cm2 = step(0.6, cn2) * band;
                        float cedge = saturate(step(0.6, cn) - step(0.6 + 0.022, cn)) * band;
                        float3 dayCol = skyCol;
                        dayCol = lerp(dayCol, float3(0.96, 0.93, 0.86), cm);
                        dayCol = lerp(dayCol, float3(0.66, 0.72, 0.88), cm * (1.0 - cm2));      // the blue underside
                        dayCol = lerp(dayCol, _InkLineColor.rgb * 2.2, cedge * 0.8);
                        dayCol = lerp(dayCol, float3(0.99, 0.96, 0.86), disc);
                        dayCol = lerp(dayCol, _InkLineColor.rgb * 2.2, ring * 0.7);
                        skyCol = lerp(skyCol, dayCol, _HlDaySky.x);
                    }
                    if (_HlSmogSky > 0.01)
                    {
                        // smog roll (F4, `look smog` only): two or three very large, slow, flat dark masses high over the district, fixed in the world like the
                        // cumulus they replace, two flat bands (a dark body, a darker top) and no ink edge; kept above the ochre horizon band (elevation 10 degrees).
                        float3 rsk = normalize(ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos);
                        float2 ru = float2(atan2(rsk.x, rsk.z) * 0.9 + _HlSkyT * 0.0025, rsk.y * 2.2);
                        float rn = InkFbm2(ru * float2(1.0, 1.9) + 7.0), rn2 = InkFbm2((ru + float2(0.0, 0.18)) * float2(1.0, 1.9) + 7.0);
                        float rband = smoothstep(0.17, 0.30, rsk.y) * (1.0 - smoothstep(0.7, 0.95, rsk.y));
                        float rm = smoothstep(0.44, 0.48, rn) * rband;
                        skyCol = lerp(skyCol, float3(0.030, 0.030, 0.034), rm * 0.92);
                        skyCol = lerp(skyCol, float3(0.017, 0.017, 0.020), rm * smoothstep(0.44, 0.48, rn2) * 0.7 * (1.0 - smoothstep(0.44, 0.48, InkFbm2((ru + float2(0.0, -0.18)) * float2(1.0, 1.9) + 7.0))));
                    }
                    col = lerp(skyCol, float3(0, 0, 0), _InkNetsight);
                }

                if (!sky)
                {
                    if (_HlFlat.x <= 0.5)
                    {
                        // look 4: graded in perceptual (gamma) space, so the thresholds mean what they say. The board is a quiet slate:
                        // mid values, muted colour, near-black ink only in lines and the deepest recesses (HlGrade knobs below).
                        float3 pc = pow(max(col, 0.0), 0.4545);
                        float plum = dot(pc, float3(0.299, 0.587, 0.114));
                        pc = lerp(pc, smoothstep(0.0, 1.0, pc), _HlGrade.x);                 // S-curve amount
                        pc = lerp(plum.xxx, pc, _HlGrade.y * (1.0 + 0.12 * actorIn));             // saturation (v2: actors a touch more)
                        pc = lerp(pc, pc * float3(0.9, 0.94, 1.06), smoothstep(0.4, 0.0, plum) * 0.45 * (1.0 - actorIn));   // darks lean slate-blue (v2: not on actors, finding 7)
                        pc = lerp(pc, pc * float3(1.06, 1.02, 0.94), smoothstep(0.55, 0.95, plum) * 0.5); // lights lean cream
                        pc = pc * _HlGrade.z + _HlGrade.w;                                     // gain, lift
                        if (_HlNeon.y < 0.999)
                        {
                            // neon grade (HlNeonMath.NeonDesat): the base desaturation the Volume did (-18) now lives here, so light keeps its
                            // chroma: a pixel with a channel over 1.55 (signs, lasers, windows, lamp heads) is not desaturated; the knee starts at 1.25,
                            // above a key-lit white facade and an ordinary spill pool
                            float emit = smoothstep(1.25, 1.55, max(col.r, max(col.g, col.b)));
                            float nl = dot(pc, float3(0.299, 0.587, 0.114));
                            pc = lerp(nl.xxx, pc, lerp(_HlNeon.y, 1.0, emit));
                        }
                        pc *= 1.0 - 0.22 * smoothstep(0.6, 1.0, pc);                           // the boards have no pure white: a soft shoulder
                        // hatching in the deepest shadows only: pen strokes in screen space
                        float dark = smoothstep(_HlHatch.x, _HlHatch.y, plum) * (1.0 - _InkNetsight) * (v2 ? 0.0 : 1.0);   // v2: no screen-space hatch; InkLit hatches from SSAO (finding 5)
                        float hs = 7.0 + 3.0 * step(plum, 0.18);
                        float hd = (pxPos.x + pxPos.y) / hs + InkNoise2(pxPos / 31.0 + t * 1.7) * 1.4;
                        float stroke = 1.0 - smoothstep(0.16, 0.30, abs(frac(hd) - 0.5) * 2.0);
                        float cross = 1.0 - smoothstep(0.14, 0.26, abs(frac((pxPos.x - pxPos.y) / (hs * 1.3) + 0.37) - 0.5) * 2.0);
                        float hh = max(stroke, cross * step(plum, _HlHatch.y + 0.04));
                        pc = lerp(pc, pow(_InkLineColor.rgb, 0.4545) * 1.4, hh * dark * _HlHatch.z * saturate(1.6 - cd / 140.0));
                        col = pow(max(pc, 0.0), 2.2);
                    }
                    if (_HlNeon.z > 0.001)
                    {
                        // neon haze in depth: towers past 60 m sit in the pink and cyan lobes; actors keep their own colour (government red reads)
                        float3 wsH = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                        float hz = HlNeonHaze(cd0, wsH.y) * (1.0 - actorNear) * (1.0 - _InkNetsight) * _HlNeon.z * (1.0 - _HlHighFog.x);
                        col = lerp(col, lerp(_InkSkyBottom.rgb + HlNeonLobes(uv) * 0.45, _InkSkyTop.rgb, _HlHighFog.y), hz);
                    }
                }
                else
                {
                    // layered towers behind the street: two skyline bands, the far one hazed, the near one dark with lit windows
                    float3 wpos = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                    float3 dir = normalize(wpos - _WorldSpaceCameraPos);
                    float az = atan2(dir.x, dir.z);
                    float el = dir.y + _HlHighFog.w;
                    float3 hazeCol = lerp(_InkSkyBottom.rgb, _HlSky.rgb + HlNeonLobes(uv) * 0.8, 0.35);   // night: the skyline haze takes the lobe under it
                    float colF = floor(az * 22.0), colN = floor(az * 41.0 + 7.0);
                    float hF = 0.07 + 0.16 * InkNoise2(float2(colF, 3.0)) + 0.10 * step(0.82, InkNoise2(float2(colF, 9.0)));
                    float hN = 0.025 + 0.12 * InkNoise2(float2(colN, 5.0)) + 0.07 * step(0.8, InkNoise2(float2(colN, 1.0)));
                    float colM = floor(az * 31.0 + 3.0);
                    float hM = 0.045 + 0.15 * InkNoise2(float2(colM, 7.0)) + 0.08 * step(0.85, InkNoise2(float2(colM, 2.0)));
                    float dipA = abs(atan2(sin(az - _HlSkyDip.x), cos(az - _HlSkyDip.x)));
                    float dip = lerp(1.0, _HlSkyDip.z, (1.0 - smoothstep(_HlSkyDip.y * 0.6, _HlSkyDip.y, dipA)) * step(0.0001, _HlSkyDip.y));
                    dip *= HlSkyDipK(az, _HlSkyDipN) * HlSkyDipK(az, _HlSkyDipE);   // the plant's and the bay's sectors (grow pass)
                    hF *= dip; hN *= dip; hM *= dip;   // the works' sector: low roofs behind the furnace (HlOutskirts.SkyDip)
                    float midB = step(el, hM) * step(0.0, el + 0.05);
                    float far = step(el, hF) * step(0.0, el + 0.05);
                    float nearB = step(el, hN) * step(0.0, el + 0.05);
                    col = lerp(col, lerp(hazeCol, _InkSkyTop.rgb, 0.3) * 0.86, far * (1.0 - _InkNetsight));                               // far band: pale haze
                    col = lerp(col, lerp(hazeCol, _InkSkyTop.rgb, 0.6) * 0.62 * float3(1.04, 0.97, 1.0), midB * (1.0 - _InkNetsight));    // mid band: a step darker, a touch of mauve between the bands
                    float3 nearCol = _InkLineColor.rgb * 2.5 + _InkSkyTop.rgb * 0.5;
                    col = lerp(col, nearCol, nearB * (1.0 - _InkNetsight));
                    // look 7: ink on the rooflines, a window grid with dark mullions on the mid band, a slow cloud wash across the haze
                    float ew = 0.0045;
                    float lnN = (1.0 - step(el, hN - ew)) * nearB;
                    float lnM = (1.0 - step(el, hM - ew * 0.8)) * midB * (1.0 - nearB);
                    float lnF = (1.0 - step(el, hF - ew * 0.6)) * far * (1.0 - midB) * 0.5;
                    col = lerp(col, _InkLineColor.rgb * 1.6, saturate(lnN + lnM * 0.8 + lnF) * (1.0 - _InkNetsight));
                    float2 mw = float2(az * 31.0 * 7.0, el * 150.0);
                    float2 mcell = floor(mw);
                    // the skyline's rooms follow the window schedule (look pass 2026-11-21: by day the whole sky band twinkled pink and cyan
                    // over the overcast grade): at a quarter strength by day, full as the night comes in
                    float skyWin = lerp(0.25, 1.0, saturate(_HlNeon.x));
                    float mlit = step(0.82, InkNoise2(mcell * 1.71 + 2.0)) * step(0.3, frac(mw.x)) * step(0.3, frac(mw.y)) * midB * (1.0 - nearB) * skyWin;
                    col = lerp(col, lerp(float3(1.0, 0.8, 0.6), float3(0.5, 0.85, 1.0), step(0.5, InkNoise2(mcell + 5.0))) * 0.8, mlit * 0.65 * (1.0 - _InkNetsight));
                    col *= 1.0 - 0.06 * step(0.5, frac(el * 90.0 + InkNoise2(float2(az * 6.0, 1.0)) * 3.0)) * (1.0 - nearB);
                    float2 wc = float2(az * 41.0 * 9.0, el * 190.0);
                    float2 cell = floor(wc);
                    float lit = step(0.9, InkNoise2(cell * 1.37 + 4.0)) * step(0.35, frac(wc.x)) * step(0.35, frac(wc.y));
                    float3 winCol = lerp(float3(1.0, 0.82, 0.55), lerp(float3(1.0, 0.31, 0.6), float3(0.27, 0.88, 1.0), step(0.5, InkNoise2(cell + 9.0))), step(0.5, InkNoise2(cell * 0.7 + 2.0)));
                    col = lerp(col, winCol, lit * nearB * (1.0 - _InkNetsight) * 0.9 * skyWin);
                }

                float3 lineCol = lerp(_InkLineColor.rgb, _InkNetLineColor.rgb, _InkNetsight);
                float3 worldLineCol = lineCol;
                // v2 (finding 8): far world lines go lighter towards the haze; actors keep full ink
                // (line hierarchy: a silhouette keeps full ink to 140 m, a seam lightens from 40 m as before)
                if (v2) worldLineCol = lerp(lineCol, unity_FogColor.rgb, smoothstep(lerp(40.0, 140.0, wl * step(inner, sil)), 250.0, cd) * 0.85 * (1.0 - actorNear) * (1.0 - _InkNetsight) * (1.0 - _HlHighFog.z));
                col = lerp(col, worldLineCol, edge * _InkLine.w * (1.0 - _HlNoLines));
                col = lerp(col, lineCol, actorLine * _InkLine.w * (1.0 - _HlNoLines));

                float paperAmt = (1 - 0.75 * _InkNetsight) * (_HlFlat.x > 0.5 ? 0.0 : 1.0);   // flat look: no paper grain or cream
                float grain = 0.5;
                if (paperAmt > 0.001)
                {
                    if (v2)
                    {
                        // v2 (finding 6): a tileable grain texture instead of 1.6 px value noise, and cream showing through the lights
                        // (weighted by value, so the night darks stay deep)
                        grain = SAMPLE_TEXTURE2D(_HlPaperTex, sampler_HlPaperTex, pxPos / 512.0).r;
                        col *= lerp(1, 1 - _InkPaper.x * (grain - 0.5) * 2.0, paperAmt);
                        float lumaP = pow(max(dot(col, float3(0.2126, 0.7152, 0.0722)), 0.0), 0.4545);
                        float3 cream = _InkPaperColor.rgb * (0.9 + 0.2 * grain);
                        col = lerp(col, lerp(col, cream, 0.5), _InkPaper.y * paperAmt * smoothstep(0.2, 0.8, lumaP));
                    }
                    else
                    {
                        grain = InkNoise2(pxPos / 1.6) * 0.6 + InkNoise2(pxPos / 4.0) * 0.4;
                        float fibre = InkNoise2(float2(pxPos.x / 60.0, pxPos.y / 2.5)) * InkNoise2(pxPos / 25.0);
                        float paperMul = 1 - _InkPaper.x * (grain - 0.5) - _InkPaper.z * smoothstep(0.35, 0.6, fibre);
                        col *= lerp(1, paperMul, paperAmt);
                        col = lerp(col, col * _InkPaperColor.rgb, _InkPaper.y * paperAmt);
                    }
                }

                if (_InkPaper.w > 0.5)
                {
                    float2 d2 = min(pxPos, _ScreenParams.xy - pxPos);
                    float d = min(d2.x, d2.y) + (InkNoise2(pxPos / 30.0) - 0.5) * 3.0;
                    float3 paper = _InkPaperColor.rgb * (1 - 0.06 * (grain - 0.5));
                    if (d < _InkPaper.w) col = paper;
                    float border = 1 - smoothstep(2.0, 3.5, abs(d - _InkPaper.w - 1.5));
                    col = lerp(col, _InkLineColor.rgb, border);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
