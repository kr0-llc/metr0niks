// Hardlight/InkLit: InkPoc's ink-and-wash surface (copied, InkPoc stays untouched) tuned for the Hardlight boards,
// plus: the see-through stipple between the chase camera and the mech (HlInk.hlsl), optional vertex colour
// (set dressing meshes carry their colours per vertex) and a darker grime band at the foot of walls.
// Scene-wide knobs are InkPoc's InkLook globals; Hardlight's are set by Hardlight.Runtime.Feel.HlLook.
Shader "Hardlight/InkLit"
{
    Properties
    {
        _BaseColor ("Base colour", Color) = (0.8,0.78,0.72,1)
        _BaseMap ("Base map (optional)", 2D) = "white" {}
        [HDR] _EmissionColor ("Emission (HDR, blooms above 1)", Color) = (0,0,0,1)
        _NetColor ("Netsight fill (alpha 0 = none)", Color) = (0,0,0,0)
        _WashScale ("Wash scale (per metre)", Float) = 0.3
        _HatchDensity ("Hatch density multiplier", Float) = 1
        _UseVertexColor ("Multiply by vertex colour", Float) = 0
        _MapSaturation ("Base map saturation (baked ink textures)", Float) = 1
        _SeeThrough ("Fade out as a blocker between the camera and the mech (0 for actors)", Float) = 1
        _MapGamma ("Base map gamma (above 1 deepens the light areas of baked ink textures)", Float) = 1
        _Grime ("Grime band at the foot (m)", Float) = 0
        _GradeAmount ("Crew grade: gradient-map the baked texture (0 off)", Range(0,1)) = 0
        _GradeDark ("Grade dark", Color) = (0.28,0.19,0.2,1)
        _GradeMid ("Grade mid", Color) = (0.78,0.52,0.34,1)
        _GradeLight ("Grade light", Color) = (0.97,0.86,0.7,1)
        _GradeKeep ("Grade keeps saturated pink (0..1)", Range(0,1)) = 0.8
        _GradeKeepLo ("Grade keep: red-minus-green where it starts", Float) = 0.18
        _GradeKeepHi ("Grade keep: red-minus-green where it is full", Float) = 0.42
        _GradeGamma ("Grade: texture luma gamma (below 1 lifts)", Float) = 1
        _GradeGain ("Grade: texture luma gain", Float) = 1.15
        _GradeSplitAt ("Ink v2 two-tone: x,y blue-minus-red where the accent starts and is full; z on", Vector) = (0.04,0.14,0,0)
        _GradeBodyDark ("Ink v2 body dark", Color) = (0.62,0.36,0.46,1)
        _GradeBodyLight ("Ink v2 body light", Color) = (0.93,0.64,0.74,1)
        _GradeAccDark ("Ink v2 accent dark", Color) = (0.3,0.35,0.42,1)
        _GradeAccLight ("Ink v2 accent light", Color) = (0.6,0.66,0.74,1)
        _GradeTrimAt ("State family (K): x,y bake yellowness where hazard starts and is full, z family on, w bake brightness where bone starts", Vector) = (0.22,0.38,0,0.45)
        _GradeHazDark ("State family hazard dark", Color) = (0.42,0.31,0.06,1)
        _GradeHazLight ("State family hazard light", Color) = (1,0.76,0.1,1)
        _GradeBone ("State family bone stencil (rgb light; alpha how much of the bake's bright warm neutral takes it)", Color) = (0.91,0.86,0.77,0)
        _SkinTag ("Mech skin: the bake's hot pink (tags, lens) becomes this colour (alpha 0 = off, today's look)", Color) = (0,0,0,0)
        _SkinLight ("Mech skin: the bake's cyan (lamps) becomes this colour (alpha 0 = off)", Color) = (0,0,0,0)
        _SkinGlow ("Mech skin: x tag glow, y lamp glow (HDR gain), z,w pink saturation where it starts and is full", Vector) = (0,0,0.38,0.55)
        _SkinRim ("Mech skin: edge glow in the _SkinTag colour (0 = off)", Float) = 0
        _FacadeKind ("Facade kind (0 = the old cell; 1 noodle 2 clinic 3 transit 4 State annex 5 megacorp; DistrictView sets it)", Float) = 0
        _FacadeParams ("Facade: x ink fade metres, y sodium spill, z grime, w the band kind off the Foundry halls (kind 6 only)", Vector) = (140,0.8,1,0)
        _KitWin ("Kit glow: the night window schedule on the vertex alpha roll (0 = off, the glow always lit)", Float) = 0
        _EmissionFromVertex ("Glow hue from vertex colour: emission = vertex rgb x _EmissionColor (the gain), albedo = the vertex hue (0 = off)", Float) = 0
        _GroundAtlas ("Foundry ground atlas G (linear, channel-packed; DistrictView.Ground binds it)", 2D) = "grey" {}
        _GroundMap ("Foundry ground cell map (GroundPlan.Pack, point)", 2D) = "black" {}
        _GroundParams ("Ground: x mode (0 off, 1 street, 2 flagged cells, 3 water), y floor height, z,w line fade start and end (m)", Vector) = (0,1,55,100)
        _GroundTile ("Ground: x,y map cells, z overlays on, w tone and paint fade beyond the line fade (m)", Vector) = (1,1,1,30)
        _GroundStreet ("Ground: the Foundry street colour", Color) = (0.357,0.337,0.318,1)
        _GroundPaint ("Ground: bone paint", Color) = (0.886,0.847,0.737,1)
        _GroundHazard ("Ground: hazard paint", Color) = (0.839,0.655,0.361,1)
        _GroundGov ("Ground: GovRed (hazard on State ground)", Color) = (0.878,0.157,0.235,1)
        _GroundInk ("Ground: joint ink", Color) = (0.078,0.078,0.145,1)
        _GroundWater ("Ground: deep water", Color) = (0.1,0.14,0.33,1)
        _GroundSteel ("Ground: rail steel", Color) = (0.62,0.64,0.68,1)
        _KitPalette ("Kit shade (InkKitShade, S5): palette remap amount (0 off)", Range(0,1)) = 0
        _KitGrime ("Kit shade: base grime amount (0 off)", Range(0,1)) = 0
        _KitStreaks ("Kit shade: rain streak amount (0 off)", Range(0,1)) = 0
        _KitPanels ("Kit shade: panel value step amount (0 off)", Range(0,1)) = 0
        _StateWindows ("Facade kinds 2 to 5 (clinic, transit, State annex, megacorp): lit windows are sodium, warm white or white, never pink or cyan (1 on, 0 the old accents)", Range(0,1)) = 1
        _KitWindows ("Kit shade: lit window slots amount, night only (0 off)", Range(0,1)) = 0
        _KitGround ("Kit shade: street-level breakup, plinth, dark panes, door slots, lit ground-floor windows (0 off)", Range(0,1)) = 0
        _KitWindowStyle ("Kit windows: 0 street and megablock walls, 1 the far ring (sparse, sodium and warm white)", Float) = 0
        _Flash ("Hit flash", Range(0,1)) = 0
        _FlashColor ("Hit flash colour", Color) = (1,0.31,0.6,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Assets/Hardlight/Ink/Shaders/InkNoise.hlsl"
        #include "HlInk.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half4 _EmissionColor;
            half4 _NetColor;
            float _WashScale;
            float _HatchDensity;
            float _UseVertexColor;
            float _MapSaturation;
            float _MapGamma;
            float _SeeThrough;
            float _Grime;
            half _Flash;
            half4 _GradeDark; half4 _GradeMid; half4 _GradeLight; float _GradeAmount; float _GradeKeep; float _GradeKeepLo; float _GradeKeepHi; float _GradeGamma; float _GradeGain;
            float4 _GradeTrimAt; half4 _GradeHazDark; half4 _GradeHazLight; half4 _GradeBone;
            float4 _GradeSplitAt; half4 _GradeBodyDark; half4 _GradeBodyLight; half4 _GradeAccDark; half4 _GradeAccLight;
            half4 _FlashColor;
            half4 _SkinTag; half4 _SkinLight; float4 _SkinGlow; float _SkinRim;
            float _FacadeKind; float4 _FacadeParams;
            float _KitWin;
            float _EmissionFromVertex;
            half _StateWindows;
            half _KitPalette; half _KitGrime; half _KitStreaks; half _KitPanels; half _KitWindows; half _KitWindowStyle; half _KitGround;
            float4 _GroundParams; float4 _GroundTile; half4 _GroundStreet; half4 _GroundPaint; half4 _GroundHazard; half4 _GroundGov; half4 _GroundInk; half4 _GroundWater; half4 _GroundSteel;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_GroundAtlas); SAMPLER(sampler_GroundAtlas);
        TEXTURE2D(_GroundMap);
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
            #include "HlFacade.hlsl"
            #include "HlGround.hlsl"

            float _InkWash;
            float _InkHatch;
            float _InkHatchScale;
            float4 _InkRamp;
            float4 _InkShadowTint;
            float4 _InkHatchColor;
            float _InkNetsight;
            float4 _HlWet;          // Undercity wet street (S3, HlNightPools): x on, y the floor the mech last stood on (only the hologram smear reads it; no light switches on the mech's height), z source count, w strength (the night blend)
            float4 _HlWetCam;       // xyz the camera position, w how much the camera faces the plaza (the hologram's lobe)
            float4 _HlWetK;         // shader pass 2026-12-02: w the cold sheen strength (0 off, the A/B). S3 close: x the hologram's red streak in puddles (default 1), y the thin rim on one puddle in four (default 0)
            float4 _HlLamp[8];      // the nearest lamp heads to the focus: xyz position, w the fade level 0..1 (a warm pool on the road under it and on the wall beside it)
            float4 _HlLampF[8];     // x the lamp's foot height (its road pool lights only the surface near it)
            float4 _HlKrewLamp;     // Krew takeover (GDD-D269, KrewTakeover.Lamp): x, z the terminal, z-slot the activation (s, -1 none or reduced effects), w the raid clock (s)
            // the road lamps' stutter as the takeover's front passes: 0.6 s window with two dark beats (1 lit, 0.15 dark); 0.12212 = FrontJitter x H(0,0,2), the CPU twin's seed 0
            float KrewLampK(float2 xz)
            {
                if (_HlKrewLamp.z < 0.0) return 1.0;
                float u = _HlKrewLamp.w - (_HlKrewLamp.z + min(distance(xz, _HlKrewLamp.xy) / 60.0, 6.4) + 0.12212);
                if (u < 0.0 || u >= 0.6) return 1.0;
                int beat = (int)floor(u / 0.15);
                return (beat == 0 || beat == 2) ? 0.15 : 1.0;   // two dark beats in the window
            }
            float4 _HlHolo;         // the hologram's light: xyz position, w range (UndercityLandmark.LightPos, LightRange)
            float4 _HlHoloCol;      // rgb its colour, a the strength (night level, 0 off)
            float4 _HlWetPos[32];   // a lit source: xyz its foot on the street, w its lobe length (m)
            float4 _HlWetCol[32];   // rgb its colour, a the lobe's half width (m)
            float4 _HlStreetNightTint;   // dev knob: rgb tint of the Undercity street at full night, w 1 to use it (0: the built-in)
            float _HlRimCyan;       // shader pass 2026-12-02: 1 = crew mechs (_SkinRim on) get a thin cyan outer rim as night comes in (LookProfile.RimCyan)
            float _HlNightBlend;    // 0..1 global night blend (S3 sets it; unset is 0)
            float _HlNoWin;         // Foundry 2 (DistrictView.Init): 1 = the old day window cells are off on plain walls
            float _HlSmogFog;       // `look smog` (Foundry only, HlLook): extra built-in fog share on the flat look; 0 = today
            float4 _HlNeon;         // Day to night (HlLook, HlDayNight): x the window schedule 0..1 (0 = the old day window cells only, today's day look exactly), y facade saturation, z haze
            float4 _HlCel;          // cel look (HlLook.CelGlobal, `look cel`): x on, y light band threshold, zw the bake's two grade steps; actors only (rendering layer bits 8 and 9, HlLook.ActorLayer and EnemyLayer)
            float _HlWinSeed;       // the raid's window seed, 24 bits (HlNeonMath.WinSeedOf Raid.Seed and level, the same on both co-op machines)

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; float2 uv : TEXCOORD3; float4 color : COLOR; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.color = i.color;
                return o;
            }

            float HatchLines(float u, float width)
            {
                float w = fwidth(u);
                float d = abs(frac(u) - 0.5) * 2;
                float stroke = 1 - smoothstep(width, width + w * 1.5, d);
                return stroke * saturate(1.3 - w * 5.0);
            }

            // ---- neon windows: the twin of HlNeonMath.WindowGlow (the constants are pinned by a source-scan test). A floor is cut into
            // blocks of 11 cells; each lights one run of 2 to 4 near its middle, paired blocks add to 6 lit cells. Hash only: no _Time, so
            // both co-op machines draw the same windows.
            uint HlPcg(uint v) { uint s = v * 747796405u + 2891336453u; uint w = ((s >> ((s >> 28u) + 4u)) ^ s) * 277803737u; return (w >> 22u) ^ w; }
            uint HlHash3(uint seed, int a, int b) { return HlPcg(HlPcg(HlPcg(seed) ^ (uint)a) ^ (uint)b); }
            int HlFloorDiv(int x, int d) { return x >= 0 ? x / d : -((-x + d - 1) / d); }
            // S1: the day cells' accent colours: pink and cyan everywhere, warm white and amber in the Undercity (Undercity materials: _KitGround is set only on them)
            float3 HlDayPink() { return _KitGround > 0.001 ? float3(1.0, 0.95, 0.85) : float3(1.0, 0.31, 0.6); }
            float3 HlDayCyan() { return _KitGround > 0.001 ? float3(1.0, 0.62, 0.25) : float3(0.27, 0.88, 1.0); }
            float3 HlWindow(uint seed, int row, int cell, float dist, float wt, bool plain)
            {
                plain = plain || _KitGround > 0.001;   // S1: on an Undercity material (DistrictView and the kit set _KitGround only there) an accent run is warm white: violet and cyan are the Krew's, not a window's. Every other district keeps its accents exactly.

                int sh = (int)(HlHash3(seed ^ 0x68E31DA4u, row, 0) % 11u);
                int x = cell + sh;
                int blk = HlFloorDiv(x, 11);
                int pos = x - blk * 11;
                int pair = HlFloorDiv(blk, 2);
                uint hp = HlHash3(seed ^ 0xA511E9B3u, row, pair);
                int l0 = 2 + (int)(hp % 3u);
                int len = (blk - pair * 2) == 0 ? l0 : 6 - l0;
                uint h = HlHash3(seed, row, blk);
                int st = (11 - len) / 2 + (int)((h >> 4u) % 5u) - 2;
                if (pos < st || pos >= st + len) return 0;
                float3 tungsten = float3(1.0000, 0.6308, 0.2542), sodium = float3(1.0000, 0.4508, 0.0630);
                float3 violet = float3(0.5776, 0.0742, 1.0000), cyan = float3(0.0395, 0.7529, 1.0000);
                bool acc = (h >> 12u) % 12u == 0u && pos - st < 2;   // an accent run colours its first 2 rooms only
                float3 col = acc ? (plain ? float3(1.0, 0.95, 0.85) : (((h >> 20u) & 1u) == 0u ? violet : cyan)) : (((h >> 16u) & 3u) == 0u ? sodium : tungsten);
                uint hr = HlPcg(h ^ ((uint)pos * 0x9E3779B9u));
                // far rooms thin out by count, each keeps its full emission (above the grade knee), none past 160 m
                if ((float)((hr >> 8u) & 255u) / 256.0 >= saturate((160.0 - dist) / 80.0)) return 0;
                // day to night: rooms light one by one (HlDayNight.RoomOn: room hash bits 16 to 23 spread the switch-on over the window schedule wt)
                float rs = (float)((hr >> 16u) & 255u) / 255.0;
                return col * (1.6 + 0.6 * (float)(hr & 255u) / 255.0) * smoothstep(rs * 0.75, rs * 0.75 + 0.25, wt);
            }

            // the puddle mask (HlWeather.PuddleValue's twin, uclook fix2): two low-frequency noises (33 m and 14 m) averaged, so puddles are few and large, plus a bias toward a street's
            // edge from HlNightPools' kerb map (R8, 1 m a texel: 1 at a kerb or wall foot, 0 six metres in; off above 3 m, so a podium or a roof has none). 0 to 1, soft edge.
            TEXTURE2D(_HlKerbTex); SAMPLER(sampler_HlKerbTex); float4 _HlKerbRect;   // xy 1/size, z the bias, w 1 when a map is set
            float HlPuddleMask(float2 p, float y)
            {
                float c = 0.5 + 0.25 * sin(p.x * 0.19 + 1.3 * sin(p.y * 0.13)) + 0.25 * sin(p.y * 0.21 + 1.1 * sin(p.x * 0.17));
                float m = 0.5 + 0.25 * sin(p.x * 0.43 + 1.5 * sin(p.y * 0.31)) + 0.25 * sin(p.y * 0.47 + 1.2 * sin(p.x * 0.37));
                float k = _HlKerbRect.w > 0.5 ? SAMPLE_TEXTURE2D_LOD(_HlKerbTex, sampler_HlKerbTex, p * _HlKerbRect.xy, 0).r * (1.0 - smoothstep(1.6, 3.0, y)) : 0.0;
                return smoothstep(0.78, 0.83, 0.5 * c + 0.5 * m + _HlKerbRect.z * k);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 ws = i.positionWS;
                float2 gwx = ddx(ws.xz), gwy = ddy(ws.xz);   // the Foundry floor's gradients, taken before any branch (HlGround.hlsl)
                float3 n = normalize(i.normalWS);
                // kit windows (S5): lit panes are computed before the see-through fade and are never stippled by it (the fade is a hole in a wall, not in a light)
                float3 kitWin = 0;
                if (_UseVertexColor > 0.5 && _KitWindows > 0.001)
                    kitWin = InkKitWindows(ws, n, i.uv, i.color.a, max(_HlNightBlend, _HlNeon.x), _KitWindows, _KitWindowStyle, distance(ws, _WorldSpaceCameraPos), _KitGround);
                // the street surface is never stippled (S3 finding: the cone ate the street between the lens and the mech): upward faces at street height keep drawing
                bool streetFace = n.y > 0.9 && ws.y < 1.6;
                // District 1 item 3 (`look ucwindim`, _HlKitNearDim 1; off by default, kr0 decides): a lit pane dims inside 30 m of the lens, and one above
                // the mech's chest no longer keeps its wall from the see-through cone (it reverses S5's "never stipple a lit pane" there only)
                bool paneKeeps = dot(kitWin, float3(1, 1, 1)) >= 0.02;
                if (_HlKitNearDim > 0.5)
                {
                    kitWin *= lerp(0.35, 1.0, smoothstep(12.0, 30.0, distance(ws, _WorldSpaceCameraPos)));
                    if (ws.y > _HlFocus.y) paneKeeps = false;
                }
                if (_SeeThrough > 0.5 && !streetFace && !paneKeeps) HlClipColour(ws, i.positionCS.xy);
                // cel look: mechs, bosses and enemies (HlLook.ActorLayer bit 8, EnemyLayer bit 9) get flat two-band shading; the world keeps the ink v2 wash
                // _HlCel.x 2 (Settings CEL ALL): the world takes the two flat bands too
                bool cel = _HlCel.x > 0.5 && (_HlCel.x > 1.5 || (asuint(unity_RenderingLayer.x) & 0x300u) != 0u);
                // flat look (Settings FLAT): every surface keeps its own colour, lit in flat steps with a coloured shadow; no wash, grime, dry brush or hatch
                bool flatLook = _HlFlat.x > 0.5;

                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                if (!flatLook || _HlFlat.w > 0.001)
                {
                    float3 texRaw = tex;
                    tex = lerp(dot(tex, float3(0.299, 0.587, 0.114)).xxx, tex, _MapSaturation);
                    tex = pow(max(tex, 0.0001), _MapGamma);
                    if (flatLook) tex = lerp(texRaw, tex, _HlFlat.w);   // flat: the model's own colours
                }
                // mech skin (TripoRig MechSkins, 2026-11-07): the bake's most saturated pink (graffiti tags, the lens) and cyan (lamps)
                // are read before the grade, then repainted after it as neon in the pilot's colours, with a glow. Alpha 0 = off.
                float tagM = 0, lampM = 0;
                float famMetal = 0;   // State family gunmetal share (K): the lit floor below keeps it grey under shadow and hatch
                if (_SkinTag.a + _SkinLight.a > 0.001)
                {
                    tagM = smoothstep(_SkinGlow.z, _SkinGlow.w, tex.r - tex.g) * _SkinTag.a;
                    lampM = smoothstep(_SkinGlow.z * 0.8, _SkinGlow.w * 0.8, min(tex.g, tex.b) - tex.r) * _SkinLight.a;
                }
                if (_GradeAmount > 0.001 && (!flatLook || _HlFlat.w > 0.001 || _GradeSplitAt.w > 0.5))
                {
                    // the boards' mechs are warm tan and rust with pink lights: map the baked magenta-and-blue ink onto a tan ramp, keep the strongly pink bits
                    float gl = saturate(pow(max(dot(tex, float3(0.299, 0.587, 0.114)), 0.0001), _GradeGamma) * _GradeGain);
                    float3 gm;
                    if (_HlInkV2 > 0.5)
                    {
                        // v2 (finding 3): posterize the bake to three soft steps, so the ramp, not the bake, does the shading
                        float gq = saturate((floor(gl * 3.0) + smoothstep(0.8, 1.0, frac(gl * 3.0))) * 0.5);
                        if (cel) gq = lerp(_HlCel.z, _HlCel.w, smoothstep(0.44, 0.52, gl));   // cel: the bake keeps two flat steps, the light bands do the rest
                        gm = gq < 0.5 ? lerp(_GradeDark.rgb, _GradeMid.rgb, gq * 2) : lerp(_GradeMid.rgb, _GradeLight.rgb, (gq - 0.5) * 2);
                        // v2 (finding 4): two colour blocks, body and accent, split by the bake's blue-minus-red (TripoKit crew palettes)
                        if (_GradeSplitAt.z > 0.5)
                        {
                            // _GradeSplitAt.w on (State family, K): the bake's red panels take the body block and everything else the accent (gunmetal),
                            // so a grey or black plate is metal, not red; off, the crew's blue-minus-red split stays exactly as it was
                            float acc = _GradeSplitAt.w > 0.5 ? 1.0 - smoothstep(_GradeSplitAt.x, _GradeSplitAt.y, tex.r - max(tex.g, tex.b)) : smoothstep(_GradeSplitAt.x, _GradeSplitAt.y, tex.b - tex.r);   // family: xy are the role's redness (StatePalette.RedMask)
                            gm = lerp(lerp(_GradeBodyDark.rgb, _GradeBodyLight.rgb, gq), lerp(_GradeAccDark.rgb, _GradeAccLight.rgb, gq), acc);
                            // third block (K, about 12 ALU): the bake's yellow becomes matte hazard, its bright warm neutral becomes the bone stencil
                            float trimY = 0, trimB = 0;
                            if (_GradeTrimAt.z > 0.5)
                            {
                                float yel = smoothstep(_GradeTrimAt.x, _GradeTrimAt.y, min(tex.r, tex.g) - tex.b);
                                float lum = dot(tex, float3(0.299, 0.587, 0.114));
                                float bone = smoothstep(_GradeTrimAt.w, _GradeTrimAt.w + 0.12, lum) * smoothstep(-0.02, 0.03, tex.r - tex.b) * (1.0 - yel) * acc * _GradeBone.a;
                                gm = lerp(gm, lerp(_GradeHazDark.rgb, _GradeHazLight.rgb, gq), yel);
                                gm = lerp(gm, _GradeBone.rgb * (0.62 + 0.38 * gq), bone);
                                trimY = yel; trimB = bone;
                            }
                            famMetal = acc * (1.0 - trimY) * (1.0 - trimB) * step(0.5, _GradeSplitAt.w);
                        }
                    }
                    else gm = gl < 0.5 ? lerp(_GradeDark.rgb, _GradeMid.rgb, gl * 2) : lerp(_GradeMid.rgb, _GradeLight.rgb, (gl - 0.5) * 2);
                    float keep = smoothstep(_GradeKeepLo, _GradeKeepHi, tex.r - tex.g) * _GradeKeep;
                    tex = lerp(tex, lerp(gm, tex, keep), _GradeAmount * (flatLook ? _HlFlat.w : 1.0));   // flat: the grade only as far as `look flatgrade` keeps it
                }
                tex = lerp(tex, _SkinTag.rgb, tagM);
                tex = lerp(tex, _SkinLight.rgb, lampM);
                // one glow material, many hues (Foundry kit budget ruling 2026-11-21: furnace amber, lit windows, pink and cyan shop neon):
                // _EmissionFromVertex 1 reads the glow from the vertex rgb, the HDR emission divided by the material's gain (_EmissionColor,
                // a grey); the albedo takes the vertex hue at full brightness (rgb over its largest channel). Off: the vertex colour as before.
                float3 vtx = i.color.rgb;
                if (_EmissionFromVertex > 0.5) vtx = vtx / max(max(vtx.r, vtx.g), max(vtx.b, 1.0 / 255.0));
                float3 albedo = _BaseColor.rgb * tex * lerp(float3(1, 1, 1), vtx, _UseVertexColor);
                // Foundry kit glow (tech-artist review 2026-11-20 item 4c; HlLook.KitWindowOn is the C# twin, pinned by HardlightKitLookTests):
                // the kit's glow material sets _KitWin 1. The vertex alpha is the pane's lit roll: 255 = always lit (furnace band, north lights),
                // a/254 otherwise (KitPlan.LitRoll / 100). A pane is lit while its roll is under the lit share, which rises from 0.16 (the day's
                // LitPct) to 0.60 with the window schedule _HlNeon.x; each pane switches over 0.01 of share, so the switch-on is smooth and
                // hash only (no clock): both co-op machines light the same panes. Lit glow brightens 1.0 to 1.2 at night (modest: the core stays amber under tonemap and bloom); an unlit pane is dark glass.
                float3 kitE = 1.0;
                if (_KitWin > 0.5)
                {
                    float kr = i.color.a >= 0.998 ? -1.0 : i.color.a * (255.0 / 254.0);
                    // fix round W and the look pass: an upward or sloped glow face is the sawtooth north light (KitMeshes.Cap; from above it outshone
                    // the street, then read as one yellow sheet at night): a fifth of the glow, a darker lit albedo; amber vs shop neon by the vertex hue
                    float kAmber = step(i.color.b * 6.0, i.color.r);
                    float kUp = step(0.1, n.y) * kAmber;
                    float kShare = lerp(0.16, 0.60, saturate(_HlNeon.x));
                    float kOn = saturate((kShare - kr) / 0.01);
                    float3 kWarm = lerp(float3(1, 1, 1), float3(1.0, 0.8, 0.6), step(0.7, frac(kr * 7.31)) * step(0.0, kr));   // some rooms a warmer lamp
                    albedo = lerp(float3(0.07, 0.075, 0.1), albedo * kWarm * lerp(1.0, 0.3, kUp), kOn);
                    // by day a lit window glows at 0.3 and the furnace band at 0.5 (fix round W: the day pass read as lit windows), shop neon whole
                    float kDay = kr >= 0.0 ? 0.3 : lerp(1.0, 0.5, kAmber);
                    kitE = kWarm * (kOn * lerp(kDay, 1.2, saturate(_HlNeon.x)) * lerp(1.0, 0.2, kUp));
                }
                // Undercity kit shading (S5, InkNoise.hlsl): each feature off at 0, so every other material is unchanged; _HlNightBlend is 0 when unset
                float distC = distance(ws, _WorldSpaceCameraPos);
                float3 kitEm = kitWin;
                if (_UseVertexColor > 0.5 && (_KitPalette + _KitGrime + _KitStreaks + _KitPanels + _KitGround) > 0.001)
                    InkKitShade(albedo, ws, n, float4(_KitPalette, _KitGrime, _KitStreaks, _KitPanels), distC, i.color.a, i.uv, _KitGround);
                // Undercity voxel walls (DistrictView sets _KitGround on its materials): the same plinth and pane grid as the kit buildings, on world bays (axis aligned)
                if (_UseVertexColor < 0.5 && _KitGround > 0.5 && abs(n.y) < 0.5) InkWallGrid(albedo, ws, n, distC);
                // Undercity street at night (S5): S3's night grade leans the asphalt green, so the street's albedo takes a cool tint as the night comes in (global
                // _HlStreetNightTint rgb, w > 0.5 overrides the built-in value: a dev knob); day is untouched
                if (_UseVertexColor < 0.5 && _KitGround > 0.5 && n.y > 0.9 && ws.y < 1.6)
                {
                    float3 stTint = _HlStreetNightTint.w > 0.5 ? _HlStreetNightTint.rgb : float3(1.0, 0.9, 1.15);
                    albedo *= lerp(float3(1, 1, 1), stTint, saturate(max(_HlNightBlend, _HlNeon.x)));
                }
                if (!flatLook && distC < 95.0 && ((!cel && _InkWash > 0.001) || (_Grime > 0 && abs(n.y) < 0.5)))
                {
                    float w = InkFbm3(ws * _WashScale);
                    float rim = smoothstep(0.28, 0.48, w) * (1 - smoothstep(0.48, 0.56, w));
                    float gran = InkNoise3(ws * 9.0);
                    float washMul = (0.84 + 0.32 * w) * (1 - 0.16 * rim) * (0.96 + 0.08 * gran);
                    if (!cel) albedo *= lerp(1, washMul, _InkWash);   // cel: flat colour blocks, no wash mottling
                    // grime: the foot of a wall is darker and dirtier (the boards' streets), fading out over _Grime metres
                    if (_Grime > 0 && abs(n.y) < 0.5) albedo *= lerp(0.62 + 0.12 * gran, 1.0, saturate((ws.y - 1.0) / _Grime + (w - 0.5) * 0.6));
                }

                // facade ink detail (look 7): floor lines, panel seams, pilasters, window panes with mullions, sills, vents and AC boxes,
                // grime streaks running down from sills and units; plain walls only (set dressing carries its own vertex colours)
                float3 winGlow = 0;
                float3 ink = float3(0.08, 0.07, 0.15);
                if (_UseVertexColor < 0.5 && abs(n.y) < 0.5 && _EmissionColor.r + _EmissionColor.g + _EmissionColor.b < 0.02)
                {
                    float u = abs(n.x) > abs(n.z) ? ws.z : ws.x;
                    float fv = ws.y / 3.6;
                    float fu = u / 4.2;
                    float2 cellId = floor(float2(fu, fv));
                    float cr = InkNoise2(cellId * 1.91 + 3.0);
                    float cr2 = InkHash12(cellId * 2.37 + 11.0);
                    float2 f = frac(float2(fu, fv));
                    float fw = fwidth(fu) + fwidth(fv);
                    float fade = _HlInkV2 > 0.5 ? saturate(1.3 - distC / 80.0) : saturate(1.6 - distC / 110.0);   // v2: facade ink fades earlier (finding 8)
                    // kind 6 (the Foundry hall) only on a hall: a long face draws the furnace strip, a short face kind 6 without it, any other
                    // face sharing the band's Slate material (the flank shed, the scale house) its band's own kind (_FacadeParams.w)
                    float fkind = _FacadeKind, hallStrip = 1.0;
                    if (fkind > 5.5) { int hf = HlHallFace(ws, n); hallStrip = hf == 2 ? 1.0 : 0.0; if (hf == 0) fkind = _FacadeParams.w; }
                    // `look kitwalls warm`: a hall's far face takes the kit's warm mass and trim, so it does not pop to Slate at the kit ring
                    if (fkind > 5.5 && _HlHallWarm.a > 0.5) albedo = HlHallWarm(albedo, _BaseColor.rgb, ws.y);
                    if (fkind > 0.5)
                    {
                        // buildings pass (LookProfile.Facade): the kind's own rhythm, glass and grime (HlFacade.hlsl); the ink reaches further out
                        fade = saturate(1.3 - distC / max(_FacadeParams.x, 1.0));
                        HlFacadeOut fo = HlFacade((int)(fkind + 0.5), u, ws.y, f, fw, cellId, cr, cr2, _FacadeParams.z);
                        fo.glow *= hallStrip;
                        // grime by day too (release playtest 2026-11-18, finding 8: "day is flat pastel and clean"): big soot and water stains,
                        // long rain streaks, a slightly darker and less pastel wall; not faded, so far towers get the value range too
                        albedo = HlDayGrime(albedo, u, ws.y, fkind, _FacadeParams.z);
                        // kind 6 (Foundry hall, the kit's far match): its bands and base shade are big shapes, never faded, so the kit ring swap at 160 m matches
                        float kfade = fkind > 5.5 ? 1.0 : fade;
                        albedo *= lerp(float3(1, 1, 1), fo.tint * fo.shade, kfade);
                        // the furnace strip: the kit glow's warm (WinWarm 1.5, as DistrictView.Kit's glow material) with its night gain, lit day and night
                        albedo = lerp(albedo, float3(1.0, 0.62, 0.25), fo.glow);
                        winGlow += fo.glow * step(0.5, _SeeThrough) * float3(1.0, 0.62, 0.25) * (1.5 * lerp(1.0, 1.8, saturate(_HlNeon.x)));
                        float3 glassCol = lerp(albedo * fo.glass, fo.glass * 0.55, 0.45);
                        albedo = lerp(albedo, glassCol, fo.win * fade * 0.85);
                        float k7f = frac(cr * 7.3);
                        bool stateWin = _StateWindows > 0.5 && fkind > 1.5 && fkind < 5.5;   // clinic, transit, State annex, megacorp: warm and white lights only
                        // day cells on walls only (_SeeThrough 1), as the night rooms below: HlOutskirts' slabs (_SeeThrough 0) carry their own
                        // scheduled window ribbons, so their facade no longer lights pink and cyan cells by day and none at night (look pass 2026-11-21)
                        winGlow += fo.win * fade * step(0.5, _SeeThrough) * step(0.84, k7f) * (stateWin ? (k7f > 0.91 ? float3(1.0, 0.95, 0.85) : float3(1.0, 0.78, 0.5)) : (k7f > 0.95 ? HlDayPink() : (k7f > 0.91 ? HlDayCyan() : float3(1.0, 0.78, 0.5)))) * (1.0 - smoothstep(0.0, 0.5, _HlNeon.x));
                        if (_HlNeon.x > 0.001)
                            winGlow += fo.win * step(0.5, _SeeThrough) * HlWindow((uint)_HlWinSeed, (int)cellId.y, (int)cellId.x, distC, _HlNeon.x, stateWin);
                        albedo = lerp(albedo, ink, saturate(fo.lines * fade));
                    }
                    else
                    {
                    float above = smoothstep(2.6, 3.6, ws.y);
                    float floorLine = 1 - smoothstep(0.02, 0.02 + fw * 1.5, f.y);
                    float pilaster = (1 - smoothstep(0.015, 0.015 + fw * 1.5, abs(f.x - 0.5 * step(0.5, cr)) )) * step(0.35, cr);
                    float2 win = abs(f - float2(0.5, 0.58));
                    float inWin = (1 - smoothstep(0.26, 0.26 + fw * 1.5, win.x)) * (1 - smoothstep(0.2, 0.2 + fw * 1.5, win.y)) * step(0.28, cr) * (1.0 - _HlNoWin);
                    float frame = inWin * smoothstep(0.2, 0.26, max(win.x * 0.9, win.y * 1.2));
                    float mull = inWin * (1 - smoothstep(0.012, 0.012 + fw * 1.5, abs(f.x - 0.5))) * 0.7 + inWin * (1 - smoothstep(0.012, 0.012 + fw * 1.5, abs(f.y - 0.58))) * 0.5;
                    float sill = (1 - smoothstep(0.012, 0.012 + fw * 1.5, abs(f.y - 0.36))) * step(win.x, 0.3) * step(0.28, cr);
                    // brick-ish panel seams on the plain bays: courses every 0.6 m with staggered joints
                    float2 bp = float2(u / 1.1, ws.y / 0.55);
                    bp.x += 0.5 * fmod(floor(bp.y), 2.0);
                    float2 bf = abs(frac(bp) - 0.5) * 2;
                    float bw = fwidth(bp.x) + fwidth(bp.y);
                    float brick = (1 - smoothstep(0.0, 0.05 + bw * 1.5, min(1 - bf.x, 1 - bf.y))) * step(cr2, 0.55) * (1 - inWin) * saturate(1.4 - bw * 3.0);
                    // vents: slatted rectangle on some blank cells; AC box under some windows
                    float2 vp = f - float2(0.5, 0.22);
                    float inVent = step(abs(vp.x), 0.16) * step(abs(vp.y), 0.1) * step(0.78, cr2) * (1 - inWin);
                    float slats = inVent * step(0.5, frac(f.y * 22.0));
                    float inAc = step(abs(f.x - 0.5), 0.2) * step(abs(f.y - 0.22), 0.09) * step(0.9, frac(cr * 5.3)) * step(0.28, cr);
                    // grime streaks: tall thin noise below sills and units, stretched down the wall
                    float streakN = InkNoise2(float2(u * 3.1, ws.y * 0.35) + cellId.x * 1.7);
                    float below = smoothstep(0.38, 0.0, f.y) * step(0.28, cr);
                    float streak = smoothstep(0.55, 0.85, streakN) * (below + 0.25 * step(0.9, cr2));
                    albedo = lerp(albedo, albedo * float3(0.42, 0.45, 0.66), inWin * above * fade * 0.8);
                    albedo *= 1 - 0.34 * streak * above * fade;
                    albedo = lerp(albedo, albedo * float3(0.72, 0.74, 0.86), saturate(inVent + inAc) * above * fade);
                    float k7 = frac(cr * 7.3);
                    // the old day cells fade out as the lit rooms come in (HlDayNight.DayCells); both are the same pixel, so no switch pops
                    winGlow = inWin * above * fade * step(0.84, k7) * (k7 > 0.95 ? HlDayPink() : (k7 > 0.91 ? HlDayCyan() : float3(1.0, 0.78, 0.5))) * (1.0 - smoothstep(0.0, 0.5, _HlNeon.x));
                    if (_HlNeon.x > 0.001)
                        // runs that bloom, own fade to 160 m; walls only (_SeeThrough 1): an actor (mech, enemy, _SeeThrough 0) never gets lit rooms
                        winGlow += inWin * above * step(0.5, _SeeThrough) * HlWindow((uint)_HlWinSeed, (int)cellId.y, (int)cellId.x, distC, _HlNeon.x, false);
                    float lines = floorLine * 0.75 + pilaster * 0.45 + frame * 0.65 + mull * 0.5 + sill * 0.55 + brick * 0.22 + slats * 0.55 + inAc * 0.3;
                    albedo = lerp(albedo, ink, saturate(lines * above * fade));
                    }
                }

                // ground ink (look 7): slab seams, voronoi cracks and manholes on the street plane
                if (!flatLook && distC < 120.0 && _UseVertexColor < 0.5 && n.y > 0.7 && ws.y < 0.7)
                {
                    float2 g = ws.xz;
                    float gfade = saturate(1.5 - distC / 80.0);
                    float2 sl = g / 7.0; float2 fs = 1 - abs(frac(sl) - 0.5) * 2;
                    float gw = fwidth(sl.x) + fwidth(sl.y);
                    float seam = (1 - smoothstep(0.0, 0.01 + gw * 1.5, min(fs.x, fs.y))) * 0.5;
                    float crack = 0.0;
                    if (distC < 75.0)
                    {
                        float2 vc = g / 4.2; float2 vi = floor(vc); float2 vf = frac(vc);
                        float d1 = 8, d2 = 8;
                        for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
                        {
                            float2 o = float2(ox, oy);
                            float2 pt = o + float2(InkHash12(vi + o), InkHash12(vi + o + 17.0));
                            float dd = distance(vf, pt);
                            if (dd < d1) { d2 = d1; d1 = dd; } else if (dd < d2) d2 = dd;
                        }
                        crack = (1 - smoothstep(0.0, 0.035 + fwidth(vc.x) * 2.0, d2 - d1)) * smoothstep(0.58, 0.72, InkNoise2(g * 0.23 + 5.0)) * saturate(1.4 - fwidth(vc.x) * 6.0);
                    }
                    float2 mc = floor(g / 15.0); float mh = InkHash12(mc + 3.0);
                    float2 mp = (mc + 0.2 + 0.6 * float2(mh, InkHash12(mc + 8.0))) * 15.0;
                    float md = distance(g, mp);
                    float mfw = fwidth(md);
                    float manhole = step(0.62, mh) * (((1 - smoothstep(0.05, 0.05 + mfw * 1.5, abs(md - 0.78))) + (1 - smoothstep(0.04, 0.04 + mfw * 1.5, abs(md - 0.55))) * 0.7)
                        + step(md, 0.55) * 0.25 * step(0.5, frac((g.x + g.y) * 4.0)));
                    albedo = lerp(albedo, albedo * float3(0.78, 0.8, 0.92), step(md, 0.78) * step(0.62, mh) * gfade);
                    albedo = lerp(albedo, ink, saturate((seam + crack * 0.9 + manhole * 0.8) * gfade));
                }

                // the Foundry industrial floor (slice F1, HlGround.hlsl): slabs, joints, trenches, rails, paint and stains from atlas G per 8 m cell
                if (_GroundParams.x > 0.5 && _UseVertexColor < 0.5 && n.y > 0.7 && abs(ws.y - _GroundParams.y) < 0.2)
                    albedo = HlGround(albedo, ws, distC, gwx, gwy);
                else if (_GroundParams.x > 0.5 && _GroundParams.x < 1.5 && _UseVertexColor < 0.5 && ws.y < _GroundParams.y - 0.05)
                    albedo = HlGroundPit(albedo, ws.y, n.y, distC);   // slice F2: a real trench cut's walls and bottom read as F1b's pit

                // dry-brush wash: long soft streaks on every surface, so flat blocks read hand-painted
                if (!cel && !flatLook && _InkWash > 0.001 && distC < 90.0)
                {
                    float3 sp = abs(n.y) > 0.7 ? float3(ws.x * 0.5, ws.z * 0.5, 0.3) : float3((ws.x + ws.z) * 0.45, ws.y * 0.09, 0.7);
                    float dry = InkNoise3(sp * float3(1.0, 1.0, 1.0)) * 0.6 + InkNoise3(sp * float3(3.1, 3.1, 1.0) + 7.0) * 0.4;
                    albedo *= 1 + (dry - 0.5) * 0.28 * _InkWash;
                }

                Light L = GetMainLight(TransformWorldToShadowCoord(ws));
                float ndl = saturate(dot(n, L.direction));
                float lit = ndl * L.shadowAttenuation;
                float3 litCol = albedo * lerp(float3(1, 1, 1), L.color, 0.35);
                float3 c;
                if (flatLook && _HlSoftCel > 0.5)
                {
                    // SOFT CEL (Settings Display, default): a Flat Kit style single-band cel. The world is soft (wide edge, half flat); mechs and enemies
                    // (layer bits 0x300) are Graphic: a hard band, a violet shade, a sharp cyan view rim and a world-height gradient to violet at the street.
                    bool scActor = (asuint(unity_RenderingLayer.x) & 0x300u) != 0u;
                    float3 scViolet = float3(0.09, 0.06, 0.18);
                    float3 scV = normalize(_WorldSpaceCameraPos - ws);
                    float scAd = saturate(dot(n, L.direction) * 0.5 + 0.5 - 0.5);
                    bool scCrisp = _HlSoftCel > 1.5;   // Flat Kit style A (Clean ink): a tight band edge and a sharp received shadow
                    float scEdge = scActor ? 0.0 : (scCrisp ? 0.08 : 0.25), scFlat = scActor ? 1.0 : 0.4;
                    float scAdT = smoothstep(0.0, max(scEdge, 1e-4), scAd);
                    float scBand = lerp(scAd, scAdT, scFlat);
                    float3 scLit = albedo * lerp(float3(1, 1, 1), L.color, 0.35);
                    float3 scDim = scActor ? lerp(albedo * 0.55, scViolet, 0.35) + albedo * SampleSH(n) * 0.5 : albedo * float3(0.62, 0.58, 0.72);
                    c = lerp(scDim, scLit, scBand);
                    float3 scShadow = scActor ? lerp(albedo * 0.45, scViolet, 0.4) + albedo * SampleSH(n) * 0.4 : lerp(c, lerp(c, scViolet, 0.5) * 0.6, 0.6);
                    c = lerp(scShadow, c, scActor ? saturate((L.shadowAttenuation - 0.5) * 10.0 + 0.5) : (scCrisp ? saturate((L.shadowAttenuation - 0.5) * 6.0 + 0.5) : L.shadowAttenuation));   // actors: a sharp cast shadow edge, no half-dark faces
                    if (scActor)
                    {
                        c = lerp(c, scViolet, 0.35 * (1.0 - smoothstep(0.0, 1.0, saturate((ws.y - 4.0) / 30.0 + 0.5))));   // world-height gradient: violet at street level
                    }
                }
                else if (flatLook)
                {
                    float flatN = max(_HlFlat.y, 1.0);
                    float flatAA = max(fwidth(lit * flatN) * 0.75, 0.004);
                    // flat steps: _HlFlat.y bands between the coloured shadow and the lit colour, each edge crisp and anti-aliased
                    float fx = lit * flatN;
                    float fq = saturate((floor(fx) + smoothstep(0.5 - flatAA, 0.5 + flatAA, frac(fx))) / flatN);
                    // the world (not mechs or enemies) steps harder: a deeper shadow block and a lit face lifted clean, so walls read as two or three paint colours
                    bool flatWorld = (asuint(unity_RenderingLayer.x) & 0x300u) == 0u;
                    float3 fs = albedo * _HlFlatShadow.rgb * (flatWorld ? 0.78 : 1.0);
                    float3 fl = flatWorld ? albedo * lerp(float3(1, 1, 1), L.color, 0.2) * 1.08 : litCol;
                    c = lerp(fs, fl, fq);
                }
                else
                {
                    float wob = (!cel && distC < 90.0) ? (InkNoise3(ws * 2.3) - 0.5) * _InkRamp.z : 0.0;
                    float band = lit > _InkRamp.x + wob ? 1.0 : (lit > _InkRamp.y + wob ? 0.5 : 0.0);
                    float litW = max(fwidth(lit) * 2.5, 0.02);   // outside the branch: derivatives stay well defined
                    float celAA = max(fwidth(lit) * 0.75, 0.004);

                    float3 shadowCol = albedo * _InkShadowTint.rgb;
                    c = lerp(shadowCol, litCol, band == 1.0 ? 1.0 : (band == 0.5 ? 0.62 : 0.0));
                    if (_HlInkV2 > 0.5)
                    {
                        // v2 (finding 3): two tones, base and shadow, with the wash pooling a little darker along the terminator
                        c = lerp(shadowCol, litCol, step(_InkRamp.x + wob, lit));
                        c *= 1.0 - 0.18 * (1.0 - smoothstep(0.0, litW, abs(lit - (_InkRamp.x + wob))));
                    }
                    if (cel) c = lerp(shadowCol, litCol, smoothstep(_HlCel.y - celAA, _HlCel.y + celAA, lit));   // cel: two flat bands, a crisp anti-aliased edge, no wobble

                    if (!cel && _InkHatch > 0.001 && distC < 42.0)
                    {
                        float3 an = abs(n);
                        float2 huv = an.y > an.x && an.y > an.z ? ws.xz : (an.x > an.z ? ws.zy : ws.xy);
                        huv += (float2(InkNoise3(ws * 1.7), InkNoise3(ws * 1.7 + 11.0)) - 0.5) * 0.08;
                        float hs = _InkHatchScale * _HatchDensity;
                        float h1 = HatchLines((huv.x + huv.y) * 0.7071 * hs, 0.16);
                        float h2 = HatchLines((huv.x - huv.y) * 0.7071 * hs * 1.1, 0.14);
                        float hatch = band < 0.5 ? h1 : (band < 0.99 ? h1 * 0.4 : 0.0);   // look 7: density follows value, a light single hatch in the mid-tone
                        hatch = max(hatch, (band < 0.5 && ndl < 0.06) ? h2 * 0.8 : 0.0);
                        if (_HlInkV2 > 0.5)
                        {
                            // v2 (finding 5): hatch only where things crowd (SSAO) and in cast shadow on surfaces near grazing to the
                            // light; shadow faces stay flat wash. No SSAO keyword means ao = 1, so no AO hatch.
                            // UNVERIFIED range: the thresholds assume occ (1 - indirect AO) runs about 0 to 0.4 at PC_Renderer's intensity 0.4.
                            // Measure once on kr0's PC (Rendering Debugger AO view, or a temporary return half4(occ.xxx * 2.5, 1)) and retune.
                            float occ = 1.0 - GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS)).indirectAmbientOcclusion;
                            float crowd = smoothstep(0.12, 0.28, occ);
                            float contact = (1.0 - L.shadowAttenuation) * smoothstep(0.0, 0.08, ndl) * (1.0 - smoothstep(0.15, 0.35, ndl));
                            hatch = max(h1 * max(crowd, contact * 0.6), h2 * 0.8 * smoothstep(0.24, 0.36, occ));
                        }
                        hatch *= saturate(1.6 - distC / 26.0);
                        c = lerp(c, _InkHatchColor.rgb, saturate(hatch * _InkHatch));
                    }
                }
                c = max(c, litCol * (0.5 * famMetal));   // State family (K): gunmetal never sinks below half its lit colour (StatePalette.MetalFloor). A night floor off the albedo was tried (review round): it did not lift the legs at 40 m, whose black is the line pass, so it is not kept   // State family (K): gunmetal never sinks below half its lit colour (StatePalette.MetalFloor)

                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = ws;
                    inputData.normalWS = n;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    #if defined(_LIGHT_LAYERS)
                        uint meshLayers = GetMeshRenderingLayer();   // neon spill lights carry only HlLook.SpillLayer: walls and dressing, never an enemy or a mech
                    #endif
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1));
                    #if defined(_LIGHT_LAYERS)
                        if (IsMatchingLightLayer(l.layerMask, meshLayers))
                    #endif
                        {
                            float a = l.distanceAttenuation * saturate(dot(n, l.direction) * 0.7 + 0.3);
                            float pool = smoothstep(0.04, 0.07, a) * 0.55 + smoothstep(0.25, 0.3, a) * 0.45;
                            float3 alb = albedo;
                        #if defined(_LIGHT_LAYERS)
                            // a neon spill light (layer exactly HlLook.SpillLayer): the pool takes the sign's hue, the wall keeps 0.3 of its chroma
                            // (HlNeonMath.PoolTerm), so pink on warm brick never reads government red
                            if (l.layerMask == 2u)
                            {
                                alb = lerp(dot(albedo, float3(0.2126, 0.7152, 0.0722)).xxx, albedo, 0.3);
                                // a pool that falls off: the outer band keeps its hard edge but fades with distance, a small inner core (HlNeonMath.SpillBand)
                                pool = smoothstep(0.04, 0.07, a) * (0.25 + 0.2 * saturate(a / 0.3)) + smoothstep(0.35, 0.4, a) * 0.2;
                            }
                        #endif
                            c += (alb * 0.7 + 0.08) * l.color * pool;
                        }
                    LIGHT_LOOP_END
                }
                #endif

                // wet street (S3 round 5): the street surface itself throws back the nearest lit sources, an additive dashed lobe from each source's foot
                // toward the camera, narrow, a puddle mask over it. Surface only (no geometry stands on the street), world only (never an actor), night only.
                if (distC < 135.0 && _HlWet.x > 0.5 && n.y > 0.9 && (asuint(unity_RenderingLayer.x) & 0x300u) == 0u)   // any up-facing world surface: never gated on the mech's height (a jump, a jet or a roof climb must not take the street's lights)
                {
                    float puddle = HlPuddleMask(ws.xz, ws.y);                                    // large, few, gathered at kerbs and wall feet (about 6% of mid-street, 20% at an edge)
                    float wetMask = 0.06 + 0.94 * puddle;                                        // smears live in the puddles only
                    // water reads DARKER than the road; its brightness is only what it reflects (the spill, the lamps, the hologram). The road outside is untouched.
                    // uclook fix1: on a podium, a deck or a roof (above the street's 2 m) the same patches read as leopard camouflage on a big flat slab: there they are a soft hint of wet (30%)
                    float puddleK = 1.0 - 0.7 * smoothstep(2.0, 6.0, ws.y);
                    c *= lerp(1.0, 0.84 - 0.10 * saturate(_HlWetK.w), puddle * _HlWet.w * puddleK);   // water is darker than the road (0.74 with the sheen on, so the sheen has something to lift)
                    if (_HlWetK.y > 0.001)
                    {
                        float2 toC = _HlWetCam.xz - ws.xz; toC = toC / max(length(toC), 0.5);
                        float pc2 = HlPuddleMask(ws.xz + toC * 0.35, ws.y);
                        float rimCell = frac(sin(dot(floor(ws.xz / 7.0), float2(12.9898, 78.233))) * 43758.5453);
                        c += float3(0.045, 0.075, 0.105) * (puddle * (1.0 - pc2) * step(0.75, rimCell) * smoothstep(0.2, 0.6, 0.5 + 0.5 * sin(dot(ws.xz, float2(0.9, 0.7)) * 1.3 + rimCell * 40.0)) * _HlWetK.y * _HlWet.w);
                    }
                    float3 wetAdd = float3(0, 0, 0);
                    [loop] for (int wi = 0; wi < 32; wi++)
                    {
                        if (wi >= (int)_HlWet.z) break;
                        float4 sp = _HlWetPos[wi]; float4 sc = _HlWetCol[wi];
                        if (abs(ws.y - sp.y) > 1.0) continue;   // a source lights the surface at its own foot height: a street lamp its street, a roof's source its roof, wherever the mech is
                        float2 wv = ws.xz - sp.xz;
                        float d2 = dot(wv, wv);
                        if (d2 > 1024.0) continue;              // past max lobe reach (28 m) and puddle glow radius
                        float2 dc = _HlWetCam.xz - sp.xz; float dl = length(dc);
                        if (dl < 3.0) continue;
                        dc /= dl;
                        float al = dot(wv, dc);
                        // a puddle highlight under the source, seen from any angle (from above it is all the player sees of the lobe)
                        if (d2 < 225.0) wetAdd += sc.rgb * (exp(-d2 / 18.0) * 0.38 + exp(-d2 / (2.0 + 6.0 * sc.a)) * puddle * 0.5);
                        float L = min(sp.w, dl - 2.0);
                        if (al < 0.0 || al > L) continue;
                        float rv = frac(sin(dot(sp.xz, float2(12.9898, 78.233))) * 43758.5453);   // a fixed pick per source: its own length and strength
                        float rs = frac(rv * 7.31);
                        float ratio = max(_HlWetCam.y - ws.y, 0.5) / max(dl, 1.0);           // camera height over the distance: steep (chase) is large, grazing (hero) is small
                        float Lcap = lerp(28.0, 12.0, smoothstep(0.15, 0.7, ratio));             // about 12 m from the play camera, long from a low lens
                        float Ls = min(L * (0.6 + 0.55 * rv), Lcap);
                        if (al > Ls) continue;
                        float t = al / Ls, ac = abs(dot(wv, float2(-dc.y, dc.x)));
                        float hw = sc.a * 2.2 * (1.0 + 0.5 * t);
                        float lobe = exp(-2.4 * (ac / hw) * (ac / hw));                         // soft sides, no edge
                        float head = lerp(0.5, 1.0, smoothstep(0.0, 0.22, t));                  // no hot blob at the foot
                        float rip = 0.72 + 0.28 * sin(al * 0.33 + rv * 25.0);                    // broken along its length
                        wetAdd += sc.rgb * (lobe * head * rip * pow(1.0 - t, 2.0) * 1.4 * (0.7 + 0.5 * rs));
                    }
                    // the hologram's red on streets that run toward the plaza: one faint long lobe from the camera's ground toward it
                    if (_HlWetCam.w > 0.01 && _HlHoloCol.a > 0.01 && abs(ws.y - _HlWet.y) < 1.5)   // the smear lies on the floor the mech last stood on (a jump keeps it)
                    {
                        float2 dh = _HlHolo.xz - _HlWetCam.xz; float dhl = max(length(dh), 1.0); dh /= dhl;
                        float2 hv = ws.xz - _HlWetCam.xz; float hal = dot(hv, dh);
                        if (hal > 2.0 && hal < 80.0)
                        {
                            float hac = abs(dot(hv, float2(-dh.y, dh.x))), hhw = 2.4 + 0.07 * hal;
                            float hf = smoothstep(2.0, 22.0, hal) * pow(saturate(1.0 - hal / 80.0), 1.6);   // fades in and out, no straight end
                            wetAdd += float3(_HlHoloCol.r, _HlHoloCol.g * 0.4, _HlHoloCol.b * 0.4) * (exp(-2.4 * (hac / hhw) * (hac / hhw)) * hf * 1.1 * 0.3 * _HlWetCam.w);   // main's round 9 smear, never a solid fill in a puddle
                            // inside a puddle only a narrow broken streak from the hologram toward the camera (about a third of one), never a fill
                            float sw = 0.55 + 0.02 * hal, sb = smoothstep(0.35, 0.6, 0.5 + 0.5 * sin(hal * 0.9 + 3.0 * sin(hac * 2.1)));
                            wetAdd += float3(_HlHoloCol.r, _HlHoloCol.g * 0.35, _HlHoloCol.b * 0.35) * (exp(-2.4 * (hac / sw) * (hac / sw)) * hf * sb * 0.3 * puddle * _HlWetCam.w * _HlWetK.x);
                        }
                    }
                    // lane marks and crossings (a brighter albedo than the asphalt) catch more of the light
                    wetAdd *= 1.0 + 1.4 * smoothstep(0.3, 0.55, dot(albedo, float3(0.2126, 0.7152, 0.0722)));
                    // every lamp head lays a round warm pool on the road under it
                    [unroll] for (int gi = 0; gi < 8; gi++)
                    {
                        float4 gp = _HlLamp[gi]; if (gp.w < 0.002 || abs(ws.y - _HlLampF[gi].x) > 1.0) continue;
                        float2 gv = ws.xz - gp.xz;
                        float gd2 = dot(gv, gv);
                        if (gd2 < 160.0) wetAdd += float3(1.0, 0.55, 0.16) * (exp(-gd2 / 14.0) * 0.55 * gp.w * KrewLampK(gp.xz));
                    }
                    float spillPart = 1.0;
                    wetAdd *= lerp(1.0, wetMask, 0.55);   // the spill and the pools show everywhere, the smears most in puddles
                    wetAdd *= min(1.0, 0.75 / max(max(wetAdd.r, max(wetAdd.g, wetAdd.b)), 0.001));   // a hard cap on the summed term, hue kept: stacked sources never blow out to white
                    c += wetAdd * _HlWet.w;
                    // shader pass 2026-12-02 (wet sheen): a wet street throws back the cold night sky at a grazing angle, so the whole road reads wet without rain, most in the puddles and
                    // growing with distance from the lens (Fresnel on the view angle). Bible "wet street highlight" cold grey #8a94a3. No texture, no pass; a few ALU on up-facing world surfaces only.
                    if (_HlWetK.w > 0.001)
                    {
                        float vy = saturate((_WorldSpaceCameraPos.y - ws.y) / max(distance(_WorldSpaceCameraPos, ws), 0.5));   // sine of the view elevation: 1 straight down, 0 at the horizon
                        float grz = pow(1.0 - vy, 2.5);
                        float dry = lerp(0.22, 1.0, puddle);                                                                    // the whole road holds a little; puddles hold it all
                        c += float3(0.25, 0.30, 0.38) * (grz * dry * puddleK * _HlWetK.w * _HlWet.w * (1.0 - smoothstep(70.0, 135.0, distC)));
                    }
                }

                // a warm pool on the wall beside each of the nearest lamp heads (world walls only)
                if (distC < 120.0 && _HlWet.x > 0.5 && abs(n.y) < 0.5 && (asuint(unity_RenderingLayer.x) & 0x300u) == 0u)
                {
                    float3 lw = float3(0, 0, 0);
                    [unroll] for (int li = 0; li < 8; li++)
                    {
                        float4 lp = _HlLamp[li]; if (lp.w < 0.002) continue;
                        if (abs(lp.x - ws.x) > 9.0 || abs(lp.z - ws.z) > 9.0 || abs(lp.y - ws.y) > 9.0) continue;
                        float3 lv = lp.xyz - ws; float ld = max(length(lv), 0.5);
                        lw += float3(1.0, 0.55, 0.16) * (saturate(dot(n, lv / ld)) * pow(saturate(1.0 - ld / 9.0), 2.0) * lp.w * KrewLampK(lp.xz));
                    }
                    c += lw * (0.9 * _HlWet.w);
                }

                // the hologram's red on the walls that face the plaza, falling off with distance (roofs and the ground take none; actors none)
                if (_HlHoloCol.a > 0.01 && abs(n.y) < 0.5 && (asuint(unity_RenderingLayer.x) & 0x300u) == 0u)
                {
                    float3 hv3 = _HlHolo.xyz - ws; float hd = max(length(hv3), 1.0);
                    c += _HlHoloCol.rgb * (saturate(dot(n, hv3 / hd)) * pow(saturate(1.0 - hd / _HlHolo.w), 1.6) * 0.3 * _HlHoloCol.a);
                }

                // sodium street light (buildings pass): orange pools up the first metres of a kind's wall, as night comes in
                if (_FacadeKind > 0.5 && _FacadeParams.y > 0.001 && abs(n.y) < 0.5)
                {
                    float su = abs(n.x) > abs(n.z) ? ws.z : ws.x;
                    c += (albedo * 0.8 + 0.05) * float3(1.0, 0.33, 0.03) * (HlSodiumPool(su, ws.y) * _FacadeParams.y * saturate(_HlNeon.x));
                }

                // neon: the windows are pre-divided by the fog they will get, so a far room stays light after MixFog (1 when fog is off)
                float fogKeep = lerp(1.0, 1.0 / max(MixFog(float3(1, 1, 1), i.fog).r - MixFog(float3(0, 0, 0), i.fog).r, 0.5), saturate(_HlNeon.x * 8.0));   // continuous in the window schedule: no 2x jump at its start
                // kit glow: scheduled (kitE, 1 when _KitWin is off) and, like the windows, pre-divided by its fog so far furnace bands keep their light at night
                float3 emis = _EmissionFromVertex > 0.5 ? i.color.rgb * _EmissionColor.rgb : _EmissionColor.rgb;   // off: _EmissionColor exactly as before
                c += emis * kitE * (_KitWin > 0.5 ? fogKeep : 1.0) + (winGlow + kitEm) * fogKeep + _SkinTag.rgb * (tagM * _SkinGlow.x) + _SkinLight.rgb * (lampM * _SkinGlow.y);
                if (_SkinRim > 0.001)
                {
                    // mech skin: a hard-edged rim in the pilot's colour (a drawn neon edge, two steps, not a soft glow)
                    float fr = 1.0 - saturate(dot(n, normalize(_WorldSpaceCameraPos - ws)));
                    c += _SkinTag.rgb * _SkinRim * (smoothstep(0.62, 0.7, fr) * 0.6 + smoothstep(0.82, 0.88, fr) * 0.6);
                    // bible: crew rim cyan (#38e1ff). Crew skins only (_SkinLight alpha 1; the government orb also uses _SkinRim and must never go cyan). One hard outer step in cyan at night, over the pilot-colour steps, so a mech still reads as one colour block with a cool edge against the warm street
                    c = lerp(c, float3(0.22, 0.88, 1.0), smoothstep(0.78, 0.84, fr) * 0.6 * _HlRimCyan * step(0.5, _SkinLight.a) * saturate(max(_HlNightBlend, _HlNeon.x)));
                }
                c = lerp(c, _FlashColor.rgb * 1.5, _Flash);
                c = flatLook ? lerp(c, MixFog(c, i.fog), 0.35 + _HlSmogFog) : MixFog(c, i.fog);
                if (flatLook && _HlSoftCel > 0.5 && (asuint(unity_RenderingLayer.x) & 0x300u) != 0u)
                    c += float3(0.3, 0.9, 1.0) * 0.8 * smoothstep(0.73, 0.77, 1.0 - saturate(dot(normalize(i.normalWS), normalize(_WorldSpaceCameraPos - ws))));   // soft cel actors: sharp cyan view rim, added last   // flat: a light haze only, the colour blocks stay clean at range

                if (_InkNetsight > 0.001)
                {
                    float3 net = float3(0.005, 0.02, 0.025);
                    float2 g = abs(frac(ws.xz / 4.0) - 0.5) * 2;
                    float gw = fwidth(ws.x / 4.0) + fwidth(ws.z / 4.0);
                    float grid = (1 - smoothstep(0.03, 0.03 + gw * 2, min(1 - g.x, 1 - g.y))) * saturate(n.y);
                    net += float3(0.05, 0.85, 0.9) * grid * 0.35;
                    net = _NetColor.a > 0 ? _NetColor.rgb * (0.7 + 0.5 * ndl) : net;
                    c = lerp(c, net, _InkNetsight);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert (Attributes i) : SV_POSITION
            {
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 nw = TransformObjectToWorldNormal(i.normalOS);
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, nw, _LightDirection));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float ny : TEXCOORD1; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.ny = TransformObjectToWorldNormal(i.normalOS).y; return o; }
            half frag (Varyings i) : SV_Target { if (_SeeThrough > 0.5 && !(i.ny > 0.9 && i.positionWS.y < 1.6)) HlClipDepth(i.positionWS); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                if (_SeeThrough > 0.5 && !(n.y > 0.9 && i.positionWS.y < 1.6)) HlClipDepth(i.positionWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
