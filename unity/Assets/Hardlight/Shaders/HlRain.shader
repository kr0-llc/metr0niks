// Hardlight/Rain: the night rain (HlWeather). Additive, no depth write, no outline, so a streak is light in the air and never an ink bar.
// _Ring 0: a soft streak on a stretched billboard, full at its middle and gone at its ends and sides (vertex colour times _Intensity).
// _Ring 1: a ripple on a flat billboard, a thin ring at 0.8 of the quad; the particle grows and fades it to black (additive: black adds nothing).
// The stipple clears both between the camera and the mech, like the neon halos.
Shader "Hardlight/Rain"
{
    Properties { _Intensity ("Intensity", Float) = 0.6 _Ring ("Ripple ring (0 streak, 1 ring)", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Blend One One
        Pass
        {
            Name "Rain"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HlInk.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Intensity, _Ring;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 positionWS : TEXCOORD1; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv; o.color = i.color;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                HlClipColour(i.positionWS, i.positionCS.xy);
                float2 q = (i.uv - 0.5) * 2.0;
                float a;
                if (_Ring > 0.5)
                {
                    a = saturate(1.0 - abs(length(q) - 0.8) / 0.14);
                    a *= a;
                }
                else
                {
                    float2 aq = abs(q);
                    a = pow(saturate(1.0 - pow(aq.x * aq.x * aq.x + aq.y * aq.y * aq.y, 1.0 / 3.0)), 1.6);
                }
                return half4(i.color.rgb * _Intensity * a, 1);
            }
            ENDHLSL
        }
    }
}
