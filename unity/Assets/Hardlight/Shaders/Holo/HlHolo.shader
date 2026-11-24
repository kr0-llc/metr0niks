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
        _WhiteBoost ("Extra glow on white parts", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Dim, _DimNear, _DimFar, _DimMin, _Glow, _Rate, _Base, _WhiteBoost;
        CBUFFER_END
        float _HlNightBlend;
        // 1 past _DimFar from the camera, _DimMin inside _DimNear (the landmark only)
        float HoloDim(float3 ws) { float d = distance(ws, _WorldSpaceCameraPos); return _Dim > 0.5 ? lerp(_DimMin, 1.0, smoothstep(_DimNear, _DimFar, d)) : 1.0; }
        ENDHLSL

        Pass
        {
            Name "Holo"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float dim = HoloDim(i.positionWS);
                float t = frac(i.positionWS.y * _Rate - _Time.y * 0.35);
                float edge = pow(saturate(1.0 - t), 12.0);              // a bright leading edge that trails off below it
                float gap = lerp(1.0, smoothstep(0.0, 0.3, frac(i.positionWS.y * _Rate * 2.0 + 0.5)), i.uv1.y * 0.45);   // the dark seams between lines
                float night = 1.0 + 0.6 * saturate(_HlNightBlend);
                float lift = _Base + _Glow * i.uv1.y * edge;            // _Base at rest, more on a bright line
                float white = smoothstep(0.45, 0.75, min(i.color.r, min(i.color.g, i.color.b)));   // white parts glow past the bloom threshold
                lift *= 1.0 + white * _WhiteBoost;
                float rimFlick = lerp(1.0, 0.72 + 0.28 * sin(_Time.y * 1.1 + i.positionWS.y * 0.04 + i.positionWS.x * 0.03), saturate(i.uv1.z));   // the outer rays and outline breathe slowly; the core (uv1.z 0) stays opaque
                float a = i.color.a * i.uv1.x * gap * dim * rimFlick * (1.0 + 0.5 * i.uv1.y * edge);
                return half4(i.color.rgb * lift * night, saturate(a));
            }
            ENDHLSL
        }

        // The ink pass reads the depth prepass to tell sky from geometry (it paints the sky over every far pixel): the figure must be in it,
        // or the sky wash covers the figure. Clipped while dimmed, so a dimmed figure over a fight is not an ink surface.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half frag (Varyings i) : SV_Target { clip(HoloDim(i.positionWS) - 0.5); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings vert (Attributes i) { Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 frag (Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(HoloDim(i.positionWS) - 0.5);
                float3 n = normalize(i.normalWS) * (front ? 1 : -1);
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
