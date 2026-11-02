// InkBlob: particles and tracers drawn as flat inked blobs. A noisy cut-out disc with a dark ink rim; as the
// particle fades (vertex alpha) the blob eats in from its ragged edge instead of going transparent.
// _Mode 0 = round blob (particles), 1 = a stroke across the quad's v (LineRenderer tracers and rings).
Shader "Hardlight/Kit/InkBlob"
{
    Properties
    {
        [HDR] _Tint ("Tint (HDR)", Color) = (1,1,1,1)
        _RimColor ("Rim ink colour", Color) = (0.08,0.06,0.12,1)
        _Rim ("Rim width", Range(0,0.5)) = 0.18
        _Ragged ("Ragged edge", Range(0,1)) = 0.45
        _Mode ("Mode (0 blob, 1 stroke)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off

        Pass
        {
            Name "InkBlob"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "InkNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _RimColor;
                half _Rim;
                half _Ragged;
                half _Mode;
            CBUFFER_END
            float _InkNetsight;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 c = i.uv - 0.5;
                float r = _Mode > 0.5 ? abs(c.y) * 2 : length(c) * 2;
                float3 seed = _Mode > 0.5 ? float3(i.uv.x * 6.0, 0, 0) : float3(c * 3.0, 0) + i.positionWS * 0.8;
                float rag = (InkNoise3(seed + float3(0, 0, floor(_Time.y * 8.0) * 0.37)) - 0.5) * _Ragged;
                float rr = r + rag;
                float life = saturate(i.color.a);
                float cut = lerp(0.15, 1.0, life);         // the blob shrinks raggedly as it fades
                clip(cut - rr);
                float rim = smoothstep(cut - _Rim - 0.02, cut - _Rim, rr);
                float3 body = i.color.rgb * _Tint.rgb;
                float3 col = lerp(body, _RimColor.rgb, rim * (1 - _InkNetsight));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
