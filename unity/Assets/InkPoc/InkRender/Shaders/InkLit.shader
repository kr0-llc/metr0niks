// InkLit: the ink-and-wash surface. A two-step toon ramp, a watercolour wash (noise-modulated albedo with
// darker pigment rims), world-space cross-hatching in the shadow bands, stepped neon light pools, and the
// Netsight hologram mode. The black outlines come from the InkOutline full-screen pass, not from here.
// Scene-wide knobs are globals set by InkLook; per-material knobs are below.
Shader "InkPoc/InkLit"
{
    Properties
    {
        _BaseColor ("Base colour", Color) = (0.8,0.78,0.72,1)
        [HDR] _EmissionColor ("Emission (HDR, blooms above 1)", Color) = (0,0,0,1)
        _NetColor ("Netsight fill (alpha 0 = none)", Color) = (0,0,0,0)
        _WashScale ("Wash scale (per metre)", Float) = 0.55
        _HatchDensity ("Hatch density multiplier", Float) = 1
        _Flash ("Hit flash", Range(0,1)) = 0
        _FlashColor ("Hit flash colour", Color) = (1,0.31,0.6,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "InkNoise.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _EmissionColor;
            half4 _NetColor;
            float _WashScale;
            float _HatchDensity;
            half _Flash;
            half4 _FlashColor;
        CBUFFER_END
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // globals from InkLook
            float _InkWash;          // 0..1 how strong the watercolour wash is
            float _InkHatch;         // 0..1 hatch ink amount
            float _InkHatchScale;    // hatch lines per metre
            float4 _InkRamp;         // x lit threshold, y mid threshold, z wobble of the thresholds
            float4 _InkShadowTint;   // multiplies albedo in shadow (night indigo)
            float4 _InkHatchColor;
            float _InkNetsight;      // 0 street, 1 hologram

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // one set of hatch lines along coordinate u; returns ink coverage 0..1, faded out where lines get too dense to draw
            float HatchLines(float u, float width)
            {
                float w = fwidth(u);
                float d = abs(frac(u) - 0.5) * 2;           // 0 on the line centre
                float stroke = 1 - smoothstep(width, width + w * 1.5, d);
                return stroke * saturate(1.5 - w * 2.5);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 ws = i.positionWS;
                float3 n = normalize(i.normalWS);

                // watercolour wash: slow pigment variation, granulation, and darker rims where wash regions meet
                float3 albedo = _BaseColor.rgb;
                float w = InkFbm3(ws * _WashScale);
                float rings = frac(w * 3.2);
                float rim = smoothstep(0.78, 0.95, rings) * (1 - smoothstep(0.95, 1.0, rings));
                float gran = InkNoise3(ws * 9.0);
                float washMul = (0.86 + 0.28 * w) * (1 - 0.2 * rim) * (0.96 + 0.08 * gran);
                albedo *= lerp(1, washMul, _InkWash);

                // two-step toon ramp from the main light, with wobbly hand-painted band edges
                Light L = GetMainLight(TransformWorldToShadowCoord(ws));
                float ndl = saturate(dot(n, L.direction));
                float lit = ndl * L.shadowAttenuation;
                float wob = (InkNoise3(ws * 2.3) - 0.5) * _InkRamp.z;
                float band = lit > _InkRamp.x + wob ? 1.0 : (lit > _InkRamp.y + wob ? 0.5 : 0.0);

                float3 litCol = albedo * lerp(float3(1, 1, 1), L.color, 0.35);
                float3 shadowCol = albedo * _InkShadowTint.rgb;
                float3 c = lerp(shadowCol, litCol, band == 1.0 ? 1.0 : (band == 0.5 ? 0.62 : 0.0));

                // hatching: world-space lines on the dominant axis plane, single in the mid band, crossed in shadow
                float3 an = abs(n);
                float2 huv = an.y > an.x && an.y > an.z ? ws.xz : (an.x > an.z ? ws.zy : ws.xy);
                huv += (float2(InkNoise3(ws * 1.7), InkNoise3(ws * 1.7 + 11.0)) - 0.5) * 0.35;
                float hs = _InkHatchScale * _HatchDensity;
                float h1 = HatchLines((huv.x + huv.y) * 0.7071 * hs, 0.16);
                float h2 = HatchLines((huv.x - huv.y) * 0.7071 * hs * 1.1, 0.14);
                float hatch = band < 1.0 ? h1 * (band < 0.5 ? 1.0 : 0.55) : 0.0;
                hatch = max(hatch, band < 0.5 ? h2 : 0.0);
                c = lerp(c, _InkHatchColor.rgb, saturate(hatch * _InkHatch));

                // neon and lamp light: stepped pools, so they read as painted light, not gradients
                #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                {
                    InputData inputData = (InputData)0;
                    inputData.positionWS = ws;
                    inputData.normalWS = n;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light l = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1));
                        float a = l.distanceAttenuation * saturate(dot(n, l.direction) * 0.7 + 0.3);
                        float pool = smoothstep(0.04, 0.07, a) * 0.55 + smoothstep(0.25, 0.3, a) * 0.45;
                        c += (albedo * 0.7 + 0.08) * l.color * pool;
                    LIGHT_LOOP_END
                }
                #endif

                c += _EmissionColor.rgb;
                c = lerp(c, _FlashColor.rgb * 1.5, _Flash);
                c = MixFog(c, i.fog);

                // Netsight: the world goes black with a cyan street grid; marked things glow in their net colour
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
            struct Attributes { float4 positionOS : POSITION; };
            float4 vert (Attributes i) : SV_POSITION { return TransformObjectToHClip(i.positionOS.xyz); }
            half frag () : SV_Target { return 0; }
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
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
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
