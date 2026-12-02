// Art boards only. Vertex-coloured voxels (sRGB colours, alpha = glow), lit by the main light with shadows and by
// every additional light (Forward+ cluster loop), with per-vertex voxel AO (uv.x), a wet flag for gloss (uv.y),
// a hemisphere ambient and a height fog that pools on the street.
Shader "Metr0niks/ArtBoards/BoardVoxel"
{
    Properties
    {
        _AmbSky ("Ambient sky", Color) = (0.2,0.22,0.3,1)
        _AmbGround ("Ambient ground", Color) = (0.12,0.1,0.09,1)
        _AOStrength ("AO strength", Range(0,1)) = 0
        _Gloss ("Gloss", Float) = 0
        _GlossBase ("Gloss when dry", Range(0,1)) = 0
        _SpecPower ("Specular power", Float) = 40
        _GlowGain ("Glow gain", Float) = 1
        _FogColor ("Fog colour", Color) = (0,0,0,1)
        _FogAmount ("Fog amount", Range(0,1)) = 0
        _FogHeight ("Fog height", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _AmbSky, _AmbGround, _FogColor;
            half _AOStrength, _Gloss, _GlossBase, _GlowGain, _FogAmount, _FogHeight, _SpecPower;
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : COLOR; float2 uv : TEXCOORD2; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }

            float3 Shade(Light L, float3 n, float3 v, float3 base, float gloss, float ao)
            {
                float ndl = saturate(dot(n, L.direction));
                float atten = L.shadowAttenuation * L.distanceAttenuation;
                float3 h = normalize(L.direction + v);
                float spec = pow(saturate(dot(n, h)), _SpecPower) * gloss;
                return L.color * atten * (base * ndl * lerp(1, ao, 0.5) + spec * ndl);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 base = SRGBToLinear(i.color.rgb);
                float ao = lerp(1, i.uv.x, _AOStrength);
                float gloss = _Gloss * lerp(_GlossBase, 1, i.uv.y);

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                float3 c = base * lerp(_AmbGround.rgb, _AmbSky.rgb, n.y * 0.5 + 0.5) * ao;
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                c += Shade(mainLight, n, v, base, gloss, ao);

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                    c += Shade(GetAdditionalLight(li, i.positionWS), n, v, base, gloss, ao);
                #endif
                LIGHT_LOOP_BEGIN(count)
                    c += Shade(GetAdditionalLight(lightIndex, i.positionWS), n, v, base, gloss, ao);
                LIGHT_LOOP_END
                #endif

                float glow = i.color.a;
                c += base * glow * _GlowGain * 2;
                float fog = saturate(_FogAmount * exp(-max(i.positionWS.y, 0) / max(_FogHeight, 0.01)));
                c = lerp(c, _FogColor.rgb, fog * (1 - 0.6 * glow));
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
