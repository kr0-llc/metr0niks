// Hardlight/Holo: the Undercity's State hologram and its tall vertical ad screens (S9, undercity look swarm). One transparent pass, no grab pass,
// no texture: the vertex colour is the picture (linear, alpha = how solid), uv1.x scales the opacity, uv1.y how strongly the scanlines
// sweep it. Flat-shaded scanlines slide up the figure; only where a line is bright does the colour climb past 1, so only those lines meet the
// bloom threshold. _Dim 1 (the landmark) fades the whole figure toward _DimMin as the camera comes inside _DimFar metres, so it never hides a
// fight on the podium. _HlNightBlend (global, 0 when unset) lifts the glow at night. No depth write, no outline, no collision.
Shader "Hardlight/Holo"
{
    Properties
    {
        _Dim ("Dim near the camera (1 on, 0 off)", Float) = 0
        _DimNear ("Fully dim inside (m)", Float) = 24
        _DimFar ("Full strength past (m)", Float) = 60
        _DimMin ("Strength when dim", Range(0,1)) = 0.07
        _Glow ("Scanline glow", Float) = 2.2
        _Rate ("Scanline lines per metre", Float) = 0.45
        _Base ("Resting brightness", Float) = 0.85
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "Holo"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Dim, _DimNear, _DimFar, _DimMin, _Glow, _Rate, _Base;
            CBUFFER_END
            float _HlNightBlend;
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float3 uv1 : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float3 uv1 : TEXCOORD1; float3 positionWS : TEXCOORD2; };
            Varyings vert (Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = i.color; o.uv1 = i.uv1;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float d = distance(i.positionWS, _WorldSpaceCameraPos);
                float dim = _Dim > 0.5 ? lerp(_DimMin, 1.0, smoothstep(_DimNear, _DimFar, d)) : 1.0;
                float t = frac(i.positionWS.y * _Rate - _Time.y * 0.35);
                float edge = pow(saturate(1.0 - t), 12.0);              // a bright leading edge that trails off below it
                float gap = lerp(1.0, smoothstep(0.0, 0.3, frac(i.positionWS.y * _Rate * 2.0 + 0.5)), i.uv1.y * 0.45);   // the dark seams between lines
                float night = 1.0 + 0.6 * saturate(_HlNightBlend);
                float lift = _Base + _Glow * i.uv1.y * edge;            // _Base at rest, more on a bright line
                float a = i.color.a * i.uv1.x * gap * dim * (1.0 + 0.5 * i.uv1.y * edge);
                return half4(i.color.rgb * lift * night, saturate(a));
            }
            ENDHLSL
        }
    }
}
