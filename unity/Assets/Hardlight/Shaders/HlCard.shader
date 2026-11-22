// Hardlight/Card: an unlit textured card (the garage's painted bay plate, its shutter rain, the kr0 graffiti and the crew standees).
// The built-in "Unlit/Transparent Cutout" these used is stripped from a player build (nothing in the project referenced it), so on the
// web the bay plate drew nothing (feedback B2, 2026-11-22). Alpha-tested by default (writes depth like the old cutout); a decal sets
// _SrcBlend/_DstBlend to SrcAlpha/OneMinusSrcAlpha and _ZWrite 0 to blend softly onto the plate. _Color tints and fades.
Shader "Hardlight/Card"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.5
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 0
        [Enum(Off,0,On,1)] _ZWrite ("Z write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "IgnoreProjector"="True" }
        Cull Off ZTest LEqual ZWrite [_ZWrite] Blend [_SrcBlend] [_DstBlend]
        Pass
        {
            Name "Card"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _Color; half _Cutoff, _SrcBlend, _DstBlend, _ZWrite;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex); o.color = i.color;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color * i.color;
                clip(c.a - _Cutoff);
                return c;
            }
            ENDHLSL
        }
    }
}
