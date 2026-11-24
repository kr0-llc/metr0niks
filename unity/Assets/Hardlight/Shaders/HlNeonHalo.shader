// Hardlight/NeonHalo: the soft glow round a neon sign. One additive quad a little bigger than the sign, brightest at
// its centre and gone at its edge (vertex colour times _Intensity). No depth write, no outline; the stipple still
// clears it when a blocker sits between the camera and the mech.
Shader "Hardlight/NeonHalo"
{
    Properties { _Intensity ("Intensity", Float) = 0.5 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Blend One One
        Pass
        {
            Name "Halo"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "HlInk.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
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
                // a ground-lying quad (uv fixed at the middle: the Undercity pools and puddles, drawn flat) never clips: the street is not see-through (S3, with S5's HlInkLit street exemption)
                if (!(abs(i.uv.x - 0.5) < 1e-4 && abs(i.uv.y - 0.5) < 1e-4)) HlClipColour(i.positionWS, i.positionCS.xy);
                float2 q = abs(i.uv - 0.5) * 2.0;
                float d = pow(pow(q.x, 3.0) + pow(q.y, 3.0), 1.0 / 3.0);
                float a = pow(saturate(1.0 - d), 2.2);
                float hum = 0.9 + 0.1 * sin(_Time.y * 1.7 + i.color.a * 40.0);
                return half4(i.color.rgb * _Intensity * a * hum, 1);
            }
            ENDHLSL
        }
    }
}
