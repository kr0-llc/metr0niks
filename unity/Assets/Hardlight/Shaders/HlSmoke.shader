// Hardlight/Smoke: the Foundry's stack smoke, cooling-tower vapour and furnace fumes (FoundrySmoke, HlSmoke; smoke slice, tech-artist
// 2026-11-23). Ink and cel, not particles: every puff is a camera-facing card cut to a scalloped round (lobes by its seed, a slow boil),
// shaded as a sphere in two flat bands against the key light (the world's own split: ink v2's shadow tint, or the flat look's), with an
// ink rim a couple of pixels wide inside the edge. Alpha-tested and depth-writing, with DepthOnly and DepthNormals passes, so the ink pass
// sees the puffs (it paints every depthless pixel as sky, which would erase a blended plume), draws its own brush line round them and the
// pen creases where they overlap, grades them as world and the street fog hazes them by depth like the heroes they stand on.
// The mesh is static (FoundrySmoke.Fill): each puff's four vertices sit on its source's mouth; this vertex shader lifts, drifts, grows and
// billboards it along the same path FoundrySmoke.CentreAt and RadiusAt compute, by the sim clock _HlSkyT (photo mode and a paused raid
// freeze it; both co-op machines show the same plume). _SmokeClock.x is the rate (1, or FoundrySmoke.ReducedRate under reduced effects),
// .y the edge boil (0 under reduced effects). No keyword of its own: fog's multi_compile (as HlInkLit) and the normals encoding only.
Shader "Hardlight/Smoke"
{
    Properties
    {
        _SmokeWind ("Wind (xz unit)", Vector) = (0.8, 0.6, 0, 0)
        _SmokeClock ("Clock: x rate, y boil", Vector) = (1, 1, 0, 0)
        _SmokeRim ("Rim: rgb ink, a px", Color) = (0.1, 0.09, 0.15, 1.6)
        _SmokeEmber ("Ember (linear, HDR)", Color) = (1, 0.33, 0.03, 1)
        _SmokeBand ("Light band threshold", Range(0, 1)) = 0.3
    }

    HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _SmokeWind;
            float4 _SmokeClock;
            float4 _SmokeRim;
            float4 _SmokeEmber;
            float _SmokeBand;
        CBUFFER_END

        float _HlSkyT;          // the sim Tick / 60 (HlLook), the clouds' clock

        struct Attributes
        {
            float4 positionOS : POSITION;   // the source's mouth (world: the mesh is drawn at identity)
            float4 color : COLOR;           // albedo, linear
            float4 uv0 : TEXCOORD0;         // corner xy, phase, seed
            float4 uv1 : TEXCOORD1;         // size0, size1, life (s), ember share
            float4 uv2 : TEXCOORD2;         // rise, drift, spread (m), mouth radius
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 corner : TEXCOORD0;
            float4 puff : TEXCOORD1;        // x age, y seed, z ember share, w the boil's angle
            float3 positionWS : TEXCOORD2;
            float fog : TEXCOORD3;
            float4 color : COLOR;
        };

        // FoundrySmoke.CentreAt and RadiusAt, on the GPU (keep the two the same)
        Varyings SmokeVert(Attributes i)
        {
            Varyings o;
            float t = _HlSkyT * _SmokeClock.x;
            float life = max(i.uv1.z, 0.1);
            float seed = i.uv0.w;
            float a = frac(t / life + i.uv0.z);
            float e = 1.0 - (1.0 - a) * (1.0 - a);
            float ang = seed * 6.2831853, rr = frac(seed * 7.31) * 2.0 - 1.0;
            float3 lat = float3(cos(ang), 0.0, sin(ang)) * rr;
            float3 c = TransformObjectToWorld(i.positionOS.xyz)
                + float3(0.0, i.uv2.x * e, 0.0)
                + float3(_SmokeWind.x, 0.0, _SmokeWind.y) * (i.uv2.y * pow(a, 1.6))
                + lat * (i.uv2.z * a + i.uv2.w * 0.4);
            float r = lerp(i.uv1.x, i.uv1.y, sqrt(a));
            r *= (0.4 + 0.6 * smoothstep(0.0, 1.0, a / 0.12)) * (1.0 - smoothstep(0.0, 1.0, (a - 0.75) / 0.25));
            float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
            float3 ws = c + (right * i.uv0.x + up * i.uv0.y) * r;
            o.positionWS = ws;
            o.positionCS = TransformWorldToHClip(ws);
            o.corner = i.uv0.xy;
            o.puff = float4(a, seed, i.uv1.w, t * 0.25 * _SmokeClock.y * (seed - 0.5) * 2.0);
            o.fog = ComputeFogFactor(o.positionCS.z);
            o.color = i.color;
            return o;
        }

        // the scalloped round: lobes by the seed, turning slowly (the boil); returns the edge radius at this corner, d its distance
        float SmokeEdge(Varyings i, out float d)
        {
            float2 uv = i.corner;
            d = length(uv);
            float th = atan2(uv.y, uv.x), s = i.puff.y, b = i.puff.w;
            return 0.80 + 0.11 * cos(5.0 * th + s * 31.0 + b) + 0.05 * cos(8.0 * th + s * 17.0 - b * 1.3);
        }

        // the puff as a sphere: its world normal from the corner, toward the camera
        float3 SmokeNormal(Varyings i, float d, float R)
        {
            float2 uv = i.corner / max(R, 0.01);
            float z = sqrt(saturate(1.0 - dot(uv, uv)));
            return normalize(UNITY_MATRIX_V[0].xyz * uv.x + UNITY_MATRIX_V[1].xyz * uv.y + UNITY_MATRIX_V[2].xyz * z);
        }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "IgnoreProjector"="True" }
        Cull Off ZWrite On ZTest LEqual

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex SmokeVert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _InkShadowTint;  // ink v2's shadow tint (InkLook), as HlInkLit
            float4 _HlFlat;         // flat look (HlLook.FlatGlobal): x on
            float4 _HlFlatShadow;   // flat look: the shadow step's tint
            float4 _HlNeon;         // x the night schedule 0..1 (HlLook)
            float _InkNetsight;     // the Netsight hologram's dark
            float _HlSmogSky;       // `look smog` (HlLook; 0 elsewhere): F4's day ember, 40 % of the night's

            half4 frag(Varyings i) : SV_Target
            {
                float d; float R = SmokeEdge(i, d);
                clip(R - d);
                float3 n = SmokeNormal(i, d, R);
                float3 albedo = i.color.rgb;
                Light L = GetMainLight();
                float lit = saturate(dot(n, L.direction));
                float aa = max(fwidth(lit) * 0.75, 0.004);
                float band = smoothstep(_SmokeBand - aa, _SmokeBand + aa, lit);
                bool flatLook = _HlFlat.x > 0.5;
                float3 litCol = albedo * lerp(float3(1, 1, 1), L.color, flatLook ? 0.2 : 0.35) * (flatLook ? 1.08 : 1.0);
                float3 shadowCol = albedo * (flatLook ? _HlFlatShadow.rgb * 0.78 : _InkShadowTint.rgb);
                float3 c = lerp(shadowCol, litCol, band);
                // the furnace chimney's ember: the young puffs' undersides lit Sodium, strongest at night (canon ASSET-090)
                float night = saturate(_HlNeon.x);
                // furnace read 2026-11-23: past night 0.5 the charcoal plume lifts toward a city-lit grey, so it still cuts the indigo sky
                c = lerp(c, c * 2.4 + float3(0.07, 0.065, 0.08), smoothstep(0.5, 1.0, night) * 0.75);
                float under = saturate(0.6 - n.y * 0.9);
                // the ember: the young puffs' undersides (about the first 20-30 m of the plume), 2.4x at night so it reads from 400 m
                c += _SmokeEmber.rgb * (i.puff.z * pow(saturate(1.0 - i.puff.x * 1.6), 2.0) * under * lerp(_HlSmogSky > 0.01 ? 0.96 : 0.3, 2.4, night));
                // the ink rim inside the edge, _SmokeRim.a pixels
                float fw = max(fwidth(d), 1e-5);
                float rim = saturate((d - (R - fw * _SmokeRim.a)) / fw);
                c = lerp(c, _SmokeRim.rgb, rim);
                c = flatLook ? lerp(c, MixFog(c, i.fog), 0.35) : MixFog(c, i.fog);
                c = lerp(c, float3(0.005, 0.02, 0.025), saturate(_InkNetsight));
                return half4(c, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex SmokeVert
            #pragma fragment frag
            half frag(Varyings i) : SV_Target { float d; float R = SmokeEdge(i, d); clip(R - d); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex SmokeVert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 frag(Varyings i) : SV_Target
            {
                float d; float R = SmokeEdge(i, d);
                clip(R - d);
                float3 n = SmokeNormal(i, d, R);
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
