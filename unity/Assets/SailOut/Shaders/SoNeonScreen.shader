// SailOut: URP stand-in for Daelonik's built-in ASE screen and hologram shaders (ScreenGlitchy, HologramSimple, Hologram).
// Same property names, so swapping the shader keeps each material's texture, colour and stripe settings.
// _SO_TRANSPARENT: hologram (faded, no depth write); off: lit-looking emissive screen.
Shader "SailOut/NeonScreen"
{
    Properties
    {
        _MainTex("Albedo", 2D) = "white" {}
        _Opacity("Opacity", Float) = 1
        _EmissiveColor("Emissive Color", Color) = (1,1,1,0)
        _EmissionIntensity("Emission Intensity", Float) = 1
        _PannerSpeed("Panner Speed", Float) = 0.1
        _StripesIntensity("Stripes Intensity", Float) = 1
        _StripesXSpeedYThickZRotW("StripesX SpeedY ThickZ RotW", Vector) = (100,-10,0.5,90)
        _GlitchXSpeedYThickZRotW("GlitchX SpeedY ThickZ RotW", Vector) = (2,1,0.1,90)
        _GlitchColor("GlitchColor", Color) = (1,1,1,0)
        _GlitchIntensity("Glitch Intensity", Float) = 2
        _Boost("SailOut Boost", Float) = 1
        [Toggle(_SO_TRANSPARENT)] _SoTransparent("Transparent", Float) = 0
        [HideInInspector] _SrcBlend("", Float) = 1
        [HideInInspector] _DstBlend("", Float) = 0
        [HideInInspector] _ZWrite("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _SO_TRANSPARENT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Opacity, _EmissionIntensity, _PannerSpeed, _StripesIntensity, _GlitchIntensity, _Boost;
                float4 _EmissiveColor, _GlitchColor, _StripesXSpeedYThickZRotW, _GlitchXSpeedYThickZRotW;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                o.pos = TransformObjectToHClip(i.pos.xyz);
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.fog = ComputeFogFactor(o.pos.z);
                return o;
            }

            // Bands across the quad: x count, y speed, z thickness 0..1, w rotation in degrees.
            float Bands(float2 uv, float4 p)
            {
                float a = radians(p.w);
                float t = uv.x * cos(a) + uv.y * sin(a);
                float f = frac(t * p.x + _Time.y * p.y * 0.05);
                return step(f, saturate(p.z));
            }

            half4 frag(V i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float stripes = lerp(1.0, 0.65 + 0.35 * Bands(i.uv, _StripesXSpeedYThickZRotW), saturate(_StripesIntensity));
                float glitch = Bands(i.uv + float2(0, _Time.y * _PannerSpeed), _GlitchXSpeedYThickZRotW) * step(0.82, frac(sin(floor(_Time.y * 3.0) * 12.9898) * 43758.5453));
                float3 col = tex.rgb * _EmissiveColor.rgb * max(_EmissionIntensity, 0.25) * stripes * _Boost;
                col = lerp(col, col * _GlitchColor.rgb * max(_GlitchIntensity, 1.0), glitch * 0.5);
                col = MixFog(col, i.fog);
                #if _SO_TRANSPARENT
                    return half4(col, saturate(tex.a * _Opacity));
                #else
                    return half4(col, 1);
                #endif
            }
            ENDHLSL
        }
    }
}
