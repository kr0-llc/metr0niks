// Soft round particles and telegraph lines: vertex colour times _Color, a round falloff from the UVs
// (or flat when _Soft is 0), alpha or additive blending set by the material.
Shader "Metr0niks/Particle"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Soft ("Round falloff", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Soft;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            V vert (A i) { V o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.color = i.color * _Color; o.uv = i.uv; return o; }
            half4 frag (V i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2;
                float a = lerp(1, saturate(1 - d) * saturate(1 - d), _Soft);
                return half4(i.color.rgb, i.color.a * a);
            }
            ENDHLSL
        }
    }
}
