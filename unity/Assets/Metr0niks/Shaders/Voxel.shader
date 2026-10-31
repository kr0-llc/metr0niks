// One shader for every look: vertex-coloured voxels (alpha 0 = glows), lit by the main light with shadows,
// optional cel steps, face-edge lines from the UVs (each voxel face and each primitive face runs 0..1),
// and a saturation knob. The looks only change its properties.
Shader "Metr0niks/Voxel"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Flash ("Hit flash", Range(0,1)) = 0
        _Ambient ("Ambient", Color) = (0.42,0.45,0.52,1)
        _ToonSteps ("Toon steps (0 = smooth)", Float) = 0
        _ShadowStrength ("Shadow strength", Range(0,1)) = 0.65
        _EdgeWidth ("Edge width", Range(0,0.3)) = 0.05
        _EdgeAmount ("Edge amount", Range(0,1)) = 0.25
        _EdgeColor ("Edge color", Color) = (0,0,0,1)
        _Glow ("Glow strength", Float) = 1.2
        _Saturation ("Saturation", Float) = 1
        _Emission ("Emission (whole object)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half _Flash;
            half4 _Ambient;
            half _ToonSteps;
            half _ShadowStrength;
            half _EdgeWidth;
            half _EdgeAmount;
            half4 _EdgeColor;
            half _Glow;
            half _Saturation;
            half _Emission;
        CBUFFER_END
        // the cutaway (GDD camera): voxels between the camera and the mech, above head height, are cut in a circle
        float4 _CutCenter;
        float _CutRadius;
        void Cutaway(float3 ws)
        {
            if (_CutRadius <= 0) return;
            float3 fwd = -UNITY_MATRIX_V[2].xyz;
            float3 v = ws - _CutCenter.xyz;
            float along = dot(v, fwd);
            float3 perp = v - along * fwd;
            if (ws.y > _CutCenter.y + 0.6 && along < -0.6 && length(perp) < _CutRadius) clip(-1);
        }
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float4 color : COLOR; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                Cutaway(i.positionWS);
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 n = normalize(i.normalWS);
                float lit = saturate(dot(n, L.direction)) * lerp(1, L.shadowAttenuation, _ShadowStrength);
                if (_ToonSteps > 0.5) lit = floor(lit * _ToonSteps + 0.5) / _ToonSteps;

                float3 baseCol = i.color.rgb * _Tint.rgb;
                float grey = dot(baseCol, float3(0.299, 0.587, 0.114));
                baseCol = max(0, lerp(grey.xxx, baseCol, _Saturation));

                float3 c = baseCol * (_Ambient.rgb + L.color * lit);

                float2 e2 = min(i.uv, 1 - i.uv);
                float edge = 1 - smoothstep(_EdgeWidth * 0.5, _EdgeWidth, min(e2.x, e2.y));
                c = lerp(c, _EdgeColor.rgb, edge * _EdgeAmount);

                float glow = (1 - i.color.a) * _Glow + _Emission;
                c += baseCol * glow;
                c = lerp(c, float3(1, 1, 1), _Flash);
                c = MixFog(c, i.fog);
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
